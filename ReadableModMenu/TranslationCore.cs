using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ReadableModMenu
{
    internal static class GoogleProtocol
    {
        internal const string Endpoint = "https://translate.googleapis.com/translate_a/t";
        internal static string Language(string locale)
        {
            switch ((locale ?? "en").ToLowerInvariant().Replace('_', '-'))
            {
                case "ptbr": case "pt-br": return "pt";
                case "zh": case "zh-hans": case "zh-cn": return "zh-CN";
                case "zh-hant": case "zh-tw": return "zh-TW";
                default: return (locale ?? "en").Split('-', '_')[0].ToLowerInvariant();
            }
        }
        internal static string Url(string language, IEnumerable<string> texts)
        {
            return Endpoint + "?client=dict-chrome-ex&sl=auto&tl=" + Uri.EscapeDataString(language) +
                string.Concat(texts.Select(text => "&q=" + Uri.EscapeDataString(text)));
        }
        internal static string[] Parse(string json, int count)
        {
            var result = JToken.Parse(json) as JArray;
            if (result == null || result.Count != count) throw new FormatException("Unexpected Google translation response count.");
            var translations = new string[count];
            for (int i = 0; i < count; i++)
            {
                var row = result[i] as JArray;
                if (row == null || row.Count == 0 || row[0].Type != JTokenType.String || string.IsNullOrWhiteSpace((string)row[0]))
                    throw new FormatException("Unexpected Google translation response text.");
                translations[i] = ((string)row[0]).Trim();
            }
            return translations;
        }
        internal static string PlainDescription(string text) => Regex.Replace(text ?? "", "<[^>]{1,256}>", "");
        internal static IEnumerable<string> Parts(string text)
        {
            int offset = 0;
            while (offset < text.Length)
            {
                int length = Math.Min(400, text.Length - offset);
                if (offset + length < text.Length)
                {
                    if (char.IsHighSurrogate(text[offset + length - 1])) length--;
                    int space = text.LastIndexOfAny(new[] { ' ', '\n', '\t' }, offset + length - 1, length);
                    if (space >= offset + length / 2) length = space - offset + 1;
                }
                yield return text.Substring(offset, length);
                offset += length;
            }
        }
    }

    internal sealed class TranslationEntry
    {
        public string Language;
        public string Source;
        public string Text;
    }

    internal sealed class TranslationBatch
    {
        internal string Language;
        internal readonly List<string> Sources = new List<string>();
    }

    internal sealed class TranslationCache
    {
        private readonly Dictionary<string, TranslationEntry> cache = new Dictionary<string, TranslationEntry>();
        private readonly LinkedList<string> pending = new LinkedList<string>();
        private readonly HashSet<string> queued = new HashSet<string>();
        private readonly Dictionary<string, int> failures = new Dictionary<string, int>();
        private string language = "en";
        internal int Pending => queued.Count;
        private static string Key(string target, string source) => target + "\n" + source;

        internal void SetLanguage(string target)
        {
            language = target;
            ClearPending();
        }
        internal void ClearPending() { pending.Clear(); queued.Clear(); failures.Clear(); }

        internal string Get(string source, bool enqueue, bool priority = false)
        {
            if (string.IsNullOrWhiteSpace(source)) return source;
            if (source.Length > 24000) return null;
            var output = new StringBuilder();
            bool complete = true;
            foreach (string part in GoogleProtocol.Parts(source))
            {
                string text = part.Trim();
                if (text.Length == 0) { output.Append(part); continue; }
                string key = Key(language, text);
                if (cache.TryGetValue(key, out var entry))
                {
                    int first = 0;
                    while (first < part.Length && char.IsWhiteSpace(part[first])) first++;
                    int last = part.Length;
                    while (last > first && char.IsWhiteSpace(part[last - 1])) last--;
                    output.Append(part.Substring(0, first)).Append(entry.Text).Append(part.Substring(last));
                }
                else
                {
                    complete = false;
                    if (enqueue && (!failures.TryGetValue(key, out int failed) || failed < 3) && queued.Add(text))
                    {
                        if (priority) pending.AddFirst(text); else pending.AddLast(text);
                    }
                }
            }
            return complete ? output.ToString() : null;
        }

        internal TranslationBatch Take()
        {
            if (pending.Count == 0) return null;
            var batch = new TranslationBatch { Language = language };
            while (pending.Count > 0 && batch.Sources.Count < 8)
            {
                string next = pending.First.Value;
                var proposed = batch.Sources.Concat(new[] { next });
                if (GoogleProtocol.Url(language, proposed).Length > 6000) break;
                pending.RemoveFirst();
                batch.Sources.Add(next);
            }
            return batch.Sources.Count == 0 ? null : batch;
        }

        internal void Complete(TranslationBatch batch, string[] translations)
        {
            if (batch.Language != language) return;
            if (translations.Length != batch.Sources.Count || translations.Any(string.IsNullOrWhiteSpace))
                throw new FormatException("Incomplete translation batch.");
            for (int i = 0; i < translations.Length; i++)
            {
                string source = batch.Sources[i];
                string key = Key(language, source);
                if (cache.Count >= 2048 && !cache.ContainsKey(key)) cache.Remove(cache.Keys.First());
                cache[key] = new TranslationEntry { Language = language, Source = source, Text = translations[i] };
                queued.Remove(source);
                failures.Remove(key);
            }
        }

        internal void Failed(TranslationBatch batch)
        {
            if (batch.Language != language) return;
            foreach (string source in batch.Sources)
            {
                queued.Remove(source);
                string key = Key(language, source);
                failures.TryGetValue(key, out int count);
                failures[key] = count + 1;
            }
        }

        internal string Save() => JsonConvert.SerializeObject(cache.Values.ToArray());
        internal void Load(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;
            if (json.Length > 4000000) throw new FormatException("Translation cache is too large.");
            var entries = JsonConvert.DeserializeObject<TranslationEntry[]>(json);
            if (entries == null) return;
            foreach (var entry in entries.Take(2048))
                if (entry != null && !string.IsNullOrWhiteSpace(entry.Language) && entry.Source != null && entry.Source.Length <= 400 &&
                    !string.IsNullOrWhiteSpace(entry.Text) && entry.Text.Length <= 8000)
                    cache[Key(entry.Language, entry.Source)] = entry;
        }
    }
}
