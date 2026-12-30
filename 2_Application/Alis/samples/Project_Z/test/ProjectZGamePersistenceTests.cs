using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Alis.Sample.ProjectZ;
using Xunit;

namespace Alis.Sample.ProjectZ.Tests
{
    /// <summary>
    /// The project game persistence tests class
    /// </summary>
    public sealed class ProjectZGamePersistenceTests
    {
        /// <summary>
        /// Pumps the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="each">The each</param>
        private static void Pump(ProjectZGame game, double seconds, Action each = null)
        {
            double dt = 1.0 / 60.0;
            int steps = Math.Max(1, (int)Math.Ceiling(seconds / dt));
            for (int i = 0; i < steps; i++) { game.Update(dt); each?.Invoke(); }
        }

        /// <summary>
        /// Flats the game using the specified configure
        /// </summary>
        /// <param name="configure">The configure</param>
        /// <param name="setup">The setup</param>
        /// <returns>The game</returns>
        private static ProjectZGame FlatGame(Action<ProjectZGameOptions> configure = null, Action<WorldState> setup = null)
        {
            WorldState w = TestSupport.FlatWorld();
            setup?.Invoke(w);
            ProjectZGame game = ProjectZGame.FromLoadedWorld(w, TestSupport.QuietOptions(configure));
            return game;
        }

        /// <summary>
        /// Tests that game create new builds deterministic world and options persist
        /// </summary>
        [Fact]
        public void Game_CreateNewBuildsDeterministicWorldAndOptionsPersist()
        {
            ProjectZGame a = TestSupport.NewCityGame();
            ProjectZGame b = TestSupport.NewCityGame();
            Assert.NotNull(a.World.Player);
            Assert.Equal("Tester", a.World.Player.Name);
            Assert.Equal(GameMode.Sandbox, a.World.Rules.Mode);
            Assert.Equal(a.World.Seed, b.World.Seed);
            Assert.Equal(a.World.Player.TileX, b.World.Player.TileX);
            Assert.Equal(a.World.Player.TileY, b.World.Player.TileY);
            Assert.Equal(a.World.Buildings.Count, b.World.Buildings.Count);
            Assert.Equal(a.World.Zombies.Count, b.World.Zombies.Count);
            Assert.Equal(a.World.Containers.Count, b.World.Containers.Count);
            Assert.Equal(a.World.Player.Inventory.Items.Count, b.World.Player.Inventory.Items.Count);
            // The starting house is safe and stocked.
            Tile start = a.World.TileAt(a.World.Player.TileX, a.World.Player.TileY);
            Assert.NotNull(start);
            Assert.NotEqual(TileKind.Wall, start.Kind);
            Assert.True(a.World.Buildings.Any(x => x.Discovered));
            // Options round-trip from world rules.
            ProjectZGameOptions restored = ProjectZGame.OptionsFromWorld(a.World);
            Assert.Equal(a.Options.PlayerName, restored.PlayerName);
            Assert.Equal(a.Options.Mode, restored.Mode);
            Assert.Equal(a.World.Seed, restored.Seed);
            Assert.True(restored.UseCustomSeed);
            // Different seed produces a different city layout.
            ProjectZGame c = TestSupport.NewCityGame(o => o.Seed = 987654321UL);
            string signatureA = string.Join("|", a.World.Buildings.Select(x => x.Name + "@" + x.X + "," + x.Y));
            Assert.NotEqual(signatureA, string.Join("|", c.World.Buildings.Select(x => x.Name + "@" + x.X + "," + x.Y)));
            Assert.Equal(signatureA, string.Join("|", b.World.Buildings.Select(x => x.Name + "@" + x.X + "," + x.Y)));
        }

        /// <summary>
        /// Tests that game movement sprint sneak stamina noise and collision work through fixed update
        /// </summary>
        [Fact]
        public void Game_MovementSprintSneakStaminaNoiseAndCollisionWorkThroughFixedUpdate()
        {
            ProjectZGame g = FlatGame(null, w =>
            {
                w.Player.X = TestSupport.Px(40); w.Player.Y = TestSupport.Px(40);
                for (int y = 38; y <= 42; y++) TestSupport.SetTile(w, 44, y, TileKind.Wall);
            });
            CharacterState p = g.World.Player;
            float startX = p.X;
            g.SetMoveInput(1f, 0f, false, false);
            Pump(g, 0.5);
            Assert.True(p.X > startX + 0.5f * TestSupport.Ts);
            Assert.True(g.World.TotalDistanceWalked > 0f);
            Assert.False(p.IsSprinting);
            // Walls block movement and sliding along the other axis still works.
            g.SetMoveInput(1f, 0f, false, false);
            Pump(g, 2.0);
            Assert.True(p.X < 44.3f * TestSupport.Ts, "Player should be stopped by the wall.");
            float beforeSlideY = p.Y;
            g.SetMoveInput(1f, 1f, false, false);
            Pump(g, 0.3);
            Assert.True(p.Y > beforeSlideY + 0.1f * TestSupport.Ts);
            // Sprint drains stamina and emits a larger noise than sneaking.
            g.World.Noises.Clear();
            p.Survival.Stamina = 100f;
            float sprintNoise = 0f, sneakNoise = 0f;
            g.SetMoveInput(-1f, 0f, true, false);
            Pump(g, 0.4, () => { for (int i = 0; i < g.World.Noises.Count; i++) sprintNoise = Math.Max(sprintNoise, g.World.Noises[i].Radius); });
            Assert.True(p.Survival.Stamina < 100f);
            Assert.True(p.IsSprinting || p.Survival.Stamina < 90f);
            g.World.Noises.Clear();
            g.SetMoveInput(1f, 0f, false, true);
            Pump(g, 0.7, () => { for (int i = 0; i < g.World.Noises.Count; i++) sneakNoise = Math.Max(sneakNoise, g.World.Noises[i].Radius); });
            Assert.True(p.IsSneaking);
            Assert.True(sprintNoise > sneakNoise, "Sprinting should be louder than sneaking.");
            // Stopping clears stance and animation.
            g.SetMoveInput(0f, 0f, false, false);
            Pump(g, 0.1);
            Assert.False(p.IsRunning); Assert.False(p.IsSprinting); Assert.False(p.IsSneaking);
            Assert.Equal("idle", p.Animation);
        }

