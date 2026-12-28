using System;
using System.Collections.Generic;

namespace ReusableSellerBoxes
{
    internal sealed class BoxSpec
    {
        internal readonly string Id;
        internal readonly string SpriteName;
        internal readonly string Name;
        internal readonly string ItemId;
        internal readonly int InnerW;
        internal readonly int InnerH;
        internal readonly int Capacity;
        internal readonly int UnitValue;
        internal readonly int Caliber;
        internal readonly bool Windowed;
        internal readonly string CategoryTag;

        internal BoxSpec(string id, string name, string itemId, int innerW, int innerH, int capacity, int unitValue, string categoryTag = null, string spriteName = null, int caliber = 0, bool windowed = false)
        {
            Id = id;
            SpriteName = spriteName ?? id;
            Name = name;
            ItemId = itemId;
            InnerW = innerW;
            InnerH = innerH;
            Capacity = capacity;
            UnitValue = unitValue;
            CategoryTag = categoryTag;
            Caliber = caliber;
            Windowed = windowed;
        }

        internal string SpriteForCount(int count)
        {
            if (Id == "pa_nightmare_dust")
                return "pa_nightmare_dust_" + Math.Min(Math.Max(count, 0), 10).ToString("D2");
            if (Windowed && count <= 0)
                return Id + "_empty";
            return SpriteName;
        }

        internal bool Accepts(GameItem item)
        {
            if (item == null) return false;
            if (Caliber != 0)
            {
                string id = item.identifier ?? "";
                bool idMatch = id == ItemId || id == ItemId + "_p" || id == ItemId + "_nl" || (Caliber == 25 && id == ItemId + "_s");
                if (idMatch && item.IsGameItemType("AMMUNITION") && !item.IsTag("AMMO_BOX_TAG"))
                    return !item.IsTag("GUN_CALIBER_TAG") || item.GetTagReadonly("GUN_CALIBER_TAG").GetInt() == Caliber;
                return false;
            }
            if (Id == "mw_foodpack_bandage_item")
                return item.identifier == "bandage_item" || item.identifier == "hemostatic_bandage_item" || item.identifier == "topical_bandage_item";
            if (Id == "pa_weapon_parts")
                return item.identifier == "gun_part" && item.unitCount == 1 && item.IsGameItemType("MATERIAL") && item.contentWindow == null && !item.IsTag("CONTAINER_TAG") && !item.IsTag("WEAPON_MOD_TAG") && !item.IsTag("GUN_FRAME_TAG");
            if (Id == "pa_attachments")
                return item.unitCount == 1 && !item.IsTag("CONTAINER_TAG") && (item.IsGameItemType("GUN_MOD") || item.IsTag("WEAPON_MOD_TAG"));
            if (Id == "pa_firearms")
                return item.unitCount == 1 && !item.IsTag("CONTAINER_TAG") && !item.IsGameItemType("GUN_MOD") && !item.IsGameItemType("AMMUNITION") &&
                       (GunHelper.IsSelfDefenceGun(item) || (item.contentWindow == null && item.IsTag("GUN_FRAME_TAG")));
            if (!string.IsNullOrEmpty(ItemId)) return item.identifier == ItemId;
            if (!string.IsNullOrEmpty(CategoryTag)) return item.IsGameItemType(CategoryTag);
            return false;
        }
    }

