using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Sample.ProjectZ;
using Xunit;

namespace Alis.Sample.ProjectZ.Tests
{
    /// <summary>
    /// The project zombie combat tests class
    /// </summary>
    public sealed class ProjectZZombieCombatTests
    {
        /// <summary>
        /// Ticks the zombies using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="seconds">The seconds</param>
        /// <param name="dt">The dt</param>
        /// <param name="ev">The ev</param>
        private static void TickZombies(WorldState w, float seconds, float dt = 0.05f, List<GameEvent> ev = null)
        {
            int steps = Math.Max(1, (int)Math.Ceiling(seconds / dt));
            for (int i = 0; i < steps; i++) ZombieSystem.Update(w, dt / 60f, dt, ev, w.Player != null && w.Player.IsDead);
        }

        /// <summary>
        /// Tests that zombies idle wander investigate search feed and stagger transitions work
        /// </summary>
        [Fact]
        public void Zombies_IdleWanderInvestigateSearchFeedAndStaggerTransitionsWork()
        {
            WorldState w = TestSupport.FlatWorld();
            w.Player.X = TestSupport.Px(10); w.Player.Y = TestSupport.Px(10);
            Zombie z = TestSupport.AddZombie(w, 60, 60, ZombieType.Standard);
            Assert.Equal(ZombieState.Idle, z.State);
            z.IdleTimer = 0.01f;
            TickZombies(w, 0.1f);
            Assert.True(z.State == ZombieState.Wander || z.State == ZombieState.Patrol || z.State == ZombieState.Idle);
            // Threat noise produces Alert -> Investigate -> Search and eventually settles.
            z.State = ZombieState.Idle; z.IdleTimer = 50f; z.LastKnownX = TestSupport.Px(70); z.LastKnownY = TestSupport.Px(60); z.FacingX = 1; z.FacingY = 0;
            ZombieSystem.EmitNoise(w, TestSupport.Px(70), TestSupport.Px(60), 14f, 1f, NoiseType.Door, 0.2f);
            HashSet<ZombieState> seen = new HashSet<ZombieState>();
            for (int i = 0; i < 260; i++)
            {
                ZombieSystem.Update(w, 0.05f / 60f, 0.05f, null, false);
                seen.Add(z.State);
                if (seen.Contains(ZombieState.Search) && z.State == ZombieState.Wander) break;
            }
            Assert.Contains(ZombieState.Alert, seen);
            Assert.Contains(ZombieState.Investigate, seen);
            Assert.Contains(ZombieState.Search, seen);
            // Feeding on a corpse is a real state with a finite duration.
            z.State = ZombieState.Wander; z.HasTarget = false; z.LastKnownX = z.X; z.LastKnownY = z.Y; z.StateTimer = 0f;
            w.Corpses.Add(new Corpse { X = z.X + 8f, Y = z.Y, ZombieType = ZombieType.Standard });
            ZombieSystem.Update(w, 0.01f, 0.05f, null, false);
            Assert.Equal(ZombieState.Feed, z.State);
            Assert.True(z.CorpseId == -1); // corpse link is optional; feeding flag is tracked on the corpse
            Assert.True(w.Corpses[0].Fed);
            for (int i = 0; i < 300 && z.State == ZombieState.Feed; i++) ZombieSystem.Update(w, 0.05f / 60f, 0.05f, null, false);
            Assert.NotEqual(ZombieState.Feed, z.State);
            // Stagger lasts a finite time and returns to a normal state.
            ZombieSystem.TriggerStagger(z, 1f);
            Assert.Equal(ZombieState.Stagger, z.State);
            Assert.True(z.StaggerTimer > 0f);
            TickZombies(w, 1.4f);
            Assert.NotEqual(ZombieState.Stagger, z.State);
            Assert.NotEqual(ZombieState.Dead, z.State);
        }

