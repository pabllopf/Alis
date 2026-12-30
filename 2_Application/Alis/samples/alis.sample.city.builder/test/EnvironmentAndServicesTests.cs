// --------------------------------------------------------------------------
//  File: EnvironmentAndServicesTests.cs
//  Alis: METROPOLIS - CITY ARCHITECT - day/night, lighting, pollution, services and happiness tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Linq;
using Xunit;

namespace Alis.Sample.CityBuilder.Test
{
    /// <summary>Environment, service coverage and district happiness tests.</summary>
    public class EnvironmentAndServicesTests
    {
        /// <summary>
        /// Tests that day night and lighting should compute phases ambient light windows and lamps
        /// </summary>
        [Fact]
        public void DayNightAndLighting_ShouldComputePhasesAmbientLightWindowsAndLamps()
        {
            DayNightCycle cycle = new DayNightCycle();
            cycle.Update(12f);
            Assert.Equal(1f, cycle.Daylight, 3);
            Assert.Equal(0f, cycle.Darkness, 3);
            Assert.False(cycle.IsNight);
            Assert.Equal("Day", cycle.PhaseName);
            cycle.Update(0f);
            Assert.Equal(0f, cycle.Daylight, 3);
            Assert.True(cycle.IsNight);
            Assert.Equal("Night", cycle.PhaseName);
            cycle.Update(6.5f);
            Assert.InRange(cycle.Daylight, 0.45f, 0.55f);
            Assert.Equal("Dawn", cycle.PhaseName);
            cycle.Update(19.5f);
            Assert.InRange(cycle.Daylight, 0.45f, 0.55f);
            Assert.Equal("Dusk", cycle.PhaseName);
            cycle.Update(-1f);
            Assert.Equal(0f, cycle.Daylight, 3);
            Assert.Equal(cycle.Daylight, DayNightCycle.ComputeDaylight(23f), 3);
            cycle.Update(9f);
            Assert.Equal(1f, DayNightCycle.ComputeDaylight(9f), 3);
            cycle.Update(null);

            CityGame game = CityTestSupport.NewGame();
            CityTestSupport.Layout layout = CityTestSupport.BuildStandardUtilities(game);
            game.Economy.SetMoney(500000f);
            CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", layout.CenterX - 4);
            Assert.True(game.TryPlaceBuildingAt("LAMP", layout.CenterX, layout.CenterY - 2).Success);
            game.Simulation.ForceUpdateAll();
            LightingSystem lighting = game.Lighting;
            Assert.False(lighting.IsNight);
            Assert.Equal(0, lighting.LitLampCount);
            Assert.Equal(0, lighting.LitWindowCount);
            Assert.Equal(0f, lighting.AmbientAlpha, 3);

            game.Time.SetDateTime(1, 1, 1, 22, 0);
            lighting.Update(game);
            Assert.True(lighting.IsNight);
            Assert.True(lighting.AmbientAlpha > 0.3f);
            Assert.Equal(1, lighting.LitLampCount);
            Assert.True(lighting.LitWindowCount >= 1);
            Building lamp = game.Buildings.FindFirstOperational("LAMP");
            Building house = game.Buildings.FindFirstOperational("SMALL_HOUSE");
            Assert.NotNull(lamp);
            Assert.NotNull(house);
            Assert.True(lighting.IsLampLit(lamp));
            Assert.True(lighting.IsWindowLit(house));
            Assert.Equal(1f, lighting.GetLightIntensity(lamp), 3);
            Assert.True(lighting.GetLightIntensity(house) > 0f);
            Assert.False(lighting.IsLampLit(null));
            Assert.False(lighting.IsWindowLit(null));

            float clearAmbient = lighting.AmbientAlpha;
            game.Weather.SetWeather(WeatherType.Foggy, 120f);
            lighting.Update(game);
            Assert.True(lighting.AmbientAlpha > clearAmbient);
            lamp.Enabled = false;
            lighting.Update(game);
            Assert.Equal(0, lighting.LitLampCount);
            Assert.False(lighting.IsLampLit(lamp));
            lighting.Update(null);

            game.Time.SetDateTime(1, 1, 1, 12, 0);
            game.Weather.SetWeather(WeatherType.Sunny, 120f);
            lighting.Update(game);
            Assert.False(lighting.IsNight);
            Assert.Equal(0, lighting.LitWindowCount);
            Assert.Equal(0, lighting.LitLampCount);
        }

