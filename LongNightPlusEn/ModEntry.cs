using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Newtonsoft.Json;
using TMPro;

namespace LongNightPlusEn
{
    public sealed class ModEntry : IMod
    {
        internal static bool Enabled;
        internal static ModLog Log;
        internal static Dictionary<string, string> Exact = new Dictionary<string, string>();
        internal static KeyValuePair<string, string>[] Phrases = Array.Empty<KeyValuePair<string, string>>();

        public void Init(ModManifest manifest)
        {
            Log = new ModLog(manifest);
            LoadEmbeddedDictionary();
        }

        public void OnEnable()
        {
            Enabled = true;
            Log?.Log($"Long Night Plus English Localization enabled ({Exact.Count} entries).");
        }

        public void OnDisable()
        {
            Enabled = false;
            Log?.Log("Long Night Plus English Localization disabled.");
        }

        private static void LoadEmbeddedDictionary()
        {
            try
            {
                using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("LongNightPlusEn.en.json");
                if (stream == null) return;
                using var reader = new StreamReader(stream);
                var loaded = JsonConvert.DeserializeObject<Dictionary<string, string>>(reader.ReadToEnd());
                if (loaded == null) return;
                Exact = loaded;
                Phrases = loaded
                    .Where(kv => !string.IsNullOrEmpty(kv.Key) && kv.Key.Length >= 2 && !string.IsNullOrEmpty(kv.Value))
                    .OrderByDescending(kv => kv.Key.Length)
                    .ToArray();
            }
            catch (Exception ex)
            {
                Log?.Warning("Could not load embedded en.json: " + ex.Message);
            }
        }
    }

    internal static class Localizer
    {
        internal static bool InPatch;

        internal static bool IsChineseLocale()
        {
            var locale = ModHelper.GetCurrentLocale();
            string code = locale != null ? locale.Identifier.Code : "en";
            return !string.IsNullOrEmpty(code) && code.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        }

        internal static bool ContainsChinese(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c >= '\u4E00' && c <= '\u9FFF') return true;
            }
            return false;
        }

        internal static string Translate(string text)
        {
            if (ModEntry.Exact.TryGetValue(text, out string exact)) return exact;
            string current = text;
            var phrases = ModEntry.Phrases;
            for (int i = 0; i < phrases.Length; i++)
            {
                if (current.IndexOf(phrases[i].Key, StringComparison.Ordinal) >= 0)
                {
                    current = current.Replace(phrases[i].Key, phrases[i].Value);
                    if (!ContainsChinese(current)) break;
                }
            }
            return current;
        }
    }

    [HarmonyPatch(typeof(TMP_Text), "set_text")]
    internal static class TmpSetTextPatch
    {
        private static void Postfix(TMP_Text __instance, string value)
        {
            if (Localizer.InPatch || !ModEntry.Enabled || __instance == null) return;
            if (Localizer.IsChineseLocale() || !Localizer.ContainsChinese(value)) return;
            string translated = Localizer.Translate(value);
            Localizer.InPatch = true;
            try
            {
                if (__instance is TextMeshProUGUI ugui)
                    ScriptFontSwap.Apply(ugui, translated);
                else
                    __instance.text = translated;
            }
            finally { Localizer.InPatch = false; }
        }
    }
}
