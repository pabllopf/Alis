// --------------------------------------------------------------------------
//  File:BeatEmUpTests.cs
//  Alis: NEON RAMPAGE - gameplay, combat, AI, arena, UI and audio tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Audio;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Sample.BeatEmUp.Test
{
    /// <summary>
    ///     Comprehensive deterministic tests for NEON RAMPAGE covering menus, movement, combo
    ///     chain, hitboxes, hitstop, knockback, enemy AI coordination, boss phases, arenas,
    ///     destructible/throwable props, pickups, audio and embedded assets.
    /// </summary>
    public class BeatEmUpTests
    {
        /// <summary>Verifies title -> story -> character select -> gameplay flow.</summary>
        [Fact]
        public void MenuFlow_ShouldStartRunThroughStoryAndCharacterSelect()
        {
            BeatGame game = new BeatGame();
            Assert.Equal(BeatScreen.Title, game.Screen);
            Assert.Equal(4, game.TitleMenu.Count);
            game.TitleMenu.Select(0);
            game.MenuActivate();
            Assert.Equal(BeatScreen.Story, game.Screen);
            game.AdvanceStory();
            Assert.Equal(BeatScreen.CharacterSelect, game.Screen);
            Assert.Equal(4, game.CharacterMenu.Count);
            game.CharacterMenu.Select(0);
            game.MenuActivate();
            Assert.Equal(BeatScreen.Playing, game.Screen);
            Assert.Equal(0, game.CurrentLevelIndex);
            Assert.Equal(BeatConfig.InitialLives, game.Player.Lives);
            Assert.Equal(game.Player.MaxHealth, game.Player.Health);
            game.Pause();
            Assert.Equal(BeatScreen.Paused, game.Screen);
            game.Resume();
            Assert.Equal(BeatScreen.Playing, game.Screen);
            game.Pause();
            game.PauseMenu.Select(3);
            game.MenuActivate();
            Assert.Equal(BeatScreen.Title, game.Screen);
        }

        /// <summary>Verifies locked character entries cannot start a run.</summary>
        [Fact]
        public void CharacterSelect_ShouldRejectLockedFighters()
        {
            BeatGame game = new BeatGame();
            game.TitleMenu.Select(1);
            game.MenuActivate();
            Assert.Equal(BeatScreen.CharacterSelect, game.Screen);
            game.CharacterMenu.Select(1);
            game.MenuActivate();
            Assert.True(game.CharacterLockedNotice);
            Assert.Equal(BeatScreen.CharacterSelect, game.Screen);
            game.CharacterMenu.Select(2);
            game.MenuActivate();
            Assert.Equal(BeatScreen.CharacterSelect, game.Screen);
        }

        /// <summary>Verifies options adjust volumes, capture rebinds and swap collisions.</summary>
        [Fact]
        public void Options_ShouldAdjustVolumesAndRebindKeys()
        {
            BeatGame game = new BeatGame();
            game.OpenOptions(BeatScreen.Title);
            Assert.Equal(BeatScreen.Options, game.Screen);
            Assert.Equal(14, game.OptionsRowCount);
            float master = game.Settings.MasterVolume;
            game.HandleOptionsKey(ConsoleKey.RightArrow);
            Assert.True(game.Settings.MasterVolume > master);
            game.HandleOptionsKey(ConsoleKey.LeftArrow);
            Assert.True(game.Settings.MasterVolume <= master + 0.001f);

            int lightRow = 3 + Array.IndexOf(InputBindings.AllActions, BeatInputAction.LightAttack);
            game.SelectOptionsRow(lightRow);
            game.HandleOptionsKey(ConsoleKey.Enter);
            Assert.True(game.OptionsCapturingKey);
            game.HandleOptionsKey(ConsoleKey.U);
            Assert.False(game.OptionsCapturingKey);
            Assert.Equal(ConsoleKey.U, game.Settings.Bindings.GetKey(BeatInputAction.LightAttack));

            int heavyRow = 3 + Array.IndexOf(InputBindings.AllActions, BeatInputAction.HeavyAttack);
            game.SelectOptionsRow(heavyRow);
            game.HandleOptionsKey(ConsoleKey.Enter);
            game.HandleOptionsKey(ConsoleKey.U);
            Assert.Equal(ConsoleKey.U, game.Settings.Bindings.GetKey(BeatInputAction.HeavyAttack));
            Assert.Equal(ConsoleKey.K, game.Settings.Bindings.GetKey(BeatInputAction.LightAttack));
            game.HandleOptionsKey(ConsoleKey.Escape);
            Assert.Equal(BeatScreen.Title, game.Screen);
        }

        /// <summary>Verifies pressed edges fire once while held keys stay active.</summary>
        [Fact]
        public void InputCollector_ShouldEdgeTriggerAndTrackHeldKeys()
        {
            BeatInputCollector input = new BeatInputCollector();
            InputBindings bindings = new InputBindings();
            input.OnKeyPressed(ConsoleKey.J, bindings);
            PlayerInput frame = input.Build(bindings);
            Assert.True(frame.LightPressed);
            Assert.False(input.Build(bindings).LightPressed);
            input.OnKeyHeld(ConsoleKey.J);
            Assert.False(input.Build(bindings).LightPressed);

            input.OnKeyPressed(ConsoleKey.A, bindings);
            frame = input.Build(bindings);
            Assert.Equal(-1f, frame.MoveX);
            input.OnKeyReleased(ConsoleKey.A);
            Assert.Equal(0f, input.Build(bindings).MoveX);

            input.OnKeyPressed(ConsoleKey.I, bindings);
            Assert.True(input.Build(bindings).BlockHeld);
            input.OnKeyPressed(ConsoleKey.L, bindings);
            frame = input.Build(bindings);
            Assert.True(frame.DashPressed);
            Assert.False(input.Build(bindings).DashPressed);
            input.Clear();
            Assert.Equal(0f, input.Build(bindings).MoveY);
        }

        /// <summary>Verifies movement in all directions, diagonal normalization and stage clamps.</summary>
        [Fact]
        public void Movement_ShouldMoveDiagonallyAndClampToStage()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            game.Player.X = 200f;
            game.Player.Y = BeatConfig.LaneCenter;
            float startX = game.Player.X;
            game.Update(0.05f, new PlayerInput { MoveX = 1f });
            Assert.True(game.Player.X > startX);
            Assert.Equal(FighterState.Moving, game.Player.State);
            Assert.Equal(1, game.Player.Facing);
            Assert.True(game.Player.Animation.CurrentId == AnimationId.Walk);

            float x0 = game.Player.X;
            float y0 = game.Player.Y;
            game.Update(0.05f, new PlayerInput { MoveX = 1f, MoveY = 1f });
            Assert.True(game.Player.X > x0);
            Assert.True(game.Player.Y > y0);

            game.Player.X = -500f;
            game.Player.Y = -500f;
            game.Update(0.016f, new PlayerInput());
            Assert.True(game.Player.X >= BeatConfig.StageLeft);
            Assert.True(game.Player.Y >= BeatConfig.LaneTop);
            game.Player.X = 999999f;
            game.Player.Y = 999999f;
            game.Update(0.016f, new PlayerInput());
            Assert.True(game.Player.X <= game.CurrentLevel.Width - BeatConfig.StageRightMargin);
            Assert.True(game.Player.Y <= BeatConfig.LaneBottom);
        }

        /// <summary>Verifies dash spends energy, moves quickly, grants invulnerability and has cooldown.</summary>
        [Fact]
        public void Dash_ShouldMoveCostEnergyGrantInvulnerabilityAndCooldown()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            game.ClearPropsForTest();
            float startX = game.Player.X;
            float energy = game.Player.Energy;
            game.Update(0.016f, new PlayerInput { DashPressed = true });
            Assert.Equal(FighterState.Dashing, game.Player.State);
            Assert.True(game.Player.Energy < energy);
            Assert.True(game.Player.DashCooldown > 0f);
            Assert.True(game.Player.IsInvulnerable);
            float afterDashEnergy = game.Player.Energy;
            game.Update(0.016f, new PlayerInput { DashPressed = true });
            Assert.True(game.Player.Energy >= afterDashEnergy - 1f);
            for (int i = 0; i < 30; i++)
            {
                game.Update(0.02f, new PlayerInput());
            }

            Assert.True(game.Player.X > startX + 30f);
            Assert.NotEqual(FighterState.Dashing, game.Player.State);
        }

        /// <summary>Verifies jump arc and jump attack state transitions.</summary>
        [Fact]
        public void Jump_ShouldAscendLandAndAllowJumpAttack()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            game.ClearPropsForTest();
            game.Update(0.016f, new PlayerInput { JumpPressed = true });
            Assert.Equal(FighterState.Jumping, game.Player.State);
            Assert.True(game.Player.Z > 0f);
            game.Update(0.1f, new PlayerInput());
            Assert.True(game.Player.Z > 10f);
            game.Update(0.016f, new PlayerInput { LightPressed = true });
            Assert.Equal(FighterState.Attacking, game.Player.State);
            Assert.Equal(AttackId.PlayerJumpAttack, game.Player.LastAttack);
            int guard = 0;
            while ((game.Player.Z > 0f || game.Player.State == FighterState.Attacking) && guard++ < 150)
            {
                game.Update(0.02f, new PlayerInput());
            }

            Assert.Equal(FighterState.Neutral, game.Player.State);
            Assert.Equal(0f, game.Player.Z);
        }

        /// <summary>Verifies the light-light-light-heavy input-buffered combo chain timing.</summary>
        [Fact]
        public void ComboChain_ShouldBufferAndCancelIntoLight3AndHeavyFinisher()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            game.ClearPropsForTest();
            game.Update(0.016f, new PlayerInput { LightPressed = true });
            Assert.Equal(FighterState.Attacking, game.Player.State);
            Assert.Equal(AttackId.PlayerLight1, game.Player.LastAttack);
            game.Update(0.016f, new PlayerInput { LightPressed = true });
            Assert.Equal(AttackId.PlayerLight1, game.Player.LastAttack);

            int guard = 0;
            while (game.Player.LastAttack == AttackId.PlayerLight1 && guard++ < 40)
            {
                game.Update(0.01f, new PlayerInput());
            }

            Assert.Equal(AttackId.PlayerLight2, game.Player.LastAttack);
            game.Update(0.01f, new PlayerInput { LightPressed = true });
            guard = 0;
            while (game.Player.LastAttack == AttackId.PlayerLight2 && guard++ < 40)
            {
                game.Update(0.01f, new PlayerInput());
            }

            Assert.Equal(AttackId.PlayerLight3, game.Player.LastAttack);
            game.Update(0.01f, new PlayerInput { HeavyPressed = true });
            guard = 0;
            while (game.Player.LastAttack == AttackId.PlayerLight3 && guard++ < 50)
            {
                game.Update(0.01f, new PlayerInput());
            }

            Assert.Equal(AttackId.PlayerHeavy, game.Player.LastAttack);
            guard = 0;
            while (game.Player.State == FighterState.Attacking && guard++ < 80)
            {
                game.Update(0.01f, new PlayerInput());
            }

            Assert.NotEqual(FighterState.Attacking, game.Player.State);
        }

        /// <summary>Verifies uppercut costs energy and launches lightweight enemies into the air.</summary>
        [Fact]
        public void Uppercut_ShouldLaunchEnemyAirborne()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            game.ClearPropsForTest();
            game.Player.X = 300f;
            game.Player.Y = BeatConfig.LaneCenter;
            game.Player.Facing = 1;
            Enemy enemy = game.AddTestEnemy(EnemyKind.StreetThug, 350f, BeatConfig.LaneCenter);
            enemy.MaxHealth = 300f;
            enemy.Health = 300f;
            float energy = game.Player.Energy;
            game.Update(0.016f, new PlayerInput { MoveY = -1f, HeavyPressed = true });
            Assert.Equal(AttackId.PlayerUppercut, game.Player.LastAttack);
            Assert.True(game.Player.Energy < energy);
            int guard = 0;
            while (enemy.Health >= 300f && guard++ < 60)
            {
                game.Update(0.01f, new PlayerInput());
            }

            Assert.True(enemy.Health < 300f);
            Assert.True(enemy.State == FighterState.Airborne || enemy.State == FighterState.Falling || enemy.Z > 0f);
            Assert.True(enemy.Z > 0f || enemy.VelocityZ > 0f);
        }

        /// <summary>Verifies hitbox activation follows animation frame events and never double-hits.</summary>
        [Fact]
        public void AttackHitbox_ShouldActivateOnFramesDealDamageOnceAndStop()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            game.ClearPropsForTest();
            game.Player.X = 300f;
            game.Player.Y = BeatConfig.LaneCenter;
            game.Player.Facing = 1;
            Enemy enemy = game.AddTestEnemy(EnemyKind.StreetThug, 356f, BeatConfig.LaneCenter);
            enemy.MaxHealth = 200f;
            enemy.Health = 200f;
            enemy.Speed = 0f;
            enemy.DepthSpeed = 0f;

            game.Update(0.01f, new PlayerInput { LightPressed = true });
            Assert.False(game.Player.HitboxActive);
            Assert.Equal(AnimationId.LightAttack1, game.Player.Animation.CurrentId);
            int guard = 0;
            while (enemy.Health >= 200f && guard++ < 40)
            {
                game.Update(0.01f, new PlayerInput());
            }

            Assert.True(enemy.Health < 200f);
            float healthAfterHit = enemy.Health;
            Assert.Contains(enemy.Id, game.Player.AttackHitTargets);
            Assert.True(game.Combo.Hits >= 1);
            Assert.True(game.TotalHits >= 1);
            guard = 0;
            while (game.Player.HitboxActive && guard++ < 30)
            {
                game.Update(0.01f, new PlayerInput());
                Assert.Equal(healthAfterHit, enemy.Health);
            }

            Assert.True(guard < 30);
            game.Update(0.5f, new PlayerInput());
            Assert.False(game.Player.HitboxActive);
        }

        /// <summary>Verifies heavy attacks cause knockback, hitstop, screen shake and score.</summary>
        [Fact]
        public void HeavyAttack_ShouldKnockbackTriggerHitstopShakeAndScore()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            game.ClearPropsForTest();
            game.Player.X = 300f;
            game.Player.Y = BeatConfig.LaneCenter;
            game.Player.Facing = 1;
            Enemy enemy = game.AddTestEnemy(EnemyKind.StreetThug, 370f, BeatConfig.LaneCenter);
            enemy.MaxHealth = 300f;
            enemy.Health = 300f;
            enemy.Speed = 0f;
            enemy.DepthSpeed = 0f;
            game.Update(0.016f, new PlayerInput { HeavyPressed = true });
            int guard = 0;
            while (enemy.Health >= 300f && guard++ < 60)
            {
                game.Update(0.01f, new PlayerInput());
            }

            Assert.True(enemy.Health < 300f);
            Assert.True(game.Hitstop.IsActive);
            Assert.True(game.Camera.ShakeIntensity > 0f);
            Assert.True(game.Combo.Hits >= 1);
            Assert.True(game.Score > 0);
            Assert.True(enemy.State == FighterState.Knockback || enemy.State == FighterState.Stunned ||
                        enemy.State == FighterState.Falling || enemy.VelocityX > 0f);
        }

        /// <summary>Verifies hitstop pauses actors while its timer decays and UI time keeps running.</summary>
        [Fact]
        public void Hitstop_ShouldPauseActorsAndDecay()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            game.ClearPropsForTest();
            game.Player.X = 300f;
            game.Player.Y = BeatConfig.LaneCenter;
            Enemy enemy = game.AddTestEnemy(EnemyKind.StreetThug, 370f, BeatConfig.LaneCenter);
            enemy.MaxHealth = 300f;
            enemy.Health = 300f;
            enemy.Speed = 0f;
            enemy.DepthSpeed = 0f;
            game.Update(0.016f, new PlayerInput { HeavyPressed = true });
            int guard = 0;
            while (!game.Hitstop.IsActive && guard++ < 80)
            {
                game.Update(0.01f, new PlayerInput());
            }

            Assert.True(game.Hitstop.IsActive);
            float remaining = game.Hitstop.Remaining;
            float playerX = game.Player.X;
            float enemyX = enemy.X;
            game.Update(0.02f, new PlayerInput());
            Assert.True(game.Hitstop.Remaining < remaining);
            Assert.Equal(playerX, game.Player.X);
            Assert.Equal(enemyX, enemy.X);
            Assert.True(game.Effects.FloatingTexts.Count > 0);
        }

        /// <summary>Verifies blocking reduces damage and keeps the guard state for light/medium hits.</summary>
        [Fact]
        public void Block_ShouldReduceDamageAndHoldGuard()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            game.ClearPropsForTest();
            game.Player.X = 300f;
            game.Player.Y = BeatConfig.LaneCenter;
            float full = game.Player.Health;
            game.ApplyPlayerHitForTest(20, KnockbackType.Medium, 200f, 0f, 1, false);
            float unblockedDamage = full - game.Player.Health;
            Assert.True(unblockedDamage > 0f);

            game.Player.Health = full;
            game.Player.InvulnerableTimer = 0f;
            game.Player.State = FighterState.Blocking;
            game.Player.IsBlocking = true;
            game.Player.PlayAnimation(AnimationId.Block, true);
            game.ApplyPlayerHitForTest(20, KnockbackType.Medium, 200f, 0f, 1, false);
            float blockedDamage = full - game.Player.Health;
            Assert.True(blockedDamage > 0f);
            Assert.True(blockedDamage < unblockedDamage);
            Assert.Equal(FighterState.Blocking, game.Player.State);
            Assert.True(game.Player.IsBlocking);
        }

        /// <summary>Verifies player damage resets the hit combo and cancels held props.</summary>
        [Fact]
        public void PlayerDamage_ShouldResetComboAndDropHeldProp()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            Prop prop = game.Props.Count > 0 ? game.Props[0] : null;
            Assert.NotNull(prop);
            game.Player.X = prop.X;
            game.Player.Y = prop.Y;
            game.Update(0.016f, new PlayerInput { InteractPressed = true });
            Assert.Same(prop, game.Player.HeldProp);
            game.Combo.AddHit();
            game.Combo.AddHit();
            Assert.True(game.Combo.IsActive);
            game.ApplyPlayerHitForTest(8, KnockbackType.Light, 100f, 0f, 1, false);
            Assert.Equal(0, game.Combo.Hits);
            Assert.Null(game.Player.HeldProp);
            Assert.False(prop.Held);
        }

        /// <summary>Verifies grappler grab ignores block, immobilizes the player and can be escaped by mashing.</summary>
        [Fact]
        public void GrapplerGrab_ShouldImmobilizeAndAllowEscapeByMashing()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            game.ClearPropsForTest();
            game.Player.X = 300f;
            game.Player.Y = BeatConfig.LaneCenter;
            Enemy grappler = game.AddTestEnemy(EnemyKind.Grappler, 346f, BeatConfig.LaneCenter);
            grappler.Speed = 0f;
            grappler.DepthSpeed = 0f;
            grappler.Facing = -1;
            game.Player.State = FighterState.Blocking;
            game.Player.IsBlocking = true;
            game.BeginEnemyAttackForTest(grappler, AttackId.EnemyGrab);
            int guard = 0;
            while (game.Player.State != FighterState.Grabbed && guard++ < 80)
            {
                game.Update(0.01f, new PlayerInput { BlockHeld = true });
            }

            Assert.Equal(FighterState.Grabbed, game.Player.State);
            Assert.True(grappler.IsGrabbing);
            Assert.True(game.Player.GrabTimer > 0f);
            float health = game.Player.Health;
            guard = 0;
            while (game.Player.State == FighterState.Grabbed && guard++ < 120)
            {
                game.Update(0.02f, new PlayerInput { LightPressed = true });
            }

            Assert.NotEqual(FighterState.Grabbed, game.Player.State);
            Assert.False(grappler.IsGrabbing);
            Assert.True(game.Player.Health < health);
        }

        /// <summary>Verifies enemy archetype stats are distinct and required animations exist.</summary>
        [Fact]
        public void EnemyArchetypes_ShouldHaveDistinctStatsAndAnimations()
        {
            Enemy thug = new Enemy(EnemyKind.StreetThug);
            Enemy runner = new Enemy(EnemyKind.Runner);
            Enemy bruiser = new Enemy(EnemyKind.Bruiser);
            Enemy grappler = new Enemy(EnemyKind.Grappler);
            Boss boss = new Boss();
            Assert.True(thug.MaxHealth > 0 && runner.MaxHealth > 0 && bruiser.MaxHealth > 0 && grappler.MaxHealth > 0);
            Assert.True(runner.Speed > thug.Speed);
            Assert.True(bruiser.MaxHealth > thug.MaxHealth);
            Assert.True(bruiser.KnockbackResistance < thug.KnockbackResistance);
            Assert.True(grappler.Animations.Has(AnimationId.EnemyGrab));
            Assert.True(boss.IsBoss);
            Assert.True(boss.MaxHealth > bruiser.MaxHealth);
            Assert.True(boss.KnockbackResistance < bruiser.KnockbackResistance);
            Assert.All(new[] { thug, runner, bruiser, grappler },
                enemy => Assert.True(enemy.Animations.Has(AnimationId.EnemyIdle) && enemy.Animations.Has(AnimationId.EnemyWalk) &&
                                    enemy.Animations.Has(AnimationId.EnemyAttackLight) && enemy.Animations.Has(AnimationId.EnemyBlock) &&
                                    enemy.Animations.Has(AnimationId.EnemyDead)));
        }

        /// <summary>Verifies knockback, launch and resistance rules for light and heavy enemies.</summary>
        [Fact]
        public void Knockback_ShouldRespectKnockbackAndLaunchResistance()
        {
            Enemy thug = new Enemy(EnemyKind.StreetThug);
            thug.X = 200f;
            thug.Y = BeatConfig.LaneCenter;
            DamageOutcome outcome = thug.ReceiveDamage(10, KnockbackType.Heavy, 300f, 0f, 1, false);
            Assert.False(outcome.Killed);
            Assert.True(outcome.KnockedDown);
            Assert.Equal(FighterState.Knockback, thug.State);
            Assert.True(thug.VelocityX > 0f);

            Enemy bruiser = new Enemy(EnemyKind.Bruiser);
            DamageOutcome heavy = bruiser.ReceiveDamage(10, KnockbackType.Heavy, 300f, 0f, 1, false);
            Assert.True(heavy.Damage > 0);
            Assert.False(heavy.KnockedDown);
            Assert.Equal(FighterState.Stunned, bruiser.State);

            Enemy launched = new Enemy(EnemyKind.StreetThug);
            DamageOutcome launch = launched.ReceiveDamage(10, KnockbackType.Launch, 100f, 500f, 1, false);
            Assert.True(launch.Launched);
            Assert.Equal(FighterState.Airborne, launched.State);
            Assert.True(launched.VelocityZ > 0f);

            Boss boss = new Boss();
            DamageOutcome bossLaunch = boss.ReceiveDamage(10, KnockbackType.Launch, 100f, 500f, 1, false);
            Assert.False(bossLaunch.Launched);
            Assert.NotEqual(FighterState.Airborne, boss.State);
        }

        /// <summary>Verifies hitboxes mirror with facing and rectangle overlap math works.</summary>
        [Fact]
        public void HitboxGeometry_ShouldMirrorWithFacingAndOverlapHurtboxes()
        {
            AttackDefinition attack = AttackCatalog.Get(AttackId.PlayerLight1);
            var right = attack.GetHitbox(300f, 500f, 0f, 1);
            var left = attack.GetHitbox(300f, 500f, 0f, -1);
            Assert.True(right.X > 300f);
            Assert.True(left.X < 300f);
            Assert.Equal(right.W, left.W);
            Assert.Equal(right.H, left.H);
            var target = new Alis.Core.Aspect.Math.Shapes.Rectangle.RectangleF(330f, 400f, 40f, 100f);
            Assert.True(BeatGeometry.Overlaps(right, target));
            Assert.False(BeatGeometry.Overlaps(left, target));
            Assert.True(BeatGeometry.Contains(right, right.X + 1f, right.Y + 1f));
        }

        /// <summary>Verifies enemy attack tokens limit simultaneous attackers.</summary>
        [Fact]
        public void EnemyCoordinator_ShouldLimitSimultaneousAttackers()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            game.ClearPropsForTest();
            game.Player.X = 300f;
            game.Player.Y = BeatConfig.LaneCenter;
            game.Player.InvulnerableTimer = 999f;
            game.Coordinator.MaxAttackers = 1;
            for (int i = 0; i < 4; i++)
            {
                Enemy enemy = game.AddTestEnemy(EnemyKind.StreetThug, 336f + i * 14f, BeatConfig.LaneCenter);
                enemy.AttackCooldown = 0f;
                enemy.Speed = 0f;
                enemy.DepthSpeed = 0f;
                enemy.Facing = -1;
            }

            for (int i = 0; i < 120; i++)
            {
                game.Update(0.02f, new PlayerInput());
                int tokens = 0;
                int attacking = 0;
                for (int e = 0; e < game.Enemies.Count; e++)
                {
                    if (game.Enemies[e].HasAttackToken)
                    {
                        tokens++;
                    }

                    if (game.Enemies[e].State == FighterState.Attacking)
                    {
                        attacking++;
                    }
                }

                Assert.True(tokens <= 1);
                Assert.True(attacking <= 1);
            }
        }

        /// <summary>Verifies enemies align depth toward the player and separate to avoid clumping.</summary>
        [Fact]
        public void Enemies_ShouldAlignDepthAndSeparate()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            game.ClearPropsForTest();
            game.Player.X = 260f;
            game.Player.Y = BeatConfig.LaneBottom - 30f;
            Enemy aligned = game.AddTestEnemy(EnemyKind.StreetThug, 520f, BeatConfig.LaneTop + 20f);
            aligned.Speed = 0f;
            aligned.DepthSpeed = 90f;
            float startDy = Math.Abs(aligned.Y - game.Player.Y);
            for (int i = 0; i < 50; i++)
            {
                game.Update(0.02f, new PlayerInput());
            }

            float endDy = Math.Abs(aligned.Y - game.Player.Y);
            Assert.True(endDy < startDy - 25f);

            game.ClearEnemiesForTest();
            game.Player.X = 200f;
            game.Player.Y = BeatConfig.LaneTop;
            List<Enemy> cluster = new List<Enemy>();
            for (int i = 0; i < 4; i++)
            {
                Enemy e = game.AddTestEnemy(EnemyKind.StreetThug, 700f + i * 2f, BeatConfig.LaneCenter);
                e.AttackCooldown = 999f;
                e.Speed = 0f;
                e.DepthSpeed = 0f;
                cluster.Add(e);
            }

            for (int i = 0; i < 12; i++)
            {
                game.Update(0.02f, new PlayerInput());
            }

            float minDistance = float.MaxValue;
            for (int a = 0; a < cluster.Count; a++)
            {
                for (int b = a + 1; b < cluster.Count; b++)
                {
                    float d = BeatGeometry.Distance(cluster[a].X, cluster[a].Y, cluster[b].X, cluster[b].Y);
                    if (d < minDistance)
                    {
                        minDistance = d;
                    }
                }
            }

            Assert.True(minDistance > 18f);
            Assert.True(cluster.All(e => e.Y >= BeatConfig.LaneTop && e.Y <= BeatConfig.LaneBottom));
        }

        /// <summary>Verifies enemy attacks damage the player and cancel the combo.</summary>
        [Fact]
        public void EnemyAttack_ShouldDamagePlayerAndCancelCombo()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            game.ClearPropsForTest();
            game.Player.X = 300f;
            game.Player.Y = BeatConfig.LaneCenter;
            Enemy enemy = game.AddTestEnemy(EnemyKind.StreetThug, 352f, BeatConfig.LaneCenter);
            enemy.Speed = 0f;
            enemy.DepthSpeed = 0f;
            enemy.Facing = -1;
            game.Combo.AddHit();
            game.Combo.AddHit();
            float health = game.Player.Health;
            game.BeginEnemyAttackForTest(enemy, AttackId.EnemyLight);
            int guard = 0;
            while (game.Player.Health >= health && guard++ < 80)
            {
                game.Update(0.01f, new PlayerInput());
            }

            Assert.True(game.Player.Health < health);
            Assert.Equal(0, game.Combo.Hits);
            Assert.True(game.Player.State == FighterState.Hurt || game.Player.State == FighterState.Stunned ||
                        game.Player.State == FighterState.Knockback);
        }

        /// <summary>Verifies street thug blocking triggers against player attacks and blocks chip damage.</summary>
        [Fact]
        public void EnemyBlock_ShouldReduceAttackDamage()
        {
            Enemy enemy = new Enemy(EnemyKind.StreetThug);
            enemy.X = 300f;
            enemy.Y = BeatConfig.LaneCenter;
            enemy.State = FighterState.Blocking;
            enemy.IsBlocking = true;
            enemy.PlayAnimation(AnimationId.EnemyBlock, true);
            float before = enemy.Health;
            DamageOutcome outcome = enemy.ReceiveDamage(20, KnockbackType.Light, 100f, 0f, 1, false);
            Assert.True(outcome.Blocked);
            Assert.True(outcome.Damage < 20);
            Assert.Equal(FighterState.Blocking, enemy.State);
            Assert.True(enemy.Health < before);
        }

        /// <summary>Verifies all five zones are distinct and final arena is the boss arena.</summary>
        [Fact]
        public void Levels_ShouldProvideFiveZonesWithArenasPropsAndBossFinale()
        {
            Assert.Equal(5, LevelCatalog.All.Count);
            HashSet<BeatTheme> themes = new HashSet<BeatTheme>();
            for (int i = 0; i < LevelCatalog.All.Count; i++)
            {
                LevelDef level = LevelCatalog.Get(i);
                Assert.Equal(i + 1, level.Number);
                Assert.False(string.IsNullOrWhiteSpace(level.Name));
                Assert.True(themes.Add(level.Theme));
                Assert.NotEmpty(level.Arenas);
                Assert.NotEmpty(level.Props);
                Assert.NotEmpty(level.Ambient);
                ArenaDef last = level.Arenas[level.Arenas.Count - 1];
                Assert.True(level.Width >= last.CameraX + BeatConfig.DesignWidth);
                Assert.Equal(i == LevelCatalog.All.Count - 1, last.IsBossArena);
                for (int a = 0; a < level.Arenas.Count; a++)
                {
                    Assert.NotEmpty(level.Arenas[a].Waves);
                    Assert.True(level.Arenas[a].LockMaxX > level.Arenas[a].LockMinX);
                }
            }
        }

        /// <summary>Verifies arena lock, waves, clear prompt and zone transition.</summary>
        [Fact]
        public void Arena_ShouldLockWavesClearAndTransitionToNextZone()
        {
            BeatGame game = NewPlayingGame();
            game.ClearPropsForTest();
            LevelDef level = game.CurrentLevel;
            for (int a = 0; a < level.Arenas.Count; a++)
            {
                ArenaDef arena = level.Arenas[a];
                game.Player.X = arena.TriggerX;
                game.Player.Y = BeatConfig.LaneCenter;
                game.Player.InvulnerableTimer = 999f;
                game.Update(0.02f, new PlayerInput());
                Assert.True(game.ArenaActive || game.Screen == BeatScreen.LevelComplete);
                if (!game.ArenaActive)
                {
                    break;
                }

                Assert.Equal(arena.CameraX, game.Camera.MinX);
                Assert.Equal(arena.CameraX, game.Camera.MaxX);
                int guard = 0;
                while (game.ArenaActive && guard++ < 4000)
                {
                    game.Player.InvulnerableTimer = 999f;
                    game.Update(0.05f, new PlayerInput());
                    if (AnyAlive(game))
                    {
                        game.KillAllEnemiesForTest();
                    }
                }

                Assert.False(game.ArenaActive);
            }

            Assert.Equal(BeatScreen.LevelComplete, game.Screen);
            game.LevelCompleteMenu.Select(0);
            game.MenuActivate();
            Assert.Equal(1, game.CurrentLevelIndex);
            Assert.Equal(BeatScreen.Playing, game.Screen);
            Assert.Equal(BeatTheme.UndergroundSubway, game.CurrentLevel.Theme);
        }

        /// <summary>Verifies final zone boss spawns with intro, three phases and victory on defeat.</summary>
        [Fact]
        public void BossZone_ShouldIntroProgressPhasesAndGrantVictory()
        {
            BeatGame game = NewPlayingGame();
            game.ClearPropsForTest();
            game.LoadLevelForTest(LevelCatalog.All.Count - 1);
            game.ClearPropsForTest();
            int bossArenaIndex = game.CurrentLevel.Arenas.Count - 1;
            ArenaDef bossArena = game.CurrentLevel.Arenas[bossArenaIndex];
            Assert.True(bossArena.IsBossArena);
            game.Player.X = bossArena.LockMinX + 120f;
            game.Player.Y = BeatConfig.LaneCenter;
            game.Player.InvulnerableTimer = 999f;
            game.StartArenaForTest(bossArenaIndex);
            Assert.True(game.ArenaActive);
            game.Update(0.02f, new PlayerInput());
            int guard = 0;
            Boss boss = null;
            while (boss == null && guard++ < 120)
            {
                game.Update(0.02f, new PlayerInput());
                boss = game.ActiveBoss;
            }

            Assert.NotNull(boss);
            Assert.True(boss.InIntro);
            Assert.True(boss.IntroTimer > 0f);
            Assert.False(boss.Animation.Finished);
            guard = 0;
            while (boss.InIntro && guard++ < 250)
            {
                game.Update(0.02f, new PlayerInput());
            }

            Assert.False(boss.InIntro);
            Assert.Equal(1, boss.Phase);
            boss.Health = boss.MaxHealth * 0.5f;
            boss.PatternTimer = 0.2f;
            boss.AttackCooldown = 0.2f;
            game.Update(0.02f, new PlayerInput());
            Assert.Equal(2, boss.Phase);
            boss.Health = boss.MaxHealth * 0.2f;
            boss.State = FighterState.Neutral;
            boss.CancelAttack();
            boss.PatternTimer = 0f;
            boss.AttackCooldown = 0f;
            game.Update(0.02f, new PlayerInput());
            Assert.Equal(3, boss.Phase);
            Assert.True(boss.RageTriggered);
            Assert.Contains(boss.State, new[] { FighterState.Attacking, FighterState.Neutral });

            boss.PatternTimer = 999f;
            boss.State = FighterState.Neutral;
            boss.CancelAttack();
            boss.SuperArmor = false;
            game.BeginEnemyAttackForTest(boss, AttackId.BossGroundSlam);
            Assert.True(boss.IsTelegraphing);
            Assert.False(boss.HitboxActive);
            guard = 0;
            while (!boss.HitboxActive && guard++ < 120)
            {
                game.Update(0.01f, new PlayerInput());
            }

            Assert.True(boss.HitboxActive);
            Assert.False(boss.IsTelegraphing);

            game.ClearEnemiesForTest();
            game.ClearPendingSpawnsForTest();
            guard = 0;
            while (game.Screen == BeatScreen.Playing && guard++ < 100)
            {
                game.Update(0.05f, new PlayerInput());
            }

            Assert.Equal(BeatScreen.Victory, game.Screen);
        }

        /// <summary>Verifies the optional gamepad provider maps sticks, buttons and edge triggers.</summary>
        [Fact]
        public void GamepadInput_ShouldMapTwinStickControlsAndEdges()
        {
            BeatInputCollector input = new BeatInputCollector();
            GamepadSnapshot snapshot = new GamepadSnapshot
            {
                Connected = true,
                LeftX = 0.8f,
                LeftY = -0.6f,
                West = true,
                North = true,
                East = true,
                South = true,
                LeftShoulder = true,
                RightShoulder = true,
                Start = true
            };
            PlayerInput frame = new PlayerInput();
            input.ApplyGamepad(snapshot, ref frame);
            Assert.Equal(0.8f, frame.MoveX, 3);
            Assert.Equal(-0.6f, frame.MoveY, 3);
            Assert.True(frame.LightPressed);
            Assert.True(frame.HeavyPressed);
            Assert.True(frame.DashPressed);
            Assert.True(frame.JumpPressed);
            Assert.True(frame.InteractPressed);
            Assert.True(frame.BlockHeld);
            Assert.True(frame.PausePressed);

            PlayerInput next = new PlayerInput();
            input.ApplyGamepad(snapshot, ref next);
            Assert.False(next.LightPressed);
            Assert.False(next.HeavyPressed);
            Assert.False(next.DashPressed);
            Assert.False(next.JumpPressed);
            Assert.False(next.InteractPressed);
            Assert.False(next.PausePressed);
            Assert.True(next.BlockHeld);
            Assert.Equal(0.8f, next.MoveX, 3);
        }

        /// <summary>Verifies the boss can be defeated through real combat to trigger victory.</summary>
        [Fact]
        public void BossCombat_ShouldBeDefeatableThroughCombatAndTriggerVictory()
        {
            BeatGame game = NewPlayingGame();
            game.ClearPropsForTest();
            game.LoadLevelForTest(LevelCatalog.All.Count - 1);
            game.ClearPropsForTest();
            int bossArenaIndex = game.CurrentLevel.Arenas.Count - 1;
            ArenaDef arena = game.CurrentLevel.Arenas[bossArenaIndex];
            game.Player.X = arena.LockMinX + 120f;
            game.Player.Y = BeatConfig.LaneCenter;
            game.Player.InvulnerableTimer = 999f;
            game.StartArenaForTest(bossArenaIndex);
            int guard = 0;
            while (game.ActiveBoss == null && guard++ < 120)
            {
                game.Update(0.02f, new PlayerInput());
            }

            Boss boss = game.ActiveBoss;
            Assert.NotNull(boss);
            boss.IntroTimer = 0.01f;
            for (int i = 0; i < 5; i++)
            {
                game.Update(0.02f, new PlayerInput());
            }

            Assert.False(boss.InIntro);
            boss.MaxHealth = 28f;
            boss.Health = 28f;
            boss.Speed = 0f;
            boss.DepthSpeed = 0f;
            boss.PatternTimer = 999f;
            boss.AttackCooldown = 999f;
            boss.State = FighterState.Neutral;
            boss.CancelAttack();
            game.Player.X = boss.X - 70f;
            game.Player.Y = boss.Y;
            game.Player.Facing = 1;
            game.Player.InvulnerableTimer = 999f;
            int attempts = 0;
            while (boss.IsAlive && attempts++ < 300)
            {
                if (game.Player.State == FighterState.Neutral)
                {
                    game.Player.X = boss.X - 70f;
                    game.Player.Y = boss.Y;
                    game.Update(0.016f, new PlayerInput { LightPressed = true });
                }
                else
                {
                    game.Update(0.02f, new PlayerInput());
                }
            }

            Assert.False(boss.IsAlive);
            Assert.True(game.DefeatedEnemies >= 1);
            guard = 0;
            while (game.Screen == BeatScreen.Playing && guard++ < 120)
            {
                game.Update(0.05f, new PlayerInput());
            }

            Assert.Equal(BeatScreen.Victory, game.Screen);
        }

        /// <summary>Verifies boss attacks all have telegraph windows and recovery data.</summary>
        [Fact]
        public void BossAttacks_ShouldHaveTelegraphHitboxesAndRecovery()
        {
            AttackId[] bossAttacks =
            {
                AttackId.BossHeavyPunch, AttackId.BossGroundSlam, AttackId.BossChargeAttack,
                AttackId.BossDoubleStrike, AttackId.BossRageShockwave
            };
            HashSet<AttackId> ids = new HashSet<AttackId>();
            foreach (AttackId id in bossAttacks)
            {
                AttackDefinition attack = AttackCatalog.Get(id);
                Assert.True(ids.Add(attack.Id));
                Assert.True(attack.TelegraphTime >= 0.3f);
                Assert.True(attack.ActiveStartFrame > 0);
                Assert.True(attack.ActiveEndFrame >= attack.ActiveStartFrame);
                Assert.True(attack.HitboxWidth > 40f);
                Assert.True(attack.HitboxHeight > 40f);
                Assert.True(attack.BaseDamage >= 10);
                Assert.True(attack.Shake >= 4f);
            }
        }

        /// <summary>Verifies props can be picked up, thrown, damaged enemies, break and drop pickups.</summary>
        [Fact]
        public void Props_ShouldBeThrowableDamageEnemiesBreakAndDropPickups()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            Prop prop = game.Props.FirstOrDefault(p => p.Type == PropType.Crate);
            Assert.NotNull(prop);
            game.Player.X = prop.X;
            game.Player.Y = prop.Y;
            game.Update(0.016f, new PlayerInput { InteractPressed = true });
            Assert.Same(prop, game.Player.HeldProp);
            Assert.True(prop.Held);
            game.Player.Facing = 1;
            Enemy enemy = game.AddTestEnemy(EnemyKind.StreetThug, prop.X + 150f, prop.Y);
            enemy.MaxHealth = 200f;
            enemy.Health = 200f;
            enemy.Speed = 0f;
            enemy.DepthSpeed = 0f;
            game.Update(0.016f, new PlayerInput { InteractPressed = true });
            Assert.False(prop.Held);
            Assert.True(prop.Thrown);
            int guard = 0;
            while (prop.Alive && guard++ < 120)
            {
                game.Update(0.02f, new PlayerInput());
            }

            Assert.False(prop.Alive);
            Assert.True(enemy.Health < 200f);
            Assert.Null(game.Player.HeldProp);
            Assert.True(game.Effects.ParticleCount > 0);
            Assert.True(game.Score > 0);
            Assert.Contains(game.Pickups, p => p.Kind == PickupKind.Health);
        }

        /// <summary>Verifies melee attacks break props and award score.</summary>
        [Fact]
        public void Attack_ShouldBreakDestructibleProp()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            Prop prop = game.Props.FirstOrDefault(p => p.Type == PropType.TrashCan || p.Type == PropType.Crate);
            Assert.NotNull(prop);
            game.Player.X = prop.X - 58f;
            game.Player.Y = prop.Y;
            game.Player.Facing = 1;
            for (int attempt = 0; attempt < 4 && prop.Alive; attempt++)
            {
                while (game.Player.State == FighterState.Attacking)
                {
                    game.Update(0.02f, new PlayerInput());
                }

                game.Update(0.016f, new PlayerInput { LightPressed = true });
                for (int i = 0; i < 50 && game.Player.State == FighterState.Attacking; i++)
                {
                    game.Update(0.01f, new PlayerInput());
                }
            }

            Assert.False(prop.Alive);
            Assert.True(game.Score > 0);
        }

        /// <summary>Verifies pickups restore health, energy and score.</summary>
        [Fact]
        public void Pickups_ShouldRestoreHealthEnergyAndScore()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            game.ClearPropsForTest();
            game.Player.X = 240f;
            game.Player.Y = BeatConfig.LaneCenter;
            game.Player.Health = 20f;
            game.Player.Energy = 10f;
            game.AddPickupForTest(PickupKind.Health, 240f, BeatConfig.LaneCenter);
            game.Update(0.016f, new PlayerInput());
            Assert.True(game.Player.Health > 20f);
            game.AddPickupForTest(PickupKind.Energy, 240f, BeatConfig.LaneCenter);
            game.Update(0.016f, new PlayerInput());
            Assert.True(game.Player.Energy > 10f);
            int score = game.Score;
            game.AddPickupForTest(PickupKind.Score, 240f, BeatConfig.LaneCenter);
            game.Update(0.016f, new PlayerInput());
            Assert.True(game.Score > score);
        }

        /// <summary>Verifies player death consumes lives, respawns with invulnerability and eventually ends the run.</summary>
        [Fact]
        public void PlayerLives_ShouldRespawnThenGameOver()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            game.ClearPropsForTest();
            game.Player.X = 240f;
            game.Player.Y = BeatConfig.LaneCenter;
            game.Player.Lives = 2;
            game.ApplyPlayerHitForTest(9999, KnockbackType.Heavy, 200f, 0f, 1, false);
            for (int i = 0; i < 20 && !game.Player.AwaitingRespawn; i++)
            {
                game.Update(0.02f, new PlayerInput());
            }

            Assert.True(game.Player.AwaitingRespawn);
            Assert.Equal(1, game.Player.Lives);
            for (int i = 0; i < 120; i++)
            {
                game.Update(0.02f, new PlayerInput());
            }

            Assert.False(game.Player.AwaitingRespawn);
            Assert.True(game.Player.IsAlive);
            Assert.True(game.Player.InvulnerableTimer > 0f);
            game.ApplyPlayerHitForTest(9999, KnockbackType.Heavy, 200f, 0f, 1, false);
            game.Player.InvulnerableTimer = 0f;
            game.ApplyPlayerHitForTest(9999, KnockbackType.Heavy, 200f, 0f, 1, false);
            for (int i = 0; i < 160; i++)
            {
                game.Update(0.02f, new PlayerInput());
            }

            Assert.Equal(BeatScreen.GameOver, game.Screen);
            Assert.Equal(0, game.Player.Lives);
        }

        /// <summary>Verifies animation priority rules, loop wrapping and frame events.</summary>
        [Fact]
        public void AnimationController_ShouldRespectPrioritiesLoopAndEmitFrameEvents()
        {
            FighterAnimationSet clips = AnimationCatalog.PlayerSet;
            AnimationController controller = new AnimationController();
            Assert.True(controller.Play(clips.Get(AnimationId.Idle), true));
            Assert.True(controller.Play(clips.Get(AnimationId.Walk)));
            Assert.True(controller.Play(clips.Get(AnimationId.LightAttack1)));
            Assert.False(controller.Play(clips.Get(AnimationId.Walk)));
            Assert.False(controller.Play(clips.Get(AnimationId.Idle)));
            Assert.True(controller.Play(clips.Get(AnimationId.Hurt)));
            Assert.False(controller.Play(clips.Get(AnimationId.LightAttack1)));
            Assert.True(controller.Play(clips.Get(AnimationId.Death)));
            Assert.False(controller.Play(clips.Get(AnimationId.Hurt)));

            AnimationController attack = new AnimationController();
            AnimationClip light = clips.Get(AnimationId.LightAttack1);
            attack.Play(light, true);
            List<string> allEvents = new List<string>();
            int guard = 0;
            while (!attack.Finished && guard++ < 200)
            {
                attack.Update(0.01f);
                allEvents.AddRange(attack.DrainEvents());
            }

            Assert.True(attack.Finished);
            Assert.Contains("HitboxOn", allEvents);
            Assert.Contains("HitboxOff", allEvents);
            Assert.Equal(1, allEvents.Count(e => e == "HitboxOn"));
            Assert.Equal(1, allEvents.Count(e => e == "HitboxOff"));

            AnimationController loop = new AnimationController();
            loop.Play(clips.Get(AnimationId.Walk), true);
            List<string> footEvents = new List<string>();
            for (int i = 0; i < 120; i++)
            {
                loop.Update(0.02f);
                footEvents.AddRange(loop.DrainEvents());
            }

            Assert.True(footEvents.Count(e => e == "Footstep") >= 4);
            Assert.False(loop.Finished);
        }

        /// <summary>Verifies every required Ryan animation and combo attack is defined.</summary>
        [Fact]
        public void Catalog_ShouldDefineRequiredPlayerAnimationsAndAttacks()
        {
            AnimationId[] required =
            {
                AnimationId.Idle, AnimationId.Walk, AnimationId.Run, AnimationId.Jump, AnimationId.JumpAttack,
                AnimationId.LightAttack1, AnimationId.LightAttack2, AnimationId.LightAttack3, AnimationId.HeavyAttack,
                AnimationId.Uppercut, AnimationId.Dash, AnimationId.DashAttack, AnimationId.Hurt,
                AnimationId.Knockback, AnimationId.Fall, AnimationId.GetUp, AnimationId.Block, AnimationId.Death,
                AnimationId.Victory
            };
            foreach (AnimationId id in required)
            {
                Assert.True(AnimationCatalog.PlayerSet.Has(id));
                AnimationClip clip = AnimationCatalog.PlayerSet.Get(id);
                Assert.True(clip.FrameCount > 0);
                Assert.True(clip.Fps > 0f);
                Assert.False(string.IsNullOrWhiteSpace(clip.SheetResource));
            }

            foreach (AttackId id in new[]
                     {
                         AttackId.PlayerLight1, AttackId.PlayerLight2, AttackId.PlayerLight3, AttackId.PlayerHeavy,
                         AttackId.PlayerUppercut, AttackId.PlayerDashAttack, AttackId.PlayerJumpAttack
                     })
            {
                AttackDefinition attack = AttackCatalog.Get(id);
                Assert.True(attack.BaseDamage > 0);
                Assert.True(attack.HitboxWidth > 0f && attack.HitboxHeight > 0f);
                AnimationClip clip = AnimationCatalog.PlayerSet.Get(attack.Animation);
                Assert.True(attack.ActiveEndFrame < clip.FrameCount);
            }
        }

        /// <summary>Verifies camera deadzone, clamping, vertical follow limit and screen shake.</summary>
        [Fact]
        public void Camera_ShouldFollowWithDeadzoneClampVerticalLimitAndShake()
        {
            CameraController camera = new CameraController();
            camera.Reset(0f, 2000f);
            camera.Update(0.1f, 200f, BeatConfig.LaneCenter);
            Assert.Equal(0f, camera.X);
            for (int i = 0; i < 100; i++)
            {
                camera.Update(0.05f, 1400f, BeatConfig.LaneBottom);
            }

            Assert.True(camera.X > 0f);
            Assert.True(camera.X <= 2000f);
            Assert.True(camera.Y > 0f && camera.Y <= 12f);
            camera.Update(0.05f, 99999f, BeatConfig.LaneCenter);
            for (int i = 0; i < 200; i++)
            {
                camera.Update(0.05f, 99999f, BeatConfig.LaneCenter);
            }

            Assert.Equal(2000f, camera.X, 3);
            camera.Shake(10f, 0.2f);
            camera.Update(0.05f, 2000f, BeatConfig.LaneCenter);
            Assert.True(Math.Abs(camera.ShakeX) > 0f || Math.Abs(camera.ShakeY) > 0f);
            for (int i = 0; i < 20; i++)
            {
                camera.Update(0.05f, 2000f, BeatConfig.LaneCenter);
            }

            Assert.Equal(0f, camera.ShakeIntensity);
            Assert.Equal(0f, camera.ShakeX);
        }

        /// <summary>Verifies depth sorting draws lower (closer) entities after higher ones.</summary>
        [Fact]
        public void DepthSorter_ShouldSortAscendingByYThenLayerAndId()
        {
            List<DepthEntry> entries = new List<DepthEntry>
            {
                new DepthEntry { Id = 1, Y = 600f, Layer = 2 },
                new DepthEntry { Id = 2, Y = 500f, Layer = 2 },
                new DepthEntry { Id = 3, Y = 500f, Layer = 1 },
                new DepthEntry { Id = 4, Y = 500f, Layer = 1 }
            };
            DepthSorter.Sort(entries);
            Assert.Equal(3, entries[0].Id);
            Assert.Equal(4, entries[1].Id);
            Assert.Equal(2, entries[2].Id);
            Assert.Equal(1, entries[3].Id);
        }

        /// <summary>Verifies effects emit particles and floating text and decay over time.</summary>
        [Fact]
        public void Effects_ShouldEmitParticlesAndDecay()
        {
            EffectsSystem effects = new EffectsSystem(128);
            effects.EmitHitSpark(300f, BeatConfig.LaneCenter, 60f, 1, 2.2f, new Color(255, 200, 120, 255));
            effects.EmitDust(300f, BeatConfig.LaneCenter, 1f);
            effects.EmitDebris(300f, BeatConfig.LaneCenter, new Color(150, 100, 60, 255), 1f);
            effects.AddFloatingText(300f, BeatConfig.LaneCenter, 80f, "-12", new Color(255, 240, 200, 255));
            Assert.True(effects.ParticleCount > 0);
            Assert.Single(effects.FloatingTexts);
            for (int i = 0; i < 100; i++)
            {
                effects.Update(0.05f);
            }

            Assert.Equal(0, effects.ParticleCount);
            Assert.Empty(effects.FloatingTexts);
        }

        /// <summary>Verifies audio catalog and mixer volumes reflect settings.</summary>
        [Fact]
        public void Audio_ShouldRegisterClipsAndApplyMixerVolumes()
        {
            AudioLibrary library = BeatAudioCatalog.BuildLibrary();
            Assert.True(library.Count >= 26);
            Assert.True(library.TryGet("music_downtown", out AudioClip music));
            Assert.True(music.Loop);
            Assert.Equal(AudioBus.Music, music.Bus);
            string[] requiredSfx =
            {
                "sfx_hit_light", "sfx_hit_heavy", "sfx_hit_enemy", "sfx_hit_prop", "sfx_player_hurt",
                "sfx_fall", "sfx_getup", "sfx_dash", "sfx_jump", "sfx_death", "sfx_pickup", "sfx_prop_break",
                "sfx_combat_start", "sfx_boss_defeat"
            };
            foreach (string id in requiredSfx)
            {
                Assert.True(library.TryGet(id, out _), "Missing SFX clip " + id);
            }

            BeatSettings settings = new BeatSettings();
            settings.SetVolume(0, 0.5f);
            settings.SetVolume(1, 0.4f);
            settings.SetVolume(2, 0.6f);
            using BeatAudio audio = new BeatAudio(null, false);
            audio.ApplySettings(settings);
            Assert.Equal(0.5f, audio.Mixer.GetEffectiveVolume(AudioBus.Master), 3);
            Assert.Equal(0.2f, audio.Mixer.GetEffectiveVolume(AudioBus.Music), 3);
            Assert.Equal(0.3f, audio.Mixer.GetEffectiveVolume(AudioBus.Effects), 3);
        }

        /// <summary>Verifies every referenced sprite, background and audio file exists in the embedded asset pack.</summary>
        [Fact]
        public void Assets_ShouldContainAllReferencedResourcesInEmbeddedPack()
        {
            using Stream archiveStream = typeof(BeatGame).Assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            Assert.NotNull(archiveStream);
            using ZipArchive archive = new ZipArchive(archiveStream, ZipArchiveMode.Read);
            HashSet<string> names = new HashSet<string>(archive.Entries.Select(e => e.Name), StringComparer.OrdinalIgnoreCase);
            foreach (AnimationClip clip in AnimationCatalog.PlayerSet.All)
            {
                Assert.Contains(clip.SheetResource, names);
            }

            foreach (EnemyKind kind in Enum.GetValues(typeof(EnemyKind)))
            {
                foreach (AnimationClip clip in AnimationCatalog.EnemySet(kind).All)
                {
                    Assert.Contains(clip.SheetResource, names);
                }
            }

            foreach (LevelDef level in LevelCatalog.All)
            {
                Assert.Contains(level.BackgroundResource, names);
            }

            Assert.Contains("bg_title.bmp", names);
            Assert.Contains("app.bmp", names);
            Assert.Contains("prop_crate.bmp", names);
            Assert.Contains("prop_barrel.bmp", names);
            Assert.Contains("prop_trashcan.bmp", names);
            Assert.Contains("prop_cone.bmp", names);
            Assert.Contains("pickup_health.bmp", names);
            Assert.Contains("pickup_energy.bmp", names);
            Assert.Contains("pickup_score.bmp", names);
            foreach (AudioClip clip in BeatAudioCatalog.BuildLibrary().Clips)
            {
                Assert.Contains(clip.Resource, names);
            }
        }

        /// <summary>Verifies every screen and combat effect path renders without throwing.</summary>
        [Fact]
        public void Rendering_ShouldDrawAllScreensWorldEntitiesAndDebugWithoutThrowing()
        {
            BeatDirector director = new BeatDirector();
            BeatGame game = director.Game;
            UiBatch ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.TitleMenu.Select(0);
            game.MenuActivate();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.AdvanceStory();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.CharacterMenu.Select(1);
            game.MenuActivate();
            ui = new UiBatch();
            director.RenderForTest(ui);
            game.OpenOptions(BeatScreen.Title);
            ui = new UiBatch();
            director.RenderForTest(ui);
            ui = new UiBatch();
            director.RenderForTest(ui);

            game.StartNewRun();
            game.ClearPropsForTest();
            game.Player.X = 300f;
            game.Player.Y = BeatConfig.LaneCenter;
            Enemy enemy = game.AddTestEnemy(EnemyKind.Bruiser, 380f, BeatConfig.LaneCenter);
            enemy.Health = 40f;
            game.Player.InvulnerableTimer = 999f;
            game.DebugEnabled = true;
            game.Update(0.016f, new PlayerInput { LightPressed = true });
            for (int i = 0; i < 12; i++)
            {
                game.Update(0.02f, new PlayerInput());
            }

            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);

            game.LoadLevelForTest(LevelCatalog.All.Count - 1);
            int bossArena = game.CurrentLevel.Arenas.Count - 1;
            game.StartArenaForTest(bossArena);
            for (int i = 0; i < 30; i++)
            {
                game.Update(0.02f, new PlayerInput());
            }

            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);

            game.Pause();
            ui = new UiBatch();
            director.RenderForTest(ui);
            game.SetScreenForTest(BeatScreen.LevelComplete);
            ui = new UiBatch();
            director.RenderForTest(ui);
            game.SetScreenForTest(BeatScreen.GameOver);
            ui = new UiBatch();
            director.RenderForTest(ui);
            game.SetScreenForTest(BeatScreen.Victory);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
        }

        /// <summary>Verifies debug mode defaults off and toggles.</summary>
        [Fact]
        public void Debug_ShouldDefaultOffAndToggle()
        {
            BeatGame game = new BeatGame();
            Assert.False(game.DebugEnabled);
            game.ToggleDebug();
            Assert.True(game.DebugEnabled);
            game.ToggleDebug();
            Assert.False(game.DebugEnabled);
        }

        /// <summary>Verifies score and best combo persist through level transition but reset on new run.</summary>
        [Fact]
        public void RunStats_ShouldPersistAcrossZonesAndResetOnNewRun()
        {
            BeatGame game = NewPlayingGame();
            game.ClearEnemiesForTest();
            game.ClearPropsForTest();
            game.Player.X = 300f;
            game.Player.Y = BeatConfig.LaneCenter;
            Enemy enemy = game.AddTestEnemy(EnemyKind.StreetThug, 356f, BeatConfig.LaneCenter);
            enemy.MaxHealth = 24f;
            enemy.Health = 24f;
            enemy.Speed = 0f;
            game.Update(0.016f, new PlayerInput { LightPressed = true });
            int guard = 0;
            while (enemy.IsAlive && guard++ < 120)
            {
                if (game.Player.State == FighterState.Neutral)
                {
                    game.Update(0.016f, new PlayerInput { LightPressed = true });
                }
                else
                {
                    game.Update(0.02f, new PlayerInput());
                }
            }

            Assert.False(enemy.IsAlive);
            Assert.True(game.Score > 0);
            Assert.True(game.BestCombo >= 1);
            game.StartNewRun();
            Assert.Equal(0, game.Score);
            Assert.Equal(0, game.BestCombo);
            Assert.Equal(0, game.DefeatedEnemies);
            Assert.Equal(0f, game.RunTime);
        }

        /// <summary>
        /// News the playing game
        /// </summary>
        /// <returns>The game</returns>
        private static BeatGame NewPlayingGame()
        {
            BeatGame game = new BeatGame();
            game.StartNewRun();
            game.Player.InvulnerableTimer = 0f;
            return game;
        }

        /// <summary>
        /// Anies the alive using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <returns>The bool</returns>
        private static bool AnyAlive(BeatGame game)
        {
            for (int i = 0; i < game.Enemies.Count; i++)
            {
                if (game.Enemies[i].IsAlive)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