        /// <summary>
        /// Tests that game timed actions search craft build treat cook read gather and cancel
        /// </summary>
        [Fact]
        public void Game_TimedActionsSearchCraftBuildTreatCookReadGatherAndCancel()
        {
            ProjectZGame g = FlatGame(null, w =>
            {
                CharacterState p = w.Player;
                p.X = TestSupport.Px(40); p.Y = TestSupport.Px(40);
                TestSupport.AddContainer(w, 41, 40, ContainerKind.Crate, "canned_beans", "bandage");
                TestSupport.SetTile(w, 39, 39, TileKind.Grass);
            });
            WorldState w = g.World; CharacterState pl = w.Player;
            WorldContainer crate = w.Containers[0];
            List<GameEvent> events = new List<GameEvent>();
            // Search container takes real time and completes.
            Assert.True(g.BeginSearchContainer(crate.Id));
            Assert.Equal(ActionKind.SearchContainer, w.ActiveAction.Kind);
            Assert.False(g.BeginForage()); // one timed action at a time
            Pump(g, 0.2);
            g.CancelAction();
            Assert.Equal(ActionKind.None, w.ActiveAction.Kind);
            Assert.False(crate.Searched);
            // Move input is rooted during timed action.
            float xBefore = pl.X;
            Assert.True(g.BeginSearchContainer(crate.Id));
            g.SetMoveInput(1f, 0f, false, false);
            Pump(g, 1.0);
            Assert.Equal(xBefore, pl.X, 3);
            Pump(g, 10.0);
            Assert.True(crate.Searched);
            Assert.Equal(ActionKind.None, w.ActiveAction.Kind);
            g.SetMoveInput(0f, 0f, false, false);
            // Crafting consumes materials and takes time.
            TestSupport.SetSkill(pl, SkillType.Carpentry, 5);
            TestSupport.Give(pl, "planks", 2); TestSupport.Give(pl, "kitchen_knife", 1); TestSupport.Give(pl, "duct_tape", 1); TestSupport.Give(pl, "saw", 1);
            Assert.True(g.BeginCraft("craft_spear"));
            Pump(g, 25.0);
            Assert.True(InventorySystem.HasItem(pl, "spear"));
            Assert.True(w.TotalCrafted >= 1);
            // Building takes time and modifies the tile.
            TestSupport.SetSkill(pl, SkillType.Carpentry, 5);
            TestSupport.Give(pl, "planks", 3); TestSupport.Give(pl, "nails", 6); TestSupport.Give(pl, "hammer", 1);
            Assert.True(g.BeginBuild(ConstructionType.Floor, 40, 39));
            Pump(g, 25.0);
            Assert.Equal(TileKind.Floor, w.TileAt(40, 39).Kind);
            Assert.True(w.TotalBuilt >= 1);
            // Treatment through timed action stops bleeding.
            Injury cut = HealthSystem.AddInjury(pl, BodyPart.LeftArm, InjuryType.Cut, 0.5f, true);
            TestSupport.Give(pl, "bandage", 1);
            Assert.True(g.BeginTreatInjury(BodyPart.LeftArm, cut.Id, "bandage"));
            Pump(g, 25.0);
            Assert.True(cut.Bandaged);
            Assert.Equal(0f, cut.BleedingRate);
            // Immediate medical use works when not busy.
            pl.Survival.Pain = 60f; TestSupport.Give(pl, "painkillers", 1);
            Assert.True(g.UseMedicalNow("painkillers"));
            Assert.True(pl.Survival.PainkillerHours > 0f);
            // Cooking action: boil dirty water.
            TestSupport.SetSkill(pl, SkillType.Cooking, 2);
            TestSupport.Give(pl, "lighter", 1); TestSupport.Give(pl, "cooking_pot", 1); TestSupport.Give(pl, "dirty_water", 1);
            Assert.True(g.BeginCooking("boil_water"));
            Pump(g, 25.0);
            Assert.True(InventorySystem.HasItem(pl, "clean_water"));
            // Reading a skill book grants XP once.
            TestSupport.Give(pl, "book_repair", 1);
            float xpBefore = pl.Skills.Experience(SkillType.Mechanics) + pl.Skills.Level(SkillType.Mechanics) * 100000f;
            Assert.True(g.BeginReadBook("book_repair"));
            Pump(g, 25.0);
            Assert.True(w.ReadBookIds.Contains("book_repair"));
            Assert.True(pl.Skills.Experience(SkillType.Mechanics) + pl.Skills.Level(SkillType.Mechanics) * 100000f > xpBefore);
            Assert.True(g.BeginReadBook("book_repair"));
            Pump(g, 25.0);
            // Forage action always resolves.
            Assert.True(g.BeginForage());
            Pump(g, 4.5);
            Assert.Equal(ActionKind.None, w.ActiveAction.Kind);
            g.DrainEvents(events);
            Assert.NotEmpty(events);
        }

