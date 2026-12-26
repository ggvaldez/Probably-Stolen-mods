using System;
using HarmonyLib;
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
            if (!ModEntry.Enabled) return;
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
            }
        }
    }
}