        /// <summary>
        /// Tests that pollution should emit diffuse absorb rain wash pollute water and expose heatmap
        /// </summary>
        [Fact]
        public void Pollution_ShouldEmitDiffuseAbsorbRainWashPolluteWaterAndExposeHeatmap()
        {
            CityGame baseGame = CityTestSupport.NewGame();
            CityTestSupport.ClearLand(baseGame, 5, 5, 30, 30);
            Building factory = baseGame.Buildings.Add(BuildingDatabase.Get("FACTORY"), 18, 18);
            Assert.NotNull(factory);
            PollutionSystem pollution = baseGame.Pollution;
            for (int i = 0; i < 8; i++)
            {
                pollution.Update(baseGame, 30f);
            }

            Assert.True(pollution.AverageAir > 0f);
            Assert.True(pollution.AverageNoise > 0f);
            Assert.True(pollution.MaxAir > 0f);
            Assert.True(pollution.MaxNoise > 0f);
            Assert.True(pollution.GetAir(18, 18) > pollution.GetAir(24, 24));
            Assert.True(pollution.GetAir(22, 20) > 0f, "Pollution should diffuse beyond the factory footprint");
            Assert.True(pollution.GetCombined(18, 18) > 0f);
            Assert.True(pollution.GetAverageAround(18, 18, 3) > 0f);
            Assert.Equal(0f, pollution.GetCombined(1, 1), 3);
            float maxBeforeThreshold = pollution.CriticalThreshold;
            pollution.CriticalThreshold = 20f;
            pollution.Update(baseGame, 30f);
            Assert.True(pollution.CriticalCellCount > 0);
            pollution.CriticalThreshold = maxBeforeThreshold;

            // Green spaces absorb air and noise pollution.
            CityGame parkGame = CityTestSupport.NewGame();
            CityTestSupport.ClearLand(parkGame, 5, 5, 30, 30);
            parkGame.Buildings.Add(BuildingDatabase.Get("FACTORY"), 18, 18);
            Building garden = parkGame.Buildings.Add(BuildingDatabase.Get("BOTANICAL_GARDEN"), 23, 18);
            Assert.NotNull(garden);
            for (int i = 0; i < 8; i++)
            {
                parkGame.Pollution.Update(parkGame, 30f);
            }

            Assert.True(parkGame.Pollution.AverageAir < pollution.AverageAir);
            Assert.True(parkGame.Pollution.GetAir(24, 19) < pollution.GetAir(24, 19));

            // Rain wash reduces airborne pollution compared with sunny weather.
            CityGame sunny = CityTestSupport.NewGame();
            CityTestSupport.ClearLand(sunny, 5, 5, 30, 30);
            sunny.Weather.SetWeather(WeatherType.Sunny, 240f);
            sunny.Buildings.Add(BuildingDatabase.Get("FACTORY"), 18, 18);
            sunny.Pollution.Update(sunny, 30f);
            CityGame rainy = CityTestSupport.NewGame();
            CityTestSupport.ClearLand(rainy, 5, 5, 30, 30);
            rainy.Weather.SetWeather(WeatherType.Rainy, 240f);
            rainy.Buildings.Add(BuildingDatabase.Get("FACTORY"), 18, 18);
            rainy.Pollution.Update(rainy, 30f);
            Assert.True(rainy.Pollution.AverageAir < sunny.Pollution.AverageAir);
            Assert.True(rainy.Pollution.AverageNoise < sunny.Pollution.AverageNoise);

            // Water pollution enters the shoreline and spreads through a lake.
            CityGame waterGame = CityTestSupport.NewGame();
            CityTestSupport.ClearLand(waterGame, 5, 5, 30, 30);
            for (int y = 20; y <= 25; y++)
            {
                for (int x = 20; x <= 25; x++)
                {
                    waterGame.Map.SetTerrain(x, y, TerrainType.Water);
                }
            }

            waterGame.Buildings.Add(BuildingDatabase.Get("FACTORY"), 15, 20);
            for (int i = 0; i < 10; i++)
            {
                waterGame.Pollution.Update(waterGame, 30f);
            }

            Assert.True(waterGame.Pollution.MaxWater > 0f);
            Assert.True(waterGame.Pollution.GetWater(20, 22) > 0f);
            Assert.True(waterGame.Pollution.GetWater(25, 25) > 0f);
            Assert.Equal(0f, waterGame.Pollution.GetWater(2, 2), 3);

            // Road traffic contributes emissions at road cells.
            CityGame roadGame = CityTestSupport.NewGame();
            CityTestSupport.ClearLand(roadGame, 2, 2, 20, 20);
            CityTestSupport.BuildRoadLine(roadGame, RoadType.MainRoad, 5, 10, 12, true);
            roadGame.Traffic.SpawnVehicle(roadGame, VehicleType.Car, 5, 10, 16, 10);
            roadGame.Traffic.RecalculateCongestion(roadGame.Map);
            roadGame.Pollution.Update(roadGame, 30f);
            Assert.True(roadGame.Pollution.GetAir(10, 10) > 0f);
            Assert.True(roadGame.Pollution.GetNoise(10, 10) > 0f);

            // Smaller map resets pollution grids to new dimensions.
            CityGame small = CityTestSupport.NewGame(width: 16, height: 16);
            small.Pollution.Update(small, 30f);
            Assert.Equal(0f, small.Pollution.GetAir(40, 40), 3);
        }

