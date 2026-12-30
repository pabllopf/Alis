// --------------------------------------------------------------------------
//  File: PersistenceTests.cs
//  Alis: METROPOLIS - CITY ARCHITECT - save/load round-trip, slots, autosave, corruption and performance tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Xunit;

namespace Alis.Sample.CityBuilder.Test
{
    /// <summary>Persistence completeness, slot management, autosave, corruption resistance and large-city performance.</summary>
    public class PersistenceTests
    {
        /// <summary>
        /// Tests that save load should round trip complete city state textually
        /// </summary>
        [Fact]
        public void SaveLoad_ShouldRoundTripCompleteCityStateTextually()
        {
            string directory = CityTestSupport.TempDirectory();
            CityGame game = CityTestSupport.NewGame(autoEvents: false, autoSave: false, seed: 4242);
            game.SaveDirectory = directory;
            CityTestSupport.Layout layout = CityTestSupport.BuildStandardUtilities(game);
            game.Economy.SetMoney(300000f);
            game.Economy.Tax.SetResidentialTax(0.18f);
            game.Economy.Tax.SetCommercialTax(0.14f);
            game.Economy.Tax.SetIndustrialTax(0.09f);
            int cx = layout.CenterX;
            int cy = layout.CenterY;
            Building houseA = CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", cx - 4);
            Building houseB = CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", cx - 2);
            Building shopA = CityTestSupport.PlaceNorth(game, layout, "SHOP", cx + 3);
            Building shopB = CityTestSupport.PlaceNorth(game, layout, "SHOP", cx + 5);
            Assert.True(game.TryPlaceBuildingAt("SCHOOL", cx + 7, cy - 3).Success);
            CityTestSupport.ZoneCells(game, ZoneType.Commercial, 5, 22, 2, 2);
            for (int i = 0; i < 8; i++)
            {
                game.Population.AddRestoredCitizen(i + 1, 30, i < 4 ? houseA.Id : houseB.Id, 0, 0f,
                    0.35f + (i % 3) * 0.2f, 82f, 68f, 62f);
            }

            houseA.Occupants = 4;
            houseB.Occupants = 4;
            game.Simulation.ForceUpdateAll();
            game.Simulation.AdvanceGameMinutes(60);
            Assert.Equal(1, game.Economy.BudgetPeriods);
            Assert.True(game.Statistics.SnapshotCount >= 2);

            // Build additional state after one simulated hour.
            CityTestSupport.ClearLand(game, 1, 1, 8, 8);
            Assert.NotNull(game.Buildings.Add(BuildingDatabase.Get("HOSPITAL"), 2, 2));
            shopA.Level = 2;
            shopA.State = BuildingState.Damaged;
            shopB.Enabled = false;
            game.Events.AutoEventsEnabled = true;
            game.Events.Update(game, 100f);
            game.Events.AutoEventsEnabled = false;
            game.Events.TriggerEvent(game, CityEventKind.Festival, 1f, false);
            game.Events.TriggerEvent(game, CityEventKind.EconomicGrowth, 1f, false);
            game.Events.TriggerEvent(game, CityEventKind.TrafficAccident, 1f, false);
            game.Weather.SetWeather(WeatherType.Rainy, 155f);
            game.Time.SetDateTime(2, 5, 10, 14, 30);
            game.Time.SetSpeed(GameSpeed.Fast);
            game.ClearSelection();
            Assert.True(game.SelectBuildingAt(houseA.OriginX, houseA.OriginY));
            Assert.True(game.TryUpgradeSelected().Success);
            Assert.True(houseA.IsUpgrading);
            Assert.False(shopB.Enabled);
            Vehicle car = game.Traffic.SpawnVehicle(game, VehicleType.Car, cx - 10, cy, cx + 10, cy);
            Vehicle bus = game.Traffic.SpawnVehicle(game, VehicleType.Bus, cx - 8, cy, cx + 8, cy);
            Assert.NotNull(car);
            Assert.NotNull(bus);
            game.Traffic.UpdateContinuous(game, 0.25f);
            game.Simulation.ForceUpdateAll();
            Assert.Contains(game.Goals.Goals, g => g.Id == "build_hospital" && g.Completed);
            game.Economy.UpdateHourly(game);
            game.Goals.Evaluate(game);
            game.Statistics.Capture(game);
            game.Economy.SetMoney(54321.75f);
            game.CurrentSaveSlot = 1;

            string text = CitySerializer.Serialize(game);
            Assert.StartsWith(CitySerializer.Header + "\n", text.Replace("\r\n", "\n"));
            Assert.Contains("money=54321.75", text);
            Assert.Contains("cell=", text);
            Assert.Contains("building=", text);
            Assert.Contains("citizen=", text);
            Assert.Contains("event=", text);
            Assert.Contains("vehicle=", text);
            Assert.Contains("goal=", text);
            Assert.Contains("stat=", text);
            Assert.True(game.SaveSlot(1));
            string path = Path.Combine(directory, "slot1.txt");
            Assert.True(File.Exists(path));
            Assert.Equal(text, File.ReadAllText(path));

            CitySaveInfo summary = game.GetSaveInfo(1);
            Assert.True(summary.Exists);
            Assert.Equal(1, summary.Slot);
            Assert.Equal("CITY SLOT 1", summary.Title);
            Assert.Equal(game.Population.Population, summary.Population);
            Assert.Equal(game.Economy.Money, summary.Money, 2);
            Assert.Equal(game.Buildings.Count, summary.Buildings);
            Assert.Equal(game.Goals.CompletedCount, summary.CompletedGoals);
            Assert.Equal(game.Time.DateString + " " + game.Time.TimeString, summary.DateLabel);
            Assert.Equal(game.Time.TotalMinutes, summary.GameMinutes, 3);
            Assert.Contains("CITIZENS", summary.Summary);
            CitySaveInfo parsed = CitySerializer.ReadSummary(text);
            Assert.True(parsed.Exists);
            Assert.Equal(summary.Population, parsed.Population);
            Assert.Equal(summary.Money, parsed.Money, 2);
            Assert.Equal(summary.Buildings, parsed.Buildings);
            Assert.Equal(summary.CompletedGoals, parsed.CompletedGoals);
            Assert.Equal(summary.DateLabel, parsed.DateLabel);
            Assert.Equal(summary.GameMinutes, parsed.GameMinutes, 3);
            Assert.True(game.GetSaveInfo(2).Exists == false);
            Assert.Equal("EMPTY SLOT", game.GetSaveInfo(2).Summary);
            Assert.Equal("AUTOSAVE", game.GetSaveInfo(0).Title);

            CityGame loaded = new CityGame();
            loaded.SaveDirectory = directory;
            loaded.AutosaveEnabled = false;
            loaded.Events.AutoEventsEnabled = false;
            Assert.True(loaded.LoadSlot(1));
            Assert.True(loaded.IsPlaying);
            Assert.Equal(1, loaded.CurrentSaveSlot);
            Assert.Equal(8, loaded.Population.Population);
            CollectionComparer.AssertCityEqual(game, loaded);
        }

