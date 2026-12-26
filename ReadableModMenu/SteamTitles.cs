using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Steamworks;
using UnityEngine;

namespace ReadableModMenu
{
    internal sealed class SteamTitleRecord
    {
        public ulong Id;
        public string Fingerprint;
        public uint Updated;
        public ulong Size;
        public string Title;
    }

    internal sealed class SteamTitles : IDisposable
    {
        private const string CacheFile = "steam-titles-v1.json";
        private readonly Dictionary<ulong, SteamTitleRecord> titles = new Dictionary<ulong, SteamTitleRecord>();
        private readonly Dictionary<ulong, SteamTitleRecord> installed = new Dictionary<ulong, SteamTitleRecord>();
        private readonly Dictionary<ulong, float> checkedAt = new Dictionary<ulong, float>();
        private readonly Dictionary<ulong, float> retryAfter = new Dictionary<ulong, float>();
        private CallResult<SteamUGCQueryCompleted_t> callback;
        private UGCQueryHandle_t query = UGCQueryHandle_t.Invalid;
        private SteamTitleRecord[] batch;
        private float started;
        private bool loaded;
        private bool disposed;
        internal int Revision { get; private set; }

        internal string Get(ulong id) => titles.TryGetValue(id, out var title) ? title.Title : null;
        internal static ulong Id(LoadedMod mod) => mod.WorkshopId != 0 ? mod.WorkshopId : mod.ShadowedWorkshopId;
        internal string State(ulong id)
        {
            if (!ModWorkshop.IsAvailable) return "Steam offline";
            if (batch != null && batch.Any(item => item.Id == id)) return "loading...";
            if (retryAfter.ContainsKey(id)) return "unavailable; retrying";
            return "waiting for Steam";
        }
        private static bool SameVersion(SteamTitleRecord saved, SteamTitleRecord current) =>
            saved.Fingerprint == current.Fingerprint &&
            (current.Updated == 0 || (saved.Updated == current.Updated && saved.Size == current.Size));

        private void Load()
        {
            if (loaded) return;
            loaded = true;
            try
            {
                string json = ModHelper.ReadModDataFileText("readable_mod_menu", CacheFile);
                if (string.IsNullOrWhiteSpace(json)) return;
                if (json.Length > 2000000) throw new FormatException("Steam title cache is too large.");
                var records = JsonConvert.DeserializeObject<SteamTitleRecord[]>(json);
                if (records == null) return;
                foreach (var item in records.Take(2048))
                    if (item != null && item.Id != 0 && item.Fingerprint != null && item.Fingerprint.Length <= 4096 &&
                        !string.IsNullOrWhiteSpace(item.Title) && item.Title.Length <= 4096) titles[item.Id] = item;
                Revision++;
            }
            catch (Exception error) { MenuRuntime.Log?.Warning("Could not load Steam title cache: " + error.Message); }
        }
        private void Save()
        {
            try { ModHelper.WriteModDataFileText("readable_mod_menu", CacheFile, JsonConvert.SerializeObject(titles.Values.Take(2048).ToArray())); }
            catch (Exception error) { MenuRuntime.Log?.Warning("Could not save Steam title cache: " + error.Message); }
        }
        private void Observe(LoadedMod mod)
        {
            ulong id = Id(mod);
            if (id == 0) return;
            string fingerprint = (mod.Fingerprint?.Combined ?? "") + "\n" + (mod.Manifest?.ModVersion ?? "") + "\n" + (mod.Manifest?.Name ?? "");
            installed.TryGetValue(id, out var previous);
            uint updated = previous?.Updated ?? 0;
            ulong size = previous?.Size ?? 0;
            if (ModWorkshop.IsAvailable && (!checkedAt.TryGetValue(id, out float check) || Time.realtimeSinceStartup - check >= 30f))
            {
                checkedAt[id] = Time.realtimeSinceStartup;
                if (SteamUGC.GetItemInstallInfo(new PublishedFileId_t(id), out ulong bytes, out var _, 1024u, out uint stamp))
                { updated = stamp; size = bytes; }
            }
            var current = new SteamTitleRecord { Id = id, Fingerprint = fingerprint, Updated = updated, Size = size };
            installed[id] = current;
            if (previous != null && !SameVersion(previous, current)) retryAfter.Remove(id);
        }

