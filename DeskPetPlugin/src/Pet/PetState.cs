namespace Loupedeck.DeskPetPlugin
{
    using System;
    using System.Text.Json;
    using System.Threading;

    public enum PetMood
    {
        Happy,
        Okay,
        Sad,
        Hungry,
        Tired,
        Dirty,
        Asleep,
    }

    // The single pet shared by every key. Stats run 0-100 and drift down over time;
    // the care keys push them back up. State is saved in the plugin settings so the pet
    // survives restarts, and time spent offline is applied (capped) when it loads.
    public static class PetState
    {
        private const String SettingName = "petState";
        private static readonly TimeSpan DecayInterval = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan AnimationInterval = TimeSpan.FromMilliseconds(500);

        // While eating, the pet key redraws much faster so chewing looks smooth.
        private static readonly TimeSpan EatingInterval = TimeSpan.FromMilliseconds(120);
        private static readonly TimeSpan EatDuration = TimeSpan.FromSeconds(3);
        private static readonly TimeSpan MaxOfflineDecay = TimeSpan.FromHours(8);

        private static readonly Object Sync = new Object();
        private static Plugin _plugin;
        private static Timer _decayTimer;
        private static Timer _animationTimer;
        private static DateTime _reactionUntil = DateTime.MinValue;
        private static DateTime _eatStarted = DateTime.MinValue;
        private static Boolean _fastAnimation;

        public static Double Hunger { get; private set; } = 80;    // 100 = full
        public static Double Happiness { get; private set; } = 80;
        public static Double Energy { get; private set; } = 80;
        public static Double Cleanliness { get; private set; } = 80; // 100 = squeaky clean
        public static Boolean IsAsleep { get; private set; }
        public static String Name { get; private set; } = "Pixel";
        public static Species Species { get; private set; } = PetCatalog.All[0];
        public static Breed Breed { get; private set; } = PetCatalog.All[0].Breeds[0];

        // Increments every animation tick; the pet key uses it for blinking and bobbing.
        public static Int32 Frame { get; private set; }

        // A short-lived reaction (heart, crumbs, ball) shown after a care action.
        public static String Reaction { get; private set; }

        public static Boolean HasReaction => DateTime.UtcNow < _reactionUntil;

        // The eating animation: playing for EatDuration after a successful Feed.
        public static Boolean IsEating => Reaction == "eat" && HasReaction;

        // Milliseconds since the pet started eating; drives every eating animation.
        public static Double EatElapsedMs => (DateTime.UtcNow - _eatStarted).TotalMilliseconds;

        // 0 at the first bite, 1 when the food is gone.
        public static Double EatProgress => Math.Clamp(EatElapsedMs / EatDuration.TotalMilliseconds, 0, 1);

        // Raised when stats change (care keys redraw their bars).
        public static event EventHandler Changed;

        // Raised on every animation tick (the pet key redraws).
        public static event EventHandler Animate;

        public static PetMood Mood
        {
            get
            {
                if (IsAsleep)
                {
                    return PetMood.Asleep;
                }

                if (Hunger < 25)
                {
                    return PetMood.Hungry;
                }

                if (Energy < 20)
                {
                    return PetMood.Tired;
                }

                if (Cleanliness < 25)
                {
                    return PetMood.Dirty;
                }

                if (Happiness < 30)
                {
                    return PetMood.Sad;
                }

                return Happiness > 65 && Hunger > 50 ? PetMood.Happy : PetMood.Okay;
            }
        }

        public static void Start(Plugin plugin)
        {
            _plugin = plugin;
            Load();
            _decayTimer = new Timer(_ => Decay(DecayInterval), null, DecayInterval, DecayInterval);
            _animationTimer = new Timer(_ => Tick(), null, AnimationInterval, AnimationInterval);
        }

        public static void Stop()
        {
            _decayTimer?.Dispose();
            _animationTimer?.Dispose();
            _decayTimer = null;
            _animationTimer = null;
            Save();
        }

        public static void PetIt()
        {
            lock (Sync)
            {
                if (IsAsleep)
                {
                    // Gently waking a sleeping pet is allowed but it isn't thrilled.
                    IsAsleep = false;
                    Happiness = Clamp(Happiness - 5);
                    React("!");
                }
                else
                {
                    Happiness = Clamp(Happiness + 8);
                    React("heart");
                }
            }

            Commit();
        }

        public static void Feed()
        {
            lock (Sync)
            {
                if (IsAsleep)
                {
                    return;
                }

                if (Hunger > 95)
                {
                    Happiness = Clamp(Happiness - 3); // overfed
                    React("full");
                }
                else
                {
                    Hunger = Clamp(Hunger + 25);
                    Happiness = Clamp(Happiness + 3);
                    Reaction = "eat";
                    _eatStarted = DateTime.UtcNow;
                    _reactionUntil = _eatStarted + EatDuration;
                }
            }

            SetAnimationSpeed(IsEating);
            Commit();
        }

        public static void Play()
        {
            lock (Sync)
            {
                if (IsAsleep)
                {
                    return;
                }

                if (Energy < 10)
                {
                    React("tired");
                }
                else
                {
                    Happiness = Clamp(Happiness + 15);
                    Energy = Clamp(Energy - 12);
                    Hunger = Clamp(Hunger - 8);
                    Cleanliness = Clamp(Cleanliness - 10); // playing is messy
                    React("ball");
                }
            }

            Commit();
        }

        public static void Bath()
        {
            lock (Sync)
            {
                if (IsAsleep)
                {
                    return;
                }

                if (Cleanliness > 95)
                {
                    Happiness = Clamp(Happiness - 3); // already clean, not keen on another bath
                    React("clean");
                }
                else
                {
                    Cleanliness = Clamp(Cleanliness + 50);
                    Happiness = Clamp(Happiness + 4);
                    React("bubbles");
                }
            }

            Commit();
        }

        public static void ToggleSleep()
        {
            lock (Sync)
            {
                IsAsleep = !IsAsleep;
                Reaction = null;
                _reactionUntil = DateTime.MinValue;
            }

            Commit();
        }

        // Changes what the pet looks like. Stats carry over.
        public static void SetPet(Species species, Breed breed)
        {
            lock (Sync)
            {
                Species = species;
                Breed = breed;
                React("heart");
            }

            Commit();
        }

        public static void SetName(String name)
        {
            lock (Sync)
            {
                Name = name;
                React("heart");
            }

            Commit();
        }

        private static void React(String reaction)
        {
            Reaction = reaction;
            _reactionUntil = DateTime.UtcNow.AddSeconds(2.5);
        }

        private static void Decay(TimeSpan elapsed)
        {
            // Rates are per minute.
            var minutes = elapsed.TotalMinutes;
            lock (Sync)
            {
                if (IsAsleep)
                {
                    Energy = Clamp(Energy + (3.0 * minutes));
                    Hunger = Clamp(Hunger - (0.5 * minutes));
                    Cleanliness = Clamp(Cleanliness - (0.15 * minutes));

                    if (Energy >= 100)
                    {
                        IsAsleep = false; // wakes up on its own when rested
                    }
                }
                else
                {
                    Hunger = Clamp(Hunger - (1.0 * minutes));
                    Energy = Clamp(Energy - (0.6 * minutes));
                    Cleanliness = Clamp(Cleanliness - (0.4 * minutes));

                    // Neglect makes it sadder faster.
                    var sadRate = (Hunger < 25 || Energy < 20 || Cleanliness < 25) ? 1.5 : 0.7;
                    Happiness = Clamp(Happiness - (sadRate * minutes));
                }
            }

            Commit();
        }

        private static void Tick()
        {
            Frame++;
            Animate?.Invoke(null, EventArgs.Empty);

            if (_fastAnimation && !IsEating)
            {
                SetAnimationSpeed(false); // finished eating: back to the relaxed pace
            }
        }

        private static void SetAnimationSpeed(Boolean fast)
        {
            if (_fastAnimation == fast)
            {
                return;
            }

            _fastAnimation = fast;
            var interval = fast ? EatingInterval : AnimationInterval;
            _animationTimer?.Change(interval, interval);
        }

        private static void Commit()
        {
            Save();
            Changed?.Invoke(null, EventArgs.Empty);
            Animate?.Invoke(null, EventArgs.Empty);
        }

        private static Double Clamp(Double value) => Math.Max(0, Math.Min(100, value));

        private sealed class Snapshot
        {
            public Double Hunger { get; set; }
            public Double Happiness { get; set; }
            public Double Energy { get; set; }

            // Nullable so saves from before baths existed load as clean, not filthy.
            public Double? Cleanliness { get; set; }
            public Boolean IsAsleep { get; set; }
            public String Name { get; set; }
            public String Species { get; set; }
            public String Breed { get; set; }
            public DateTime SavedUtc { get; set; }
        }

        private static void Save()
        {
            if (_plugin == null)
            {
                return;
            }

            try
            {
                Snapshot snapshot;
                lock (Sync)
                {
                    snapshot = new Snapshot
                    {
                        Hunger = Hunger,
                        Happiness = Happiness,
                        Energy = Energy,
                        Cleanliness = Cleanliness,
                        IsAsleep = IsAsleep,
                        Name = Name,
                        Species = Species.Id,
                        Breed = Breed.Id,
                        SavedUtc = DateTime.UtcNow,
                    };
                }

                _plugin.SetPluginSetting(SettingName, JsonSerializer.Serialize(snapshot), false);
            }
            catch (Exception ex)
            {
                PluginLog.Error(ex, "Could not save pet state");
            }
        }

        private static void Load()
        {
            try
            {
                if (!_plugin.TryGetPluginSetting(SettingName, out var json) || String.IsNullOrEmpty(json))
                {
                    return;
                }

                var snapshot = JsonSerializer.Deserialize<Snapshot>(json);
                lock (Sync)
                {
                    Hunger = Clamp(snapshot.Hunger);
                    Happiness = Clamp(snapshot.Happiness);
                    Energy = Clamp(snapshot.Energy);
                    Cleanliness = Clamp(snapshot.Cleanliness ?? 80);
                    IsAsleep = snapshot.IsAsleep;
                    Name = String.IsNullOrWhiteSpace(snapshot.Name) ? Name : snapshot.Name;
                    Species = PetCatalog.FindSpecies(snapshot.Species);
                    Breed = Species.FindBreed(snapshot.Breed);
                }

                var away = DateTime.UtcNow - snapshot.SavedUtc;
                if (away > TimeSpan.Zero)
                {
                    Decay(away < MaxOfflineDecay ? away : MaxOfflineDecay);
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error(ex, "Could not load pet state, starting fresh");
            }
        }
    }
}