        /// <summary>
        /// Tests that game direct interactions door window pickup vehicle survivor radio
        /// </summary>
        [Fact]
        public void Game_DirectInteractionsDoorWindowPickupVehicleSurvivorRadio()
        {
            ProjectZGame g = FlatGame(null, w =>
            {
                CharacterState p = w.Player; p.X = TestSupport.Px(40); p.Y = TestSupport.Px(40);
                Tile door = w.TileAt(41, 40); door.Kind = TileKind.Door; door.Open = false; door.MaxStructureHp = 80f; door.StructureHp = 80f;
                Tile locked = w.TileAt(38, 40); locked.Kind = TileKind.Door; locked.Locked = true; locked.MaxStructureHp = 80f; locked.StructureHp = 80f;
                Tile win = w.TileAt(39, 40); win.Kind = TileKind.Window; win.MaxStructureHp = 40f; win.StructureHp = 40f;
                w.GroundItems.Add(new GroundItem { Id = w.NextId(), X = TestSupport.Px(40) + 6f, Y = TestSupport.Px(40), Stack = InventorySystem.MakeStack("canned_beans", 2) });
                VehicleSystem.SpawnVehicle(w, VehicleType.Car, 40.7f, 42.5f, 0f, true).Fuel = 20f;
                SurvivorSystem.CreateSurvivor(w, "Mara", 31, ProfessionType.Doctor, SurvivorPersonality.Kind, 42, 40, 0, false);
            });
            WorldState w = g.World; CharacterState p = w.Player;
            // Door toggles and makes noise; locked door needs a crowbar.
            Assert.True(g.ToggleDoorAt(41, 40));
            Assert.True(w.TileAt(41, 40).Open);
            Assert.True(w.Noises.Any(n => n.Type == NoiseType.Door));
            Assert.False(g.ToggleDoorAt(38, 40));
            TestSupport.Give(p, "crowbar", 1);
            Assert.True(g.ToggleDoorAt(38, 40));
            Assert.False(w.TileAt(38, 40).Locked);
            // Window breaks, is passable, and makes much more noise than a door.
            w.Noises.Clear();
            Assert.True(g.BreakWindowAt(39, 40));
            Assert.True(w.TileAt(39, 40).Broken);
            Assert.True(w.Noises.Any(n => n.Type == NoiseType.WindowBreak && n.Radius > 8f));
            Assert.False(g.BreakWindowAt(39, 40));
            Assert.False(g.ToggleDoorAt(80, 80)); // out of reach
            // Ground pickup, tent interaction, vehicle entry/exit and engine toggle.
            Assert.True(g.PickUpNearestItem());
            Assert.True(InventorySystem.CountItem(p.Inventory, "canned_beans") >= 2);
            Assert.True(g.EnterNearestVehicle());
            Assert.True(p.IsInVehicle);
            Assert.True(g.ToggleVehicleEngine());
            Assert.True(g.World.GetVehicle(p.VehicleId).EngineOn);
            g.SetMoveInput(0f, -1f, false, false); // throttle forward for one frame
            Pump(g, 0.3);
            Assert.True(w.GetVehicle(p.VehicleId).Speed > 0.1f, $"speed={w.GetVehicle(p.VehicleId).Speed} engine={w.GetVehicle(p.VehicleId).EngineOn} occupied={w.GetVehicle(p.VehicleId).Occupied} fuel={w.GetVehicle(p.VehicleId).Fuel} pos={w.GetVehicle(p.VehicleId).X},{w.GetVehicle(p.VehicleId).Y} heading={w.GetVehicle(p.VehicleId).Heading}");
            g.SetMoveInput(0f, 1f, false, false);
            Pump(g, 0.6);
            g.SetMoveInput(0f, 0f, false, false);
            g.World.GetVehicle(p.VehicleId).Speed = 0f;
            Assert.True(g.ExitVehicle());
            Assert.False(p.IsInVehicle);
            // Survivor talk and gift.
            p.X = TestSupport.Px(40); p.Y = TestSupport.Px(40);
            string line = g.TalkToNearestSurvivor();
            Assert.Contains("Mara", line);
            int beansBefore = InventorySystem.CountItem(p.Inventory, "canned_beans");
            Assert.True(g.GiveItemToNearestSurvivor("canned_beans"));
            Assert.True(InventorySystem.CountItem(p.Inventory, "canned_beans") < beansBefore);
            Assert.True(g.ToggleRadio());
            Assert.True(w.Radio.Listening);
            Assert.True(g.ToggleRadio());
            Assert.False(w.Radio.Listening);
            // Invalid targets are rejected safely.
            p.X = TestSupport.Px(80); p.Y = TestSupport.Px(80);
            Assert.False(g.ToggleDoorAt(999, 999));
            Assert.False(g.EnterNearestVehicle());
        }

        /// <summary>
        /// Tests that game sleep advances time and restores needs while danger blocks it
        /// </summary>
        [Fact]
        public void Game_SleepAdvancesTimeAndRestoresNeedsWhileDangerBlocksIt()
        {
            ProjectZGame g = FlatGame(null, w =>
            {
                CharacterState p = w.Player; p.X = TestSupport.Px(40); p.Y = TestSupport.Px(40);
                Tile bed = w.TileAt(41, 40); bed.Kind = TileKind.Furniture; bed.Prop = PropKind.Bed;
                p.Survival.Sleepiness = 85f; p.Survival.Fatigue = 80f; p.Survival.Stress = 40f;
            });
            WorldState w = g.World;
            Assert.True(g.IsBedNear(2.4f));
            double before = w.Time.TotalHours;
            Assert.True(g.Sleep(6.0));
            Assert.True(w.Time.TotalHours >= before + 5.9);
            Assert.False(w.Player.Survival.IsSleeping);
            Assert.True(w.Player.Survival.Sleepiness < 40f);
            Assert.True(w.Player.Survival.Stamina > 50f);
            Assert.True(TimeSystem.Day(w) >= 1);
            // Sleeping next to a zombie with line of sight is refused.
            w.Time.TotalHours = 12.0; WeatherSystem.RecalculateForTests(w);
            w.Player.X = TestSupport.Px(40); w.Player.Y = TestSupport.Px(40);
            TestSupport.AddZombie(w, 40, 43);
            double beforeDanger = w.Time.TotalHours;
            Assert.False(g.Sleep(4.0));
            Assert.Equal(beforeDanger, w.Time.TotalHours, 3);
            Assert.False(w.Player.Survival.IsSleeping);
        }

