// --------------------------------------------------------------------------
//  File: EnemiesAndBossTests.cs
//  Alis: INFERNAL PROTOCOL - enemy archetypes, AI, animations, coordination, arenas and bosses
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Alis.Sample.InfernalProtocol.Test
{
    /// <summary>
    /// The enemies and boss tests class
    /// </summary>
    public class EnemiesAndBossTests
    {
        /// <summary>
        /// Trainings the arena
        /// </summary>
        /// <returns>The game</returns>
        private static InfernalGame TrainingArena()
        {
            InfernalGame game = InfernalTestSupport.NewGame();
            game.DebugGodMode = true;
            game.Enemies.Reset();
            game.Projectiles.Reset();
            game.Level.Arenas[0].Completed = true;
            game.Level.Arenas[1].Completed = true;
            game.CombatDirector.SyncCompletedArenas();
            InfernalTestSupport.Teleport(game, 10.5f, 16.5f, 0f);
            return game;
        }

        /// <summary>
        /// Tests that enemy database should provide all eight archetypes and full state enums
        /// </summary>
        [Fact]
        public void EnemyDatabase_ShouldProvideAllEightArchetypesAndFullStateEnums()
        {
            Assert.Equal(8, Enum.GetValues(typeof(EnemyKind)).Length);
            foreach (EnemyKind kind in Enum.GetValues(typeof(EnemyKind)))
            {
                EnemyStats stats = EnemyDatabase.Get(kind);
                Assert.Equal(kind, stats.Kind);
                Assert.False(string.IsNullOrWhiteSpace(stats.Name));
                Assert.StartsWith("Enemies/", stats.Sheet);
                Assert.EndsWith(".bmp", stats.Sheet);
                Assert.True(stats.Health > 0f && stats.Speed > 0f && stats.Damage > 0f);
                Assert.True(stats.Radius > 0.2f && stats.Width > 0.5f && stats.Height > 1f);
                Assert.True(stats.AttackRange > 0f && stats.PreferredRange > 0f);
            }

            Assert.True(EnemyDatabase.Get(EnemyKind.ArmoredBrute).ArmoredFront);
            Assert.True(EnemyDatabase.Get(EnemyKind.HellKnight).Speed > EnemyDatabase.Get(EnemyKind.ArmoredBrute).Speed);
            Assert.True(EnemyDatabase.Get(EnemyKind.Cacodemon).Flying);
            Assert.True(EnemyDatabase.Get(EnemyKind.Arachnoid).HasWeapon);
            Assert.True(EnemyDatabase.Get(EnemyKind.Summoner).Summoner);
            Assert.True(EnemyDatabase.Get(EnemyKind.DreadLord).Health > EnemyDatabase.Get(EnemyKind.HellWalker).Health * 4f);

            Assert.Equal(12, Enum.GetValues(typeof(EnemyAIState)).Length);
            Assert.Equal(12, Enum.GetValues(typeof(EnemyAnimState)).Length);
            foreach (string name in new[] { "Idle", "Patrol", "Chase", "Approach", "Attack", "RangedAttack", "Dodge", "Staggered", "Stunned", "Damaged", "Dying", "Dead" })
            {
                Assert.Contains(name, Enum.GetNames(typeof(EnemyAIState)));
            }

            foreach (string name in new[] { "Idle", "Walk", "Run", "Attack", "RangedAttack", "MeleeAttack", "Hit", "Staggered", "Stunned", "Burning", "Dying", "Dead" })
            {
                Assert.Contains(name, Enum.GetNames(typeof(EnemyAnimState)));
            }

            Assert.Equal(3, EnemyDatabase.BossKinds.Count);
            Assert.True(EnemyDatabase.BossKinds.Contains(BossKind.AbyssalTitan));
            Assert.True(EnemyDatabase.BossKinds.Contains(BossKind.IronDevourer));
            Assert.True(EnemyDatabase.BossKinds.Contains(BossKind.VoidSovereign));
            foreach (BossKind kind in EnemyDatabase.BossKinds)
            {
                BossStats stats = EnemyDatabase.GetBoss(kind);
                Assert.Equal(kind, stats.Kind);
                Assert.StartsWith("Bosses/", stats.Sheet);
                Assert.True(stats.Health >= 1500f);
                Assert.True(stats.Width >= 3f && stats.Height >= 3.5f);
                Assert.False(string.IsNullOrWhiteSpace(stats.WeakPoint));
            }
        }

        /// <summary>
        /// Tests that enemy animation should resolve states frames and independent orientation
        /// </summary>
        [Fact]
        public void EnemyAnimation_ShouldResolveStatesFramesAndIndependentOrientation()
        {
            InfernalGame game = TrainingArena();
            Enemy e = InfernalTestSupport.SpawnEnemyAt(game, EnemyKind.Imp, 13.5f, 16.5f, (float)Math.PI);
            e.State = EnemyAIState.Chase;
            e.AnimTime = 0f;
            e.AnimState = EnemyAnimation.ResolveState(e);
            Assert.Equal(EnemyAnimState.Run, e.AnimState);
            Assert.Equal(EnemyAnimation.RowWalkA, EnemyAnimation.RowFor(e));
            e.AnimTime = 0.2f;
            Assert.Equal(EnemyAnimation.RowWalkB, EnemyAnimation.RowFor(e));
            e.Stats = EnemyDatabase.Get(EnemyKind.HellKnight);
            e.State = EnemyAIState.Chase;
            e.AnimTime = 0f;
            e.AnimState = EnemyAnimation.ResolveState(e);
            Assert.Equal(EnemyAnimState.Run, e.AnimState);
            Assert.InRange(EnemyAnimation.RowFor(e), 1, 2);
            e.State = EnemyAIState.RangedAttack;
            e.AnimTime = 0f;
            e.AnimState = EnemyAnimation.ResolveState(e);
            Assert.Equal(EnemyAnimState.RangedAttack, e.AnimState);
            Assert.Equal(EnemyAnimation.RowAttackA, EnemyAnimation.RowFor(e));
            e.AnimTime = 0.1f;
            Assert.Equal(EnemyAnimation.RowAttackB, EnemyAnimation.RowFor(e));
            e.State = EnemyAIState.Staggered;
            e.AnimState = EnemyAnimation.ResolveState(e);
            Assert.Equal(EnemyAnimation.RowStagger, EnemyAnimation.RowFor(e));
            e.State = EnemyAIState.Dying;
            e.AnimState = EnemyAnimation.ResolveState(e);
            Assert.Equal(EnemyAnimation.RowDeath, EnemyAnimation.RowFor(e));
            e.State = EnemyAIState.Chase;
            e.HitFlash = 0.9f;
            e.AnimState = EnemyAnimation.ResolveState(e);
            Assert.Equal(EnemyAnimState.Hit, e.AnimState);
            e.HitFlash = 0f;
            e.BurnTimer = 2f;
            e.AnimState = EnemyAnimation.ResolveState(e);
            Assert.Equal(EnemyAnimState.Burning, e.AnimState);
            e.BurnTimer = 0f;
            e.State = EnemyAIState.Damaged;
            e.HitStun = 0.2f;
            e.AnimState = EnemyAnimation.ResolveState(e);
            Assert.Equal(EnemyAnimState.Hit, e.AnimState);
            e.HitStun = 0f;
            e.State = EnemyAIState.Patrol;
            e.AnimState = EnemyAnimation.ResolveState(e);
            Assert.Equal(EnemyAnimState.Walk, e.AnimState);
            e.State = EnemyAIState.Idle;
            e.AnimState = EnemyAnimation.ResolveState(e);
            Assert.Equal(EnemyAnimState.Idle, e.AnimState);

            // Animation state and orientation remain independent axes.
            e.State = EnemyAIState.Chase;
            e.Facing = (float)Math.PI;
            e.Position = new Vec2(13.5f, 16.5f);
            e.RefreshOrientation(game.Player.Position);
            EnemyOrientation front = e.Orientation;
            e.AnimState = EnemyAnimState.Run;
            e.AnimTime = 0.4f;
            e.RefreshOrientation(game.Player.Position);
            Assert.Equal(front, e.Orientation);
            Assert.Equal(EnemyOrientation.Front, front);
            // A staggered enemy still displays the same directional sprite column.
            e.State = EnemyAIState.Staggered;
            e.RefreshOrientation(game.Player.Position);
            Assert.Equal(front, e.Orientation);
        }

        /// <summary>
        /// Tests that enemy ai should chase melee ranged dodge summon and avoid walls
        /// </summary>
        [Fact]
        public void EnemyAI_ShouldChaseMeleeRangedDodgeSummonAndAvoidWalls()
        {
            // Melee pursuit and attack damages the player.
            InfernalGame meleeGame = TrainingArena();
            meleeGame.DebugGodMode = false;
            meleeGame.Player.Reset(new Vec2(10.5f, 16.5f), 0f);
            meleeGame.Resources.RestoreState(100f, 0f, 50f, 50f, 2, 100f, 100f, 240f, 120f);
            meleeGame.Resources.SetHealth(100f);
            Enemy walker = InfernalTestSupport.SpawnEnemyAt(meleeGame, EnemyKind.HellWalker, 13.2f, 16.5f, (float)Math.PI);
            walker.AttackCooldown = 0f;
            float startDist = Vec2.Distance(walker.Position, meleeGame.Player.Position);
            InfernalTestSupport.Step(meleeGame, 2.5f);
            Assert.True(Vec2.Distance(walker.Position, meleeGame.Player.Position) < startDist);
            Assert.True(meleeGame.Resources.Health < 100f, "Hell Walker should close in and melee the player");
            Assert.True(meleeGame.Map.IsPositionFree(walker.Position, walker.Radius * 0.8f));
            Assert.True(meleeGame.Statistics.DamageTaken > 0f);

            // Ranged imp fires projectiles and dodges sideways.
            InfernalGame rangedGame = TrainingArena();
            Enemy imp = InfernalTestSupport.SpawnEnemyAt(rangedGame, EnemyKind.Imp, 14.2f, 16.5f, (float)Math.PI);
            imp.AttackCooldown = 0f;
            imp.SpecialCooldown = 0f;
            bool sawRanged = false;
            bool sawDodge = false;
            for (int i = 0; i < 180; i++)
            {
                rangedGame.Update(1f / 60f);
                if (imp.State == EnemyAIState.RangedAttack || rangedGame.Projectiles.ActiveCount > 0) sawRanged = true;
                if (imp.State == EnemyAIState.Dodge || imp.DodgeTimer > 0f) sawDodge = true;
            }

            Assert.True(sawRanged, "Imp should attack at range");
            Assert.True(sawDodge, "Imp should use agile sideways dodges");

            // Summoner calls reinforcements.
            InfernalGame summonGame = TrainingArena();
            Enemy summoner = InfernalTestSupport.SpawnEnemyAt(summonGame, EnemyKind.Summoner, 13.2f, 16.5f, (float)Math.PI);
            summoner.SummonCooldown = 0f;
            summoner.AttackCooldown = 999f;
            InfernalTestSupport.Step(summonGame, 0.3f);
            Assert.True(summonGame.Enemies.Enemies.Count >= 2, "Summoner should spawn minions");
            Assert.True(summonGame.Statistics.Summons >= 1);
            Assert.Contains(summonGame.Notifications, n => n.Text.Contains("SUMMONER"));
            Assert.Contains(summonGame.Enemies.Enemies, e => e != summoner && (e.Kind == EnemyKind.HellWalker || e.Kind == EnemyKind.Imp));

            // Dread Lord fires a three-shot fan and keeps its shield.
            InfernalGame dreadGame = TrainingArena();
            Enemy dread = InfernalTestSupport.SpawnEnemyAt(dreadGame, EnemyKind.DreadLord, 14.2f, 16.5f, (float)Math.PI);
            dread.AttackCooldown = 0f;
            dread.SpecialCooldown = 999f;
            InfernalTestSupport.Step(dreadGame, 1.2f);
            Assert.True(dreadGame.Projectiles.ActiveCount >= 3 || dreadGame.Projectiles.SpawnedCount >= 3,
                "Dread Lord should unleash a fan of projectiles");
            Assert.True(dread.Shield > 0f);

            // Attack coordination caps simultaneous attackers.
            InfernalGame coordGame = TrainingArena();
            Enemy a = coordGame.Enemies.Spawn(EnemyKind.Imp, new Vec2(13f, 15.5f), 0f, 0f);
            Enemy b = coordGame.Enemies.Spawn(EnemyKind.Imp, new Vec2(13f, 16.5f), 0f, 0f);
            Enemy c = coordGame.Enemies.Spawn(EnemyKind.Imp, new Vec2(13f, 17.5f), 0f, 0f);
            Assert.True(coordGame.CombatDirector.RequestAttackToken(a, true));
            Assert.True(coordGame.CombatDirector.RequestAttackToken(a, true));
            Assert.True(coordGame.CombatDirector.RequestAttackToken(b, true));
            Assert.False(coordGame.CombatDirector.RequestAttackToken(c, true));
            Assert.Equal(2, coordGame.CombatDirector.RangedTokenCount);
            coordGame.CombatDirector.ReleaseAttackToken(a);
            Assert.True(coordGame.CombatDirector.RequestAttackToken(c, true));
            coordGame.CombatDirector.ReleaseAttackToken(b);
            coordGame.CombatDirector.ReleaseAttackToken(c);
            Assert.True(coordGame.CombatDirector.RequestAttackToken(a, false));
            Assert.True(coordGame.CombatDirector.RequestAttackToken(b, false));
            Assert.False(coordGame.CombatDirector.RequestAttackToken(c, false));
            Assert.Equal(2, coordGame.CombatDirector.MeleeTokenCount);
            coordGame.CombatDirector.ReleaseAttackToken(a);
            coordGame.CombatDirector.ReleaseAttackToken(b);
            coordGame.CombatDirector.ReleaseAttackToken(c);

            // Far enemies use the reduced-frequency scheduler while near enemies update every frame.
            InfernalGame farGame = InfernalTestSupport.NewGame();
            farGame.DebugGodMode = true;
            farGame.Enemies.Reset();
            Enemy far = farGame.Enemies.Spawn(EnemyKind.HellWalker, new Vec2(34.5f, 30.5f), 0f, 0f);
            InfernalTestSupport.Step(farGame, 0.5f);
            Assert.True(farGame.Enemies.FarUpdatesSkipped > 0, "Distant enemies should be culled to a lower update rate");
            Assert.True(far.IsAlive);
        }

        /// <summary>
        /// Tests that bosses should spawn show health phases special attacks and die
        /// </summary>
        [Fact]
        public void Bosses_ShouldSpawnShowHealthPhasesSpecialAttacksAndDie()
        {
            foreach (BossKind kind in EnemyDatabase.BossKinds)
            {
                InfernalGame game = TrainingArena();
                BossStats stats = EnemyDatabase.GetBoss(kind);
                Enemy boss = game.Bosses.SpawnBoss(game, kind, new Vec2(15.2f, 16.5f), 0f);
                Assert.NotNull(boss);
                Assert.True(game.Bosses.IsBossActive);
                Assert.Equal(kind, game.Bosses.ActiveKind);
                Assert.Equal(stats.Name, game.Bosses.BossName);
                Assert.Equal(1f, game.Bosses.HealthRatio, 2);
                Assert.Equal(1, game.Bosses.Phase);
                Assert.True(boss.IsBoss);
                Assert.True(boss.Width > 2.5f && boss.Height > 3f);
                Assert.Equal(stats.WeakPoint, game.Bosses.WeakPointLabel);
                boss.AttackCooldown = 999f;
                boss.SpecialCooldown = 0f;
                InfernalTestSupport.Step(game, 0.25f);
                Assert.True(game.Projectiles.SpawnedCount > 0 || boss.ChargeTimer > 0f, kind + " should use its special attack");

                // Phase transitions at 66% and 33% health.
                boss.Health = boss.MaxHealth * 0.6f;
                boss.AttackCooldown = 999f;
                boss.SpecialCooldown = 999f;
                InfernalTestSupport.Step(game, 0.08f);
                Assert.Equal(2, boss.Phase);
                Assert.Equal(2, game.Bosses.Phase);
                Assert.Contains(game.Notifications, n => n.Text.Contains("PHASE 2"));
                Assert.True(boss.PhaseBannerTimer > 0f);
                boss.Health = boss.MaxHealth * 0.2f;
                InfernalTestSupport.Step(game, 0.08f);
                Assert.Equal(3, boss.Phase);
                Assert.Equal(3, game.Bosses.Phase);
                boss.SpecialCooldown = 0f;
                boss.AttackCooldown = 999f;
                int before = game.Projectiles.SpawnedCount;
                InfernalTestSupport.Step(game, 0.15f);
                Assert.True(game.Projectiles.SpawnedCount > before || boss.ChargeTimer > 0f);
                game.Projectiles.Reset();
                boss.SpecialCooldown = 0f;
                InfernalTestSupport.Step(game, 0.1f);
                Assert.True(game.Projectiles.ActiveCount >= 5 || boss.ChargeTimer > 0f, kind + " phase 3 pattern should fill the arena");

                // Lethal damage triggers boss death, score and boss manager cleanup.
                boss.StaggerCooldown = 0f;
                DamageResult result = game.DamageSystem.DamageEnemy(game, boss, new DamageInfo
                {
                    Amount = boss.MaxHealth + 100f, Type = DamageType.Explosive, Origin = game.Player.Position, FromPlayer = true, IsExplosive = true
                });
                Assert.True(result.Killed);
                Assert.True(boss.IsDying);
                Assert.Equal(1, game.Statistics.BossKills);
                Assert.True(game.Statistics.Score >= stats.Score);
                InfernalTestSupport.Step(game, 2.2f);
                Assert.False(game.Bosses.IsBossActive);
                Assert.Equal(1, game.Bosses.TotalBossKills);
                Assert.Contains(game.Notifications, n => n.Text.Contains("DESTROYED"));
            }
        }

        /// <summary>
        /// Tests that combat director should lock arenas spawn waves unlock exit and run boss arenas
        /// </summary>
        [Fact]
        public void CombatDirector_ShouldLockArenasSpawnWavesUnlockExitAndRunBossArenas()
        {
            InfernalGame game = InfernalTestSupport.NewGame();
            game.DebugGodMode = true;
            Assert.False(game.CombatDirector.IsCombatActive);
            Assert.Equal(0, game.CombatDirector.CompletedArenas);
            Assert.Equal(3, game.CombatDirector.TotalArenas);
            Assert.Equal(0, game.Enemies.AliveCount);
            Assert.False(game.Level.ExitPortal.Active);

            // Enter arena 1: doors lock, notification appears and waves spawn.
            ArenaDefinition arena1 = game.Level.Arenas[0];
            InfernalTestSupport.Teleport(game, arena1.Center.X, arena1.Center.Y, 0f);
            game.Update(1f / 60f);
            Assert.True(game.CombatDirector.IsCombatActive);
            Assert.Same(arena1, game.CombatDirector.ActiveArena);
            Assert.True(arena1.Active);
            Assert.All(arena1.DoorIds, id => Assert.True(game.Map.Doors[id].IsLocked && !game.Map.Doors[id].IsOpen));
            Assert.Contains(game.Notifications, n => n.Text.Contains("ARENA LOCKED"));
            InfernalTestSupport.Step(game, 0.9f);
            Assert.True(game.Enemies.AliveCount > 0, "First wave should spawn inside the locked arena");

            // Clear every wave of arena 1 by applying lethal damage to spawned enemies.
            for (int guard = 0; guard < 400 && game.CombatDirector.IsCombatActive; guard++)
            {
                KillAllAlive(game);
                game.Update(1f / 30f);
            }

            Assert.False(game.CombatDirector.IsCombatActive);
            Assert.True(arena1.Completed);
            Assert.Equal(1, game.CombatDirector.CompletedArenas);
            Assert.All(arena1.DoorIds, id => Assert.True(!game.Map.Doors[id].IsLocked && game.Map.Doors[id].IsOpen));
            Assert.Contains(game.Notifications, n => n.Text.Contains("ARENA SECURED"));
            Assert.False(game.Level.ExitPortal.Active);

            // Arena 2 and 3 lock and clear; exit portal activates afterwards.
            for (int arenaIndex = 1; arenaIndex < 3; arenaIndex++)
            {
                ArenaDefinition arena = game.Level.Arenas[arenaIndex];
                InfernalTestSupport.Teleport(game, arena.Center.X, arena.Center.Y, 0f);
                game.Update(1f / 60f);
                Assert.True(game.CombatDirector.IsCombatActive);
                for (int guard = 0; guard < 400 && game.CombatDirector.IsCombatActive; guard++)
                {
                    KillAllAlive(game);
                    game.Update(1f / 30f);
                }

                Assert.True(arena.Completed);
            }

            Assert.True(game.Level.ExitPortal.Active);
            Assert.Contains(game.Notifications, n => n.Text.Contains("EXTRACTION GATE UNLOCKED"));
            Assert.True(game.CombatDirector.CompletedArenas == 3);
            Assert.True(game.Statistics.WavesCleared >= 3);
            Assert.True(game.SaveManager.HasCheckpoint);

            // Entering the portal completes the level and shows the results screen.
            InfernalTestSupport.Teleport(game, game.Level.ExitPortal.Position.X, game.Level.ExitPortal.Position.Y, 0f);
            game.Update(1f / 60f);
            Assert.Equal(GameScreen.Results, game.Screen);
            Assert.True(game.LastVictory);
            Assert.False(game.LastFinal);
            Assert.True(game.LastScore > 0f);
            Assert.True(game.Progress.Completed[0]);
            Assert.True(game.Progress.IsLevelUnlocked(1));
            Assert.False(game.Progress.IsLevelUnlocked(2));
            Assert.True(game.SaveManager.HasCheckpoint);

            // Boss arena in level 6 spawns a boss, locks doors and unlocks after the boss dies.
            InfernalGame bossGame = InfernalTestSupport.NewGame();
            bossGame.DebugGodMode = true;
            bossGame.StartLevel(5);
            InfernalTestSupport.CompleteArenasBefore(bossGame, 2);
            ArenaDefinition bossArena = bossGame.Level.Arenas[2];
            Assert.True(bossArena.IsBossArena);
            Assert.Equal(BossKind.AbyssalTitan, bossArena.Boss);
            InfernalTestSupport.Teleport(bossGame, bossArena.Center.X, bossArena.Center.Y, 0f);
            bossGame.Update(1f / 60f);
            Assert.True(bossGame.CombatDirector.IsCombatActive);
            Assert.All(bossArena.DoorIds, id => Assert.True(bossGame.Map.Doors[id].IsLocked));
            InfernalTestSupport.Step(bossGame, 1.1f);
            Assert.True(bossGame.Bosses.IsBossActive);
            Assert.NotNull(bossGame.Bosses.ActiveBoss);
            Enemy boss = bossGame.Bosses.ActiveBoss;
            bossGame.DamageSystem.DamageEnemy(bossGame, boss, new DamageInfo
            {
                Amount = boss.MaxHealth + 500f, Type = DamageType.Explosive, Origin = bossGame.Player.Position, FromPlayer = true, IsExplosive = true
            });
            for (int guard = 0; guard < 200 && bossGame.CombatDirector.IsCombatActive; guard++)
            {
                KillAllAlive(bossGame);
                bossGame.Update(1f / 30f);
            }

            Assert.False(bossGame.CombatDirector.IsCombatActive);
            Assert.True(bossArena.Completed);
            Assert.True(bossGame.Level.ExitPortal.Active);
            Assert.False(bossGame.Bosses.IsBossActive);
        }

        /// <summary>
        /// Kills the all alive using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private static void KillAllAlive(InfernalGame game)
        {
            for (int i = 0; i < game.Enemies.Enemies.Count; i++)
            {
                Enemy e = game.Enemies.Enemies[i];
                if (!e.IsAlive) continue;
                game.DamageSystem.DamageEnemy(game, e, new DamageInfo
                {
                    Amount = e.MaxHealth + 10000f, Type = DamageType.Explosive, Origin = game.Player.Position, FromPlayer = true, IsExplosive = true
                });
            }
        }
    }
}
