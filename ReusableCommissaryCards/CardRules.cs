namespace ReusableCommissaryCards
{
    internal static class CardRules
    {
        internal static bool TryCredit(bool genuine, int amount, int balance, out int result)
        {
            result = balance;
            if (balance < 0 || (genuine && amount < 0)) return false;
            long total = (long)balance + (genuine ? amount : 0);
            if (total > int.MaxValue) return false;
            result = (int)total;
            return true;
        }
        internal static bool MayMixBlankCards(bool leftUsed, bool rightUsed) => leftUsed == rightUsed;
    }
}
