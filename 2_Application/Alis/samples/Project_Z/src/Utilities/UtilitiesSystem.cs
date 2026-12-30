// --------------------------------------------------------------------------
//  File:UtilitiesSystem.cs
//  Alis: PROJECT Z - collapsing electricity and water grids, generators, fuel, rain collectors and taps
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The utilities system class
    /// </summary>
    public static class UtilitiesSystem
    {
        /// <summary>
        /// Initializes the world
        /// </summary>
        /// <param name="world">The world</param>
        public static void Initialize(WorldState world)
        {
            if (world == null) return;
            UtilitiesState u = world.Utilities;
            u.PowerGridFailed = false; u.WaterGridFailed = false;
            u.ElectricityOn = true; u.WaterOn = true;
            u.BlackoutHoursRemaining = 0f;
            u.Generators.Clear(); u.Collectors.Clear();
            double start = world.Time.TotalHours;
            u.ScheduledPowerOutHours = (float)(start + 58.0 + world.Rng.NextDouble() * 42.0);
            u.ScheduledWaterOutHours = (float)(start + 84.0 + world.Rng.NextDouble() * 62.0);
            u.NextBlackoutCheckHours = (float)(start + 24.0);
        }

        /// <summary>
        /// Updates the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="gameHours">The game hours</param>
        /// <param name="deltaSeconds">The delta seconds</param>
        public static void Update(WorldState world, float gameHours, float deltaSeconds)
        {
            if (world == null || world.Rules == null) return;
            UtilitiesState u = world.Utilities;
            double now = world.Time.TotalHours;

            if (!u.PowerGridFailed && now >= u.ScheduledPowerOutHours) u.PowerGridFailed = true;
            if (!u.WaterGridFailed && now >= u.ScheduledWaterOutHours) u.WaterGridFailed = true;
            if (u.BlackoutHoursRemaining > 0f) u.BlackoutHoursRemaining = Math.Max(0f, u.BlackoutHoursRemaining - gameHours);
            u.ElectricityOn = !u.PowerGridFailed && u.BlackoutHoursRemaining <= 0f;
            u.WaterOn = !u.WaterGridFailed;

            for (int i = 0; i < u.Generators.Count; i++)
            {
                GeneratorState g = u.Generators[i];
                if (!g.Running) continue;
                if (g.FuelLiters <= 0f) { g.Running = false; g.FuelLiters = 0f; continue; }
                g.FuelLiters = Math.Max(0f, g.FuelLiters - g.FuelBurnLitersPerHour * gameHours);
                if (g.FuelLiters <= 0f) { g.FuelLiters = 0f; g.Running = false; continue; }
                g.NoiseTimer -= deltaSeconds;
                if (g.NoiseTimer <= 0f && deltaSeconds > 0f)
                {
                    g.NoiseTimer = 2.6f;
                    world.Noises.Add(new NoiseStimulus
                    {
                        X = (g.TileX + 0.5f) * ProjectZConstants.TileSize, Y = (g.TileY + 0.5f) * ProjectZConstants.TileSize,
                        Radius = g.PowerRadiusTiles * 0.85f, Intensity = 0.65f, Duration = 0.3f, Type = NoiseType.Vehicle
                    });
                }
            }

            float precip = world.Rules.WeatherEnabled && world.Weather != null ? world.Weather.Precipitation : 0f;
            for (int i = 0; i < u.Collectors.Count; i++)
            {
                WaterCollectorState c = u.Collectors[i];
                c.Clean = false;
                if (precip > 0f)
                    c.WaterLiters = Math.Min(c.MaxLiters, c.WaterLiters + precip * 1.5f * gameHours);
            }
        }

        /// <summary>
        /// Triggers the blackout using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="hours">The hours</param>
        public static void TriggerBlackout(WorldState world, float hours)
        {
            if (world == null) return;
            world.Utilities.BlackoutHoursRemaining = Math.Max(world.Utilities.BlackoutHoursRemaining, Math.Max(0.1f, hours));
            world.Utilities.ElectricityOn = false;
        }

        /// <summary>
        /// Hases the power using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="worldX">The world</param>
        /// <param name="worldY">The world</param>
        /// <returns>The bool</returns>
        public static bool HasPower(WorldState world, float worldX, float worldY)
        {
            if (world == null) return false;
            UtilitiesState u = world.Utilities;
            if (u.ElectricityOn) return true;
            float tx = worldX / ProjectZConstants.TileSize, ty = worldY / ProjectZConstants.TileSize;
            for (int i = 0; i < u.Generators.Count; i++)
            {
                GeneratorState g = u.Generators[i];
                if (!g.Running || g.FuelLiters <= 0f) continue;
                float dx = (g.TileX + 0.5f) - tx, dy = (g.TileY + 0.5f) - ty;
                if (Math.Sqrt(dx * dx + dy * dy) <= g.PowerRadiusTiles) return true;
            }
            return false;
        }

        /// <summary>
        /// Hases the power at tile using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <returns>The bool</returns>
        public static bool HasPowerAtTile(WorldState world, int tileX, int tileY)
        {
            return HasPower(world, (tileX + 0.5f) * ProjectZConstants.TileSize, (tileY + 0.5f) * ProjectZConstants.TileSize);
        }

        /// <summary>
        /// Gets the refrigeration multiplier using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <returns>The float</returns>
        public static float GetRefrigerationMultiplier(WorldState world, int tileX, int tileY)
        {
            bool powered = HasPowerAtTile(world, tileX, tileY);
            return WeatherSystem.GetFoodSpoilageMultiplier(world, powered);
        }

        /// <summary>
        /// Adds the generator using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <param name="buildingId">The building id</param>
        /// <param name="playerBuilt">The player built</param>
        /// <param name="initialFuel">The initial fuel</param>
        /// <returns>The </returns>
        public static GeneratorState AddGenerator(WorldState world, int tileX, int tileY, int buildingId, bool playerBuilt, float initialFuel = 5f)
        {
            GeneratorState g = new GeneratorState
            {
                Id = world.NextId(), TileX = tileX, TileY = tileY, BuildingId = buildingId, PlayerBuilt = playerBuilt,
                FuelLiters = Math.Max(0f, Math.Min(12f, initialFuel))
            };
            world.Utilities.Generators.Add(g);
            return g;
        }

        /// <summary>
        /// Refuels the generator using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="generator">The generator</param>
        /// <param name="character">The character</param>
        /// <param name="liters">The liters</param>
        /// <returns>The bool</returns>
        public static bool RefuelGenerator(WorldState world, GeneratorState generator, CharacterState character, float liters)
        {
            if (world == null || generator == null || character == null || liters <= 0f) return false;
            float room = generator.MaxFuelLiters - generator.FuelLiters;
            if (room <= 0.01f) return false;
            if (!InventorySystem.HasItem(character, "fuel_can")) return false;
            // Convert one fuel can action: the caller normally passes the full can amount, capped by tank room.
            float moved = Math.Min(Math.Min(liters, room), 8f);
            InventorySystem.ConsumeItem(character, "fuel_can", 1);
            generator.FuelLiters += moved;
            return true;
        }

        /// <summary>
        /// Toggles the generator using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="generator">The generator</param>
        /// <returns>The bool</returns>
        public static bool ToggleGenerator(WorldState world, GeneratorState generator)
        {
            if (world == null || generator == null) return false;
            if (generator.Running) { generator.Running = false; return true; }
            if (generator.FuelLiters <= 0.05f) return false;
            generator.Running = true;
            return true;
        }

        /// <summary>
        /// Adds the water collector using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <param name="playerBuilt">The player built</param>
        /// <returns>The </returns>
        public static WaterCollectorState AddWaterCollector(WorldState world, int tileX, int tileY, bool playerBuilt)
        {
            WaterCollectorState c = new WaterCollectorState { Id = world.NextId(), TileX = tileX, TileY = tileY, WaterLiters = 0f, Clean = false };
            world.Utilities.Collectors.Add(c);
            return c;
        }

        /// <summary>
        /// Collects the water from collector using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <param name="collector">The collector</param>
        /// <returns>The int</returns>
        public static int CollectWaterFromCollector(WorldState world, CharacterState c, WaterCollectorState collector)
        {
            if (world == null || c == null || collector == null) return 0;
            if (collector.WaterLiters < 0.5f) return 0;
            if (!InventorySystem.HasItem(c, "empty_bottle", 1)) return 0;
            if (!InventorySystem.CanCarry(c, 0.5f)) return 0;
            InventorySystem.ConsumeItem(c, "empty_bottle", 1);
            collector.WaterLiters = Math.Max(0f, collector.WaterLiters - 0.5f);
            InventorySystem.AddToCharacter(c, "dirty_water", 1);
            return 1;
        }

        /// <summary>
        /// Ises the adjacent to water using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <param name="range">The range</param>
        /// <returns>The bool</returns>
        public static bool IsAdjacentToWater(WorldState world, int tileX, int tileY, float range = 1.9f)
        {
            if (world == null) return false;
            int radius = (int)Math.Ceiling(range);
            for (int y = tileY - radius; y <= tileY + radius; y++)
                for (int x = tileX - radius; x <= tileX + radius; x++)
                {
                    Tile t = world.TileAt(x, y);
                    if (t != null && t.Kind == TileKind.Water)
                    {
                        float dx = x - tileX, dy = y - tileY;
                        if (Math.Sqrt(dx * dx + dy * dy) <= range) return true;
                    }
                }
            return false;
        }

        /// <summary>
        /// Fills the bottle from environment using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <returns>The int</returns>
        public static int FillBottleFromEnvironment(WorldState world, CharacterState c)
        {
            if (world == null || c == null) return 0;
            if (!InventorySystem.HasItem(c, "empty_bottle", 1)) return 0;
            if (!InventorySystem.CanCarry(c, 0.5f)) return 0;
            if (IsAdjacentToWater(world, c.TileX, c.TileY))
            {
                InventorySystem.ConsumeItem(c, "empty_bottle", 1);
                InventorySystem.AddToCharacter(c, "dirty_water", 1);
                return 1;
            }
            // Rain can also be caught directly with an empty bottle during a storm, at a slower rate.
            if (world.Rules.WeatherEnabled && world.Weather != null && world.Weather.Current == WeatherKind.Storm && world.Weather.Precipitation > 0.4f && SurvivalSystem.IsSheltered(world, c) == false)
            {
                InventorySystem.ConsumeItem(c, "empty_bottle", 1);
                InventorySystem.AddToCharacter(c, "dirty_water", 1);
                return 1;
            }
            return 0;
        }

        /// <summary>
        /// Fills the bottle at sink using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="c">The </param>
        /// <returns>The bool</returns>
        public static bool FillBottleAtSink(WorldState world, CharacterState c)
        {
            if (world == null || c == null || !world.Utilities.WaterOn) return false;
            if (!InventorySystem.HasItem(c, "empty_bottle", 1) || !InventorySystem.CanCarry(c, 0.5f)) return false;
            if (!IsNearSink(world, c.TileX, c.TileY, 1.7f)) return false;
            InventorySystem.ConsumeItem(c, "empty_bottle", 1);
            InventorySystem.AddToCharacter(c, "water_bottle", 1);
            return true;
        }

        /// <summary>
        /// Ises the near sink using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <param name="range">The range</param>
        /// <returns>The bool</returns>
        public static bool IsNearSink(WorldState world, int tileX, int tileY, float range)
        {
            int r = (int)Math.Ceiling(range);
            for (int y = tileY - r; y <= tileY + r; y++)
                for (int x = tileX - r; x <= tileX + r; x++)
                {
                    Tile t = world.TileAt(x, y);
                    if (t == null || t.Kind != TileKind.Furniture || t.Prop != PropKind.Sink) continue;
                    float dx = x - tileX, dy = y - tileY;
                    if (Math.Sqrt(dx * dx + dy * dy) <= range) return true;
                }
            return false;
        }

        /// <summary>
        /// Describes the supply using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The string</returns>
        public static string DescribeSupply(WorldState world)
        {
            UtilitiesState u = world.Utilities;
            string power = u.ElectricityOn ? "GRID ON" : u.PowerGridFailed ? "BLACKOUT" : "LOAD SHED";
            string water = u.WaterOn ? "MAINS ON" : "WATER OUT";
            return power + "  •  " + water;
        }
    }
}
