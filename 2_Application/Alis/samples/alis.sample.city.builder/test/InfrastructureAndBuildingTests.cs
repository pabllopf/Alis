// --------------------------------------------------------------------------
//  File: InfrastructureAndBuildingTests.cs
//  Alis: METROPOLIS - CITY ARCHITECT - catalog, placement, utilities, traffic tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Linq;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.Sample.CityBuilder.Test
{
    /// <summary>Building catalog, placement, demolition, upgrades, power, water, traffic and transit tests.</summary>
    public class InfrastructureAndBuildingTests
    {
        /// <summary>
        /// Tests that building catalog should expose all requests with balanced values
        /// </summary>
        [Fact]
        public void BuildingCatalog_ShouldExposeAllRequestsWithBalancedValues()
        {
            Assert.Equal(45, BuildingDatabase.Count);
            Assert.Equal(5, BuildingDatabase.ByCategory(BuildingCategory.Residential).Count);
            Assert.Equal(6, BuildingDatabase.ByCategory(BuildingCategory.Commercial).Count);
            Assert.Equal(5, BuildingDatabase.ByCategory(BuildingCategory.Industrial).Count);
            Assert.True(BuildingDatabase.ByCategory(BuildingCategory.Services).Count >= 20);
            Assert.True(BuildingDatabase.ByCategory(BuildingCategory.Decoration).Count >= 5);

            void Check(string id, int cost, int residents = -1, int jobs = -1)
            {
                BuildingDefinition def = BuildingDatabase.Get(id);
                Assert.NotNull(def);
                Assert.Equal(cost, def.Cost);
                if (residents >= 0) Assert.Equal(residents, def.ResidentCapacity);
                if (jobs >= 0) Assert.Equal(jobs, def.JobCapacity);
                Assert.True(def.Width >= 1 && def.Height >= 1);
                Assert.True(def.Maintenance >= 0);
                Assert.True(def.InfluenceRadius >= 0);
                Assert.False(string.IsNullOrEmpty(def.Name));
                Assert.StartsWith("Buildings/", def.SpriteResource);
                Assert.EndsWith(".bmp", def.SpriteResource);
                Assert.False(string.IsNullOrWhiteSpace(def.Description));
            }

            Check("SMALL_HOUSE", 500, 4);
            Check("FAMILY_HOUSE", 1200, 8);
            Check("APARTMENT", 4000, 30);
            Check("LARGE_APARTMENT", 9000, 80);
            Check("SKYSCRAPER", 35000, 250);
            Check("SHOP", 1500, 0, 5);
            Check("SUPERMARKET", 5000, 0, 20);
            Check("RESTAURANT", 2500, 0, 10);
            Check("SHOPPING_CENTER", 20000, 0, 80);
            Check("OFFICE_BUILDING", 12000, 0, 50);
            Check("COMMERCIAL_TOWER", 30000, 0, 120);
            Check("SMALL_FACTORY", 4000, 0, 20);
            Check("FACTORY", 12000, 0, 60);
            Check("WAREHOUSE", 3500, 0, 10);
            Check("POWER_PLANT", 15000, 0, 25);
            Check("RECYCLING_PLANT", 10000, 0, 20);
            foreach (string id in new[]
                     {
                         "POLICE_STATION", "FIRE_STATION", "HOSPITAL", "CLINIC", "MEDICAL_CENTER", "SCHOOL",
                         "HIGH_SCHOOL", "UNIVERSITY", "PARK", "PLAYGROUND", "LARGE_PARK", "PLAZA",
                         "BOTANICAL_GARDEN", "SPORTS_CENTER", "BUS_STATION", "TRAIN_STATION", "WATER_TOWER",
                         "WATER_PUMP", "WATER_TREATMENT_PLANT", "POWER_SUBSTATION", "SOLAR_PLANT", "WIND_TURBINE",
                         "WATER_PIPE", "TREE", "BENCH", "LAMP", "FOUNTAIN", "GARDEN", "PATH"
                     })
            {
                BuildingDefinition def = BuildingDatabase.Get(id);
                Assert.NotNull(def);
            }

            BuildingDefinition coal = BuildingDatabase.Get("POWER_PLANT");
            Assert.True(coal.IsPowerGenerator);
            Assert.Equal(100, coal.PowerOutput);
            Assert.True(coal.PollutionAir > 0);
            BuildingDefinition solar = BuildingDatabase.Get("SOLAR_PLANT");
            Assert.True(solar.IsPowerGenerator && solar.PowerOutput > 0);
            BuildingDefinition wind = BuildingDatabase.Get("WIND_TURBINE");
            Assert.True(wind.IsPowerGenerator && wind.PowerOutput > 0);
            BuildingDefinition pump = BuildingDatabase.Get("WATER_PUMP");
            Assert.True(pump.IsWaterNode && pump.NeedsWaterSource && pump.WaterOutput > 0);
            Assert.True(BuildingDatabase.Get("WATER_TOWER").WaterStorage > 0);
            Assert.True(BuildingDatabase.Get("WATER_TREATMENT_PLANT").WaterTreatmentBonus > 0f);
            Assert.True(BuildingDatabase.Get("WATER_PIPE").IsWaterPipe);
            Assert.True(BuildingDatabase.Get("HOSPITAL").PatientCapacity > 0);
            Assert.True(BuildingDatabase.Get("SCHOOL").StudentCapacity > 0);
            Assert.True(BuildingDatabase.Get("UNIVERSITY").EducationLevel == 3);
            Assert.False(BuildingDatabase.Get("PARK").RequiresPower);
            Assert.NotNull(BuildingDatabase.Get("SMALL_FACTORY").GoodsProduction > 0 ? coal : null);
            Assert.Null(BuildingDatabase.Get("UNKNOWN"));
            Assert.Null(BuildingDatabase.Get(null));

            // Upgrade formulas scale and protect max level.
            BuildingDefinition small = BuildingDatabase.Get("SMALL_HOUSE");
            Assert.True(BuildingDefinition.LevelMultiplier(2) > 1.4f);
            Assert.True(small.GetUpgradeCost(1) > 0);
            Assert.True(small.GetUpgradeHours(1) > 0f);
            Assert.True(small.GetInvestedValue(2) > small.Cost);

            // Extensible catalogue.
            BuildingDefinition custom = new BuildingDefinition
            {
                Id = "TEST_PAVILION", Name = "Test Pavilion", Category = BuildingCategory.Decoration,
                Cost = 123, Width = 1, Height = 1, Maintenance = 1,
                RequiresPower = false, RequiresWater = false, RequiresRoad = false
            };
            BuildingDatabase.Register(custom, true);
            Assert.Same(custom, BuildingDatabase.Get("TEST_PAVILION"));
            Assert.Equal("Buildings/test_pavilion.bmp", custom.SpriteResource);
            Assert.Throws<InvalidOperationException>(() => BuildingDatabase.Register(custom));
            BuildingDatabase.ResetDefaults();
        }

        /// <summary>
        /// Tests that placement should validate terrain zone occupation money connections demolish and upgrade
        /// </summary>
        [Fact]
        public void Placement_ShouldValidateTerrainZoneOccupationMoneyConnectionsDemolishAndUpgrade()
        {
            CityGame game = CityTestSupport.NewGame();
            CityTestSupport.ClearLand(game, 4, 4, 24, 24);
            // Unknown, out of bounds, water and unzoned residential are rejected.
            Assert.False(game.TryPlaceBuildingAt("MISSING", 10, 10).Success);
            Assert.False(game.TryPlaceBuildingAt("SMALL_HOUSE", -1, 10).Success);
            Assert.False(game.TryPlaceBuildingAt("SMALL_HOUSE", 39, 10).Success);
            game.Map.SetTerrain(6, 6, TerrainType.Water);
            PlacementCheck waterCheck = game.Placement.Check(game, "SMALL_HOUSE", 6, 6);
            Assert.Equal(PlacementStatus.Invalid, waterCheck.Status);
            Assert.Contains("water", waterCheck.Reason);
            PlacementCheck unzoned = game.Placement.Check(game, "SMALL_HOUSE", 10, 10);
            Assert.Equal(PlacementStatus.Invalid, unzoned.Status);
            Assert.Contains("Residential", unzoned.Reason);

            // Zone and check: valid footprint but no connections produces yellow status, placement still works.
            CityTestSupport.ZoneCells(game, ZoneType.Residential, 10, 10, 2, 2);
            PlacementCheck yellow = game.Placement.Check(game, "SMALL_HOUSE", 10, 10);
            Assert.Equal(PlacementStatus.ValidNoConnections, yellow.Status);
            Assert.False(yellow.HasRoadAccess);
            Assert.False(yellow.HasPower);
            Assert.False(yellow.HasWater);
            Assert.Contains("road", yellow.Reason.ToLowerInvariant());
            float moneyBefore = game.Economy.Money;
            PlacementResult placed = game.TryPlaceBuildingAt("SMALL_HOUSE", 10, 10);
            Assert.True(placed.Success);
            Assert.Equal(moneyBefore - 500f, game.Economy.Money, 2);
            Building house = placed.Building;
            Assert.NotNull(house);
            Assert.Equal(1, house.Level);
            Assert.Equal(500, house.Definition.Cost);
            Assert.True(game.Map.GetCell(10, 10).Occupied);
            Assert.Equal(house.Id, game.Map.GetCell(10, 10).BuildingId);
            Assert.True(game.Map.GetCell(11, 11).Occupied);
            Assert.Equal(125f, game.Map.GetCell(10, 10).BuildCost, 2);
            Assert.Same(house, game.Buildings.Get(house.Id));
            Assert.Same(house, game.Buildings.GetAt(11, 11));
            Assert.False(house.HasRoadAccess);
            Assert.True(house.IsOperational);
            Assert.True(house.Efficiency < 0.5f);

            // Occupied footprint rejects overlap.
            PlacementCheck overlap = game.Placement.Check(game, "SMALL_HOUSE", 10, 10);
            Assert.Equal(PlacementStatus.Invalid, overlap.Status);
            Assert.Contains("occupied", overlap.Reason.ToLowerInvariant());

            // Insufficient money does not place and does not occupy cells.
            game.Economy.SetMoney(10f);
            CityTestSupport.ZoneCells(game, ZoneType.Residential, 14, 10, 2, 2);
            PlacementCheck broke = game.Placement.Check(game, "SMALL_HOUSE", 14, 10);
            Assert.Equal(PlacementStatus.Invalid, broke.Status);
            Assert.Contains("money", broke.Reason.ToLowerInvariant());
            Assert.False(game.TryPlaceBuildingAt("SMALL_HOUSE", 14, 10).Success);
            Assert.False(game.Map.GetCell(14, 10).Occupied);
            game.Economy.SetMoney(100000f);

            // Full standard infrastructure makes a nearby zoned house fully valid (green).
            CityTestSupport.Layout layout = CityTestSupport.BuildStandardUtilities(game);
            int cx = layout.CenterX;
            int cy = layout.CenterY;
            CityTestSupport.ZoneCells(game, ZoneType.Residential, cx - 4, cy - 2, 2, 2);
            PlacementCheck green = game.Placement.Check(game, "SMALL_HOUSE", cx - 4, cy - 2);
            Assert.Equal(PlacementStatus.Valid, green.Status);
            Assert.True(green.HasRoadAccess && green.HasPower && green.HasWater);
            Building poweredHouse = CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", cx - 4);
            game.Simulation.ForceUpdateAll();
            Assert.True(poweredHouse.HasRoadAccess);
            Assert.Equal(PowerState.Powered, poweredHouse.PowerState);
            Assert.Equal(WaterState.Connected, poweredHouse.WaterState);
            Assert.True(poweredHouse.Efficiency > 0.85f);

            // Select, upgrade, disable, repair and demolish.
            game.ClearSelection();
            Assert.True(game.SelectBuildingAt(cx - 4, cy - 2));
            Assert.Same(poweredHouse, game.SelectedBuilding);
            int upgradeCost = poweredHouse.UpgradeCost;
            float beforeUpgrade = game.Economy.Money;
            PlacementResult upgrade = game.TryUpgradeSelected();
            Assert.True(upgrade.Success);
            Assert.Equal(beforeUpgrade - upgradeCost, game.Economy.Money, 2);
            Assert.True(poweredHouse.IsUpgrading);
            Assert.False(game.TryUpgradeSelected().Success); // already upgrading
            float capacityBefore = poweredHouse.ResidentCapacity;
            game.Simulation.AdvanceGameMinutes(120); // upgrade takes 1.5h
            game.Simulation.ForceUpdateAll();
            Assert.False(poweredHouse.IsUpgrading);
            Assert.Equal(2, poweredHouse.Level);
            Assert.True(poweredHouse.ResidentCapacity > capacityBefore);
            Assert.True(poweredHouse.UpgradeCost > upgradeCost);
            // Level 3 upgrade and max-level protection.
            Assert.True(game.TryUpgradeSelected().Success);
            game.Simulation.AdvanceGameMinutes(240);
            game.Simulation.ForceUpdateAll();
            Assert.Equal(3, poweredHouse.Level);
            Assert.Equal(0, poweredHouse.UpgradeCost);
            Assert.False(game.TryUpgradeSelected().Success);

            // Toggle disabled state makes building inactive; re-enable restores.
            Assert.True(game.ToggleSelectedEnabled());
            Assert.False(poweredHouse.Enabled);
            game.Simulation.ForceUpdateAll();
            Assert.False(poweredHouse.IsOperational);
            Assert.Equal(PowerState.Inactive, poweredHouse.PowerState);
            Assert.Equal(0f, poweredHouse.ResidentCapacity, 2);
            Assert.True(game.ToggleSelectedEnabled());
            game.Simulation.ForceUpdateAll();
            Assert.True(poweredHouse.Enabled);
            Assert.True(poweredHouse.IsOperational);

            // Damaged state repair and invalid upgrade; burning blocks upgrade.
            poweredHouse.State = BuildingState.Damaged;
            Assert.False(game.TryUpgradeSelected().Success);
            Assert.True(game.TryRepairSelected());
            Assert.Equal(BuildingState.Normal, poweredHouse.State);
            poweredHouse.State = BuildingState.Burning;
            Assert.False(game.TryUpgradeSelected().Success);
            poweredHouse.State = BuildingState.Normal;

            // Demolish refunds half invested value and frees cells.
            int refund = poweredHouse.RefundValue;
            float beforeDemolish = game.Economy.Money;
            PlacementResult demolish = game.TryDemolishSelected();
            Assert.True(demolish.Success);
            Assert.Equal(refund, demolish.Refund);
            Assert.Equal(beforeDemolish + refund, game.Economy.Money, 2);
            Assert.Null(game.Buildings.Get(poweredHouse.Id));
            Assert.Null(game.SelectedBuilding);
            Assert.False(game.Map.GetCell(cx - 4, cy - 2).Occupied);
            Assert.Equal(0, game.Map.GetCell(cx - 4, cy - 2).BuildingId);
            // Removed road via DemolishAt and empty demolition failure.
            Assert.True(game.DemolishAt(layout.CenterX + 12, cy).Success);
            Assert.False(game.DemolishAt(5, 5).Success);
        }

        /// <summary>
        /// Tests that electricity should generate connect overload blackout and handle solar weather
        /// </summary>
        [Fact]
        public void Electricity_ShouldGenerateConnectOverloadBlackoutAndHandleSolarWeather()
        {
            CityGame game = CityTestSupport.NewGame();
            CityTestSupport.Layout layout = CityTestSupport.BuildStandardUtilities(game);
            int cx = layout.CenterX;
            int cy = layout.CenterY;
            Assert.NotNull(layout.PowerPlant);
            Assert.True(layout.PowerPlant.IsOperational);
            Assert.Equal(PowerState.Powered, layout.PowerPlant.PowerState);
            Assert.True(game.Electricity.TotalProduction >= 99f, "Coal plant should produce 100 MW; got " + game.Electricity.TotalProduction);
            Assert.True(game.Electricity.Nodes.Count >= 2);
            Assert.True(game.Electricity.Links.Count >= 1);
            Assert.True(game.Electricity.CanServiceFootprint(cx - 4, cy - 2, 2, 2));
            Building nearHouse = CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", cx - 4);
            game.Simulation.ForceUpdateAll();
            Assert.Equal(PowerState.Powered, nearHouse.PowerState);
            Assert.True(nearHouse.PowerSupplyRatio > 0.99f);
            Assert.True(game.Electricity.PoweredBuildingCount >= 1);

            // Building beyond service range is unpowered; extending with a linked substation powers it.
            Building farHouse = CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", cx + 9);
            game.Simulation.ForceUpdateAll();
            Assert.True(farHouse.HasRoadAccess);
            Assert.Equal(PowerState.Unpowered, farHouse.PowerState);
            Assert.True(farHouse.Efficiency < nearHouse.Efficiency);
            int linksBefore = game.Electricity.Links.Count;
            PlacementResult extraSub = game.TryPlaceBuildingAt("POWER_SUBSTATION", cx + 7, cy - 2);
            Assert.True(extraSub.Success, extraSub.Reason);
            game.Simulation.ForceUpdateAll();
            Assert.Equal(PowerState.Powered, extraSub.Building.PowerState);
            Assert.Equal(PowerState.Powered, farHouse.PowerState);
            Assert.True(game.Electricity.Links.Count > linksBefore);

            // Solar plant output depends on daylight and weather.
            PlacementResult solarPlacement = game.TryPlaceBuildingAt("SOLAR_PLANT", cx - 2, cy + 1);
            Assert.True(solarPlacement.Success, solarPlacement.Reason);
            Building solarBuilding = solarPlacement.Building;
            game.Time.SetDateTime(1, 1, 1, 12, 0);
            game.Weather.SetWeather(WeatherType.Sunny, 120f);
            game.Simulation.ForceUpdateAll();
            float noonProduction = game.Electricity.TotalProduction;
            Assert.True(noonProduction >= 144f, "Coal + solar noon production expected >=144, got " + noonProduction);
            game.Time.SetDateTime(1, 1, 1, 0, 0);
            game.Weather.SetWeather(WeatherType.Storm, 120f);
            game.Simulation.ForceUpdateAll();
            Assert.True(game.Electricity.TotalProduction < noonProduction - 35f);

            // Overload: add high-demand consumers directly in range and verify overloaded states.
            game.Time.SetDateTime(1, 1, 1, 12, 0);
            game.Weather.SetWeather(WeatherType.Sunny, 120f);
            for (int k = 0; k < 8; k++)
            {
                Building overload = game.Buildings.Add(BuildingDatabase.Get("LARGE_APARTMENT"), cx - 12 + (k % 4) * 5,
                    cy - 10 + (k / 4) * 5);
                overload.Efficiency = 1f;
            }

            game.Simulation.ForceUpdateAll();
            Assert.True(game.Electricity.TotalDemand > game.Electricity.TotalProduction,
                "Demand " + game.Electricity.TotalDemand + " should exceed production " + game.Electricity.TotalProduction);
            Assert.True(game.Electricity.IsOverloaded);
            bool anyOverloaded = game.Buildings.Buildings.Any(b => b.PowerState == PowerState.Overloaded);
            Assert.True(anyOverloaded);
            Assert.True(game.Electricity.TotalConsumption < game.Electricity.TotalDemand);

            // Blackout event drops generation to zero and unpowered buildings report it.
            game.Events.TriggerEvent(game, CityEventKind.Blackout);
            game.Simulation.ForceUpdateAll();
            Assert.Equal(0f, game.Electricity.TotalProduction, 2);
            Assert.Equal(PowerState.Unpowered, nearHouse.PowerState);
            Assert.False(game.Electricity.CanServiceFootprint(cx - 4, cy - 2, 2, 2));

            // Remove the event via time so power returns; disabling the plant also disconnects.
            game.Simulation.AdvanceGameMinutes(120);
            game.Simulation.ForceUpdateAll();
            Assert.True(game.Electricity.TotalProduction > 0f);
            layout.PowerPlant.Enabled = false;
            solarBuilding.Enabled = false;
            game.Simulation.ForceUpdateAll();
            Assert.Equal(PowerState.Unpowered, nearHouse.PowerState);
            Assert.Equal(0f, game.Electricity.TotalProduction, 2);
        }

        /// <summary>
        /// Tests that water should pump distribute via pipes handle disconnected low supply no water tower and treatment
        /// </summary>
        [Fact]
        public void Water_ShouldPumpDistributeViaPipesHandleDisconnectedLowSupplyNoWaterTowerAndTreatment()
        {
            CityGame game = CityTestSupport.NewGame();
            CityTestSupport.Layout layout = CityTestSupport.BuildStandardUtilities(game);
            int cx = layout.CenterX;
            int cy = layout.CenterY;
            Assert.NotNull(layout.WaterPump);
            Assert.True(layout.WaterPump.IsOperational);
            Assert.True(game.Water.TotalProduction > 45f, "Pump output expected near 60, got " + game.Water.TotalProduction);
            Assert.True(game.Water.NetworkCellCount >= 10);
            Assert.True(game.Water.Links.Count > 0);
            Assert.True(game.Water.CanServiceFootprint(cx - 4, cy - 2, 2, 2));
            Building house = CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", cx - 4);
            game.Simulation.ForceUpdateAll();
            Assert.Equal(WaterState.Connected, house.WaterState);
            Assert.True(house.WaterSupplyRatio > 0.99f);
            Assert.True(game.Water.ConnectedBuildingCount >= 1);

            // Remote building without pipes is disconnected.
            CityTestSupport.ClearLand(game, 2, 2, 5, 5);
            CityTestSupport.ZoneCells(game, ZoneType.Residential, 2, 2, 2, 2);
            Assert.True(game.TryPlaceBuildingAt("SMALL_HOUSE", 2, 2).Success);
            game.Simulation.ForceUpdateAll();
            Building remote = game.Buildings.GetAt(2, 2);
            Assert.NotNull(remote);
            Assert.Same(remote, game.Buildings.GetAt(2, 2));
            Assert.Equal(WaterState.Disconnected, remote.WaterState);
            Assert.False(game.Water.CanServiceFootprint(2, 2, 2, 2));

            // East house is served when pipes reach it; removing the eastern pipe run disconnects it.
            Building eastHouse = CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", cx + 9);
            game.Simulation.ForceUpdateAll();
            Assert.Equal(WaterState.Connected, eastHouse.WaterState);
            for (int x = cx + 10; x >= cx + 6; x--)
            {
                Assert.True(game.DemolishAt(x, cy - 5).Success);
            }

            game.Simulation.ForceUpdateAll();
            Assert.Equal(WaterState.Disconnected, eastHouse.WaterState);
            Assert.True(game.Water.DisconnectedBuildingCount >= 1);

            // Low supply when connected demand exceeds pump output.
            Building bigA = game.Buildings.Add(BuildingDatabase.Get("LARGE_APARTMENT"), cx + 3, cy - 4);
            Building bigB = game.Buildings.Add(BuildingDatabase.Get("LARGE_APARTMENT"), cx + 7, cy - 4);
            bigA.Level = 3;
            bigB.Level = 3;
            game.Simulation.ForceUpdateAll();
            Assert.True(game.Water.TotalDemand > game.Water.TotalProduction,
                "Demand " + game.Water.TotalDemand + " should exceed " + game.Water.TotalProduction);
            Assert.True(game.Water.IsLowSupply);
            bool lowSupply = game.Buildings.Buildings.Any(b => b.WaterState == WaterState.LowSupply);
            Assert.True(lowSupply || house.WaterState == WaterState.LowSupply);

            // Disabling pump removes supply and reports NO_WATER for connected pipe network.
            layout.WaterPump.Enabled = false;
            game.Simulation.ForceUpdateAll();
            Assert.True(game.Water.TotalProduction <= 0.001f);
            Assert.True(house.WaterState == WaterState.NoWater || house.WaterState == WaterState.Disconnected);

            // New clean city for tower storage and treatment bonus.
            CityGame game2 = CityTestSupport.NewGame();
            CityTestSupport.Layout layout2 = CityTestSupport.BuildStandardUtilities(game2);
            int cx2 = layout2.CenterX;
            int cy2 = layout2.CenterY;
            PlacementResult towerPlacement = game2.TryPlaceBuildingAt("WATER_TOWER", cx2 + 2, cy2 - 7);
            Assert.True(towerPlacement.Success, towerPlacement.Reason);
            game2.Simulation.ForceUpdateAll();
            Assert.True(game2.Water.TotalStorageCapacity > 0f, "Tower should add storage capacity");
            float productionBeforeTreatment = game2.Water.TotalProduction;
            PlacementResult treatment = game2.TryPlaceBuildingAt("WATER_TREATMENT_PLANT", cx2 + 4, cy2 - 9);
            Assert.True(treatment.Success, treatment.Reason);
            game2.Simulation.ForceUpdateAll();
            Assert.True(game2.Water.TotalProduction > productionBeforeTreatment,
                "Treatment bonus should raise production from " + productionBeforeTreatment + " to " + game2.Water.TotalProduction);
            game2.Simulation.AdvanceGameMinutes(60);
            Assert.True(game2.Water.StoredWater > 0f);
        }

        /// <summary>
        /// Tests that traffic should route vehicles slow in congestion and public transport should spawn buses
        /// </summary>
        [Fact]
        public void Traffic_ShouldRouteVehiclesSlowInCongestionAndPublicTransportShouldSpawnBuses()
        {
            CityGame game = CityTestSupport.NewGame();
            CityTestSupport.ClearLand(game, 2, 2, 30, 20);
            Assert.True(CityTestSupport.BuildRoadLine(game, RoadType.SmallRoad, 6, 10, 14, true) == 14);
            Assert.True(game.TryBuildRoad(RoadType.SmallRoad, 10, 7).Success);
            Assert.True(game.TryBuildRoad(RoadType.SmallRoad, 10, 8).Success);
            Assert.True(game.TryBuildRoad(RoadType.SmallRoad, 10, 9).Success);
            Assert.True(game.TryBuildRoad(RoadType.SmallRoad, 10, 11).Success);
            Assert.True(game.TryBuildRoad(RoadType.SmallRoad, 10, 12).Success);
            Assert.True(game.TryBuildRoad(RoadType.SmallRoad, 10, 13).Success);

            Vehicle car = game.Traffic.SpawnVehicle(game, VehicleType.Car, 10, 7, 10, 13);
            Assert.NotNull(car);
            Assert.True(car.Path.Count >= 7);
            Assert.True(game.Traffic.RouteCalculations >= 1);
            Assert.Equal(1, game.Traffic.ActiveVehicleCount);
            Assert.Equal(1, game.Traffic.CarCount);
            for (int i = 0; i < car.Path.Count; i++)
            {
                Assert.True(game.Roads.IsRoad(car.Path[i].X, car.Path[i].Y));
                if (i + 1 < car.Path.Count)
                {
                    Assert.Equal(1, IsoMath.Manhattan(car.Path[i].X, car.Path[i].Y, car.Path[i + 1].X,
                        car.Path[i + 1].Y));
                }
            }

            Vector2F startPos = car.Position;
            game.Traffic.UpdateContinuous(game, 0.4f);
            Assert.True(car.Position.X != startPos.X || car.Position.Y != startPos.Y || car.SegmentIndex > 0);
            // Finish the trip; vehicle is removed and trips count increments.
            game.Traffic.UpdateContinuous(game, 10f);
            Assert.Equal(0, game.Traffic.ActiveVehicleCount);
            Assert.True(game.Traffic.TotalTrips >= 1);

            // Spawn all vehicle types including an emergency dispatch toward a building.
            Vehicle bus = game.Traffic.SpawnVehicle(game, VehicleType.Bus, 10, 7, 18, 10);
            Vehicle truck = game.Traffic.SpawnVehicle(game, VehicleType.Truck, 6, 10, 18, 10);
            Assert.NotNull(bus);
            Assert.NotNull(truck);
            Assert.True(game.Traffic.BusCount >= 1 && game.Traffic.TruckCount >= 1);
            // Emergency dispatch needs a building near road.
            CityTestSupport.ZoneCells(game, ZoneType.Residential, 13, 8, 2, 2);
            PlacementResult placed = game.TryPlaceBuildingAt("SMALL_HOUSE", 13, 8);
            Assert.True(placed.Success);
            Vehicle emergency = game.Traffic.DispatchEmergency(game, 13, 8, 2, 2);
            Assert.NotNull(emergency);
            Assert.Equal(VehicleType.Emergency, emergency.Type);
            Assert.True(game.Traffic.EmergencyCount >= 1);

            // Congestion: many vehicles planned on same road cells slow down compared with empty road.
            CityGame trafficGame = CityTestSupport.NewGame();
            CityTestSupport.ClearLand(trafficGame, 2, 2, 30, 20);
            CityTestSupport.BuildRoadLine(trafficGame, RoadType.MainRoad, 6, 10, 14, true);
            CityTestSupport.BuildRoadLine(trafficGame, RoadType.MainRoad, 6, 4, 13, true);
            trafficGame.TryBuildRoad(RoadType.MainRoad, 6, 5);
            trafficGame.TryBuildRoad(RoadType.MainRoad, 6, 6);
            trafficGame.TryBuildRoad(RoadType.MainRoad, 6, 7);
            trafficGame.TryBuildRoad(RoadType.MainRoad, 6, 8);
            trafficGame.TryBuildRoad(RoadType.MainRoad, 6, 9);
            Vehicle freeCar = trafficGame.Traffic.SpawnVehicle(trafficGame, VehicleType.Car, 6, 4, 18, 4);
            Assert.NotNull(freeCar);
            Vehicle jammedCar = trafficGame.Traffic.SpawnVehicle(trafficGame, VehicleType.Car, 7, 10, 18, 10);
            Assert.NotNull(jammedCar);
            for (int i = 0; i < 9; i++)
            {
                Assert.NotNull(trafficGame.Traffic.SpawnVehicle(trafficGame, VehicleType.Car, 7, 10, 18, 10));
            }

            trafficGame.Traffic.RecalculateCongestion(trafficGame.Map);
            Assert.True(trafficGame.Traffic.CityCongestion > 0.3f,
                "Expected significant congestion, got " + trafficGame.Traffic.CityCongestion);
            Assert.True(trafficGame.Traffic.GetCellLoad(10, 10) >= 10);
            Assert.True(trafficGame.Traffic.GetCongestionLevelAt(10, 10) == TrafficLevel.Jammed ||
                        trafficGame.Traffic.GetCongestionLevelAt(10, 10) == TrafficLevel.High);
            Assert.True(TrafficSystem.SpeedFactorForLevel(TrafficLevel.Jammed) <
                        TrafficSystem.SpeedFactorForLevel(TrafficLevel.Low));
            trafficGame.Traffic.UpdateContinuous(trafficGame, 0.1f);
            Vehicle isolated = trafficGame.Traffic.Vehicles.First(v => v.Type == VehicleType.Car &&
                v.CurrentCell.Y == 4);
            Vehicle jammed = trafficGame.Traffic.Vehicles.First(v => v.Type == VehicleType.Car &&
                v.CurrentCell.Y == 10);
            Assert.True(isolated.CurrentSpeedCells > jammed.CurrentSpeedCells);
            Assert.True(TrafficSystem.SpeedFactorForLevel(TrafficLevel.High) <
                        TrafficSystem.SpeedFactorForLevel(TrafficLevel.Medium));
            // Reaching bad endpoints/path does not create broken vehicles.
            Assert.Null(trafficGame.Traffic.SpawnVehicle(trafficGame, VehicleType.Car, 6, 4, 12, 15));

            // Public transport coverage and bus spawning.
            CityGame transit = CityTestSupport.NewGame();
            CityTestSupport.ClearLand(transit, 2, 2, 30, 20);
            CityTestSupport.BuildRoadLine(transit, RoadType.SmallRoad, 5, 10, 18, true);
            CityTestSupport.ZoneCells(transit, ZoneType.Residential, 12, 8, 2, 2);
            Building busStation = CityTestSupport.PlaceNorth(transit, new CityTestSupport.Layout
            {
                CenterX = 14, CenterY = 10
            }, "BUS_STATION", 12);
            // BUS_STATION is 3x3; place it explicitly if helper offset is wrong.
            if (busStation == null)
            {
                busStation = transit.Buildings.Buildings.FirstOrDefault(b => b.DefinitionId == "BUS_STATION");
            }

            Assert.NotNull(busStation);
            transit.Simulation.ForceUpdateAll();
            Assert.True(transit.PublicTransport.HasActiveBusStation);
            Assert.True(transit.PublicTransport.CityCoverage > 0f);
            Assert.True(transit.PublicTransport.GetCoverageAt(transit.Map, 14, 10) > 0f);
            transit.Traffic.UpdateInterval(transit);
            Assert.True(transit.Traffic.BusCount >= 1);
        }
    }

}
