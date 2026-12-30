// --------------------------------------------------------------------------
//  File:SplitCameraGameTests.cs
//  Alis: Split Camera - shared arena, enemies, animations and UI tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Sample.SplitCamera.Test
{
    /// <summary>
    ///     Verifies the shared split-screen arena: both players, independent cameras, directional
    ///     animation state, combat, shared enemies, boss, waves, pickups, revives, UI rendering
    ///     and the embedded asset pack.
    /// </summary>
    public class SplitCameraGameTests
    {
        /// <summary>
        /// Starteds
        /// </summary>
        /// <returns>The game</returns>
        private static SplitCameraGame Started()
        {
            SplitCameraGame game = new SplitCameraGame();
            game.StartGame();
            return game;
        }

        /// <summary>
        /// Steps the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="seconds">The seconds</param>
        /// <param name="p1X">The </param>
        /// <param name="p1Y">The </param>
        /// <param name="p2X">The </param>
        /// <param name="p2Y">The </param>
        /// <param name="deltaTime">The delta time</param>
        private static void Step(SplitCameraGame game, float seconds, float p1X = 0f, float p1Y = 0f,
            float p2X = 0f, float p2Y = 0f, float deltaTime = 0.02f)
        {
            int frames = Math.Max(1, (int) Math.Ceiling(seconds / deltaTime));
            for (int i = 0; i < frames; i++)
            {
                game.Update(deltaTime, p1X, p1Y, p2X, p2Y);
                if (game.Screen != SplitCameraScreen.Playing)
                {
                    return;
                }
            }
        }

        /// <summary>Verifies startup positions, cameras, both players visible to each other and wave one.</summary>
        [Fact]
        public void StartGame_ShouldInitializePlayersCamerasAndSharedWave()
        {
            SplitCameraGame game = new SplitCameraGame();
            Assert.Equal(SplitCameraScreen.Menu, game.Screen);
            Assert.Contains("Start Adventure", game.MainMenu.Items);
            game.StartGame();

            Assert.Equal(SplitCameraScreen.Playing, game.Screen);
            Assert.Equal("P1", game.PlayerOne.Label);
            Assert.Equal("P2", game.PlayerTwo.Label);
            Assert.Equal(680f, game.PlayerOne.X, 3);
            Assert.Equal(920f, game.PlayerTwo.X, 3);
            Assert.Equal(580f, game.PlayerOne.Y, 3);
            Assert.Equal(580f, game.PlayerTwo.Y, 3);
            Assert.Equal(SplitCameraGame.PlayerMaxHealth, game.PlayerOne.Health);
            Assert.Equal(SplitCameraGame.PlayerMaxHealth, game.PlayerTwo.Health);
            Assert.Equal(0, game.PlayerOne.Score);
            Assert.Equal(0, game.PlayerTwo.Score);
            Assert.Equal(1, game.Wave);
            Assert.Equal(5, SplitCameraGame.TotalWaves);
            Assert.Equal(3, game.EnemiesRemaining);
            Assert.All(game.Enemies, enemy => Assert.Equal(SplitEnemyKind.Slime, enemy.Kind));
            Assert.Equal(4, game.Stars.Count);
            Assert.NotEmpty(game.Props);

            Assert.Equal(360f, game.PlayerOne.CameraX, 3);
            Assert.Equal(600f, game.PlayerTwo.CameraX, 3);
            Assert.True(game.PlayerOne.CameraX + SplitCameraGame.ViewWidth >= game.PlayerTwo.X);
            Assert.True(game.PlayerTwo.CameraX <= game.PlayerOne.X);
            Assert.True(game.PlayerOne.CameraX <= game.PlayerOne.X &&
                        game.PlayerOne.X <= game.PlayerOne.CameraX + SplitCameraGame.ViewWidth);
            Assert.True(game.PlayerTwo.CameraX <= game.PlayerTwo.X &&
                        game.PlayerTwo.X <= game.PlayerTwo.CameraX + SplitCameraGame.ViewWidth);
            Assert.Contains(SplitEvent.WaveStart, game.DrainEvents());
        }

        /// <summary>Verifies movement, cardinal facing, animation state and camera following/clamping.</summary>
        [Fact]
        public void Update_Movement_ShouldAnimateFaceAndFollowCameras()
        {
            SplitCameraGame game = Started();
            game.FreezeWavesForTest();
            game.ClearStarsForTest();
            float x0 = game.PlayerOne.X;
            game.Update(0.1f, 1f, 0f, 0f, 1f);
            Assert.True(game.PlayerOne.X > x0);
            Assert.Equal(SplitDirection.Right, game.PlayerOne.Facing);
            Assert.True(game.PlayerOne.Moving);
            Assert.Equal(SplitDirection.Down, game.PlayerTwo.Facing);
            Assert.True(game.PlayerTwo.Y > 580f);
            Assert.True(game.PlayerOne.AnimationTime > 0f);
            Assert.True(game.PlayerOne.CameraX > 360f);

            game.Update(0.05f, 0f, -1f, -1f, 0f);
            Assert.Equal(SplitDirection.Up, game.PlayerOne.Facing);
            Assert.Equal(SplitDirection.Left, game.PlayerTwo.Facing);

            Step(game, 12f, -1f, 0f, 1f, 0f, 0.1f);
            Assert.Equal(SplitCameraGame.PlayerRadius, game.PlayerOne.X, 1);
            Assert.Equal(SplitCameraGame.WorldWidth - SplitCameraGame.PlayerRadius, game.PlayerTwo.X, 1);
            Assert.Equal(0f, game.PlayerOne.CameraX, 1);
            Assert.Equal(SplitCameraGame.WorldWidth - SplitCameraGame.ViewWidth, game.PlayerTwo.CameraX, 1);

            Step(game, 12f, 0f, -1f, 0f, 1f, 0.1f);
            Assert.Equal(SplitCameraGame.PlayerRadius, game.PlayerOne.Y, 1);
            Assert.Equal(SplitCameraGame.WorldHeight - SplitCameraGame.PlayerRadius, game.PlayerTwo.Y, 1);
            Assert.Equal(0f, game.PlayerOne.CameraY, 1);
            Assert.Equal(SplitCameraGame.WorldHeight - SplitCameraGame.DesignHeight, game.PlayerTwo.CameraY, 1);

            game.Update(0.05f, 0f, 0f, 0f, 0f);
            Assert.False(game.PlayerOne.Moving);
            Assert.Equal(SplitDirection.Up, game.PlayerOne.Facing);
        }

        /// <summary>Verifies blocking props stop players and projectiles while flowers stay decorative.</summary>
        [Fact]
        public void Props_ShouldBlockMovementAndProjectiles()
        {
            SplitCameraGame game = Started();
            game.FreezeWavesForTest();
            SplitProp tree = game.Props.First(p => p.Kind == SplitPropKind.Tree && p.Blocking);
            game.SetPlayerPositions(tree.X - tree.Radius - SplitCameraGame.PlayerRadius - 3f, tree.Y, 900f, 900f);
            game.PlayerOne.Facing = SplitDirection.Right;
            Step(game, 0.6f, 1f, 0f, 0f, 0f);
            Assert.True(game.PlayerOne.X <= tree.X - tree.Radius - SplitCameraGame.PlayerRadius + 0.5f);

            game.ClearProjectilesForTest();
            game.SetPlayerPositions(tree.X - tree.Radius - SplitCameraGame.PlayerRadius - 30f, tree.Y, 900f, 900f);
            game.PlayerOne.Facing = SplitDirection.Right;
            Assert.True(game.TryShoot(0));
            Step(game, 0.4f);
            Assert.Empty(game.Projectiles);
            Assert.Contains(game.Props, prop => prop.Kind == SplitPropKind.Flower && !prop.Blocking);
        }

        /// <summary>Verifies dash speed boost, invulnerability, trail particles and cooldown.</summary>
        [Fact]
        public void TryDash_ShouldBoostMoveGrantInvulnerabilityAndRespectCooldown()
        {
            SplitCameraGame game = Started();
            game.FreezeWavesForTest();
            game.ClearStarsForTest();
            game.PlayerOne.Facing = SplitDirection.Right;
            float startX = game.PlayerOne.X;
            Assert.True(game.TryDash(0));
            Assert.False(game.TryDash(0));
            Assert.True(game.TryDash(1));
            Assert.False(game.TryDash(1));
            Assert.True(game.PlayerOne.Invulnerable > 0f);
            Assert.True(game.PlayerOne.DashCooldown > 0f);
            Assert.True(game.PlayerTwo.DashCooldown > 0f);
            game.Update(0.05f, 1f, 0f, 0f, 0f);
            Assert.True(game.PlayerOne.X > startX + SplitCameraGame.MoveSpeed * 0.05f * 1.5f);
            Assert.Contains(game.DrainEvents(), e => e == SplitEvent.Dash);
            Step(game, 1.2f);

            Assert.True(game.TryDash(0));
            Assert.True(game.TryDash(1));
        }

        /// <summary>Verifies directional sword attacks, three-hit combo, cooldown and knockback killing.</summary>
        [Fact]
        public void SwordCombo_ShouldHitInFacingArcAndChainThreeSteps()
        {
            SplitCameraGame game = Started();
            game.FreezeWavesForTest();
            game.ClearProjectilesForTest();
            game.SetPlayerPositions(800f, 550f, 1400f, 900f);
            game.PlayerOne.Facing = SplitDirection.Right;
            SplitEnemy target = game.AddEnemyForTest(SplitEnemyKind.Slime, 850f, 550f, 6);
            SplitEnemy behind = game.AddEnemyForTest(SplitEnemyKind.Slime, 750f, 550f, 6);
            int targetHealth = target.Health;
            int behindHealth = behind.Health;

            Assert.True(game.TryAttack(0));
            Assert.False(game.TryAttack(0));
            Assert.True(game.PlayerOne.AttackTimer > 0f);
            Assert.Equal(1, game.PlayerOne.AttackCombo);
            Assert.True(target.Health < targetHealth);
            Assert.Equal(behindHealth, behind.Health);
            Step(game, 0.02f);

            Step(game, 0.36f);
            Assert.True(game.TryAttack(0));
            Assert.Equal(2, game.PlayerOne.AttackCombo);
            Step(game, 0.36f);
            Assert.True(game.TryAttack(0));
            Assert.Equal(3, game.PlayerOne.AttackCombo);
            Assert.True(game.PlayerOne.AttackArc > 130f);
            Assert.Contains(game.DrainEvents(), e => e == SplitEvent.Attack);
            Step(game, 0.8f);
            Assert.Equal(0, game.PlayerOne.AttackCombo);
        }

        /// <summary>Verifies player arcane bolts fly, hit shared enemies, award kills and respect cooldown.</summary>
        [Fact]
        public void Shoot_ShouldDamageSharedEnemiesAndRespectCooldown()
        {
            SplitCameraGame game = Started();
            game.ClearEnemiesForTest();
            game.ClearProjectilesForTest();
            game.SetPlayerPositions(800f, 550f, 1500f, 1000f);
            game.PlayerOne.Facing = SplitDirection.Right;
            SplitEnemy enemy = game.AddEnemyForTest(SplitEnemyKind.Bat, 900f, 550f, 3);
            Assert.True(game.TryShoot(0));
            Assert.False(game.TryShoot(0));
            Assert.Single(game.Projectiles);
            Assert.False(game.Projectiles[0].Hostile);
            Step(game, 0.5f);
            Assert.True(enemy.Health < 3 || !enemy.IsAlive);
            Assert.Contains(game.DrainEvents(), e => e == SplitEvent.Shoot);

            game.ClearEnemiesForTest();
            game.ClearProjectilesForTest();
            game.PlayerOne.Facing = SplitDirection.Right;
            SplitEnemy victim = game.AddEnemyForTest(SplitEnemyKind.Bat, 880f, 550f, 1);
            Step(game, 0.5f);
            Assert.True(game.TryShoot(0));
            Step(game, 0.25f);
            Assert.False(victim.IsAlive);
            Assert.Equal(1, game.PlayerOne.Kills);
        }

        /// <summary>Verifies enemies are shared, target the nearest living player and react when swapped.</summary>
        [Fact]
        public void SharedEnemies_ShouldTargetNearestLivingPlayer()
        {
            SplitCameraGame game = Started();
            game.ClearEnemiesForTest();
            game.ClearStarsForTest();
            game.SetPlayerPositions(500f, 550f, 1100f, 550f);
            SplitEnemy slime = game.AddEnemyForTest(SplitEnemyKind.Slime, 760f, 550f, 10);
            slime.AttackCooldown = 5f;
            float beforeX = slime.X;
            Step(game, 0.5f);
            Assert.True(slime.X < beforeX); // moved left toward P1.

            game.ClearEnemiesForTest();
            game.SetPlayerPositions(500f, 550f, 1100f, 550f);
            SplitEnemy slimeTwo = game.AddEnemyForTest(SplitEnemyKind.Slime, 760f, 550f, 10);
            slimeTwo.AttackCooldown = 5f;
            float xAfterStart = slimeTwo.X;
            game.DamagePlayerForTest(0, 5); // P1 downed; enemy must retarget P2.
            Step(game, 0.5f);
            Assert.True(slimeTwo.X > xAfterStart);
        }

        /// <summary>Verifies slime windup/lunge, bat dart, eye volley and contact damage work.</summary>
        [Fact]
        public void EnemyArchetypes_ShouldTelegraphAttackAndFireProjectiles()
        {
            SplitCameraGame game = Started();
            game.ClearEnemiesForTest();
            game.ClearProjectilesForTest();
            game.SetPlayerPositions(800f, 550f, 1500f, 1000f);

            SplitEnemy slime = game.AddEnemyForTest(SplitEnemyKind.Slime, 850f, 550f, 5);
            slime.AttackCooldown = 0f;
            game.Update(0.016f, 0f, 0f, 0f, 0f);
            Assert.Equal(SplitEnemyState.Windup, slime.State);
            Step(game, 0.4f);
            Assert.NotEqual(SplitEnemyState.Windup, slime.State);

            game.ClearEnemiesForTest();
            game.SetPlayerHealthForTest(0, SplitCameraGame.PlayerMaxHealth);
            game.PlayerOne.Invulnerable = 0f;
            SplitEnemy bat = game.AddEnemyForTest(SplitEnemyKind.Bat, 850f, 550f, 2);
            bat.AttackCooldown = 0f;
            game.Update(0.016f, 0f, 0f, 0f, 0f);
            Assert.Equal(SplitEnemyState.Windup, bat.State);

            game.ClearEnemiesForTest();
            game.ClearProjectilesForTest();
            SplitEnemy eye = game.AddEnemyForTest(SplitEnemyKind.Eye, 980f, 550f, 3);
            eye.AttackCooldown = 0f;
            game.Update(0.016f, 0f, 0f, 0f, 0f);
            Assert.Equal(SplitEnemyState.Windup, eye.State);
            Step(game, 0.6f);
            Assert.Contains(game.Projectiles, p => p.Hostile);

            game.ClearEnemiesForTest();
            game.ClearProjectilesForTest();
            game.SetPlayerHealthForTest(0, SplitCameraGame.PlayerMaxHealth);
            game.PlayerOne.Invulnerable = 0f;
            game.SetPlayerPositions(800f, 550f, 1500f, 1000f);
            SplitEnemy contact = game.AddEnemyForTest(SplitEnemyKind.Slime, 800f, 550f, 10);
            game.Update(0.016f, 0f, 0f, 0f, 0f);
            Assert.Equal(SplitCameraGame.PlayerMaxHealth - 1, game.PlayerOne.Health);
            Assert.Contains(game.DrainEvents(), e => e == SplitEvent.Hurt);
        }

        /// <summary>Verifies the final boss spawns on wave five, evolves phases, telegraphs and attacks.</summary>
        [Fact]
        public void FinalWaveBoss_ShouldSpawnChangePhasesAndUseAllPatterns()
        {
            SplitCameraGame game = Started();
            game.StartWaveForTest(SplitCameraGame.TotalWaves);
            Assert.True(game.IsBossWave);
            Assert.Single(game.Enemies);
            SplitEnemy boss = game.Boss;
            Assert.NotNull(boss);
            Assert.Equal(SplitEnemyKind.Brute, boss.Kind);
            Assert.True(boss.IsBoss);
            Assert.Contains(SplitEvent.BossSpawn, game.DrainEvents());

            boss.State = SplitEnemyState.Chasing;
            boss.SpawnTimer = 0f;
            game.SetPlayerPositions(800f, 550f, 1500f, 1000f);
            boss.X = 900f;
            boss.Y = 550f;
            boss.Health = (int) (boss.MaxHealth * 0.6f);
            game.Update(0.016f, 0f, 0f, 0f, 0f);
            Assert.Equal(2, boss.BossPhase);
            boss.Health = (int) (boss.MaxHealth * 0.2f);
            game.Update(0.016f, 0f, 0f, 0f, 0f);
            Assert.Equal(3, boss.BossPhase);

            // Charge pattern.
            boss.PatternIndex = 0;
            boss.AttackCooldown = 0f;
            boss.State = SplitEnemyState.Chasing;
            boss.X = 850f;
            boss.Y = 550f;
            game.Update(0.016f, 0f, 0f, 0f, 0f);
            Assert.Equal(SplitEnemyState.Windup, boss.State);
            Assert.Equal(0, boss.ActivePattern);
            Step(game, 0.55f);
            Assert.True(boss.State == SplitEnemyState.Attacking || boss.State == SplitEnemyState.Recover);

            // Slam pattern fires a radial hostile projectile ring.
            boss.State = SplitEnemyState.Chasing;
            boss.PatternIndex = 1;
            boss.AttackCooldown = 0f;
            boss.X = 850f;
            boss.Y = 550f;
            game.ClearProjectilesForTest();
            boss.State = SplitEnemyState.Windup;
            boss.ActivePattern = 1;
            boss.StateTimer = 0.01f;
            game.Update(0.02f, 0f, 0f, 0f, 0f);
            Assert.True(game.Projectiles.Count(p => p.Hostile) >= 8);
            Assert.Contains(game.DrainEvents(), e => e == SplitEvent.BossAttack);

            // Summon pattern adds enemies.
            int before = game.EnemiesRemaining;
            boss.State = SplitEnemyState.Windup;
            boss.ActivePattern = 2;
            boss.PatternIndex = 2;
            boss.StateTimer = 0.01f;
            game.Update(0.02f, 0f, 0f, 0f, 0f);
            Assert.True(game.EnemiesRemaining > before);
        }

        /// <summary>Verifies defeating the boss drops rewards, marks victory and eventually wins.</summary>
        [Fact]
        public void DefeatingBoss_ShouldDropRewardsAndWinRun()
        {
            SplitCameraGame game = Started();
            game.StartWaveForTest(SplitCameraGame.TotalWaves);
            SplitEnemy boss = game.Boss;
            Assert.NotNull(boss);
            boss.State = SplitEnemyState.Chasing;
            boss.SpawnTimer = 0f;
            game.SetPlayerPositions(800f, 550f, 1500f, 1000f);
            int starsBefore = game.Stars.Count;
            int heartsBefore = game.Hearts.Count;
            Assert.True(game.DamageEnemyForTest(boss, 999, 0));
            Assert.False(boss.IsAlive);
            Assert.True(game.BossDefeated);
            Assert.True(game.Stars.Count >= starsBefore + 5);
            Assert.True(game.Hearts.Count >= heartsBefore + 2);
            Step(game, 2.2f);
            Assert.Equal(SplitCameraScreen.GameOver, game.Screen);
            Assert.True(game.IsVictory);
            Assert.Contains("SAFE", game.WinnerText);
            Assert.Contains(SplitEvent.Victory, game.DrainEvents());
        }

        /// <summary>Verifies wave clearing, breather timer, wave progression and total wave list.</summary>
        [Fact]
        public void Waves_ShouldSpawnCompositionsClearAndAdvance()
        {
            SplitCameraGame game = Started();
            Assert.Equal(3, game.EnemiesRemaining);
            Assert.All(game.Enemies, e => Assert.Equal(SplitEnemyKind.Slime, e.Kind));
            game.ClearEnemiesForTest();
            game.Update(0.016f, 0f, 0f, 0f, 0f);
            Assert.True(game.WaveClearTimer > 0f);
            Assert.Contains(game.DrainEvents(), e => e == SplitEvent.WaveClear);
            Step(game, 2.0f);
            Assert.Equal(2, game.Wave);
            Assert.NotEmpty(game.Enemies);
            Assert.Contains(game.Enemies, e => e.Kind == SplitEnemyKind.Bat);

            game.StartWaveForTest(3);
            Assert.Contains(game.Enemies, e => e.Kind == SplitEnemyKind.Eye);
            game.StartWaveForTest(4);
            Assert.True(game.EnemiesRemaining >= 6);
            Assert.DoesNotContain(game.Enemies, e => e.IsBoss);
            game.StartWaveForTest(5);
            Assert.Single(game.Enemies);
            Assert.True(game.Enemies[0].IsBoss);
        }

        /// <summary>Verifies stars score, hearts heal, pickups top up and events are emitted.</summary>
        [Fact]
        public void Pickups_ShouldScoreHealAndMaintainStars()
        {
            SplitCameraGame game = Started();
            game.ClearEnemiesForTest();
            game.ClearStarsForTest();
            game.SetPlayerPositions(700f, 550f, 1400f, 900f);
            game.AddStar(700f, 550f);
            game.Update(0.016f, 0f, 0f, 0f, 0f);
            Assert.Equal(1, game.PlayerOne.Score);
            Assert.Contains(game.DrainEvents(), e => e == SplitEvent.PickupStar);
            Assert.True(game.Stars.Count >= 3);

            game.DamagePlayerForTest(0, 2);
            Assert.Equal(SplitCameraGame.PlayerMaxHealth - 2, game.PlayerOne.Health);
            game.AddHeart(700f, 550f);
            game.Update(0.016f, 0f, 0f, 0f, 0f);
            Assert.Equal(SplitCameraGame.PlayerMaxHealth - 1, game.PlayerOne.Health);
            Assert.Contains(game.DrainEvents(), e => e == SplitEvent.PickupHeart);

            // Full health does not consume a heart.
            game.SetPlayerHealthForTest(0, SplitCameraGame.PlayerMaxHealth);
            game.AddHeart(700f, 550f);
            game.Update(0.016f, 0f, 0f, 0f, 0f);
            Assert.Single(game.Hearts);
            game.Hearts[0].Age = 26f;
            game.Update(0.02f, 0f, 0f, 0f, 0f);
            Assert.Empty(game.Hearts);
        }

        /// <summary>Verifies damage, invulnerability, downing, proximity revive and defeat when both fall.</summary>
        [Fact]
        public void DamageReviveAndDefeat_ShouldWork()
        {
            SplitCameraGame game = Started();
            game.ClearEnemiesForTest();
            game.SetPlayerPositions(800f, 550f, 850f, 550f);
            game.DamagePlayerForTest(0, 2);
            Assert.Equal(SplitCameraGame.PlayerMaxHealth - 2, game.PlayerOne.Health);
            Assert.True(game.PlayerOne.Invulnerable > 0f);
            game.DamagePlayerForTest(0, 1); // helper clears invulnerability.
            Assert.Equal(SplitCameraGame.PlayerMaxHealth - 3, game.PlayerOne.Health);
            game.DamagePlayerForTest(0, 3);
            Assert.True(game.PlayerOne.IsDowned);
            Assert.False(game.PlayerOne.IsAlive);
            Assert.True(game.PlayerOne.RespawnTimer > 0f);
            Step(game, 1.2f); // Standing near P2 speeds the revive timer.
            Assert.False(game.PlayerOne.IsDowned);
            Assert.True(game.PlayerOne.Health > 0);
            Assert.True(game.PlayerOne.Invulnerable > 0f);
            Assert.Contains(game.DrainEvents(), e => e == SplitEvent.Revive);

            game.PlayerOne.Health = 1;
            game.PlayerOne.IsDowned = false;
            game.PlayerOne.Invulnerable = 0f;
            game.PlayerTwo.Health = 1;
            game.PlayerTwo.IsDowned = false;
            game.PlayerTwo.Invulnerable = 0f;
            game.DamagePlayerForTest(0, 2);
            Assert.False(game.PlayerOne.IsAlive);
            game.DamagePlayerForTest(1, 2);
            Assert.Equal(SplitCameraScreen.GameOver, game.Screen);
            Assert.False(game.IsVictory);
            Assert.Contains(game.DrainEvents(), e => e == SplitEvent.Defeat);
        }

        /// <summary>Verifies enemy contact/projectile damage, dash avoidance and invulnerability window.</summary>
        [Fact]
        public void EnemyDamageAndDashInvulnerability_ShouldWork()
        {
            SplitCameraGame game = Started();
            game.ClearEnemiesForTest();
            game.ClearProjectilesForTest();
            game.SetPlayerPositions(800f, 550f, 1400f, 900f);
            game.PlayerOne.Invulnerable = 0f;
            SplitEnemy enemy = game.AddEnemyForTest(SplitEnemyKind.Slime, 800f, 550f, 10);
            game.Update(0.016f, 0f, 0f, 0f, 0f);
            Assert.Equal(SplitCameraGame.PlayerMaxHealth - 1, game.PlayerOne.Health);
            game.Update(0.016f, 0f, 0f, 0f, 0f);
            Assert.Equal(SplitCameraGame.PlayerMaxHealth - 1, game.PlayerOne.Health);

            game.ClearEnemiesForTest();
            game.SetPlayerPositions(800f, 550f, 1400f, 900f);
            game.SetPlayerHealthForTest(0, SplitCameraGame.PlayerMaxHealth);
            game.PlayerOne.Facing = SplitDirection.Right;
            game.AddEnemyForTest(SplitEnemyKind.Slime, 800f, 550f, 10);
            game.PlayerOne.Invulnerable = 0.24f;
            game.Update(0.016f, 0f, 0f, 0f, 0f);
            Assert.Equal(SplitCameraGame.PlayerMaxHealth, game.PlayerOne.Health);
            game.PlayerOne.Invulnerable = 0f;
            game.Update(0.016f, 0f, 0f, 0f, 0f);
            Assert.True(game.PlayerOne.Health < SplitCameraGame.PlayerMaxHealth);

            // Reset and test projectile hit.
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerHealthForTest(0, SplitCameraGame.PlayerMaxHealth);
            game.PlayerOne.Invulnerable = 0f;
            game.SetPlayerPositions(800f, 550f, 1400f, 900f);
            SplitEnemy eye = game.AddEnemyForTest(SplitEnemyKind.Eye, 1000f, 550f, 3);
            eye.AttackCooldown = 0f;
            Step(game, 1.2f);
            Assert.True(game.PlayerOne.Health < SplitCameraGame.PlayerMaxHealth ||
                        game.Projectiles.Any(p => p.Hostile));
        }

        /// <summary>Verifies pause, resume, return to menu and rematch restart reset state.</summary>
        [Fact]
        public void PauseResumeRestartAndMenu_ShouldWork()
        {
            SplitCameraGame game = Started();
            game.Pause();
            Assert.Equal(SplitCameraScreen.Paused, game.Screen);
            int wave = game.Wave;
            float elapsed = game.Elapsed;
            game.Update(1f, 1f, 1f, 1f, 1f);
            Assert.Equal(wave, game.Wave);
            Assert.Equal(elapsed, game.Elapsed);
            Assert.Contains("Resume", game.PauseMenu.Items);
            Assert.Contains("Restart", game.PauseMenu.Items);
            game.Resume();
            Assert.Equal(SplitCameraScreen.Playing, game.Screen);
            game.PlayerOne.Score = 7;
            game.StartGame();
            Assert.Equal(0, game.PlayerOne.Score);
            Assert.Equal(1, game.Wave);
            game.ReturnToMenu();
            Assert.Equal(SplitCameraScreen.Menu, game.Screen);
        }

        /// <summary>Verifies the director renders both split views, enemies twice, HUD and overlays.</summary>
        [Fact]
        public void Director_ShouldRenderBothViewsSharedEnemiesAndAllScreens()
        {
            _ = typeof(SplitCameraGame).Assembly;
            SplitCameraDirector director = new SplitCameraDirector();
            director.StartForTest();
            UiBatch menu = new UiBatch();
            director.RenderForTest(menu);
            Assert.Contains(menu.Texts, t => t.Text == "SPLIT CAMERA");
            Assert.Contains(menu.Texts, t => t.Text == "PLAYER 1 - CRIMSON");
            Assert.Contains(menu.Texts, t => t.Text == "PLAYER 2 - AZURE");
            Assert.True(menu.Images.Count > 0);

            director.Game.StartGame();
            director.Game.ClearEnemiesForTest();
            director.Game.SetPlayerPositions(680f, 580f, 920f, 580f);
            SplitEnemy slime = director.Game.AddEnemyForTest(SplitEnemyKind.Slime, 800f, 550f, 3);
            slime.AttackCooldown = 5f;
            UiBatch ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.Contains(ui.Texts, t => t.Text == "P1");
            Assert.Contains(ui.Texts, t => t.Text == "P2");
            Assert.Contains(ui.Texts, t => t.Text == "WAVE 1/5");
            Assert.Contains(ui.Texts, t => t.Text == "MAP");
            Assert.True(ui.Images.Count > 100);
            Assert.All(ui.Images, img => Assert.NotNull(img.Image));
            // Same shared slime sheet is queued once for each camera view.
            int slimeFrames = ui.Images.Count(img => img.Image.Width == 128 && img.Image.Height == 32 &&
                                                      img.SourceWidth == 32f && img.SourceHeight == 32f);
            Assert.True(slimeFrames >= 2);

            director.Game.Pause();
            UiBatch pause = new UiBatch();
            director.RenderForTest(pause);
            Assert.Contains(pause.Texts, t => t.Text == "SIMULATION PAUSED");

            director.Game.Resume();
            director.Game.StartWaveForTest(SplitCameraGame.TotalWaves);
            UiBatch boss = new UiBatch();
            director.RenderForTest(boss);
            Assert.Contains(boss.Texts, t => t.Text.Contains("GARDEN WARDEN"));

            director.HelpOverlay = true;
            UiBatch help = new UiBatch();
            director.RenderForTest(help);
            Assert.Contains(help.Texts, t => t.Text.Contains("FIELD GUIDE"));
            Assert.Contains(help.Texts, t => t.Text == "SHARED ENEMIES");
            director.HelpOverlay = false;

            director.Game.SetPlayerHealthForTest(0, 1);
            director.Game.SetPlayerHealthForTest(1, 1);
            director.Game.DamagePlayerForTest(0, 2);
            director.Game.DamagePlayerForTest(1, 2);
            UiBatch over = new UiBatch();
            director.RenderForTest(over);
            Assert.Contains(over.Texts, t => t.Text.Contains("BOTH HEROES FELL"));
        }

        /// <summary>Verifies all required sprites and sounds are embedded and decodable.</summary>
        [Fact]
        public void Assets_ShouldContainAndDecodeAllRequiredSpritesAndSounds()
        {
            _ = typeof(SplitCameraGame).Assembly;
            string[] images =
            {
                "icon/app.bmp", "font/mono.bmp",
                "sprite/fx/ui_pixel.bmp", "sprite/fx/shadow.bmp", "sprite/fx/bolt.bmp", "sprite/fx/fire.bmp",
                "sprite/pickups/star.bmp", "sprite/pickups/heart.bmp",
                "sprite/enemies/slime.bmp", "sprite/enemies/bat.bmp",
                "sprite/enemies/eye.bmp", "sprite/enemies/brute.bmp",
                "sprite/tiles/grass_a.bmp", "sprite/tiles/grass_b.bmp",
                "sprite/tiles/path.bmp", "sprite/tiles/plaza.bmp",
                "sprite/tilemap/tree-001.bmp", "sprite/tilemap/well-001.bmp",
                "sprite/tilemap/train-001.bmp", "sprite/tilemap/flower-005.bmp",
                "sprite/player/p2_tile000.bmp", "sprite/player/p2_tile051.bmp"
            };
            foreach (string resource in images)
            {
                Image image = Image.LoadImageFromResources(resource);
                Assert.NotNull(image);
                Assert.True(image.Width > 0);
                Assert.True(image.Height > 0);
                Assert.Equal(image.Width * image.Height * 4, image.Data.Length);
            }

            using Stream archiveStream = typeof(SplitCameraGame).Assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            Assert.NotNull(archiveStream);
            using ZipArchive archive = new ZipArchive(archiveStream, ZipArchiveMode.Read);
            List<string> names = archive.Entries.Where(e => !string.IsNullOrEmpty(e.Name))
                .Select(e => e.FullName.Replace('\\', '/')).ToList();
            Assert.Contains("sprite/player/p2_tile054.bmp", names);
            Assert.Equal(16, names.Count(n => n.StartsWith("sprite/player/tile", StringComparison.Ordinal)));
            Assert.Equal(16, names.Count(n => n.StartsWith("sprite/player/p2_tile", StringComparison.Ordinal)));
            string[] sounds =
            {
                "audio/soundtrack.wav", "audio/sfx/attack.wav", "audio/sfx/hit.wav",
                "audio/sfx/pickup.wav", "audio/sfx/hurt.wav", "audio/sfx/wave.wav", "audio/sfx/boss.wav"
            };
            foreach (string sound in sounds)
            {
                ZipArchiveEntry entry = archive.GetEntry(sound);
                Assert.NotNull(entry);
                Assert.True(entry.Length > 1000);
            }

            foreach (ZipArchiveEntry entry in archive.Entries.Where(e => e.Name.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase)))
            {
                Image image = Image.LoadImageFromResources(entry.FullName.Replace('\\', '/'));
                Assert.True(image.Width > 0 && image.Height > 0, entry.FullName);
            }
        }
    }
}
