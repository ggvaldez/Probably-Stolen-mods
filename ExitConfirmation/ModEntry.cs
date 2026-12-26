using System;
using HarmonyLib;

namespace ExitConfirmation
{
    public sealed class ModEntry : IMod
    {
        public void Init(ModManifest manifest)
        {
            ExitGuard.Log = new ModLog(manifest);
        }

        public void OnEnable()
        {
            ExitGuard.Enabled = true;
            ExitGuard.Log.Log("Confirmation enabled for Main Menu and Exit Game.");
        }

        public void OnDisable()
        {
            ExitGuard.Enabled = false;
            ExitGuard.CancelPending();
        }
    }

    internal enum Destination { MainMenu, Desktop }

    internal static class ExitGuard
    {
        internal static ModLog Log;
        internal static bool Enabled;
        private static EscapeUIManager approvedOwner;
        private static Destination approvedDestination;
        private static MenuConfirmation pendingDialog;
        private static EscapeUIManager pendingOwner;
        private static Action cancelPending;

        internal static bool BeforeExit(EscapeUIManager owner, Destination destination)
        {
            if (!Enabled || (approvedOwner == owner && approvedOwner != null && approvedDestination == destination))
                return true;

            if (pendingDialog != null && pendingDialog.IsOpen)
                return false;
            var dialog = MenuConfirmation.Create(owner);
            if (dialog == null)
            {
                Log?.Warning("Cannot open the confirmation dialog. Exit was cancelled; try again when the UI is ready.");
                return false;
            }

            bool consumed = false;
            pendingDialog = dialog;
            pendingOwner = owner;
            cancelPending = () => consumed = true;
            string action = destination == Destination.MainMenu ? "Return to Main Menu" : "Exit Game";
            dialog.OpenPanel(
                "Progress since your last save will be lost.\n\n" + action + "?",
                action, "Cancel",
                () =>
                {
                    if (consumed || !Enabled || owner == null)
                        return;
                    consumed = true;
                    dialog.Close();
                    pendingOwner = null;
                    pendingDialog = null;
                    cancelPending = null;
                    approvedOwner = owner;
                    approvedDestination = destination;
                    try
                    {
                        if (destination == Destination.MainMenu)
                            owner.OnMainMenu();
                        else
                            owner.OnExit();
                    }
                    finally
                    {
                        approvedOwner = null;
                    }
                },
                () =>
                {
                    if (consumed)
                        return;
                    consumed = true;
                    dialog.Close();
                    pendingOwner = null;
                    pendingDialog = null;
                    cancelPending = null;
                });
            return false;
        }

        internal static void OnMenuClosed(EscapeUIManager owner)
        {
            if (pendingOwner == owner)
                CancelPending();
        }

        internal static void CancelPending()
        {
            cancelPending?.Invoke();
            cancelPending = null;
            if (pendingDialog != null)
                pendingDialog.Close();
            pendingDialog = null;
            pendingOwner = null;
            approvedOwner = null;
        }
    }


    [HarmonyPatch(typeof(EscapeUIManager), nameof(EscapeUIManager.CloseEscapeMenu))]
    internal static class CloseMenuPatch
    {
        private static void Prefix(EscapeUIManager __instance) => ExitGuard.OnMenuClosed(__instance);
    }

    // The loader applies and removes these patches using this mod's Harmony owner.
    [HarmonyPatch(typeof(EscapeUIManager), nameof(EscapeUIManager.OnMainMenu))]
    internal static class MainMenuPatch
    {
        private static bool Prefix(EscapeUIManager __instance) => ExitGuard.BeforeExit(__instance, Destination.MainMenu);
    }

    [HarmonyPatch(typeof(EscapeUIManager), nameof(EscapeUIManager.OnExit))]
    internal static class ExitGamePatch
    {
        private static bool Prefix(EscapeUIManager __instance) => ExitGuard.BeforeExit(__instance, Destination.Desktop);
    }
}
