// --------------------------------------------------------------------------
//  File:SurvivalRecipeDatabase.cs
//  Alis: WILDERNESS - The Last Survivor - crafting, cooking and structure recipes
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Survival
{
    /// <summary>Static definition of one craftable recipe.</summary>
    public sealed class RecipeDef
    {
        /// <summary>Gets or sets unique recipe id.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets display name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets UI category.</summary>
        public RecipeCategory Category { get; set; }

        /// <summary>Gets or sets ingredients.</summary>
        public ItemRequirement[] Ingredients { get; set; } = Array.Empty<ItemRequirement>();

        /// <summary>Gets or sets result item id (empty for structure recipes).</summary>
        public string ResultItemId { get; set; } = string.Empty;

        /// <summary>Gets or sets result item count.</summary>
        public int ResultCount { get; set; } = 1;

        /// <summary>Gets or sets structure produced when this is a building recipe.</summary>
        public StructureKind? ResultStructure { get; set; }

        /// <summary>Gets or sets crafting/cooking seconds.</summary>
        public float CraftSeconds { get; set; } = 0.5f;

        /// <summary>Gets or sets required station.</summary>
        public StationType RequiredStation { get; set; }

        /// <summary>Gets or sets required progression tier.</summary>
        public ProgressionTier RequiredTier { get; set; }

        /// <summary>Gets whether this recipe builds a structure.</summary>
        public bool IsStructure => ResultStructure.HasValue;

        /// <summary>Gets whether this recipe is cooked or smelted at a station structure.</summary>
        public bool IsStationRecipe => RequiredStation == StationType.Campfire || RequiredStation == StationType.Furnace;
    }

    /// <summary>Complete recipe database for item crafting, cooking, smelting and building.</summary>
    public static class RecipeDatabase
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly List<RecipeDef> List = Build();
        /// <summary>
        /// The index by id
        /// </summary>
        private static readonly Dictionary<string, RecipeDef> ById = IndexById();
        /// <summary>
        /// The index by structure
        /// </summary>
        private static readonly Dictionary<StructureKind, RecipeDef> ByStructure = IndexByStructure();

        /// <summary>Gets all recipes.</summary>
        public static IReadOnlyList<RecipeDef> All => List;

        /// <summary>Gets recipe count.</summary>
        public static int Count => List.Count;

        /// <summary>Gets a recipe by id or null.</summary>
        /// <param name="id">Recipe id.</param>
        /// <returns>Recipe or null.</returns>
        public static RecipeDef Get(string id)
        {
            return !string.IsNullOrEmpty(id) && ById.TryGetValue(id, out RecipeDef recipe) ? recipe : null;
        }

        /// <summary>Gets the building recipe for a structure kind.</summary>
        /// <param name="kind">Structure kind.</param>
        /// <returns>Recipe or null.</returns>
        public static RecipeDef GetForStructure(StructureKind kind)
        {
            return ByStructure.TryGetValue(kind, out RecipeDef recipe) ? recipe : null;
        }

        /// <summary>Returns recipes matching a category and tier/station filter for UI lists.</summary>
        /// <param name="category">Category.</param>
        /// <param name="station">Station context (None for normal crafting).</param>
        /// <param name="includeStationRecipes">Whether to include campfire/furnace recipes.</param>
        /// <returns>Filtered recipe list.</returns>
        public static List<RecipeDef> ForCategory(RecipeCategory category, StationType station, bool includeStationRecipes)
        {
            List<RecipeDef> result = new List<RecipeDef>();
            for (int i = 0; i < List.Count; i++)
            {
                RecipeDef recipe = List[i];
                if (recipe.Category != category)
                {
                    continue;
                }

                if (recipe.IsStationRecipe)
                {
                    if (!includeStationRecipes || recipe.RequiredStation != station)
                    {
                        continue;
                    }
                }
                else if (station != StationType.None && recipe.RequiredStation != station)
                {
                    continue;
                }
                else if (station == StationType.None && recipe.RequiredStation != StationType.None)
                {
                    continue;
                }

                result.Add(recipe);
            }

            return result;
        }

        /// <summary>
        /// Indexes the by id
        /// </summary>
        /// <returns>The map</returns>
        private static Dictionary<string, RecipeDef> IndexById()
        {
            Dictionary<string, RecipeDef> map = new Dictionary<string, RecipeDef>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < List.Count; i++)
            {
                map[List[i].Id] = List[i];
            }

            return map;
        }

        /// <summary>
        /// Indexes the by structure
        /// </summary>
        /// <returns>The map</returns>
        private static Dictionary<StructureKind, RecipeDef> IndexByStructure()
        {
            Dictionary<StructureKind, RecipeDef> map = new Dictionary<StructureKind, RecipeDef>();
            for (int i = 0; i < List.Count; i++)
            {
                if (List[i].ResultStructure.HasValue)
                {
                    map[List[i].ResultStructure.Value] = List[i];
                }
            }

            return map;
        }

        /// <summary>
        /// Items the recipe using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="category">The category</param>
        /// <param name="resultId">The result id</param>
        /// <param name="resultCount">The result count</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="tier">The tier</param>
        /// <param name="station">The station</param>
        /// <param name="description">The description</param>
        /// <param name="ingredients">The ingredients</param>
        /// <returns>The recipe def</returns>
        private static RecipeDef ItemRecipe(string id, string name, RecipeCategory category, string resultId, int resultCount,
            float seconds, ProgressionTier tier, StationType station, string description, params ItemRequirement[] ingredients)
        {
            return new RecipeDef
            {
                Id = id,
                Name = name,
                Description = description,
                Category = category,
                Ingredients = ingredients,
                ResultItemId = resultId,
                ResultCount = resultCount,
                CraftSeconds = seconds,
                RequiredStation = station,
                RequiredTier = tier
            };
        }

        /// <summary>
        /// Structures the recipe using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="kind">The kind</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="tier">The tier</param>
        /// <param name="description">The description</param>
        /// <param name="ingredients">The ingredients</param>
        /// <returns>The recipe def</returns>
        private static RecipeDef StructureRecipe(string id, string name, StructureKind kind, float seconds,
            ProgressionTier tier, string description, params ItemRequirement[] ingredients)
        {
            return new RecipeDef
            {
                Id = id,
                Name = name,
                Description = description,
                Category = RecipeCategory.Structures,
                Ingredients = ingredients,
                ResultStructure = kind,
                ResultCount = 1,
                CraftSeconds = seconds,
                RequiredStation = StationType.None,
                RequiredTier = tier
            };
        }

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>A list of recipe def</returns>
        private static List<RecipeDef> Build()
        {
            return new List<RecipeDef>
            {
                // Primitive materials and tools.
                ItemRecipe("wood_plank", "WOODEN PLANK", RecipeCategory.Materials, ItemIds.WoodPlank, 1, 0.5f,
                    ProgressionTier.Primitive, StationType.None, "Saw logs into a useful wooden plank.",
                    new ItemRequirement(ItemIds.Wood, 2)),
                ItemRecipe("rope", "ROPE", RecipeCategory.Materials, ItemIds.Rope, 1, 0.5f,
                    ProgressionTier.Primitive, StationType.None, "Twist plant fibers into strong rope.",
                    new ItemRequirement(ItemIds.Fiber, 3)),
                ItemRecipe("stone_axe", "STONE AXE", RecipeCategory.Tools, ItemIds.StoneAxe, 1, 0.9f,
                    ProgressionTier.Primitive, StationType.None, "A stone axe for chopping trees and basic defense.",
                    new ItemRequirement(ItemIds.Wood, 3), new ItemRequirement(ItemIds.Stone, 2),
                    new ItemRequirement(ItemIds.Fiber, 2)),
                ItemRecipe("stone_pickaxe", "STONE PICKAXE", RecipeCategory.Tools, ItemIds.StonePickaxe, 1, 0.9f,
                    ProgressionTier.Primitive, StationType.None, "Mines rock, iron, coal and crystal.",
                    new ItemRequirement(ItemIds.Wood, 3), new ItemRequirement(ItemIds.Stone, 3),
                    new ItemRequirement(ItemIds.Rope, 1)),
                ItemRecipe("wooden_spear", "WOODEN SPEAR", RecipeCategory.Tools, ItemIds.WoodenSpear, 1, 0.9f,
                    ProgressionTier.Primitive, StationType.None, "A long wooden spear for hunting and defense.",
                    new ItemRequirement(ItemIds.Wood, 3), new ItemRequirement(ItemIds.Stone, 1),
                    new ItemRequirement(ItemIds.Rope, 1)),
                ItemRecipe("stone_spear", "STONE SPEAR", RecipeCategory.Tools, ItemIds.StoneSpear, 1, 1.0f,
                    ProgressionTier.Primitive, StationType.None, "A better spear tipped with sharp stone.",
                    new ItemRequirement(ItemIds.Wood, 2), new ItemRequirement(ItemIds.Stone, 2),
                    new ItemRequirement(ItemIds.Rope, 1)),
                ItemRecipe("wooden_hammer", "WOODEN HAMMER", RecipeCategory.Tools, ItemIds.WoodenHammer, 1, 0.9f,
                    ProgressionTier.Primitive, StationType.None, "Needed to construct structures in build mode.",
                    new ItemRequirement(ItemIds.Wood, 3), new ItemRequirement(ItemIds.Stone, 2),
                    new ItemRequirement(ItemIds.Rope, 1)),
                ItemRecipe("fishing_rod", "FISHING ROD", RecipeCategory.Tools, ItemIds.FishingRod, 1, 0.9f,
                    ProgressionTier.Primitive, StationType.None, "A flexible rod for catching fish at water edges.",
                    new ItemRequirement(ItemIds.Wood, 3), new ItemRequirement(ItemIds.Fiber, 2),
                    new ItemRequirement(ItemIds.Rope, 1)),
                ItemRecipe("herbal_medicine", "HERBAL MEDICINE", RecipeCategory.Consumables, ItemIds.HerbalMedicine,
                    1, 0.8f, ProgressionTier.Primitive, StationType.None, "Cures poison and restores some health.",
                    new ItemRequirement(ItemIds.Herb, 2), new ItemRequirement(ItemIds.Fiber, 1)),
                // Primitive structures.
                StructureRecipe("campfire", "CAMPFIRE", StructureKind.Campfire, 0.6f, ProgressionTier.Primitive,
                    "Cooks food, provides light and warmth. Rain may extinguish it.",
                    new ItemRequirement(ItemIds.Wood, 5), new ItemRequirement(ItemIds.Stone, 3)),
                StructureRecipe("wooden_wall", "WOODEN WALL", StructureKind.WoodenWall, 0.5f,
                    ProgressionTier.Primitive, "A solid defensive wall.",
                    new ItemRequirement(ItemIds.Wood, 4)),
                StructureRecipe("wooden_floor", "WOODEN FLOOR", StructureKind.WoodenFloor, 0.5f,
                    ProgressionTier.Primitive, "A walkable wooden floor tile.",
                    new ItemRequirement(ItemIds.Wood, 3)),
                StructureRecipe("torch", "TORCH", StructureKind.Torch, 0.5f, ProgressionTier.Primitive,
                    "A small standing light for dark nights.",
                    new ItemRequirement(ItemIds.Wood, 2), new ItemRequirement(ItemIds.Fiber, 1)),
                // Basic progression recipes.
                StructureRecipe("wooden_door_recipe", "WOODEN DOOR", StructureKind.WoodenDoor, 0.5f,
                    ProgressionTier.Basic, "A functional door that opens and closes.",
                    new ItemRequirement(ItemIds.Wood, 5), new ItemRequirement(ItemIds.Rope, 1)),
                StructureRecipe("wooden_chest", "WOODEN CHEST", StructureKind.WoodenChest, 0.6f,
                    ProgressionTier.Basic, "Stores up to 16 stacks of items.",
                    new ItemRequirement(ItemIds.Wood, 8)),
                StructureRecipe("workbench", "WORKBENCH", StructureKind.Workbench, 0.7f, ProgressionTier.Basic,
                    "Enables advanced crafting recipes while nearby.",
                    new ItemRequirement(ItemIds.Wood, 6), new ItemRequirement(ItemIds.Stone, 2),
                    new ItemRequirement(ItemIds.Rope, 1)),
                StructureRecipe("bed", "BED", StructureKind.Bed, 0.7f, ProgressionTier.Basic,
                    "Set a respawn point and sleep through the night.",
                    new ItemRequirement(ItemIds.Wood, 6), new ItemRequirement(ItemIds.Fiber, 4),
                    new ItemRequirement(ItemIds.Rope, 2)),
                // Campfire cooking station recipes.
                ItemRecipe("cook_meat", "COOKED MEAT", RecipeCategory.Consumables, ItemIds.CookedMeat, 1, 2.5f,
                    ProgressionTier.Primitive, StationType.Campfire, "Cook raw meat at a campfire.",
                    new ItemRequirement(ItemIds.RawMeat, 1)),
                ItemRecipe("cook_fish", "COOKED FISH", RecipeCategory.Consumables, ItemIds.CookedFish, 1, 2.5f,
                    ProgressionTier.Primitive, StationType.Campfire, "Cook raw fish at a campfire.",
                    new ItemRequirement(ItemIds.RawFish, 1)),
                ItemRecipe("cook_mushroom", "COOKED MUSHROOM", RecipeCategory.Consumables, ItemIds.CookedMushroom, 1,
                    2.0f, ProgressionTier.Primitive, StationType.Campfire, "Roast a mushroom at a campfire.",
                    new ItemRequirement(ItemIds.Mushroom, 1)),
                // Advanced progression recipes.
                ItemRecipe("iron_ingot", "IRON INGOT", RecipeCategory.Materials, ItemIds.IronIngot, 1, 4.0f,
                    ProgressionTier.Advanced, StationType.Furnace, "Smelt iron ore with coal in a furnace.",
                    new ItemRequirement(ItemIds.IronOre, 2), new ItemRequirement(ItemIds.Coal, 1)),
                ItemRecipe("iron_axe", "IRON AXE", RecipeCategory.Tools, ItemIds.IronAxe, 1, 1.4f,
                    ProgressionTier.Advanced, StationType.Workbench, "A fast iron axe for felling trees.",
                    new ItemRequirement(ItemIds.IronIngot, 4), new ItemRequirement(ItemIds.Wood, 2),
                    new ItemRequirement(ItemIds.Rope, 1)),
                ItemRecipe("iron_sword", "IRON SWORD", RecipeCategory.Tools, ItemIds.IronSword, 1, 1.5f,
                    ProgressionTier.Advanced, StationType.Workbench, "A fast, deadly iron blade.",
                    new ItemRequirement(ItemIds.IronIngot, 5), new ItemRequirement(ItemIds.Wood, 2)),
                ItemRecipe("water_container", "WATER CONTAINER", RecipeCategory.Tools, ItemIds.WaterContainer, 1, 1.2f,
                    ProgressionTier.Advanced, StationType.Workbench, "A leather waterskin holding three drinks.",
                    new ItemRequirement(ItemIds.Leather, 3), new ItemRequirement(ItemIds.Fiber, 2)),
                ItemRecipe("leather_armor", "LEATHER ARMOR", RecipeCategory.Consumables, ItemIds.LeatherArmor, 1, 1.3f,
                    ProgressionTier.Advanced, StationType.Workbench, "Light armor reducing damage by 15%.",
                    new ItemRequirement(ItemIds.Leather, 4), new ItemRequirement(ItemIds.Rope, 2)),
                StructureRecipe("furnace", "FURNACE", StructureKind.Furnace, 0.8f, ProgressionTier.Advanced,
                    "Smelts iron ore and coal into iron ingots.",
                    new ItemRequirement(ItemIds.Stone, 10), new ItemRequirement(ItemIds.Wood, 5)),
                StructureRecipe("spike_trap", "SPIKE TRAP", StructureKind.SpikeTrap, 0.6f, ProgressionTier.Advanced,
                    "Damages enemies that step onto it.",
                    new ItemRequirement(ItemIds.Wood, 3), new ItemRequirement(ItemIds.Stone, 3)),
                // Industrial progression recipes.
                ItemRecipe("iron_pickaxe", "IRON PICKAXE", RecipeCategory.Tools, ItemIds.IronPickaxe, 1, 1.5f,
                    ProgressionTier.Industrial, StationType.Workbench, "A strong pickaxe for rapid mining.",
                    new ItemRequirement(ItemIds.IronIngot, 4), new ItemRequirement(ItemIds.Wood, 2),
                    new ItemRequirement(ItemIds.Rope, 1)),
                ItemRecipe("iron_armor", "IRON ARMOR", RecipeCategory.Consumables, ItemIds.IronArmor, 1, 1.8f,
                    ProgressionTier.Industrial, StationType.Workbench, "Heavy armor reducing damage by 35%.",
                    new ItemRequirement(ItemIds.IronIngot, 5), new ItemRequirement(ItemIds.Leather, 2))
            };
        }
    }
}
