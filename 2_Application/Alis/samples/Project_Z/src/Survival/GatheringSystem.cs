// --------------------------------------------------------------------------
//  File:GatheringSystem.cs
//  Alis: PROJECT Z - farming, foraging and fishing actions for skill progression and food security
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The gathering system class
    /// </summary>
    public static class GatheringSystem
    {
        /// <summary>
        /// Cans the plant using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        /// <param name="reason">The reason</param>
        /// <returns>The bool</returns>
        public static bool CanPlant(WorldState world, CharacterState c, int tx, int ty, out string reason)
        {
            reason = string.Empty;
            Tile tile = world.TileAt(tx, ty);
            if (tile == null) { reason = "No soil there."; return false; }
            if (tile.Kind != TileKind.Farmland) { reason = "Seeds need tilled farmland."; return false; }
            if (tile.CropPlanted) { reason = "Something is already growing here."; return false; }
            if (!InventorySystem.HasItem(c, "seeds", 1)) { reason = "No seeds."; return false; }
            float ts = ProjectZConstants.TileSize;
            if (GridNavigation.DistanceTiles(c.X, c.Y, (tx + 0.5f) * ts, (ty + 0.5f) * ts) > 2.2f * ts) { reason = "Too far away."; return false; }
            return true;
        }

        /// <summary>
        /// Plants the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        /// <param name="message">The message</param>
        /// <returns>The bool</returns>
        public static bool Plant(WorldState world, CharacterState c, int tx, int ty, out string message)
        {
            if (!CanPlant(world, c, tx, ty, out message)) return false;
            Tile tile = world.TileAt(tx, ty);
            InventorySystem.RemoveItem(c.Inventory, "seeds", 1);
            tile.CropPlanted = true; tile.CropGrowth = 0f;
            SurvivalSystem.RecordExertion(c, 3f, 1.5f);
            SkillSystem.GainXp(c, SkillType.Farming, 12f);
            message = "Planted seeds. They need rain and time to grow.";
            return true;
        }

        /// <summary>
        /// Cans the harvest using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        /// <param name="reason">The reason</param>
        /// <returns>The bool</returns>
        public static bool CanHarvest(WorldState world, CharacterState c, int tx, int ty, out string reason)
        {
            reason = string.Empty;
            Tile tile = world.TileAt(tx, ty);
            if (tile == null || !tile.CropPlanted) { reason = "Nothing planted here."; return false; }
            if (tile.CropGrowth < 0.999f) { reason = "Crop is still growing (" + (tile.CropGrowth * 100f).ToString("0") + "%)."; return false; }
            float ts = ProjectZConstants.TileSize;
            if (GridNavigation.DistanceTiles(c.X, c.Y, (tx + 0.5f) * ts, (ty + 0.5f) * ts) > 2.2f * ts) { reason = "Too far away."; return false; }
            return true;
        }

        /// <summary>
        /// Harvests the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        /// <param name="message">The message</param>
        /// <returns>The bool</returns>
        public static bool Harvest(WorldState world, CharacterState c, int tx, int ty, out string message)
        {
            if (!CanHarvest(world, c, tx, ty, out message)) return false;
            Tile tile = world.TileAt(tx, ty);
            int level = c.Skills.Level(SkillType.Farming);
            int crops = 2 + level / 3 + world.Rng.NextInt(0, 2);
            int seeds = 1 + (world.Rng.Chance(0.35f + level * 0.05f) ? 1 : 0);
            tile.CropPlanted = false; tile.CropGrowth = 0f;
            int added = InventorySystem.AddToCharacter(c, "berries", crops);
            InventorySystem.AddToCharacter(c, "seeds", seeds);
            if (added <= 0)
            {
                message = "Harvest ready, but your pack is full.";
                tile.CropPlanted = true; tile.CropGrowth = 1f;
                return false;
            }
            SurvivalSystem.RecordExertion(c, 3f, 1.5f);
            SkillSystem.GainXp(c, SkillType.Farming, 24f);
            message = "Harvested " + crops + " portions of produce and " + seeds + " seed packets.";
            return true;
        }

        /// <summary>Advances every planted crop. Called each game hour; rain speeds growth while drought and cold slow it.</summary>
        public static void TickCrops(WorldState world, float gameHours)
        {
            if (world == null || gameHours <= 0f) return;
            float precip = world.Rules.WeatherEnabled && world.Weather != null ? world.Weather.Precipitation : 0f;
            float seasonMul = TimeSystem.GetSeason(world) == Season.Winter ? 0.25f : TimeSystem.GetSeason(world) == Season.Summer ? 1.1f : 1f;
            float rate = (0.032f + precip * 0.035f) * seasonMul;
            for (int i = 0; i < world.Tiles.Length; i++)
            {
                Tile tile = world.Tiles[i];
                if (tile == null || !tile.CropPlanted) continue;
                tile.CropGrowth = Math.Min(1f, tile.CropGrowth + rate * gameHours);
            }
        }

        /// <summary>
        /// Forages the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="message">The message</param>
        /// <returns>The bool</returns>
        public static bool Forage(WorldState world, CharacterState c, out string message)
        {
            message = string.Empty;
            if (world == null || c == null || c.IsDead || c.ActionCooldown > 0f) return false;
            if (c.Survival.Stamina < 3f) { message = "Too tired to forage."; return false; }
            c.ActionCooldown = 0.7f;
            SurvivalSystem.RecordExertion(c, 2.5f, 1.5f);
            int level = c.Skills.Level(SkillType.Foraging);
            float chance = Math.Min(0.95f, 0.52f + level * 0.045f + (c.HasTrait(TraitType.GoodMemory) ? 0.05f : 0f));
            SkillSystem.GainXp(c, SkillType.Foraging, 10f);
            if (!world.Rng.Chance(chance)) { message = "Nothing edible found here."; return false; }
            double roll = world.Rng.NextDouble();
            string id = roll < 0.62 ? "berries" : roll < 0.86 ? "herbs" : "seeds";
            int qty = id == "berries" ? 1 + world.Rng.NextInt(0, 3) : 1;
            if (InventorySystem.AddToCharacter(c, id, qty, 1f, 0.8f) <= 0) { message = "Your pack is too full."; return false; }
            message = "Foraged " + qty + " x " + (ItemDatabase.Get(id)?.Name ?? id) + ".";
            ZombieSystem.EmitNoise(world, c.X, c.Y, 2f, 0.3f, NoiseType.Footstep, 0.15f);
            return true;
        }

        /// <summary>
        /// Cans the fish using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="reason">The reason</param>
        /// <returns>The bool</returns>
        public static bool CanFish(WorldState world, CharacterState c, out string reason)
        {
            reason = string.Empty;
            if (!InventorySystem.HasToolTag(c, "fishing_rod")) { reason = "Need a fishing rod."; return false; }
            if (!UtilitiesSystem.IsAdjacentToWater(world, c.TileX, c.TileY, 2.2f)) { reason = "Stand next to water to fish."; return false; }
            return true;
        }

        /// <summary>
        /// Fishes the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="message">The message</param>
        /// <returns>The bool</returns>
        public static bool Fish(WorldState world, CharacterState c, out string message)
        {
            message = string.Empty;
            if (!CanFish(world, c, out message)) return false;
            if (c.Survival.Stamina < 4f) { message = "Too tired to fish."; return false; }
            SurvivalSystem.RecordExertion(c, 3f, 2f);
            int level = c.Skills.Level(SkillType.Fishing);
            bool raining = world.Rules.WeatherEnabled && world.Weather != null && world.Weather.Precipitation > 0.05f;
            float chance = Math.Min(0.92f, 0.42f + level * 0.05f + (raining ? 0.10f : 0f));
            SkillSystem.GainXp(c, SkillType.Fishing, 14f);
            if (!world.Rng.Chance(chance)) { message = "The line comes back empty."; return false; }
            int qty = 1 + (level >= 4 ? 1 : 0) + (world.Rng.Chance(0.2f) ? 1 : 0);
            if (InventorySystem.AddToCharacter(c, "fish_raw", qty, 1f, 0.85f) <= 0) { message = "No room for the catch."; return false; }
            message = "Caught " + qty + " raw fish. Cook it before eating.";
            return true;
        }
    }
}
