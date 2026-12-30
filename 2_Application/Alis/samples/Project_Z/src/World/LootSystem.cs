// --------------------------------------------------------------------------
//  File:LootSystem.cs
//  Alis: PROJECT Z - building-specific loot tables, container filling and variable item conditions
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The loot system class
    /// </summary>
    public static class LootSystem
    {
        /// <summary>
        /// The build tables
        /// </summary>
        private static readonly Dictionary<BuildingType, string[]> Tables = BuildTables();
        /// <summary>
        /// The counter
        /// </summary>
        private static readonly Dictionary<ContainerKind, float> Capacities = new Dictionary<ContainerKind, float>
        {
            [ContainerKind.Fridge] = 25f, [ContainerKind.Wardrobe] = 28f, [ContainerKind.Drawer] = 16f, [ContainerKind.Shelf] = 24f,
            [ContainerKind.Crate] = 38f, [ContainerKind.Locker] = 30f, [ContainerKind.Trash] = 12f, [ContainerKind.Counter] = 22f
        };

        /// <summary>
        /// Capacities the for using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The float</returns>
        public static float CapacityFor(ContainerKind kind) => Capacities.TryGetValue(kind, out float cap) ? cap : 25f;

        /// <summary>
        /// Builds the tables
        /// </summary>
        /// <returns>The </returns>
        private static Dictionary<BuildingType, string[]> BuildTables()
        {
            string[] house =
            {
                "canned_beans", "canned_soup", "canned_fish", "bread", "chips", "apple", "water_bottle", "soda", "milk", "empty_bottle",
                "bandage", "cloth", "tshirt", "jeans", "jacket", "flashlight", "battery", "battery_radio", "book_novel", "cooking_pot",
                "kitchen_knife", "baseball_bat", "hammer", "screwdriver", "planks", "nails", "duct_tape", "matches", "soap", "cooking_oil",
                "first_aid_kit", "painkillers", "purification_tablets", "sewing_kit", "backpack"
            };
            string[] hospital =
            {
                "bandage", "bandage", "bandage", "gauze", "gauze", "disinfectant", "painkillers", "antibiotics", "suture_kit", "first_aid_kit",
                "vitamins", "purification_tablets", "cloth", "tshirt", "soap", "book_medicine", "empty_bottle", "water_bottle", "canned_soup"
            };
            string[] police =
            {
                "pistol", "ammo_9mm", "ammo_9mm", "ammo_shells", "baseball_bat", "vest", "tactical_vest", "flashlight", "walkie_talkie",
                "bandage", "handcuffs", "duct_tape", "battery", "first_aid_kit", "battery_radio", "revolver", "ammo_357", "donut_placeholder_skip"
            };
            string[] supermarket =
            {
                "canned_beans", "canned_beans", "canned_soup", "canned_fish", "bread", "chips", "chocolate", "cereal", "apple", "water_bottle",
                "water_bottle", "soda", "milk", "cooking_oil", "matches", "soap", "empty_bottle", "purification_tablets", "cooking_pot", "kitchen_knife", "book_cooking"
            };
            string[] industrial =
            {
                "planks", "planks", "nails", "metal_parts", "metal_parts", "duct_tape", "rope", "scrap_metal", "electronics", "wire", "battery",
                "fuel_can", "engine_part", "tire", "car_battery", "fuel_pump_part", "wrench", "screwdriver", "saw", "hammer", "crowbar",
                "flashlight", "canned_beans", "water_bottle", "bandage", "matches", "gas_mask_skip"
            };
            string[] school =
            {
                "book_novel", "book_medicine", "book_repair", "book_cooking", "backpack", "apple", "water_bottle", "bandage", "cloth",
                "empty_bottle", "sneakers", "pencil_case_skip", "canned_soup", "cooking_pot", "first_aid_kit"
            };
            string[] military =
            {
                "rifle", "carbine", "smg", "pistol", "shotgun", "ammo_762", "ammo_556", "ammo_9mm", "ammo_shells", "mre", "mre", "water_bottle",
                "first_aid_kit", "tactical_vest", "helmet", "bandage", "antibiotics", "fuel_can", "walkie_talkie", "battery_radio", "duct_tape"
            };
            string[] gas =
            {
                "soda", "soda", "chips", "chocolate", "water_bottle", "canned_beans", "fuel_can", "fuel_can", "fuel_pump_part", "engine_part",
                "tire", "wrench", "screwdriver", "duct_tape", "matches", "flashlight", "empty_bottle", "battery", "road_map_skip"
            };
            string[] restaurant =
            {
                "canned_soup", "canned_beans", "cooking_oil", "kitchen_knife", "cooking_pot", "matches", "water_bottle", "bread", "raw_meat",
                "soda", "soap", "cloth", "drawer_knife_skip"
            };
            string[] shop =
            {
                "tshirt", "jeans", "jacket", "raincoat", "sneakers", "boots", "backpack", "large_backpack", "battery", "flashlight",
                "duct_tape", "canned_beans", "water_bottle", "book_novel", "soap", "sewing_kit", "thread", "leather", "cloth"
            };
            string[] office =
            {
                "book_novel", "book_repair", "battery", "electronics", "flashlight", "canned_beans", "water_bottle", "bandage", "duct_tape",
                "soap", "battery_radio", "computer_skip"
            };
            string[] farm =
            {
                "seeds", "seeds", "fertilizer", "canned_beans", "canned_soup", "water_bottle", "bread", "raw_meat", "shovel", "rope", "hammer",
                "planks", "nails", "bandage", "soap", "cooking_pot", "matches", "apple", "book_cooking"
            };
            Dictionary<BuildingType, string[]> t = new Dictionary<BuildingType, string[]>();
            t[BuildingType.House] = house; t[BuildingType.Apartment] = house; t[BuildingType.Cabin] = house; t[BuildingType.Farmhouse] = farm; t[BuildingType.Barn] = farm;
            t[BuildingType.Hospital] = hospital; t[BuildingType.PoliceStation] = police; t[BuildingType.Supermarket] = supermarket;
            t[BuildingType.Warehouse] = industrial; t[BuildingType.Workshop] = industrial; t[BuildingType.Garage] = industrial;
            t[BuildingType.School] = school; t[BuildingType.Military] = military; t[BuildingType.GasStation] = gas;
            t[BuildingType.Restaurant] = restaurant; t[BuildingType.Shop] = shop; t[BuildingType.Office] = office;
            return t;
        }

        /// <summary>
        /// Tables the for using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The string array</returns>
        public static string[] TableFor(BuildingType type)
        {
            return Tables.TryGetValue(type, out string[] table) ? table : Tables[BuildingType.House];
        }

        /// <summary>
        /// Valids the loot id using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The bool</returns>
        private static bool ValidLootId(string id)
        {
            return !string.IsNullOrEmpty(id) && !id.EndsWith("_skip", StringComparison.Ordinal) && ItemDatabase.Exists(id);
        }

        /// <summary>
        /// Fills the container using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="container">The container</param>
        /// <param name="type">The type</param>
        /// <param name="district">The district</param>
        /// <param name="lootMultiplier">The loot multiplier</param>
        public static void FillContainer(WorldState world, WorldContainer container, BuildingType type, District district, float lootMultiplier = 1f)
        {
            if (world == null || container == null) return;
            float abundance = Math.Max(0.1f, world.Rules.LootAbundance * lootMultiplier * DistrictLootFactor(district));
            float emptyChance = 1f - Math.Min(0.92f, 0.64f * abundance);
            container.Items.Clear();
            container.CapacityKg = CapacityFor(container.Kind);
            container.Searched = false;
            if (world.Rng.Chance(emptyChance)) return;
            int rolls = 1 + (int)(abundance * (0.8f + world.Rng.NextFloat() * 2.4f));
            if (container.Kind == ContainerKind.Locker || container.Kind == ContainerKind.Crate) rolls += 1;
            if (container.Kind == ContainerKind.Trash) { rolls = 1; if (world.Rng.Chance(0.35f)) return; }
            string[] table = TableFor(type);
            float weightUsed = 0f;
            for (int i = 0; i < rolls; i++)
            {
                string id = table[world.Rng.NextInt(0, table.Length)];
                if (!ValidLootId(id)) continue;
                if (container.Kind == ContainerKind.Fridge && !IsColdLoot(id)) id = world.Rng.Chance(0.5f) ? "water_bottle" : "canned_soup";
                ItemDefinition def = ItemDatabase.Get(id);
                if (def == null) continue;
                if (weightUsed + def.Weight > container.CapacityKg) continue;
                int qty = def.MaxStack > 1 && world.Rng.Chance(0.35f) ? Math.Min(def.MaxStack, 1 + world.Rng.NextInt(0, 3)) : 1;
                if (def.IsMeleeWeapon || def.IsFirearm || def.Category == ItemCategory.Clothing || def.Category == ItemCategory.Tool)
                    qty = 1;
                float condition = def.Durability > 0f || def.IsMeleeWeapon || def.IsFirearm ? 0.45f + world.Rng.NextFloat() * 0.55f : 1f;
                float freshness = def.IsPerishable ? Math.Max(0.28f, 0.55f + world.Rng.NextFloat() * 0.45f) : 1f;
                int added = InventorySystem.AddItems(container.Items, id, qty, condition, freshness);
                if (added <= 0) break;
                weightUsed += def.Weight * added;
                TryAttachAmmoForWeapon(container.Items, id, world);
            }
        }

        /// <summary>
        /// Tries the attach ammo for weapon using the specified container inventory
        /// </summary>
        /// <param name="containerInventory">The container inventory</param>
        /// <param name="weaponId">The weapon id</param>
        /// <param name="world">The world</param>
        private static void TryAttachAmmoForWeapon(List<ItemStack> containerInventory, string weaponId, WorldState world)
        {
            ItemDefinition weapon = ItemDatabase.Get(weaponId);
            if (weapon == null || !weapon.IsFirearm || string.IsNullOrEmpty(weapon.AmmoId)) return;
            if (world.Rng.Chance(0.55f))
            {
                int qty = Math.Min(weapon.MagazineSize, 4 + world.Rng.NextInt(0, 10));
                InventorySystem.AddItems(containerInventory, weapon.AmmoId, qty);
            }
        }

        /// <summary>
        /// Ises the cold loot using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The bool</returns>
        private static bool IsColdLoot(string id)
        {
            return id == "milk" || id == "raw_meat" || id == "fish_raw" || id == "water_bottle" || id == "soda" || id == "canned_soup" || id == "canned_beans" || id == "canned_fish" || id == "apple" || id == "bread" || id == "chips" || id == "chocolate" || id == "cereal";
        }

        /// <summary>
        /// Districts the loot factor using the specified district
        /// </summary>
        /// <param name="district">The district</param>
        /// <returns>The float</returns>
        public static float DistrictLootFactor(District district)
        {
            switch (district)
            {
                case District.Abandoned: return 0.55f;
                case District.Forest: return 0.55f;
                case District.Rural: return 0.8f;
                case District.Residential: return 0.95f;
                case District.Downtown: return 1.15f;
                case District.Hospital: return 1.15f;
                case District.Police: return 1.2f;
                case District.Supermarket: return 1.3f;
                case District.Military: return 1.35f;
                default: return 1f;
            }
        }

        /// <summary>
        /// Fills the vehicle cargo using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="abundance">The abundance</param>
        /// <returns>The added</returns>
        public static int FillVehicleCargo(WorldState world, Vehicle vehicle, float abundance = 0.6f)
        {
            if (world == null || vehicle == null) return 0;
            if (!world.Rng.Chance(Math.Min(0.85f, 0.45f * abundance + 0.2f))) return 0;
            string[] pool = { "duct_tape", "bandage", "water_bottle", "canned_beans", "planks", "nails", "cloth", "battery", "flashlight", "ammo_9mm", "tire", "engine_part", "fuel_can" };
            int count = 1 + world.Rng.NextInt(0, 3);
            int added = 0;
            for (int i = 0; i < count; i++)
            {
                string id = pool[world.Rng.NextInt(0, pool.Length)];
                int qty = id == "nails" ? 6 : id == "ammo_9mm" ? 6 + world.Rng.NextInt(0, 6) : 1;
                if (InventorySystem.AddItems(new Inventory { Items = vehicle.Cargo }, id, qty) > 0) added++;
            }
            return added;
        }
    }
}
