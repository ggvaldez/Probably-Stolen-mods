namespace CounterStoreCredit
{
    internal static class Localization
    {
        private static string LangCode()
        {
            var locale = ModHelper.GetCurrentLocale();
            string code = locale != null ? locale.Identifier.Code : "en";
            return string.IsNullOrEmpty(code) ? "en" : code;
        }

        internal static string CreditTag(int amount)
        {
            string icon = GeneralHelper.CreditIcon();
            string label = LangCode() switch
            {
                "ptBR" or "pt" or "pt-BR" => "crédito",
                "es" or "es-ES" => "crédito",
                "fr" or "fr-FR" => "crédit",
                "de" or "de-DE" => "Guthaben",
                "ru" or "ru-RU" => "кредит",
                "pl" or "pl-PL" => "kredyt",
                "zh-Hans" or "zh-CN" or "zh" => "赊账",
                "ja" or "ja-JP" => "クレジット",
                "ko" or "ko-KR" => "크레딧",
                _ => "credit"
            };
            return " (+" + amount + icon + " " + label + ")";
        }

        internal static string OverBudgetConfirmMessage(int budget, int unpaid)
        {
            string icon = GeneralHelper.CreditIcon();
            return LangCode() switch
            {
                "ptBR" or "pt" or "pt-BR" => $"O cliente só tem {budget}{icon} restantes.\nOs {unpaid}{icon} restantes viram Crédito de Loja nesta visita.\nO saldo não usado será perdido quando o cliente sair.",
                "es" or "es-ES" => $"Al cliente solo le quedan {budget}{icon}.\nLos {unpaid}{icon} restantes se convierten en Crédito de Tienda esta visita.\nEl crédito no usado se perderá cuando el cliente se vaya.",
                "fr" or "fr-FR" => $"Le client n'a plus que {budget}{icon}.\nLes {unpaid}{icon} restants deviennent un Crédit Boutique pour cette visite.\nLe crédit non utilisé sera perdu au départ du client.",
                "de" or "de-DE" => $"Der Kunde hat nur noch {budget}{icon}.\nDie restlichen {unpaid}{icon} werden zu Ladenguthaben für diesen Besuch.\nUngenutztes Guthaben verfällt, wenn der Kunde geht.",
                "ru" or "ru-RU" => $"У клиента осталось только {budget}{icon}.\nОставшиеся {unpaid}{icon} станут кредитом магазина на этот визит.\nНеиспользованный кредит пропадёт, когда клиент уйдёт.",
                "pl" or "pl-PL" => $"Klient ma tylko {budget}{icon}.\nPozostałe {unpaid}{icon} stanie się Kredytem Sklepowym na tę wizytę.\nNiewykorzystany kredyt przepadnie, gdy klient wyjdzie.",
                "zh-Hans" or "zh-CN" or "zh" => $"顾客仅剩 {budget}{icon}。\n未支付的 {unpaid}{icon} 将转为本次访问的商店信用。\n顾客离开后，未用完的信用将会清零。",
                "ja" or "ja-JP" => $"客の残金は {budget}{icon} のみです。\n残りの {unpaid}{icon} はこの訪問中のストアクレジットになります。\n未使用分は客が帰ると失われます。",
                "ko" or "ko-KR" => $"손님의 남은 돈은 {budget}{icon}뿐입니다.\n나머지 {unpaid}{icon}은 이번 방문 동안 매장 크레딧이 됩니다.\n미사용 크레딧은 손님이 떠나면 사라집니다.",
                _ => $"The customer only has {budget}{icon} left.\nThe remaining {unpaid}{icon} becomes Store Credit for this visit.\nAny unspent credit will be lost when they leave."
            };
        }
    }
}