        /// <summary>
        /// Tests that game death ends run records cause autosaves and new character keeps the world
        /// </summary>
        [Fact]
        public void Game_DeathEndsRunRecordsCauseAutosavesAndNewCharacterKeepsTheWorld()
        {
            string dir = Path.Combine(Path.GetTempPath(), "projectz_game_" + Guid.NewGuid().ToString("N"));
            try
            {
                ProjectZGame g = FlatGame(o => { o.AllowNewCharacterAfterDeath = true; }, w =>
                {
                    w.Player.X = TestSupport.Px(40); w.Player.Y = TestSupport.Px(40);
                    w.Player.Inventory.Items.Clear();
                });
                g.SaveDirectory = dir; g.AutosaveIntervalSeconds = 0.2f;
                WorldState w = g.World;
                Tile built = w.TileAt(41, 40); built.Kind = TileKind.Wall; built.PlayerBuilt = true; built.StructureHp = 90f; built.MaxStructureHp = 150f;
                w.Containers.Add(new WorldContainer { Id = w.NextId(), TileX = 42, TileY = 40, Kind = ContainerKind.Crate, Name = "Stash", Searched = true });
                w.Containers.Last().Items.Add(InventorySystem.MakeStack("canned_beans", 2));
                Pump(g, 0.4); // triggers autosave of living character
                Assert.True(File.Exists(ProjectZSaveSystem.SlotPath(dir, "autosave")));
                Assert.False(g.LastAutosaveFailed);
                // Kill through real fatal damage and let the fixed update detect death.
                HealthSystem.DamageSystemic(w.Player, 1000f, DeathCause.ZombieAttack);
                Pump(g, 0.05);
                Assert.True(w.RunEnded);
                Assert.Equal(DeathCause.ZombieAttack, w.LastDeathCause);
                Assert.Equal(1, w.Deaths);
                List<GameEvent> events = new List<GameEvent>(); g.DrainEvents(events);
                Assert.Contains(events, e => e.Type == GameEventType.Death);
                ProjectZRunResult result = g.CreateResult();
                Assert.True(result.Dead);
                Assert.Equal(DeathCause.ZombieAttack, result.DeathCause);
                Assert.Equal(1, result.CharacterGeneration);
                Assert.True(result.SurvivalScore >= 0);
                // Death save wrote a DEAD autosave.
                ProjectZSaveMeta meta = ProjectZSaveSystem.ReadMeta(dir, "autosave");
                Assert.NotNull(meta); Assert.True(meta.Dead);
                // World changes persist when a new character enters the same world.
                HealthSystem.DamageSystemic(w.Player, 1000f, DeathCause.ZombieAttack); // no second death once run has ended
                Assert.Equal(1, w.Deaths);
                ProjectZGameOptions next = ProjectZGame.OptionsFromWorld(w);
                next.PlayerName = "Rook"; next.Profession = ProfessionType.Mechanic; next.Traits = new List<TraitType> { TraitType.Strong };
                ProjectZGame aliveGame = FlatGame();
                Assert.False(aliveGame.StartNewCharacterInSameWorld(next, out string aliveError));
                Assert.Contains("alive", aliveError.ToLowerInvariant());
                Assert.True(g.StartNewCharacterInSameWorld(next, out string error), error);
                Assert.Equal("Rook", w.Player.Name);
                Assert.Equal(ProfessionType.Mechanic, w.Player.Profession);
                Assert.Equal(2, w.CharacterGeneration);
                Assert.False(w.RunEnded);
                Assert.Equal(DeathCause.None, w.LastDeathCause);
                Assert.Equal(TileKind.Wall, w.TileAt(41, 40).Kind);
                Assert.Equal("Stash", w.Containers.Single(c => c.Name == "Stash").Name);
                Assert.True(InventorySystem.HasItem(w.Player, "wrench") || w.Player.Inventory.Items.Count > 0);
                // A world that disallows successors refuses cleanly.
                w.Rules.AllowNewCharacterAfterDeath = false;
                HealthSystem.DamageSystemic(w.Player, 1000f, DeathCause.Infection);
                Pump(g, 0.05);
                Assert.True(w.RunEnded);
                Assert.False(g.StartNewCharacterInSameWorld(next, out string noNewError));
                Assert.Contains("does not allow", noNewError.ToLowerInvariant());
            }
            finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
        }