        /// <summary>
        /// Tests that zombies vision uses cone range line of sight light and stealth
        /// </summary>
        [Fact]
        public void Zombies_VisionUsesConeRangeLineOfSightLightAndStealth()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player;
            p.X = TestSupport.Px(40); p.Y = TestSupport.Px(40);
            w.Time.TotalHours = 12.0; w.Weather.Current = WeatherKind.Clear; w.Weather.Intensity = 0.2f; WeatherSystem.RecalculateForTests(w);
            // Zombie east of the player, facing east => the player is behind it and outside the cone.
            Zombie z = TestSupport.AddZombie(w, 46, 40);
            z.FacingX = 1f; z.FacingY = 0f; z.VisionRangeTiles = 8.5f; z.VisionFovDegrees = 110f;
            Assert.False(ZombieSystem.CanSee(w, z, p));
            z.PerceptionTimer = 0f; ZombieSystem.Update(w, 0.001f, 0.05f, null, false);
            Assert.False(z.HasTarget);
            // Facing the player: detection succeeds and moves through Alert to Chase.
            z.FacingX = -1f; z.FacingY = 0f; z.PerceptionTimer = 0f;
            Assert.True(ZombieSystem.CanSee(w, z, p));
            ZombieSystem.Update(w, 0.001f, 0.05f, null, false);
            Assert.True(z.HasTarget);
            Assert.Equal(0, z.TargetSurvivorId);
            Assert.Equal(ZombieState.Alert, z.State);
            TickZombies(w, 0.35f);
            Assert.Equal(ZombieState.Chase, z.State);
            // A wall between them blocks sight completely.
            WorldState w2 = TestSupport.FlatWorld();
            CharacterState p2 = w2.Player; p2.X = TestSupport.Px(40); p2.Y = TestSupport.Px(40);
            w2.Time.TotalHours = 12.0; WeatherSystem.RecalculateForTests(w2);
            for (int y = 38; y <= 42; y++) TestSupport.SetTile(w2, 43, y, TileKind.Wall);
            Zombie blocked = TestSupport.AddZombie(w2, 46, 40);
            blocked.FacingX = -1f; blocked.FacingY = 0f; blocked.PerceptionTimer = 0f;
            Assert.False(ZombieSystem.CanSee(w2, blocked, p2));
            ZombieSystem.Update(w2, 0.001f, 0.05f, null, false);
            Assert.False(blocked.HasTarget);
            // A closed door blocks sight; opening it reveals the player.
            Tile door = w2.TileAt(43, 40); door.Kind = TileKind.Door; door.Open = false; door.MaxStructureHp = 80f; door.StructureHp = 80f;
            Assert.False(GridNavigation.HasLineOfSight(w2, blocked.X, blocked.Y, p2.X, p2.Y));
            door.Open = true;
            Assert.True(GridNavigation.HasLineOfSight(w2, blocked.X, blocked.Y, p2.X, p2.Y));

            // Night shortens vision; flashlight extends the player's signature; sneaking shortens zombie detection range.
            WorldState w3 = TestSupport.FlatWorld();
            CharacterState p3 = w3.Player; p3.X = TestSupport.Px(40); p3.Y = TestSupport.Px(40);
            w3.Time.TotalHours = 12.0; w3.Weather.Current = WeatherKind.Clear; w3.Weather.Intensity = 0.2f; WeatherSystem.RecalculateForTests(w3);
            Zombie day = TestSupport.AddZombie(w3, 47.8f, 40); day.FacingX = -1; day.FacingY = 0; day.VisionRangeTiles = 8.5f;
            Assert.True(ZombieSystem.CanSee(w3, day, p3));
            w3.Time.TotalHours = 2.0; WeatherSystem.RecalculateForTests(w3);
            p3.FlashlightOn = false; p3.FlashlightOn = false; day.FacingX = -1; day.FacingY = 0;
            Assert.False(ZombieSystem.CanSee(w3, day, p3));
            p3.FlashlightOn = true;
            // A lit flashlight increases how far a zombie notices the player at night.
            Assert.True(SurvivalSystem.GetVisionRadiusTiles(w3, p3) > 5f);
            p3.FlashlightOn = false;

            WorldState w4 = TestSupport.FlatWorld();
            CharacterState p4 = w4.Player; p4.X = TestSupport.Px(40); p4.Y = TestSupport.Px(40);
            w4.Time.TotalHours = 12.0; WeatherSystem.RecalculateForTests(w4);
            Zombie watcher = TestSupport.AddZombie(w4, 46.5f, 40); watcher.FacingX = -1; watcher.FacingY = 0; watcher.VisionRangeTiles = 8.5f;
            Assert.True(ZombieSystem.CanSee(w4, watcher, p4));
            p4.IsSneaking = true;
            Assert.False(ZombieSystem.CanSee(w4, watcher, p4));
            p4.IsSneaking = false;
            // Very close targets are noticed even when facing away.
            watcher.FacingX = 1f; watcher.X = TestSupport.Px(41.4f); watcher.Y = TestSupport.Px(40); watcher.IdleTimer = 99f;
            Assert.True(ZombieSystem.CanSee(w4, watcher, p4));
        }