        /// <summary>
        /// Tests that education should assign students measure saturation and coverage
        /// </summary>
        [Fact]
        public void Education_ShouldAssignStudentsMeasureSaturationAndCoverage()
        {
            CityGame game = CityTestSupport.NewGame();
            CityTestSupport.Layout layout = CityTestSupport.BuildStandardUtilities(game);
            game.Economy.SetMoney(500000f);
            Building houseA = CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", layout.CenterX - 4);
            Building houseB = CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", layout.CenterX - 2);
            Assert.True(game.TryPlaceBuildingAt("SCHOOL", layout.CenterX + 3, layout.CenterY - 3).Success);
            for (int i = 0; i < 400; i++)
            {
                game.Population.AddRestoredCitizen(i + 1, 10, houseA.Id, 0, 0f, 0.3f, 80f, 65f, 60f);
            }

            for (int i = 0; i < 200; i++)
            {
                game.Population.AddRestoredCitizen(1000 + i, 20, houseB.Id, 0, 0f, 0.5f, 80f, 65f, 60f);
            }

            houseA.Occupants = 400;
            houseB.Occupants = 200;
            game.Simulation.ForceUpdateAll();
            EducationSystem edu = game.Education;
            Assert.Equal(1, edu.ActiveSchoolCount);
            Assert.Equal(180, edu.TotalCapacity);
            Assert.Equal(400, game.Population.SchoolAgePopulation);
            Assert.Equal(200, game.Population.UniversityAgePopulation);
            Assert.Equal(500, edu.StudentDemand);
            Assert.Equal(180, edu.TotalStudents);
            Assert.True(edu.IsSaturated);
            Assert.True(edu.AverageEfficiency < 0.8f);
            Building school = game.Buildings.FindFirstOperational("SCHOOL");
            Assert.NotNull(school);
            Assert.Equal(180, school.Students);
            Assert.InRange(school.ServiceCoverage, 0.4f, 0.8f);
            Assert.True(edu.Coverage > 0f);
            Assert.True(edu.PrimaryCoverage > 0f);
            Assert.Equal(0f, edu.HighSchoolCoverage, 3);
            Assert.Equal(0f, edu.UniversityCoverage, 3);
            Assert.True(edu.GetCoverageAt(game.Map, houseA.CenterGridX, houseA.CenterGridY) > 0f);
            Assert.Equal(0f, edu.GetCoverageAt(game.Map, 1, 1), 3);
            Assert.Equal(0f, edu.GetCoverageAt(null, 0, 0), 3);

            // University adds higher education coverage.
            Assert.True(game.TryPlaceBuildingAt("UNIVERSITY", layout.CenterX + 7, layout.CenterY - 4).Success);
            game.Simulation.ForceUpdateAll();
            Assert.Equal(2, edu.ActiveSchoolCount);
            Assert.Equal(480, edu.TotalCapacity);
            Assert.True(edu.UniversityCoverage > 0f);
            Assert.True(edu.Coverage > 0.1f);
            Building university = game.Buildings.FindFirstOperational("UNIVERSITY");
            Assert.NotNull(university);
            Assert.Equal(300, university.Definition.StudentCapacity);
            Assert.True(university.Students > 0);

            CityGame empty = CityTestSupport.NewGame();
            empty.Simulation.ForceUpdateAll();
            Assert.Equal(0, empty.Education.ActiveSchoolCount);
            Assert.Equal(0f, empty.Education.Coverage, 3);
            Assert.Equal(0f, empty.Education.GetCoverageAt(empty.Map, 20, 20), 3);
        }

