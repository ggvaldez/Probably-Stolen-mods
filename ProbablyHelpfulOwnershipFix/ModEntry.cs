using HarmonyLib;

namespace ProbablyHelpfulOwnershipFix
{
    public sealed class ModEntry : IMod
    {
        internal static bool Enabled;
        private ModLog log;

        public void Init(ModManifest manifest) { log = new ModLog(manifest); }
        public void OnEnable() { Enabled = true; log?.Log("Probably Helpful ownership fix enabled."); }
        public void OnDisable() { Enabled = false; log?.Log("Probably Helpful ownership fix disabled."); }
    }

    [HarmonyPatch(typeof(ModHelper), "SetItemOwnerShip")]
    internal static class SetItemOwnerShipPatch
    {
        private static void Postfix(GameItem item, bool isOwn)
        {
            if (!ModEntry.Enabled || isOwn || item == null) return;
            foreach (var child in item.FindAllChildItems())
            {
                if (child != null && GeneralHelper.IsItemOwned(child))
                {
                    GeneralHelper.SetItemOwned(child, own: false);
                }
            }
        }
    }
}
