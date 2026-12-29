namespace Loupedeck.DeskPetPlugin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    // "Choose Pet" key. Pressing it takes over the keypad:
    //   page 1: 8 animals
    //   page 2: the chosen animal's breeds
    //   page 3: names for that animal, only when you switched to a different animal
    // Picking a breed for the same animal applies it and closes the menu. The keypad keeps one
    // key for its own navigation, which leaves 8 for us, so there is no Back key of our own.
    public class PetMenuFolder : PluginDynamicFolder
    {
        private const String AnimalPrefix = "animal:";
        private const String BreedPrefix = "breed:";

        // The animal whose breeds are showing, or null on the animal page.
        private Species _browsing;

        // True once a new animal was picked and its names are showing.
        private Boolean _naming;

        private readonly FolderCloser _closer;

        public PetMenuFolder()
        {
            this.DisplayName = "Choose Pet";
            this.GroupName = "Desk Pet";
            this._closer = new FolderCloser(this.Close, this.ButtonActionNamesChanged, "Choose Pet");
        }

        public override PluginDynamicFolderNavigation GetNavigationArea(DeviceType _) => PluginDynamicFolderNavigation.None;

        public override Boolean Load()
        {
            PetState.Changed += this.OnPetChanged;
            return true;
        }

        public override Boolean Unload()
        {
            PetState.Changed -= this.OnPetChanged;
            return true;
        }

        public override Boolean Activate()
        {
            // Open on the animal page, every time.
            this._browsing = null;
            this._naming = false;
            this._closer.Opened();
            this.ButtonActionNamesChanged();
            return true;
        }

        public override Boolean Deactivate()
        {
            this._closer.Closed();
            return true;
        }

        // Every key name is unique across pages (breeds carry their animal, e.g. "breed:bear/panda"),
        // because the service caches key images by name: a hamster "panda" and a bear "panda"
        // sharing one name would show each other's picture.
        public override IEnumerable<String> GetButtonPressActionNames(DeviceType deviceType)
        {
            var keys = this._naming ? NameKeys.For(PetState.Species)
                : this._browsing == null ? PetCatalog.All.Select(s => AnimalPrefix + s.Id)
                : this._browsing.Breeds.Select(b => $"{BreedPrefix}{this._browsing.Id}/{b.Id}");

            return keys.Take(8).Select(this.CreateCommandName);
        }

        public override void RunCommand(String actionParameter)
        {
            if (TryParseAnimal(actionParameter, out var species))
            {
                this._browsing = species;
                this.ButtonActionNamesChanged();
            }
            else if (TryParseBreed(actionParameter, out species, out var breed))
            {
                if (species != PetState.Species)
                {
                    // A new kind of pet deserves a fitting name: offer its names next.
                    PetState.SetPet(species, breed);
                    this._naming = true;
                    this.ButtonActionNamesChanged();
                }
                else
                {
                    this._closer.CloseThen(() => PetState.SetPet(species, breed));
                }
            }
            else if (NameKeys.TryParse(actionParameter, out var name))
            {
                this._closer.CloseThen(() => PetState.SetName(name));
            }
        }

        // Shown wherever Logi uses text instead of (or alongside) the key image.
        public override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize)
        {
            if (TryParseAnimal(actionParameter, out var species))
            {
                return species.Name;
            }

            if (TryParseBreed(actionParameter, out _, out var breed))
            {
                return breed.Name;
            }

            return NameKeys.TryParse(actionParameter, out var name) ? name : actionParameter;
        }

        public override String GetButtonDisplayName(PluginImageSize imageSize) => "Choose Pet";

        public override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize)
        {
            if (TryParseAnimal(actionParameter, out var species))
            {
                var isCurrent = species == PetState.Species;

                // Preview the animal in the breed you already have, otherwise its first breed.
                var preview = isCurrent ? PetState.Breed : species.Breeds[0];
                return PetArt.DrawMenuTile(imageSize, species, preview, isCurrent);
            }

            if (TryParseBreed(actionParameter, out species, out var breed))
            {
                var isCurrent = species == PetState.Species && breed == PetState.Breed;
                return PetArt.DrawMenuTile(imageSize, species, breed, isCurrent);
            }

            if (NameKeys.TryParse(actionParameter, out var name))
            {
                return NameKeys.Image(name, imageSize);
            }

            return null;
        }

        // The folder's own key on the keypad: your pet's portrait, titled "Choose Pet".
        public override BitmapImage GetButtonImage(PluginImageSize imageSize) =>
            PetArt.DrawMenuTile(imageSize, PetState.Species, PetState.Breed, false);

        private static Boolean TryParseAnimal(String parameter, out Species species)
        {
            species = parameter.StartsWith(AnimalPrefix) ? PetCatalog.FindSpecies(parameter.Substring(AnimalPrefix.Length)) : null;
            return species != null;
        }

        private static Boolean TryParseBreed(String parameter, out Species species, out Breed breed)
        {
            species = null;
            breed = null;
            if (!parameter.StartsWith(BreedPrefix))
            {
                return false;
            }

            var parts = parameter.Substring(BreedPrefix.Length).Split('/');
            if (parts.Length != 2)
            {
                return false;
            }

            species = PetCatalog.FindSpecies(parts[0]);
            breed = species.FindBreed(parts[1]);
            return true;
        }

        private void OnPetChanged(Object sender, EventArgs e) => this._closer.Refresh();
    }
}