        /// <summary>
        /// Tests that healthcare should assign patients handle saturation and epidemic demand
        /// </summary>
        [Fact]
        public void Healthcare_ShouldAssignPatientsHandleSaturationAndEpidemicDemand()
        {
            CityGame game = CityTestSupport.NewGame();
            CityTestSupport.Layout layout = CityTestSupport.BuildStandardUtilities(game);
            game.Economy.SetMoney(500000f);
            Building house = CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", layout.CenterX - 2);
            Assert.True(game.TryPlaceBuildingAt("CLINIC", layout.CenterX + 3, layout.CenterY - 2).Success);
            for (int i = 0; i < 2500; i++)
            {
                game.Population.AddRestoredCitizen(i + 1, 30, house.Id, 0, 0f, 0.5f, 80f, 65f, 60f);
            }

            house.Occupants = 2500;
            game.Simulation.ForceUpdateAll();
            HealthcareSystem health = game.Healthcare;
            Assert.Equal(1, health.ActiveFacilityCount);
            Assert.Equal(80, health.TotalCapacity);
            Assert.Equal(113, health.PatientDemand);
            Assert.Equal(80, health.TotalPatients);
            Assert.True(health.IsSaturated);
            Assert.True(health.AverageEfficiency < 1f);
            Building clinic = game.Buildings.FindFirstOperational("CLINIC");
            Assert.NotNull(clinic);
            Assert.Equal(80, clinic.Patients);
            Assert.InRange(clinic.ServiceCoverage, 0.5f, 0.9f);
            Assert.True(health.Coverage > 0f);
            Assert.True(health.GetCoverageAt(game.Map, house.CenterGridX, house.CenterGridY) > 0f);
            Assert.Equal(0f, health.GetCoverageAt(game.Map, 1, 1), 3);
            Assert.Equal(0f, health.GetCoverageAt(null, 0, 0), 3);

            int normalDemand = health.PatientDemand;
            game.Events.TriggerEvent(game, CityEventKind.Epidemic, 1f, false);
            game.Simulation.ForceUpdateAll();
            Assert.True(health.PatientDemand > normalDemand * 2);
            Assert.True(health.IsSaturated);
            game.Simulation.AdvanceGameMinutes(200);
            game.Simulation.ForceUpdateAll();
            Assert.False(game.Events.IsActive(CityEventKind.Epidemic));

            CityGame hidden = CityTestSupport.NewGame();
            hidden.Simulation.ForceUpdateAll();
            Assert.Equal(0, hidden.Healthcare.ActiveFacilityCount);
            Assert.Equal(0f, hidden.Healthcare.Coverage, 3);
            Assert.Equal(0f, hidden.Healthcare.GetCoverageAt(hidden.Map, 20, 20), 3);
        }

        /// <summary>
        /// Tests that police should compute coverage reduce crime and stop when disabled
        /// </summary>
        [Fact]
        public void Police_ShouldComputeCoverageReduceCrimeAndStopWhenDisabled()
        {
            CityGame game = CityTestSupport.NewGame();
            CityTestSupport.Layout layout = CityTestSupport.BuildStandardUtilities(game);
            game.Economy.SetMoney(500000f);
            Building house = CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", layout.CenterX - 2);
            for (int i = 0; i < 50; i++)
            {
                game.Population.AddRestoredCitizen(i + 1, 30, house.Id, 0, 0f, 0.4f, 80f, 65f, 60f);
            }

            house.Occupants = 50;
            game.Simulation.ForceUpdateAll();
            PoliceSystem police = game.Police;
            Assert.Equal(0, police.ActiveStationCount);
            Assert.Equal(0f, police.Coverage, 3);
            Assert.Equal(0f, police.GetCoverageAt(game.Map, house.CenterGridX, house.CenterGridY), 3);
            float crimeWithout = police.CrimeRate;
            Assert.True(crimeWithout > 0f);

            Assert.True(game.TryPlaceBuildingAt("POLICE_STATION", layout.CenterX + 3, layout.CenterY - 3).Success);
            game.Simulation.ForceUpdateAll();
            Assert.Equal(1, police.ActiveStationCount);
            Assert.True(police.PatrolCapacity > 0);
            Assert.True(police.Coverage > 0f);
            Assert.True(police.GetCoverageAt(game.Map, house.CenterGridX, house.CenterGridY) > 0f);
            Assert.Equal(0f, police.GetCoverageAt(game.Map, 1, 1), 3);
            Assert.Equal(0f, police.GetCoverageAt(null, 0, 0), 3);
            Building station = game.Buildings.FindFirstOperational("POLICE_STATION");
            Assert.NotNull(station);
            Assert.True(station.SecurityCoverage > 0f);
            Assert.True(police.CrimeRate < crimeWithout, "Police coverage should lower crime rate");

            station.Enabled = false;
            game.Simulation.ForceUpdateAll();
            Assert.Equal(0, police.ActiveStationCount);
            Assert.Equal(0f, police.Coverage, 3);
            Assert.True(police.CrimeRate >= crimeWithout - 0.001f);
        }

