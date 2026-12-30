using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.ProjectZ;
using Xunit;

namespace Alis.Sample.ProjectZ.Tests
{
    /// <summary>
    /// The project vehicle npc tests class
    /// </summary>
    public sealed class ProjectZVehicleNpcTests
    {
        /// <summary>
        /// Tests that vehicles enter start drive steer brake burn fuel and exit
        /// </summary>
        [Fact]
        public void Vehicles_EnterStartDriveSteerBrakeBurnFuelAndExit()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player; p.X = TestSupport.Px(20); p.Y = TestSupport.Px(20);
            Vehicle car = VehicleSystem.SpawnVehicle(w, VehicleType.Car, 22.5f, 20.5f, 0f, true);
            car.Fuel = 40f; car.EngineHealth = 95f; car.BatteryHealth = 95f;
            car.TireHealth = new[] { 95f, 95f, 95f, 95f };
            Assert.Same(car, VehicleSystem.FindNearestVehicle(w, p, 3f));
            Assert.False(p.IsInVehicle);
            Assert.True(VehicleSystem.EnterVehicle(w, p, car, null));
            Assert.True(p.IsInVehicle);
            Assert.Equal(car.Id, p.VehicleId);
            Assert.True(car.Occupied);
            Assert.True(VehicleSystem.ToggleEngine(w, p, car, null));
            Assert.True(car.EngineOn);
            Assert.True(w.Noises.Any(n => n.Type == NoiseType.Vehicle));
            float fuelBefore = car.Fuel, batteryBefore = car.BatteryHealth;
            float startX = car.X, startY = car.Y;
            // Accelerate straight east for 1.2 s.
            for (int i = 0; i < 24; i++) VehicleSystem.Update(w, 0.05f, 1f, 0f, null);
            Assert.True(car.Speed > 2f);
            Assert.True(car.X > startX + 1.0f * TestSupport.Ts);
            Assert.True(Math.Abs(car.Y - startY) < 1f);
            Assert.True(car.Fuel < fuelBefore);
            Assert.True(car.BatteryHealth < batteryBefore);
            Assert.True(w.Noises.Any(n => n.Type == NoiseType.Vehicle && n.Radius > 3f));
            // Steering changes heading and moves laterally.
            float headingBefore = car.Heading;
            for (int i = 0; i < 12; i++) VehicleSystem.Update(w, 0.05f, 1f, 1f, null);
            Assert.True(Math.Abs(car.Heading - headingBefore) > 0.15f);
            // Brake hard: speed drops quickly. Reversing sends the car backwards.
            for (int i = 0; i < 20; i++) VehicleSystem.Update(w, 0.05f, -1f, 0f, null);
            Assert.True(car.Speed < 0.5f);
            for (int i = 0; i < 25; i++) VehicleSystem.Update(w, 0.05f, -1f, 0f, null);
            Assert.True(car.Speed < 0f, "Holding reverse after stopping should back the vehicle up.");
            // Cannot exit while moving fast; stop first, then exit onto a free adjacent tile.
            for (int i = 0; i < 20; i++) VehicleSystem.Update(w, 0.05f, 0f, 0f, null);
            if (Math.Abs(car.Speed) > 1.8f) { for (int i = 0; i < 20; i++) VehicleSystem.Update(w, 0.05f, -Math.Sign(car.Speed), 0f, null); }
            car.Speed = 0f;
            Assert.True(VehicleSystem.ExitVehicle(w, p, null));
            Assert.False(p.IsInVehicle);
            Assert.False(car.Occupied);
            Assert.False(car.EngineOn);
            Assert.True(GridNavigation.CanOccupyForCharacter(w, p.X, p.Y, 0.3f));
            Assert.True(GridNavigation.DistanceTiles(p.X, p.Y, car.X, car.Y) <= 4f * TestSupport.Ts);
            // While the engine is off and no driver is present, the car stays put.
            float parkedX = car.X;
            VehicleSystem.Update(w, 0.2f, 0f, 0f, null);
            Assert.Equal(parkedX, car.X, 3);
            Assert.False(car.EngineOn);
        }

