using System;
using HarmonyLib;

namespace ContainerStorageTest
{
    public sealed class ModEntry : IMod
    {
        internal static bool Enabled;
        private ModLog log;
        public void Init(ModManifest manifest) { log = new ModLog(manifest); }
        public void OnEnable() { Enabled = true; log.Log("Container storage test enabled."); }
        public void OnDisable() { Enabled = false; log.Log("Container storage test disabled."); }
    }

    [HarmonyPatch(typeof(GameGridInventory), "MayHaveValidInventorySlot")]
    internal static class AdmissionPatch
    {
        internal struct SavedRule
        {
            internal bool Applied;
            internal Func<GameItem, GameInventory, bool> Original;
        }
        private static readonly Func<GameItem, GameInventory, bool> Permit = (item, inventory) => true;

        private static void Prefix(GameGridInventory __instance, GameItem item, out SavedRule __state)
        {
            __state = default;
            if (!ModEntry.Enabled || item == null) return;
            GameItem destination = __instance.GetParentItem();
            if (destination == null || !GeneralHelper.IsItemOwned(destination) || !GeneralHelper.IsItemOwned(item)) return;
            if (!ContainmentRules.Allows(
                destination.identifier,
                item.identifier,
                destination.IsTag("BACKPACK_TAG"),
                item.IsTag("BACKPACK_TAG"),
                item.IsTag("LOCKED_CONTAINER_TAG"),
                destination.modifiedShape?.width ?? 0,
                destination.modifiedShape?.height ?? 0,
                item.modifiedShape?.width ?? 0,
                item.modifiedShape?.height ?? 0)) return;
            // Relax only the destination's admission predicate for this validation call.
            // The original method still checks locks, ancestry, shape and item-side rules.
            __state = new SavedRule { Applied = true, Original = __instance.mayInventoryAddItemFunc };
            __instance.mayInventoryAddItemFunc = Permit;
        }

        private static Exception Finalizer(GameGridInventory __instance, SavedRule __state, Exception __exception)
        {
            if (__state.Applied) __instance.mayInventoryAddItemFunc = __state.Original;
            return __exception;
        }
    }
}
