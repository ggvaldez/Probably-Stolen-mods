using System;
using System.Collections.Generic;
using HarmonyLib;

namespace BeerBottleConversion
{
    public sealed class ModEntry : IMod
    {
        public void Init(ModManifest manifest) { Conversion.Log = new ModLog(manifest); }
        public void OnEnable() { Conversion.Enabled = true; Conversion.Log.Log("Beer/wine bottle conversion enabled."); }
        public void OnDisable() { Conversion.Enabled = false; }
    }

    internal static class Conversion
    {
        internal static ModLog Log;
        internal static bool Enabled;
        internal static string ActionLabel(GameItem item) => item.identifier == "wine_bottle"
            ? "Convert to Empty Beer Bottle" : "Convert to Wine Bottle";
        // Finished wine retains its native Drink/Empty action. Only the idle wine
        // bottle's unused activation row is reused by this mod.
        internal static bool IsBottle(GameItem item) => Enabled && item != null &&
            (item.identifier == "empty_beer_bottle" || (item.identifier == "wine_bottle" &&
                item.GetTagReadonly("WINE_CONTAINER_STATE").GetInt() == 0));
        internal static bool ContentsAreEmpty(GameItem item)
        {
            if (item.identifier == "wine_bottle" &&
                (item.GetTagReadonly("WINE_CONTAINER_STATE").GetInt() != 0 ||
                 item.contentWindow == null || !WaterHelper.IsEmpty(item)))
                return false;

            // Do not replace a container being viewed: its open controls and drag
            // handlers can still refer to its ingredient inventory after replacement.
            if (item.contentWindow != null && item.contentWindow.IsVisible())
                return false;

            var pending = new Stack<GraphNodeStorage>();
            var seen = new HashSet<GraphNodeStorage>();
            pending.Push(item);
            if (item.contentWindow != null)
                pending.Push(item.contentWindow);
            while (pending.Count > 0)
            {
                var node = pending.Pop();
                if (node == null || !seen.Add(node)) continue;
                if (node is GameItem childItem && childItem != item)
                    return false;
                // Read inventory membership directly instead of assuming the generic
                // graph helper can discover every machine-panel ingredient.
                if (node is GameInventory inventory && inventory.childItems.Count > 0)
                    return false;
                foreach (var child in node.children)
                    pending.Push(child);
            }
            // Also examine hidden controls: machinery panels can retain rendered
            // inventories even when their graph links do not expose those contents.
            if (item.contentWindow?.handler != null)
            {
                foreach (var node in item.contentWindow.handler.GetComponentsInChildren<TreeNodeRender>(true))
                {
                    if (node.element is GameInventory inventory && inventory.childItems.Count > 0)
                        return false;
                    if (node.element is GameItem childItem && childItem != item)
                        return false;
                }
            }
            return true;
        }

        private static void Retire(GameItem item)
        {
            item.CloseContentWindow(includeChildren: true);
            item.SetContentWindow(null);
            item.Destroy();
        }

        internal static bool CanConvert(GameItem item)
        {
            return IsBottle(item) && item.unitCount > 0 && item.parentInventory != null &&
                GeneralHelper.IsItemEffectivelyOwned(item) && !GeneralHelper.IsDisplayOnly(item) &&
                !GeneralHelper.IsItemLocked(item) && !ItemPinHelper.IsPinned(item) &&
                !item.forceDisableActivate && !NegociationUIManager.IsTradeLocked() &&
                item.MayRemove() && item.MaxNumRemove() >= 1 && ContentsAreEmpty(item);
        }