        internal void Tick(IEnumerable<LoadedMod> mods)
        {
            if (disposed) return;
            Load();
            var list = mods.ToList();
            foreach (var mod in list) Observe(mod);
            if (query != UGCQueryHandle_t.Invalid)
            {
                if (Time.realtimeSinceStartup - started > 30f) Finish("query timed out after 30 seconds");
                return;
            }
            if (!ModWorkshop.IsAvailable) return;
            var next = new List<SteamTitleRecord>();
            foreach (var mod in list)
            {
                ulong id = Id(mod);
                if (id == 0 || next.Any(item => item.Id == id)) continue;
                var version = installed[id];
                if (titles.TryGetValue(id, out var saved) && SameVersion(saved, version)) continue;
                if (retryAfter.TryGetValue(id, out float retry) && Time.realtimeSinceStartup < retry) continue;
                next.Add(version);
                if (next.Count == 50) break;
            }
            if (next.Count == 0) return;
            batch = next.ToArray();
            try
            {
                var published = batch.Select(item => new PublishedFileId_t(item.Id)).ToArray();
                query = SteamUGC.CreateQueryUGCDetailsRequest(published, (uint)published.Length);
                if (query == UGCQueryHandle_t.Invalid) { Finish("Steam rejected the query handle"); return; }
                SteamUGC.SetLanguage(query, "english");
                if (callback == null) callback = CallResult<SteamUGCQueryCompleted_t>.Create(Received);
                var call = SteamUGC.SendQueryUGCRequest(query);
                if (call == SteamAPICall_t.Invalid) { Finish("Steam rejected the query request"); return; }
                started = Time.realtimeSinceStartup;
                callback.Set(call);
            }
            catch (Exception error) { Finish("could not start query: " + error.Message); }
        }

        private void Received(SteamUGCQueryCompleted_t result, bool ioFailure)
        {
            if (disposed || query == UGCQueryHandle_t.Invalid || result.m_handle != query) return;
            bool changed = false;
            string failure = ioFailure ? "Steam I/O failure" : result.m_eResult != EResult.k_EResultOK ? result.m_eResult.ToString() : null;
            try
            {
                if (failure == null)
                {
                    for (uint i = 0; i < result.m_unNumResultsReturned; i++)
                    {
                        if (!SteamUGC.GetQueryUGCResult(query, i, out var details) || details.m_eResult != EResult.k_EResultOK || string.IsNullOrWhiteSpace(details.m_rgchTitle)) continue;
                        ulong id = details.m_nPublishedFileId.m_PublishedFileId;
                        var version = batch.FirstOrDefault(item => item.Id == id);
                        if (version == null || !installed.TryGetValue(id, out var current) || !SameVersion(version, current)) continue;
                        titles[id] = new SteamTitleRecord { Id = id, Fingerprint = version.Fingerprint, Updated = version.Updated, Size = version.Size, Title = details.m_rgchTitle };
                        retryAfter.Remove(id);
                        changed = true;
                    }
                }
            }
            catch (Exception error) { failure = "could not read results: " + error.Message; }
            if (changed) { Revision++; Save(); }
            Finish(failure);
        }

        private void Finish(string reason)
        {
            callback?.Cancel();
            if (query != UGCQueryHandle_t.Invalid) SteamUGC.ReleaseQueryUGCRequest(query);
            query = UGCQueryHandle_t.Invalid;
            int missing = 0;
            if (batch != null && !disposed)
            {
                foreach (var version in batch)
                    if (!titles.TryGetValue(version.Id, out var saved) || !SameVersion(saved, version))
                    { retryAfter[version.Id] = Time.realtimeSinceStartup + 30f; missing++; }
            }
            batch = null;
            if (missing > 0) MenuRuntime.Log?.Warning("Steam titles: " + (reason ?? "response omitted some requested titles") + "; " + missing + " item(s) will retry in 30 seconds. Cached names remain visible.");
        }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Finish(null);
            callback?.Dispose(); callback = null;
        }
    }
}