    internal static class BoxCatalog
    {
        internal static readonly BoxSpec[] All = new BoxSpec[]
        {
            // Ammo boxes (exact Cols x Rows, Limit, Caliber)
            new BoxSpec("pa_ammo_22", ".22 SR Ammo Box", "small_pistol_ammo", 10, 5, 50, 10, null, null, 22),
            new BoxSpec("pa_ammo_10", "10mm Ammo Box", "heavy_pistol_ammo", 10, 5, 50, 10, null, null, 10),
            new BoxSpec("pa_ammo_12", "12 Gauge Ammo Box", "shotgun_ammo", 10, 10, 50, 10, null, null, 12),
            new BoxSpec("pa_ammo_25", "25mm Ammo Box", "grenade_ammo", 10, 15, 50, 10, null, null, 25),
            // Dust & Salve
            new BoxSpec("pa_dream_dust", "Dream Dust Carton", "dream_dust", 5, 5, 25, 5),
            new BoxSpec("pa_nightmare_dust", "Nightmare Dust Bottle", "nightmare_dust", 5, 2, 10, 5, null, "pa_nightmare_dust_00"),
            new BoxSpec("pa_salve", "Nightingale's Salve Box", "salve", 10, 4, 10, 10),
            // Injectors
            new BoxSpec("pa_oxymore", "Oxymore Injector Box", "pink_injector", 8, 5, 10, 8, null, null, 0, true),
            new BoxSpec("pa_nomore", "Nomore Injector Box", "pink_alt_injector", 8, 5, 10, 8, null, null, 0, true),
            new BoxSpec("pa_immunivax", "Immunivax Injector Box", "large_purple_injector", 8, 5, 10, 8, null, null, 0, true),
            new BoxSpec("pa_synaprest", "Synaprest Injector Box", "black_injector", 8, 5, 10, 8, null, null, 0, true),
            new BoxSpec("pa_naloxgone", "Naloxgone Injector Box", "pure_white_injector", 8, 5, 10, 8, null, null, 0, true),
            // Pills
            new BoxSpec("pa_birth_control_pill", "Birth Control Pill Box", "birth_control_pill", 5, 4, 20, 5),
            new BoxSpec("pa_caffeine_pill", "Caffeine Pill Box", "caffeine_pill", 5, 4, 20, 5),
            new BoxSpec("pa_zyanide_pill", "Zyanide Pill Box", "zyanide_pill", 5, 4, 20, 5),
            new BoxSpec("pa_phanta_pill", "Phanta Pill Box", "fanta_pill", 5, 4, 20, 5),
            new BoxSpec("pa_phagimycin_pill", "Phagimycin Pill Box", "phagimycin_pill", 5, 4, 20, 5),
            new BoxSpec("pa_unlicensed_phagimycin_pill", "Unlicensed Phagimycin Pill Box", "unlicensed_phagimycin_pill", 5, 4, 20, 5),
            // Chemicals & Mini-bottles
            new BoxSpec("pa_common_chemical", "Common Chemical Supplies Box", "common_chemical", 6, 10, 10, 6),
            new BoxSpec("pa_restricted_chemical", "Restricted Chemical Supplies Box", "restricted_chemical", 6, 10, 10, 6),
            new BoxSpec("pa_mini_alcohol", "Mini Alcohol Bottle Box", "mini_bottle", 5, 4, 10, 5, null, "pa_legacy_recovery"),
            new BoxSpec("pa_lipobond", "Lipobond Agent Box", "med_bottle_small_pink", 5, 2, 10, 5, null, "pa_legacy_recovery"),
            new BoxSpec("pa_acidic_solution", "Acidic Solution Box", "med_bottle_red", 5, 4, 10, 5, null, "pa_legacy_recovery"),
            new BoxSpec("pa_basic_solution", "Basic Solution Box", "med_bottle_blue", 5, 4, 10, 5, null, "pa_legacy_recovery"),
            new BoxSpec("pa_sulfur", "Sulfur Box", "med_bottle_sulfur", 5, 4, 10, 5, null, "pa_legacy_recovery"),
            new BoxSpec("pa_catalytic_culture", "Catalytic Culture Box", "med_bottle_catalytic_culture", 5, 4, 10, 5, null, "pa_legacy_recovery"),
            new BoxSpec("pa_n_methylol", "N-Methylol Base Box", "med_bottle_violet", 5, 4, 10, 5, null, "pa_legacy_recovery"),
            new BoxSpec("pa_reducing_agent", "Reducing Agent Box", "med_bottle_orange", 5, 4, 10, 5, null, "pa_legacy_recovery"),
            new BoxSpec("pa_saltpeter", "Saltpeter Box", "med_bottle_saltpeter", 5, 2, 10, 5, null, "pa_legacy_recovery"),
            // Cases & Gun Parts
            new BoxSpec("pa_weapon_parts", "Gun Parts Box", "gun_part", 30, 20, 100, 30),
            new BoxSpec("pa_attachments", "Attachment Case", null, 16, 16, 64, 16, "ATTACHMENT"),
            new BoxSpec("pa_firearms", "Firearm Case", null, 20, 20, 64, 20, "GUN"),
            // Household boxes (exact Cols x Rows, Limit, and source item IDs)
            new BoxSpec("pa_house_water_filter", "Water Filter Box", "water_filter", 10, 6, 20, 8),
            new BoxSpec("pa_house_wine_yeast", "Yeast Box", "wine_yeast", 10, 4, 20, 8),
            new BoxSpec("pa_house_water_test_strip", "Water Test Strip Box", "water_test_container", 10, 4, 20, 8),
            new BoxSpec("pa_house_water_tablet", "Water Purification Tablet Box", "water_tablet_container", 10, 6, 20, 8),
            new BoxSpec("pa_house_coffee_bean", "Coffee Bean Box", "coffee_bean", 5, 4, 20, 8),
            new BoxSpec("pa_house_box_tampon", "PAX Tampon Carton", "box_tampon", 15, 12, 20, 8, null, null, 0, true),
            new BoxSpec("pa_house_pack_condom", "REX Condom Carton", "pack_condom", 10, 12, 20, 8, null, null, 0, true),
            new BoxSpec("pa_house_shampoo", "4-in-1 Wash Box", "shampoo", 10, 12, 20, 8),
            new BoxSpec("pa_house_toothpaste", "Toothpaste Box", "toothpaste", 15, 4, 20, 8),
            new BoxSpec("pa_house_paper_towel", "Paper Towel Box", "paper_towel", 10, 12, 20, 8),
            new BoxSpec("pa_house_toilet_paper", "Toilet Paper Box", "toilet_paper", 10, 8, 20, 8),
            // Food & Bandage Cartons (exact BoxLayout.FoodSize)
            new BoxSpec("mw_foodpack_bandage_item", "Bandage Box", "bandage_item", 5, 4, 10, 4),
            new BoxSpec("mw_foodpack_beis_icecream", "Bei's Ice Cream Carton", "beis_icecream", 6, 10, 10, 4),
            new BoxSpec("mw_foodpack_cat_bar", "Cat Bar Carton", "cat_bar", 10, 4, 10, 4),
            new BoxSpec("mw_foodpack_cup_noodle", "Cup Noodle Carton", "cup_noodle", 6, 10, 10, 4),
            new BoxSpec("mw_foodpack_energy_drink", "Energy Drink Carton", "energy_drink", 5, 4, 10, 4),
            new BoxSpec("mw_foodpack_galaxy_blend", "Galaxy Blend Carton", "galaxy_blend", 10, 4, 10, 4),
            new BoxSpec("mw_foodpack_li_eat_snackbar", "Li-Eat Snackbar Carton", "li_eat_snackbar", 6, 5, 10, 4),
            new BoxSpec("mw_foodpack_nudka", "Nudka Carton", "nudka", 10, 8, 10, 4),
            new BoxSpec("mw_foodpack_nutrifruit", "Nutrifruit Carton", "nutrifruit", 10, 4, 10, 4),
            new BoxSpec("mw_foodpack_processed_cheese", "Processed Cheese Carton", "processed_cheese", 10, 4, 10, 4),
            new BoxSpec("mw_foodpack_processed_juice", "Processed Juice Carton", "processed_juice", 10, 6, 10, 4),
            new BoxSpec("mw_foodpack_processed_meat", "Processed Meat Carton", "processed_meat", 10, 4, 10, 4),
            new BoxSpec("mw_foodpack_processed_milk", "Processed Milk Carton", "processed_milk", 10, 6, 10, 4),
            new BoxSpec("mw_foodpack_soda_red", "Red Soda Carton", "soda_red", 5, 4, 10, 4),
            new BoxSpec("mw_foodpack_water_ration", "Water Ration Carton", "water_ration", 10, 4, 10, 4),
            new BoxSpec("mw_foodpack_water_ration_small", "Small Water Ration Carton", "water_ration_small", 5, 4, 10, 4),
            new BoxSpec("mw_foodpack_zerochew", "Zerochew Carton", "zerochew", 1, 9, 9, 4)
        };

        internal static readonly Dictionary<string, BoxSpec> ByItemId = BuildItemIndex();
        internal static readonly HashSet<string> KnownSprites = BuildSpriteSet();

        private static Dictionary<string, BoxSpec> BuildItemIndex()
        {
            var map = new Dictionary<string, BoxSpec>(StringComparer.Ordinal);
            foreach (var spec in All)
                if (!string.IsNullOrEmpty(spec.ItemId) && !map.ContainsKey(spec.ItemId))
                    map[spec.ItemId] = spec;
            return map;
        }

        private static HashSet<string> BuildSpriteSet()
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            foreach (var spec in All)
            {
                set.Add(spec.Id);
                set.Add(spec.SpriteName);
            }
            return set;
        }

        internal static BoxSpec Match(GameItem item)
        {
            if (item == null) return null;
            if (ByItemId.TryGetValue(item.identifier, out var exact)) return exact;
            foreach (var spec in All)
                if (string.IsNullOrEmpty(spec.CategoryTag) && spec.Accepts(item))
                    return spec;
            return null;
        }
    }
}