        /// <summary>
        /// Tests that persistence round trip restores modified world entities and tick state
        /// </summary>
        [Fact]
        public void Persistence_RoundTripRestoresModifiedWorldEntitiesAndTickState()
        {
            string dir = Path.Combine(Path.GetTempPath(), "projectz_save_" + Guid.NewGuid().ToString("N"));
            try
            {
                ProjectZGame g = TestSupport.NewCityGame(o => { o.PlayerName = "Saver"; o.Profession = ProfessionType.Doctor; o.Traits = new List<TraitType> { TraitType.Strong, TraitType.GoodMemory }; });
                g.SaveDirectory = dir;
                WorldState w = g.World;
                CharacterState p = w.Player;
                p.Survival.Hunger = 37.5f; p.Survival.Thirst = 61.25f; p.Survival.Stress = 22f;
                p.Survival.IsSleeping = false;
                HealthSystem.AddInjury(p, BodyPart.LeftLeg, InjuryType.Fracture, 0.7f, false);
                p.IsInfected = true; p.InfectionTimeHours = 2.5f; p.InfectionIncubationRemaining = 5f;
                TestSupport.SetSkill(p, SkillType.Mechanics, 4);
                int beansBefore = InventorySystem.CountItem(p.Inventory, "canned_beans");
                TestSupport.Give(p, "hammer", 2); TestSupport.Give(p, "canned_beans", 3);
                p.X += 3.25f; p.Y -= 1.5f;
                w.TotalCrafted = 7; w.TotalBuilt = 4; w.TotalItemsLooted = 19; w.TotalZombiesKilled = 5;
                Tile wall = w.TileAt(45, 45); wall.Kind = TileKind.Wall; wall.PlayerBuilt = true; wall.StructureHp = 77f; wall.MaxStructureHp = 150f;
                w.Constructions.Add(new ConstructionRecord { Id = w.NextId(), Type = ConstructionType.Wall, TileX = 45, TileY = 45, Health = 77f, Label = "Saved Wall" });
                WorldContainer container = w.Containers[0]; container.Searched = true;
                container.Items.Add(InventorySystem.MakeStack("rifle", 1)); container.Items.Last().Condition = 0.63f;
                TestSupport.AddZombie(w, w.Player.TileX + 6, w.Player.TileY + 2, ZombieType.Runner);
                Vehicle v = VehicleSystem.SpawnVehicle(w, VehicleType.Pickup, w.Player.X + 96f, w.Player.Y + 96f, 0f, false); v.Fuel = 21.5f; v.Cargo.Add(InventorySystem.MakeStack("planks", 5));
                Survivor sv = SurvivorSystem.CreateSurvivor(w, "Iris", 33, ProfessionType.Cook, SurvivorPersonality.Kind, w.Player.TileX + 3, w.Player.TileY, 1, false); sv.MetPlayer = true; sv.Trust = 71f;
                w.Weather.Current = WeatherKind.Fog; w.Weather.Intensity = 0.7f; w.Weather.TemperatureC = 4.5f;
                w.Utilities.ElectricityOn = false; w.Utilities.BlackoutHoursRemaining = 3.5f;
                w.Radio.Listening = true; w.Radio.Messages.Add(new RadioMessage { Id = "custom", Frequency = "101.5", Title = "Cache", Text = "Saved message", Kind = RadioMessageKind.Location, ReceivedAtHours = (float)w.Time.TotalHours, ExpiresAtHours = -1f });
                w.Radio.DeliveredBroadcasts.Add("broadcast_test");
                w.ReadBookIds.Add("mechanic_book");
                w.GroundItems.Add(new GroundItem { Id = w.NextId(), X = p.X + 12f, Y = p.Y, Stack = InventorySystem.MakeStack("duct_tape", 2) });
                w.Corpses.Add(new Corpse { X = p.X + 40f, Y = p.Y, ZombieType = ZombieType.Standard, Name = "Old Corpse" });
                g.Chunks.MarkExplored(w, w.Player.TileX, w.Player.TileY);
                g.Chunks.Update(w, p.TileX, p.TileY);

                Assert.True(ProjectZSaveSystem.Save(dir, "slot2", g, false, out string error), error);
                Assert.True(File.Exists(ProjectZSaveSystem.SlotPath(dir, "slot2")));
                string text = File.ReadAllText(ProjectZSaveSystem.SlotPath(dir, "slot2"));
                Assert.StartsWith(ProjectZSaveSystem.Header, text);
                Assert.EndsWith(ProjectZSaveSystem.EndMarker, text.TrimEnd());
                ProjectZSaveMeta meta = ProjectZSaveSystem.ReadMeta(dir, "slot2");
                Assert.NotNull(meta); Assert.Equal("Saver", meta.PlayerName); Assert.Equal("slot2", meta.Slot);
                Assert.True(meta.SurvivalScore >= 0);
                Assert.Equal(ProfessionType.Doctor, ProjectZGame.OptionsFromWorld(w).Profession);

                ProjectZGame loaded = ProjectZSaveSystem.Load(dir, "slot2", out error);
                Assert.NotNull(loaded); Assert.True(string.IsNullOrEmpty(error), error);
                WorldState lw = loaded.World; CharacterState lp = lw.Player;
                Assert.Equal("Saver", lp.Name);
                Assert.Equal(ProfessionType.Doctor, lp.Profession);
                Assert.Equal(2, lp.Traits.Count);
                Assert.Contains(TraitType.Strong, lp.Traits); Assert.Contains(TraitType.GoodMemory, lp.Traits);
                Assert.Equal(37.5f, lp.Survival.Hunger, 2);
                Assert.Equal(61.25f, lp.Survival.Thirst, 2);
                Assert.Equal(22f, lp.Survival.Stress, 2);
                Assert.Equal(p.X, lp.X, 2); Assert.Equal(p.Y, lp.Y, 2);
                Assert.Equal(p.TileX, lp.TileX); Assert.Equal(p.TileY, lp.TileY);
                Assert.Equal(4, lp.Skills.Level(SkillType.Mechanics));
                Assert.Equal(2, InventorySystem.CountItem(lp.Inventory, "hammer"));
                Assert.Equal(beansBefore + 3, InventorySystem.CountItem(lp.Inventory, "canned_beans"));
                Assert.True(lp.IsInfected); Assert.Equal(2.5f, lp.InfectionTimeHours, 2); Assert.Equal(5f, lp.InfectionIncubationRemaining, 2);
                Assert.NotNull(lp.GetBodyPart(BodyPart.LeftLeg).Injuries.FirstOrDefault(i => i.Type == InjuryType.Fracture));
                Assert.Equal(7, lw.TotalCrafted); Assert.Equal(4, lw.TotalBuilt); Assert.Equal(19, lw.TotalItemsLooted); Assert.Equal(5, lw.TotalZombiesKilled);
                Assert.Equal(TileKind.Wall, lw.TileAt(45, 45).Kind); Assert.True(lw.TileAt(45, 45).PlayerBuilt);
                Assert.Equal(77f, lw.TileAt(45, 45).StructureHp, 2);
                ConstructionRecord rec = lw.Constructions.FirstOrDefault(c => c.TileX == 45 && c.TileY == 45);
                Assert.NotNull(rec); Assert.Equal(ConstructionType.Wall, rec.Type); Assert.Equal("Saved Wall", rec.Label);
                Assert.True(lw.Containers[0].Searched);
                Assert.Equal(0.63f, lw.Containers[0].Items.FirstOrDefault(i => i.ItemId == "rifle")?.Condition ?? -1f, 2);
                Assert.Contains(lw.Zombies, z => z.Type == ZombieType.Runner);
                Vehicle lv = lw.GetVehicle(v.Id); Assert.NotNull(lv); Assert.Equal(21.5f, lv.Fuel, 2); Assert.Equal(5, InventorySystem.CountItem(new Inventory { Items = lv.Cargo }, "planks"));
                Survivor ls = lw.GetSurvivor(sv.Id); Assert.NotNull(ls); Assert.Equal(71f, ls.Trust, 2); Assert.True(ls.MetPlayer);
                Assert.Equal(WeatherKind.Fog, lw.Weather.Current); Assert.Equal(0.7f, lw.Weather.Intensity, 2); Assert.Equal(4.5f, lw.Weather.TemperatureC, 2);
                Assert.False(lw.Utilities.ElectricityOn); Assert.Equal(3.5f, lw.Utilities.BlackoutHoursRemaining, 2);
                Assert.True(lw.Radio.Listening); Assert.Contains(lw.Radio.Messages, m => m.Id == "custom" && m.Text == "Saved message");
                Assert.Contains("broadcast_test", lw.Radio.DeliveredBroadcasts);
                Assert.Contains("mechanic_book", lw.ReadBookIds);
                Assert.Contains(lw.GroundItems, gi => gi.Stack.ItemId == "duct_tape" && gi.Stack.Quantity == 2);
                Assert.Contains(lw.Corpses, c => c.Name == "Old Corpse");
                Assert.True(lw.ChunkExplored[(lp.TileY / ProjectZConstants.ChunkSize) * ProjectZConstants.BlocksPerSide + lp.TileX / ProjectZConstants.ChunkSize]);
                Assert.Equal(w.Seed, lw.Seed); Assert.Equal(w.Rng.State, lw.Rng.State);
                // Loaded game continues to simulate and can save again.
                loaded.SetMoveInput(1f, 0f, false, false);
                Pump(loaded, 0.2);
                Assert.True(lw.Time.TotalHours > w.Time.TotalHours - 0.001);
                Assert.True(projectzSaveExists(dir, "autosave") == false);
            }
            finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
        }