        /// <summary>
        /// Tests that zombies hearing responds to noise radius walls weather and then loses the trail
        /// </summary>
        [Fact]
        public void Zombies_HearingRespondsToNoiseRadiusWallsWeatherAndThenLosesTheTrail()
        {
            WorldState w = TestSupport.FlatWorld();
            w.Player.X = TestSupport.Px(10); w.Player.Y = TestSupport.Px(10);
            w.Time.TotalHours = 12.0; w.Weather.Current = WeatherKind.Clear; w.Weather.Intensity = 0.2f; WeatherSystem.RecalculateForTests(w);
            Zombie z = TestSupport.AddZombie(w, 60, 60); z.FacingX = 1f; z.FacingY = 0f; z.VisionRangeTiles = 8f;
            ZombieSystem.EmitNoise(w, TestSupport.Px(60), TestSupport.Px(70), 14f, 1f, NoiseType.Gunshot, 0.4f);
            ZombieSystem.Update(w, 0.001f, 0.05f, null, false);
            Assert.Equal(ZombieState.Alert, z.State);
            Assert.False(z.HasTarget);
            Assert.Equal(TestSupport.Px(60), z.LastKnownX, 2);
            Assert.Equal(TestSupport.Px(70), z.LastKnownY, 2);
            // Too small a noise radius does not reach the zombie.
            WorldState w2 = TestSupport.FlatWorld();
            w2.Player.X = TestSupport.Px(10); w2.Player.Y = TestSupport.Px(10);
            w2.Time.TotalHours = 12.0; WeatherSystem.RecalculateForTests(w2);
            Zombie z2 = TestSupport.AddZombie(w2, 60, 60);
            ZombieSystem.EmitNoise(w2, TestSupport.Px(65), TestSupport.Px(60), 3f, 1f, NoiseType.Footstep, 0.2f);
            ZombieSystem.Update(w2, 0.001f, 0.05f, null, false);
            Assert.NotEqual(ZombieState.Alert, z2.State);
            // Walls muffle noise: same distance, with and without a wall line.
            WorldState walled = TestSupport.FlatWorld(); walled.Player.X = TestSupport.Px(10); walled.Player.Y = TestSupport.Px(10);
            walled.Time.TotalHours = 12.0; WeatherSystem.RecalculateForTests(walled);
            Zombie zw = TestSupport.AddZombie(walled, 60, 60);
            for (int y = 55; y <= 65; y++) TestSupport.SetTile(walled, 64, y, TileKind.Wall);
            ZombieSystem.EmitNoise(walled, TestSupport.Px(68), TestSupport.Px(60), 12f, 1f, NoiseType.WindowBreak, 0.3f);
            ZombieSystem.Update(walled, 0.001f, 0.05f, null, false);
            Assert.NotEqual(ZombieState.Alert, zw.State);
            // Storms mask hearing: a noise that works in clear weather is missed in a storm.
            WorldState storm = TestSupport.FlatWorld(); storm.Player.X = TestSupport.Px(10); storm.Player.Y = TestSupport.Px(10);
            storm.Time.TotalHours = 12.0; storm.Weather.Current = WeatherKind.Storm; storm.Weather.Intensity = 0.95f; WeatherSystem.RecalculateForTests(storm);
            Zombie zs = TestSupport.AddZombie(storm, 60, 60);
            ZombieSystem.EmitNoise(storm, TestSupport.Px(68), TestSupport.Px(60), 15f, 1f, NoiseType.Gunshot, 0.3f);
            ZombieSystem.Update(storm, 0.001f, 0.05f, null, false);
            Assert.NotEqual(ZombieState.Alert, zs.State);
            Assert.True(WeatherSystem.GetHearingMultiplier(storm) < 0.6f);

            // Memory: a chasing zombie loses the player after the memory timer, investigates, then searches.
            WorldState w3 = TestSupport.FlatWorld();
            CharacterState p3 = w3.Player; p3.X = TestSupport.Px(40); p3.Y = TestSupport.Px(40);
            w3.Time.TotalHours = 12.0; WeatherSystem.RecalculateForTests(w3);
            Zombie chaser = TestSupport.AddZombie(w3, 43, 40); chaser.FacingX = -1; chaser.FacingY = 0; chaser.MemoryDuration = 1.2f; chaser.VisionRangeTiles = 9f;
            ZombieSystem.Update(w3, 0.001f, 0.05f, null, false);
            Assert.True(chaser.HasTarget);
            TickZombies(w3, 0.3f);
            Assert.Equal(ZombieState.Chase, chaser.State);
            // Teleport the player far behind a wall wall to break line of sight.
            for (int y = 35; y <= 45; y++) TestSupport.SetTile(w3, 46, y, TileKind.Wall);
            p3.X = TestSupport.Px(80); p3.Y = TestSupport.Px(80);
            TickZombies(w3, 1.6f);
            Assert.False(chaser.HasTarget, "Zombie must forget a target after its memory expires.");
            Assert.True(chaser.State == ZombieState.Investigate || chaser.State == ZombieState.Search, "Lost zombie should investigate/search, was " + chaser.State);
            TickZombies(w3, 7f);
            Assert.True(chaser.State == ZombieState.Search || chaser.State == ZombieState.Wander || chaser.State == ZombieState.Idle);
            Assert.NotEqual(ZombieState.Chase, chaser.State);
        }

