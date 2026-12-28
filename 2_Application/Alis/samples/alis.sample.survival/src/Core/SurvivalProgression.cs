// --------------------------------------------------------------------------
//  File:SurvivalProgression.cs
//  Alis: WILDERNESS - The Last Survivor - survival progression tiers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.Survival
{
    /// <summary>
    ///     Survival progression driven by actual play milestones: crafting basic items, building
    ///     structures, finding iron ore and smelting the first iron ingot.
    /// </summary>
    public sealed class SurvivalProgression
    {
        /// <summary>Gets current unlocked tier.</summary>
        public ProgressionTier Tier { get; private set; } = ProgressionTier.Primitive;

        /// <summary>Gets total items crafted.</summary>
        public int CraftedCount { get; private set; }

        /// <summary>Gets total structures built.</summary>
        public int StructuresBuilt { get; private set; }

        /// <summary>Gets whether iron ore has been found.</summary>
        public bool HasIronOre { get; private set; }

        /// <summary>Gets whether an iron ingot has been smelted.</summary>
        public bool HasSmeltedIngot { get; private set; }

        /// <summary>Gets display label for current tier.</summary>
        public string TierLabel
        {
            get
            {
                switch (Tier)
                {
                    case ProgressionTier.Primitive:
                        return "PRIMITIVE";
                    case ProgressionTier.Basic:
                        return "BASIC";
                    case ProgressionTier.Advanced:
                        return "ADVANCED";
                    default:
                        return "INDUSTRIAL";
                }
            }
        }

        /// <summary>Resets progression to a fresh run.</summary>
        public void Reset()
        {
            Tier = ProgressionTier.Primitive;
            CraftedCount = 0;
            StructuresBuilt = 0;
            HasIronOre = false;
            HasSmeltedIngot = false;
        }

        /// <summary>Restores saved progression values.</summary>
        /// <param name="tier">Tier.</param>
        /// <param name="crafted">Crafted count.</param>
        /// <param name="structures">Structures built.</param>
        /// <param name="ironOre">Iron ore found.</param>
        /// <param name="ingot">Ingot smelted.</param>
        public void Restore(ProgressionTier tier, int crafted, int structures, bool ironOre, bool ingot)
        {
            Tier = tier;
            CraftedCount = Math.Max(0, crafted);
            StructuresBuilt = Math.Max(0, structures);
            HasIronOre = ironOre;
            HasSmeltedIngot = ingot;
            RecomputeTier();
        }

        /// <summary>Registers a collected item.</summary>
        /// <param name="itemId">Item id.</param>
        public void RegisterItemCollected(string itemId)
        {
            if (string.Equals(itemId, ItemIds.IronOre, StringComparison.OrdinalIgnoreCase))
            {
                HasIronOre = true;
            }

            RecomputeTier();
        }

        /// <summary>Registers a completed craft or station recipe.</summary>
        /// <param name="recipe">Recipe.</param>
        public void RegisterCraft(RecipeDef recipe)
        {
            if (recipe == null)
            {
                return;
            }

            CraftedCount++;
            if (string.Equals(recipe.ResultItemId, ItemIds.IronIngot, StringComparison.OrdinalIgnoreCase))
            {
                HasSmeltedIngot = true;
            }

            if (string.Equals(recipe.ResultItemId, ItemIds.IronOre, StringComparison.OrdinalIgnoreCase))
            {
                HasIronOre = true;
            }

            RecomputeTier();
        }

        /// <summary>Registers a newly built structure.</summary>
        public void RegisterStructure()
        {
            StructuresBuilt++;
            RecomputeTier();
        }

        /// <summary>Checks whether a recipe tier is unlocked.</summary>
        /// <param name="required">Required tier.</param>
        /// <returns>True when unlocked.</returns>
        public bool IsTierUnlocked(ProgressionTier required)
        {
            return Tier >= required;
        }

        /// <summary>Recomputes and returns the newly unlocked tier.</summary>
        /// <returns>Current tier.</returns>
        public ProgressionTier RecomputeTier()
        {
            ProgressionTier derived = ProgressionTier.Primitive;
            if (CraftedCount >= 2 || StructuresBuilt >= 1)
            {
                derived = ProgressionTier.Basic;
            }

            if (derived >= ProgressionTier.Basic && HasIronOre)
            {
                derived = ProgressionTier.Advanced;
            }

            if (derived >= ProgressionTier.Advanced && HasSmeltedIngot)
            {
                derived = ProgressionTier.Industrial;
            }

            if (derived > Tier)
            {
                Tier = derived;
            }

            return Tier;
        }
    }
}