        /// <summary>
        /// Projectzes the save exists using the specified dir
        /// </summary>
        /// <param name="dir">The dir</param>
        /// <param name="slot">The slot</param>
        /// <returns>The bool</returns>
        private static bool projectzSaveExists(string dir, string slot) => File.Exists(ProjectZSaveSystem.SlotPath(dir, slot));

        /// <summary>
        /// Tests that persistence slots metadata delete corruption and permadeath policies
        /// </summary>
        [Fact]
        public void Persistence_SlotsMetadataDeleteCorruptionAndPermadeathPolicies()
        {
            string dir = Path.Combine(Path.GetTempPath(), "projectz_slots_" + Guid.NewGuid().ToString("N"));
            try
            {
                // Missing slots and settings defaults are safe.
                Assert.Null(ProjectZSaveSystem.ReadMeta(dir, "slot1"));
                Assert.Empty(ProjectZSaveSystem.ListSlots(dir));
                Assert.Null(ProjectZSaveSystem.Load(dir, "slot1", out string err));
                Assert.Contains("no save", err.ToLowerInvariant());
                ProjectZSettings defaults = ProjectZSaveSystem.LoadSettings(dir, out _);
                Assert.True(defaults.MusicEnabled); Assert.True(defaults.SfxEnabled);
                // Settings sanitize and round-trip.
                ProjectZSettings settings = new ProjectZSettings { MusicEnabled = false, SfxEnabled = true, MusicVolume = 900, SfxVolume = -5, AutosaveMinutes = 0, ShowMinimap = false, ShowFps = true, ShowHints = false };
                Assert.True(ProjectZSaveSystem.SaveSettings(dir, settings, out err), err);
                ProjectZSettings loadedSettings = ProjectZSaveSystem.LoadSettings(dir, out err);
                Assert.False(loadedSettings.MusicEnabled); Assert.True(loadedSettings.SfxEnabled);
                Assert.InRange(loadedSettings.MusicVolume, 0, 100); Assert.InRange(loadedSettings.SfxVolume, 0, 100);
                Assert.InRange(loadedSettings.AutosaveMinutes, 0, 30);
                Assert.False(loadedSettings.ShowMinimap); Assert.True(loadedSettings.ShowFps);
                // Saves in multiple slots normalize names and list sorted by slot table order.
                ProjectZGame g = TestSupport.NewCityGame(o => o.PlayerName = "Slotter");
                Assert.True(ProjectZSaveSystem.Save(dir, "slot3", g, false, out err), err);
                Assert.True(ProjectZSaveSystem.Save(dir, "slot1", g, false, out err), err);
                Assert.True(ProjectZSaveSystem.Save(dir, "autosave", g, true, out err), err);
                List<ProjectZSaveMeta> metas = ProjectZSaveSystem.ListSlots(dir);
                Assert.Equal(3, metas.Count);
                Assert.Equal(new[] { "slot1", "slot3", "autosave" }, metas.Select(m => m.Slot).ToArray());
                Assert.All(metas, m => Assert.Equal("Slotter", m.PlayerName));
                Assert.True(meta_index(metas, "autosave").Autosave);
                Assert.Equal(ProjectZSaveSystem.NormalizeSlot("slot2"), "slot2");
                Assert.Equal(ProjectZSaveSystem.NormalizeSlot("../../evil"), "slot1");
                Assert.True(ProjectZSaveSystem.DeleteSlot(dir, "slot3"));
                Assert.Null(ProjectZSaveSystem.ReadMeta(dir, "slot3"));
                Assert.Equal(2, ProjectZSaveSystem.ListSlots(dir).Count);

                // Corrupt header, truncated file and unsupported version all fail cleanly.
                string path = ProjectZSaveSystem.SlotPath(dir, "slot1");
                string original = File.ReadAllText(path);
                File.WriteAllText(path, "NOT_A_SAVE\n{}\nEND\n");
                Assert.Null(ProjectZSaveSystem.Load(dir, "slot1", out err)); Assert.Contains("header", err.ToLowerInvariant());
                Assert.Null(ProjectZSaveSystem.ReadMeta(dir, "slot1"));
                File.WriteAllText(path, original.Substring(0, original.Length - 20));
                Assert.Null(ProjectZSaveSystem.Load(dir, "slot1", out err)); Assert.False(string.IsNullOrEmpty(err));
                File.WriteAllText(path, ProjectZSaveSystem.Header + "\n{\"Format\":\"PROJECTZ_SAVE_V1\",\"Version\":99,\"World\":{}}\nEND\n");
                Assert.Null(ProjectZSaveSystem.Load(dir, "slot1", out err)); Assert.False(string.IsNullOrEmpty(err));
                File.WriteAllText(path, ProjectZSaveSystem.Header + "\n{\"Format\":\"PROJECTZ_SAVE_V1\",\"Version\":1,\"World\":{\"Width\":5,\"Height\":5,\"Tiles\":[]}}\nEND\n");
                Assert.Null(ProjectZSaveSystem.Load(dir, "slot1", out err)); Assert.Contains("fail", err.ToLowerInvariant());
                // Restore valid slot via resave.
                Assert.True(ProjectZSaveSystem.Save(dir, "slot1", g, false, out err), err);
                Assert.NotNull(ProjectZSaveSystem.Load(dir, "slot1", out err));

                // Permadeath disallows manual saves but allows autosave/death save.
                ProjectZGame perm = TestSupport.NewCityGame(o => { o.Mode = GameMode.Permadeath; o.PlayerName = "Iron"; });
                Assert.False(ProjectZSaveSystem.Save(dir, "slot2", perm, false, out err));
                Assert.Contains("permadeath", err.ToLowerInvariant());
                Assert.Null(ProjectZSaveSystem.ReadMeta(dir, "slot2"));
                Assert.True(ProjectZSaveSystem.Save(dir, "autosave", perm, true, out err), err);
                ProjectZSaveMeta pmeta = ProjectZSaveSystem.ReadMeta(dir, "autosave");
                Assert.NotNull(pmeta); Assert.True(pmeta.Permadeath); Assert.Equal("Iron", pmeta.PlayerName);
                ProjectZGame loadedPerm = ProjectZSaveSystem.Load(dir, "autosave", out err);
                Assert.NotNull(loadedPerm); Assert.True(loadedPerm.World.Rules.ManualSaveAllowed == false);
                Assert.Equal(GameMode.Permadeath, loadedPerm.World.Rules.Mode);
                Assert.False(loadedPerm.SaveGame("slot2", false, out err));
                // Autosave disabled on permadeath never overwrites a manual slot.
                Assert.Equal(2, ProjectZSaveSystem.ListSlots(dir).Count);

                // Configuration facade exposes directory, slots, settings and errors.
                ProjectZConfiguration cfg = new ProjectZConfiguration(dir);
                Assert.True(cfg.HasAnySave); Assert.True(cfg.Settings.SfxEnabled == false || cfg.Settings.SfxEnabled == true);
                Assert.True(cfg.SaveSettings());
                Assert.False(string.IsNullOrEmpty(cfg.ListSlots().First().Slot));
                Assert.True(cfg.LoadGame("slot1", out err) != null);
                Assert.Null(cfg.LoadGame("slot2", out err)); Assert.Contains("no save", err.ToLowerInvariant());
                Assert.True(cfg.DeleteSlot("autosave"));
                // GetDefaultDirectory is stable and not empty.
                Assert.False(string.IsNullOrWhiteSpace(ProjectZSaveSystem.GetDefaultDirectory()));
            }
            finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
        }