        /// <summary>
        /// Tests that zombies types hordes share alerts move with separation and stagger differently
        /// </summary>
        [Fact]
        public void Zombies_TypesHordesShareAlertsMoveWithSeparationAndStaggerDifferently()
        {
            WorldState w = TestSupport.FlatWorld();
            CharacterState p = w.Player; p.X = TestSupport.Px(40); p.Y = TestSupport.Px(40);
            w.Time.TotalHours = 12.0; WeatherSystem.RecalculateForTests(w);
            Zombie seer = TestSupport.AddZombie(w, 43, 40); seer.FacingX = -1; seer.FacingY = 0; seer.VisionRangeTiles = 9f;
            Zombie neighbour = TestSupport.AddZombie(w, 44, 41); neighbour.FacingX = 1; neighbour.FacingY = 0;
            Zombie farAway = TestSupport.AddZombie(w, 80, 80); farAway.FacingX = 1; farAway.FacingY = 0;
            ZombieSystem.Update(w, 0.001f, 0.05f, null, false);
            Assert.True(seer.HasTarget);
            Assert.True(neighbour.HasTarget, "Nearby zombies should share a sighting.");
            Assert.Equal(0, neighbour.TargetSurvivorId);
            Assert.False(farAway.HasTarget);

            // Different types have meaningfully different stats and behaviour.
            WorldState statsWorld = TestSupport.FlatWorld();
            Zombie standard = TestSupport.AddZombie(statsWorld, 20, 20, ZombieType.Standard);
            Zombie runner = TestSupport.AddZombie(statsWorld, 30, 20, ZombieType.Runner);
            Zombie brute = TestSupport.AddZombie(statsWorld, 40, 20, ZombieType.Brute);
            Zombie crawler = TestSupport.AddZombie(statsWorld, 50, 20, ZombieType.Crawler);
            Zombie fresh = TestSupport.AddZombie(statsWorld, 60, 20, ZombieType.RecentlyInfected);
            Zombie deteriorated = TestSupport.AddZombie(statsWorld, 70, 20, ZombieType.Deteriorated);
            Assert.True(runner.Speed > standard.Speed * 1.5f);
            Assert.True(brute.Health > standard.Health * 2f);
            Assert.True(brute.Speed < standard.Speed);
            Assert.True(crawler.IsCrawling && crawler.LegsCrippled);
            Assert.True(deteriorated.Health < standard.Health);
            Assert.True(fresh.Speed > standard.Speed);
            ZombieSystem.TriggerStagger(standard, 1f); ZombieSystem.TriggerStagger(brute, 1f);
            Assert.True(standard.StaggerTimer > brute.StaggerTimer + 0.3f);
            // Runner traverses more ground in the same time than the standard zombie.
            WorldState moveWorld = TestSupport.FlatWorld(); moveWorld.Player.X = TestSupport.Px(5); moveWorld.Player.Y = TestSupport.Px(5);
            Zombie movingRunner = TestSupport.AddZombie(moveWorld, 30, 30, ZombieType.Runner);
            Zombie movingStandard = TestSupport.AddZombie(moveWorld, 30, 40, ZombieType.Standard);
            float rStart = movingRunner.X, sStart = movingStandard.X;
            movingRunner.LastKnownX = TestSupport.Px(42); movingRunner.LastKnownY = TestSupport.Px(30); movingRunner.State = ZombieState.Investigate;
            movingStandard.LastKnownX = TestSupport.Px(42); movingStandard.LastKnownY = TestSupport.Px(40); movingStandard.State = ZombieState.Investigate;
            movingRunner.HasTarget = false; movingStandard.HasTarget = false; movingRunner.PathRefreshTimer = 0f; movingStandard.PathRefreshTimer = 0f;
            TickZombies(moveWorld, 1.5f);
            Assert.True(Math.Abs(movingRunner.X - rStart) > Math.Abs(movingStandard.X - sStart) * 1.4f);

            // Separation keeps a converging group from collapsing into one rigid stack.
            WorldState crowd = TestSupport.FlatWorld(); crowd.Player.X = TestSupport.Px(5); crowd.Player.Y = TestSupport.Px(5);
            List<Zombie> group = new List<Zombie>();
            for (int i = 0; i < 4; i++)
            {
                Zombie g = TestSupport.AddZombie(crowd, 40 + i * 0.15f, 40, ZombieType.Standard);
                g.State = ZombieState.Investigate; g.LastKnownX = TestSupport.Px(46); g.LastKnownY = TestSupport.Px(40); g.PathRefreshTimer = 0f;
                group.Add(g);
            }
            TickZombies(crowd, 2.0f);
            float minDist = float.MaxValue;
            for (int i = 0; i < group.Count; i++)
                for (int j = i + 1; j < group.Count; j++)
                    minDist = Math.Min(minDist, GridNavigation.DistanceTiles(group[i].X, group[i].Y, group[j].X, group[j].Y));
            Assert.True(minDist > 0.25f * TestSupport.Ts, "Zombies should separate instead of stacking on top of each other.");
        }