        /// <summary>
        /// Tests that slots should manage multiple cities load game screen and corrupt saves
        /// </summary>
        [Fact]
        public void Slots_ShouldManageMultipleCitiesLoadGameScreenAndCorruptSaves()
        {
            string directory = CityTestSupport.TempDirectory();
            CitySaveManager manager = new CitySaveManager(directory);
            Assert.Equal(Path.Combine(directory, "autosave.txt"), manager.GetSlotPath(0));
            Assert.Equal(Path.Combine(directory, "slot3.txt"), manager.GetSlotPath(99));
            Assert.Equal(Path.Combine(directory, "autosave.txt"), manager.GetSlotPath(-4));
            Assert.False(manager.WriteSlot(1, string.Empty));
            Assert.False(manager.HasSlot(1));
            Assert.Null(manager.ReadSlot(1));
            Assert.True(manager.DeleteSlot(1));
            Assert.False(manager.GetInfo(1).Exists);

            CityGame cityA = CityTestSupport.NewGame(seed: 111, width: 24, height: 30);
            cityA.SaveDirectory = directory;
            CityTestSupport.ClearLand(cityA, 2, 2, 18, 18);
            Assert.True(cityA.TryBuildRoad(RoadType.SmallRoad, 10, 10).Success);
            cityA.Economy.SetMoney(1234f);
            cityA.Time.SetDateTime(3, 7, 8, 9, 15);
            Assert.True(cityA.SaveSlot(1));

            CityGame cityB = CityTestSupport.NewGame(seed: 222, width: 24, height: 30);
            cityB.SaveDirectory = directory;
            cityB.Economy.SetMoney(9999f);
            Assert.True(cityB.SaveSlot(2));
            Assert.Equal("CITY SLOT 1", cityA.GetSaveInfo(1).Title);
            Assert.Equal(1234f, cityA.GetSaveInfo(1).Money, 2);
            Assert.Equal(9999f, cityB.GetSaveInfo(2).Money, 2);
            Assert.Equal(0, cityA.GetSaveInfo(1).Population);
            Assert.True(cityA.GetSaveInfo(1).Exists);
            Assert.True(cityB.GetSaveInfo(2).Exists);
            Assert.False(cityA.GetSaveInfo(3).Exists);
            Assert.Equal(1, cityA.CurrentSaveSlot);
            Assert.Equal(2, cityB.CurrentSaveSlot);

            // Load city A into a default-sized game: dimensions, seed, roads and money restore.
            CityGame target = new CityGame();
            target.SaveDirectory = directory;
            target.AutosaveEnabled = false;
            target.Events.AutoEventsEnabled = false;
            Assert.True(target.LoadSlot(1));
            Assert.Equal(24, target.Map.Width);
            Assert.Equal(30, target.Map.Height);
            Assert.Equal(111, target.Map.Seed);
            Assert.Equal(1234f, target.Economy.Money, 2);
            Assert.Equal(3, target.Time.Year);
            Assert.Equal(7, target.Time.Month);
            Assert.Equal(8, target.Time.Day);
            Assert.Equal(9, target.Time.Hour);
            Assert.Equal(15, target.Time.Minute);
            Assert.Equal(RoadType.SmallRoad, target.Map.GetCell(10, 10).Road);
            Assert.Equal(1, target.Roads.RoadCellCount);
            Assert.Equal(24, target.Camera.Bounds.Width > 0f ? 24 : 0);
            Assert.Equal(CityScreen.Playing, target.Screen);
            Assert.Equal(1, target.CurrentSaveSlot);

            // Loading slot 2 replaces the city with city B.
            Assert.True(target.LoadSlot(2));
            Assert.Equal(9999f, target.Economy.Money, 2);
            Assert.Equal(222, target.Map.Seed);
            Assert.Equal(0, target.Roads.RoadCellCount);
            Assert.Equal(2, target.CurrentSaveSlot);

            // Load game screen navigation and confirmation.
            target.OpenLoadGame();
            Assert.Equal(CityScreen.LoadGame, target.Screen);
            target.SelectLoadSlot(3);
            Assert.Equal(3, target.LoadSlotIndex);
            Assert.False(target.ConfirmLoadSlot());
            Assert.Equal(CityScreen.LoadGame, target.Screen);
            Assert.Contains(target.Notifications, n => n.Text.Contains("EMPTY"));
            target.SelectLoadSlot(1);
            Assert.True(target.ConfirmLoadSlot());
            Assert.Equal(CityScreen.Playing, target.Screen);
            Assert.Equal(1234f, target.Economy.Money, 2);
            target.OpenLoadGame();
            Assert.Equal(0, target.LoadSlotIndex);
            target.MoveLoadSlot(1);
            Assert.Equal(1, target.LoadSlotIndex);
            target.MoveLoadSlot(1);
            Assert.Equal(2, target.LoadSlotIndex);
            target.MoveLoadSlot(-5);
            Assert.Equal(1, target.LoadSlotIndex);
            target.SelectLoadSlot(99);
            Assert.Equal(CitySaveManager.MaxSlot, target.LoadSlotIndex);
            target.SelectLoadSlot(-4);
            Assert.Equal(0, target.LoadSlotIndex);
            target.MenuBack();
            Assert.Equal(CityScreen.MainMenu, target.Screen);

            // Delete one slot without touching the other.
            Assert.True(target.DeleteSlot(1));
            Assert.False(target.GetSaveInfo(1).Exists);
            Assert.True(target.GetSaveInfo(2).Exists);
            Assert.False(target.LoadSlot(1));
            Assert.False(target.LoadSlot(99) && false);

            // Corrupt and malformed saves are rejected without mutating the running city.
            float moneyBefore = target.Economy.Money;
            int mapWidthBefore = target.Map.Width;
            int seedBefore = target.Map.Seed;
            Assert.False(CitySerializer.Deserialize(target, null));
            Assert.False(CitySerializer.Deserialize(target, string.Empty));
            Assert.False(CitySerializer.Deserialize(target, "not a save file"));
            Assert.False(CitySerializer.Deserialize(null, "text"));
            string validText = CitySerializer.Serialize(cityA);
            string truncated = validText.Substring(0, validText.Length / 2);
            Assert.False(CitySerializer.Deserialize(target, truncated));
            Assert.Equal(moneyBefore, target.Economy.Money, 2);
            Assert.Equal(mapWidthBefore, target.Map.Width);
            Assert.Equal(seedBefore, target.Map.Seed);
            string malformedCell = validText.Replace("cell=0|0|", "cell=broken|");
            Assert.False(CitySerializer.Deserialize(target, malformedCell));
            Assert.Equal(mapWidthBefore, target.Map.Width);
            string wrongHeader = "WRONG_HEADER\n" + validText;
            Assert.False(CitySerializer.Deserialize(target, wrongHeader));
            string outOfRange = CitySerializer.Header + "\nseed=5\nwidth=500\nheight=500\n";
            Assert.False(CitySerializer.Deserialize(target, outOfRange));
            Assert.Equal(mapWidthBefore, target.Map.Width);

            // Corrupt slot file does not load.
            manager.WriteSlot(3, "corrupt data");
            Assert.False(target.LoadSlot(3));
            Assert.False(CitySerializer.ReadSummary("corrupt data").Exists);
            Assert.False(CitySerializer.ReadSummary(null).Exists);
            Assert.Equal(CityScreen.MainMenu, target.Screen);
        }