        internal static bool TryConvert(GameItem source)
        {
            if (!CanConvert(source)) return false;
            var inventory = source.parentInventory;
            var originalShape = source.modifiedShape.Clone();
            int originalCount = source.unitCount;
            GameItem replacement = null;
            bool removed = false;
            bool committed = false;
            try
            {
                replacement = DirectoryMaster.Item(source.identifier == "wine_bottle" ? "empty_beer_bottle" : "wine_bottle");
                if (replacement == null) throw new InvalidOperationException("Replacement bottle item is unavailable.");
                replacement.EnableTag("IS_OWNED_TAG");
                if (StolenHelper.IsStolenItem(source))
                    StolenHelper.SetHeat(replacement, source.GetTagReadonly("STOLEN_VALUE_INT").GetInt());
                // Recheck after item creation in case another mod changed the source.
                if (!CanConvert(source)) return false;
                // Free a single bottle's footprint, but keep the original available for rollback.
                if (source.unitCount == 1)
                {
                    if (!inventory.Expel(source)) return false;
                    removed = true;
                }
                var preferredShape = new GridShapeBuilder(replacement.modifiedShape).SetTransform(originalShape).Build();
                var slot = inventory.TryInventorySlot(replacement, preferredShape);
                if (slot == null || !slot.IsValid())
                    slot = inventory.TryInventorySlot(replacement, (GridShape)null);
                if (slot == null || !slot.IsValid() || slot.TryAcceptOnce(1) != 1)
                {
                    Notify("There is not enough space for the replacement bottle in this inventory. Your original bottle has not been converted.");
                    return false;
                }
                if (!removed)
                    Retire(source.GetSplitItem(1));
                committed = true;
                if (removed) Retire(source);
                replacement.Validate();
                return true;
            }
            catch (Exception error)
            {
                Log?.Error(error);
                Notify("The bottle could not be converted. Check the mod log for details.");
                return false;
            }
            finally
            {
                if (!committed)
                {
                    if (replacement != null)
                    {
                        replacement.parentInventory?.Expel(replacement);
                        Retire(replacement);
                    }
                    if (!removed && source.unitCount != originalCount)
                    {
                        source.unitCount = originalCount;
                        source.Validate();
                    }
                    if (removed && source.parentInventory == null)
                    {
                        source.modifiedShape = originalShape;
                        if (!inventory.UncheckedAccept(source))
                            Log?.Error("Could not restore the original bottle to its inventory.");
                    }
                }
            }
        }

        private static void Notify(string message)
        {
            Log?.Warning(message);
            var dialog = GenericConfirmationUIManager.Instance;
            if (dialog != null && dialog.panel != null && !dialog.panel.activeSelf)
                dialog.OpenPanelSingleButton(message, "OK");
        }
    }

    // No documented context-menu extension hook exists. Reuse the otherwise unused
    // Activate row only for this item, leaving all other menu entries untouched.
    [HarmonyPatch(typeof(ItemContextHandler), "UpdateConditions")]
    internal static class ConditionsPatch
    {
        private static void Postfix(GameItem ___currentItem, ref bool ___canActivate)
        {
            if (Conversion.IsBottle(___currentItem)) ___canActivate = Conversion.CanConvert(___currentItem);
        }
    }

    [HarmonyPatch(typeof(ItemContextHandler), "SetButtonColor")]
    internal static class LabelPatch
    {
        private static void Postfix(RichTextElement button, RichTextElement selectedButton, bool isEnabled,
            GameItem ___currentItem, RichTextElement ___buttonActivate)
        {
            if (!Conversion.IsBottle(___currentItem) || button != ___buttonActivate) return;
            bool selected = button == selectedButton;
            var color = isEnabled
                ? (selected ? RenderHandler.ColorPalette.VeryLightGray : RenderHandler.ColorPalette.LightGray)
                : (selected ? RenderHandler.ColorPalette.DarkRed : RenderHandler.ColorPalette.DarkGray);
            button.SetText(Conversion.ActionLabel(___currentItem), 10000, color);
        }
    }

    [HarmonyPatch(typeof(ItemContextHandler), "TriggerButton")]
    internal static class ConvertPatch
    {
        private static bool Prefix(ItemContextHandler __instance, RichTextElement button,
            GameItem ___currentItem, RichTextElement ___buttonActivate)
        {
            if (!Conversion.IsBottle(___currentItem) || button != ___buttonActivate) return true;
            var item = ___currentItem;
            __instance.Stop();
            Conversion.TryConvert(item);
            return false;
        }
    }
}
