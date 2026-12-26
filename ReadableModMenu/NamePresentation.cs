using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ReadableModMenu
{
    internal readonly struct NameVariant
    {
        internal readonly string Text;
        internal readonly bool MatchesLanguage;
        internal NameVariant(string text, bool matchesLanguage) { Text = text; MatchesLanguage = matchesLanguage; }
    }

    internal readonly struct DisplayName
    {
        internal readonly string Text;
        internal readonly bool Translated;
        internal DisplayName(string text, bool translated) { Text = text; Translated = translated; }
    }

    internal static class BilingualName
    {
        private enum Script { None, Latin, Han, Japanese, Korean, Cyrillic, Mixed }
        private static readonly Regex Separators = new Regex(@"\s*(?:[/|\uFF0F\uFF5C\u2502\u2223\uFFE8\r\n]|[\u2014\u2013]|\s-\s)\s*");
        private static readonly Regex Spaces = new Regex(@"\s+");

        internal static NameVariant Select(string original, string language)
        {
            if (string.IsNullOrWhiteSpace(original) || original.Length > 4096) return new NameVariant(original, false);
            var parts = Separators.Split(original);
            if (parts.Length > 1)
            {
                if (Separated(parts, language, out var selectedParts)) return selectedParts;
                return new NameVariant(original, false);
            }
            NameVariant selected;
            // Undelimited mixed-script names can be brands. Split only at whitespace,
            // with a substantial Latin title on one side (not an acronym such as NPC).
            foreach (Match space in Spaces.Matches(original))
                if (Pair(original.Substring(0, space.Index), original.Substring(space.Index + space.Length), language, true, out selected)) return selected;
            return new NameVariant(original, false);
        }

        private static bool Separated(string[] parts, string language, out NameVariant selected)
        {
            selected = default;
            var groups = new Dictionary<Script, List<string>>();
            foreach (string part in parts)
            {
                string text = part.Trim();
                if (text.Length == 0) continue;
                Script script = Identify(text);
                if (script == Script.None || script == Script.Mixed) return false;
                if (!groups.TryGetValue(script, out var values)) groups[script] = values = new List<string>();
                if (!values.Exists(value => string.Equals(value, text, StringComparison.OrdinalIgnoreCase))) values.Add(text);
            }
            if (groups.Count < 2) return false;
            Script target = Target(language);
            bool matches = groups.ContainsKey(target);
            if (!matches) target = Script.Latin;
            if (!groups.TryGetValue(target, out var names)) return false;
            selected = new NameVariant(string.Join(" | ", names), matches);
            return true;
        }

        private static bool Pair(string left, string right, string language, bool cautious, out NameVariant selected)
        {
            selected = default;
            left = left.Trim(); right = right.Trim();
            Script a = Identify(left), b = Identify(right);
            if (a == Script.None || b == Script.None || a == Script.Mixed || b == Script.Mixed || a == b) return false;
            if (cautious && ((a == Script.Latin && LatinLetters(left) < 4) || (b == Script.Latin && LatinLetters(right) < 4))) return false;
            Script target = Target(language);
            if (a == target) { selected = new NameVariant(left, true); return true; }
            if (b == target) { selected = new NameVariant(right, true); return true; }
            // English is the game's fallback; other Latin-script locales still need
            // Google translation because script alone cannot identify their language.
            if (a == Script.Latin) { selected = new NameVariant(left, language == "en"); return true; }
            if (b == Script.Latin) { selected = new NameVariant(right, language == "en"); return true; }
            return false;
        }
        private static Script Target(string language)
        {
            language = (language ?? "en").ToLowerInvariant();
            if (language.StartsWith("zh")) return Script.Han;
            if (language == "ja") return Script.Japanese;
            if (language == "ko") return Script.Korean;
            if (language == "ru") return Script.Cyrillic;
            return language == "en" ? Script.Latin : Script.None;
        }
        private static bool Latin(char c) => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '\u00C0' && c <= '\u024F' && char.IsLetter(c));
        private static int LatinLetters(string text) { int count = 0; foreach (char c in text) if (Latin(c)) count++; return count; }
        private static Script Identify(string text)
        {
            int latin = 0, han = 0, japanese = 0, korean = 0, cyrillic = 0, other = 0;
            foreach (char c in text)
            {
                if (Latin(c)) latin++;
                else if (((c >= '\u3400' && c <= '\u4DBF') || (c >= '\u4E00' && c <= '\u9FFF')) || (c >= '\uF900' && c <= '\uFAFF')) han++;
                else if ((c >= '\u3040' && c <= '\u30FF') || (c >= '\uFF66' && c <= '\uFF9F')) japanese++;
                else if ((c >= '\u1100' && c <= '\u11FF') || (c >= '\uAC00' && c <= '\uD7AF')) korean++;
                else if (c >= '\u0400' && c <= '\u052F') cyrillic++;
                else if (char.IsLetter(c)) other++;
            }
            int nonLatin = (han > 0 || japanese > 0 ? 1 : 0) + (korean > 0 ? 1 : 0) + (cyrillic > 0 ? 1 : 0) + (other > 0 ? 1 : 0);
            if (nonLatin > 1 || other > 0 || (nonLatin > 0 && latin >= 4)) return Script.Mixed;
            if (japanese > 0) return Script.Japanese;
            if (han > 0) return Script.Han;
            if (korean > 0) return Script.Korean;
            if (cyrillic > 0) return Script.Cyrillic;
            return latin > 0 ? Script.Latin : Script.None;
        }
    }

    internal static class HighlightText
    {
        internal const string Color = "#E8BA69";
        internal static bool Changed(string original, string displayed) =>
            !string.IsNullOrWhiteSpace(displayed) && !string.Equals((original ?? "").Trim(), displayed.Trim(), StringComparison.Ordinal);
        internal static string Literal(string text) => "<noparse>" + (text ?? "").Replace("<", "</noparse><noparse><</noparse><noparse>") + "</noparse>";
        internal static string Render(string text, bool translated) => translated ? "<color=" + Color + ">" + Literal(text) + "</color>" : Literal(text);
        internal static string Source(DisplayName manifest, DisplayName steam)
        {
            string name = string.IsNullOrWhiteSpace(steam.Text)
                ? Render(Line(manifest.Text), manifest.Translated)
                : Names(manifest, steam, true, "").Replace("\n", " / ");
            return "<align=right><color=#8DBBB8>[" + name + "]</color></align>";
        }
        internal static string Names(DisplayName manifest, DisplayName steam, bool workshop, string steamState)
        {
            string name = Line(manifest.Text), title = Line(steam.Text);
            if (!string.IsNullOrWhiteSpace(title) && string.Equals(name.Trim(), title.Trim(), StringComparison.OrdinalIgnoreCase))
                // An author-provided name takes precedence over an identical machine result.
                return Render(name.Trim(), manifest.Translated && steam.Translated);
            if (string.IsNullOrWhiteSpace(title)) title = workshop ? steamState : "local mod";
            return "Steam: " + Render(title, steam.Translated) + "\nManifest: " + Render(name, manifest.Translated);
        }
        private static string Line(string text) => (text ?? "").Replace('\r', ' ').Replace('\n', ' ');
    }
}
