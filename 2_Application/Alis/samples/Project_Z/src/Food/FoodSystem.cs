// --------------------------------------------------------------------------
//  File:FoodSystem.cs
//  Alis: PROJECT Z - eating, drinking, calories, hydration, spoilage, refrigeration, cooking and water purification
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The cooking recipe class
    /// </summary>
    public sealed class CookingRecipe
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The ordinal
        /// </summary>
        public Dictionary<string, int> Ingredients = new Dictionary<string, int>(StringComparer.Ordinal);
        /// <summary>
        /// The empty
        /// </summary>
        public string[] Tools = Array.Empty<string>();
        /// <summary>
        /// The empty
        /// </summary>
        public string ResultItemId = string.Empty;
        /// <summary>
        /// The result quantity
        /// </summary>
        public int ResultQuantity = 1;
        /// <summary>
        /// The time seconds
        /// </summary>
        public float TimeSeconds = 8f;
        /// <summary>
        /// The failure chance
        /// </summary>
        public float FailureChance = 0.06f;
    }

    /// <summary>
    /// The food system class
    /// </summary>
    public static class FoodSystem
    {
        /// <summary>
        /// Gets the value of the cooking recipes
        /// </summary>
        public static IReadOnlyList<CookingRecipe> CookingRecipes => AllRecipes;

        /// <summary>
        /// The failure chance
        /// </summary>
        private static readonly List<CookingRecipe> AllRecipes = new List<CookingRecipe>
        {
            new CookingRecipe { Id = "cook_meat", Name = "Cook Meat", Description = "Sear raw meat over a heat source. Safe and filling.", Ingredients = { ["raw_meat"] = 1 }, Tools = new[] { "fire_source" }, ResultItemId = "cooked_meat", TimeSeconds = 18f, FailureChance = 0.06f },
            new CookingRecipe { Id = "cook_fish", Name = "Cook Fish", Description = "Cook a fresh catch over heat.", Ingredients = { ["fish_raw"] = 1 }, Tools = new[] { "fire_source" }, ResultItemId = "fish_cooked", TimeSeconds = 16f, FailureChance = 0.06f },
            new CookingRecipe { Id = "boil_water", Name = "Boil Dirty Water", Description = "Boil bottled dirty water in a pot to make it safe.", Ingredients = { ["dirty_water"] = 1 }, Tools = new[] { "cooking_pot", "fire_source" }, ResultItemId = "clean_water", TimeSeconds = 14f, FailureChance = 0f },
            new CookingRecipe { Id = "pure_water", Name = "Purify Water", Description = "Treat dirty water with purification tablets.", Ingredients = { ["dirty_water"] = 1, ["purification_tablets"] = 1 }, Tools = Array.Empty<string>(), ResultItemId = "clean_water", TimeSeconds = 4f, FailureChance = 0f },
            new CookingRecipe { Id = "hot_soup", Name = "Hot Soup", Description = "Combine canned soup and clean water; hot food restores warmth and morale.", Ingredients = { ["canned_soup"] = 1, ["clean_water"] = 1 }, Tools = new[] { "cooking_pot", "fire_source" }, ResultItemId = "soup_hot", TimeSeconds = 20f, FailureChance = 0.04f }
        };

        /// <summary>
        /// Gets the cooking recipe using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The cooking recipe</returns>
        public static CookingRecipe GetCookingRecipe(string id)
        {
            for (int i = 0; i < AllRecipes.Count; i++) if (AllRecipes[i].Id == id) return AllRecipes[i];
            return null;
        }

        /// <summary>
        /// Gets the value of the all cooking recipes
        /// </summary>
        public static IReadOnlyList<CookingRecipe> AllCookingRecipes => AllRecipes;

        /// <summary>
        /// Freshnesses the label using the specified stack
        /// </summary>
        /// <param name="stack">The stack</param>
        /// <returns>The string</returns>
        public static string FreshnessLabel(ItemStack stack)
        {
            if (stack == null) return string.Empty;
            ItemDefinition def = ItemDatabase.Get(stack.ItemId);
            if (def == null || !def.IsPerishable) return "Non-perishable";
            if (stack.Freshness > 0.65f) return "Fresh";
            if (stack.Freshness > 0.25f) return "Near expiry";
            if (stack.Freshness > 0.01f) return "Spoiled";
            return "Rotten";
        }

        /// <summary>Ticks freshness for one inventory. Refrigeration comes from powered fridges for containers, otherwise ambient weather applies.</summary>
        public static void TickInventorySpoilage(WorldState world, Inventory inventory, float gameHours, bool refrigerated = false)
        {
            if (world == null || inventory == null || gameHours <= 0f) return;
            float multiplier = WeatherSystem.GetFoodSpoilageMultiplier(world, refrigerated);
            float effective = gameHours * multiplier;
            for (int i = 0; i < inventory.Items.Count; i++)
            {
                ItemStack stack = inventory.Items[i];
                ItemDefinition def = ItemDatabase.Get(stack.ItemId);
                if (def == null || !def.IsPerishable) continue;
                if (stack.SpoilHoursRemaining < 0f) stack.SpoilHoursRemaining = def.SpoilHours * Math.Max(0f, stack.Freshness);
                stack.SpoilHoursRemaining = Math.Max(0f, stack.SpoilHoursRemaining - effective);
                stack.Freshness = def.SpoilHours > 0f ? Math.Max(0f, Math.Min(1f, stack.SpoilHoursRemaining / def.SpoilHours)) : 0f;
            }
        }

        /// <summary>Called once per game hour: perishables in fridges last far longer while the fridge has power.</summary>
        public static void TickWorldContainerSpoilage(WorldState world, float gameHours)
        {
            if (world == null || gameHours <= 0f) return;
            for (int c = 0; c < world.Containers.Count; c++)
            {
                WorldContainer container = world.Containers[c];
                if (container == null || container.Items == null || container.Items.Count == 0) continue;
                bool refrigerated = container.Kind == ContainerKind.Fridge && UtilitiesSystem.HasPowerAtTile(world, container.TileX, container.TileY);
                float multiplier = WeatherSystem.GetFoodSpoilageMultiplier(world, refrigerated);
                float effective = gameHours * multiplier;
                for (int i = 0; i < container.Items.Count; i++)
                {
                    ItemStack stack = container.Items[i];
                    ItemDefinition def = ItemDatabase.Get(stack.ItemId);
                    if (def == null || !def.IsPerishable) continue;
                    if (stack.SpoilHoursRemaining < 0f) stack.SpoilHoursRemaining = def.SpoilHours * Math.Max(0f, stack.Freshness);
                    stack.SpoilHoursRemaining = Math.Max(0f, stack.SpoilHoursRemaining - effective);
                    stack.Freshness = Math.Max(0f, Math.Min(1f, stack.SpoilHoursRemaining / def.SpoilHours));
                }
            }
        }

        /// <summary>
        /// Gets the food poisoning chance using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="stack">The stack</param>
        /// <returns>The float</returns>
        public static float GetFoodPoisoningChance(WorldState world, CharacterState c, ItemStack stack)
        {
            if (stack == null) return 0f;
            ItemDefinition def = ItemDatabase.Get(stack.ItemId);
            if (def == null) return 0f;
            float chance = 0f;
            if (def.RiskyWater) chance = Math.Max(chance, 0.50f);
            if (def.CausesFoodPoisoning) chance = Math.Max(chance, 0.42f);
            if (def.IsPerishable)
            {
                if (stack.Freshness <= 0.01f) chance = Math.Max(chance, 0.95f);
                else if (stack.Freshness < 0.25f) chance = Math.Max(chance, 0.60f);
                else if (stack.Freshness < 0.65f) chance = Math.Max(chance, 0.18f);
            }
            if (chance > 0f)
            {
                int cooking = c == null ? 0 : c.Skills.Level(SkillType.Cooking);
                chance *= 1f - Math.Min(0.35f, cooking * 0.03f);
                if (c != null && c.HasTrait(TraitType.Resilient)) chance *= 0.8f;
            }
            return Math.Max(0f, Math.Min(1f, chance));
        }

        /// <summary>
        /// Applies the food poisoning using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="hours">The hours</param>
        public static void ApplyFoodPoisoning(CharacterState c, float hours)
        {
            if (c == null) return;
            c.Survival.FoodPoisoningHours = Math.Max(c.Survival.FoodPoisoningHours, Math.Max(4f, hours));
            c.Survival.Nausea = Math.Max(c.Survival.Nausea, 55f);
            SurvivalSystem.AddStress(c, 8f);
        }

        /// <summary>
        /// Cans the consume using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="stack">The stack</param>
        /// <returns>The bool</returns>
        public static bool CanConsume(CharacterState c, ItemStack stack)
        {
            if (c == null || stack == null || c.IsDead) return false;
            ItemDefinition def = ItemDatabase.Get(stack.ItemId);
            return def != null && def.IsFood && !(def.IsPerishable && stack.Freshness <= 0.01f) && InventorySystem.CountItem(c.Inventory, stack.ItemId) > 0;
        }

        /// <summary>
        /// Eats the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="stack">The stack</param>
        /// <returns>The bool</returns>
        public static bool Eat(WorldState world, CharacterState c, ItemStack stack)
        {
            if (world == null || !CanConsume(c, stack)) return false;
            ItemDefinition def = ItemDatabase.Get(stack.ItemId);
            SurvivalState s = c.Survival;
            float poisonChance = GetFoodPoisoningChance(world, c, stack);
            bool poisoned = world.Rng.Chance(poisonChance);
            s.CaloriesConsumed += def.Calories;
            s.CalorieBalance += def.Calories;
            float hungerRelief = def.IsDrink ? def.Calories / 22f : def.Calories / 9.5f + def.Nutrition * 8f;
            s.Hunger = Math.Max(0f, s.Hunger - hungerRelief);
            s.Thirst = Math.Max(0f, s.Thirst - def.Hydration * (def.IsDrink ? 1.10f : 0.65f));
            if (def.Id == "soup_hot") { s.BodyTemperature = Math.Min(37.5f, s.BodyTemperature + 0.25f); s.MentalHealth = Math.Min(100f, s.MentalHealth + 2f); s.Stress = Math.Max(0f, s.Stress - 4f); }
            if (def.Id == "coffee" || def.Id == "soda") s.Fatigue = Math.Max(0f, s.Fatigue - 8f);
            if (!def.IsDrink) s.LastMealHours = 0f;
            s.LastDrinkHours = def.Hydration > 0f ? 0f : s.LastDrinkHours;
            if (s.Hunger < 15f && s.Thirst < 15f) s.MentalHealth = Math.Min(100f, s.MentalHealth + 0.5f);
            // Consume one unit from the matching stack.
            ItemStack source = null;
            for (int i = 0; i < c.Inventory.Items.Count; i++)
                if (c.Inventory.Items[i].ItemId == stack.ItemId && c.Inventory.Items[i].Freshness > 0.01f || c.Inventory.Items[i] == stack) { source = c.Inventory.Items[i]; break; }
            if (source == null) source = stack;
            source.Quantity--;
            bool emptiesBottle = def.IsDrink && (def.Id == "water_bottle" || def.Id == "clean_water" || def.Id == "dirty_water");
            if (source.Quantity <= 0) c.Inventory.Items.Remove(source);
            if (emptiesBottle) InventorySystem.AddToCharacter(c, "empty_bottle", 1);
            if (poisoned) ApplyFoodPoisoning(c, 8f + world.Rng.NextFloat() * 10f);
            SkillSystem.GainXp(c, SkillType.Cooking, 2f);
            return true;
        }

        /// <summary>
        /// Hases the heat source using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <returns>The bool</returns>
        public static bool HasHeatSource(WorldState world, CharacterState c)
        {
            if (c == null) return false;
            if (InventorySystem.HasToolTag(c, "fire_source")) return true;
            if (world == null) return false;
            int tx = c.TileX, ty = c.TileY;
            for (int y = ty - 1; y <= ty + 1; y++)
                for (int x = tx - 1; x <= tx + 1; x++)
                {
                    Tile t = world.TileAt(x, y);
                    if (t != null && t.Kind == TileKind.Furniture && (t.Prop == PropKind.Stove || t.Prop == PropKind.Generator) && UtilitiesSystem.HasPowerAtTile(world, x, y)) return true;
                }
            return false;
        }

        /// <summary>
        /// Cans the cook using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="recipe">The recipe</param>
        /// <returns>The bool</returns>
        public static bool CanCook(WorldState world, CharacterState c, CookingRecipe recipe)
        {
            if (world == null || c == null || recipe == null) return false;
            foreach (KeyValuePair<string, int> kv in recipe.Ingredients)
                if (InventorySystem.CountItem(c.Inventory, kv.Key) < kv.Value) return false;
            for (int i = 0; i < recipe.Tools.Length; i++)
            {
                string tool = recipe.Tools[i];
                if (tool == "fire_source" && HasHeatSource(world, c)) continue;
                if (!InventorySystem.HasToolTag(c, tool)) return false;
            }
            return true;
        }

        /// <summary>Consumes ingredients, resolves failure chance and creates the cooked result. Adds Cooking XP.</summary>
        public static bool Cook(WorldState world, CharacterState c, string recipeId, out string message)
        {
            message = string.Empty;
            CookingRecipe recipe = GetCookingRecipe(recipeId);
            if (recipe == null) { message = "Unknown recipe."; return false; }
            if (!CanCook(world, c, recipe)) { message = "Missing ingredients or tools."; return false; }
            foreach (KeyValuePair<string, int> kv in recipe.Ingredients) InventorySystem.RemoveItem(c.Inventory, kv.Key, kv.Value);
            int skill = c.Skills.Level(SkillType.Cooking);
            float fail = Math.Max(0f, recipe.FailureChance - skill * 0.01f);
            if (recipe.Id == "boil_water" || recipe.Id == "pure_water") fail = 0f;
            if (world.Rng.Chance(fail))
            {
                message = "The food was ruined.";
                SkillSystem.GainXp(c, SkillType.Cooking, 8f);
                return false;
            }
            int added = InventorySystem.AddToCharacter(c, recipe.ResultItemId, recipe.ResultQuantity);
            if (added <= 0)
            {
                // No room: leave the result at the character's feet instead of losing it.
                world.GroundItems.Add(new GroundItem { Id = world.NextId(), X = c.X, Y = c.Y, Stack = InventorySystem.MakeStack(recipe.ResultItemId, recipe.ResultQuantity) });
            }
            SkillSystem.GainXp(c, SkillType.Cooking, 28f);
            message = recipe.Name + " completed.";
            return true;
        }

        /// <summary>
        /// Describes the stack using the specified stack
        /// </summary>
        /// <param name="stack">The stack</param>
        /// <returns>The text</returns>
        public static string DescribeStack(ItemStack stack)
        {
            if (stack == null) return string.Empty;
            ItemDefinition def = ItemDatabase.Get(stack.ItemId);
            if (def == null) return stack.ItemId;
            string text = def.Name;
            if (stack.Quantity > 1) text += " x" + stack.Quantity;
            if (def.IsPerishable) text += " [" + FreshnessLabel(stack) + "]";
            if ((def.IsMeleeWeapon || def.IsFirearm || def.Category == ItemCategory.Tool) && def.Durability > 0f)
                text += " [" + (stack.Condition * 100f).ToString("0") + "%]";
            if (def.IsFood) text += "  " + def.Calories.ToString("0") + " kcal";
            if (def.Hydration > 0f) text += "  +" + def.Hydration.ToString("0") + " water";
            return text;
        }
    }
}
