using System;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace CounterStoreCredit
{
    public sealed class ModEntry : IMod
    {
        internal static bool Enabled;
        internal static ModLog Log;
        internal static readonly CreditState State = new CreditState();
        private GameObject host;

        public void Init(ModManifest manifest)
        {
            Log = new ModLog(manifest);
        }

        public void OnEnable()
        {
            Enabled = true;
            host = new GameObject("CounterStoreCredit");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.AddComponent<CreditWatcher>();
            Log?.Log("Counter Store Credit enabled.");
        }

        public void OnDisable()
        {
            Enabled = false;
            State.SettleAndClear();
            if (host != null) UnityEngine.Object.Destroy(host);
            host = null;
            Log?.Log("Counter Store Credit disabled.");
        }
    }

    public sealed class CreditWatcher : MonoBehaviour
    {
        private void LateUpdate()
        {
            if (!ModEntry.Enabled || EmporiumEntry.Instance == null) return;
            var store = PlayerStore.Instance;
            ModEntry.State.EnsureClient(store != null ? store.currentClientInstance : null);
        }
    }

    [HarmonyPatch(typeof(PlayerStore), "SellItem")]
    internal static class SellItemPatch
    {
        internal struct SellState
        {
            internal StoreClientInstance Client;
            internal string FactionId;
            internal int Unpaid;
        }

        private static void Prefix(PlayerStore __instance, GameItem item, out SellState __state)
        {
            __state = default;
            if (!ModEntry.Enabled || __instance == null || item == null) return;
            var clientInst = __instance.currentClientInstance;
            ModEntry.State.EnsureClient(clientInst);
            var client = clientInst?.GetClientBlueprint();
            if (client == null || !client.useClientBudget) return;
            int negotiated = (int)item.GetNegociatedValue();
            int budget = Math.Max(0, client.GetBudget());
            if (negotiated > budget)
            {
                __state = new SellState
                {
                    Client = clientInst,
                    FactionId = client.clientFaction,
                    Unpaid = negotiated - budget
                };
                ModEntry.State.SuppressImmediateFreeBonus = true;
            }
        }

        private static void Postfix(SellState __state)
        {
            if (__state.Unpaid > 0)
            {
                ModEntry.State.AddCredit(__state.Client, __state.FactionId, __state.Unpaid);
            }
        }

        private static Exception Finalizer(Exception __exception)
        {
            ModEntry.State.SuppressImmediateFreeBonus = false;
            return __exception;
        }
    }

    [HarmonyPatch(typeof(StoreReputation), "OnItemTraded")]
    internal static class FreeRepDeferPatch
    {
        private static void Prefix(int value, ref int originalValue, bool isPlayerSold)
        {
            if (ModEntry.Enabled && ModEntry.State.SuppressImmediateFreeBonus && isPlayerSold && value != originalValue)
            {
                // Defer the +1 free-item reputation bonus until the client leaves with unspent credit.
                originalValue = value;
            }
        }
    }

    [HarmonyPatch(typeof(PlayerStore), "CanBuyItemFromTable")]
    internal static class CanBuyPatch
    {
        private static void Postfix(PlayerStore __instance, ref bool __result)
        {
            if (__result || !ModEntry.Enabled || __instance == null) return;
            var clientInst = __instance.currentClientInstance;
            ModEntry.State.EnsureClient(clientInst);
            if (ModEntry.State.Balance <= 0) return;
            var client = clientInst?.GetClientBlueprint();
            if (client == null || client.isRegularSellDisable) return;
            if (EmporiumEntry.Instance?.backInvinvElement == null || EmporiumEntry.Instance.backInvinvElement.childItems.Count == 0) return;
            var item = __instance.currentNegociatedItem;
            if (item == null) return;
            int cost = (int)item.GetNegociatedValue();
            if (__instance.playerCash + ModEntry.State.Balance >= cost)
            {
                __result = true;
            }
        }
    }

    [HarmonyPatch(typeof(PlayerStore), "BuyItem")]
    internal static class BuyItemPatch
    {
        private static void Prefix(PlayerStore __instance, GameItem item, out int __state)
        {
            __state = 0;
            if (!ModEntry.Enabled || __instance == null || item == null) return;
            var clientInst = __instance.currentClientInstance;
            ModEntry.State.EnsureClient(clientInst);
            if (ModEntry.State.Balance <= 0) return;
            int cost = (int)item.GetNegociatedValue();
            __state = ModEntry.State.Spend(clientInst, cost);
        }

        private static void Postfix(PlayerStore __instance, int __state)
        {
            if (__state > 0 && __instance != null)
            {
                __instance.playerCash += __state;
                var client = __instance.currentClientInstance?.GetClientBlueprint();
                if (client != null && client.useClientBudget)
                {
                    client.ModBudget(-__state);
                    if (client.GetBudget() < 0) client.OverrideBudget(0);
                }
            }
        }
    }

    [HarmonyPatch(typeof(NegociationUIManager), "BuildSignature")]
    internal static class NegoSignaturePatch
    {
        private static void Postfix(ref string __result)
        {
            if (ModEntry.Enabled && ModEntry.State.Balance > 0)
            {
                __result += "|sc:" + ModEntry.State.Balance;
            }
        }
    }

    [HarmonyPatch(typeof(NegociationUIManager), "BuildSelling")]
    internal static class NegoBuildSellingPatch
    {
        private static void Prefix(out int __state)
        {
            __state = 0;
            var store = PlayerStore.Instance;
            if (!ModEntry.Enabled || store == null) return;
            ModEntry.State.EnsureClient(store.currentClientInstance);
            int balance = ModEntry.State.Balance;
            if (balance > 0)
            {
                store.playerCash += balance;
                __state = balance;
            }
        }

        private static void Postfix(NegotiationTabletFrame ___frame, int __state)
        {
            if (__state <= 0 || ___frame == null || ___frame.footer == null || PlayerStore.Instance == null) return;
            int combined = PlayerStore.Instance.playerCash;
            int actualCash = combined - __state;
            string combinedText = TabletUI.Credits(combined);
            foreach (var tmp in ___frame.footer.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (tmp != null && tmp.text == combinedText)
                {
                    tmp.text = TabletUI.Credits(actualCash) + Localization.CreditTag(__state);
                    break;
                }
            }
        }

        private static Exception Finalizer(int __state, Exception __exception)
        {
            if (__state > 0 && PlayerStore.Instance != null)
            {
                PlayerStore.Instance.playerCash -= __state;
            }
            return __exception;
        }
    }

    [HarmonyPatch(typeof(NegociationUIManager), "OnBuyAllClick")]
    internal static class NegoBuyAllPatch
    {
        private static void Prefix(out int __state)
        {
            __state = 0;
            var store = PlayerStore.Instance;
            if (!ModEntry.Enabled || store == null) return;
            ModEntry.State.EnsureClient(store.currentClientInstance);
            int balance = ModEntry.State.Balance;
            if (balance > 0)
            {
                store.playerCash += balance;
                __state = balance;
            }
        }

        private static Exception Finalizer(int __state, Exception __exception)
        {
            if (__state > 0 && PlayerStore.Instance != null)
            {
                PlayerStore.Instance.playerCash -= __state;
            }
            return __exception;
        }
    }

    [HarmonyPatch(typeof(NegociationUIManager), "OpenConfirmPanel")]
    internal static class NegoConfirmPanelPatch
    {
        private static void Postfix(NegociationUIManager __instance, NegotiationTabletFrame ___frame)
        {
            if (!ModEntry.Enabled || __instance == null || ___frame == null || ___frame.confirmText == null) return;
            var client = PlayerStore.Instance?.currentClientInstance?.GetClientBlueprint();
            if (client == null || !client.useClientBudget) return;
            int budget = client.GetBudget();
            int unpaid = __instance.GetMultiSellValue() - budget;
            if (unpaid <= 0) return;
            ___frame.confirmText.text = Localization.OverBudgetConfirmMessage(budget, unpaid);
        }
    }

    [HarmonyPatch(typeof(StoreCreditDisplay), "Update")]
    internal static class CreditDisplayPatch
    {
        private static void Postfix(StoreCreditDisplay __instance)
        {
            if (!ModEntry.Enabled || __instance == null || __instance.creditDisplayText == null) return;
            int balance = ModEntry.State.Balance;
            if (balance > 0)
            {
                __instance.creditDisplayText.text += Localization.CreditTag(balance);
            }
        }
    }
}