        /// <summary>
        /// Tests that parks should track quality coverage and decorations
        /// </summary>
        [Fact]
        public void Parks_ShouldTrackQualityCoverageAndDecorations()
        {
            CityGame game = CityTestSupport.NewGame();
            CityTestSupport.Layout layout = CityTestSupport.BuildStandardUtilities(game);
            game.Economy.SetMoney(500000f);
            Building houseA = CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", layout.CenterX - 4);
            Building houseB = CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", layout.CenterX - 2);
            Assert.True(game.TryPlaceBuildingAt("PARK", layout.CenterX - 4, layout.CenterY + 1).Success);
            Assert.True(game.TryPlaceBuildingAt("LARGE_PARK", layout.CenterX + 7, layout.CenterY - 3).Success);
            Assert.True(game.TryPlaceBuildingAt("TREE", 8, 10).Success);
            Assert.True(game.TryPlaceBuildingAt("GARDEN", 8, 12).Success);
            for (int i = 0; i < 10; i++)
            {
                game.Population.AddRestoredCitizen(i + 1, 30, i < 5 ? houseA.Id : houseB.Id, 0, 0f, 0.4f, 80f, 65f, 60f);
            }

            houseA.Occupants = 5;
            houseB.Occupants = 5;
            game.Simulation.ForceUpdateAll();
            ParkSystem parks = game.Parks;
            Assert.Equal(4, parks.ActiveParkCount);
            Assert.Equal(2, parks.TreeAndGardenCount);
            Assert.True(parks.TotalQuality > 9f);
            Assert.True(parks.AverageQuality > 2f);
            Assert.True(parks.Coverage > 0f);
            Assert.True(parks.GetCoverageAt(game.Map, houseA.CenterGridX, houseA.CenterGridY) > 0f);
            Assert.Equal(0f, parks.GetCoverageAt(game.Map, 35, 35), 3);
            Assert.Equal(0f, parks.GetCoverageAt(null, 0, 0), 3);
            Building park = game.Buildings.FindFirstOperational("PARK");
            Assert.NotNull(park);
            Assert.True(park.IsOperational && park.Definition.IsPark);
            Assert.False(park.Definition.RequiresPower);
            park.Enabled = false;
            game.Simulation.ForceUpdateAll();
            Assert.Equal(3, parks.ActiveParkCount);

            CityGame empty = CityTestSupport.NewGame();
            empty.Simulation.ForceUpdateAll();
            Assert.Equal(0, empty.Parks.ActiveParkCount);
            Assert.Equal(0f, empty.Parks.Coverage, 3);
            Assert.Equal(0f, empty.Parks.GetCoverageAt(empty.Map, 20, 20), 3);
        }

