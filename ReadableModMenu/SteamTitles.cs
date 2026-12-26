using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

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
        private const string Endpoint = "https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/";
        private readonly Dictionary<ulong, SteamTitleRecord> titles = new Dictionary<ulong, SteamTitleRecord>();
        private readonly Dictionary<ulong, SteamTitleRecord> installed = new Dictionary<ulong, SteamTitleRecord>();
        private readonly Dictionary<ulong, float> retryAfter = new Dictionary<ulong, float>();
        private UnityWebRequest request;
        private SteamTitleRecord[] batch;
        private float started;
        private bool loaded;
        private bool disposed;
        internal int Revision { get; private set; }

        internal string Get(ulong id) => titles.TryGetValue(id, out var title) ? title.Title : null;
        internal static ulong Id(LoadedMod mod) => mod.WorkshopId != 0 ? mod.WorkshopId : mod.ShadowedWorkshopId;
        internal string State(ulong id)
        {
            if (batch != null && batch.Any(item => item.Id == id)) return "loading...";
            if (retryAfter.ContainsKey(id)) return "unavailable; retrying";
            return "waiting for Steam";
        }
        private static bool SameVersion(SteamTitleRecord saved, SteamTitleRecord current) =>
            saved.Fingerprint == current.Fingerprint;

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
            var current = new SteamTitleRecord { Id = id, Fingerprint = fingerprint };
            installed[id] = current;
            if (previous != null && !SameVersion(previous, current)) retryAfter.Remove(id);
        }

        internal void Tick(IEnumerable<LoadedMod> mods)
        {
            if (disposed) return;
            Load();
            var list = mods.ToList();
            foreach (var mod in list) Observe(mod);
            if (request != null)
            {
                if (request.isDone) Receive();
                else if (Time.realtimeSinceStartup - started > 30f) Finish("query timed out after 30 seconds");
                return;
            }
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
                var body = new StringBuilder();
                body.Append("itemcount=").Append(batch.Length);
                for (int i = 0; i < batch.Length; i++)
                    body.Append("&publishedfileids[").Append(i).Append("]=").Append(batch[i].Id);
                byte[] payload = Encoding.UTF8.GetBytes(body.ToString());
                request = new UnityWebRequest(Endpoint, UnityWebRequest.kHttpVerbPOST);
                request.uploadHandler = new UploadHandlerRaw(payload) { contentType = "application/x-www-form-urlencoded" };
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = 20;
                started = Time.realtimeSinceStartup;
                request.SendWebRequest();
            }
            catch (Exception error) { Finish("could not start query: " + error.Message); }
        }

        private void Receive()
        {
            if (disposed || request == null) return;
            bool changed = false;
            string failure = null;
            try
            {
                if (request.result != UnityWebRequest.Result.Success)
                {
                    failure = "HTTP " + request.responseCode + " " + (request.error ?? "");
                }
                else
                {
                    string json = request.downloadHandler?.text;
                    if (string.IsNullOrWhiteSpace(json) || json.Length > 2000000)
                    {
                        failure = "empty or oversized response";
                    }
                    else
                    {
                        var root = JObject.Parse(json);
                        var details = root["response"]?["publishedfiledetails"] as JArray;
                        if (details != null)
                        {
                            foreach (var entry in details)
                            {
                                if (entry["result"]?.Value<int>() != 1) continue;
                                string idStr = entry["publishedfileid"]?.Value<string>();
                                string title = entry["title"]?.Value<string>();
                                if (!ulong.TryParse(idStr, out ulong id) || string.IsNullOrWhiteSpace(title)) continue;
                                var version = batch.FirstOrDefault(item => item.Id == id);
                                if (version == null || !installed.TryGetValue(id, out var current) || !SameVersion(version, current)) continue;
                                titles[id] = new SteamTitleRecord { Id = id, Fingerprint = version.Fingerprint, Title = title };
                                retryAfter.Remove(id);
                                changed = true;
                            }
                        }
                    }
                }
            }
            catch (Exception error) { failure = "could not read results: " + error.Message; }
            if (changed) { Revision++; Save(); }
            Finish(failure);
        }

        private void Finish(string reason)
        {
            if (request != null)
            {
                try { if (!request.isDone) request.Abort(); } catch { }
                request.Dispose();
                request = null;
            }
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
        }
    }
}
