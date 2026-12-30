// --------------------------------------------------------------------------
//  File: CityTestSupport.cs
//  Alis: METROPOLIS - CITY ARCHITECT - shared deterministic test setup helpers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.IO;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.Sample.CityBuilder.Test
{
    /// <summary>
    /// The city test support class
    /// </summary>
    internal static class CityTestSupport
    {
        /// <summary>
        /// The layout class
        /// </summary>
        public sealed class Layout
        {
            /// <summary>
            /// The center
            /// </summary>
            public int CenterX;
            /// <summary>
            /// The center
            /// </summary>
            public int CenterY;
            /// <summary>
            /// The power plant
            /// </summary>
            public Building PowerPlant;
            /// <summary>
            /// The water pump
            /// </summary>
            public Building WaterPump;
            /// <summary>
            /// The substation
            /// </summary>
            public Building Substation;
            /// <summary>
            /// The road count
            /// </summary>
            public int RoadCount;
            /// <summary>
            /// The pipe count
            /// </summary>
            public int PipeCount;
        }

        /// <summary>
        /// Temps the directory
        /// </summary>
        /// <returns>The string</returns>
        public static string TempDirectory()
        {
            return Path.Combine(Path.GetTempPath(), "alis-metropolis-tests", Guid.NewGuid().ToString("N"));
        }

        /// <summary>
        /// News the game using the specified auto events
        /// </summary>
        /// <param name="autoEvents">The auto events</param>
        /// <param name="autoSave">The auto save</param>
        /// <param name="seed">The seed</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <returns>The game</returns>
        public static CityGame NewGame(bool autoEvents = false, bool autoSave = false, int seed = CityConfig.DefaultSeed,
            int width = 40, int height = 40)
        {
            CityGame game = new CityGame();
            game.SaveDirectory = TempDirectory();
            game.AutosaveEnabled = autoSave;
            game.Events.AutoEventsEnabled = autoEvents;
            game.NewCity(seed, width, height);
            return game;
        }

        /// <summary>
        /// Clears the land using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="x0">The </param>
        /// <param name="y0">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        public static void ClearLand(CityGame game, int x0, int y0, int width, int height)
        {
            for (int y = y0; y < y0 + height; y++)
            {
                for (int x = x0; x < x0 + width; x++)
                {
                    CityCell cell = game.Map.GetCellOrNull(x, y);
                    if (cell == null)
                    {
                        continue;
                    }

                    if (cell.Occupied || cell.Road != RoadType.None)
                    {
                        continue;
                    }

                    cell.Terrain = TerrainType.Grass;
                    cell.BaseTerrain = TerrainType.Grass;
                    cell.Zone = ZoneType.None;
                    cell.BuildCost = 0f;
                }
            }
        }

        /// <summary>
        /// Builds the road line using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="type">The type</param>
        /// <param name="x0">The </param>
        /// <param name="y0">The </param>
        /// <param name="length">The length</param>
        /// <param name="horizontal">The horizontal</param>
        /// <returns>The built</returns>
        public static int BuildRoadLine(CityGame game, RoadType type, int x0, int y0, int length, bool horizontal)
        {
            int built = 0;
            for (int i = 0; i < length; i++)
            {
                int x = horizontal ? x0 + i : x0;
                int y = horizontal ? y0 : y0 + i;
                if (game.TryBuildRoad(type, x, y).Success)
                {
                    built++;
                }
            }

            return built;
        }

        /// <summary>
        /// Builds the standard utilities using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <returns>The layout</returns>
        public static Layout BuildStandardUtilities(CityGame game)
        {
            Layout layout = new Layout { CenterX = game.Map.Width / 2, CenterY = game.Map.Height / 2 };
            int cx = layout.CenterX;
            int cy = layout.CenterY;
            ClearLand(game, cx - 13, cy - 10, 27, 20);
            game.Map.SetTerrain(cx - 11, cy - 2, TerrainType.Water);
            layout.RoadCount = BuildRoadLine(game, RoadType.SmallRoad, cx - 12, cy, 25, true);
            ZoneCells(game, ZoneType.Industrial, cx - 8, cy - 4, 4, 4);
            PlacementResult plantResult = game.TryPlaceBuildingAt("POWER_PLANT", cx - 8, cy - 4);
            Assert.True(plantResult.Success, "Power plant failed: " + plantResult.Reason + " money=" + game.Economy.Money);
            PlacementResult pumpResult = game.TryPlaceBuildingAt("WATER_PUMP", cx - 10, cy - 2);
            Assert.True(pumpResult.Success, "Pump failed: " + pumpResult.Reason);
            int pipes = 0;
            if (game.TryPlaceBuildingAt("WATER_PIPE", cx - 10, cy - 3).Success) pipes++;
            if (game.TryPlaceBuildingAt("WATER_PIPE", cx - 10, cy - 4).Success) pipes++;
            for (int x = cx - 10; x <= cx + 10; x++)
            {
                if (game.TryPlaceBuildingAt("WATER_PIPE", x, cy - 5).Success) pipes++;
            }

            layout.PipeCount = pipes;
            PlacementResult subResult = game.TryPlaceBuildingAt("POWER_SUBSTATION", cx + 1, cy - 2);
            Assert.True(subResult.Success, "Substation failed: " + subResult.Reason);
            layout.PowerPlant = game.Buildings.FindFirstOperational("POWER_PLANT");
            layout.WaterPump = game.Buildings.FindFirstOperational("WATER_PUMP");
            layout.Substation = game.Buildings.FindFirstOperational("POWER_SUBSTATION");
            game.Simulation.ForceUpdateAll();
            return layout;
        }

        /// <summary>
        /// Zones the cells using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="zone">The zone</param>
        /// <param name="originX">The origin</param>
        /// <param name="originY">The origin</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        public static void ZoneCells(CityGame game, ZoneType zone, int originX, int originY, int width, int height)
        {
            for (int y = originY; y < originY + height; y++)
            {
                for (int x = originX; x < originX + width; x++)
                {
                    Assert.True(game.Zoning.PaintZone(zone, x, y), "Could not zone cell " + x + "," + y);
                }
            }
        }

        /// <summary>Zones and builds a north-side building adjacent to the standard road.</summary>
        public static Building PlaceNorth(CityGame game, Layout layout, string defId, int originX, int? originY = null)
        {
            BuildingDefinition def = BuildingDatabase.Get(defId);
            Assert.NotNull(def);
            int ox = originX;
            int oy = originY ?? (layout.CenterY - def.Height);
            if (def.IsZonedBuilding)
            {
                ZoneCells(game, def.RequiredZone, ox, oy, def.Width, def.Height);
            }

            PlacementResult result = game.TryPlaceBuildingAt(defId, ox, oy);
            Assert.True(result.Success, "Failed to place " + defId + " at " + ox + "," + oy + ": " + result.Reason);
            return result.Building;
        }

        /// <summary>
        /// Noops
        /// </summary>
        /// <returns>The physics test data</returns>
        public static PhysicsTestData Noop()
        {
            return new PhysicsTestData();
        }

        /// <summary>
        /// The physics test data class
        /// </summary>
        public sealed class PhysicsTestData
        {
        }
    }
}
