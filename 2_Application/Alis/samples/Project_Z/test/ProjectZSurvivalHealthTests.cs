using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.ProjectZ;
using Xunit;

namespace Alis.Sample.ProjectZ.Tests
{
    /// <summary>
    /// The project survival health tests class
    /// </summary>
    public sealed class ProjectZSurvivalHealthTests
    {
        /// <summary>
        /// Tests that survival needs evolve over time and reduce speed and stamina
        /// </summary>
        [Fact]
        public void Survival_NeedsEvolveOverTimeAndReduceSpeedAndStamina()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player;
            p.Survival.Hunger = p.Survival.Thirst = p.Survival.Fatigue = p.Survival.Sleepiness = p.Survival.Stress = p.Survival.Fear = 0f;
            p.Survival.Hygiene = 0f;
            float baseSpeed = SurvivalSystem.GetMoveSpeedMultiplier(w, p);
            float baseStamina = SurvivalSystem.MaxStamina(p);
            SurvivalSystem.Tick(w, p, 6f);
            Assert.True(p.Survival.Hunger > 15f);
            Assert.True(p.Survival.Thirst > 20f);
            Assert.True(p.Survival.Sleepiness > 15f);
            Assert.True(p.Survival.Fatigue > 2f);
            Assert.True(p.Survival.Stress > 3f);
            Assert.True(p.Survival.Hygiene > 5f);

            p.Survival.Hunger = 90f; p.Survival.Thirst = 90f; p.Survival.Fatigue = 80f; p.Survival.Pain = 45f;
            float badSpeed = SurvivalSystem.GetMoveSpeedMultiplier(w, p);
            float badStamina = SurvivalSystem.MaxStamina(p);
            Assert.True(badSpeed < baseSpeed * 0.8f);
            Assert.True(badStamina < baseStamina * 0.75f);
            Assert.NotEqual("Stable", SurvivalSystem.ConditionLabel(p));

            // Sleeping restores sleepiness and fatigue but still consumes food and water at a slower rate.
            p.Survival.Hunger = 30f; p.Survival.Thirst = 30f; p.Survival.Sleepiness = 70f; p.Survival.Fatigue = 60f; p.Survival.Stress = 40f;
            p.Survival.IsSleeping = true;
            float sleepBefore = p.Survival.Sleepiness;
            SurvivalSystem.Tick(w, p, 5f);
            Assert.True(p.Survival.Sleepiness < sleepBefore - 25f);
            Assert.True(p.Survival.Fatigue < 45f);
            Assert.True(p.Survival.Stress < 40f);
            Assert.True(p.Survival.Thirst > 30f);

            // Traits and overburden affect carrying and movement.
            CharacterState strong = CharacterFactory.Create("Strong", ProfessionType.Unemployed, new List<TraitType> { TraitType.Strong }, true);
            CharacterState weak = CharacterFactory.Create("Weak", ProfessionType.Unemployed, new List<TraitType> { TraitType.Weak }, true);
            CharacterState organized = CharacterFactory.Create("Org", ProfessionType.Unemployed, new List<TraitType> { TraitType.Organized }, true);
            CharacterState plain = CharacterFactory.Create("Plain", ProfessionType.Unemployed, new List<TraitType>(), true);
            Assert.True(InventorySystem.CapacityKg(strong) > InventorySystem.CapacityKg(plain));
            Assert.True(InventorySystem.CapacityKg(weak) < InventorySystem.CapacityKg(plain));
            Assert.True(InventorySystem.CapacityKg(organized) > InventorySystem.CapacityKg(plain));
            float plainSpeed = SurvivalSystem.GetMoveSpeedMultiplier(w, plain);
            InventorySystem.AddItems(plain.Inventory, "metal_parts", 40);
            Assert.True(InventorySystem.IsOverburdened(plain));
            Assert.True(InventorySystem.CarryPenalty(plain) > 0f);
            Assert.True(SurvivalSystem.GetMoveSpeedMultiplier(w, plain) < plainSpeed);
            Assert.False(InventorySystem.CanCarry(plain, 500f));
            Assert.False(InventorySystem.AddToCharacter(plain, "tire", 5) > 0);
        }