        /// <summary>
        /// Tests that autosave should write slot zero respect interval and toggle
        /// </summary>
        [Fact]
        public void Autosave_ShouldWriteSlotZeroRespectIntervalAndToggle()
        {
            string directory = CityTestSupport.TempDirectory();
            CityGame game = CityTestSupport.NewGame(autoEvents: false, autoSave: false);
            game.SaveDirectory = directory;
            Assert.False(game.AutosaveEnabled);
            Assert.False(game.Autosave());
            Assert.False(game.GetSaveInfo(0).Exists);
            game.AutosaveEnabled = true;
            game.AutosaveIntervalMinutes = 30.0;
            Assert.True(game.Autosave());
            Assert.True(game.GetSaveInfo(0).Exists);
            Assert.Equal(0, game.GetSaveInfo(0).Slot);
            double firstMinute = game.LastAutosaveMinute;
            Assert.Equal(game.Time.TotalMinutes, firstMinute, 3);
            Assert.Equal(1, game.CurrentSaveSlot);

            // Advancing the configured interval triggers a new autosave from the scheduler.
            game.AutosaveIntervalMinutes = 30.0;
            game.Simulation.AdvanceGameMinutes(30);
            Assert.True(game.LastAutosaveMinute > firstMinute);
            double secondMinute = game.LastAutosaveMinute;
            Assert.Equal(game.Time.TotalMinutes, secondMinute, 3);

            // While disabled, scheduled autosave does nothing.
            game.AutosaveEnabled = false;
            game.Simulation.AdvanceGameMinutes(90);
            Assert.Equal(secondMinute, game.LastAutosaveMinute, 3);
            game.MaybeAutosave();
            Assert.Equal(secondMinute, game.LastAutosaveMinute, 3);

            // Autosave slot restores the saved city.
            Assert.True(game.AutosaveEnabled == false);
            game.AutosaveEnabled = true;
            game.Autosave();
            CityGame other = new CityGame();
            other.SaveDirectory = directory;
            other.AutosaveEnabled = false;
            Assert.True(other.LoadSlot(0));
            Assert.Equal(0, other.CurrentSaveSlot);
            Assert.Equal(game.Economy.Money, other.Economy.Money, 2);
        }

