using System;
using UnityEngine;
using UnityEngine.Networking;

namespace ReadableModMenu
{
    internal sealed class GoogleTranslations : IDisposable
    {
        private const string CacheFile = "google-translations-v1.json";
        private readonly TranslationCache cache = new TranslationCache();
        private UnityWebRequest request;
        private TranslationBatch batch;
        private bool enabled;
        private bool dirty;
        private bool disposed;
        private bool loaded;
        private string language = "en";
        private float nextRequest;
        private float lastSave;
        internal int Revision { get; private set; }
        internal string Status { get; private set; } = "Original text";
        internal string Language => language;

        internal void SetContext(bool translate, string target)
        {
            if (!loaded)
            {
                loaded = true;
                try { cache.Load(ModHelper.ReadModDataFileText("readable_mod_menu", CacheFile)); }
                catch (Exception error) { MenuRuntime.Log?.Warning("Could not load translation cache: " + error.Message); }
            }
            if (enabled == translate && language == target) return;
            if (dirty) Save();
            Abort();
            enabled = translate;
            language = target;
            cache.SetLanguage(target);
            nextRequest = 0f;
            Status = enabled ? "Google translation: " + target : "Original text";
            Revision++;
        }

        internal string Display(string original, bool priority = false)
        {
            if (!enabled || disposed || string.IsNullOrWhiteSpace(original)) return original;
            return cache.Get(original, true, priority) ?? original;
        }
        internal DisplayName Name(string original, bool priority = false)
        {
            var variant = BilingualName.Select(original, language);
            string text = variant.MatchesLanguage ? variant.Text : Display(variant.Text, priority);
            return new DisplayName(text, enabled && HighlightText.Changed(variant.Text, text));
        }
        internal string Cached(string original) => !disposed ? cache.Get(original, false) : null;

        internal void Tick()
        {
            if (disposed || !enabled) return;
            if (dirty && Time.realtimeSinceStartup - lastSave >= 15f) Save();
            if (request != null)
            {
                if (!request.isDone) return;
                bool success = false;
                try
                {
                    if (request.result != UnityWebRequest.Result.Success || request.responseCode != 200)
                        throw new InvalidOperationException("HTTP " + request.responseCode + ": " + request.error);
                    var translated = GoogleProtocol.Parse(request.downloadHandler.text, batch.Sources.Count);
                    cache.Complete(batch, translated);
                    dirty = true;
                    Revision++;
                    success = true;
                    Status = "Google translation: " + language;
                }
                catch (Exception error)
                {
                    cache.Failed(batch);
                    Status = "Translation unavailable; using cache / originals";
                    MenuRuntime.Log?.Warning("Google translation failed; requests paused for 60 seconds. " + error.Message);
                }
                finally
                {
                    request.Dispose(); request = null; batch = null;
                    nextRequest = Time.realtimeSinceStartup + (success ? 1.5f : 60f);
                }
            }
            if (request != null || Time.realtimeSinceStartup < nextRequest) return;
            batch = cache.Take();
            if (batch == null) return;
            try
            {
                request = UnityWebRequest.Get(GoogleProtocol.Url(batch.Language, batch.Sources));
                request.timeout = 15;
                request.SendWebRequest();
                Status = "Translating to " + language + "...";
            }
            catch (Exception error)
            {
                cache.Failed(batch);
                request?.Dispose(); request = null; batch = null;
                nextRequest = Time.realtimeSinceStartup + 60f;
                Status = "Translation unavailable; using cache / originals";
                MenuRuntime.Log?.Warning("Could not start Google translation: " + error.Message);
            }
        }

        internal void Pause()
        {
            Abort();
            if (dirty) Save();
        }

        private void Abort()
        {
            if (request != null) { request.Abort(); request.Dispose(); request = null; }
            batch = null;
            cache.ClearPending();
        }
        private void Save()
        {
            lastSave = Time.realtimeSinceStartup;
            try
            {
                ModHelper.WriteModDataFileText("readable_mod_menu", CacheFile, cache.Save());
                dirty = false;
            }
            catch (Exception error) { MenuRuntime.Log?.Warning("Could not save translation cache: " + error.Message); }
        }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Abort();
            if (dirty) Save();
        }
    }
}