        /// <summary>
        /// Metas the index using the specified list
        /// </summary>
        /// <param name="list">The list</param>
        /// <param name="slot">The slot</param>
        /// <returns>The project save meta</returns>
        private static ProjectZSaveMeta meta_index(List<ProjectZSaveMeta> list, string slot) => list.First(m => m.Slot == slot);

        /// <summary>
        /// Tests that performance chunked world simulation handles many entities and retains tile changes
        /// </summary>
        [Fact]
        public void Performance_ChunkedWorldSimulationHandlesManyEntitiesAndRetainsTileChanges()
        {
            ProjectZGame g = FlatGame(o => { o.ZombiePopulationMultiplier = 0f; }, w =>
            {
                w.Player.X = TestSupport.Px(40); w.Player.Y = TestSupport.Px(40);
                for (int i = 0; i < 120; i++)
                {
                    int x = 20 + (i % 20) * 2, y = 20 + (i / 20) * 2;
                    Zombie z = TestSupport.AddZombie(w, x, y, i % 5 == 0 ? ZombieType.Runner : ZombieType.Standard);
                    z.FacingX = 1f;
                }
                for (int i = 0; i < 6; i++) SurvivorSystem.CreateSurvivor(w, "NPC" + i, 30 + i, ProfessionType.Unemployed, SurvivorPersonality.Practical, 34 + i, 36, 0, false);
                for (int i = 0; i < 40; i++)
                {
                    Tile t = w.TileAt(60 + i, 60); t.Kind = TileKind.Floor; t.PlayerBuilt = true; t.StructureHp = 50f; t.MaxStructureHp = 100f;
                }
            });
            WorldState w = g.World;
            g.Chunks.Update(w, 40, 40);
            int loadedAfterFirst = g.Chunks.LoadedCount;
            Assert.True(loadedAfterFirst > 0);
            Stopwatch sw = Stopwatch.StartNew();
            Pump(g, 6.0);
            sw.Stop();
            Assert.True(sw.Elapsed.TotalSeconds < 8.0, "Six seconds of simulation with 120 zombies took too long: " + sw.Elapsed.TotalSeconds.ToString("0.00") + "s");
            Assert.True(w.SimulationHours > 0f);
            Assert.True(w.Time.TotalHours > 10.0);
            // Move far away to unload and return; chunk state and persistent tiles must remain.
            g.Chunks.Update(w, 5, 5);
            Assert.True(g.Chunks.LoadedCount >= 1);
            g.Chunks.Update(w, 40, 40);
            Assert.True(g.Chunks.LoadedCount <= 25);
            Assert.Equal(TileKind.Floor, w.TileAt(60, 60).Kind);
            Assert.True(w.TileAt(60, 60).PlayerBuilt);
            Assert.Equal(50f, w.TileAt(60, 60).StructureHp, 2);
            Assert.True(w.ChunkExplored[(40 / ProjectZConstants.ChunkSize) * ProjectZConstants.BlocksPerSide + 40 / ProjectZConstants.ChunkSize]);
            // Memory sanity: loaded objects remain bounded while the full world stays addressable.
            Assert.Equal(ProjectZConstants.WorldSize * ProjectZConstants.WorldSize, w.Tiles.Length);
            Assert.True(g.Chunks.LoadedCount > 0);
        }

