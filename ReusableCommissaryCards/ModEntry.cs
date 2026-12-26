using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace ReusableCommissaryCards
{
    public sealed class ModEntry : IMod
    {
        public void Init(ModManifest manifest) { Cards.Log = new ModLog(manifest); }
        public void OnEnable()
        {
            Cards.Enabled = true;
            ModHook.OnGameLoadedNormal += Cards.RefreshLoaded;
            ModHook.OnModItemDirectoryInit += Cards.RegisterItems;
            ModHelper.AddLootEntry(Cards.ModId, "junkTable", Cards.LootId, 30);
            ModHelper.SetLootWeight(Cards.ModId, "junkTable", "junk", 820);
            Cards.Log.Log("Reusable commissary cards enabled.");
        }
        public void OnDisable()
        {
            Cards.Enabled = false;
            ModHook.OnGameLoadedNormal -= Cards.RefreshLoaded;
            ModHook.OnModItemDirectoryInit -= Cards.RegisterItems;
            ModHelper.RemoveLootEntry(Cards.ModId, "junkTable", Cards.LootId);
            ModHelper.SetLootWeight(Cards.ModId, "junkTable", "junk", 850);
            Cards.RemoveAddedAccess();
        }
    }

    internal static class Cards
    {
        internal const string ModId = "reusable_commissary_cards";
        internal const string LootId = ModId + ".redeemed_loot";
        internal const string UsedTag = "mr_voo.reusable_commissary.used";
        private const string AddedAccess = "mr_voo.reusable_commissary.access_added";
        internal static bool Enabled;
        internal static ModLog Log;
        private static readonly ConditionalWeakTable<GameItem, object> patched = new ConditionalWeakTable<GameItem, object>();
        private static readonly List<WeakReference<GameItem>> tracked = new List<WeakReference<GameItem>>();
        private static bool redeeming;
        internal static bool Used(GameItem card) => card != null && card.identifier == "blank_keycard" && card.IsTag(UsedTag);
        private static bool? Genuine(GameItem card)
        {
            var feature = card?.FindItemFeatureByCategory("CATEGORY_GENUINE_STAMP");
            return feature?.realCondition == null ? (bool?)null : feature.realCondition.identifier == "genuineStamp";
        }
        internal static void StyleUsed(GameItem card)
        {
            if (!Enabled || !Used(card)) return;
            card.name = "Redeemed Card";
            card.shortDescription = "A Redeemed Food Stamp Card. It can still be used as a blank card on the " +
                LocHelper.GetLocalizedItem("item_desequencer_name");
            // Change only the artwork: preserve the native blank-card inventory footprint.
            card.SetSpriteQuick("Items/items_misc", "food_stamp");
            card.flavorText = "";
            card.SetGameItemType("ACCESS_CARD");
        }
        internal static void RegisterItems(ModItemDirectory directory)
        {
            // The alias is only for loot selection. Spawned cards use the native persistent ID.
            directory.Add(LootId, () =>
            {
                var card = DirectoryMaster.Item("blank_keycard");
                card.EnableTag(UsedTag);
                StyleUsed(card);
                return card;
            });
        }
        internal static void NormalizeLoot(GameItem card)
        {
            if (!Enabled || card == null || card.identifier != LootId || !card.IsTag(UsedTag)) return;
            card.identifier = "blank_keycard";
            card.identifierName = TagSystem.StringToDisplayString("blank_keycard");
            StyleUsed(card);
        }
        internal static Color Faded(Color color)
        {
            // Keep the renderer's existing opacity and selection/drag dimming.
            float gray = (color.r + color.g + color.b) / 3f;
            return new Color(gray * 0.7f, gray * 0.7f, gray * 0.7f, color.a * 0.75f);
        }
        internal static void MarkFake(GameItem card)
        {
            if (!Enabled || card == null || !card.IsTag("FOOD_STAMP_TAG")) return;
            if (!card.IsGameItemType("ACCESS_CARD")) { card.SetGameItemType("ACCESS_CARD"); card.EnableTag(AddedAccess); }
        }
        internal static void RemoveAccess(GameItem card)
        {
            if (card != null && card.IsTag(AddedAccess)) { card.RemoveGameItemType("ACCESS_CARD"); card.DisableTag(AddedAccess); }
        }
        internal static void RefreshFake(GameItem card)
        {
            if (card == null || card.identifier != "food_stamp") return;
            if (Enabled && Genuine(card) == false)
            {
                MarkFake(card);
            }
            else if (card.IsTag(AddedAccess)) RemoveAccess(card);
        }
        internal static void PatchCard(GameItem card, bool fromFactory = false)
        {
            if (card == null || (!fromFactory && card.identifier != "food_stamp")) return;
            if (!patched.TryGetValue(card, out var _))
            {
                patched.Add(card, new object());
                tracked.Add(new WeakReference<GameItem>(card));
                var may = card.mayActivateSlotItemFunc;
                var can = card.canActivateSlotItemFunc;
                var activate = card.onActivateSlotItemFunc;
                card.mayActivateSlotItemFunc = (item, inventory, slot) => Enabled ? CanRedeem(item) : may?.InvokeAllReduce(item, inventory, slot, InvokeFuncExtensions.BoolReduceOR) == true;
                card.canActivateSlotItemFunc = (item, inventory, slot) => Enabled ? CanRedeem(item) : can?.InvokeAllReduce(item, inventory, slot, InvokeFuncExtensions.BoolReduceOR) == true;
                card.onActivateSlotItemFunc = (item, inventory, slot) => { if (Enabled) Redeem(item); else activate?.Invoke(item, inventory, slot); };
                card.onLoaded += RefreshFake;
            }
            RefreshFake(card);
        }
        internal static void RefreshLoaded()
        {
            if (EmporiumEntry.Instance == null) return;
            foreach (var item in EmporiumEntry.Instance.GetAllItems()) { NormalizeLoot(item); PatchCard(item); StyleUsed(item); }
            tracked.RemoveAll(reference => !reference.TryGetTarget(out var _));
        }
        internal static void RemoveAddedAccess()
        {
            foreach (var reference in tracked) if (reference.TryGetTarget(out var card)) RefreshFake(card);
        }
        private static bool CanRedeem(GameItem card) => Enabled && !redeeming && card != null && card.identifier == "food_stamp" &&
            card.unitCount == 1 && card.parentInventory != null && GeneralHelper.IsItemEffectivelyOwned(card) &&
            !GeneralHelper.IsDisplayOnly(card) && !GeneralHelper.IsItemLocked(card) && !ItemPinHelper.IsPinned(card) &&
            !card.forceDisableActivate && !NegociationUIManager.IsTradeLocked() && card.MayRemove() && card.MaxNumRemove() >= 1 &&
            PlayerStore.Instance?.commissaryData != null && Genuine(card).HasValue;

        private static void Redeem(GameItem card)
        {
            if (!CanRedeem(card) || !card.MayActivateSlotItem() || !card.CanActivateSlotItem()) return;
            bool genuine = Genuine(card) == true;
            var account = PlayerStore.Instance.commissaryData;
            if (!CardRules.TryCredit(genuine, card.GetTagReadonly("STAMP_AMOUNT").GetInt(), account.redeemedCredit, out int newBalance))
            { Log.Warning("Card could not be redeemed because its credit amount or account balance is invalid."); return; }
            var inventory = card.parentInventory;
            var shape = card.modifiedShape.Clone();
            GameItem replacement = null;
            bool removed = false, committed = false;
            redeeming = true;
            try
            {
                replacement = DirectoryMaster.Item("blank_keycard");
                if (replacement == null) throw new InvalidOperationException("Blank keycard factory is unavailable.");
                replacement.EnableTag(UsedTag);
                replacement.EnableTag("IS_OWNED_TAG");
                if (StolenHelper.IsStolenItem(card)) StolenHelper.SetHeat(replacement, card.GetTagReadonly("STOLEN_VALUE_INT").GetInt());
                StyleUsed(replacement);
                inventory.Expel(card);
                removed = card.parentInventory == null;
                if (!removed) throw new InvalidOperationException("Original card could not be removed.");
                var marker = inventory.TryInventorySlot(replacement, new GridShapeBuilder(replacement.modifiedShape).SetTransform(shape).Build());
                if (marker == null || !marker.IsValid()) marker = inventory.TryInventorySlot(replacement, (GridShape)null);
                if (marker == null || !marker.IsValid() || marker.TryAcceptOnce(1) != 1)
                { Log.Warning("No room for the used card; original card and credits were left unchanged."); return; }
                account.redeemedCredit = newBalance;
                committed = true;
                card.Destroy();
                replacement.Validate();
                if (genuine) EmporiumAudioPlayer.Instance.PlayBeatVictory();
            }
            catch (Exception error) { Log.Error(error); }
            finally
            {
                try
                {
                    if (!committed)
                    {
                        try
                        {
                            if (replacement != null) { replacement.parentInventory?.Expel(replacement); replacement.Destroy(); }
                        }
                        finally
                        {
                            if (removed && card.parentInventory == null)
                            {
                                card.modifiedShape = shape;
                                if (!inventory.UncheckedAccept(card)) Log.Error("Could not restore the original card after failed redemption.");
                            }
                        }
                    }
                }
                finally { redeeming = false; }
            }
        }
    }

    [HarmonyPatch(typeof(DirectoryMaster), "Item", new[] { typeof(string), typeof(bool) })]
    internal static class RedeemedLootPatch
    {
        private static void Postfix(GameItem __result) { Cards.NormalizeLoot(__result); }
    }
    [HarmonyPatch(typeof(GameItemElement), "ToggleBackground")]
    internal static class FadedCardPatch
    {
        private static void Postfix(GameItemElement __instance, bool enabled)
        {
            if (enabled && Cards.Enabled && Cards.Used(__instance))
                __instance.background.image.color = Cards.Faded(__instance.background.image.color);
        }
    }
    [HarmonyPatch(typeof(GameItemElement), "ToggleFakeBackground", new[] { typeof(bool), typeof(Vector4) })]
    internal static class FadedDraggedCardPatch
    {
        private static void Postfix(GameItemElement __instance, bool enabled)
        {
            if (enabled && Cards.Enabled && Cards.Used(__instance))
                __instance.fakeBackground.image.color = Cards.Faded(__instance.fakeBackground.image.color);
        }
    }
    [HarmonyPatch(typeof(MiscItemDirectory), "FoodStamp")]
    internal static class StampFactoryPatch
    {
        private static void Postfix(GameItem __result) { Cards.PatchCard(__result, true); }
    }
    [HarmonyPatch(typeof(MiscItemDirectory), "BlankKeycard")]
    internal static class BlankFactoryPatch
    {
        private static void Postfix(GameItem __result) { if (__result != null) __result.onLoaded += Cards.StyleUsed; }
    }
    [HarmonyPatch(typeof(InsStampHelper), "SetCounterfeit")]
    internal static class CounterfeitPatch
    {
        private static void Postfix(GameItem gameItem) { Cards.MarkFake(gameItem); }
    }
    [HarmonyPatch(typeof(InsStampHelper), "SetGenuine")]
    internal static class GenuinePatch
    {
        private static void Postfix(GameItem gameItem) { Cards.RemoveAccess(gameItem); }
    }
    [HarmonyPatch(typeof(GameItem), "GetSplitItem")]
    internal static class SplitUsedPatch
    {
        private static void Postfix(GameItem __instance, GameItem __result)
        {
            if (!Cards.Enabled || !Cards.Used(__instance) || __result == null || __result.identifier != "blank_keycard") return;
            __result.EnableTag(Cards.UsedTag);
            Cards.StyleUsed(__result);
        }
    }
    [HarmonyPatch(typeof(GameItem), "MayStack")]
    internal static class KeepUsedSeparatePatch
    {
        private static void Postfix(GameItem __instance, GameItem otherItem, ref bool __result)
        {
            if (Cards.Enabled && __result && __instance.identifier == "blank_keycard" && otherItem?.identifier == "blank_keycard")
                __result = CardRules.MayMixBlankCards(Cards.Used(__instance), Cards.Used(otherItem));
        }
    }
}