        /// <summary>
        /// Tests that survival starvation and dehydration cause systemic damage and death
        /// </summary>
        [Fact]
        public void Survival_StarvationAndDehydrationCauseSystemicDamageAndDeath()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player;
            p.Survival.Hunger = 100f; p.Survival.Thirst = 0f; p.Survival.Sleepiness = 0f;
            float before = HealthSystem.OverallHealthPercent(p);
            int guard = 0;
            while (!p.IsDead && guard++ < 400)
            {
                SurvivalSystem.Tick(w, p, 1f);
                p.Survival.Thirst = 0f; p.Survival.Sleepiness = 0f; p.Survival.Hunger = 100f; // hold the other needs non-lethal
            }
            Assert.True(p.IsDead, "Starvation should eventually kill.");
            Assert.Equal(DeathCause.Starvation, p.DeathCause);
            Assert.True(HealthSystem.OverallHealthPercent(p) < before);

            WorldState w2 = TestSupport.FlatWorld();
            CharacterState p2 = w2.Player;
            p2.Survival.Thirst = 100f; p2.Survival.Hunger = 0f; p2.Survival.Sleepiness = 0f;
            guard = 0;
            while (!p2.IsDead && guard++ < 400)
            {
                SurvivalSystem.Tick(w2, p2, 1f);
                p2.Survival.Hunger = 0f; p2.Survival.Sleepiness = 0f; p2.Survival.Thirst = 100f;
            }
            Assert.True(p2.IsDead);
            Assert.Equal(DeathCause.Dehydration, p2.DeathCause);
        }

        /// <summary>
        /// Tests that survival calorie balance changes weight and exercise drains stamina
        /// </summary>
        [Fact]
        public void Survival_CalorieBalanceChangesWeightAndExerciseDrainsStamina()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player;
            p.Survival.Hunger = 35f; p.Survival.Thirst = 10f; p.Survival.Sleepiness = 10f; p.Survival.Fatigue = 0f;
            float startWeight = p.Survival.WeightKg;
            float startFat = p.Survival.BodyFatPercent;
            for (int i = 0; i < 360; i++)
            {
                SurvivalSystem.Tick(w, p, 1f);
                p.Survival.Hunger = 35f; p.Survival.Thirst = 10f; p.Survival.Sleepiness = 10f; p.Survival.Fatigue = 0f;
            }
            Assert.True(p.Survival.CaloriesBurned > 20000f);
            Assert.True(p.Survival.WeightKg < startWeight - 1f, "Sustained calorie deficit should reduce weight.");
            Assert.True(p.Survival.BodyFatPercent < startFat);

            // Positive calorie balance from eating increases stored mass.
            p.Survival.CalorieBalance = 16000f;
            float beforeGain = p.Survival.WeightKg;
            SurvivalSystem.Tick(w, p, 1f);
            Assert.True(p.Survival.WeightKg > beforeGain);

            // Exertion spends stamina and records burned calories.
            p.Survival.Stamina = 80f;
            float burned = p.Survival.CaloriesBurned;
            SurvivalSystem.RecordExertion(p, 25f, 65f);
            Assert.Equal(55f, p.Survival.Stamina, 3);
            Assert.Equal(burned + 65f, p.Survival.CaloriesBurned, 3);
            p.IsSprinting = true;
            SurvivalSystem.Tick(w, p, 1f);
            // Running/sprinting suppresses passive stamina regeneration.
            Assert.True(p.Survival.Stamina <= 55.01f);
        }

        /// <summary>
        /// Tests that weather and temperature affect exposure wetness visibility and movement
        /// </summary>
        [Fact]
        public void WeatherAndTemperature_AffectExposureWetnessVisibilityAndMovement()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player;
            w.Time.TotalHours = 2.0; // night
            w.Weather.Current = WeatherKind.Clear; w.Weather.Intensity = 0.2f; w.Weather.Forecast = new List<WeatherForecastEntry> { new WeatherForecastEntry { DayOffset = 0, Kind = WeatherKind.Clear, HighC = 20, LowC = 10 } }; w.Weather.ForecastDay = TimeSystem.Day(w);
            WeatherSystem.Update(w, 1f);
            float nightVision = SurvivalSystem.GetVisionRadiusTiles(w, p);
            w.Time.TotalHours = 12.0;
            WeatherSystem.Update(w, 1f);
            float dayVision = SurvivalSystem.GetVisionRadiusTiles(w, p);
            Assert.True(dayVision > nightVision + 2f);
            p.FlashlightOn = true;
            float litNight = SurvivalSystem.GetVisionRadiusTiles(w, p);
            w.Time.TotalHours = 2.0; WeatherSystem.Update(w, 1f);
            float nightLit = SurvivalSystem.GetVisionRadiusTiles(w, p);
            Assert.True(nightLit > nightVision + 3f);
            p.FlashlightOn = false;

            // Winter cold snap outside without warm clothes lowers body temperature; warm clothes slow it.
            w.Time.TotalHours = 24.0 * 10 + 2.0; // winter-ish day 11? season based on 28-day blocks; day 1-28 spring, so jump to day 100 for winter
            w.Time.TotalHours = 24.0 * 100 + 2.0;
            w.Weather.Current = WeatherKind.ColdSnap; w.Weather.Intensity = 1f; WeatherSystem.RecalculateForTests(w);
            Assert.True(w.Weather.TemperatureC < 0f, "Cold snap in winter should be freezing, was " + w.Weather.TemperatureC);
            CharacterState bare = CharacterFactory.Create("Bare", ProfessionType.Unemployed, new List<TraitType>(), true);
            bare.Equipment.Body = null; bare.Equipment.Feet = null; bare.Equipment.Head = null;
            bare.X = p.X; bare.Y = p.Y;
            CharacterState dressed = CharacterFactory.Create("Dressed", ProfessionType.Unemployed, new List<TraitType>(), true);
            dressed.Equipment.Body = InventorySystem.MakeStack("jacket", 1); dressed.X = p.X; dressed.Y = p.Y;
            float startTemp = p.Survival.BodyTemperature;
            SurvivalSystem.Tick(w, bare, 10f);
            SurvivalSystem.Tick(w, dressed, 10f);
            Assert.True(bare.Survival.BodyTemperature < startTemp - 1.5f, "Bare character should cool down quickly.");
            Assert.True(dressed.Survival.BodyTemperature > bare.Survival.BodyTemperature + 0.5f, "Clothing should insulate.");

            // Storm rain wets an exposed character; a raincoat slows wetness, visibility and movement drop.
            w.Weather.Current = WeatherKind.Storm; w.Weather.Intensity = 0.95f;
            w.Time.TotalHours = 24 * 30 + 12; WeatherSystem.RecalculateForTests(w);
            bare.Survival.Wetness = 0f; bare.Survival.BodyTemperature = 36.8f;
            dressed.Equipment.Body = InventorySystem.MakeStack("raincoat", 1); dressed.Survival.Wetness = 0f;
            SurvivalSystem.Tick(w, bare, 2f);
            SurvivalSystem.Tick(w, dressed, 2f);
            Assert.True(bare.Survival.Wetness > 25f);
            Assert.True(dressed.Survival.Wetness < bare.Survival.Wetness);
            Assert.True(WeatherSystem.GetVisibilityMultiplier(w) < 0.85f);
            Assert.True(WeatherSystem.GetHearingMultiplier(w) < 0.9f);
            Assert.True(WeatherSystem.GetMovementMultiplier(w) < 1f);
            Assert.True(WeatherSystem.GetVehicleTractionMultiplier(w) < 1f);
            Assert.True(WeatherSystem.GetFoodSpoilageMultiplier(w, false) > WeatherSystem.GetFoodSpoilageMultiplier(w, true));
            Assert.NotNull(WeatherSystem.GetForecastSummary(w));
            w.Weather.Current = WeatherKind.Fog; w.Weather.FogDensity = 0.8f;
            Assert.True(WeatherSystem.GetVisibilityMultiplier(w) < 0.7f);
        }

        /// <summary>
        /// Tests that food eating drinking spoilage and refrigeration change needs and health risk
        /// </summary>
        [Fact]
        public void Food_EatingDrinkingSpoilageAndRefrigerationChangeNeedsAndHealthRisk()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player;
            p.Survival.Hunger = 70f; p.Survival.Thirst = 80f;
            TestSupport.Give(p, "canned_beans", 2);
            ItemStack beans = p.Inventory.Items.First(i => i.ItemId == "canned_beans");
            int beansBefore = InventorySystem.CountItem(p.Inventory, "canned_beans");
            Assert.True(FoodSystem.Eat(w, p, beans));
            Assert.True(p.Survival.Hunger < 50f);
            Assert.True(p.Survival.CaloriesConsumed >= 280f);
            Assert.Equal(beansBefore - 1, InventorySystem.CountItem(p.Inventory, "canned_beans"));
            Assert.Equal(0f, p.Survival.LastMealHours, 3);

            TestSupport.Give(p, "water_bottle", 1);
            ItemStack water = p.Inventory.Items.First(i => i.ItemId == "water_bottle");
            int waterBefore = InventorySystem.CountItem(p.Inventory, "water_bottle");
            Assert.True(FoodSystem.Eat(w, p, water));
            Assert.True(p.Survival.Thirst < 40f);
            Assert.Equal(waterBefore - 1, InventorySystem.CountItem(p.Inventory, "water_bottle"));
            Assert.True(InventorySystem.HasItem(p, "empty_bottle"));
            Assert.Equal(0f, p.Survival.LastDrinkHours, 3);

            // Perishables spoil faster in summer heat than in a powered fridge.
            w.Time.TotalHours = 24 * 30 + 13; w.Weather.Current = WeatherKind.Heatwave; w.Weather.Intensity = 1f; w.Weather.ForecastDay = TimeSystem.Day(w);
            WeatherSystem.Update(w, 0.1f);
            WorldContainer fridge = TestSupport.AddContainer(w, 50, 50, ContainerKind.Fridge, "milk");
            WorldContainer shelf = TestSupport.AddContainer(w, 52, 50, ContainerKind.Shelf, "milk");
            w.Utilities.ElectricityOn = true;
            float fridgeBefore = fridge.Items[0].Freshness, shelfBefore = shelf.Items[0].Freshness;
            FoodSystem.TickWorldContainerSpoilage(w, 24f);
            Assert.True(fridge.Items[0].Freshness > shelf.Items[0].Freshness + 0.2f, "Powered fridge must slow spoilage.");
            Assert.True(shelfBefore - shelf.Items[0].Freshness > fridgeBefore - fridge.Items[0].Freshness);

            ItemStack bread = InventorySystem.MakeStack("bread", 1, 1f, 0.2f);
            Assert.Equal("Spoiled", FoodSystem.FreshnessLabel(bread));
            Assert.True(FoodSystem.GetFoodPoisoningChance(w, p, bread) > 0.5f);
            ItemStack rotten = InventorySystem.MakeStack("bread", 1, 1f, 0f);
            Assert.Equal("Rotten", FoodSystem.FreshnessLabel(rotten));
            Assert.False(FoodSystem.CanConsume(p, rotten));
            p.Inventory.Items.Add(rotten);
            Assert.False(FoodSystem.Eat(w, p, rotten));

            ItemStack dirty = InventorySystem.MakeStack("dirty_water", 1);
            ItemStack clean = InventorySystem.MakeStack("clean_water", 1);
            Assert.True(FoodSystem.GetFoodPoisoningChance(w, p, dirty) > 0.4f);
            Assert.Equal(0f, FoodSystem.GetFoodPoisoningChance(w, p, clean));
            FoodSystem.ApplyFoodPoisoning(p, 6f);
            Assert.True(p.Survival.FoodPoisoningHours >= 6f);
            Assert.True(p.Survival.Nausea >= 50f);
            float hpBefore = HealthSystem.OverallHealthPercent(p);
            SurvivalSystem.Tick(w, p, 2f);
            Assert.True(p.Survival.FoodPoisoningHours < 6f);
            Assert.True(HealthSystem.OverallHealthPercent(p) < hpBefore);
            // Cooking skill reduces food poisoning risk.
            CharacterState cook = CharacterFactory.Create("Cook", ProfessionType.Cook, new List<TraitType>(), true);
            Assert.True(FoodSystem.GetFoodPoisoningChance(w, cook, dirty) < FoodSystem.GetFoodPoisoningChance(w, p, dirty));
        }

        /// <summary>
        /// Tests that cooking boiling purifying and cooking consume ingredients and require tools
        /// </summary>
        [Fact]
        public void Cooking_BoilingPurifyingAndCookingConsumeIngredientsAndRequireTools()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player;
            TestSupport.SetSkill(p, SkillType.Cooking, 6);
            // No heat source: cannot cook raw meat.
            TestSupport.Give(p, "raw_meat", 1);
            CookingRecipe meat = FoodSystem.GetCookingRecipe("cook_meat");
            Assert.False(FoodSystem.CanCook(w, p, meat));
            TestSupport.Give(p, "lighter", 1);
            Assert.True(FoodSystem.CanCook(w, p, meat));
            Assert.True(FoodSystem.Cook(w, p, "cook_meat", out string msg));
            Assert.Equal(0, InventorySystem.CountItem(p.Inventory, "raw_meat"));
            Assert.Equal(1, InventorySystem.CountItem(p.Inventory, "cooked_meat"));
            Assert.Equal(0f, FoodSystem.GetFoodPoisoningChance(w, p, InventorySystem.MakeStack("cooked_meat", 1)));

            // Dirty water cannot be boiled without a pot, then becomes clean.
            TestSupport.Give(p, "dirty_water", 1);
            Assert.False(FoodSystem.CanCook(w, p, FoodSystem.GetCookingRecipe("boil_water")));
            TestSupport.Give(p, "cooking_pot", 1);
            Assert.True(FoodSystem.CanCook(w, p, FoodSystem.GetCookingRecipe("boil_water")));
            Assert.True(FoodSystem.Cook(w, p, "boil_water", out msg));
            Assert.Equal(0, InventorySystem.CountItem(p.Inventory, "dirty_water"));
            Assert.Equal(1, InventorySystem.CountItem(p.Inventory, "clean_water"));

            // Purification tablets need no fire or pot.
            CharacterState p2 = CharacterFactory.Create("P2", ProfessionType.Unemployed, new List<TraitType>(), true);
            p2.X = p.X; p2.Y = p.Y; w.Player = p2;
            TestSupport.Give(p2, "dirty_water", 1); TestSupport.Give(p2, "purification_tablets", 1);
            Assert.True(FoodSystem.CanCook(w, p2, FoodSystem.GetCookingRecipe("pure_water")));
            Assert.True(FoodSystem.Cook(w, p2, "pure_water", out msg));
            Assert.Equal(1, InventorySystem.CountItem(p2.Inventory, "clean_water"));
            Assert.Equal(0, InventorySystem.CountItem(p2.Inventory, "purification_tablets"));

            // Hot soup needs both clean water and canned soup plus heat and pot.
            TestSupport.Give(p2, "canned_soup", 1); TestSupport.Give(p2, "lighter", 1); TestSupport.Give(p2, "cooking_pot", 1);
            TestSupport.Give(p2, "clean_water", 1);
            Assert.True(FoodSystem.CanCook(w, p2, FoodSystem.GetCookingRecipe("hot_soup")));
            Assert.True(FoodSystem.Cook(w, p2, "hot_soup", out msg));
            Assert.True(InventorySystem.HasItem(p2, "soup_hot"));
            Assert.True(p2.Skills.Level(SkillType.Cooking) >= 1 || p2.Skills.Experience(SkillType.Cooking) > 0f);
        }

        /// <summary>
        /// Tests that utilities grid collapse generators fridges and water collection work
        /// </summary>
        [Fact]
        public void Utilities_GridCollapseGeneratorsFridgesAndWaterCollectionWork()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player;
            w.Utilities.ScheduledPowerOutHours = (float)w.Time.TotalHours + 0.5f;
            w.Utilities.ScheduledWaterOutHours = (float)w.Time.TotalHours + 0.7f;
            TimeSystem.AdvanceHours(w, 0.2); UtilitiesSystem.Update(w, 0.2f, 0f);
            Assert.True(w.Utilities.ElectricityOn); Assert.True(w.Utilities.WaterOn);
            TimeSystem.AdvanceHours(w, 0.4); UtilitiesSystem.Update(w, 0.4f, 0f);
            Assert.True(w.Utilities.PowerGridFailed); Assert.False(w.Utilities.ElectricityOn);
            TimeSystem.AdvanceHours(w, 0.2); UtilitiesSystem.Update(w, 0.2f, 0f);
            Assert.True(w.Utilities.WaterGridFailed); Assert.False(w.Utilities.WaterOn);

            // A fuelled generator restores local power and runs until it burns its fuel.
            GeneratorState gen = UtilitiesSystem.AddGenerator(w, 40, 40, -1, true, 2f);
            Assert.False(UtilitiesSystem.HasPowerAtTile(w, 40, 40));
            Assert.True(UtilitiesSystem.ToggleGenerator(w, gen));
            Assert.True(UtilitiesSystem.HasPowerAtTile(w, 40, 40));
            Assert.False(UtilitiesSystem.HasPowerAtTile(w, 60, 60));
            WorldContainer fridge = TestSupport.AddContainer(w, 41, 40, ContainerKind.Fridge, "milk");
            fridge.Items[0].Freshness = 1f;
            FoodSystem.TickWorldContainerSpoilage(w, 10f);
            Assert.True(fridge.Items[0].Freshness > 0.8f);
            UtilitiesSystem.Update(w, 12f, 0f);
            Assert.False(gen.Running);
            Assert.Equal(0f, gen.FuelLiters, 3);
            Assert.False(UtilitiesSystem.HasPowerAtTile(w, 40, 40));
            // Refuelling brings it back online.
            TestSupport.Give(p, "fuel_can", 1);
            p.X = TestSupport.Px(40); p.Y = TestSupport.Px(40);
            Assert.True(VehicleSystem.RefuelGenerator(w, p, gen, null));
            Assert.True(UtilitiesSystem.ToggleGenerator(w, gen));

            // Rain collector gathers dirty water during a storm; filling requires an empty bottle.
            w.Weather.Current = WeatherKind.Storm; w.Weather.Intensity = 0.95f; WeatherSystem.RecalculateForTests(w);
            WaterCollectorState collector = UtilitiesSystem.AddWaterCollector(w, 45, 45, true);
            UtilitiesSystem.Update(w, 3f, 0f);
            Assert.True(collector.WaterLiters > 1f);
            Assert.False(collector.Clean);
            TestSupport.Give(p, "empty_bottle", 2);
            p.X = TestSupport.Px(45); p.Y = TestSupport.Px(45);
            Assert.Equal(1, UtilitiesSystem.CollectWaterFromCollector(w, p, collector));
            Assert.True(InventorySystem.HasItem(p, "dirty_water"));
            // A sink only works while mains water is running.
            Tile sink = w.TileAt(46, 45); sink.Kind = TileKind.Furniture; sink.Prop = PropKind.Sink;
            Assert.False(UtilitiesSystem.FillBottleAtSink(w, p));
            w.Utilities.WaterOn = true; w.Utilities.WaterGridFailed = false;
            p.X = TestSupport.Px(45); p.Y = TestSupport.Px(45);
            Assert.True(UtilitiesSystem.FillBottleAtSink(w, p));
            Assert.True(InventorySystem.HasItem(p, "water_bottle"));
            Assert.Equal(1, InventorySystem.CountItem(p.Inventory, "empty_bottle"));
            // A pond can be used to fill a bottle even when taps are dry.
            w.Utilities.WaterOn = false;
            TestSupport.SetTile(w, 43, 45, TileKind.Water);
            p.X = TestSupport.Px(44); p.Y = TestSupport.Px(45);
            Assert.True(UtilitiesSystem.IsAdjacentToWater(w, 44, 45, 2.2f));
            Assert.Equal(1, UtilitiesSystem.FillBottleFromEnvironment(w, p));
        }
    }
}