        /// <summary>
        /// Tests that zombies melee attacks injure the player with cooldown and can be barricaded out
        /// </summary>
        [Fact]
        public void Zombies_MeleeAttacksInjureThePlayerWithCooldownAndCanBeBarricadedOut()
        {
            WorldState w = TestSupport.FlatWorld();
            w.Rules.InfectionEnabled = false;
            CharacterState p = w.Player; p.X = TestSupport.Px(40); p.Y = TestSupport.Px(40);
            w.Time.TotalHours = 12.0; WeatherSystem.RecalculateForTests(w);
            Zombie attacker = TestSupport.AddZombie(w, 41, 40, ZombieType.Standard);
            attacker.State = ZombieState.Chase; attacker.HasTarget = true; attacker.TargetSurvivorId = 0; attacker.LastKnownX = p.X; attacker.LastKnownY = p.Y; attacker.MemoryTimer = 20f;
            float hpBefore = HealthSystem.OverallHealthPercent(p);
            int guard = 0;
            while (HealthSystem.OverallHealthPercent(p) >= hpBefore - 0.1f && guard++ < 200)
            {
                ZombieSystem.Update(w, 0.05f / 60f, 0.05f, null, false);
                if (attacker.AttackCooldown > 0f && p.Body.Sum(b => b.Injuries.Count) > 0) break;
            }
            Assert.True(p.Body.Sum(b => b.Injuries.Count) > 0, "A zombie in melee range should land a wound.");
            Assert.True(HealthSystem.OverallHealthPercent(p) < hpBefore);
            Assert.True(p.Survival.Fear > 0f);
            float hpAfter = HealthSystem.OverallHealthPercent(p);
            // Attack cooldown prevents an immediate second hit.
            ZombieSystem.Update(w, 0.001f, 0.05f, null, false);
            Assert.True(attacker.AttackCooldown > 0f);
            Assert.Equal(hpAfter, HealthSystem.OverallHealthPercent(p), 3);

            // Corridor with a barricaded door: the zombie must smash the barricade, then the door, before reaching the player.
            WorldState w2 = TestSupport.FlatWorld();
            w2.Rules.InfectionEnabled = false;
            CharacterState p2 = w2.Player; p2.X = TestSupport.Px(36); p2.Y = TestSupport.Px(40);
            w2.Time.TotalHours = 12.0; WeatherSystem.RecalculateForTests(w2);
            for (int x = 36; x <= 46; x++)
            {
                if (w2.TileAt(x, 39).Kind == TileKind.Grass) TestSupport.SetTile(w2, x, 39, TileKind.Wall);
                if (w2.TileAt(x, 41).Kind == TileKind.Grass) TestSupport.SetTile(w2, x, 41, TileKind.Wall);
            }
            Tile door = w2.TileAt(40, 40);
            door.Kind = TileKind.Door; door.Open = false; door.Locked = false; door.MaxStructureHp = 70f; door.StructureHp = 70f;
            door.MaxBarricadeHp = 320f; door.BarricadeHp = 80f;
            Zombie banger = TestSupport.AddZombie(w2, 43, 40, ZombieType.Standard);
            banger.State = ZombieState.Chase; banger.HasTarget = true; banger.TargetSurvivorId = 0; banger.LastKnownX = p2.X; banger.LastKnownY = p2.Y; banger.MemoryTimer = 60f; banger.AttackCooldown = 0f;
            float initialBarr = door.BarricadeHp;
            for (int i = 0; i < 300 && door.BarricadeHp > 0f; i++) ZombieSystem.Update(w2, 0.05f / 60f, 0.05f, null, false);
            Assert.True(door.BarricadeHp < initialBarr, "Zombie should have attacked the barricade.");
            Assert.Equal(0f, door.BarricadeHp, 2);
            Assert.True(door.Kind == TileKind.Door || door.Kind == TileKind.Rubble);
            for (int i = 0; i < 500 && door.Kind == TileKind.Door; i++) ZombieSystem.Update(w2, 0.05f / 60f, 0.05f, null, false);
            Assert.Equal(TileKind.Rubble, door.Kind);
            Assert.True(door.Open);
        }

