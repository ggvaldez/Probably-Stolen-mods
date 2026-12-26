using System;

namespace ReadableModMenu
{
    internal static class Names
    {
        internal static string Display(string manifest, string steam, bool workshop, string steamState = "waiting for Steam")
        {
            string name = SingleLine(manifest);
            if (!string.IsNullOrWhiteSpace(steam) &&
                string.Equals(name.Trim(), SingleLine(steam).Trim(), StringComparison.OrdinalIgnoreCase))
                return name.Trim();
            string title = string.IsNullOrWhiteSpace(steam)
                ? (workshop ? steamState : "local mod") : steam;
            return "Steam: " + SingleLine(title) + "\nManifest: " + name;
        }

        internal static bool Matches(string query, string manifest, string steam, string id)
        {
            return string.IsNullOrWhiteSpace(query) || Contains(manifest, query) || Contains(steam, query) || Contains(id, query);
        }

        private static bool Contains(string text, string query) =>
            !string.IsNullOrEmpty(text) && text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

        private static string SingleLine(string text) => (text ?? "").Replace('\r', ' ').Replace('\n', ' ');
    }
}