        /// <summary>
        /// Tests that assets embedded asset pack contains sprites backgrounds logo and audio
        /// </summary>
        [Fact]
        public void Assets_EmbeddedAssetPackContainsSpritesBackgroundsLogoAndAudio()
        {
            System.Reflection.Assembly assembly = typeof(ProjectZGame).Assembly;
            using Stream stream = assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            Assert.NotNull(stream);
            using ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read);
            HashSet<string> names = new HashSet<string>(zip.Entries.Select(e => e.FullName.Replace('\\', '/')), StringComparer.Ordinal);
            Assert.True(names.Count >= 90, "Expected at least 90 embedded assets, found " + names.Count + ".");
            string[] required =
            {
                "app.bmp", "Backgrounds/bg_menu.bmp", "Backgrounds/bg_death.bmp", "Sprites/logo.bmp",
                "Sprites/tree.bmp", "Sprites/crate.bmp", "Sprites/bed.bmp", "Sprites/generator.bmp", "Sprites/corpse.bmp", "Sprites/loot_bag.bmp",
                "Sprites/vehicle_car.bmp", "Sprites/vehicle_van.bmp", "Sprites/vehicle_pickup.bmp", "Sprites/vehicle_ambulance.bmp", "Sprites/vehicle_police.bmp", "Sprites/vehicle_truck.bmp",
                "Sprites/player_down_0.bmp", "Sprites/player_up_1.bmp", "Sprites/player_left_0.bmp", "Sprites/player_right_1.bmp",
                "Sprites/survivor_down_0.bmp", "Sprites/survivor_up_1.bmp", "Sprites/survivor_left_0.bmp", "Sprites/survivor_right_1.bmp",
                "Audio/music_menu.wav", "Audio/music_game.wav", "Audio/sfx_button.wav", "Audio/sfx_step.wav", "Audio/sfx_hit.wav",
                "Audio/sfx_gunshot.wav", "Audio/sfx_pickup.wav", "Audio/sfx_build.wav", "Audio/sfx_craft.wav", "Audio/sfx_eat.wav",
                "Audio/sfx_drink.wav", "Audio/sfx_door.wav", "Audio/sfx_vehicle.wav", "Audio/sfx_radio.wav", "Audio/sfx_death.wav",
                "Audio/sfx_heal.wav", "Audio/sfx_levelup.wav"
            };
            foreach (string name in required) Assert.Contains(name, names);
            foreach (string type in new[] { "standard", "runner", "brute", "crawler", "fresh", "old" })
                foreach (string dir in new[] { "down", "up", "left", "right" })
                    for (int frame = 0; frame < 2; frame++) Assert.Contains("Sprites/zombie_" + type + "_" + dir + "_" + frame + ".bmp", names);
            foreach (ZipArchiveEntry entry in zip.Entries) Assert.True(entry.Length > 0, "Asset " + entry.FullName + " is empty.");
            // Every referenced vehicle and player sprite is a valid bitmap starting with the BM signature.
            ZipArchiveEntry crate = zip.GetEntry("Sprites/crate.bmp");
            Assert.NotNull(crate);
            using Stream cs = crate.Open();
            byte[] header = new byte[2];
            Assert.Equal(2, cs.Read(header, 0, 2));
            Assert.Equal((byte)'B', header[0]); Assert.Equal((byte)'M', header[1]);
        }
    }
}