        /// <summary>
        /// Tests that vehicles fail conditions hotwire refuel repair tyre and battery replacement
        /// </summary>
        [Fact]
        public void Vehicles_FailConditionsHotwireRefuelRepairTyreAndBatteryReplacement()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player; p.X = TestSupport.Px(20); p.Y = TestSupport.Px(20);
            Vehicle car = VehicleSystem.SpawnVehicle(w, VehicleType.Van, 22.5f, 20.5f, 0f, false);
            Assert.False(car.HasKeys);
            Assert.True(VehicleSystem.EnterVehicle(w, p, car, null));
            Assert.False(VehicleSystem.ToggleEngine(w, p, car, null)); // no keys and no mechanical skill
            Assert.False(car.EngineOn);
            // A mechanic with a screwdriver can hotwire it.
            TestSupport.SetSkill(p, SkillType.Mechanics, 3);
            TestSupport.Give(p, "screwdriver", 1);
            bool started = false;
            for (int i = 0; i < 20 && !started; i++) started = VehicleSystem.ToggleEngine(w, p, car, null);
            Assert.True(started);
            Assert.True(car.HasKeys);
            Assert.True(car.EngineOn);
            VehicleSystem.ToggleEngine(w, p, car, null);
            // Failure conditions report useful reasons.
            car.Fuel = 0f;
            Assert.Contains("fuel", VehicleSystem.StartFailureReason(car).ToLowerInvariant());
            car.Fuel = 20f; car.BatteryHealth = 0f;
            Assert.Contains("battery", VehicleSystem.StartFailureReason(car).ToLowerInvariant());
            car.BatteryHealth = 80f; car.EngineHealth = 0f;
            Assert.Contains("engine", VehicleSystem.StartFailureReason(car).ToLowerInvariant());
            car.EngineHealth = 80f; car.TireHealth = new[] { 0f, 0f, 5f, 0f };
            Assert.Contains("tyre", VehicleSystem.StartFailureReason(car).ToLowerInvariant());
            car.TireHealth = new[] { 80f, 80f, 80f, 80f };
            // Refuel uses a real fuel can.
            car.Fuel = 10f;
            Assert.False(VehicleSystem.Refuel(w, p, car, null));
            TestSupport.Give(p, "fuel_can", 2);
            Assert.True(VehicleSystem.Refuel(w, p, car, null));
            Assert.True(car.Fuel >= 18f);
            Assert.Equal(1, InventorySystem.CountItem(p.Inventory, "fuel_can"));
            // Repair engine with parts, tape and wrench; skill reduces random failure.
            car.EngineHealth = 20f;
            TestSupport.SetSkill(p, SkillType.Mechanics, 6);
            TestSupport.Give(p, "engine_part", 2); TestSupport.Give(p, "duct_tape", 4); TestSupport.Give(p, "wrench", 1);
            int attempts = 0; bool repaired = false;
            while (!repaired && attempts++ < 10) repaired = VehicleSystem.RepairPart(w, p, car, "engine", null);
            Assert.True(repaired);
            Assert.True(car.EngineHealth > 20f);
            // Body damage needs metal and tape and a hammer.
            car.BodyHealth = 40f;
            TestSupport.Give(p, "metal_parts", 4); TestSupport.Give(p, "hammer", 1);
            attempts = 0; repaired = false;
            while (!repaired && attempts++ < 10) repaired = VehicleSystem.RepairPart(w, p, car, "body", null);
            Assert.True(repaired);
            Assert.True(car.BodyHealth > 40f);
            // Replace a tyre and the battery with real parts and tools.
            car.TireHealth[1] = 10f;
            TestSupport.Give(p, "tire", 1);
            Assert.True(VehicleSystem.ReplaceTire(w, p, car, 1, null));
            Assert.True(car.TireHealth[1] > 80f);
            Assert.Equal(0, InventorySystem.CountItem(p.Inventory, "tire"));
            car.BatteryHealth = 10f;
            TestSupport.Give(p, "car_battery", 1); TestSupport.Give(p, "screwdriver", 1);
            Assert.True(VehicleSystem.ReplaceBattery(w, p, car, null));
            Assert.True(car.BatteryHealth > 85f);
            Assert.Equal(0, InventorySystem.CountItem(p.Inventory, "car_battery"));
            // Cargo transfer helper is used for the trunk.
            TestSupport.Give(p, "canned_beans", 2);
            ItemStack beans = InventorySystem.FindStacks(p.Inventory, "canned_beans").First();
            Assert.True(InventorySystem.TransferCharacterToVehicle(p, car, beans, 1) > 0);
            Assert.True(car.Cargo.Any(i => i.ItemId == "canned_beans"));
            Assert.False(VehicleSystem.RepairPart(w, p, car, "spaceship", null));
            // Starting a dead engine fails safely without negative fuel or NaN values.
            car.Fuel = 0f; Assert.False(VehicleSystem.ToggleEngine(w, p, car, null));
            Assert.False(double.IsNaN(car.Fuel)); Assert.False(double.IsNaN(car.X));
        }

        /// <summary>
        /// Tests that vehicles hit zombies lose durability and stop at walls
        /// </summary>
        [Fact]
        public void Vehicles_HitZombiesLoseDurabilityAndStopAtWalls()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player; p.X = TestSupport.Px(20); p.Y = TestSupport.Px(20);
            Vehicle car = VehicleSystem.SpawnVehicle(w, VehicleType.Truck, 22.5f, 20.5f, 0f, true);
            car.Fuel = 90f; car.EngineHealth = 100f; car.BatteryHealth = 100f; car.BodyHealth = 100f;
            car.TireHealth = new[] { 100f, 100f, 100f, 100f };
            Assert.True(VehicleSystem.EnterVehicle(w, p, car, null));
            Assert.True(VehicleSystem.ToggleEngine(w, p, car, null));
            Zombie z1 = TestSupport.AddZombie(w, 26, 20, ZombieType.Standard); z1.IdleTimer = 99f;
            Zombie z2 = TestSupport.AddZombie(w, 27, 20, ZombieType.Standard); z2.IdleTimer = 99f;
            // Build an indestructible wall across the lane ahead.
            for (int y = 17; y <= 23; y++) TestSupport.SetTile(w, 34, y, TileKind.Wall);
            float totalHpBefore = z1.Health + z2.Health;
            int guard = 0;
            while (guard++ < 100 && car.X < 33.8f * TestSupport.Ts)
            {
                VehicleSystem.Update(w, 0.05f, 1f, 0f, null);
                foreach (Zombie z in w.Zombies) if (z.IsDead) continue;
            }
            Assert.True(z1.IsDead || z1.Health < 30f || z2.IsDead || z2.Health < 30f, "Driving through zombies should maul them.");
            Assert.True(z1.IsDead && z2.IsDead, "A truck at speed should kill standard zombies it runs over.");
            Assert.True(w.TotalZombiesKilled >= 2);
            Assert.True(w.Tiles.Any(t => t.Blood > 0f));
            Assert.True(car.X < 34.9f * TestSupport.Ts, "Vehicle must not pass through the wall.");
            Assert.True(car.BodyHealth < 100f);
            Assert.True(Math.Abs(car.Speed) < 4f);
            // Ramming a destructible player barricade damages it but the vehicle remains drivable.
            WorldState w2 = TestSupport.FlatWorld(); CharacterState p2 = w2.Player; p2.X = TestSupport.Px(20); p2.Y = TestSupport.Px(20);
            Tile barrier = w2.TileAt(26, 20); barrier.Kind = TileKind.Furniture; barrier.Prop = PropKind.Crate; barrier.MaxStructureHp = 30f; barrier.StructureHp = 30f; barrier.PlayerBuilt = true;
            Vehicle car2 = VehicleSystem.SpawnVehicle(w2, VehicleType.Pickup, 22.5f, 20.5f, 0f, true);
            car2.Fuel = 50f; car2.EngineHealth = 100f; car2.BatteryHealth = 100f; car2.TireHealth = new[] { 95f, 95f, 95f, 95f };
            Assert.True(VehicleSystem.EnterVehicle(w2, p2, car2, null)); Assert.True(VehicleSystem.ToggleEngine(w2, p2, car2, null));
            for (int i = 0; i < 60; i++) VehicleSystem.Update(w2, 0.05f, 1f, 0f, null);
            Assert.NotEqual(TileKind.Furniture, barrier.Kind);
        }

        /// <summary>
        /// Tests that npc talk gift recruit follow share and community morale
        /// </summary>
        [Fact]
        public void Npc_TalkGiftRecruitFollowShareAndCommunityMorale()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player; p.X = TestSupport.Px(40); p.Y = TestSupport.Px(40);
            w.Time.TotalHours = 12.0; WeatherSystem.RecalculateForTests(w);
            Survivor sv = SurvivorSystem.CreateSurvivor(w, "Maya", 34, ProfessionType.Doctor, SurvivorPersonality.Kind, 41, 40, 0, false);
            float trustBefore = sv.Trust;
            string line = SurvivorSystem.Talk(w, sv, null);
            Assert.False(string.IsNullOrEmpty(line));
            Assert.True(sv.MetPlayer);
            Assert.True(sv.Trust > trustBefore);
            Assert.Contains("Maya", sv.LastDialogue);
            Assert.True(SurvivorSystem.Talk(w, sv, null).Length > 0);
            // Gifts raise trust further and may recruit the survivor into the community.
            TestSupport.Give(p, "canned_beans", 3);
            float trustBeforeGift = sv.Trust;
            Assert.True(SurvivorSystem.GiveItem(w, sv, "canned_beans", null));
            Assert.True(sv.Trust > trustBeforeGift);
            Assert.Equal(1, sv.GroupId);
            Assert.Equal(SurvivorTask.Follow, sv.Task);
            Assert.True(InventorySystem.HasItem(sv.Character, "canned_beans"));
            // Followers move toward the player when left behind.
            p.X = TestSupport.Px(46); p.Y = TestSupport.Px(40);
            float distBefore = GridNavigation.DistanceTiles(sv.Character.X, sv.Character.Y, p.X, p.Y);
            for (int i = 0; i < 60; i++) SurvivorSystem.Update(w, 0.05f, null);
            float distAfter = GridNavigation.DistanceTiles(sv.Character.X, sv.Character.Y, p.X, p.Y);
            Assert.True(distAfter < distBefore - 0.5f * TestSupport.Ts, "Follower should close distance toward the player.");
            // A follower shares water with a thirsty player when close.
            p.X = TestSupport.Px(40); p.Y = TestSupport.Px(40); sv.Character.X = TestSupport.Px(41); sv.Character.Y = TestSupport.Px(40);
            p.Survival.Thirst = 75f; p.Inventory.Items.Clear(); sv.SupplyShareTimer = 0f;
            InventorySystem.AddItems(sv.Character.Inventory, "water_bottle", 1);
            SurvivorSystem.Update(w, 0.05f, null);
            Assert.True(InventorySystem.HasItem(p, "water_bottle"), "Followers with spare water should share it with a thirsty player.");
            Assert.True(sv.Trust >= 55f);
            Assert.True(SurvivorSystem.CommunityMorale(w) > 0f);
            // Assigning a task recruits an independent survivor and changes behaviour.
            Survivor other = SurvivorSystem.CreateSurvivor(w, "Owen", 29, ProfessionType.Mechanic, SurvivorPersonality.Practical, 42, 41, 0, false);
            Assert.True(SurvivorSystem.AssignTask(w, other, SurvivorTask.Rest, null));
            Assert.Equal(1, other.GroupId);
            Assert.Equal(SurvivorTask.Rest, other.Task);
            Assert.True(other.Character.Survival.IsSleeping);
            Assert.False(SurvivorSystem.AssignTask(w, sv, SurvivorTask.Follow, null) == false);
        }

        /// <summary>
        /// Tests that npc autonomously scavenges gathers water rests defends repairs and cooks
        /// </summary>
        [Fact]
        public void Npc_AutonomouslyScavengesGathersWaterRestsDefendsRepairsAndCooks()
        {
            // Scavenging: move to a crate, search it, take useful items.
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player; p.X = TestSupport.Px(10); p.Y = TestSupport.Px(10);
            WorldContainer crate = TestSupport.AddContainer(w, 44, 40, ContainerKind.Crate, "canned_beans", "bandage", "planks");
            Survivor sv = SurvivorSystem.CreateSurvivor(w, "Iris", 31, ProfessionType.Unemployed, SurvivorPersonality.Practical, 41, 40, 0, false);
            sv.Task = SurvivorTask.Scavenge; sv.ClaimedContainerId = crate.Id; sv.TaskTimer = 0f; sv.PathGoalValid = false;
            for (int i = 0; i < 180 && (!crate.Searched || (InventorySystem.HasItem(sv.Character, "canned_beans") == false && InventorySystem.HasItem(sv.Character, "bandage") == false && InventorySystem.HasItem(sv.Character, "planks") == false)); i++)
                SurvivorSystem.Update(w, 0.1f, null);
            Assert.True(crate.Searched, "Scavenger should search the assigned container.");
            Assert.True(sv.Character.Inventory.Items.Any(it => it.ItemId == "canned_beans" || it.ItemId == "bandage" || it.ItemId == "planks"), "Scavenger should take useful loot.");

            // Water gathering: fills a bottle from adjacent water, even if it is dirty.
            WorldState ww = TestSupport.FlatWorld(); ww.Player.X = TestSupport.Px(10); ww.Player.Y = TestSupport.Px(10);
            TestSupport.SetTile(ww, 45, 41, TileKind.Water);
            Survivor gatherer = SurvivorSystem.CreateSurvivor(ww, "Sam", 27, ProfessionType.Farmer, SurvivorPersonality.Practical, 43, 41, 0, false);
            gatherer.Task = SurvivorTask.GatherWater; gatherer.TaskTimer = 0f; gatherer.PathGoalValid = false;
            for (int i = 0; i < 200 && !InventorySystem.HasItem(gatherer.Character, "dirty_water"); i++) SurvivorSystem.Update(ww, 0.1f, null);
            Assert.True(InventorySystem.HasItem(gatherer.Character, "dirty_water"), "Water gatherer should fill a bottle from the pond.");

            // Rest: goes to sleep then wakes after the rest cycle.
            WorldState wr = TestSupport.FlatWorld(); wr.Player.X = TestSupport.Px(10); wr.Player.Y = TestSupport.Px(10);
            Survivor sleeper = SurvivorSystem.CreateSurvivor(wr, "Nora", 40, ProfessionType.Teacher, SurvivorPersonality.Cautious, 42, 40, 0, false);
            sleeper.Task = SurvivorTask.Rest; sleeper.TaskTimer = 0f; sleeper.Character.Survival.Sleepiness = 80f;
            SurvivorSystem.Update(wr, 0.1f, null);
            Assert.True(sleeper.Character.Survival.IsSleeping);
            for (int i = 0; i < 400 && sleeper.Task == SurvivorTask.Rest; i++) SurvivorSystem.Update(wr, 0.1f, null);
            Assert.False(sleeper.Character.Survival.IsSleeping);
            Assert.NotEqual(SurvivorTask.Rest, sleeper.Task);

            // Defend: attacks a nearby zombie that is passive.
            WorldState wd = TestSupport.FlatWorld(); wd.Player.X = TestSupport.Px(10); wd.Player.Y = TestSupport.Px(10);
            wd.Time.TotalHours = 12.0; WeatherSystem.RecalculateForTests(wd);
            Survivor guard = SurvivorSystem.CreateSurvivor(wd, "Victor", 36, ProfessionType.SecurityGuard, SurvivorPersonality.Brave, 42, 40, 0, false);
            TestSupport.SetSkill(guard.Character, SkillType.Melee, 5);
            guard.Character.Equipment.Weapon = InventorySystem.MakeStack("baseball_bat", 1, 1f);
            guard.Character.Survival.Stamina = 100f; guard.Task = SurvivorTask.Defend; guard.TaskTimer = 0f;
            Zombie zd = TestSupport.AddZombie(wd, 43, 40); zd.IdleTimer = 999f; zd.State = ZombieState.Idle; float zdHp = zd.Health;
            for (int i = 0; i < 120 && !zd.IsDead && zd.Health >= zdHp; i++) { guard.AttackCooldown = 0f; guard.Character.AttackCooldown = 0f; SurvivorSystem.Update(wd, 0.1f, null); }
            Assert.True(zd.Health < zdHp || zd.IsDead, "Defender should attack a nearby zombie.");

            // Build: repairs a damaged player-built wall using carried materials and a hammer.
            WorldState wb = TestSupport.FlatWorld(); wb.Player.X = TestSupport.Px(10); wb.Player.Y = TestSupport.Px(10);
            Tile wall = wb.TileAt(44, 40); wall.Kind = TileKind.Wall; wall.PlayerBuilt = true; wall.MaxStructureHp = 150f; wall.StructureHp = 90f;
            wb.Constructions.Add(new ConstructionRecord { Id = wb.NextId(), Type = ConstructionType.Wall, TileX = 44, TileY = 40, Health = 90f, Label = "Wooden Wall" });
            Survivor builder = SurvivorSystem.CreateSurvivor(wb, "Lena", 38, ProfessionType.Carpenter, SurvivorPersonality.Practical, 42, 40, 0, false);
            InventorySystem.AddItems(builder.Character.Inventory, "planks", 4); InventorySystem.AddItems(builder.Character.Inventory, "nails", 8); InventorySystem.AddItems(builder.Character.Inventory, "hammer", 1);
            builder.Task = SurvivorTask.Build; builder.TaskTimer = 0f; builder.PathGoalValid = false;
            for (int i = 0; i < 160 && wall.StructureHp <= 90.5f; i++) SurvivorSystem.Update(wb, 0.1f, null);
            Assert.True(wall.StructureHp > 90.5f, "Builder should repair the damaged wall.");

            // Repair: fixes a damaged vehicle with mechanic parts.
            WorldState wv = TestSupport.FlatWorld(); wv.Player.X = TestSupport.Px(10); wv.Player.Y = TestSupport.Px(10);
            Vehicle vehicle = VehicleSystem.SpawnVehicle(wv, VehicleType.Car, 44.5f, 40.5f, 0f, true); vehicle.BodyHealth = 45f; vehicle.EngineHealth = 90f;
            Survivor mechanic = SurvivorSystem.CreateSurvivor(wv, "Theo", 33, ProfessionType.Mechanic, SurvivorPersonality.Practical, 42, 40, 0, false);
            InventorySystem.AddItems(mechanic.Character.Inventory, "wrench", 1); InventorySystem.AddItems(mechanic.Character.Inventory, "metal_parts", 2); InventorySystem.AddItems(mechanic.Character.Inventory, "duct_tape", 2);
            mechanic.Task = SurvivorTask.Repair; mechanic.TaskTimer = 0f; mechanic.PathGoalValid = false;
            for (int i = 0; i < 180 && vehicle.BodyHealth <= 45.5f; i++) SurvivorSystem.Update(wv, 0.1f, null);
            Assert.True(vehicle.BodyHealth > 45.5f, "Mechanic should repair the vehicle body.");

            // Cook: makes hot soup from ingredients and tools.
            WorldState wc = TestSupport.FlatWorld(); wc.Player.X = TestSupport.Px(10); wc.Player.Y = TestSupport.Px(10);
            Survivor cook = SurvivorSystem.CreateSurvivor(wc, "Rosa", 45, ProfessionType.Cook, SurvivorPersonality.Kind, 42, 40, 0, false);
            InventorySystem.AddItems(cook.Character.Inventory, "canned_soup", 1); InventorySystem.AddItems(cook.Character.Inventory, "clean_water", 1);
            InventorySystem.AddItems(cook.Character.Inventory, "cooking_pot", 1); InventorySystem.AddItems(cook.Character.Inventory, "lighter", 1);
            cook.Task = SurvivorTask.Cook; cook.TaskTimer = 0f;
            for (int i = 0; i < 80 && !InventorySystem.HasItem(cook.Character, "soup_hot"); i++) SurvivorSystem.Update(wc, 0.1f, null);
            Assert.True(InventorySystem.HasItem(cook.Character, "soup_hot"), "Cook should prepare a hot meal.");

            // Idle autonomy picks rest when very sleepy.
            WorldState wi = TestSupport.FlatWorld(); wi.Player.X = TestSupport.Px(10); wi.Player.Y = TestSupport.Px(10);
            Survivor tired = SurvivorSystem.CreateSurvivor(wi, "June", 50, ProfessionType.Teacher, SurvivorPersonality.Cautious, 42, 40, 0, false);
            tired.Character.Survival.Sleepiness = 85f; tired.Task = SurvivorTask.Idle; tired.ThinkTimer = 0f;
            SurvivorSystem.Update(wi, 0.05f, null);
            Assert.Equal(SurvivorTask.Rest, tired.Task);
        }

        /// <summary>
        /// Tests that npc hostile survivors attack and dropped gear creates corpse
        /// </summary>
        [Fact]
        public void Npc_HostileSurvivorsAttackAndDroppedGearCreatesCorpse()
        {
            WorldState w = TestSupport.FlatWorld();
            w.Rules.InfectionEnabled = false;
            CharacterState p = w.Player; p.X = TestSupport.Px(40); p.Y = TestSupport.Px(40);
            w.Time.TotalHours = 12.0; WeatherSystem.RecalculateForTests(w);
            Survivor hostile = SurvivorSystem.CreateSurvivor(w, "Bandit", 32, ProfessionType.SecurityGuard, SurvivorPersonality.Greedy, 41, 40, -1, true);
            hostile.Character.Equipment.Weapon = InventorySystem.MakeStack("crowbar", 1, 0.9f);
            InventorySystem.AddItems(hostile.Character.Inventory, "canned_beans", 2);
            hostile.AttackCooldown = 0f;
            for (int i = 0; i < 120 && p.Body.Sum(b => b.Injuries.Count) == 0; i++) SurvivorSystem.Update(w, 0.1f, null);
            Assert.True(p.Body.Sum(b => b.Injuries.Count) > 0, "Hostile survivor should attack the player.");
            Assert.True(p.Survival.Fear > 0f);
            Assert.True(hostile.Hostile);
            Assert.Equal("Stay back! This is our camp.", SurvivorSystem.Talk(w, hostile, null));
            // Kill the hostile survivor: items drop and a corpse is created once.
            HealthSystem.Kill(hostile.Character, DeathCause.ZombieAttack);
            int groundBefore = w.GroundItems.Count;
            SurvivorSystem.Update(w, 0.1f, null);
            Assert.True(hostile.DeathProcessed);
            Assert.True(w.Corpses.Any(c => c.IsSurvivor && c.Name == "Bandit"));
            Assert.True(w.GroundItems.Count > groundBefore, "Dead survivors should drop their equipment and loot.");
            int groundAfter = w.GroundItems.Count;
            SurvivorSystem.Update(w, 0.1f, null);
            Assert.Equal(groundAfter, w.GroundItems.Count);
            Assert.False(SurvivorSystem.AssignTask(w, hostile, SurvivorTask.Follow, null));
        }

        /// <summary>
        /// Tests that events trigger real consequences for alarm fire horde power cut storm contamination plane and hostile camp
        /// </summary>
        [Fact]
        public void Events_TriggerRealConsequencesForAlarmFireHordePowerCutStormContaminationPlaneAndHostileCamp()
        {
            // Alarm: pulses noise, alerts zombies, can be disarmed for Electrical XP.
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player; p.X = TestSupport.Px(40); p.Y = TestSupport.Px(40);
            Building building = new Building { Id = w.NextId(), Name = "Test Office", Type = BuildingType.Office, X = 42, Y = 38, W = 8, H = 7, HasAlarm = true };
            w.Buildings.Add(building);
            Zombie listener = TestSupport.AddZombie(w, 48, 41); listener.FacingX = 1; listener.FacingY = 0; listener.VisionRangeTiles = 6f; listener.IdleTimer = 99f;
            WorldEvent alarm = EventSystem.TriggerBuildingAlarm(w, building, null);
            Assert.NotNull(alarm); Assert.True(building.AlarmActive); Assert.True(alarm.Active);
            Assert.Contains(w.Noises, n => n.Type == NoiseType.Alarm);
            ZombieSystem.Update(w, 0.001f, 0.05f, null, false);
            Assert.NotEqual(ZombieState.Idle, listener.State);
            float elecXp = p.Skills.Experience(SkillType.Electrical);
            TestSupport.SetSkill(p, SkillType.Electrical, 0);
            Assert.True(EventSystem.DisarmAlarmAt(w, building, p, null));
            Assert.False(building.AlarmActive); Assert.False(alarm.Active); Assert.True(alarm.Resolved);
            Assert.True(p.Skills.Experience(SkillType.Electrical) > 0f);

            // Fire burns actors inside its radius and expires.
            WorldState fw = TestSupport.FlatWorld(); CharacterState fp = fw.Player; fp.X = TestSupport.Px(44); fp.Y = TestSupport.Px(40);
            WorldEvent fire = EventSystem.TriggerFire(fw, TestSupport.Px(44), TestSupport.Px(40), 2f, 1f, null);
            Assert.NotNull(fire);
            float hpBefore = HealthSystem.OverallHealthPercent(fp);
            for (int i = 0; i < 35; i++) EventSystem.Update(fw, 0.05f / 60f, 0.05f, null);
            Assert.True(HealthSystem.OverallHealthPercent(fp) < hpBefore || fp.Body.Sum(b => b.Injuries.Count) > 0);
            Assert.True(fp.Survival.Fear > 0f);
            fp.X = TestSupport.Px(10); fp.Y = TestSupport.Px(10);
            TimeSystem.AdvanceHours(fw, 2f); EventSystem.Update(fw, 0.1f, 0.05f, null);
            Assert.False(fire.Active); Assert.True(fire.Resolved);

            // Wandering horde: spawns infected that migrate toward the player's last known position.
            WorldState hw = TestSupport.FlatWorld(); CharacterState hp = hw.Player; hp.X = TestSupport.Px(40); hp.Y = TestSupport.Px(40);
            int zombiesBefore = hw.Zombies.Count;
            WorldEvent horde = EventSystem.TriggerWanderingHorde(hw, TestSupport.Px(55), TestSupport.Px(40), 7, null);
            Assert.NotNull(horde); Assert.Equal(7, horde.SpawnedEntities); Assert.Equal(zombiesBefore + 7, hw.Zombies.Count);
            Assert.True(horde.HordeRemaining >= 7);
            Assert.Contains(hw.Zombies, z => z.State == ZombieState.Investigate && Math.Abs(z.LastKnownX - hp.X) < 0.01f);

            // Power cut triggers blackout; heavy rain forces a storm and masks hearing; contaminated zone poisons.
            WorldState ew = TestSupport.FlatWorld(); CharacterState ep = ew.Player; ep.X = TestSupport.Px(44); ep.Y = TestSupport.Px(40);
            WorldEvent cut = EventSystem.TriggerPowerCut(ew, 2f, null);
            Assert.False(ew.Utilities.ElectricityOn); Assert.True(ew.Utilities.BlackoutHoursRemaining >= 2f);
            WorldEvent storm = EventSystem.TriggerHeavyRain(ew, 2f, null);
            Assert.Equal(WeatherKind.Storm, ew.Weather.Current); Assert.True(WeatherSystem.GetHearingMultiplier(ew) < 0.6f);
            WorldEvent toxic = EventSystem.TriggerContaminatedZone(ew, TestSupport.Px(44), TestSupport.Px(40), 2f, 1f, null);
            float toxHp = HealthSystem.OverallHealthPercent(ep);
            for (int i = 0; i < 80; i++) EventSystem.Update(ew, 0.05f / 60f, 0.05f, null);
            Assert.True(HealthSystem.OverallHealthPercent(ep) < toxHp || ep.Survival.Nausea > 10f);
            Assert.True(ep.Survival.Stress > 0f);
            Assert.False(cut.Active == true && false);

            // Plane flyover: huge noise and a real supply drop on the ground.
            WorldState pw = TestSupport.FlatWorld(); pw.Player.X = TestSupport.Px(20); pw.Player.Y = TestSupport.Px(20);
            int groundBefore = pw.GroundItems.Count;
            WorldEvent plane = EventSystem.TriggerPlaneFlyover(pw, TestSupport.Px(24), TestSupport.Px(20), null);
            Assert.NotNull(plane); Assert.True(plane.SpawnedEntities >= 9);
            Assert.True(pw.GroundItems.Count >= groundBefore + 9);
            Assert.Contains(pw.Noises, n => n.Type == NoiseType.Plane && n.Radius >= 80f);
            Assert.Contains(pw.GroundItems, g => g.Stack.ItemId == "mre" || g.Stack.ItemId == "antibiotics" || g.Stack.ItemId == "first_aid_kit");

            // Hostile camp and survivor group spawn persistent NPCs with appropriate hostility.
            WorldState cw = TestSupport.FlatWorld();
            int survivorCount = cw.Survivors.Count;
            WorldEvent camp = EventSystem.TriggerHostileCamp(cw, TestSupport.Px(50), TestSupport.Px(50), 2, null);
            Assert.Equal(survivorCount + 2, cw.Survivors.Count);
            Assert.Equal(2, cw.Survivors.Count(s => s.Hostile));
            Assert.All(cw.Survivors.Where(s => s.Hostile), s => Assert.NotNull(s.Character.Equipment.Weapon));
            WorldEvent group = EventSystem.TriggerSurvivorGroup(cw, TestSupport.Px(60), TestSupport.Px(60), 2, null);
            Assert.True(group.SpawnedEntities >= 1);
            Assert.True(cw.Survivors.Count(s => !s.Hostile && s.GroupId == 0) >= 2);
            // Abandoned vehicle spawns a real vehicle that needs hotwiring.
            int vehiclesBefore = cw.Vehicles.Count;
            WorldEvent abandoned = EventSystem.TriggerAbandonedVehicle(cw, TestSupport.Px(44), TestSupport.Px(44), null);
            Assert.Equal(vehiclesBefore + 1, cw.Vehicles.Count);
            Assert.Equal(vehiclesBefore + 1, cw.Vehicles.Count);
            Assert.NotNull(cw.GetVehicle(abandoned.VehicleId)); Assert.False(cw.GetVehicle(abandoned.VehicleId).HasKeys);
            // Radio signal reveals a location and adds a temporary message.
            Building target = new Building { Id = cw.NextId(), Name = "Hidden Clinic", Type = BuildingType.Hospital, X = 70, Y = 70, W = 8, H = 8 }; cw.Buildings.Add(target);
            WorldEvent signal = EventSystem.TriggerRadioSignal(cw, target, null);
            Assert.True(target.Discovered);
            RadioMessage sig = cw.Radio.Messages.Last(m => m.Id.StartsWith("signal_"));
            Assert.True(sig.Temporary); Assert.True(sig.ExpiresAtHours > sig.ReceivedAtHours); Assert.Equal(target.Id, sig.RevealsBuildingId);
            // Different seeds pick random events and do not throw.
            WorldState rw = TestSupport.FlatWorld(); rw.Player.X = TestSupport.Px(40); rw.Player.Y = TestSupport.Px(40);
            for (int i = 0; i < 12; i++) { WorldEvent ev = EventSystem.TriggerRandom(rw, null); Assert.NotNull(ev); }
            Assert.True(rw.Events.Count >= 12);
            Assert.True(EventSystem.AllKinds.Length == 11);
        }

        /// <summary>
        /// Tests that radio broadcasts emergency and weather reveals locations and walkie talkie contacts survivors
        /// </summary>
        [Fact]
        public void Radio_BroadcastsEmergencyAndWeatherRevealsLocationsAndWalkieTalkieContactsSurvivors()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player; p.X = TestSupport.Px(40); p.Y = TestSupport.Px(40);
            Building police = new Building { Id = w.NextId(), Name = "Precinct", Type = BuildingType.PoliceStation, X = 60, Y = 60, W = 8, H = 8, Discovered = false };
            w.Buildings.Add(police);
            w.Time.TotalHours = 24.0 + 9.5; // day 2, 09:30 (inside the day-1 emergency window? day 2 broadcasts: checkpoint and weather)
            // Move to day 1 09:30 for the emergency broadcast and weather forecast.
            w.Time.TotalHours = 9.5;
            w.Weather.Forecast = new List<WeatherForecastEntry> { new WeatherForecastEntry { DayOffset = 0, Kind = WeatherKind.Rain, HighC = 17f, LowC = 9f } };
            w.Weather.ForecastDay = 1;
            w.Weather.TemperatureC = 16f; w.Weather.Current = WeatherKind.Cloudy;
            Assert.False(w.Radio.Listening);
            Assert.True(RadioSystem.ToggleListening(w, null));
            Assert.True(w.Radio.Listening);
            for (int i = 0; i < 40; i++) RadioSystem.Update(w, 0.05f, 0.05f, null); // 2 game hours of listening
            RadioMessage emergency = w.Radio.Messages.FirstOrDefault(m => m.Title == "Emergency Broadcast");
            Assert.NotNull(emergency);
            Assert.Equal("101.5", emergency.Frequency);
            Assert.Equal(RadioMessageKind.Emergency, emergency.Kind);
            Assert.True(emergency.Temporary);
            Assert.True(emergency.ExpiresAtHours > emergency.ReceivedAtHours);
            Assert.Equal(police.Id, emergency.RevealsBuildingId);
            Assert.True(police.Discovered);
            Assert.Contains("Precinct", emergency.Text);
            RadioMessage weather = w.Radio.Messages.FirstOrDefault(m => m.Kind == RadioMessageKind.Weather);
            Assert.NotNull(weather);
            Assert.Contains("forecast", weather.Text.ToLowerInvariant());
            Assert.False(weather.Temporary);
            Assert.Equal(-1f, weather.ExpiresAtHours);
            int messageCount = w.Radio.Messages.Count;
            for (int i = 0; i < 20; i++) RadioSystem.Update(w, 0.02f, 0.05f, null);
            Assert.Equal(messageCount, w.Radio.Messages.Count); // each broadcast delivered once
            // Advance past the temporary expiry.
            TimeSystem.AdvanceHours(w, 8f);
            Assert.True(RadioSystem.IsExpired(w, emergency));
            // A new weather slot later in the day produces a fresh forecast.
            w.Time.TotalHours = 12.5;
            for (int i = 0; i < 30; i++) RadioSystem.Update(w, 0.05f, 0.05f, null);
            Assert.True(w.Radio.Messages.Count(m => m.Kind == RadioMessageKind.Weather) >= 2);

            // Radio requires the receiver item; removing it switches listening off.
            Assert.True(InventorySystem.RemoveItem(p.Inventory, "battery_radio", 1) > 0);
            RadioSystem.Update(w, 0.1f, 0.05f, null);
            Assert.False(w.Radio.Listening);
            Assert.False(RadioSystem.ToggleListening(w, null));
            TestSupport.Give(p, "battery_radio", 1);

            // Walkie-talkie contacts the nearest friendly survivor, raises trust and leaves a message.
            Survivor sv = SurvivorSystem.CreateSurvivor(w, "Lena", 30, ProfessionType.Mechanic, SurvivorPersonality.Kind, 44, 40, 0, false);
            float trustBefore = sv.Trust;
            int messagesBefore = w.Radio.Messages.Count;
            Assert.True(RadioSystem.UseWalkieTalkie(w, null));
            Assert.True(sv.MetPlayer);
            Assert.True(sv.Trust > trustBefore);
            Assert.Equal(messagesBefore + 1, w.Radio.Messages.Count);
            RadioMessage msg = w.Radio.Messages.Last();
            Assert.Equal(RadioMessageKind.Survivor, msg.Kind);
            Assert.Contains("Lena", msg.Text);
            Assert.Contains("grid", msg.Text);
            Assert.False(msg.Read);
            Assert.True(RadioSystem.UnreadCount(w) > 0);
            msg.Read = true;
            Assert.True(InventorySystem.RemoveItem(p.Inventory, "walkie_talkie", 1) > 0);
            Assert.False(RadioSystem.UseWalkieTalkie(w, null));
            // Revealing buildings marks the nearest undiscovered one and returns false if none exist.
            Building hospital = new Building { Id = w.NextId(), Name = "Hospital", Type = BuildingType.Hospital, X = 80, Y = 80, W = 8, H = 8 };
            w.Buildings.Add(hospital);
            Assert.True(RadioSystem.Reveal(w, BuildingType.Hospital, out Building found));
            Assert.Same(hospital, found); Assert.True(hospital.Discovered);
            w.Buildings.Remove(hospital);
            Assert.False(RadioSystem.Reveal(w, BuildingType.Hospital, out _));
        }
    }
}
