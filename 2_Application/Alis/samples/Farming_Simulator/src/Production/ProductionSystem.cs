// --------------------------------------------------------------------------
//  File:ProductionSystem.cs
//  Alis: FARMING SIMULATOR - factories, recipes, ingredient consumption, production time, storage capacity, costs and energy
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.FarmingSimulator
{
    /// <summary>
    /// The production system class
    /// </summary>
    public static class ProductionSystem
    {
        /// <summary>
        /// Farms the amount using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="productId">The product id</param>
        /// <returns>The total</returns>
        private static double FarmAmount(FarmWorld w, string productId)
        {
            double total = w.FarmStorage.Amount(productId);
            for (int i = 0; i < w.Buildings.Count; i++) { BuildingInstance b = w.Buildings[i]; if (b.Completed && b.Storage != null && b.Storage != w.FarmStorage) total += b.Storage.Amount(productId); }
            return total;
        }

        /// <summary>
        /// Frees the storage kg using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <returns>The free</returns>
        public static double FreeStorageKg(FarmWorld w)
        {
            double free = w.FarmStorage.FreeKg;
            for (int i = 0; i < w.Buildings.Count; i++) if (w.Buildings[i].Completed && w.Buildings[i].Storage != null && w.Buildings[i].Storage != w.FarmStorage) free += w.Buildings[i].Storage.FreeKg;
            return free;
        }

        /// <summary>
        /// Outputses the weight using the specified r
        /// </summary>
        /// <param name="r">The </param>
        /// <returns>The kg</returns>
        public static double OutputsWeight(RecipeDef r)
        {
            double kg = 0;
            foreach (KeyValuePair<string, double> kv in r.Outputs) { ProductDef d = ProductCatalog.Get(kv.Key); kg += kv.Value * (d != null ? d.WeightKg : 1f); }
            return kg;
        }

        /// <summary>
        /// Hases the ingredients using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="recipe">The recipe</param>
        /// <returns>The bool</returns>
        public static bool HasIngredients(FarmWorld w, RecipeDef recipe)
        {
            if (recipe == null) return false;
            foreach (KeyValuePair<string, double> kv in recipe.Inputs) if (kv.Value > 0 && FarmAmount(w, kv.Key) + 0.001 < kv.Value) return false;
            return true;
        }

        /// <summary>
        /// Cans the start using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="b">The </param>
        /// <param name="recipe">The recipe</param>
        /// <param name="reason">The reason</param>
        /// <returns>The bool</returns>
        public static bool CanStart(FarmWorld w, BuildingInstance b, RecipeDef recipe, out string reason)
        {
            reason = string.Empty;
            if (w == null || b == null || recipe == null) { reason = "Missing building or recipe."; return false; }
            if (!b.Completed) { reason = "Building is still under construction."; return false; }
            if (b.Type != recipe.Building) { reason = "Recipe cannot be produced in " + BuildingCatalog.Get(b.Type).Name + "."; return false; }
            if (!string.IsNullOrEmpty(b.ActiveRecipeId)) { reason = "Building is already producing."; return false; }
            if (!HasIngredients(w, recipe)) { reason = "Missing ingredients: " + MissingIngredient(w, recipe); return false; }
            if (FreeStorageKg(w) + 0.01 < OutputsWeight(recipe)) { reason = "Output storage is full."; return false; }
            double cost = recipe.CostPerBatch * (w.Mode == FarmMode.Realistic || w.Options.RealisticRules ? 1.2 : 1.0);
            if (w.Money < cost) { reason = "Not enough money for operating costs (" + cost.ToString("0") + ")."; return false; }
            return true;
        }

        /// <summary>
        /// Missings the ingredient using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="recipe">The recipe</param>
        /// <returns>The string</returns>
        public static string MissingIngredient(FarmWorld w, RecipeDef recipe)
        {
            foreach (KeyValuePair<string, double> kv in recipe.Inputs)
                if (kv.Value > 0 && FarmAmount(w, kv.Key) + 0.001 < kv.Value)
                    return (ProductCatalog.Get(kv.Key)?.Name ?? kv.Key) + " " + FarmAmount(w, kv.Key).ToString("0.0") + "/" + kv.Value.ToString("0.0");
            return string.Empty;
        }

        /// <summary>
        /// Starts the production using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="buildingId">The building id</param>
        /// <param name="recipeId">The recipe id</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool StartProduction(FarmWorld w, int buildingId, string recipeId, out string msg)
        {
            msg = string.Empty;
            BuildingInstance b = w.GetBuilding(buildingId);
            RecipeDef recipe = RecipeCatalog.Get(recipeId);
            if (!CanStart(w, b, recipe, out msg)) return false;
            // Consume real ingredients from farm/building storage.
            foreach (KeyValuePair<string, double> kv in recipe.Inputs)
                if (kv.Value > 0) StorageHelper.TakeFromFarm(w, kv.Key, kv.Value, false);
            double cost = recipe.CostPerBatch * (w.Mode == FarmMode.Realistic || w.Options.RealisticRules ? 1.2 : 1.0);
            EconomySystem.Pay(w, cost, "Production", "Operating cost: " + recipe.Name);
            w.EnergyUsed += recipe.EnergyPerHour * recipe.Hours;
            b.ActiveRecipeId = recipe.Id; b.ProductionProgressHours = 0f;
            msg = "Started producing " + recipe.Name + " at " + b.Name + ".";
            w.Emit(FarmEventType.Product, msg, cost);
            return true;
        }

        /// <summary>
        /// Sets the recipe using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="b">The </param>
        /// <param name="recipeId">The recipe id</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool SetRecipe(FarmWorld w, BuildingInstance b, string recipeId, out string msg)
        {
            msg = string.Empty;
            RecipeDef recipe = RecipeCatalog.Get(recipeId);
            if (b == null || recipe == null || recipe.Building != b.Type) { msg = "Recipe not valid for this building."; return false; }
            if (b.ProductionProgressHours > 0.01f && b.ActiveRecipeId != recipeId) { msg = "Wait for the current batch to finish."; return false; }
            b.ActiveRecipeId = recipeId; b.ProductionProgressHours = 0f;
            msg = "Recipe set: " + recipe.Name + ".";
            return true;
        }

        /// <summary>
        /// Cancels the production using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="b">The </param>
        /// <param name="msg">The msg</param>
        public static void CancelProduction(FarmWorld w, BuildingInstance b, out string msg)
        {
            msg = string.Empty;
            if (b == null) return;
            if (b.ProductionProgressHours > 0.01f) { msg = "Batch cancelled; ingredients already consumed are lost. Auto-produce disabled."; }
            b.ActiveRecipeId = string.Empty; b.ProductionProgressHours = 0f; b.AutoProduce = false;
        }

        /// <summary>
        /// Updates the hourly using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="hours">The hours</param>
        public static void UpdateHourly(FarmWorld w, double hours)
        {
            if (hours <= 0) return;
            for (int i = 0; i < w.Buildings.Count; i++)
            {
                BuildingInstance b = w.Buildings[i];
                if (!b.Completed) continue;
                List<RecipeDef> recipes = RecipeCatalog.ForBuilding(b.Type);
                if (recipes.Count == 0) continue;
                RecipeDef recipe = RecipeCatalog.Get(b.ActiveRecipeId);
                if (recipe == null)
                {
                    if (!b.AutoProduce) continue;
                    recipe = recipes[0];
                    for (int r = 0; r < recipes.Count; r++) if (HasIngredients(w, recipes[r]) && FreeStorageKg(w) + 0.01 >= OutputsWeight(recipes[r])) { recipe = recipes[r]; break; }
                    if (string.IsNullOrEmpty(b.ActiveRecipeId) && !CanStart(w, b, recipe, out _)) continue;
                    if (b.ActiveRecipeId != recipe.Id || b.ProductionProgressHours <= 0.01f)
                    {
                        if (!StartProduction(w, i >= 0 ? b.Id : b.Id, recipe.Id, out _)) continue;
                    }
                }
                if (recipe == null) continue;
                float speed = 0.75f + 0.25f * Math.Max(0.4f, b.Condition) + 0.05f * Math.Max(0, b.Level - 1);
                if (w.Mode == FarmMode.Realistic || w.Options.RealisticRules) speed *= 0.85f;
                b.ProductionProgressHours += (float)hours * speed;
                if (b.ProductionProgressHours >= recipe.Hours)
                {
                    bool allStored = true;
                    foreach (KeyValuePair<string, double> kv in recipe.Outputs)
                    {
                        double added = StorageHelper.AddToFarm(w, kv.Key, kv.Value, false);
                        if (added + 0.001 < kv.Value) { allStored = false; w.Emit(FarmEventType.Error, "Storage full: " + kv.Value.ToString("0") + " " + kv.Key + " could not be stored.", kv.Value - added); }
                    }
                    b.ProducedCount += (int)Math.Max(1, recipe.Outputs.Values.Sum());
                    b.Xp += 1f; b.ProductionProgressHours = 0f;
                    w.Emit(FarmEventType.Product, b.Name + " produced " + recipe.Name + (allStored ? "." : " (some output lost - storage full)."), recipe.Outputs.Values.Sum());
                    // Auto-start next batch if possible; otherwise clear active recipe so another recipe may be selected.
                    b.ActiveRecipeId = string.Empty;
                    if (b.AutoProduce && recipes.Count > 0)
                    {
                        RecipeDef next = recipe;
                        for (int r = 0; r < recipes.Count; r++) if (HasIngredients(w, recipes[r])) { next = recipes[r]; break; }
                        StartProduction(w, b.Id, next.Id, out _);
                    }
                }
            }
        }

        /// <summary>
        /// Upgrades the building using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="b">The </param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool UpgradeBuilding(FarmWorld w, BuildingInstance b, out string msg)
        {
            msg = string.Empty;
            if (b == null || !b.Completed) { msg = "Building unavailable."; return false; }
            if (b.Level >= 3) { msg = "Building is already at maximum level."; return false; }
            BuildingDef d = BuildingCatalog.Get(b.Type);
            double cost = d.Cost * 0.55 * b.Level;
            if (w.Money < cost) { msg = "Not enough money for upgrade (" + cost.ToString("0") + ")."; return false; }
            EconomySystem.Pay(w, cost, "Construction", "Upgraded " + b.Name + " to level " + (b.Level + 1), true);
            b.Level++; b.Condition = Math.Min(1f, b.Condition + 0.15f);
            if (b.Storage != null && d.StorageKg > 0) b.Storage.CapacityKg = d.StorageKg * (1f + 0.35f * (b.Level - 1));
            msg = b.Name + " upgraded to level " + b.Level + ".";
            return true;
        }

        /// <summary>
        /// Productions the progress using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="b">The </param>
        /// <returns>The float</returns>
        public static float ProductionProgress(FarmWorld w, BuildingInstance b)
        {
            RecipeDef recipe = RecipeCatalog.Get(b?.ActiveRecipeId);
            if (recipe == null || recipe.Hours <= 0) return 0f;
            return Math.Max(0f, Math.Min(1f, b.ProductionProgressHours / recipe.Hours));
        }
    }
}