        /// <summary>
        /// Tests that fire should ignite extinguish with station or destroy without coverage
        /// </summary>
        [Fact]
        public void Fire_ShouldIgniteExtinguishWithStationOrDestroyWithoutCoverage()
        {
            CityGame protectedGame = CityTestSupport.NewGame();
            CityTestSupport.Layout layout = CityTestSupport.BuildStandardUtilities(protectedGame);
            protectedGame.Economy.SetMoney(500000f);
            Building house = CityTestSupport.PlaceNorth(protectedGame, layout, "SMALL_HOUSE", layout.CenterX - 2);
            Assert.True(protectedGame.TryPlaceBuildingAt("FIRE_STATION", layout.CenterX + 3, layout.CenterY - 3).Success);
            protectedGame.Simulation.ForceUpdateAll();
            FireSystem fire = protectedGame.Fire;
            Assert.Equal(1, fire.ActiveStationCount);
            Assert.True(fire.Coverage > 0f);
            Assert.True(fire.GetCoverageAt(protectedGame.Map, house.CenterGridX, house.CenterGridY) > 0f);
            Assert.Equal(0f, fire.GetCoverageAt(protectedGame.Map, 1, 1), 3);
            Assert.Equal(0f, fire.GetCoverageAt(null, 0, 0), 3);

            Assert.True(fire.IgniteBuilding(protectedGame, house));
            Assert.Equal(BuildingState.Burning, house.State);
            Assert.False(fire.IgniteBuilding(protectedGame, house));
            Assert.False(fire.IgniteBuilding(protectedGame, null));
            protectedGame.Simulation.ForceUpdateAll();
            Assert.True(fire.BurningCount >= 1);
            Assert.True(fire.TotalFiresStarted >= 1);
            Assert.True(protectedGame.Traffic.EmergencyCount >= 1);
            Assert.False(house.IsOperational);
            protectedGame.Simulation.AdvanceGameMinutes(60);
            Assert.True(house.State == BuildingState.Normal || house.State == BuildingState.Damaged);
            Assert.NotEqual(BuildingState.Destroyed, house.State);
            Assert.True(fire.TotalExtinguished >= 1);
            Assert.Equal(0, fire.BurningCount);
            Assert.True(house.IsOperational);
            if (house.State == BuildingState.Normal)
            {
                Assert.Equal(0, fire.TotalDamaged);
            }
            else
            {
                Assert.True(fire.TotalDamaged >= 1);
            }

            // Without a fire station the fire burns out and destroys the building.
            CityGame unprotected = CityTestSupport.NewGame();
            CityTestSupport.ClearLand(unprotected, 4, 4, 20, 16);
            Building alone = unprotected.Buildings.Add(BuildingDatabase.Get("SMALL_HOUSE"), 10, 10);
            unprotected.Simulation.ForceUpdateAll();
            Assert.Equal(0, unprotected.Fire.ActiveStationCount);
            Assert.Equal(0f, unprotected.Fire.GetCoverageAt(unprotected.Map, 10, 10), 3);
            Assert.True(unprotected.Fire.IgniteBuilding(unprotected, alone));
            unprotected.Simulation.AdvanceGameMinutes(85);
            Assert.Equal(BuildingState.Destroyed, alone.State);
            Assert.True(unprotected.Fire.TotalDestroyed >= 1);
            Assert.Equal(0, unprotected.Fire.BurningCount);
            Assert.False(alone.IsOperational);

            // Selected damaged building can be repaired after fire damage.
            CityGame repairGame = CityTestSupport.NewGame();
            CityTestSupport.Layout repairLayout = CityTestSupport.BuildStandardUtilities(repairGame);
            Building damaged = CityTestSupport.PlaceNorth(repairGame, repairLayout, "SMALL_HOUSE", repairLayout.CenterX - 2);
            damaged.State = BuildingState.Damaged;
            repairGame.SelectBuildingAt(damaged.OriginX, damaged.OriginY);
            float moneyBefore = repairGame.Economy.Money;
            Assert.True(repairGame.TryRepairSelected());
            Assert.True(repairGame.Economy.Money < moneyBefore);
            Assert.Equal(BuildingState.Normal, damaged.State);
        }