        /// <summary>
        /// Tests that combat melee localizes damage cripples knocks down and executes
        /// </summary>
        [Fact]
        public void Combat_MeleeLocalizesDamageCripplesKnocksDownAndExecutes()
        {
            WorldState w = TestSupport.FlatWorld();
            w.Rules.InfectionEnabled = false;
            CharacterState p = w.Player; p.X = TestSupport.Px(40); p.Y = TestSupport.Px(40);
            TestSupport.SetSkill(p, SkillType.Melee, 5); TestSupport.SetSkill(p, SkillType.Strength, 3);
            TestSupport.EquipWeapon(p, "baseball_bat", 1f);
            Zombie target = TestSupport.AddZombie(w, 41.2f, 40, ZombieType.Standard);
            target.Health = 200f; target.MaxHealth = 200f; target.HeadHp = 80f; target.ArmsHp = 80f; target.LegsHp = 80f;
            float batCondition = p.Equipment.Weapon.Condition;
            float stamina = p.Survival.Stamina;
            bool hit = false;
            for (int i = 0; i < 30 && !hit; i++)
            {
                TestSupport.ResetCooldowns(p);
                hit = CombatSystem.Attack(w, p, target.X, target.Y, null);
            }
            Assert.True(hit, "A trained bat swing should connect with a stationary target.");
            Assert.True(target.Health < 200f);
            Assert.True(p.Equipment.Weapon.Condition < batCondition);
            Assert.True(p.Survival.Stamina < stamina);
            Assert.True(p.Skills.Experience(SkillType.Melee) > 0f || p.Skills.Level(SkillType.Melee) >= 5);
            // Immediate second attack is blocked by cooldown; exhaustion also blocks attacks.
            p.Survival.Stamina = SurvivalSystem.MaxStamina(p);
            Assert.True(p.AttackCooldown > 0f);
            Assert.False(CombatSystem.Attack(w, p, target.X, target.Y, null));
            p.AttackCooldown = 0f; p.Survival.Stamina = 0f;
            Assert.False(CombatSystem.Attack(w, p, target.X, target.Y, null));
            p.Survival.Stamina = 100f;

            // Localized head hit kills a weakened zombie and creates a corpse.
            WorldState hw = TestSupport.FlatWorld(); CharacterState hp = hw.Player; hp.X = TestSupport.Px(40); hp.Y = TestSupport.Px(40);
            Zombie headTarget = TestSupport.AddZombie(hw, 41, 40);
            headTarget.Health = 38f; headTarget.HeadHp = 12f;
            int corpses = hw.Corpses.Count;
            bool killed = CombatSystem.ApplyZombieDamage(hw, headTarget, 20f, HitZone.Head, hp, ItemDatabase.Get("baseball_bat"), false, 0f, null);
            Assert.True(killed);
            Assert.True(headTarget.IsDead);
            Assert.Equal(ZombieState.Dead, headTarget.State);
            Assert.Equal(corpses + 1, hw.Corpses.Count);
            Assert.True(hw.TotalZombiesKilled >= 1);
            // Localized arm and leg damage cripple specific behaviours: arms reduce attack, legs force a fall then a crawl.
            Zombie armTarget = TestSupport.AddZombie(hw, 42, 41);
            armTarget.ArmsHp = 4f;
            float damageBefore = armTarget.Damage;
            CombatSystem.ApplyZombieDamage(hw, armTarget, 18f, HitZone.Arm, hp, null, false, 0f, null);
            Assert.True(armTarget.ArmsCrippled);
            Assert.True(armTarget.Damage < damageBefore);
            Zombie legTarget = TestSupport.AddZombie(hw, 43, 41);
            legTarget.LegsHp = 4f;
            CombatSystem.ApplyZombieDamage(hw, legTarget, 18f, HitZone.Leg, hp, null, false, 0f, null);
            Assert.True(legTarget.LegsCrippled);
            Assert.Equal(ZombieState.Fallen, legTarget.State);
            // Execute the downed zombie from nearby.
            hp.X = legTarget.X - 0.9f * TestSupport.Ts; hp.Y = legTarget.Y; TestSupport.ResetCooldowns(hp);
            Assert.True(CombatSystem.Execute(hw, hp, legTarget.X, legTarget.Y, null));
            Assert.True(legTarget.IsDead);
            // A leg-crippled zombie that is not executed rises as a crawler.
            Zombie crawlerToBe = TestSupport.AddZombie(hw, 45, 42);
            crawlerToBe.LegsHp = 4f;
            CombatSystem.ApplyZombieDamage(hw, crawlerToBe, 18f, HitZone.Leg, hp, null, false, 0f, null);
            Assert.Equal(ZombieState.Fallen, crawlerToBe.State);
            for (int i = 0; i < 80; i++) ZombieSystem.Update(hw, 0.05f / 60f, 0.05f, null, false);
            Assert.True(crawlerToBe.IsCrawling, "Leg-crippled zombies should rise as crawlers.");
            Assert.NotEqual(ZombieState.Fallen, crawlerToBe.State);
            // Push staggers or knocks down without dealing direct health damage.
            WorldState pw = TestSupport.FlatWorld(); CharacterState pp = pw.Player; pp.X = TestSupport.Px(40); pp.Y = TestSupport.Px(40);
            Zombie pushed = TestSupport.AddZombie(pw, 41, 40); float pushedHp = pushed.Health; TestSupport.ResetCooldowns(pp);
            Assert.True(CombatSystem.Push(pw, pp, pushed.X, pushed.Y, null));
            Assert.Equal(pushedHp, pushed.Health, 2);
            Assert.True(pushed.State == ZombieState.Fallen || pushed.State == ZombieState.Stagger);
            // A nearly broken weapon breaks after use and is unequipped.
            TestSupport.EquipWeapon(pp, "crowbar", 0.004f);
            Zombie dummy = TestSupport.AddZombie(pw, 41.1f, 40.5f);
            pp.AttackCooldown = 0f; pp.Survival.Stamina = 100f;
            CombatSystem.Attack(pw, pp, dummy.X, dummy.Y, null);
            Assert.Null(pp.Equipment.Weapon);
        }

