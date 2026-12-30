// --------------------------------------------------------------------------
//  File:SurvivalItemDatabase.cs
//  Alis: WILDERNESS - The Last Survivor - item definitions and database
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Survival
{
    /// <summary>Static definition of one inventory item.</summary>
    public sealed class ItemDef
    {
        /// <summary>Gets or sets unique item id.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets display name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets category.</summary>
        public ItemCategory Category { get; set; }

        /// <summary>Gets or sets maximum stack size.</summary>
        public int MaxStack { get; set; } = 99;

        /// <summary>Gets or sets icon resource path.</summary>
        public string IconResource { get; set; } = string.Empty;

        /// <summary>Gets or sets food condition.</summary>
        public FoodState FoodState { get; set; }

        /// <summary>Gets or sets hunger restored when eaten.</summary>
        public float HungerRestore { get; set; }

        /// <summary>Gets or sets thirst restored when consumed.</summary>
        public float ThirstRestore { get; set; }

        /// <summary>Gets or sets health restored when consumed.</summary>
        public float HealthRestore { get; set; }

        /// <summary>Gets or sets poison chance when eaten raw/spoiled.</summary>
        public float PoisonChance { get; set; }

        /// <summary>Gets or sets whether it cures poison.</summary>
        public bool CuresPoison { get; set; }

        /// <summary>Gets or sets seconds until food spoils (0 = never).</summary>
        public float SpoilageSeconds { get; set; }

        /// <summary>Gets or sets item id produced when spoiled.</summary>
        public string SpoilIntoItemId { get; set; } = string.Empty;

        /// <summary>Gets or sets tool/weapon family.</summary>
        public ToolKind ToolKind { get; set; }

        /// <summary>Gets or sets tool tier (1 primitive, 2 iron).</summary>
        public int ToolTier { get; set; }

        /// <summary>Gets or sets maximum durability (0 = not a durable tool).</summary>
        public float MaxDurability { get; set; }

        /// <summary>Gets or sets gathering speed multiplier.</summary>
        public float GatherEfficiency { get; set; } = 1f;

        /// <summary>Gets or sets melee damage when used as a weapon.</summary>
        public float AttackDamage { get; set; }

        /// <summary>Gets or sets melee reach in pixels.</summary>
        public float AttackRange { get; set; }

        /// <summary>Gets or sets full attack cycle in seconds.</summary>
        public float AttackCooldown { get; set; } = 0.5f;

        /// <summary>Gets or sets water capacity for containers.</summary>
        public int WaterCapacity { get; set; }

        /// <summary>Gets or sets damage reduction in [0, 1] for armor.</summary>
        public float ArmorReduction { get; set; }

        /// <summary>Gets or sets materials used to repair the item.</summary>
        public ItemRequirement[] RepairMaterials { get; set; } = Array.Empty<ItemRequirement>();

        /// <summary>Gets whether the item is a tool or weapon.</summary>
        public bool IsToolOrWeapon => Category == ItemCategory.Tools || Category == ItemCategory.Weapons;

        /// <summary>Gets whether the item is food.</summary>
        public bool IsFood => Category == ItemCategory.Food;

        /// <summary>Gets whether the item is armor.</summary>
        public bool IsArmor => Category == ItemCategory.Equipment;
    }

    /// <summary>Static database of every item in Wilderness.</summary>
    public static class ItemDatabase
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly Dictionary<string, ItemDef> ById = Build();

        /// <summary>Gets all item definitions.</summary>
        public static IReadOnlyDictionary<string, ItemDef> All => ById;

        /// <summary>Gets number of item definitions.</summary>
        public static int Count => ById.Count;

        /// <summary>Gets an item definition by id.</summary>
        /// <param name="id">Item id.</param>
        /// <returns>Definition or null.</returns>
        public static ItemDef Get(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            return ById.TryGetValue(id, out ItemDef def) ? def : null;
        }

        /// <summary>Returns true when the id exists.</summary>
        /// <param name="id">Item id.</param>
        /// <returns>Existence.</returns>
        public static bool Exists(string id)
        {
            return !string.IsNullOrEmpty(id) && ById.ContainsKey(id);
        }

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>The map</returns>
        private static Dictionary<string, ItemDef> Build()
        {
            List<ItemDef> list = new List<ItemDef>
            {
                // Resources
                Item("wood", "WOOD", ItemCategory.Resources, "Rough logs cut from trees. Used in tools, fires and building."),
                Item("stone", "STONE", ItemCategory.Resources, "Sturdy stones gathered from rocks. Used in tools and structures."),
                Item("fiber", "FIBER", ItemCategory.Resources, "Plant fibers twisted into rope and bandages."),
                Item("iron_ore", "IRON ORE", ItemCategory.Resources, "Raw iron ore. Smelt it in a furnace to make ingots."),
                Item("coal", "COAL", ItemCategory.Resources, "Dark coal that fuels the furnace."),
                Item("crystal", "CRYSTAL", ItemCategory.Resources, "A rare glowing crystal from mountain peaks."),
                Item("herb", "HERB", ItemCategory.Resources, "Aromatic medicinal herb used to brew remedies."),
                Item("leather", "LEATHER", ItemCategory.Resources, "Tough hide taken from hunted animals."),
                Item("bone", "BONE", ItemCategory.Resources, "Sturdy bone left behind by creatures."),
                Item("shell", "SEASHELL", ItemCategory.Resources, "A spiral shell collected on the beach."),
                // Materials
                Item("wood_plank", "WOODEN PLANK", ItemCategory.Materials, "Dressed wood ready for building projects."),
                Item("rope", "ROPE", ItemCategory.Materials, "Twisted fiber cord for tools and bindings."),
                Item("iron_ingot", "IRON INGOT", ItemCategory.Materials, "Smelted iron ready for advanced tools and armor."),
                // Food
                Food("berry", "BERRY", "Sweet wild berries.", FoodState.Raw, 8f, 2f, 0f, 0f, 600f),
                Food("apple", "APPLE", "Crisp forest apple.", FoodState.Raw, 12f, 3f, 0f, 0f, 600f),
                Food("raw_meat", "RAW MEAT", "Fresh meat. Cook it to make it safer and more filling.", FoodState.Raw, 9f, 0f, 0f, 0.25f, 420f),
                Food("cooked_meat", "COOKED MEAT", "Roasted meat, filling and safe.", FoodState.Cooked, 32f, 0f, 6f, 0f, 900f),
                Food("raw_fish", "RAW FISH", "Fresh fish. Better cooked over a campfire.", FoodState.Raw, 8f, 0f, 0f, 0.15f, 420f),
                Food("cooked_fish", "COOKED FISH", "Hot cooked fish, delicious and nourishing.", FoodState.Cooked, 24f, 0f, 5f, 0f, 900f),
                Food("mushroom", "MUSHROOM", "Wild mushroom. Raw ones may upset your stomach.", FoodState.Raw, 6f, 0f, 0f, 0.30f, 480f),
                Food("cooked_mushroom", "COOKED MUSHROOM", "Roasted mushroom, warm and safe.", FoodState.Cooked, 16f, 0f, 4f, 0f, 900f),
                Food("spoiled_food", "SPOILED FOOD", "Rotting food. Only eat this in desperation.", FoodState.Spoiled, 3f, 0f, 0f, 0.80f, 0f)
            };

            list.Add(new ItemDef
            {
                Id = ItemIds.HerbalMedicine,
                Name = "HERBAL MEDICINE",
                Description = "Cures poison and restores a little health.",
                Category = ItemCategory.Consumables,
                MaxStack = 10,
                IconResource = "Items/herbal_medicine.bmp",
                HealthRestore = 15f,
                CuresPoison = true
            });

            // Tools and weapons
            list.Add(Tool(ItemIds.StoneAxe, "STONE AXE", ItemCategory.Tools, "Chops trees and fights reasonably well.",
                ToolKind.Axe, 1, 80f, 1.0f, 8f, 26f, 0.55f,
                new ItemRequirement(ItemIds.Wood, 1), new ItemRequirement(ItemIds.Stone, 1)));
            list.Add(Tool(ItemIds.StonePickaxe, "STONE PICKAXE", ItemCategory.Tools, "Mines rocks, ore and crystal.",
                ToolKind.Pickaxe, 1, 80f, 1.0f, 7f, 24f, 0.6f,
                new ItemRequirement(ItemIds.Wood, 1), new ItemRequirement(ItemIds.Stone, 1)));
            list.Add(Tool(ItemIds.WoodenHammer, "WOODEN HAMMER", ItemCategory.Tools, "Required to construct any structure.",
                ToolKind.Hammer, 1, 60f, 1.0f, 5f, 24f, 0.65f,
                new ItemRequirement(ItemIds.Wood, 1)));
            list.Add(Tool(ItemIds.FishingRod, "FISHING ROD", ItemCategory.Tools, "Lets you fish at water edges.",
                ToolKind.FishingRod, 1, 40f, 1.0f, 2f, 18f, 0.75f,
                new ItemRequirement(ItemIds.Wood, 1), new ItemRequirement(ItemIds.Fiber, 1)));
            list.Add(new ItemDef
            {
                Id = ItemIds.WaterContainer,
                Name = "WATER CONTAINER",
                Description = "A stitched leather waterskin holding up to 3 drinks. Refill at fresh water.",
                Category = ItemCategory.Tools,
                MaxStack = 1,
                IconResource = "Items/water_container.bmp",
                ToolKind = ToolKind.WaterContainer,
                ToolTier = 1,
                WaterCapacity = 3
            });
            list.Add(Tool(ItemIds.IronAxe, "IRON AXE", ItemCategory.Tools, "A sharp iron axe that fells trees quickly.",
                ToolKind.Axe, 2, 140f, 1.6f, 14f, 28f, 0.48f,
                new ItemRequirement(ItemIds.IronIngot, 1), new ItemRequirement(ItemIds.Wood, 1)));
            list.Add(Tool(ItemIds.IronPickaxe, "IRON PICKAXE", ItemCategory.Tools, "Cuts through rock and ore with ease.",
                ToolKind.Pickaxe, 2, 140f, 1.6f, 12f, 26f, 0.5f,
                new ItemRequirement(ItemIds.IronIngot, 1), new ItemRequirement(ItemIds.Wood, 1)));
            list.Add(Tool(ItemIds.WoodenSpear, "WOODEN SPEAR", ItemCategory.Weapons, "A long wooden spear with good reach.",
                ToolKind.Spear, 1, 45f, 1.0f, 9f, 36f, 0.65f,
                new ItemRequirement(ItemIds.Wood, 1)));
            list.Add(Tool(ItemIds.StoneSpear, "STONE SPEAR", ItemCategory.Weapons, "A stone-tipped spear with strong reach.",
                ToolKind.Spear, 1, 60f, 1.0f, 12f, 38f, 0.6f,
                new ItemRequirement(ItemIds.Wood, 1), new ItemRequirement(ItemIds.Stone, 1)));
            list.Add(Tool(ItemIds.IronSword, "IRON SWORD", ItemCategory.Weapons, "A balanced iron blade, fast and deadly.",
                ToolKind.Sword, 2, 120f, 1.0f, 24f, 34f, 0.4f,
                new ItemRequirement(ItemIds.IronIngot, 1), new ItemRequirement(ItemIds.Wood, 1)));

            // Equipment
            list.Add(new ItemDef
            {
                Id = ItemIds.LeatherArmor,
                Name = "LEATHER ARMOR",
                Description = "Sturdy leather armor reducing incoming damage by 15%.",
                Category = ItemCategory.Equipment,
                MaxStack = 1,
                IconResource = "Items/leather_armor.bmp",
                MaxDurability = 60f,
                ArmorReduction = 0.15f,
                RepairMaterials = new[] { new ItemRequirement(ItemIds.Leather, 1), new ItemRequirement(ItemIds.Fiber, 1) }
            });
            list.Add(new ItemDef
            {
                Id = ItemIds.IronArmor,
                Name = "IRON ARMOR",
                Description = "Heavy iron plate reducing incoming damage by 35%.",
                Category = ItemCategory.Equipment,
                MaxStack = 1,
                IconResource = "Items/iron_armor.bmp",
                MaxDurability = 120f,
                ArmorReduction = 0.35f,
                RepairMaterials = new[] { new ItemRequirement(ItemIds.IronIngot, 1), new ItemRequirement(ItemIds.Leather, 1) }
            });

            Dictionary<string, ItemDef> map = new Dictionary<string, ItemDef>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < list.Count; i++)
            {
                map[list[i].Id] = list[i];
            }

            return map;
        }

        /// <summary>
        /// Items the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="category">The category</param>
        /// <param name="description">The description</param>
        /// <returns>The item def</returns>
        private static ItemDef Item(string id, string name, ItemCategory category, string description)
        {
            return new ItemDef
            {
                Id = id,
                Name = name,
                Description = description,
                Category = category,
                MaxStack = 99,
                IconResource = "Items/" + id + ".bmp"
            };
        }

        /// <summary>
        /// Foods the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="description">The description</param>
        /// <param name="state">The state</param>
        /// <param name="hunger">The hunger</param>
        /// <param name="thirst">The thirst</param>
        /// <param name="health">The health</param>
        /// <param name="poisonChance">The poison chance</param>
        /// <param name="spoilSeconds">The spoil seconds</param>
        /// <returns>The item def</returns>
        private static ItemDef Food(string id, string name, string description, FoodState state, float hunger,
            float thirst, float health, float poisonChance, float spoilSeconds)
        {
            return new ItemDef
            {
                Id = id,
                Name = name,
                Description = description,
                Category = ItemCategory.Food,
                MaxStack = 20,
                IconResource = "Items/" + id + ".bmp",
                FoodState = state,
                HungerRestore = hunger,
                ThirstRestore = thirst,
                HealthRestore = health,
                PoisonChance = poisonChance,
                SpoilageSeconds = spoilSeconds,
                SpoilIntoItemId = spoilSeconds > 0f ? ItemIds.SpoiledFood : string.Empty
            };
        }

        /// <summary>
        /// Tools the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="category">The category</param>
        /// <param name="description">The description</param>
        /// <param name="kind">The kind</param>
        /// <param name="tier">The tier</param>
        /// <param name="durability">The durability</param>
        /// <param name="efficiency">The efficiency</param>
        /// <param name="damage">The damage</param>
        /// <param name="range">The range</param>
        /// <param name="cooldown">The cooldown</param>
        /// <param name="repair">The repair</param>
        /// <returns>The item def</returns>
        private static ItemDef Tool(string id, string name, ItemCategory category, string description, ToolKind kind,
            int tier, float durability, float efficiency, float damage, float range, float cooldown,
            params ItemRequirement[] repair)
        {
            return new ItemDef
            {
                Id = id,
                Name = name,
                Description = description,
                Category = category,
                MaxStack = 1,
                IconResource = "Items/" + id + ".bmp",
                ToolKind = kind,
                ToolTier = tier,
                MaxDurability = durability,
                GatherEfficiency = efficiency,
                AttackDamage = damage,
                AttackRange = range,
                AttackCooldown = cooldown,
                RepairMaterials = repair
            };
        }
    }
}