        /// <summary>
        /// Tests that happiness should compute district factors taxes events services and pollution
        /// </summary>
        [Fact]
        public void Happiness_ShouldComputeDistrictFactorsTaxesEventsServicesAndPollution()
        {
            CityGame game = CityTestSupport.NewGame();
            CityTestSupport.Layout layout = CityTestSupport.BuildStandardUtilities(game);
            game.Economy.SetMoney(500000f);
            Building houseA = CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", layout.CenterX - 4);
            Building houseB = CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", layout.CenterX - 2);
            for (int i = 0; i < 8; i++)
            {
                game.Population.AddRestoredCitizen(i + 1, 30, i < 4 ? houseA.Id : houseB.Id, 0, 0f, 0.5f, 85f, 70f, 65f);
            }

            houseA.Occupants = 4;
            houseB.Occupants = 4;
            game.Simulation.ForceUpdateAll();
            HappinessSystem happiness = game.Happiness;
            Assert.Equal(25, happiness.Districts.Count);
            DistrictData district = happiness.GetDistrict((int)houseA.CenterGridX, (int)houseA.CenterGridY);
            Assert.NotNull(district);
            Assert.Equal(8, district.Width);
            Assert.Equal(8, district.Height);
            Assert.Equal(16, district.OriginX);
            Assert.Equal(16, district.OriginY);
            Assert.Equal(8, district.Population);
            Assert.Null(happiness.GetDistrict(-1, 0));
            Assert.Null(happiness.GetDistrict(99, 99));
            Assert.Equal(0.10f, happiness.LastTaxBurden, 3);
            Assert.True(happiness.AverageHappiness > 40f);
            Assert.Equal(happiness.AverageHappiness, happiness.AverageSatisfaction, 2);
            Assert.InRange(happiness.GetHappinessNormalizedAt(20, 20), 0f, 1f);
            float baseline = happiness.AverageHappiness;
            Assert.Equal(baseline, happiness.GetHappinessAt(90, 90), 2);

            // Services raise coverage and happiness.
            Assert.True(game.TryPlaceBuildingAt("SCHOOL", layout.CenterX + 5, layout.CenterY - 3).Success);
            Assert.True(game.TryPlaceBuildingAt("CLINIC", layout.CenterX + 3, layout.CenterY - 2).Success);
            Assert.True(game.TryPlaceBuildingAt("PARK", layout.CenterX - 4, layout.CenterY + 1).Success);
            Assert.True(game.TryPlaceBuildingAt("POLICE_STATION", layout.CenterX + 3, layout.CenterY + 1).Success);
            game.Simulation.ForceUpdateAll();
            DistrictData served = happiness.GetDistrict(20, 20);
            Assert.NotNull(served);
            Assert.True(served.EducationCoverage > 0f);
            Assert.True(served.HealthCoverage > 0f);
            Assert.True(served.SecurityCoverage > 0f);
            Assert.True(served.ParkCoverage > 0f);
            Assert.True(served.UtilityScore > 0f);
            Assert.True(happiness.AverageEducationCoverage > 0f);
            Assert.True(happiness.AverageHealthCoverage > 0f);
            Assert.True(happiness.AverageParkCoverage > 0f);
            Assert.True(happiness.AverageHappiness > baseline, "Services should raise happiness");

            // Higher residential taxes penalise happiness.
            float withServices = happiness.AverageHappiness;
            game.Economy.Tax.SetResidentialTax(0.45f);
            game.Simulation.ForceUpdateAll();
            Assert.Equal(0.45f, happiness.LastTaxBurden, 3);
            Assert.True(happiness.LastTaxPenalty > 10f);
            Assert.True(happiness.AverageHappiness < withServices - 5f);

            // Festivals add a temporary positive modifier.
            float taxed = happiness.AverageHappiness;
            game.Events.TriggerEvent(game, CityEventKind.Festival, 1f, false);
            game.Simulation.ForceUpdateAll();
            Assert.True(happiness.AverageHappiness > taxed + 5f);
            game.Events.TriggerEvent(game, CityEventKind.Epidemic, 1f, false);
            game.Simulation.ForceUpdateAll();
            Assert.True(happiness.AverageHappiness < taxed + 10f);

            // Pollution lowers district happiness and records the penalty.
            game.Economy.Tax.SetResidentialTax(0.10f);
            game.Simulation.ForceUpdateAll();
            float clean = happiness.AverageHappiness;
            game.Buildings.Add(BuildingDatabase.Get("FACTORY"), 15, 22);
            for (int i = 0; i < 8; i++)
            {
                game.Pollution.Update(game, 30f);
            }

            game.Simulation.ForceUpdateAll();
            DistrictData polluted = happiness.GetDistrict(20, 20);
            Assert.NotNull(polluted);
            Assert.True(polluted.PollutionLoad > 0f);
            Assert.True(happiness.LastPollutionPenalty > 0f);
            Assert.True(happiness.AverageHappiness <= clean);

            // Small map creates partial edge districts and empty reset is safe.
            CityMap smallMap = new CityMap();
            smallMap.Generate(3, 20, 20);
            HappinessSystem small = new HappinessSystem();
            small.Reset(smallMap);
            Assert.Equal(9, small.Districts.Count);
            DistrictData edge = small.GetDistrict(19, 19);
            Assert.NotNull(edge);
            Assert.Equal(4, edge.Width);
            Assert.Equal(4, edge.Height);
            small.Reset(null);
            Assert.Empty(small.Districts);
            small.Update(null);
        }
    }
}