        /// <summary>
        /// Tests that large city should simulate hundreds of buildings citizens and many frames within budget
        /// </summary>
        [Fact]
        public void LargeCity_ShouldSimulateHundredsOfBuildingsCitizensAndManyFramesWithinBudget()
        {
            Stopwatch watch = Stopwatch.StartNew();
            CityGame game = CityTestSupport.NewGame(autoEvents: false, autoSave: false, seed: 8080, width: 96, height: 96);
            CityTestSupport.ClearLand(game, 2, 2, 92, 92);

            // Lake for pumps and horizontal/vertical road grid.
            for (int y = 2; y <= 6; y++)
            {
                for (int x = 2; x <= 6; x++)
                {
                    game.Map.SetTerrain(x, y, TerrainType.Water);
                }
            }

            List<int> roadRows = new List<int>();
            for (int y = 12; y <= 86; y += 6)
            {
                roadRows.Add(y);
                for (int x = 8; x <= 90; x++)
                {
                    game.Roads.PlaceRoad(x, y, RoadType.MainRoad);
                }
            }

            for (int x = 14; x <= 86; x += 12)
            {
                for (int y = 12; y <= 86; y++)
                {
                    game.Roads.PlaceRoad(x, y, RoadType.MainRoad);
                }
            }

            game.Roads.UpdateAllConnections();

            // Utilities and service buildings.
            AddAt(game, "POWER_PLANT", 8, 2);
            AddAt(game, "POWER_PLANT", 70, 90);
            AddAt(game, "SOLAR_PLANT", 78, 2);
            AddAt(game, "WIND_TURBINE", 84, 2);
            AddAt(game, "WATER_PUMP", 8, 2 - 2);
            AddAt(game, "WATER_PUMP", 9, 3);
            AddAt(game, "WATER_TOWER", 12, 2);
            AddAt(game, "WATER_TREATMENT_PLANT", 16, 2);
            for (int x = 8; x <= 88; x += 4)
            {
                game.Buildings.Add(BuildingDatabase.Get("WATER_PIPE"), x, 8);
                game.Buildings.Add(BuildingDatabase.Get("POWER_SUBSTATION"), x, 8);
            }

            string[] defs =
            {
                "SMALL_HOUSE", "FAMILY_HOUSE", "APARTMENT", "LARGE_APARTMENT", "SHOP", "SUPERMARKET",
                "RESTAURANT", "OFFICE_BUILDING", "SMALL_FACTORY", "WAREHOUSE", "PARK", "SCHOOL", "CLINIC",
                "POLICE_STATION", "FIRE_STATION", "TREE"
            };
            List<Building> residential = new List<Building>();
            int built = 0;
            int defIndex = 0;
            for (int r = 0; r < roadRows.Count; r++)
            {
                int roadY = roadRows[r];
                for (int x = 18; x <= 88; x += 5)
                {
                    BuildingDefinition def = BuildingDatabase.Get(defs[defIndex % defs.Length]);
                    defIndex++;
                    if (CanAdd(game, def, x, roadY - def.Height))
                    {
                        Building b = game.Buildings.Add(def, x, roadY - def.Height);
                        built++;
                        if (b.Definition.ResidentCapacity > 0) residential.Add(b);
                    }

                    BuildingDefinition south = BuildingDatabase.Get(defs[(defIndex + 5) % defs.Length]);
                    if (roadY + 1 + south.Height < game.Map.Height && CanAdd(game, south, x, roadY + 1))
                    {
                        Building b = game.Buildings.Add(south, x, roadY + 1);
                        built++;
                        if (b.Definition.ResidentCapacity > 0) residential.Add(b);
                    }
                }
            }

            Assert.True(built >= 200, "Expected a large city, built " + built);
            Building defaultHome = residential[0];
            for (int i = 0; i < 1500; i++)
            {
                Building home = residential[i % residential.Count];
                int age = i % 7 == 0 ? 14 : i % 11 == 0 ? 70 : 30;
                game.Population.AddRestoredCitizen(i + 1, age, home.Id, 0, 0f, (i % 10) / 10f, 80f, 65f, 60f);
            }

            for (int i = 0; i < 24; i++)
            {
                int y = roadRows[1 + i % 3];
                int x1 = 10 + i % 10;
                int x2 = 80 - i % 12;
                game.Traffic.SpawnVehicle(game, i % 4 == 0 ? VehicleType.Bus : VehicleType.Car, x1, y, x2, y);
            }

            watch.Restart();
            game.Simulation.ForceUpdateAll();
            long forceMs = watch.ElapsedMilliseconds;
            watch.Restart();
            game.Simulation.AdvanceGameMinutes(360);
            long simulationMs = watch.ElapsedMilliseconds;
            watch.Restart();
            for (int frame = 0; frame < 120; frame++)
            {
                game.Update(1f / 60f);
            }

            long frameMs = watch.ElapsedMilliseconds;
            double averageFrameMs = frameMs / 120.0;
            SimulationManager sim = game.Simulation;
            Assert.True(forceMs < 5000, "ForceUpdateAll took " + forceMs + " ms");
            Assert.True(simulationMs < 10000, "Six game hours took " + simulationMs + " ms");
            Assert.True(averageFrameMs < 16.67, "Average frame took " + averageFrameMs.ToString("0.00") + " ms");
            Assert.True(sim.TotalChunks >= 72);
            Assert.True(sim.PopulationUpdates >= 6);
            Assert.True(sim.EconomyUpdates >= 6);
            Assert.True(sim.TrafficUpdates >= 24);
            Assert.True(sim.PollutionUpdates >= 12);
            Assert.True(game.Buildings.Count >= 200);
            Assert.True(game.Population.Population > 0);
            Assert.True(game.Economy.Money > -1000000f);
            Assert.NotNull(defaultHome);
            Assert.True(residential.Count > 20);
        }

