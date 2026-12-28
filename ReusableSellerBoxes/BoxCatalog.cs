using System;
using System.Collections.Generic;

namespace ReusableSellerBoxes
{
    internal sealed class BoxSpec
    {
        internal readonly string Id;
        internal readonly string Name;
        internal readonly string ItemId;
        internal readonly int GridW;
        internal readonly int GridH;
        internal readonly int Capacity;
        internal readonly int UnitValue;
        internal readonly string CategoryTag;

        internal BoxSpec(string id, string name, string itemId, int gridW, int gridH, int capacity, int unitValue, string categoryTag = null)
        {
            Id = id;
            Name = name;
            ItemId = itemId;
            GridW = gridW;
            GridH = gridH;
            Capacity = capacity;
            UnitValue = unitValue;
            CategoryTag = categoryTag;
        }

        internal bool Accepts(GameItem item)
        {
            if (item == null) return false;
            if (!string.IsNullOrEmpty(ItemId)) return item.identifier == ItemId;
            if (!string.IsNullOrEmpty(CategoryTag)) return item.IsGameItemType(CategoryTag);
            return false;
        }
    }

    internal static class BoxCatalog
    {
        internal static readonly BoxSpec[] All = new BoxSpec[]
        {
            // Ammo boxes
            new BoxSpec("pa_ammo_22", ".22 SR Ammo Box", "small_pistol_ammo", 2, 1, 5, 10),
            new BoxSpec("pa_ammo_10", "10mm Ammo Box", "heavy_pistol_ammo", 2, 1, 5, 10),
            new BoxSpec("pa_ammo_12", "12 Gauge Ammo Box", "shotgun_ammo", 2, 2, 10, 10),
            new BoxSpec("pa_ammo_25", "25mm Ammo Box", "grenade_ammo", 4, 2, 15, 10),
            // Dust & Salve
            new BoxSpec("pa_dream_dust", "Dream Dust Carton", "dream_dust", 4, 2, 5, 5),
            new BoxSpec("pa_nightmare_dust", "Nightmare Dust Bottle", "nightmare_dust", 1, 3, 2, 5),
            new BoxSpec("pa_salve", "Nightingale's Salve Box", "salve", 3, 2, 4, 10),
            // Injectors
            new BoxSpec("pa_oxymore", "Oxymore Injector Box", "pink_injector", 4, 2, 5, 8),
            new BoxSpec("pa_nomore", "Nomore Injector Box", "pink_alt_injector", 4, 2, 5, 8),
            new BoxSpec("pa_immunivax", "Immunivax Injector Box", "large_purple_injector", 4, 2, 5, 8),
            new BoxSpec("pa_synaprest", "Synaprest Injector Box", "black_injector", 4, 2, 5, 8),
            new BoxSpec("pa_naloxgone", "Naloxgone Injector Box", "pure_white_injector", 4, 2, 5, 8),
            // Pills
            new BoxSpec("pa_birth_control_pill", "Birth Control Pill Box", "birth_control_pill", 2, 2, 4, 5),
            new BoxSpec("pa_caffeine_pill", "Caffeine Pill Box", "caffeine_pill", 2, 2, 4, 5),
            new BoxSpec("pa_zyanide_pill", "Zyanide Pill Box", "zyanide_pill", 2, 2, 4, 5),
            new BoxSpec("pa_phanta_pill", "Phanta Pill Box", "fanta_pill", 2, 2, 4, 5),
            new BoxSpec("pa_phagimycin_pill", "Phagimycin Pill Box", "phagimycin_pill", 2, 2, 4, 5),
            new BoxSpec("pa_unlicensed_phagimycin_pill", "Unlicensed Phagimycin Pill Box", "unlicensed_phagimycin_pill", 2, 2, 4, 5),
            // Chemicals & Mini-bottles
            new BoxSpec("pa_common_chemical", "Common Chemical Supplies Box", "common_chemical", 3, 2, 10, 6),
            new BoxSpec("pa_restricted_chemical", "Restricted Chemical Supplies Box", "restricted_chemical", 3, 2, 10, 6),
            new BoxSpec("pa_mini_alcohol", "Mini Alcohol Bottle Box", "mini_bottle", 2, 2, 4, 5),
            new BoxSpec("pa_lipobond", "Lipobond Agent Box", "med_bottle_small_pink", 2, 2, 2, 5),
            new BoxSpec("pa_acidic_solution", "Acidic Solution Box", "med_bottle_red", 2, 2, 4, 5),
            new BoxSpec("pa_basic_solution", "Basic Solution Box", "med_bottle_blue", 2, 2, 4, 5),
            new BoxSpec("pa_sulfur", "Sulfur Box", "med_bottle_sulfur", 2, 2, 4, 5),
            new BoxSpec("pa_catalytic_culture", "Catalytic Culture Box", "med_bottle_catalytic_culture", 2, 2, 4, 5),
            new BoxSpec("pa_n_methylol", "N-Methylol Base Box", "med_bottle_violet", 2, 2, 4, 5),
            new BoxSpec("pa_reducing_agent", "Reducing Agent Box", "med_bottle_orange", 2, 2, 4, 5),
            new BoxSpec("pa_saltpeter", "Saltpeter Box", "med_bottle_saltpeter", 2, 2, 2, 5),
            // Cases & Gun Parts
            new BoxSpec("pa_weapon_parts", "Gun Parts Box", "gun_part", 5, 2, 20, 30),
            new BoxSpec("pa_attachments", "Attachment Case", null, 5, 4, 16, 16, "ATTACHMENT"),
            new BoxSpec("pa_firearms", "Firearm Case", null, 5, 4, 20, 20, "GUN"),
            // Food & Bandage Cartons
            new BoxSpec("mw_foodpack_bandage_item", "Bandage Box", "bandage_item", 2, 2, 6, 4),
            new BoxSpec("mw_foodpack_beis_icecream", "Bei's Ice Cream Carton", "beis_icecream", 3, 2, 6, 4),
            new BoxSpec("mw_foodpack_cat_bar", "Cat Bar Carton", "cat_bar", 2, 2, 6, 4),
            new BoxSpec("mw_foodpack_cup_noodle", "Cup Noodle Carton", "cup_noodle", 3, 2, 6, 4),
            new BoxSpec("mw_foodpack_energy_drink", "Energy Drink Carton", "energy_drink", 3, 2, 6, 4),
            new BoxSpec("mw_foodpack_galaxy_blend", "Galaxy Blend Carton", "galaxy_blend", 3, 2, 6, 4),
            new BoxSpec("mw_foodpack_li_eat_snackbar", "Li-Eat Snackbar Carton", "li_eat_snackbar", 2, 2, 6, 4),
            new BoxSpec("mw_foodpack_nudka", "Nudka Carton", "nudka", 3, 2, 6, 4),
            new BoxSpec("mw_foodpack_nutrifruit", "Nutrifruit Carton", "nutrifruit", 3, 2, 6, 4),
            new BoxSpec("mw_foodpack_processed_cheese", "Processed Cheese Carton", "processed_cheese", 2, 2, 6, 4),
            new BoxSpec("mw_foodpack_processed_juice", "Processed Juice Carton", "processed_juice", 3, 2, 6, 4),
            new BoxSpec("mw_foodpack_processed_meat", "Processed Meat Carton", "processed_meat", 3, 2, 6, 4),
            new BoxSpec("mw_foodpack_processed_milk", "Processed Milk Carton", "processed_milk", 3, 2, 6, 4),
            new BoxSpec("mw_foodpack_soda_red", "Red Soda Carton", "soda_red", 3, 2, 6, 4),
            new BoxSpec("mw_foodpack_water_ration", "Water Ration Carton", "water_ration", 3, 2, 6, 4),
            new BoxSpec("mw_foodpack_water_ration_small", "Small Water Ration Carton", "water_ration_small", 2, 2, 6, 4),
            new BoxSpec("mw_foodpack_zerochew", "Zerochew Carton", "zerochew", 2, 2, 6, 4)
        };

        internal static readonly Dictionary<string, BoxSpec> ByItemId = BuildItemIndex();

        private static Dictionary<string, BoxSpec> BuildItemIndex()
        {
            var map = new Dictionary<string, BoxSpec>(StringComparer.Ordinal);
            foreach (var spec in All)
                if (!string.IsNullOrEmpty(spec.ItemId) && !map.ContainsKey(spec.ItemId))
                    map[spec.ItemId] = spec;
            return map;
        }

        internal static BoxSpec Match(GameItem item)
        {
            if (item == null) return null;
            if (ByItemId.TryGetValue(item.identifier, out var exact)) return exact;
            return null;
        }
    }
}
