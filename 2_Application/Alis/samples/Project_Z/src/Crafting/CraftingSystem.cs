// --------------------------------------------------------------------------
//  File:CraftingSystem.cs
//  Alis: PROJECT Z - recipe validation, crafting, failure, disassembly, skill growth and material outputs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The crafting system class
    /// </summary>
    public static class CraftingSystem
    {
        /// <summary>
        /// Hases the ingredients using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="recipe">The recipe</param>
        /// <returns>The bool</returns>
        public static bool HasIngredients(CharacterState c, RecipeDefinition recipe)
        {
            if (c == null || recipe == null) return false;
            foreach (KeyValuePair<string, int> kv in recipe.Ingredients)
                if (InventorySystem.CountItem(c.Inventory, kv.Key) < kv.Value) return false;
            return true;
        }

        /// <summary>
        /// Hases the tools using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="recipe">The recipe</param>
        /// <returns>The bool</returns>
        public static bool HasTools(CharacterState c, RecipeDefinition recipe)
        {
            if (c == null || recipe == null) return false;
            for (int i = 0; i < recipe.Tools.Length; i++)
                if (!InventorySystem.HasToolTag(c, recipe.Tools[i])) return false;
            return true;
        }

        /// <summary>
        /// Meetses the skill using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="recipe">The recipe</param>
        /// <returns>The bool</returns>
        public static bool MeetsSkill(CharacterState c, RecipeDefinition recipe)
        {
            return c != null && recipe != null && c.Skills.Level(recipe.Skill) >= recipe.MinSkill;
        }

        /// <summary>
        /// Cans the craft using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="recipe">The recipe</param>
        /// <returns>The bool</returns>
        public static bool CanCraft(CharacterState c, RecipeDefinition recipe) => HasIngredients(c, recipe) && HasTools(c, recipe) && MeetsSkill(c, recipe);

        /// <summary>
        /// Missings the requirement using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="recipe">The recipe</param>
        /// <returns>The string</returns>
        public static string MissingRequirement(CharacterState c, RecipeDefinition recipe)
        {
            if (c == null || recipe == null) return "Unknown recipe.";
            foreach (KeyValuePair<string, int> kv in recipe.Ingredients)
                if (InventorySystem.CountItem(c.Inventory, kv.Key) < kv.Value)
                    return "Need " + (ItemDatabase.Get(kv.Key)?.Name ?? kv.Key) + " x" + kv.Value;
            for (int i = 0; i < recipe.Tools.Length; i++)
                if (!InventorySystem.HasToolTag(c, recipe.Tools[i])) return "Need tool: " + recipe.Tools[i];
            if (!MeetsSkill(c, recipe)) return "Requires " + EnumNames.SkillName(recipe.Skill) + " " + recipe.MinSkill;
            return string.Empty;
        }

        /// <summary>Executes a craft or disassembly. Ingredients are consumed; failure wastes part of them and yields nothing.</summary>
        public static bool Craft(WorldState world, CharacterState c, string recipeId, List<GameEvent> events = null)
        {
            RecipeDefinition recipe = RecipeDatabase.Get(recipeId);
            if (world == null || c == null || recipe == null) return false;
            if (!CanCraft(c, recipe))
            {
                events?.Add(new GameEvent { Type = GameEventType.Warning, Message = MissingRequirement(c, recipe), X = c.X, Y = c.Y });
                return false;
            }
            foreach (KeyValuePair<string, int> kv in recipe.Ingredients) InventorySystem.RemoveItem(c.Inventory, kv.Key, kv.Value);
            int skillLevel = c.Skills.Level(recipe.Skill);
            float fail = recipe.IsDisassembly ? 0f : Math.Max(0f, recipe.FailureChance - skillLevel * 0.012f);
            if (c.HasTrait(TraitType.Clumsy)) fail += 0.03f;
            if (world.Rng.Chance(fail))
            {
                SkillSystem.GainXp(c, recipe.Skill, 10f);
                events?.Add(new GameEvent { Type = GameEventType.Warning, Message = recipe.Name + " failed - materials wasted.", X = c.X, Y = c.Y, Success = false });
                return false;
            }
            int outputBonus = recipe.IsDisassembly ? Math.Min(2, skillLevel / 4) : 0;
            bool any = false;
            for (int i = 0; i < recipe.Outputs.Count; i++)
            {
                RecipeOutput output = recipe.Outputs[i];
                int qty = output.Quantity + (recipe.IsDisassembly ? outputBonus : 0);
                for (int q = 0; q < qty; q++)
                {
                    int added = InventorySystem.AddToCharacter(c, output.ItemId, 1);
                    if (added <= 0)
                    {
                        ItemStack stack = InventorySystem.MakeStack(output.ItemId, qty - q);
                        world.GroundItems.Add(new GroundItem { Id = world.NextId(), X = c.X, Y = c.Y, Stack = stack });
                        break;
                    }
                    any = true;
                }
            }
            SkillSystem.GainXp(c, recipe.Skill, recipe.IsDisassembly ? 18f : 28f);
            if (recipe.Skill == SkillType.Carpentry) SkillSystem.GainXp(c, SkillType.Strength, 2f);
            if (recipe.Skill == SkillType.Mechanics) SkillSystem.GainXp(c, SkillType.Electrical, 3f);
            world.TotalCrafted++;
            events?.Add(new GameEvent { Type = GameEventType.Crafted, Message = (recipe.IsDisassembly ? "Salvaged: " : "Crafted: ") + recipe.Name, X = c.X, Y = c.Y, Success = any });
            return any;
        }

        /// <summary>
        /// Availables the recipes using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="onlyCraftable">The only craftable</param>
        /// <returns>The result</returns>
        public static List<RecipeDefinition> AvailableRecipes(CharacterState c, bool onlyCraftable = false)
        {
            List<RecipeDefinition> result = new List<RecipeDefinition>();
            for (int i = 0; i < RecipeDatabase.All.Count; i++)
            {
                if (!onlyCraftable || CanCraft(c, RecipeDatabase.All[i])) result.Add(RecipeDatabase.All[i]);
            }
            return result;
        }
    }
}