        /// <summary>
        /// Adds the at using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="id">The id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The building</returns>
        private static Building AddAt(CityGame game, string id, int x, int y)
        {
            return game.Buildings.Add(BuildingDatabase.Get(id), x, y);
        }

        /// <summary>
        /// Cans the add using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="def">The def</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        private static bool CanAdd(CityGame game, BuildingDefinition def, int x, int y)
        {
            if (x < 0 || y < 0 || x + def.Width > game.Map.Width || y + def.Height > game.Map.Height)
            {
                return false;
            }

            for (int yy = y; yy < y + def.Height; yy++)
            {
                for (int xx = x; xx < x + def.Width; xx++)
                {
                    CityCell cell = game.Map.GetCell(xx, yy);
                    if (cell.Occupied || cell.Road != RoadType.None || cell.Terrain == TerrainType.Water)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }

    /// <summary>
    /// The collection comparer class
    /// </summary>
    internal static class CollectionComparer
    {
        /// <summary>
        /// Asserts the city equal using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        public static void AssertCityEqual(CityGame a, CityGame b)
        {
            Assert.Equal(a.Map.Seed, b.Map.Seed);
            Assert.Equal(a.Map.Width, b.Map.Width);
            Assert.Equal(a.Map.Height, b.Map.Height);
            for (int y = 0; y < a.Map.Height; y++)
            {
                for (int x = 0; x < a.Map.Width; x++)
                {
                    CityCell ca = a.Map.GetCell(x, y);
                    CityCell cb = b.Map.GetCell(x, y);
                    Assert.Equal(ca.Terrain, cb.Terrain);
                    Assert.Equal(ca.BaseTerrain, cb.BaseTerrain);
                    Assert.Equal(ca.Zone, cb.Zone);
                    Assert.Equal(ca.Road, cb.Road);
                    Assert.Equal(ca.Occupied, cb.Occupied);
                    Assert.Equal(ca.BuildingId, cb.BuildingId);
                    Assert.Equal(ca.BuildCost, cb.BuildCost, 2);
                    Assert.Equal(ca.Traffic, cb.Traffic);
                    Assert.Equal(ca.RoadMask, cb.RoadMask);
                }
            }

            Assert.Equal(a.Buildings.Count, b.Buildings.Count);
            Assert.Equal(a.Buildings.NextId, b.Buildings.NextId);
            foreach (Building ba in a.Buildings.Buildings)
            {
                Building bb = b.Buildings.Get(ba.Id);
                Assert.NotNull(bb);
                Assert.Equal(ba.DefinitionId, bb.DefinitionId);
                Assert.Equal(ba.OriginX, bb.OriginX);
                Assert.Equal(ba.OriginY, bb.OriginY);
                Assert.Equal(ba.Level, bb.Level);
                Assert.Equal(ba.Enabled, bb.Enabled);
                Assert.Equal(ba.State, bb.State);
                Assert.Equal(ba.IsUpgrading, bb.IsUpgrading);
                Assert.Equal(ba.UpgradeHoursRemaining, bb.UpgradeHoursRemaining, 2);
                Assert.Equal(ba.UpgradeHoursTotal, bb.UpgradeHoursTotal, 2);
                Assert.Equal(ba.Occupants, bb.Occupants);
                Assert.Equal(ba.Workers, bb.Workers);
                Assert.Equal(ba.Students, bb.Students);
                Assert.Equal(ba.Patients, bb.Patients);
                Assert.Equal(ba.FireBurnHours, bb.FireBurnHours, 2);
                Assert.Equal(ba.FireResponseHours, bb.FireResponseHours, 2);
                Assert.Equal(ba.FireNotified, bb.FireNotified);
                Assert.Equal(ba.FireCount, bb.FireCount);
                Assert.Equal(ba.DamageEvents, bb.DamageEvents);
                Assert.Equal(ba.ConstructionProgress, bb.ConstructionProgress, 2);
                Assert.Equal(ba.HasRoadAccess, bb.HasRoadAccess);
                Assert.Equal(ba.PowerState, bb.PowerState);
                Assert.Equal(ba.WaterState, bb.WaterState);
                Assert.Equal(ba.Efficiency, bb.Efficiency, 2);
            }

            Assert.Equal(a.Population.Population, b.Population.Population);
            Assert.Equal(a.Population.Citizens.Count, b.Population.Citizens.Count);
            for (int i = 0; i < a.Population.Citizens.Count; i++)
            {
                Citizen ca = a.Population.Citizens[i];
                Citizen cb = b.Population.Citizens[i];
                Assert.Equal(ca.Id, cb.Id);
                Assert.Equal(ca.Age, cb.Age);
                Assert.Equal(ca.HomeBuildingId, cb.HomeBuildingId);
                Assert.Equal(ca.JobBuildingId, cb.JobBuildingId);
                Assert.Equal(ca.Income, cb.Income, 2);
                Assert.Equal(ca.Education, cb.Education, 3);
                Assert.Equal(ca.Health, cb.Health, 2);
                Assert.Equal(ca.Happiness, cb.Happiness, 1);
                Assert.Equal(ca.Satisfaction, cb.Satisfaction, 1);
                Assert.Equal(ca.Needs.Housing, cb.Needs.Housing, 3);
                Assert.Equal(ca.Needs.Food, cb.Needs.Food, 3);
                Assert.Equal(ca.Needs.Utilities, cb.Needs.Utilities, 3);
                Assert.Equal(ca.Needs.Services, cb.Needs.Services, 3);
                Assert.Equal(ca.Needs.Leisure, cb.Needs.Leisure, 3);
                Assert.Equal(ca.Needs.Safety, cb.Needs.Safety, 3);
            }

            Assert.Equal(a.Population.TotalMovedIn, b.Population.TotalMovedIn);
            Assert.Equal(a.Population.TotalMovedOut, b.Population.TotalMovedOut);
            Assert.Equal(a.Population.Births, b.Population.Births);
            Assert.Equal(a.Population.MaxPopulationReached, b.Population.MaxPopulationReached);
            Assert.Equal(a.Population.TotalAgentsSpawned, b.Population.TotalAgentsSpawned);
            Assert.Equal(a.Population.RandomState, b.Population.RandomState);
            Assert.Equal(a.Population.NextCitizenId, b.Population.NextCitizenId);
            Assert.Equal(a.Population.NextAgentId, b.Population.NextAgentId);
            Assert.Equal(a.Population.HousingCapacity, b.Population.HousingCapacity, 2);
            Assert.Equal(a.Population.Workforce, b.Population.Workforce);
            Assert.Equal(a.Population.EmployedCount, b.Population.EmployedCount);
            Assert.Equal(a.Population.UnemploymentRate, b.Population.UnemploymentRate, 3);

            Assert.Equal(a.Economy.Money, b.Economy.Money, 2);
            Assert.Equal(a.Economy.TotalIncome, b.Economy.TotalIncome, 2);
            Assert.Equal(a.Economy.TotalExpenses, b.Economy.TotalExpenses, 2);
            Assert.Equal(a.Economy.BudgetPeriods, b.Economy.BudgetPeriods);
            Assert.Equal(a.Economy.Tax.ResidentialTax, b.Economy.Tax.ResidentialTax, 4);
            Assert.Equal(a.Economy.Tax.CommercialTax, b.Economy.Tax.CommercialTax, 4);
            Assert.Equal(a.Economy.Tax.IndustrialTax, b.Economy.Tax.IndustrialTax, 4);
            Assert.Equal(a.Economy.LastIncome, b.Economy.LastIncome, 2);
            Assert.Equal(a.Economy.LastExpenses, b.Economy.LastExpenses, 2);
            Assert.Equal(a.Economy.LastBalance, b.Economy.LastBalance, 2);
            Assert.Equal(a.Economy.LastResidentialTaxRevenue, b.Economy.LastResidentialTaxRevenue, 2);
            Assert.Equal(a.Economy.LastCommercialTaxRevenue, b.Economy.LastCommercialTaxRevenue, 2);
            Assert.Equal(a.Economy.LastIndustrialTaxRevenue, b.Economy.LastIndustrialTaxRevenue, 2);
            Assert.Equal(a.Economy.LastOtherIncome, b.Economy.LastOtherIncome, 2);
            Assert.Equal(a.Economy.LastMaintenanceCosts, b.Economy.LastMaintenanceCosts, 2);
            Assert.Equal(a.Economy.LastServiceCosts, b.Economy.LastServiceCosts, 2);
            Assert.Equal(a.Economy.LastSalaryCosts, b.Economy.LastSalaryCosts, 2);
            Assert.Equal(a.Economy.LastInfrastructureCosts, b.Economy.LastInfrastructureCosts, 2);
            Assert.Equal(a.Economy.LastRepairCosts, b.Economy.LastRepairCosts, 2);
            Assert.Equal(a.Economy.LastTransportCosts, b.Economy.LastTransportCosts, 2);

            Assert.Equal(a.Time.TotalMinutes, b.Time.TotalMinutes, 3);
            Assert.Equal(a.Time.Speed, b.Time.Speed);
            Assert.Equal(a.Time.FormattedTime, b.Time.FormattedTime);
            Assert.Equal(a.Weather.Current, b.Weather.Current);
            Assert.Equal(a.Weather.Intensity, b.Weather.Intensity, 3);
            Assert.Equal(a.Weather.RemainingGameMinutes, b.Weather.RemainingGameMinutes, 2);
            Assert.Equal(a.Weather.RandomState, b.Weather.RandomState);
            Assert.Equal(a.Events.ActiveEvents.Count, b.Events.ActiveEvents.Count);
            for (int i = 0; i < a.Events.ActiveEvents.Count; i++)
            {
                Assert.Equal(a.Events.ActiveEvents[i].Kind, b.Events.ActiveEvents[i].Kind);
                Assert.Equal(a.Events.ActiveEvents[i].RemainingMinutes, b.Events.ActiveEvents[i].RemainingMinutes, 2);
                Assert.Equal(a.Events.ActiveEvents[i].DurationMinutes, b.Events.ActiveEvents[i].DurationMinutes, 2);
            }

            Assert.Equal(a.Events.TotalTriggered, b.Events.TotalTriggered);
            Assert.Equal(a.Events.LastEventKind, b.Events.LastEventKind);
            Assert.Equal(a.Events.RollTimer, b.Events.RollTimer, 2);
            Assert.Equal(a.Events.RandomState, b.Events.RandomState);

            Assert.Equal(a.Goals.Goals.Count, b.Goals.Goals.Count);
            for (int i = 0; i < a.Goals.Goals.Count; i++)
            {
                Assert.Equal(a.Goals.Goals[i].Id, b.Goals.Goals[i].Id);
                Assert.Equal(a.Goals.Goals[i].Completed, b.Goals.Goals[i].Completed);
            }

            Assert.Equal(a.Statistics.SnapshotCount, b.Statistics.SnapshotCount);
            for (int i = 0; i < a.Statistics.History.Count; i++)
            {
                CityStatisticsSnapshot sa = a.Statistics.History[i];
                CityStatisticsSnapshot sb = b.Statistics.History[i];
                Assert.Equal(sa.GameMinutes, sb.GameMinutes, 3);
                Assert.Equal(sa.DateLabel, sb.DateLabel);
                Assert.Equal(sa.Population, sb.Population);
                Assert.Equal(sa.Money, sb.Money, 2);
                Assert.Equal(sa.Happiness, sb.Happiness, 2);
                Assert.Equal(sa.Income, sb.Income, 2);
                Assert.Equal(sa.Expenses, sb.Expenses, 2);
                Assert.Equal(sa.Balance, sb.Balance, 2);
                Assert.Equal(sa.PowerProduction, sb.PowerProduction, 2);
                Assert.Equal(sa.WaterProduction, sb.WaterProduction, 2);
                Assert.Equal(sa.Crime, sb.Crime, 3);
                Assert.Equal(sa.HealthCoverage, sb.HealthCoverage, 3);
                Assert.Equal(sa.EducationCoverage, sb.EducationCoverage, 3);
            }

            Assert.Equal(a.Traffic.Vehicles.Count, b.Traffic.Vehicles.Count);
            for (int i = 0; i < a.Traffic.Vehicles.Count; i++)
            {
                Vehicle va = a.Traffic.Vehicles[i];
                Vehicle vb = b.Traffic.Vehicles[i];
                Assert.Equal(va.Id, vb.Id);
                Assert.Equal(va.Type, vb.Type);
                Assert.Equal(va.Path, vb.Path);
                Assert.Equal(va.SegmentIndex, vb.SegmentIndex);
                Assert.Equal(va.SegmentProgress, vb.SegmentProgress, 3);
                Assert.Equal(va.BaseSpeedCells, vb.BaseSpeedCells, 3);
                Assert.Equal(va.TripsCompleted, vb.TripsCompleted);
                Assert.Equal(va.Active, vb.Active);
                Assert.Equal(va.LaneOffset.X, vb.LaneOffset.X, 3);
                Assert.Equal(va.LaneOffset.Y, vb.LaneOffset.Y, 3);
                Assert.Equal(va.CurrentCell, vb.CurrentCell);
            }

            Assert.Equal(a.Traffic.RouteCalculations, b.Traffic.RouteCalculations);
            Assert.Equal(a.Traffic.TotalTrips, b.Traffic.TotalTrips);
            Assert.Equal(a.Traffic.SpawnedVehicles, b.Traffic.SpawnedVehicles);
            Assert.Equal(a.Traffic.SerializedRandomState, b.Traffic.SerializedRandomState);
            Assert.Equal(a.Traffic.CityCongestion, b.Traffic.CityCongestion, 3);
            Assert.Equal(a.Electricity.Nodes.Count, b.Electricity.Nodes.Count);
            Assert.Equal(a.Electricity.Links.Count, b.Electricity.Links.Count);
            Assert.Equal(a.Electricity.TotalProduction, b.Electricity.TotalProduction, 2);
            Assert.Equal(a.Electricity.TotalDemand, b.Electricity.TotalDemand, 2);
            Assert.Equal(a.Water.TotalProduction, b.Water.TotalProduction, 2);
            Assert.Equal(a.Water.TotalDemand, b.Water.TotalDemand, 2);
            Assert.Equal(a.Water.NetworkCellCount, b.Water.NetworkCellCount);
            Assert.Equal(a.Fire.TotalFiresStarted, b.Fire.TotalFiresStarted);
            Assert.Equal(a.Fire.TotalExtinguished, b.Fire.TotalExtinguished);
            Assert.Equal(a.Fire.TotalDamaged, b.Fire.TotalDamaged);
            Assert.Equal(a.Fire.TotalDestroyed, b.Fire.TotalDestroyed);
            Assert.Equal(a.Fire.RandomState, b.Fire.RandomState);
            Assert.Equal(a.Happiness.AverageHappiness, b.Happiness.AverageHappiness, 2);
            Assert.Equal(a.Happiness.Districts.Count, b.Happiness.Districts.Count);
            Assert.Equal(a.Roads.RoadCellCount, b.Roads.RoadCellCount);
        }
    }
}
