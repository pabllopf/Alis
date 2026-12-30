// --------------------------------------------------------------------------
//  File: PopulationEconomyTests.cs
//  Alis: METROPOLIS - CITY ARCHITECT - population, jobs, growth, economy, events, goals, time tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Alis.Sample.CityBuilder.Test
{
    /// <summary>Population growth, employment, economy, events, goals, statistics and clock tests.</summary>
    public class PopulationEconomyTests
    {
        /// <summary>
        /// Tests that population should grow into available housing and produce valid citizens needs and demand
        /// </summary>
        [Fact]
        public void Population_ShouldGrowIntoAvailableHousingAndProduceValidCitizensNeedsAndDemand()
        {
            CityGame game = CityTestSupport.NewGame();
            CityTestSupport.Layout layout = CityTestSupport.BuildStandardUtilities(game);
            CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", layout.CenterX - 4);
            CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", layout.CenterX - 2);
            CityTestSupport.PlaceNorth(game, layout, "SHOP", layout.CenterX + 3);
            CityTestSupport.PlaceNorth(game, layout, "SHOP", layout.CenterX + 5);
            game.Simulation.ForceUpdateAll();
            Assert.Equal(0, game.Population.Population);
            Assert.Equal(8f, game.Population.HousingCapacity, 2);
            Assert.True(game.Population.ResidentialDemand > 0.1f);
            Assert.InRange(game.Population.CommercialDemand, 0.03f, 1f);
            Assert.InRange(game.Population.IndustrialDemand, 0.03f, 1f);

            game.Simulation.AdvanceGameMinutes(240);
            PopulationManager pop = game.Population;
            Assert.True(pop.Population > 0, "Population should grow into vacant serviced housing");
            Assert.True(pop.Population <= 8);
            Assert.Equal(pop.Population, pop.HousingOccupied);
            Assert.Equal(pop.Population, pop.TotalMovedIn);
            Assert.True(pop.MaxPopulationReached >= pop.Population);
            Assert.True(pop.AverageHappiness > 0f);
            Assert.True(pop.AverageSatisfaction > 0f);
            Assert.True(pop.AverageHealth > 0f);
            Assert.InRange(pop.GrowthRate, -1f, 1f);
            Assert.InRange(pop.ResidentialDemand, 0.03f, 1f);
            Assert.InRange(pop.CommercialDemand, 0.03f, 1f);
            Assert.InRange(pop.IndustrialDemand, 0.03f, 1f);
            Assert.Equal(pop.Population, game.Buildings.Buildings.Where(b => b.Definition.ResidentCapacity > 0).Sum(b => b.Occupants));
            Assert.All(pop.Citizens, c =>
            {
                Assert.True(c.Id > 0);
                Assert.InRange(c.Age, 0, 95);
                Assert.True(c.HomeBuildingId > 0);
                Assert.InRange(c.Education, 0f, 1f);
                Assert.InRange(c.Health, 0f, 100f);
                Assert.InRange(c.Happiness, 0f, 100f);
                Assert.InRange(c.Satisfaction, 0f, 100f);
                Assert.InRange(c.Needs.Housing, 0f, 1f);
                Assert.InRange(c.Needs.Food, 0f, 1f);
                Assert.InRange(c.Needs.Utilities, 0f, 1f);
                Assert.InRange(c.Needs.Services, 0f, 1f);
                Assert.InRange(c.Needs.Leisure, 0f, 1f);
                Assert.InRange(c.Needs.Safety, 0f, 1f);
                Assert.Equal(c.Age >= 6 && c.Age < 18, c.IsStudent && c.Age < 18);
            });
            Assert.True(pop.WorkingAgePopulation + pop.SchoolAgePopulation + pop.UniversityAgePopulation > 0);

            // Empty city demand baseline and tax penalties.
            CityGame empty = CityTestSupport.NewGame();
            empty.Population.UpdateHourly(empty);
            Assert.InRange(empty.Population.ResidentialDemand, 0.5f, 0.65f);
            Assert.InRange(empty.Population.CommercialDemand, 0.15f, 0.3f);
            Assert.InRange(empty.Population.IndustrialDemand, 0.15f, 0.3f);
            float baselineRes = empty.Population.ResidentialDemand;
            float baselineCom = empty.Population.CommercialDemand;
            float baselineInd = empty.Population.IndustrialDemand;
            empty.Economy.Tax.SetResidentialTax(0.45f);
            empty.Economy.Tax.SetCommercialTax(0.45f);
            empty.Economy.Tax.SetIndustrialTax(0.45f);
            empty.Population.RefreshDerived(empty);
            Assert.True(empty.Population.ResidentialDemand < baselineRes - 0.2f);
            Assert.True(empty.Population.CommercialDemand < baselineCom - 0.15f);
            Assert.True(empty.Population.IndustrialDemand < baselineInd - 0.15f);
        }

        /// <summary>
        /// Tests that population should lose residents when life quality is poor
        /// </summary>
        [Fact]
        public void Population_ShouldLoseResidentsWhenLifeQualityIsPoor()
        {
            CityGame game = CityTestSupport.NewGame();
            game.Economy.Tax.SetResidentialTax(0.45f);
            CityTestSupport.ClearLand(game, 6, 6, 12, 12);
            Building apartment = game.Buildings.Add(BuildingDatabase.Get("LARGE_APARTMENT"), 8, 8);
            Assert.NotNull(apartment);
            for (int i = 0; i < 12; i++)
            {
                game.Population.AddRestoredCitizen(i + 1, 30, apartment.Id, 0, 0f, 0.4f, 70f, 55f, 50f);
            }

            game.Simulation.ForceUpdateAll();
            int initial = game.Population.Population;
            Assert.Equal(12, initial);
            // High taxes and unemployment drive happiness down; outflow exceeds discouraged inflow.
            game.Simulation.AdvanceGameMinutes(60);
            Assert.True(game.Population.TotalMovedOut > 0, "Unhappy city should lose residents");
            Assert.True(game.Population.Population < initial);
            Assert.True(game.Population.LastGrowth < 0);
            Assert.True(game.Happiness.AverageHappiness < 45f);
            Assert.True(gamePopulationRate(game) < 0f);
        }

        /// <summary>
        /// Games the population rate using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <returns>The float</returns>
        private static float gamePopulationRate(CityGame game)
        {
            return game.Population.GrowthRate;
        }

        /// <summary>
        /// Tests that employment should assign workers pay wages track unemployment and skilled jobs
        /// </summary>
        [Fact]
        public void Employment_ShouldAssignWorkersPayWagesTrackUnemploymentAndSkilledJobs()
        {
            CityGame game = CityTestSupport.NewGame();
            CityTestSupport.Layout layout = CityTestSupport.BuildStandardUtilities(game);
            CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", layout.CenterX - 4);
            CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", layout.CenterX - 2);
            CityTestSupport.PlaceNorth(game, layout, "SHOP", layout.CenterX + 3);
            CityTestSupport.PlaceNorth(game, layout, "SHOP", layout.CenterX + 5);
            Building home = game.Buildings.FindFirstOperational("SMALL_HOUSE");
            Assert.NotNull(home);

            // A small workforce fills jobs and receives positive wages.
            for (int i = 0; i < 6; i++)
            {
                game.Population.AddRestoredCitizen(i + 1, 30, home.Id, 0, 0f, 0.4f + i * 0.05f, 80f, 65f, 60f);
            }

            game.Simulation.ForceUpdateAll();
            EmploymentSystem employment = game.Employment;
            Assert.Equal(6, game.Population.Workforce);
            Assert.Equal(6, employment.Employed);
            Assert.Equal(6, employment.FilledJobs);
            Assert.Equal(0f, employment.UnemploymentRate, 3);
            Assert.True(employment.TotalJobs >= 40);
            Assert.True(employment.CommercialJobs > 0f);
            Assert.True(employment.IndustrialJobs > 0f);
            Assert.True(employment.ServiceJobs > 0f);
            Assert.True(employment.SkilledJobs > 0f);
            Assert.True(employment.AverageIncome > 24f);
            Assert.Equal(employment.TotalIncome, game.Population.Citizens.Sum(c => c.Income), 2);
            Assert.Equal(employment.AverageIncome, employment.TotalIncome / employment.Employed, 2);
            Assert.All(game.Population.Citizens, c =>
            {
                Assert.True(c.JobBuildingId > 0);
                Assert.True(c.IsEmployed);
                Assert.True(c.Income > 24f);
                Assert.NotNull(game.Buildings.Get(c.JobBuildingId));
            });
            Assert.Equal(employment.Employed, game.Buildings.Buildings.Sum(b => b.Workers));

            // Children and retirees do not enter the workforce; more workers than jobs creates unemployment.
            for (int i = 0; i < 56; i++)
            {
                float education = i % 3 == 0 ? 0.95f : 0.12f;
                game.Population.AddRestoredCitizen(100 + i, 32, home.Id, 0, 0f, education, 80f, 65f, 60f);
            }

            game.Population.AddRestoredCitizen(500, 10, home.Id, 0, 0f, 0.1f, 80f, 65f, 60f);
            game.Population.AddRestoredCitizen(501, 70, home.Id, 0, 0f, 0.2f, 75f, 60f, 55f);
            game.Population.RefreshDerived(game);
            Assert.Equal(62, game.Population.Workforce);
            Assert.Equal(employment.TotalJobs, employment.Employed);
            Assert.Equal(employment.TotalJobs, employment.FilledJobs);
            Assert.True(employment.UnemploymentRate > 0.15f);
            Assert.Equal((62 - employment.Employed) / 62f, employment.UnemploymentRate, 3);
            Assert.Equal(employment.Employed, game.Buildings.Buildings.Sum(b => b.Workers));
            Assert.Equal(0f, game.Buildings.Get(0) == null ? 0f : 1f);
            Citizen child = game.Population.Citizens.First(c => c.Id == 500);
            Citizen senior = game.Population.Citizens.First(c => c.Id == 501);
            Assert.False(child.IsEmployed);
            Assert.False(senior.IsEmployed);
            List<Citizen> skilled = game.Population.Citizens.Where(c => c.Education > 0.9f).ToList();
            List<Citizen> low = game.Population.Citizens.Where(c => c.Education < 0.2f && c.Age >= 18 && c.Age < 65).ToList();
            Assert.All(skilled, c => Assert.True(c.IsEmployed));
            Assert.Contains(low, c => !c.IsEmployed);
            Assert.True(skilled.Average(c => c.Income) > low.Where(c => c.IsEmployed).Average(c => c.Income));
            Assert.Equal(employment.TotalIncome, game.Population.Citizens.Sum(c => c.Income), 2);
        }

        /// <summary>
        /// Tests that auto growth should develop zoned road connected land for free
        /// </summary>
        [Fact]
        public void AutoGrowth_ShouldDevelopZonedRoadConnectedLandForFree()
        {
            CityGame game = CityTestSupport.NewGame();
            CityTestSupport.Layout layout = CityTestSupport.BuildStandardUtilities(game);
            int cx = layout.CenterX;
            int cy = layout.CenterY;
            CityTestSupport.ZoneCells(game, ZoneType.Residential, cx + 7, cy - 2, 4, 2);
            Assert.Equal(8, game.Zoning.CountVacantZone(ZoneType.Residential));
            int buildingsBefore = game.Buildings.Count;
            float moneyBefore = game.Economy.Money;
            game.Simulation.AdvanceGameMinutes(30);
            int afterOne = game.Buildings.Count;
            Assert.True(afterOne > buildingsBefore, "Zoned road-connected land should auto-grow");
            Assert.Equal(moneyBefore, game.Economy.Money, 2);
            Assert.True(game.Zoning.CountVacantZone(ZoneType.Residential) < 8);

            game.Simulation.AdvanceGameMinutes(30);
            List<Building> grown = game.Buildings.Buildings.Where(b => b.Definition.Category == BuildingCategory.Residential).ToList();
            Assert.True(grown.Count >= 2, "Expected both zoned lots to develop: " + grown.Count);
            Assert.Equal(0, game.Zoning.CountVacantZone(ZoneType.Residential));
            Assert.All(grown, b =>
            {
                Assert.True(b.HasRoadAccess);
                Assert.True(b.IsOperational);
                Assert.Equal(BuildingState.Normal, b.State);
            });
            Assert.Equal(moneyBefore + game.Economy.LastBalance, game.Economy.Money, 1);
            Assert.Contains(game.Notifications, n => n.Text.Contains("Private development"));

            // Zoned land without road access never grows.
            CityGame isolated = CityTestSupport.NewGame();
            CityTestSupport.ClearLand(isolated, 2, 2, 10, 10);
            CityTestSupport.ZoneCells(isolated, ZoneType.Residential, 3, 3, 2, 2);
            List<Building> none = isolated.Placement.TryAutoGrow(isolated, 2, 42);
            Assert.Empty(none);
            Assert.Equal(0, isolated.Buildings.Count);
        }

        /// <summary>
        /// Tests that economy should track income expense categories taxes debt budget interval and goals
        /// </summary>
        [Fact]
        public void Economy_ShouldTrackIncomeExpenseCategoriesTaxesDebtBudgetIntervalAndGoals()
        {
            CityGame game = CityTestSupport.NewGame();
            CityTestSupport.Layout layout = CityTestSupport.BuildStandardUtilities(game);
            CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", layout.CenterX - 4);
            CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", layout.CenterX - 2);
            CityTestSupport.PlaceNorth(game, layout, "SHOP", layout.CenterX + 3);
            CityTestSupport.PlaceNorth(game, layout, "SHOP", layout.CenterX + 5);
            CityTestSupport.ClearLand(game, 1, 1, 10, 9);
            Building apartment = game.Buildings.Add(BuildingDatabase.Get("LARGE_APARTMENT"), 27, 16);
            Assert.NotNull(apartment);
            Assert.NotNull(game.Buildings.Add(BuildingDatabase.Get("SCHOOL"), 2, 2));
            Assert.NotNull(game.Buildings.Add(BuildingDatabase.Get("BUS_STATION"), 6, 2));
            Assert.NotNull(game.Buildings.Add(BuildingDatabase.Get("BOTANICAL_GARDEN"), 2, 6));
            for (int i = 0; i < 40; i++)
            {
                game.Population.AddRestoredCitizen(i + 1, 30, apartment.Id, 0, 0f, 0.55f, 85f, 70f, 65f);
            }

            game.Simulation.ForceUpdateAll();
            EconomyManager eco = game.Economy;
            BudgetReport report = eco.BudgetSystem.Calculate(game);
            Assert.True(report.ResidentialTaxRevenue > 0f);
            Assert.True(report.CommercialTaxRevenue > 0f, "Commercial workers should generate business tax");
            Assert.True(report.IndustrialTaxRevenue > 0f, "Power plant workers should generate industrial tax");
            Assert.True(report.OtherIncome > 0f, "Botanical garden should attract tourism income");
            Assert.True(report.MaintenanceCosts > 0f);
            Assert.True(report.ServiceCosts > 0f);
            Assert.True(report.SalaryCosts > 0f);
            Assert.True(report.InfrastructureCosts > 0f);
            Assert.True(report.TransportCosts > 0f);
            Assert.Equal(0f, report.RepairCosts, 3);
            Assert.Equal(report.ResidentialTaxRevenue + report.CommercialTaxRevenue + report.IndustrialTaxRevenue +
                         report.OtherIncome, report.TotalIncome, 2);
            Assert.Equal(report.MaintenanceCosts + report.ServiceCosts + report.SalaryCosts +
                         report.InfrastructureCosts + report.RepairCosts + report.TransportCosts, report.TotalExpenses, 2);
            Assert.Equal(report.TotalIncome - report.TotalExpenses, report.Balance, 2);

            // Raising residential tax only scales residential revenue.
            eco.Tax.SetResidentialTax(0.10f);
            eco.Tax.SetCommercialTax(0.10f);
            eco.Tax.SetIndustrialTax(0.10f);
            BudgetReport baseReport = eco.BudgetSystem.Calculate(game);
            eco.Tax.SetResidentialTax(0.30f);
            BudgetReport highRes = eco.BudgetSystem.Calculate(game);
            Assert.Equal(baseReport.ResidentialTaxRevenue * 3f, highRes.ResidentialTaxRevenue, 1);
            Assert.Equal(baseReport.CommercialTaxRevenue, highRes.CommercialTaxRevenue, 2);
            Assert.Equal(baseReport.IndustrialTaxRevenue, highRes.IndustrialTaxRevenue, 2);
            eco.Tax.SetResidentialTax(0.10f);
            eco.Tax.SetCommercialTax(0.20f);
            BudgetReport highCom = eco.BudgetSystem.Calculate(game);
            Assert.Equal(baseReport.CommercialTaxRevenue * 2f, highCom.CommercialTaxRevenue, 1);
            Assert.Equal(baseReport.ResidentialTaxRevenue, highCom.ResidentialTaxRevenue, 2);
            eco.Tax.SetCommercialTax(0.10f);
            eco.Tax.SetIndustrialTax(0.30f);
            BudgetReport highInd = eco.BudgetSystem.Calculate(game);
            Assert.Equal(baseReport.IndustrialTaxRevenue * 3f, highInd.IndustrialTaxRevenue, 1);
            eco.Tax.SetIndustrialTax(0.10f);
            eco.Tax.SetResidentialTax(0.99f);
            eco.Tax.SetCommercialTax(-1f);
            eco.Tax.SetIndustrialTax(0.99f);
            Assert.Equal(CityConfig.MaxTaxRate, eco.Tax.ResidentialTax, 3);
            Assert.Equal(CityConfig.MinTaxRate, eco.Tax.CommercialTax, 3);
            Assert.Equal(CityConfig.MaxTaxRate, eco.Tax.IndustrialTax, 3);
            eco.Tax.Reset();

            // Damage and burning add repair expenses.
            Building damaged = game.Buildings.FindFirstOperational("SHOP");
            Assert.NotNull(damaged);
            damaged.State = BuildingState.Damaged;
            BudgetReport damagedReport = eco.BudgetSystem.Calculate(game);
            Assert.True(damagedReport.RepairCosts > 0f);
            damaged.State = BuildingState.Burning;
            BudgetReport burningReport = eco.BudgetSystem.Calculate(game);
            Assert.True(burningReport.RepairCosts > damagedReport.RepairCosts);
            damaged.State = BuildingState.Normal;

            // Hourly update applies balance, totals and period tracking.
            eco.SetMoney(50000f);
            int periodsBefore = eco.BudgetPeriods;
            eco.UpdateHourly(game);
            Assert.Equal(periodsBefore + 1, eco.BudgetPeriods);
            Assert.Equal(eco.LastIncome, eco.LastReport.TotalIncome, 2);
            Assert.Equal(eco.LastExpenses, eco.LastReport.TotalExpenses, 2);
            Assert.Equal(eco.LastIncome - eco.LastExpenses, eco.LastBalance, 2);
            Assert.Equal(50000f + eco.LastBalance, eco.Money, 1);
            Assert.Equal(eco.LastIncome, eco.TotalIncome, 2);
            Assert.Equal(eco.LastExpenses, eco.TotalExpenses, 2);
            Assert.Equal(game.Time.TotalMinutes, eco.LastBudgetMinute, 3);

            // Charge, add, clamp and debt.
            Assert.False(eco.Charge(-5));
            Assert.False(eco.Charge(int.MaxValue));
            eco.SetMoney(100f);
            Assert.True(eco.Charge(60));
            Assert.Equal(40f, eco.Money, 2);
            eco.AddMoney(15f);
            Assert.Equal(55f, eco.Money, 2);
            eco.AddMoney(float.NaN);
            Assert.Equal(55f, eco.Money, 2);
            eco.SetMoney(-500f);
            Assert.Equal(500f, eco.Debt, 2);
            Assert.Equal(-500f, eco.NetWorth, 2);
            eco.SetMoney(float.PositiveInfinity);
            Assert.Equal(0f, eco.Money, 2);
            eco.Reset(100000f);
            Assert.Equal(100000f, eco.Money, 2);
            Assert.Equal(0, eco.BudgetPeriods);
            Assert.Equal(0.10f, eco.Tax.ResidentialTax, 3);

            // Goals award rewards once and record progress.
            float rewardBefore = eco.Money;
            game.Buildings.Add(BuildingDatabase.Get("HOSPITAL"), 32, 2);
            int completedNow = game.Goals.Evaluate(game);
            Assert.True(completedNow >= 1);
            Assert.True(game.Goals.Goals.First(g => g.Id == "build_hospital").Completed);
            Assert.True(eco.Money > rewardBefore);
            float rewardAfterFirst = eco.Money;
            Assert.Equal(0, game.Goals.Evaluate(game));
            Assert.Equal(rewardAfterFirst, eco.Money, 2);
            Assert.Equal(8, game.Goals.TotalGoals);
            Assert.True(game.Goals.CompletedCount >= 1);
            Assert.False(game.Goals.AllCompleted);
            Assert.NotNull(game.Goals.CurrentGoal);
            Assert.All(game.Goals.Goals, g => Assert.True(g.RewardMoney > 0 && !string.IsNullOrEmpty(g.Description)));
            buildingRewardTest(game);

            // Budget interval fires from the multi-rate scheduler.
            CityGame scheduled = CityTestSupport.NewGame();
            CityTestSupport.BuildStandardUtilities(scheduled);
            float scheduledMoney = scheduled.Economy.Money;
            scheduled.Simulation.AdvanceGameMinutes(60);
            Assert.Equal(1, scheduled.Simulation.EconomyUpdates);
            Assert.Equal(1, scheduled.Economy.BudgetPeriods);
            Assert.Equal(scheduledMoney + scheduled.Economy.LastBalance, scheduled.Economy.Money, 1);
            Assert.Equal(scheduled.Economy.LastIncome - scheduled.Economy.LastExpenses,
                scheduled.Economy.LastBalance, 2);
        }

        /// <summary>
        /// Buildings the reward test using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private static void buildingRewardTest(CityGame game)
        {
            // Reaching 1000 citizens completes both population goals and pays both rewards.
            CityGame popGame = CityTestSupport.NewGame();
            int nextId = 1;
            for (int i = 0; i < 1000; i++)
            {
                popGame.Population.AddRestoredCitizen(nextId++, 30, 0, 0, 0f, 0.4f, 80f, 65f, 60f);
            }

            popGame.Simulation.ForceUpdateAll();
            Assert.True(popGame.Goals.Goals.First(g => g.Id == "population_100").Completed);
            Assert.True(popGame.Goals.Goals.First(g => g.Id == "population_1000").Completed);
            Assert.True(popGame.Goals.CompletedCount >= 2);
        }

        /// <summary>
        /// Tests that time weather should track calendar speed and deterministic weather transitions
        /// </summary>
        [Fact]
        public void TimeWeather_ShouldTrackCalendarSpeedAndDeterministicWeatherTransitions()
        {
            TimeManager time = new TimeManager();
            time.Reset();
            Assert.Equal(1, time.Year);
            Assert.Equal(1, time.Month);
            Assert.Equal(1, time.Day);
            Assert.Equal(8, time.Hour);
            Assert.Equal(0, time.Minute);
            Assert.Equal(GameSpeed.Normal, time.Speed);
            Assert.Equal(1f, time.SpeedMultiplier, 3);
            Assert.True(time.IsWorkHours);
            Assert.True(time.IsCommercialHours);
            Assert.False(time.IsNightActivity);
            Assert.Equal("08:00", time.TimeString);
            Assert.Contains("Y1 M01 D01", time.FormattedTime);

            time.SetDateTime(1, 1, 30, 23, 0);
            time.AdvanceGameMinutes(120);
            Assert.Equal(2, time.Month);
            Assert.Equal(1, time.Day);
            Assert.Equal(1, time.Hour);
            time.SetDateTime(1, 12, 30, 23, 0);
            time.AdvanceGameMinutes(120);
            Assert.Equal(2, time.Year);
            Assert.Equal(1, time.Month);
            Assert.Equal(1, time.Day);
            Assert.Equal(1, time.Hour);
            Assert.Equal(360, time.TotalDaysElapsed);
            Assert.Equal(1, time.Week);
            time.AdvanceGameMinutes(-50);
            time.AdvanceGameMinutes(float.NaN);
            Assert.Equal(1, time.Hour);

            time.SetSpeed(GameSpeed.Paused);
            Assert.True(time.IsPaused);
            Assert.Equal(0f, time.SpeedMultiplier, 3);
            time.TogglePause();
            Assert.Equal(GameSpeed.Normal, time.Speed);
            time.SetSpeed(GameSpeed.Fast);
            Assert.Equal(3f, time.SpeedMultiplier, 3);
            time.SetSpeed(GameSpeed.VeryFast);
            Assert.Equal(8f, time.SpeedMultiplier, 3);
            time.RestoreTotalMinutes(double.NaN);
            Assert.Equal(8 * 60.0, time.TotalMinutes, 3);
            time.RestoreTotalMinutes(-3);
            Assert.Equal(8 * 60.0, time.TotalMinutes, 3);

            // Game clock inherits speed multipliers through Update and advances only while playing.
            CityGame game = CityTestSupport.NewGame();
            game.Time.SetDateTime(1, 1, 1, 8, 0);
            game.SetSpeed(GameSpeed.Fast);
            double before = game.Time.TotalMinutes;
            for (int i = 0; i < 10; i++)
            {
                game.Update(0.1f);
            }

            Assert.Equal(before + 36.0, game.Time.TotalMinutes, 1);
            game.SetSpeed(GameSpeed.Paused);
            double paused = game.Time.TotalMinutes;
            game.Update(0.5f);
            Assert.Equal(paused, game.Time.TotalMinutes, 3);
            game.SetSpeed(GameSpeed.Normal);
            game.Pause();
            Assert.True(game.IsPaused);
            Assert.Equal(GameScreenName(game.Screen), "Paused");
            game.Update(0.5f);
            Assert.Equal(paused, game.Time.TotalMinutes, 3);
            game.Resume();
            Assert.True(game.IsPlaying);
            game.CycleSpeed();
            Assert.Equal(GameSpeed.Fast, game.Time.Speed);
            game.CycleSpeed();
            Assert.Equal(GameSpeed.VeryFast, game.Time.Speed);
            game.CycleSpeed();
            Assert.Equal(GameSpeed.Paused, game.Time.Speed);
            game.CycleSpeed();
            Assert.Equal(GameSpeed.Normal, game.Time.Speed);
            game.ToggleSimulationPause();
            Assert.Equal(GameSpeed.Paused, game.Time.Speed);
            game.ToggleSimulationPause();
            Assert.Equal(GameSpeed.Normal, game.Time.Speed);

            // Weather states and modifiers.
            WeatherSystem weather = new WeatherSystem();
            weather.Reset(77);
            Assert.Equal(WeatherType.Sunny, weather.Current);
            Assert.False(weather.IsRaining);
            Assert.Equal(0f, weather.FogAlpha);
            Assert.Equal(1f, weather.SolarFactor, 3);
            weather.SetWeather(WeatherType.Cloudy, 30f);
            Assert.True(weather.SolarFactor < 1f && weather.WindFactor > 0f);
            weather.SetWeather(WeatherType.Rainy, 30f);
            Assert.True(weather.IsRaining);
            Assert.True(weather.RainIntensity > 0f);
            Assert.True(weather.TrafficFactor < 1f);
            weather.SetWeather(WeatherType.Storm, 30f);
            Assert.True(weather.IsRaining && weather.TrafficFactor < 0.8f);
            Assert.True(weather.SolarFactor < 0.2f && weather.FireRiskFactor < 0.5f);
            weather.SetWeather(WeatherType.Foggy, 30f);
            Assert.True(weather.FogAlpha > 0f);
            Assert.True(weather.WindFactor < 0.5f);
            Assert.Equal("Foggy", weather.Label);
            weather.Restore(WeatherType.Rainy, 0.7f, 44f, 12345u);
            Assert.Equal(WeatherType.Rainy, weather.Current);
            Assert.Equal(44f, weather.RemainingGameMinutes, 2);
            Assert.Equal(12345u, weather.RandomState);

            WeatherSystem w1 = new WeatherSystem();
            WeatherSystem w2 = new WeatherSystem();
            w1.Reset(1234);
            w2.Reset(1234);
            for (int i = 0; i < 12; i++)
            {
                w1.Update(40f);
                w2.Update(40f);
                Assert.Equal(w1.Current, w2.Current);
                Assert.Equal(w1.Intensity, w2.Intensity, 4);
                Assert.Equal(w1.RemainingGameMinutes, w2.RemainingGameMinutes, 3);
            }

            Assert.Equal(weather.Current, WeatherType.Rainy);
        }

        /// <summary>
        /// Games the screen name using the specified screen
        /// </summary>
        /// <param name="screen">The screen</param>
        /// <returns>The string</returns>
        private static string GameScreenName(CityScreen screen)
        {
            return screen.ToString();
        }

        /// <summary>
        /// Tests that events should expose all definitions apply modifiers and effects and expire or roll
        /// </summary>
        [Fact]
        public void Events_ShouldExposeAllDefinitionsApplyModifiersAndEffectsAndExpireOrRoll()
        {
            CityGame game = CityTestSupport.NewGame();
            CityTestSupport.Layout layout = CityTestSupport.BuildStandardUtilities(game);
            EventSystem events = game.Events;
            Assert.Equal(12, events.Definitions.Count);
            Assert.Equal(12, Enum.GetValues(typeof(CityEventKind)).Length);
            foreach (CityEventKind kind in Enum.GetValues(typeof(CityEventKind)))
            {
                Assert.True(events.Definitions.TryGetValue(kind, out CityEventDefinition def), "Missing definition " + kind);
                Assert.NotNull(def);
                Assert.False(string.IsNullOrWhiteSpace(def.Id));
                Assert.False(string.IsNullOrWhiteSpace(def.Name));
                Assert.False(string.IsNullOrWhiteSpace(def.Description));
                Assert.False(string.IsNullOrWhiteSpace(def.ConditionDescription));
                Assert.True(def.DurationMinutes > 0f);
                Assert.True(def.ProbabilityWeight > 0f);
            }

            // Positive economic events and immediate grants.
            float moneyBefore = game.Economy.Money;
            float waterBefore = game.Water.TotalProduction;
            Assert.NotNull(events.TriggerEvent(game, CityEventKind.NewInvestment));
            Assert.Equal(moneyBefore + 7500f, game.Economy.Money, 2);
            Assert.True(events.IsActive(CityEventKind.NewInvestment));
            Assert.True(events.ResidentialDemandBonus >= 0.12f);
            Assert.True(events.IndustrialDemandBonus >= 0.12f);
            Assert.True(events.HappinessModifier >= 3f);
            events.TriggerEvent(game, CityEventKind.Festival, 1f, false);
            Assert.True(events.AttractivenessMultiplier > 1f);
            Assert.True(events.HappinessModifier >= 13f);
            Assert.True(events.CommercialDemandBonus >= 0.12f);
            Assert.True(events.TourismMultiplier > 1.2f);
            events.TriggerEvent(game, CityEventKind.EconomicGrowth, 1f, false);
            Assert.Equal(1.2f, events.IncomeMultiplier, 3);

            // Individual modifier checks on clean instances.
            CityGame positive = CityTestSupport.NewGame();
            positive.Events.TriggerEvent(positive, CityEventKind.EconomicGrowth, 1f, false);
            Assert.Equal(1.2f, positive.Events.IncomeMultiplier, 3);
            Assert.Equal(4f, positive.Events.HappinessModifier, 3);
            Assert.Equal(0.1f, positive.Events.ResidentialDemandBonus, 3);
            Assert.Equal(1.1f, positive.Events.AttractivenessMultiplier, 3);
            positive.Events.TriggerEvent(positive, CityEventKind.Festival, 1f, false);
            Assert.Equal(1.3f, positive.Events.TourismMultiplier, 3);
            Assert.Equal(1.2f * 1.1f, positive.Events.AttractivenessMultiplier, 3);
            positive.Events.TriggerEvent(positive, CityEventKind.CommercialFair, 1f, false);
            Assert.Equal(1.25f, positive.Events.CommercialIncomeMultiplier, 3);
            Assert.Equal(0.32f, positive.Events.CommercialDemandBonus, 3);
            positive.Events.TriggerEvent(positive, CityEventKind.TourismBoost, 1f, false);
            Assert.Equal(1.65f, positive.Events.TourismMultiplier, 3);
            Assert.Equal(1.1f * 1.2f * 1.15f, positive.Events.AttractivenessMultiplier, 3);
            positive.Events.TriggerEvent(positive, CityEventKind.TrafficAccident, 1f, false);
            Assert.True(positive.Events.HappinessModifier < 35f);

            // Negative events.
            CityGame negative = CityTestSupport.NewGame();
            negative.Events.TriggerEvent(negative, CityEventKind.EconomicCrisis, 1f, false);
            Assert.Equal(0.75f, negative.Events.IncomeMultiplier, 3);
            Assert.Equal(0.8f, negative.Events.CommercialIncomeMultiplier, 3);
            Assert.Equal(0.7f, negative.Events.TourismMultiplier, 3);
            Assert.Equal(0.75f, negative.Events.AttractivenessMultiplier, 3);
            Assert.Equal(-12f, negative.Events.HappinessModifier, 3);
            Assert.Equal(-0.18f, negative.Events.ResidentialDemandBonus, 3);
            Assert.Equal(-0.18f, negative.Events.CommercialDemandBonus, 3);
            Assert.Equal(-0.2f, negative.Events.IndustrialDemandBonus, 3);

            CityGame epidemic = CityTestSupport.NewGame();
            epidemic.Events.TriggerEvent(epidemic, CityEventKind.Epidemic, 1f, false);
            Assert.Equal(0.5f, epidemic.Events.TourismMultiplier, 3);
            Assert.Equal(0.7f, epidemic.Events.AttractivenessMultiplier, 3);
            Assert.Equal(-12f, epidemic.Events.HappinessModifier, 3);

            // Drought cuts water production to 40%.
            float happinessBeforeDrought = events.HappinessModifier;
            events.TriggerEvent(game, CityEventKind.Drought, 1f, false);
            game.Simulation.ForceUpdateAll();
            Assert.True(game.Water.TotalProduction > 0f);
            Assert.Equal(waterBefore * 0.4f, game.Water.TotalProduction, 2);
            Assert.Equal(happinessBeforeDrought - 4f, events.HappinessModifier, 3);

            // Storm forces storm weather.
            events.TriggerEvent(game, CityEventKind.Storm, 1f, false);
            Assert.Equal(WeatherType.Storm, game.Weather.Current);

            // Fire ignites a real building.
            events.TriggerEvent(game, CityEventKind.Fire, 1f, false);
            Assert.Contains(game.Buildings.Buildings, b => b.State == BuildingState.Burning);
            game.Simulation.ForceUpdateAll();
            Assert.True(game.Fire.TotalFiresStarted >= 1);
            Assert.True(game.Fire.BurningCount >= 1);

            // Blackout drops grid production to zero.
            CityGame blackout = CityTestSupport.NewGame();
            CityTestSupport.BuildStandardUtilities(blackout);
            Assert.True(blackout.Electricity.TotalProduction > 0f);
            blackout.Events.TriggerEvent(blackout, CityEventKind.Blackout, 1f, false);
            blackout.Simulation.ForceUpdateAll();
            Assert.Equal(0f, blackout.Electricity.TotalProduction, 2);
            Assert.All(blackout.Buildings.Buildings.Where(b => b.Definition.RequiresPower && b.IsOperational),
                b => Assert.Equal(PowerState.Unpowered, b.PowerState));

            // Expiry removes active event after advancing time.
            CityGame expiring = CityTestSupport.NewGame();
            expiring.Events.TriggerEvent(expiring, CityEventKind.Festival, 1f, false);
            Assert.True(expiring.Events.IsActive(CityEventKind.Festival));
            Assert.True(expiring.Events.GetRemaining(CityEventKind.Festival) > 0f);
            expiring.Simulation.AdvanceGameMinutes(185);
            Assert.False(expiring.Events.IsActive(CityEventKind.Festival));
            Assert.Equal(0f, expiring.Events.GetRemaining(CityEventKind.Festival), 3);
            Assert.Contains(expiring.Notifications, n => n.Text.Contains("City Festival ended"));
            Assert.True(expiring.Events.TotalTriggered >= 1);
            Assert.Equal(CityEventKind.Festival, expiring.Events.LastEventKind);

            // Deterministic automatic event roll every six game hours.
            CityGame rollA = CityTestSupport.NewGame(autoEvents: true, seed: 555);
            CityGame rollB = CityTestSupport.NewGame(autoEvents: true, seed: 555);
            rollA.Simulation.AdvanceGameMinutes(360);
            rollB.Simulation.AdvanceGameMinutes(360);
            Assert.True(rollA.Events.TotalTriggered >= 1);
            Assert.Equal(rollA.Events.TotalTriggered, rollB.Events.TotalTriggered);
            Assert.Equal(rollA.Events.LastEventKind, rollB.Events.LastEventKind);
            Assert.NotNull(rollA.Events.LastEventKind);
            rollA.Events.AutoEventsEnabled = false;
            int triggered = rollA.Events.TotalTriggered;
            rollA.Simulation.AdvanceGameMinutes(720);
            Assert.Equal(triggered, rollA.Events.TotalTriggered);
        }

        /// <summary>
        /// Tests that statistics should capture history bound and summarize city state
        /// </summary>
        [Fact]
        public void Statistics_ShouldCaptureHistoryBoundAndSummarizeCityState()
        {
            CityGame game = CityTestSupport.NewGame();
            Assert.Equal(1, game.Statistics.SnapshotCount);
            game.Statistics.Reset();
            CityTestSupport.BuildStandardUtilities(game);
            Assert.Equal(0, game.Statistics.SnapshotCount);
            Assert.Null(game.Statistics.Latest);
            CityStatisticsSnapshot snapshot = game.Statistics.Capture(game);
            Assert.NotNull(snapshot);
            Assert.Same(snapshot, game.Statistics.Latest);
            Assert.Equal(1, game.Statistics.SnapshotCount);
            Assert.Equal(game.Time.TotalMinutes, snapshot.GameMinutes, 3);
            Assert.Contains("Y1 M01 D01", snapshot.DateLabel);
            Assert.Equal(game.Population.Population, snapshot.Population);
            Assert.Equal(game.Economy.Money, snapshot.Money, 2);
            Assert.Equal(game.Electricity.TotalProduction, snapshot.PowerProduction, 2);
            Assert.Equal(game.Water.TotalProduction, snapshot.WaterProduction, 2);
            Assert.True(snapshot.PowerProduction > 0f);
            Assert.True(snapshot.WaterProduction > 0f);
            Assert.True(snapshot.Happiness >= 0f);

            game.Simulation.AdvanceGameMinutes(60);
            Assert.Equal(1, game.Simulation.StatisticsUpdates);
            Assert.Equal(2, game.Statistics.SnapshotCount);
            Assert.NotNull(game.Statistics.Latest);
            Assert.True(game.Statistics.Latest.GameMinutes > snapshot.GameMinutes);

            for (int i = 0; i < CityConfig.MaxHistorySnapshots + 25; i++)
            {
                game.Simulation.AdvanceGameMinutes(1);
                game.Statistics.Capture(game);
            }

            Assert.Equal(CityConfig.MaxHistorySnapshots, game.Statistics.SnapshotCount);
            Assert.True(game.Statistics.History[0].GameMinutes < game.Statistics.Latest.GameMinutes);
            game.Statistics.Reset();
            Assert.Equal(0, game.Statistics.SnapshotCount);
            Assert.Null(game.Statistics.Latest);
        }

        /// <summary>
        /// Tests that simulation should schedule multi rate updates across chunks
        /// </summary>
        [Fact]
        public void Simulation_ShouldScheduleMultiRateUpdatesAcrossChunks()
        {
            CityGame game = CityTestSupport.NewGame();
            game.Simulation.Reset();
            game.Simulation.AdvanceGameMinutes(60);
            SimulationManager sim = game.Simulation;
            Assert.Equal(12, sim.TotalChunks);
            Assert.Equal(6, sim.PowerUpdates);
            Assert.Equal(2, sim.ServiceUpdates);
            Assert.Equal(4, sim.TrafficUpdates);
            Assert.Equal(2, sim.PollutionUpdates);
            Assert.Equal(1, sim.PopulationUpdates);
            Assert.Equal(1, sim.EconomyUpdates);
            Assert.Equal(2, sim.HappinessUpdates);
            Assert.Equal(2, sim.GoalUpdates);
            Assert.Equal(1, sim.StatisticsUpdates);
            Assert.True(sim.TotalSimulatedSeconds > 0);
            Assert.True(sim.LastStepMilliseconds >= 0f);
            double minutes = game.Time.TotalMinutes;
            game.Simulation.AdvanceGameMinutes(0f);
            game.Simulation.AdvanceGameMinutes(float.NaN);
            game.Simulation.AdvanceGameMinutes(-1f);
            Assert.Equal(minutes, game.Time.TotalMinutes, 3);
            Assert.Equal(12, sim.TotalChunks);
        }
    }
}
