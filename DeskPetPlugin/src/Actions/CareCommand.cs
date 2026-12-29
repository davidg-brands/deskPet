namespace Loupedeck.DeskPetPlugin
{
    using System;

    // Feed, Play, Bath, Sleep/Wake and a Status card, each with its own key image and stat bar.
    public class CareCommand : PluginDynamicCommand
    {
        public const String Feed = "feed";
        public const String Play = "play";
        public const String Bath = "bath";
        public const String Sleep = "sleep";
        public const String Status = "status";

        public CareCommand()
            : base()
        {
            this.AddParameter(Feed, "Feed", "Desk Pet");
            this.AddParameter(Play, "Play", "Desk Pet");
            this.AddParameter(Bath, "Bath", "Desk Pet");
            this.AddParameter(Sleep, "Sleep / Wake", "Desk Pet");
            this.AddParameter(Status, "Status", "Desk Pet");

            PetState.Changed += (_, _) => this.ActionImageChanged();
        }

        protected override void RunCommand(String actionParameter)
        {
            switch (actionParameter)
            {
                case Feed:
                    PetState.Feed();
                    break;
                case Play:
                    PetState.Play();
                    break;
                case Bath:
                    PetState.Bath();
                    break;
                case Sleep:
                    PetState.ToggleSleep();
                    break;
            }
        }

        // The key title; the images carry no words of their own.
        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) => actionParameter switch
        {
            Feed => "Feed",
            Play => "Play",
            Bath => "Bath",
            Sleep => PetState.IsAsleep ? "Wake" : "Sleep",
            Status => "Status",
            _ => actionParameter,
        };

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize) =>
            PetArt.DrawCareKey(imageSize, actionParameter);
    }
}
