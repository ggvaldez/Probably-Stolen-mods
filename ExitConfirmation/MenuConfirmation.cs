using System;

namespace ExitConfirmation
{
    // Use the game's existing popup; no custom background or cloned menu controls.
    internal sealed class MenuConfirmation
    {
        private readonly GenericConfirmationUIManager dialog;
        internal bool IsOpen => dialog != null && dialog.panel != null && dialog.panel.activeSelf;

        private MenuConfirmation(GenericConfirmationUIManager dialog)
        {
            this.dialog = dialog;
        }

        internal static MenuConfirmation Create(EscapeUIManager owner)
        {
            var dialog = GenericConfirmationUIManager.Instance;
            if (owner == null || dialog == null || dialog.panel == null || dialog.panel.activeSelf)
                return null;
            return new MenuConfirmation(dialog);
        }

        internal void OpenPanel(string body, string confirm, string cancel, Action onConfirm, Action onCancel)
        {
            dialog.OpenPanel(body, confirm, cancel, onConfirm, onCancel);
        }

        internal void Close()
        {
            if (dialog != null)
                dialog.ClosePanel();
        }
    }
}
