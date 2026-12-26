using System;

namespace CounterStoreCredit
{
    internal sealed class CreditState
    {
        internal StoreClientInstance Client { get; private set; }
        internal string FactionId { get; private set; }
        internal int Balance { get; private set; }
        internal bool SuppressImmediateFreeBonus { get; set; }

        internal void EnsureClient(StoreClientInstance current)
        {
            if (Client == current) return;
            SettleAndClear();
            Client = current;
            FactionId = current?.GetClientBlueprint()?.clientFaction;
        }

        internal void AddCredit(StoreClientInstance current, string factionId, int unpaid)
        {
            EnsureClient(current);
            if (unpaid <= 0) return;
            if (string.IsNullOrEmpty(FactionId)) FactionId = factionId;
            Balance += unpaid;
        }

        internal int Spend(StoreClientInstance current, int cost)
        {
            EnsureClient(current);
            if (cost <= 0 || Balance <= 0) return 0;
            int used = Math.Min(Balance, cost);
            Balance -= used;
            return used;
        }

        internal void SettleAndClear()
        {
            if (Balance > 0 && !string.IsNullOrEmpty(FactionId))
            {
                AwardDeferredFreeRep(FactionId, Balance);
            }
            Client = null;
            FactionId = null;
            Balance = 0;
            SuppressImmediateFreeBonus = false;
        }

        private static void AwardDeferredFreeRep(string factionId, int unspent)
        {
            var rep = StoreReputation.GetStoreReputation(factionId);
            if (rep == null || unspent <= 0) return;
            double value = unspent;
            if (factionId.Equals("FACTION_LOWER_LEVEL")) value *= 0.66;
            else if (factionId.Equals("FACTION_UPPER_LEVEL")) value *= 1.2000000476837158;
            if (StartingPerk.IsDiplomatic()) value *= 1.3300000429153442;
            rep.ModReputation(value / 400.0);
        }
    }
}