        /// <summary>
        /// Tests that combat firearms use ammo reload at range noise durability and spread
        /// </summary>
        [Fact]
        public void Combat_FirearmsUseAmmoReloadAtRangeNoiseDurabilityAndSpread()
        {
            WorldState w = TestSupport.FlatWorld();
            w.Rules.InfectionEnabled = false;
            CharacterState p = w.Player; p.X = TestSupport.Px(40); p.Y = TestSupport.Px(40);
            p.IsSneaking = false; p.IsRunning = false;
            TestSupport.SetSkill(p, SkillType.Firearms, 6);
            w.Time.TotalHours = 12.0; WeatherSystem.RecalculateForTests(w);
            TestSupport.EquipWeapon(p, "pistol", 1f, 2);
            TestSupport.Give(p, "ammo_9mm", 12);
            Zombie z = TestSupport.AddZombie(w, 43, 40);
            z.Health = 300f; z.MaxHealth = 300f; z.HeadHp = 60f; z.ArmsHp = 80f; z.LegsHp = 80f;
            float hpBefore = z.Health;
            int hits = 0;
            for (int i = 0; i < 8 && hits == 0; i++)
            {
                p.AttackCooldown = 0f; p.Survival.Stamina = 100f;
                p.Equipment.Weapon.AmmoInMag = 2;
                bool fired = CombatSystem.Attack(w, p, z.X, z.Y, null);
                if (z.Health < hpBefore) hits++;
                // Every shot produces gunshot noise and decrements the magazine.
                Assert.Equal(1, p.Equipment.Weapon.AmmoInMag);
                Assert.Contains(w.Noises, n => n.Type == NoiseType.Gunshot && n.Radius > 20f);
            }
            Assert.True(hits > 0, "Repeated aimed pistol shots should hit the target.");
            Assert.True(z.Health < hpBefore);
            Assert.True(p.Skills.Experience(SkillType.Firearms) > 0f || p.Skills.Level(SkillType.Firearms) >= 6);
            // Cooldown blocks an immediate second shot.
            Assert.True(p.AttackCooldown > 0f);
            float hpAfter = z.Health;
            Assert.False(CombatSystem.Attack(w, p, z.X, z.Y, null));
            Assert.Equal(hpAfter, z.Health, 2);

            // Reload uses carried ammunition and cannot exceed magazine capacity.
            p.AttackCooldown = 0f;
            p.Equipment.Weapon.AmmoInMag = 0;
            Assert.False(CombatSystem.Attack(w, p, z.X, z.Y, null)); // empty gun: no shot
            int ammoBefore = InventorySystem.CountItem(p.Inventory, "ammo_9mm");
            Assert.True(CombatSystem.Reload(w, p, null));
            Assert.Equal(12, p.Equipment.Weapon.AmmoInMag);
            Assert.Equal(ammoBefore - 12, InventorySystem.CountItem(p.Inventory, "ammo_9mm"));
            Assert.False(CombatSystem.Reload(w, p, null)); // already full
            Assert.True(p.AttackCooldown > 0f);

            // Shotgun pellets and spread: close target takes a heavy hit; gunshot noise can attract a distant zombie.
            WorldState sw = TestSupport.FlatWorld(); CharacterState sp = sw.Player; sp.X = TestSupport.Px(40); sp.Y = TestSupport.Px(40);
            TestSupport.SetSkill(sp, SkillType.Firearms, 8);
            TestSupport.EquipWeapon(sp, "shotgun", 1f, 1);
            Zombie close = TestSupport.AddZombie(sw, 41.6f, 40); close.Health = 400f; close.MaxHealth = 400f; close.HeadHp = 100f; close.ArmsHp = 100f; close.LegsHp = 100f;
            Zombie listener = TestSupport.AddZombie(sw, 58, 40); listener.FacingX = 1; listener.FacingY = 0; listener.HasTarget = false; listener.State = ZombieState.Idle; listener.IdleTimer = 99f;
            sw.Time.TotalHours = 12.0; WeatherSystem.RecalculateForTests(sw);
            sp.AttackCooldown = 0; sp.Survival.Stamina = 100f;
            CombatSystem.Attack(sw, sp, close.X, close.Y, null);
            Assert.True(close.Health < 400f - 20f, "Shotgun should deal meaningful close-range damage.");
            ZombieSystem.Update(sw, 0.001f, 0.05f, null, false);
            Assert.NotEqual(ZombieState.Idle, listener.State);
            Assert.True(listener.State == ZombieState.Alert || listener.State == ZombieState.Investigate);
            // Wrong ammo cannot reload; gunshot does not hurt a target hidden behind a closed wall.
            WorldState bw = TestSupport.FlatWorld(); CharacterState bp = bw.Player; bp.X = TestSupport.Px(40); bp.Y = TestSupport.Px(40);
            TestSupport.EquipWeapon(bp, "rifle", 1f, 1);
            TestSupport.Give(bp, "ammo_9mm", 5);
            Assert.False(CombatSystem.Reload(bw, bp, null));
            for (int y = 37; y <= 43; y++) TestSupport.SetTile(bw, 42, y, TileKind.Wall);
            Zombie behind = TestSupport.AddZombie(bw, 45, 40); float behindHp = behind.Health;
            TestSupport.SetSkill(bp, SkillType.Firearms, 10);
            CombatSystem.Attack(bw, bp, behind.X, behind.Y, null);
            Assert.Equal(behindHp, behind.Health, 2);
            // Melee weapon attack profiles come from the equipped item and fists are the fallback.
            WorldState mw = TestSupport.FlatWorld(); CharacterState mp = mw.Player;
            MeleeProfile fists = CombatSystem.GetMeleeProfile(mp);
            Assert.Equal("Fists", fists.Name);
            Assert.True(fists.IsFists);
            TestSupport.EquipWeapon(mp, "machete", 0.9f);
            MeleeProfile machete = CombatSystem.GetMeleeProfile(mp);
            Assert.Equal("Machete", machete.Name);
            Assert.True(machete.Damage > fists.Damage * 3f);
            Assert.True(machete.RangeTiles > fists.RangeTiles);
            Assert.False(CombatSystem.IsFirearmEquipped(mp));
            TestSupport.EquipWeapon(mp, "smg", 1f, 30);
            Assert.True(CombatSystem.IsFirearmEquipped(mp));
        }

