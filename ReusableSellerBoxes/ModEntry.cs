using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ReusableSellerBoxes
{
    public sealed class ModEntry : IMod
    {
        internal const string ModId = "reusable_seller_boxes";
        internal static bool Enabled;
        internal static ModLog Log;
        internal static ConfigEntry<int> ChanceBelowHalf;
        internal static ConfigEntry<int> ChanceAboveHalf;
        internal static ConfigEntry<int> ChanceFull;
        private GameObject host;

        public void Init(ModManifest manifest)
        {
            Log = new ModLog(manifest);
            var cfg = ModConfig.For(ModId);
            ChanceBelowHalf = cfg.Define("ChanceBelowHalf", 5, "Seller Boxing (%)",
                () => "Half full or less (%)", 0, 100, () => "Chance (0-100) for a seller's items to come boxed when filling half or less of a box.");
            ChanceAboveHalf = cfg.Define("ChanceAboveHalf", 30, "Seller Boxing (%)",
                () => "More than half full (%)", 0, 100, () => "Chance (0-100) for a seller's items to come boxed when filling more than half of a box.");
            ChanceFull = cfg.Define("ChanceFull", 100, "Seller Boxing (%)",
                () => "Full box (%)", 0, 100, () => "Chance (0-100) for a seller's items to come boxed when enough items exist to fill a box (overflow repeats for remaining items).");
        }

        public void OnEnable()
        {
            Enabled = true;
            ModHook.OnModItemDirectoryInit += RegisterBoxes;
            ModHook.OnGameLoadedLate += RepairLoadedBoxes;
            host = new GameObject("ReusableSellerBoxes");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.AddComponent<SellerBoxer>();
            Log?.Log($"Reusable Seller Boxes enabled ({BoxCatalog.All.Length} box types).");
        }

        public void OnDisable()
        {
            Enabled = false;
            ModHook.OnModItemDirectoryInit -= RegisterBoxes;
            ModHook.OnGameLoadedLate -= RepairLoadedBoxes;
            if (host != null) UnityEngine.Object.Destroy(host);
            host = null;
            Log?.Log("Reusable Seller Boxes disabled.");
        }

        private static void RepairLoadedBoxes()
        {
            if (!Enabled || EmporiumEntry.Instance == null) return;
            var byId = new Dictionary<string, BoxSpec>(StringComparer.Ordinal);
            foreach (var s in BoxCatalog.All) byId[s.Id] = s;
            var inventories = new GameInventory[]
            {
                EmporiumEntry.Instance.invElement,
                EmporiumEntry.Instance.frontInvinvElement,
                EmporiumEntry.Instance.backInvinvElement,
                EmporiumEntry.Instance.afterhourInventory
            };
            foreach (var inv in inventories)
            {
                if (inv == null || inv.childItems == null) continue;
                RepairTree(inv.childItems, byId);
            }
        }

        private static void RepairTree(IEnumerable<GameItem> items, Dictionary<string, BoxSpec> byId)
        {
            foreach (var item in items)
            {
                if (item == null) continue;
                if (byId.TryGetValue(item.identifier, out var spec) && item.spriteAtlasPath != ModId)
                {
                    item.SetSpriteAndShape(ModId, spec.SpriteName);
                }
                var children = item.FindAllChildItems();
                if (children != null && children.Count > 0)
                {
                    foreach (var child in children)
                        if (child != null && byId.TryGetValue(child.identifier, out var cspec) && child.spriteAtlasPath != ModId)
                            child.SetSpriteAndShape(ModId, cspec.SpriteName);
                }
            }
        }

        private static void RegisterBoxes(ModItemDirectory dir)
        {
            if (dir == null) return;
            foreach (var spec in BoxCatalog.All)
            {
                var captured = spec;
                dir.factoryDictionary[captured.Id] = () => CreateBox(captured);
            }
        }

        internal static GameItem CreateBox(BoxSpec spec)
        {
            var (window, inv) = DirectoryUtils.CreateGridWindow(spec.InnerW, spec.InnerH);
            GameItem box = ItemDirectory.CreateEmptyItem(spec.Id)
                .SetSpriteAndShape(ModId, spec.SpriteForCount(0))
                .SetContentWindow(window);
            box.SetName(spec.Name);
            box.unitValue = spec.UnitValue;
            box.shortDescription = $"Reusable container. Holds up to {spec.Capacity} matching items. Does not disappear when emptied.";
            ContainerHelper.InitContainerItemTagOnly(box);
            box.EnableTag("STORABLE_PACKAGE_TAG");
            inv.EnableTag("NO_HOPPER_INVENTORY_TAG");
            AudioHelper.InitCartonBox(box);
            void RefreshArt()
            {
                string desired = spec.SpriteForCount(inv.childItems?.Count ?? 0);
                if (box.spriteAtlasPath != ModId || box.spritePath != desired)
                    box.SetSpriteAndShape(ModId, desired);
            }
            box.onLoaded = (Action<GameItem>)Delegate.Combine(box.onLoaded, new Action<GameItem>(loaded =>
            {
                if (loaded == null) return;
                loaded.EnableTag("STORABLE_PACKAGE_TAG");
                RefreshArt();
            }));
            inv.onSlotAddItemEndFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(inv.onSlotAddItemEndFunc,
                (Action<GameItem, GameInventory, SlotMarker>)((_, _, _) => RefreshArt()));
            inv.onSlotRemoveItemEndFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(inv.onSlotRemoveItemEndFunc,
                (Action<GameItem, GameInventory, SlotMarker>)((_, _, _) => RefreshArt()));
            inv.mayInventoryAddItemFunc = (item, dest) =>
                item != null &&
                item != box &&
                dest == inv &&
                !inv.IsInsertLocked() &&
                !item.IsTag("BACKPACK_TAG") &&
                spec.Accepts(item) &&
                (item.parentInventory == inv || inv.childItems.Count < spec.Capacity);
            return box;
        }
    }

    public sealed class SellerBoxer : MonoBehaviour
    {
        private StoreClientInstance processedClient;
        private readonly System.Random rng = new System.Random();

        private void LateUpdate()
        {
            if (!ModEntry.Enabled || EmporiumEntry.Instance == null) return;
            var store = PlayerStore.Instance;
            if (store == null) return;
            var client = store.currentClientInstance;
            if (client == null)
            {
                processedClient = null;
                return;
            }
            if (client == processedClient || !store.isClientArrived) return;
            var front = EmporiumEntry.Instance.frontInvinvElement;
            if (front == null || front.childItems == null || front.childItems.Count == 0) return;

            processedClient = client;
            try
            {
                BoxSellerItems(front);
            }
            catch (Exception ex)
            {
                ModEntry.Log?.Warning("Seller boxing skipped: " + ex.Message);
            }
        }

        private void BoxSellerItems(GameGridInventory front)
        {
            var groups = new Dictionary<BoxSpec, List<GameItem>>();
            foreach (var item in new List<GameItem>(front.childItems))
            {
                if (item == null || GeneralHelper.IsItemOwned(item)) continue;
                var spec = BoxCatalog.Match(item);
                if (spec == null) continue;
                if (!groups.TryGetValue(spec, out var list))
                {
                    list = new List<GameItem>();
                    groups[spec] = list;
                }
                list.Add(item);
            }

            int fullChance = Mathf.Clamp(ModEntry.ChanceFull?.Value ?? 100, 0, 100);
            int aboveHalfChance = Mathf.Clamp(ModEntry.ChanceAboveHalf?.Value ?? 30, 0, 100);
            int belowHalfChance = Mathf.Clamp(ModEntry.ChanceBelowHalf?.Value ?? 5, 0, 100);

            foreach (var kv in groups)
            {
                BoxSpec spec = kv.Key;
                List<GameItem> items = kv.Value;
                int idx = 0;
                while (idx < items.Count)
                {
                    int remaining = items.Count - idx;
                    int take = Math.Min(remaining, spec.Capacity);
                    int chance;
                    if (take >= spec.Capacity) chance = fullChance;
                    else if (take * 2 > spec.Capacity) chance = aboveHalfChance;
                    else chance = belowHalfChance;

                    if (rng.Next(100) < chance)
                    {
                        TryPackBatch(front, spec, items, idx, take);
                    }
                    idx += take;
                }
            }
        }

        private static void TryPackBatch(GameGridInventory front, BoxSpec spec, List<GameItem> items, int start, int count)
        {
            GameItem box = DirectoryMaster.Item(spec.Id);
            if (box == null) return;
            GeneralHelper.SetItemOwned(box, own: false);
            var packed = new List<GameItem>();
            for (int i = 0; i < count; i++)
            {
                var item = items[start + i];
                if (item == null) continue;
                var slot = box.TryFindOneValidInventorySlot(item);
                if (slot != null && slot.TryAcceptOnce() > 0)
                {
                    GeneralHelper.SetItemOwned(item, own: false);
                    packed.Add(item);
                }
            }
            if (packed.Count == 0) return;
            if (GraphUtils.TryAcceptAll(front, box) == 0)
            {
                // Roll back onto front counter if box doesn't fit.
                foreach (var item in packed)
                {
                    GeneralHelper.SetItemOwned(item, own: false);
                    GraphUtils.TryAcceptAll(front, item);
                }
            }
        }
    }

    [HarmonyPatch(typeof(RenderHandler), "LoadFromAtlas")]
    internal static class AtlasRedirectPatch
    {
        private static bool Prefix(string atlasPath, string name, ref Sprite __result)
        {
            if (!ModEntry.Enabled || string.IsNullOrEmpty(name)) return true;
            if (atlasPath != ModEntry.ModId && atlasPath != "ps.materialworkshop") return true;
            var mod = ModLoader.Mods?.Find(m => m?.Manifest?.ID == ModEntry.ModId);
            if (mod != null && mod.Sprites != null && mod.Sprites.TryGetValue(name, out var sprite) && sprite != null)
            {
                __result = sprite;
                return false;
            }
            return true;
        }
    }
}
