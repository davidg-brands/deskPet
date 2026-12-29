namespace Loupedeck.DeskPetPlugin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    // "Choose Name" key. Pressing it fills the keypad with 8 names for the current
    // animal (Cotton for a bunny, Scout for a dog...). Picking one renames the pet and closes.
    public class NameMenuFolder : PluginDynamicFolder
    {
        private readonly FolderCloser _closer;

        public NameMenuFolder()
        {
            this.DisplayName = "Choose Name";
            this.GroupName = "Desk Pet";
            this._closer = new FolderCloser(this.Close, this.ButtonActionNamesChanged, "Choose Name");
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
            this._closer.Opened();
            this.ButtonActionNamesChanged();
            return true;
        }

        public override Boolean Deactivate()
        {
            this._closer.Closed();
            return true;
        }

        public override IEnumerable<String> GetButtonPressActionNames(DeviceType deviceType) =>
            NameKeys.For(PetState.Species).Select(this.CreateCommandName);

        public override void RunCommand(String actionParameter)
        {
            if (NameKeys.TryParse(actionParameter, out var name))
            {
                this._closer.CloseThen(() => PetState.SetName(name));
            }
        }

        public override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) =>
            NameKeys.TryParse(actionParameter, out var name) ? name : actionParameter;

        public override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize) =>
            NameKeys.TryParse(actionParameter, out var name) ? NameKeys.Image(name, imageSize) : null;

        // The folder's own key: a name tag with the pet's current initial.
        public override String GetButtonDisplayName(PluginImageSize imageSize) => "Choose Name";

        public override BitmapImage GetButtonImage(PluginImageSize imageSize) => PetArt.DrawNameTag(imageSize, PetState.Name, false);

        private void OnPetChanged(Object sender, EventArgs e) => this._closer.Refresh();
    }
}