        /// <summary>
        /// Tests that zombies spike traps damage zombies and wear out
        /// </summary>
        [Fact]
        public void Zombies_SpikeTrapsDamageZombiesAndWearOut()
        {
            WorldState w = TestSupport.FlatWorld();
            w.Player.X = TestSupport.Px(10); w.Player.Y = TestSupport.Px(10);
            Tile trap = w.TileAt(40, 40);
            trap.Kind = TileKind.Furniture; trap.Prop = PropKind.Trap; trap.MaxStructureHp = 55f; trap.StructureHp = 2f; trap.PlayerBuilt = true;
            w.Constructions.Add(new ConstructionRecord { Id = w.NextId(), Type = ConstructionType.Trap, TileX = 40, TileY = 40, Health = 2f });
            Zombie z = TestSupport.AddZombie(w, 40, 40);
            z.Health = 200f; z.MaxHealth = 200f; z.LegsHp = 100f;
            z.IdleTimer = 99f;
            ZombieSystem.Update(w, 0.01f, 0.05f, null, false);
            Assert.True(z.Health < 200f, "Standing on a spike trap should hurt the zombie.");
            Assert.Equal(1f, trap.StructureHp, 2);
            // Cooldown prevents triggering the same trap every frame.
            float hpAfterFirst = z.Health;
            ZombieSystem.Update(w, 0.01f, 0.05f, null, false);
            Assert.Equal(hpAfterFirst, z.Health, 2);
            // After the cooldown the second charge fires and the trap is consumed.
            for (int i = 0; i < 100 && trap.StructureHp > 0f; i++) ZombieSystem.Update(w, 0.05f / 60f, 0.05f, null, false);
            Assert.Equal(0f, trap.StructureHp, 2);
            Assert.NotEqual(PropKind.Trap, trap.Prop);
            Assert.True(z.Health < hpAfterFirst);
        }
    }
}
