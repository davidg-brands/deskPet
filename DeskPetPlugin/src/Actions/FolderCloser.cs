namespace Loupedeck.DeskPetPlugin
{
    using System;
    using System.Threading.Tasks;

    // Closes a menu folder reliably after a final choice.
    //
    // Applying a choice changes the pet, and the folders refresh their keys on every pet change.
    // If that refresh reaches the Logi service right around Close(), the menu can stay open.
    // So: close first, apply the choice, hold off refreshes while the close goes through, and
    // refresh once afterwards so the folder's own key picks up the change.
    internal sealed class FolderCloser
    {
        private static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(800);

        private readonly Action _close;
        private readonly Action _refresh;
        private readonly String _name;
        private Boolean _closing;

        public FolderCloser(Action close, Action refresh, String name)
        {
            this._close = close;
            this._refresh = refresh;
            this._name = name;
        }

        public void Opened()
        {
            this._closing = false;
            PluginLog.Info($"{this._name} menu opened");
        }

        public void Closed() => PluginLog.Info($"{this._name} menu closed");

        public void CloseThen(Action apply)
        {
            this._closing = true;
            PluginLog.Info($"{this._name} menu: choice made, closing");
            this._close();
            apply();

            Task.Delay(Settle).ContinueWith(_ =>
            {
                this._closing = false;
                this._refresh();
            });
        }

        // Call on pet changes instead of refreshing directly.
        public void Refresh()
        {
            if (!this._closing)
            {
                this._refresh();
            }
        }
    }
}
