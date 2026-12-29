namespace Loupedeck.DeskPetPlugin
{
    using System;

    // The pet itself. Put it on a key; press it to give the pet some attention.
    public class PetCommand : PluginDynamicCommand
    {
        public PetCommand()
            : base(displayName: "Desk Pet", description: "Your pet. Press to pet it.", groupName: "Desk Pet")
        {
            PetState.Animate += (_, _) => this.ActionImageChanged();
        }

        protected override void RunCommand(String actionParameter) => PetState.PetIt();

        // The key title under the pet is its name.
        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) => PetState.Name;

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize) =>
            PetArt.DrawPet(imageSize);
    }
}
