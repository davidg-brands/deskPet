namespace Loupedeck.DeskPetPlugin
{
    using System;

    // Draws everything with shapes, so the art scales to any key size and needs no image files.
    // Key coordinates are written for a 100x100 key and scaled to the real key size by k.
    internal static class PetArt
    {
        private static readonly BitmapColor Background = new BitmapColor(24, 26, 38);
        private static readonly BitmapColor Ink = new BitmapColor(30, 30, 40);
        private static readonly BitmapColor Light = new BitmapColor(240, 240, 245);
        private static readonly BitmapColor Blush = new BitmapColor(255, 120, 150, 140);
        private static readonly BitmapColor InnerEar = new BitmapColor(255, 170, 185);
        private static readonly BitmapColor Heart = new BitmapColor(255, 80, 110);
        private static readonly BitmapColor Label = new BitmapColor(200, 205, 225);
        private static readonly BitmapColor BarTrack = new BitmapColor(60, 64, 82);
        private static readonly BitmapColor CleanColor = new BitmapColor(90, 215, 230);
        private static readonly BitmapColor Bubble = new BitmapColor(200, 240, 255, 200);

        // ---------------------------------------------------------------- keys

        public static BitmapImage DrawPet(PluginImageSize size)
        {
            using var b = new BitmapBuilder(size);
            var k = b.Width / 100f;
            Single S(Single v) => v * k;

            b.Clear(Background);

            var mood = PetState.Mood;
            var frame = PetState.Frame;
            var species = PetState.Species;

            // Gentle bob while awake; slow breathing while asleep.
            var bob = mood == PetMood.Asleep ? (frame / 2 % 2) : (frame % 2 == 0 ? 0 : -2);

            b.FillRectangle((Int32)S(28), (Int32)S(86), (Int32)S(44), (Int32)S(4), new BitmapColor(0, 0, 0, 90));

            if (PetState.IsEating)
            {
                DrawEating(b, k, species, PetState.Breed, mood, frame, PetState.EatElapsedMs, PetState.EatProgress);
                DrawGrime(b, k, 50, species.HeadY, species.Scale, PetState.Cleanliness, mood == PetMood.Dirty, frame);
                return b.ToImage();
            }

            DrawCreature(b, k, 50, species.HeadY + bob, species.Scale, species, PetState.Breed, mood, frame, PetState.HasReaction);
            DrawGrime(b, k, 50, species.HeadY + bob, species.Scale, PetState.Cleanliness, mood == PetMood.Dirty, frame);

            // Mood extras.
            if (mood == PetMood.Asleep)
            {
                var z = frame % 3;
                b.DrawText("z", (Int32)S(74), (Int32)S(14 - (z * 3)), (Int32)S(14), (Int32)S(14), Label, (Int32)S(11 + (z * 2)));
            }
            else if (mood == PetMood.Hungry)
            {
                b.DrawText("...", (Int32)S(68), (Int32)S(6), (Int32)S(30), (Int32)S(16), Label, (Int32)S(12));
            }

            if (PetState.HasReaction)
            {
                DrawReaction(b, PetState.Reaction, frame, k);
            }

            return b.ToImage();
        }

        // A menu option: just the portrait (the key title carries the name).
        // The current choice gets a highlight frame.
        public static BitmapImage DrawMenuTile(PluginImageSize size, Species species, Breed breed, Boolean selected)
        {
            using var b = new BitmapBuilder(size);
            var k = b.Width / 100f;

            b.Clear(selected ? new BitmapColor(45, 50, 80) : Background);
            if (selected)
            {
                DrawFrame(b, k);
            }

            const Single zoom = 0.8f;
            DrawCreature(b, k, 50, 52 + ((species.HeadY - 56) * zoom), zoom * species.Scale, species, breed, PetMood.Happy, 1, false);

            return b.ToImage();
        }

        // A name option: a pet ID tag with the name's first letter (the key title carries the full name).
        public static BitmapImage DrawNameTag(PluginImageSize size, String name, Boolean selected)
        {
            using var b = new BitmapBuilder(size);
            var k = b.Width / 100f;
            Single S(Single v) => v * k;

            b.Clear(selected ? new BitmapColor(45, 50, 80) : Background);
            if (selected)
            {
                DrawFrame(b, k);
            }

            // Tag hangs from a ring: ring, link, then a round tag with the initial on it.
            var tag = selected ? new BitmapColor(255, 200, 90) : new BitmapColor(190, 200, 215);
            b.DrawCircle(S(50), S(18), S(6), new BitmapColor(170, 175, 190));
            b.DrawLine(S(50), S(24), S(50), S(30), new BitmapColor(170, 175, 190), S(2));
            b.FillCircle(S(50), S(57), S(28), tag);
            b.FillCircle(S(50), S(34), S(3.5f), Background); // the hole the ring goes through
            var initial = name.Substring(0, 1).ToUpperInvariant();
            b.DrawText(initial, 0, (Int32)S(40), b.Width, (Int32)S(34), new BitmapColor(40, 42, 56), (Int32)S(30));

            return b.ToImage();
        }

        private static void DrawFrame(BitmapBuilder b, Single k)
        {
            var t = Math.Max(2, (Int32)(3 * k));
            var gold = new BitmapColor(255, 200, 90);
            b.FillRectangle(0, 0, b.Width, t, gold);
            b.FillRectangle(0, b.Height - t, b.Width, t, gold);
            b.FillRectangle(0, 0, t, b.Height, gold);
            b.FillRectangle(b.Width - t, 0, t, b.Height, gold);
        }

        // A care key: icon on top, stat bar at the bottom. The key title says what it does.
        public static BitmapImage DrawCareKey(PluginImageSize size, String action)
        {
            using var b = new BitmapBuilder(size);
            var k = b.Width / 100f;
            Single S(Single v) => v * k;

            b.Clear(Background);

            switch (action)
            {
                case CareCommand.Feed:
                    DrawFood(b, k, 50, 42, PetState.Species.Food, 1.4f);
                    DrawBar(b, k, 84, PetState.Hunger, new BitmapColor(255, 170, 60));
                    break;
                case CareCommand.Play:
                    DrawToy(b, k, 50, 42, PetState.Species.Toy, 1.4f);
                    DrawBar(b, k, 84, PetState.Happiness, Heart);
                    break;
                case CareCommand.Bath:
                    DrawTub(b, k, 50, 46);
                    DrawBar(b, k, 84, PetState.Cleanliness, CleanColor);
                    break;
                case CareCommand.Sleep:
                    DrawMoon(b, k, 50, 42);
                    DrawBar(b, k, 84, PetState.Energy, new BitmapColor(110, 170, 255));
                    break;
                case CareCommand.Status:
                    // The card shows the pet's mood and all four stats.
                    b.DrawText(MoodText(PetState.Mood), 0, (Int32)S(8), b.Width, (Int32)S(18), BitmapColor.White, (Int32)S(14));
                    DrawBar(b, k, 36, PetState.Hunger, new BitmapColor(255, 170, 60));
                    DrawBar(b, k, 51, PetState.Happiness, Heart);
                    DrawBar(b, k, 66, PetState.Energy, new BitmapColor(110, 170, 255));
                    DrawBar(b, k, 81, PetState.Cleanliness, CleanColor);
                    break;
            }

            return b.ToImage();
        }

        // ---------------------------------------------------------------- the creature

        // How the face looks mid-meal. Chew is how far the mouth is open (0 shut, 1 wide);
        // CheekPuff inflates hamster pouches (0 normal, 1 stuffed).
        private readonly record struct EatPose(Single Chew, Single CheekPuff = 0);

        // Draws a head centred at (cx, cy) in key coordinates. Creature coordinates are relative
        // to the head centre with a head radius of 30, then multiplied by scale.
        // With an eat pose the mouth chews instead of showing the mood, and the eyes don't blink.
        private static void DrawCreature(BitmapBuilder b, Single k, Single cx, Single cy, Single scale,
            Species species, Breed breed, PetMood mood, Int32 frame, Boolean reacting, EatPose? eat = null)
        {
            var p = new Pen(b, k, cx, cy, scale);
            var ears = species.EarsFor(breed);
            var earColor = breed.EarColor ?? (breed.Pattern == CoatPattern.Points ? breed.Accent : breed.Body);
            var innerEar = breed.InnerEar ?? species.InnerEar;
            var hasBeak = species.Nose == NoseStyle.Beak;

            // Behind the head: mane and upright ears.
            if (breed.Pattern == CoatPattern.Mane)
            {
                for (var a = 0; a < 360; a += 30)
                {
                    var rad = a * Math.PI / 180;
                    p.Circle((Single)(Math.Cos(rad) * 29), (Single)(Math.Sin(rad) * 29), 10, breed.Accent);
                }
            }

            switch (ears)
            {
                case EarStyle.Pointy:
                    p.Triangle(-28, -8, -22, -40, -5, -26, earColor);
                    p.Triangle(28, -8, 22, -40, 5, -26, earColor);
                    p.Triangle(-22, -15, -20, -32, -11, -25, innerEar);
                    p.Triangle(22, -15, 20, -32, 11, -25, innerEar);
                    break;
                case EarStyle.BigPointy:
                    p.Triangle(-29, -6, -25, -50, -4, -26, earColor);
                    p.Triangle(29, -6, 25, -50, 4, -26, earColor);
                    p.Triangle(-23, -14, -22, -40, -11, -25, innerEar);
                    p.Triangle(23, -14, 22, -40, 11, -25, innerEar);
                    break;
                case EarStyle.Tall:
                    p.Ellipse(-12, -46, 8, 22, earColor);
                    p.Ellipse(12, -46, 8, 22, earColor);
                    p.Ellipse(-12, -44, 4, 15, innerEar);
                    p.Ellipse(12, -44, 4, 15, innerEar);
                    break;
                case EarStyle.Round:
                    p.Circle(-21, -24, 10, earColor);
                    p.Circle(21, -24, 10, earColor);
                    p.Circle(-21, -24, 5.5f, innerEar);
                    p.Circle(21, -24, 5.5f, innerEar);
                    break;
                case EarStyle.BigRound:
                    p.Circle(-27, -18, 15, earColor);
                    p.Circle(27, -18, 15, earColor);
                    p.Circle(-27, -18, 9, innerEar);
                    p.Circle(27, -18, 9, innerEar);
                    break;
                case EarStyle.Coil:
                    DrawCoil(p, breed, frame);
                    break;
                case EarStyle.Crest:
                    p.Triangle(-12, -24, -11, -40, -2, -28, earColor);
                    p.Triangle(-5, -27, -1, -47, 5, -28, earColor);
                    p.Triangle(1, -28, 10, -43, 11, -24, earColor);
                    break;
                case EarStyle.Fins:
                    p.Triangle(-12, -25, 2, -46, 16, -24, earColor);  // dorsal
                    p.Triangle(-26, -4, -44, -16, -40, 14, earColor); // left
                    p.Triangle(26, -4, 44, -16, 40, 14, earColor);    // right
                    break;
            }

            // Head, with a faint rim on dark fur so it doesn't vanish into the key background.
            if (IsDark(breed.Body))
            {
                p.Circle(0, 0, 31.5f, new BitmapColor(255, 255, 255, 70));
            }

            p.Circle(0, 0, 30, breed.Body);

            // Markings.
            switch (breed.Pattern)
            {
                case CoatPattern.Stripes:
                    p.Line(-8, -27, -6, -19, breed.Accent, 3);
                    p.Line(0, -29, 0, -20, breed.Accent, 3);
                    p.Line(8, -27, 6, -19, breed.Accent, 3);
                    p.Line(-29, -2, -22, 0, breed.Accent, 3);
                    p.Line(-28, 7, -22, 6, breed.Accent, 3);
                    p.Line(29, -2, 22, 0, breed.Accent, 3);
                    p.Line(28, 7, 22, 6, breed.Accent, 3);
                    break;
                case CoatPattern.Points:
                    p.Ellipse(0, 9, 15, 12, breed.Accent);
                    break;
                case CoatPattern.Patches:
                    p.Circle(-13, -14, 10, breed.Accent);
                    p.Circle(16, -8, 9, breed.Accent2);
                    break;
                case CoatPattern.Spots:
                    p.Circle(-18, -14, 4, breed.Accent);
                    p.Circle(14, -20, 3, breed.Accent);
                    p.Circle(21, 5, 4, breed.Accent);
                    p.Circle(-5, -24, 2.5f, breed.Accent);
                    p.Circle(-21, 11, 3, breed.Accent);
                    break;
                case CoatPattern.Mask:
                    p.Ellipse(0, 9, 15, 13, breed.Accent);
                    break;
                case CoatPattern.EyePatch:
                    p.Circle(-15, -6, 11, breed.Accent);
                    p.Circle(15, -6, 11, breed.Accent);
                    break;
                case CoatPattern.Bands:
                    p.Ellipse(-21, 0, 4, 20, breed.Accent);
                    p.Ellipse(21, 0, 4, 20, breed.Accent);
                    break;
                case CoatPattern.Cheeks:
                    p.Circle(-19, 5, 6, breed.Accent);
                    p.Circle(19, 5, 6, breed.Accent);
                    break;
            }

            if (breed.Muzzle is BitmapColor muzzle)
            {
                p.Ellipse(0, 10, 13, 10, muzzle);
            }

            // Hamsters have stuffed cheek pouches.
            if (species.Id == "hamster")
            {
                var pouch = breed.Muzzle ?? breed.Body;
                var puff = eat?.CheekPuff ?? 0;
                p.Circle(-18 - (puff * 3), 8 + puff, 9 + (puff * 6), pouch);
                p.Circle(18 + (puff * 3), 8 + puff, 9 + (puff * 6), pouch);
            }

            // Ears that hang in front of the head.
            var hangingEar = breed.EarColor ?? breed.Accent;
            switch (ears)
            {
                case EarStyle.Floppy:
                    p.Ellipse(-29, 0, 9, 18, hangingEar);
                    p.Ellipse(29, 0, 9, 18, hangingEar);
                    break;
                case EarStyle.SmallFloppy:
                    p.Ellipse(-23, -21, 9, 7, hangingEar);
                    p.Ellipse(23, -21, 9, 7, hangingEar);
                    break;
                case EarStyle.Lop:
                    p.Ellipse(-30, 4, 9, 23, hangingEar);
                    p.Ellipse(30, 4, 9, 23, hangingEar);
                    break;
            }

            // Eyes. On dark fur they get a light rim so they stay visible.
            var eyeArea = breed.Pattern == CoatPattern.EyePatch ? breed.Accent : breed.Body;
            var eyeInk = IsDark(eyeArea) ? Light : Ink;
            var blinking = eat == null && frame % 10 == 0;
            const Single eyeY = -6;

            if (mood == PetMood.Asleep || blinking)
            {
                p.Line(-15, eyeY, -7, eyeY, eyeInk, 2.5f);
                p.Line(7, eyeY, 15, eyeY, eyeInk, 2.5f);
            }
            else
            {
                if (IsDark(eyeArea))
                {
                    p.Circle(-11, eyeY, 6, Light);
                    p.Circle(11, eyeY, 6, Light);
                }

                var r = mood == PetMood.Tired ? 3.5f : 4.5f;
                p.Circle(-11, eyeY, r, Ink);
                p.Circle(11, eyeY, r, Ink);

                if (mood == PetMood.Tired)
                {
                    p.Line(-16, eyeY - 3, -6, eyeY - 3, eyeArea, 4); // droopy lids
                    p.Line(6, eyeY - 3, 16, eyeY - 3, eyeArea, 4);
                }
                else
                {
                    p.Circle(-9.5f, eyeY - 1.5f, 1.5f, BitmapColor.White);
                    p.Circle(12.5f, eyeY - 1.5f, 1.5f, BitmapColor.White);
                }

                if (mood == PetMood.Sad && frame % 4 < 2)
                {
                    p.Circle(-13, eyeY + 8, 2, new BitmapColor(120, 190, 255)); // tear
                }
            }

            // Nose and mouth sit on the muzzle (or mask, or fur).
            var mouthArea = breed.Muzzle ?? (breed.Pattern is CoatPattern.Mask or CoatPattern.Points ? breed.Accent : breed.Body);
            var mouthInk = IsDark(mouthArea) ? Light : Ink;

            const Single mouthY = 10;
            switch (species.Nose)
            {
                case NoseStyle.Button:
                    p.Ellipse(0, 4, 4.5f, 3, Ink);
                    break;
                case NoseStyle.Beak when eat is EatPose pecking:
                    // Beak opens: a dark gap with the upper and lower halves pulled apart.
                    var gap = pecking.Chew * 4;
                    p.Ellipse(0, 6 + (gap / 2), 3, 1 + (gap / 2), new BitmapColor(90, 40, 30));
                    p.Triangle(-4.5f, 2, 4.5f, 2, 0, 6, new BitmapColor(240, 175, 60));
                    p.Triangle(-3.5f, 6 + gap, 3.5f, 6 + gap, 0, 10 + gap, new BitmapColor(225, 155, 45));
                    break;
                case NoseStyle.Beak:
                    p.Triangle(-4, 2, 4, 2, 0, 10, new BitmapColor(240, 175, 60));
                    break;
                case NoseStyle.Small:
                    p.Triangle(-3, 2, 3, 2, 0, 5, new BitmapColor(240, 130, 150));
                    break;
                case NoseStyle.Snake:
                    p.Circle(-3.5f, 2, 1.3f, mouthInk);
                    p.Circle(3.5f, 2, 1.3f, mouthInk);
                    break;
            }

            // Beaked animals have no mouth: the beak does the job.
            switch (mood)
            {
                case var _ when hasBeak:
                    break;
                case var _ when eat is EatPose chewing && species.Nose == NoseStyle.Snake:
                    // Snakes unhinge: a huge gaping jaw.
                    p.Ellipse(0, mouthY + 3, 6 + (chewing.Chew * 8), 2 + (chewing.Chew * 10), new BitmapColor(120, 30, 45));
                    p.Ellipse(0, mouthY + 5 + (chewing.Chew * 5), 3 + (chewing.Chew * 4), 1 + (chewing.Chew * 3), new BitmapColor(220, 90, 110));
                    break;
                case var _ when eat is EatPose chewing:
                    p.Ellipse(0, mouthY + 1, 4 + chewing.Chew, 1 + (chewing.Chew * 3.5f), new BitmapColor(110, 40, 55));
                    break;
                case PetMood.Happy:
                    p.Arc(0, mouthY - 3, 7, 20, 140, mouthInk, 2.5f);
                    if (species.Tongue)
                    {
                        p.Ellipse(0, mouthY + 6, 3.5f, 4, new BitmapColor(240, 110, 130)); // tongue
                    }

                    break;
                case PetMood.Sad:
                case PetMood.Hungry:
                    p.Arc(0, mouthY + 6, 7, 210, 120, mouthInk, 2.5f);
                    break;
                case PetMood.Asleep:
                    p.Circle(0, mouthY + 1, 2, mouthInk);
                    break;
                default:
                    p.Line(-5, mouthY, 5, mouthY, mouthInk, 2.5f);
                    break;
            }

            if (species.Whiskers)
            {
                var whisker = IsDark(mouthArea) && breed.Muzzle == null ? new BitmapColor(220, 220, 230, 180) : new BitmapColor(30, 30, 40, 150);
                var reach = species.Id == "cat" ? 31 : 26;
                p.Line(-12, 6, -reach, 3, whisker, 1);
                p.Line(-12, 9, -reach, 11, whisker, 1);
                p.Line(12, 6, reach, 3, whisker, 1);
                p.Line(12, 9, reach, 11, whisker, 1);
            }

            // Snakes flick a forked tongue while awake.
            if (species.Nose == NoseStyle.Snake && mood != PetMood.Asleep && eat == null && frame % 4 < 2)
            {
                var red = new BitmapColor(220, 40, 60);
                var top = mouthY + 3;
                p.Line(0, top, 0, top + 9, red, 2);
                p.Line(0, top + 9, -3.5f, top + 14, red, 1.6f);
                p.Line(0, top + 9, 3.5f, top + 14, red, 1.6f);
            }

            // Cheeks.
            if (mood == PetMood.Happy || reacting || eat != null)
            {
                p.Circle(-19, 4, 4, Blush);
                p.Circle(19, 4, 4, Blush);
            }
        }

        // ---------------------------------------------------------------- eating

        // Each animal eats its own food its own way. ms is the time since the first bite and
        // progress runs 0 -> 1 over the meal; the pet key redraws every ~120 ms meanwhile.
        private static void DrawEating(BitmapBuilder b, Single k, Species species, Breed breed, PetMood mood, Int32 frame, Double ms, Double progress)
        {
            var s = species.Scale;
            var t = (Single)progress;
            Single Wave(Double periodMs) => (Single)Math.Abs(Math.Sin(ms / periodMs * Math.PI));
            Single Swing(Double periodMs) => (Single)Math.Sin(ms / periodMs * Math.PI);

            var hx = 50f;
            var hy = species.HeadY;
            var pose = new EatPose(Wave(140));
            Action<Pen> front = null; // props drawn over the face

            switch (species.Food)
            {
                case Food.Fish:
                    // Cat: nibbles the fish away, then licks its lips.
                    if (t < 0.75f)
                    {
                        var left = 1 - (t / 0.75f * 0.85f);
                        front = p =>
                        {
                            DrawFood(b, k, hx + (11 * s), hy + (18 * s), Food.Fish, 0.8f * left * s);
                            p.Circle(-6, 22 + (Single)(ms / 25 % 12), 1.2f, new BitmapColor(130, 180, 230));
                        };
                    }
                    else
                    {
                        pose = new EatPose(0.35f);
                        front = p => p.Ellipse(5 * Swing(220), 13, 3.2f, 2.6f, new BitmapColor(240, 110, 130));
                    }

                    break;

                case Food.Bone:
                    // Dog: shakes its head side to side, gnawing the bone.
                    hx += 3.5f * Swing(90);
                    front = _ => DrawFood(b, k, hx, hy + (14 * s), Food.Bone, 0.8f * s);
                    break;

                case Food.Carrot:
                    // Bunny: quick nibbles, the carrot getting shorter in little steps.
                    pose = new EatPose(Wave(70));
                    var bites = (Int32)(t * 7);
                    var carrot = 0.9f * (1 - (bites / 7f));
                    front = p =>
                    {
                        if (carrot > 0.02f)
                        {
                            DrawFood(b, k, hx + (16 * s), hy + (16 * s), Food.Carrot, carrot * s);
                        }

                        p.Circle(-7 + (bites % 3 * 4), 22 + (Single)(ms / 20 % 10), 1.3f, new BitmapColor(245, 140, 40));
                    };
                    break;

                case Food.Seeds:
                    // Hamster: stuffs seeds into alternating cheeks, which swell as it goes.
                    const Int32 seeds = 5;
                    var seed = Math.Min(seeds - 1, (Int32)(t * seeds));
                    var u = (t * seeds) - seed; // 0 -> 1 for the current seed
                    var side = seed % 2 == 0 ? -1 : 1;
                    pose = new EatPose(Wave(110), CheekPuff: t);
                    front = p =>
                    {
                        if (t < 0.97f)
                        {
                            var sx = side * 18 * u;
                            var sy = 24 - (16 * u);
                            DrawFood(b, k, hx + (sx * s), hy + (sy * s), Food.Seeds, 0.45f * (1 - (u * 0.6f)) * s);
                        }
                    };
                    break;

                case Food.Flakes:
                    // Fish: flakes drift down and get gulped; bubbles rise from the mouth.
                    pose = new EatPose(Wave(180));
                    front = p =>
                    {
                        var colors = new[] { new BitmapColor(245, 120, 60), new BitmapColor(250, 205, 60), new BitmapColor(120, 200, 90) };
                        for (var i = 0; i < 6; i++)
                        {
                            var start = i * 0.12f;
                            var f = (t - start) / 0.35f; // each flake takes 35% of the meal to fall
                            if (f < 0 || f > 1)
                            {
                                continue;
                            }

                            var fx = ((i % 2 == 0 ? -1 : 1) * (20 - (i * 2)) * (1 - f)) + (Swing(300 + (i * 40)) * 3 * (1 - f));
                            var fy = -48 + (58 * f);
                            p.Rect(fx - 2, fy - 2, 4, 4, colors[i % colors.Length]);
                        }

                        var rise = (Single)(ms / 12 % 36);
                        DrawBubble(b, k, hx + (4 * s), hy + ((8 - rise) * s), 2.5f + (rise / 12));
                    };
                    break;

                case Food.Honey:
                    // Bear: licks honey from the pot, its muzzle getting stickier.
                    pose = new EatPose(0.5f + (0.3f * Wave(300)));
                    front = p =>
                    {
                        DrawFood(b, k, hx + (31 * s), hy + (20 * s), Food.Honey, 0.5f * s);
                        var honey = new BitmapColor(250, 190, 40, 220);
                        p.Ellipse(0, 15, 4 + (7 * t), 2 + (3 * t), honey);
                        p.Ellipse(-6 * t, 18 + (2 * t), 1.5f + t, 2 + (2 * t), honey); // drip
                        p.Ellipse(6 * Swing(250), 14, 3, 2.6f, new BitmapColor(240, 110, 130));
                    };
                    break;

                case Food.Worm:
                    // Bird: pecks up and down, slurping a dangling worm shorter.
                    hy += 4 * Wave(200);
                    pose = new EatPose(0.4f + (0.6f * Wave(200)));
                    var length = (Int32)(9 * (1 - t));
                    front = p =>
                    {
                        for (var i = 0; i < length; i++)
                        {
                            var wx = 2.5f * (Single)Math.Sin((i * 0.9) + (ms / 90));
                            p.Circle(wx, 13 + (i * 3), 2.6f, new BitmapColor(240, 140, 160));
                        }
                    };
                    break;

                case Food.Egg:
                    // Snake: jaw unhinges, the egg goes in whole, then the bulge slides down the body.
                    if (t < 0.5f)
                    {
                        var into = t / 0.5f;
                        pose = new EatPose(Math.Min(1, 0.4f + into));
                        front = _ => DrawFood(b, k, hx, hy + ((22 - (8 * into)) * s), Food.Egg, 0.55f * (1 - (into * 0.7f)) * s);
                    }
                    else
                    {
                        var along = 0.45f + ((t - 0.5f) / 0.5f * 0.5f);
                        var sway = frame % 2 == 0 ? 0f : 0.5f;
                        pose = new EatPose(0.15f);
                        front = p =>
                        {
                            var x = -40 + (82 * along);
                            var y = 30 + (6 * (Single)Math.Sin((along + (sway / 4)) * Math.PI * 2));
                            var r = 11 - (8 * along);
                            p.Circle(x, y, r + 5, breed.Body);
                            p.Circle(x - 1.5f, y - 2, (r + 5) * 0.35f, new BitmapColor(255, 255, 255, 60));
                        };
                    }

                    break;
            }

            DrawCreature(b, k, hx, hy, s, species, breed, mood, frame, true, pose);
            front?.Invoke(new Pen(b, k, hx, hy, s));
        }

        // A snake's body: a tapering wave of overlapping circles curled under the head,
        // thick on the left where it meets the head and thin at the tail tip on the right.
        // It sways a little with the animation frame.
        private static void DrawCoil(Pen p, Breed breed, Int32 frame)
        {
            const Int32 segments = 22;
            var sway = frame % 2 == 0 ? 0f : 0.5f;
            var rim = IsDark(breed.Body) ? new BitmapColor(255, 255, 255, 70) : (BitmapColor?)null;

            for (var pass = rim == null ? 1 : 0; pass < 2; pass++)
            {
                for (var i = segments; i >= 0; i--)
                {
                    var t = i / (Single)segments;
                    var x = -40 + (82 * t);
                    var y = 30 + (6 * (Single)Math.Sin((t + sway / 4) * Math.PI * 2));
                    var r = 11 - (8 * t);

                    if (pass == 0)
                    {
                        p.Circle(x, y, r + 1.5f, rim.Value);
                    }
                    else
                    {
                        var banded = breed.Pattern == CoatPattern.Bands && i % 4 == 1;
                        p.Circle(x, y, r, banded ? breed.Accent : breed.Body);
                    }
                }
            }
        }

        private static Boolean IsDark(BitmapColor c) => ((0.299 * c.R) + (0.587 * c.G) + (0.114 * c.B)) < 80;

        // Maps creature coordinates to pixels and adds the shapes BitmapBuilder lacks.
        private readonly struct Pen
        {
            private readonly BitmapBuilder _b;
            private readonly Single _k;
            private readonly Single _cx;
            private readonly Single _cy;
            private readonly Single _s;

            public Pen(BitmapBuilder b, Single k, Single cx, Single cy, Single scale)
            {
                this._b = b;
                this._k = k;
                this._cx = cx;
                this._cy = cy;
                this._s = scale;
            }

            private Single X(Single x) => (this._cx + (x * this._s)) * this._k;
            private Single Y(Single y) => (this._cy + (y * this._s)) * this._k;
            private Single L(Single v) => v * this._s * this._k;

            public void Circle(Single x, Single y, Single r, BitmapColor c) => this._b.FillCircle(this.X(x), this.Y(y), this.L(r), c);

            public void Ring(Single x, Single y, Single r, BitmapColor c, Single w) =>
                this._b.DrawArc((Int32)this.X(x), (Int32)this.Y(y), (Int32)this.L(r), 0, 360, c, Math.Max(1, this.L(w)));

            public void Rect(Single x, Single y, Single w, Single h, BitmapColor c) =>
                this._b.FillRectangle((Int32)this.X(x), (Int32)this.Y(y), Math.Max(1, (Int32)this.L(w)), Math.Max(1, (Int32)this.L(h)), c);

            public void Line(Single x1, Single y1, Single x2, Single y2, BitmapColor c, Single w) =>
                this._b.DrawLine(this.X(x1), this.Y(y1), this.X(x2), this.Y(y2), c, Math.Max(1, this.L(w)));

            public void Arc(Single x, Single y, Single r, Single start, Single sweep, BitmapColor c, Single w) =>
                this._b.DrawArc((Int32)this.X(x), (Int32)this.Y(y), (Int32)this.L(r), start, sweep, c, Math.Max(1, this.L(w)));

            // Filled ellipse, drawn as horizontal scanlines.
            public void Ellipse(Single x, Single y, Single rx, Single ry, BitmapColor c)
            {
                Single px = this.X(x), py = this.Y(y), prx = this.L(rx), pry = this.L(ry);
                for (var dy = -pry; dy <= pry; dy += 1)
                {
                    var half = prx * (Single)Math.Sqrt(Math.Max(0, 1 - (dy * dy / (pry * pry))));
                    this._b.DrawLine(px - half, py + dy, px + half, py + dy, c, 1.5f);
                }
            }

            // Filled triangle, drawn as horizontal scanlines.
            public void Triangle(Single x1, Single y1, Single x2, Single y2, Single x3, Single y3, BitmapColor c)
            {
                var pts = new[] { (X: this.X(x1), Y: this.Y(y1)), (X: this.X(x2), Y: this.Y(y2)), (X: this.X(x3), Y: this.Y(y3)) };
                Array.Sort(pts, (a, b) => a.Y.CompareTo(b.Y));
                var (top, mid, bottom) = (pts[0], pts[1], pts[2]);

                static Single At((Single X, Single Y) a, (Single X, Single Y) b, Single y) =>
                    Math.Abs(b.Y - a.Y) < 0.001f ? a.X : a.X + ((b.X - a.X) * (y - a.Y) / (b.Y - a.Y));

                for (var y = top.Y; y <= bottom.Y; y += 1)
                {
                    var xa = At(top, bottom, y);
                    var xb = y < mid.Y ? At(top, mid, y) : At(mid, bottom, y);
                    this._b.DrawLine(Math.Min(xa, xb), y, Math.Max(xa, xb), y, c, 1.5f);
                }
            }
        }

        // ---------------------------------------------------------------- props

        private static String MoodText(PetMood mood) => mood switch
        {
            PetMood.Happy => "happy",
            PetMood.Okay => "okay",
            PetMood.Sad => "lonely",
            PetMood.Hungry => "hungry",
            PetMood.Tired => "sleepy",
            PetMood.Dirty => "stinky",
            PetMood.Asleep => "asleep",
            _ => "",
        };

        private static void DrawReaction(BitmapBuilder b, String reaction, Int32 frame, Single k)
        {
            Single S(Single v) => v * k;
            var rise = frame % 2 * 3;

            switch (reaction)
            {
                case "heart":
                    DrawHeart(b, k, 84, 20 - rise, 7);
                    DrawHeart(b, k, 16, 26 - rise, 5);
                    break;
                case "ball":
                    DrawToy(b, k, 83, 22 - (rise * 2), PetState.Species.Toy, 0.45f);
                    break;
                case "bubbles":
                    DrawBubble(b, k, 16, 30 - (rise * 2), 6);
                    DrawBubble(b, k, 84, 22 - (rise * 2), 7);
                    DrawBubble(b, k, 76, 8 + rise, 4);
                    DrawBubble(b, k, 24, 12 + rise, 4);
                    DrawBubble(b, k, 86, 52 - rise, 5);
                    break;
                case "full":
                case "tired":
                case "clean":
                case "!":
                    var text = reaction switch
                    {
                        "!" => "!",
                        "full" => "full!",
                        "clean" => "clean!",
                        _ => "zzz..",
                    };
                    b.DrawText(text, (Int32)S(56), (Int32)S(2), (Int32)S(44), (Int32)S(18), BitmapColor.White, (Int32)S(13));
                    break;
            }
        }

        private static void DrawBubble(BitmapBuilder b, Single k, Single x, Single y, Single r)
        {
            b.FillCircle(x * k, y * k, r * k, new BitmapColor(200, 240, 255, 90));
            b.DrawCircle(x * k, y * k, r * k, Bubble);
            b.FillCircle((x - (r * 0.35f)) * k, (y - (r * 0.35f)) * k, Math.Max(1, r * 0.25f * k), BitmapColor.White);
        }

        // Mud smudges that build up as cleanliness drops, plus stink lines once it's properly dirty.
        // Positions are relative to the head centre, like DrawCreature's.
        private static void DrawGrime(BitmapBuilder b, Single k, Single cx, Single cy, Single scale, Double cleanliness, Boolean stinky, Int32 frame)
        {
            Single X(Single v) => (cx + (v * scale)) * k;
            Single Y(Single v) => (cy + (v * scale)) * k;
            Single L(Single v) => v * scale * k;

            var smudges = new (Single X, Single Y, Single R)[] { (-16, 14, 5), (17, -15, 4), (10, 20, 4.5f), (-21, -10, 3.5f), (2, -24, 3) };
            var count = cleanliness >= 55 ? 0 : Math.Min(smudges.Length, 1 + (Int32)((55 - cleanliness) / 11));
            var mud = new BitmapColor(115, 85, 50, 170);
            for (var i = 0; i < count; i++)
            {
                var s = smudges[i];
                b.FillCircle(X(s.X), Y(s.Y), L(s.R), mud);
                b.FillCircle(X(s.X + (s.R * 0.8f)), Y(s.Y + (s.R * 0.4f)), L(s.R * 0.55f), mud);
            }

            if (!stinky)
            {
                return;
            }

            // Wavy green stink lines rising beside the head.
            var stink = new BitmapColor(160, 200, 90, 220);
            var lift = frame % 2 * 2;
            foreach (var baseX in new[] { -40f, 36f })
            {
                for (var w = 0; w < 2; w++)
                {
                    var x0 = baseX + (w * 6);
                    var y0 = -20f - lift;
                    for (var seg = 0; seg < 4; seg++)
                    {
                        var dx = seg % 2 == 0 ? 3f : -3f;
                        b.DrawLine(X(x0), Y(y0 - (seg * 5)), X(x0 + dx), Y(y0 - ((seg + 1) * 5)), stink, Math.Max(1, L(1.8f)));
                        x0 += dx;
                    }
                }
            }
        }

        private static void DrawTub(BitmapBuilder b, Single k, Single x, Single y)
        {
            Single S(Single v) => v * k;
            var tub = new BitmapColor(235, 240, 248);
            var water = new BitmapColor(90, 190, 235);

            // Bubbles piled above the rim.
            DrawBubble(b, k, x - 12, y - 6, 7);
            DrawBubble(b, k, x + 1, y - 10, 8);
            DrawBubble(b, k, x + 13, y - 5, 6);

            // Water line, tub body with a rounded bottom, rim, and feet.
            b.FillRectangle((Int32)S(x - 22), (Int32)S(y - 1), (Int32)S(44), (Int32)S(3), water);
            b.FillRectangle((Int32)S(x - 22), (Int32)S(y + 2), (Int32)S(44), (Int32)S(10), tub);
            b.FillCircle(S(x - 13), S(y + 11), S(9), tub);
            b.FillCircle(S(x + 13), S(y + 11), S(9), tub);
            b.FillRectangle((Int32)S(x - 13), (Int32)S(y + 10), (Int32)S(26), (Int32)S(10), tub);
            b.FillRectangle((Int32)S(x - 25), (Int32)S(y - 1), (Int32)S(50), (Int32)S(3), new BitmapColor(200, 208, 222));
            b.FillRectangle((Int32)S(x - 16), (Int32)S(y + 19), (Int32)S(4), (Int32)S(5), new BitmapColor(200, 208, 222));
            b.FillRectangle((Int32)S(x + 12), (Int32)S(y + 19), (Int32)S(4), (Int32)S(5), new BitmapColor(200, 208, 222));
        }

        private static void DrawHeart(BitmapBuilder b, Single k, Single x, Single y, Single r)
        {
            Single S(Single v) => v * k;
            b.FillCircle(S(x - (r * 0.5f)), S(y), S(r * 0.6f), Heart);
            b.FillCircle(S(x + (r * 0.5f)), S(y), S(r * 0.6f), Heart);
            for (var i = 0f; i <= r; i += 0.5f)
            {
                var half = (r * 1.05f) - i;
                b.DrawLine(S(x - half), S(y + i), S(x + half), S(y + i), Heart, S(1));
            }
        }

        private static BitmapColor C(Int32 r, Int32 g, Int32 b) => new BitmapColor(r, g, b);

        // Each animal's food, about 44 units across, centred on (x, y) in key coordinates.
        private static void DrawFood(BitmapBuilder b, Single k, Single x, Single y, Food food, Single scale = 1f)
        {
            var p = new Pen(b, k, x, y, scale);
            switch (food)
            {
                case Food.Fish:
                    p.Triangle(8, 0, 22, -11, 22, 11, C(95, 145, 205));
                    p.Ellipse(-4, 0, 15, 9, C(130, 180, 230));
                    p.Arc(-8, 0, 6, 300, 120, C(80, 125, 185), 2);
                    p.Circle(-12, -2, 2, Ink);
                    break;

                case Food.Bone:
                    var bone = C(240, 232, 215);
                    p.Rect(-13, -4, 26, 8, bone);
                    p.Circle(-14, -5, 5.5f, bone);
                    p.Circle(-14, 5, 5.5f, bone);
                    p.Circle(14, -5, 5.5f, bone);
                    p.Circle(14, 5, 5.5f, bone);
                    break;

                case Food.Carrot:
                    var leaf = C(90, 185, 80);
                    p.Triangle(-2, -9, -10, -22, 1, -11, leaf);
                    p.Triangle(-1, -9, 0, -25, 3, -10, leaf);
                    p.Triangle(1, -9, 10, -21, 3, -10, leaf);
                    p.Triangle(-8, -9, 8, -9, 0, 22, C(245, 140, 40));
                    p.Line(-5, -2, -1, -2, C(205, 105, 25), 1.5f);
                    p.Line(1, 6, 4, 6, C(205, 105, 25), 1.5f);
                    p.Line(-3, 12, 0, 12, C(205, 105, 25), 1.5f);
                    break;

                case Food.Seeds:
                    foreach (var (sx, sy) in new[] { (-12f, 4f), (0f, -4f), (12f, 4f) })
                    {
                        p.Ellipse(sx, sy, 6.5f, 12, C(225, 225, 230));
                        p.Ellipse(sx, sy, 5, 10.5f, C(85, 85, 95));
                        p.Line(sx, sy - 8, sx, sy + 8, C(225, 225, 230), 1.6f);
                    }

                    break;

                case Food.Flakes:
                    var flakes = new[] { C(245, 120, 60), C(250, 205, 60), C(120, 200, 90), C(235, 80, 80) };
                    var spots = new[] { (-14f, -8f), (-4f, -14f), (8f, -10f), (15f, -2f), (-10f, 4f), (2f, 0f), (11f, 9f), (-3f, 13f), (-15f, 14f), (6f, 18f) };
                    for (var i = 0; i < spots.Length; i++)
                    {
                        p.Rect(spots[i].Item1 - 2.5f, spots[i].Item2 - 2.5f, 5, 5, flakes[i % flakes.Length]);
                    }

                    break;

                case Food.Honey:
                    var honey = C(250, 190, 40);
                    p.Ellipse(0, 6, 16, 14, C(200, 130, 60));
                    p.Rect(-11, -10, 22, 6, C(170, 100, 45));
                    p.Ellipse(0, -10, 12, 3.5f, honey);
                    p.Ellipse(-6, -3, 2.5f, 6, honey);
                    p.Ellipse(4, -5, 2, 3.5f, honey);
                    p.Rect(-9, 4, 18, 7, C(245, 225, 160));
                    break;

                case Food.Worm:
                    var worm = C(240, 140, 160);
                    for (var i = 0; i <= 12; i++)
                    {
                        var wx = -18 + (i * 3);
                        p.Circle(wx, 6 * (Single)Math.Sin(i * 0.8), 4.5f, worm);
                    }

                    p.Circle(18, (Single)(6 * Math.Sin(12 * 0.8)) - 1, 1.3f, Ink);
                    break;

                case Food.Egg:
                    p.Ellipse(0, 2, 13, 17, C(250, 245, 232));
                    p.Circle(-5, -4, 1.6f, C(205, 190, 165));
                    p.Circle(4, 4, 1.4f, C(205, 190, 165));
                    p.Circle(-2, 10, 1.4f, C(205, 190, 165));
                    p.Circle(6, -8, 1.2f, C(205, 190, 165));
                    break;
            }
        }

        // Each animal's toy, about 44 units across, centred on (x, y) in key coordinates.
        private static void DrawToy(BitmapBuilder b, Single k, Single x, Single y, Toy toy, Single scale = 1f)
        {
            var p = new Pen(b, k, x, y, scale);
            switch (toy)
            {
                case Toy.Yarn:
                    var strand = C(250, 150, 175);
                    p.Line(10, 12, 18, 18, C(220, 80, 110), 2);
                    p.Line(18, 18, 14, 22, C(220, 80, 110), 2);
                    p.Circle(0, 0, 16, C(220, 80, 110));
                    p.Arc(-4, 4, 11, 250, 140, strand, 2);
                    p.Arc(5, -3, 10, 120, 140, strand, 2);
                    p.Arc(0, 0, 7, 0, 160, strand, 2);
                    break;

                case Toy.TennisBall:
                    p.Circle(0, 0, 16, C(205, 230, 70));
                    p.Arc(-17, 0, 12, 300, 120, BitmapColor.White, 2.5f);
                    p.Arc(17, 0, 12, 120, 120, BitmapColor.White, 2.5f);
                    break;

                case Toy.WillowBall:
                    var weave = C(160, 115, 65);
                    p.Circle(0, 0, 16, C(215, 175, 115));
                    p.Line(-11, -11, 11, 11, weave, 2.5f);
                    p.Line(-11, 11, 11, -11, weave, 2.5f);
                    p.Line(0, -16, 0, 16, weave, 2.5f);
                    p.Line(-16, 0, 16, 0, weave, 2.5f);
                    p.Ring(0, 0, 16, weave, 2);
                    break;

                case Toy.Wheel:
                    var metal = C(170, 180, 195);
                    p.Line(0, 0, -10, 22, C(120, 130, 145), 3);
                    p.Line(0, 0, 10, 22, C(120, 130, 145), 3);
                    p.Ring(0, 0, 17, metal, 3.5f);
                    for (var a = 0; a < 180; a += 45)
                    {
                        var rad = a * Math.PI / 180;
                        var dx = (Single)(Math.Cos(rad) * 16);
                        var dy = (Single)(Math.Sin(rad) * 16);
                        p.Line(-dx, -dy, dx, dy, metal, 1.5f);
                    }

                    p.Circle(0, 0, 3, C(120, 130, 145));
                    break;

                case Toy.Castle:
                    var stone = C(175, 170, 190);
                    p.Rect(-15, -6, 30, 24, stone);
                    p.Rect(-15, -13, 7, 8, stone);
                    p.Rect(-3.5f, -13, 7, 8, stone);
                    p.Rect(8, -13, 7, 8, stone);
                    p.Ellipse(0, 10, 5, 6, C(70, 60, 85));
                    p.Rect(-5, 10, 10, 8, C(70, 60, 85));
                    p.Rect(-11, 0, 4, 4, C(70, 60, 85));
                    p.Rect(7, 0, 4, 4, C(70, 60, 85));
                    break;

                case Toy.BeachBall:
                    p.Circle(0, 0, 16, BitmapColor.White);
                    p.Ellipse(-9, 0, 5, 14, C(235, 70, 70));
                    p.Ellipse(9, 0, 5, 14, C(60, 130, 235));
                    p.Ellipse(0, 0, 3.5f, 16, C(250, 205, 50));
                    p.Circle(0, -1, 3, BitmapColor.White);
                    break;

                case Toy.Bell:
                    var gold = C(245, 200, 60);
                    p.Ring(0, -17, 3.5f, gold, 2);
                    p.Ellipse(0, -2, 12, 13, gold);
                    p.Rect(-12, -2, 24, 10, gold);
                    p.Rect(-15, 7, 30, 4, C(220, 170, 40));
                    p.Circle(0, 13, 3.5f, C(200, 150, 30));
                    p.Ellipse(-5, -5, 2, 5, C(255, 235, 150));
                    break;

                case Toy.Log:
                    var bark = C(140, 95, 55);
                    p.Rect(-18, -10, 32, 20, bark);
                    p.Ellipse(-18, 0, 5, 10, bark);
                    p.Ellipse(14, 0, 6, 10, C(205, 165, 115));
                    p.Ellipse(14, 0, 3.5f, 6.5f, C(70, 45, 25));
                    p.Line(-14, -4, 2, -4, C(110, 70, 40), 1.5f);
                    p.Line(-10, 4, 6, 4, C(110, 70, 40), 1.5f);
                    break;
            }
        }

        private static void DrawMoon(BitmapBuilder b, Single k, Single x, Single y)
        {
            Single S(Single v) => v * k;
            b.FillCircle(S(x), S(y), S(20), new BitmapColor(255, 225, 120));
            b.FillCircle(S(x + 9), S(y - 7), S(17), Background); // bite out of it to make a crescent
            if (PetState.IsAsleep)
            {
                b.DrawText("Zz", (Int32)S(x + 4), (Int32)S(y - 4), (Int32)S(24), (Int32)S(18), Label, (Int32)S(12));
            }
        }


        private static void DrawBar(BitmapBuilder b, Single k, Single y, Double value, BitmapColor color)
        {
            var left = (Int32)(14 * k);
            var width = (Int32)(72 * k);
            var height = Math.Max(3, (Int32)(7 * k));
            var top = (Int32)(y * k);
            b.FillRectangle(left, top, width, height, BarTrack);
            var filled = (Int32)(width * Math.Clamp(value, 0, 100) / 100.0);
            if (filled > 0)
            {
                b.FillRectangle(left, top, filled, height, value < 25 ? new BitmapColor(240, 70, 70) : color);
            }
        }
    }
}
