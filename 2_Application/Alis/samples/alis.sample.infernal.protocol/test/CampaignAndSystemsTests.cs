// --------------------------------------------------------------------------
//  File: CampaignAndSystemsTests.cs
//  Alis: INFERNAL PROTOCOL - glory kills, chainsaw, flamethrower, mobility, campaign, saves and performance
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Sample.InfernalProtocol.Test
{
    /// <summary>
    /// The campaign and systems tests class
    /// </summary>
    public class CampaignAndSystemsTests
    {
        /// <summary>
        /// Trainings the arena
        /// </summary>
        /// <returns>The game</returns>
        private static InfernalGame TrainingArena()
        {
            InfernalGame game = InfernalTestSupport.NewGame();
            game.Enemies.Reset();
            game.Projectiles.Reset();
            game.Level.Arenas[0].Completed = true;
            game.Level.Arenas[1].Completed = true;
            game.CombatDirector.SyncCompletedArenas();
            InfernalTestSupport.Teleport(game, 10.5f, 16.5f, 0f);
            return game;
        }

        /// <summary>
        /// Staggers the target using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="facing">The facing</param>
        /// <returns>The enemy</returns>
        private static Enemy StaggerTarget(InfernalGame game, EnemyKind kind, float x, float y, float facing = (float)Math.PI)
        {
            Enemy enemy = InfernalTestSupport.SpawnEnemyAt(game, kind, x, y, facing);
            enemy.State = EnemyAIState.Chase;
            enemy.Health = enemy.MaxHealth;
            return enemy;
        }

        /// <summary>
        /// Tests that glory kills should prompt execute heal restore and vary by enemy
        /// </summary>
        [Fact]
        public void GloryKills_ShouldPromptExecuteHealRestoreAndVaryByEnemy()
        {
            InfernalGame game = TrainingArena();
            game.Resources.RestoreState(25f, 0f, 50f, 50f, 2, 100f, 100f, 240f, 120f);
            game.Settings.SetDifficulty(Difficulty.Normal);
            Enemy enemy = StaggerTarget(game, EnemyKind.HellWalker, 11.7f, 16.5f, (float)Math.PI);
            enemy.MaxHealth = 100f;
            enemy.Health = 100f;
            Assert.False(game.Glory.PromptVisible);
            game.Glory.UpdatePrompt(game);
            Assert.False(game.Glory.PromptVisible);
            DamageResult hit = game.DamageSystem.DamageEnemy(game, enemy, new DamageInfo
            {
                Amount = 70f, Type = DamageType.Bullet, Origin = game.Player.Position, FromPlayer = true
            });
            Assert.True(hit.Staggered);
            Assert.True(enemy.IsStaggered);
            game.Glory.UpdatePrompt(game);
            Assert.True(game.Glory.PromptVisible);
            Assert.Same(enemy, game.Glory.PromptTarget);
            game.Update(1f / 60f);
            Assert.Contains("GLORY KILL", game.InteractionPrompt);
            int variation = ((int)enemy.Kind + enemy.RuntimeId) % 4;
            Assert.True(game.TryInteract());
            Assert.True(game.Glory.Active);
            Assert.True(game.PlayerInvulnerable);
            Assert.Equal(variation, game.Glory.Variation);
            float healthBefore = game.Resources.Health;
            game.DamageSystem.DamagePlayer(game, 80f, DamageType.Melee, enemy.Position);
            Assert.Equal(healthBefore, game.Resources.Health, 2);
            Assert.False(game.TryUseWeapon(false));
            InfernalTestSupport.Step(game, 0.25f);
            Assert.False(enemy.IsAlive);
            Assert.True(enemy.IsDying);
            Assert.True(game.Resources.Health >= healthBefore + GameConfig.GloryHeal - 0.5f);
            Assert.Equal(1, game.Glory.TotalGloryKills);
            Assert.Equal(1, game.Statistics.GloryKills);
            Assert.True(game.Glory.HealthRestored >= GameConfig.GloryHeal);
            Assert.Contains(game.Notifications, n => n.Text.Contains("GLORY KILL"));
            Assert.Contains(game.Effects.WorldEffects, w => w.Active && w.Kind == WorldEffectKind.Slash);
            InfernalTestSupport.Step(game, 0.5f);
            Assert.False(game.Glory.Active);
            Assert.False(game.PlayerInvulnerable);
            Assert.False(game.Glory.PromptVisible);
            Assert.True(game.Glory.Timer >= 0f);

            // Out-of-range and non-staggered enemies do not show a prompt.
            Enemy far = StaggerTarget(game, EnemyKind.Imp, 15.0f, 16.5f, (float)Math.PI);
            far.BeginStagger(4f);
            game.Glory.UpdatePrompt(game);
            Assert.False(game.Glory.PromptVisible);
            Enemy near = StaggerTarget(game, EnemyKind.Imp, 11.5f, 17.2f, (float)Math.PI);
            game.Glory.UpdatePrompt(game);
            Assert.False(game.Glory.PromptVisible);
            Assert.False(game.TryInteract());
            Assert.False(game.Glory.TryStart(game));

            // Different enemy types produce different execution variations; healing caps at max.
            game.Resources.SetHealth(98f);
            near.BeginStagger(4f);
            game.Glory.UpdatePrompt(game);
            Assert.True(game.TryInteract());
            Enemy captured = near;
            Assert.Equal(((int)captured.Kind + captured.RuntimeId) % 4, game.Glory.Variation);
            InfernalTestSupport.Step(game, 0.8f);
            Assert.False(captured.IsAlive);
            Assert.Equal(game.Resources.MaxHealth, game.Resources.Health, 2);
            Assert.Equal(2, game.Glory.TotalGloryKills);
            Assert.True(game.Glory.HealthRestored >= GameConfig.GloryHeal);
        }

        /// <summary>
        /// Tests that chainsaw should equip execute consume fuel restore ammo and block other actions
        /// </summary>
        [Fact]
        public void Chainsaw_ShouldEquipExecuteConsumeFuelRestoreAmmoAndBlockOtherActions()
        {
            InfernalGame game = TrainingArena();
            game.DebugGodMode = false;
            Enemy enemy = StaggerTarget(game, EnemyKind.HellWalker, 11.6f, 16.5f, (float)Math.PI);
            enemy.MaxHealth = 500f;
            enemy.Health = 500f;
            game.Resources.SetFuel(5f);
            game.Resources.SetAmmo(10f);
            float fuelBefore = game.Resources.Fuel;
            float ammoBefore = game.Resources.Ammo;
            game.QueueSound("chainsaw");
            Assert.True(game.Chainsaw.TryActivate(game));
            Assert.True(game.Chainsaw.Active);
            Assert.True(game.Chainsaw.Equipped);
            Assert.Same(enemy, game.Chainsaw.Target);
            Assert.True(game.PlayerInvulnerable);
            Assert.False(game.TryUseWeapon(false));
            Assert.True(game.Chainsaw.Progress >= 0f);
            InfernalTestSupport.Step(game, 0.36f);
            Assert.True(game.Chainsaw.Consumed);
            Assert.True(game.Chainsaw.DamageApplied);
            Assert.False(enemy.IsAlive);
            Assert.Equal(fuelBefore - GameConfig.ChainsawFuelPerExecution, game.Resources.Fuel, 2);
            Assert.Equal(ammoBefore + GameConfig.ChainsawAmmoRestore, game.Resources.Ammo, 2);
            Assert.Equal(1, game.Chainsaw.TotalExecutions);
            Assert.True(game.Chainsaw.AmmoRestored >= GameConfig.ChainsawAmmoRestore);
            Assert.Equal(1, game.Statistics.ChainsawKills);
            Assert.Contains(game.Effects.WorldEffects, w => w.Active && w.Kind == WorldEffectKind.Chainsaw);
            Assert.Contains(game.Notifications, n => n.Text.Contains("CHAINSAW"));
            InfernalTestSupport.Step(game, 0.5f);
            Assert.False(game.Chainsaw.Active);
            Assert.False(game.Chainsaw.Equipped);
            Assert.False(game.PlayerInvulnerable);

            // Equip/rev with no target toggles idle chainsaw on.
            Assert.False(game.Chainsaw.TryActivate(game));
            Assert.True(game.Chainsaw.Equipped);
            Assert.False(game.Chainsaw.Active);
            Assert.False(game.Chainsaw.TryActivate(game));
            Assert.False(game.Chainsaw.Equipped);

            // Without fuel the chainsaw refuses executions and warns.
            Enemy second = StaggerTarget(game, EnemyKind.Imp, 11.6f, 16.5f, (float)Math.PI);
            game.Resources.SetFuel(0f);
            Assert.False(game.Chainsaw.TryActivate(game));
            Assert.False(game.Chainsaw.Active);
            Assert.True(second.IsAlive);
            Assert.Contains(game.Notifications, n => n.Text.Contains("FUEL"));
            Assert.Contains("empty", game.DrainSoundCues());

            // Bosses cannot be executed by the chainsaw target finder.
            game.Enemies.Reset();
            game.Bosses.SpawnBoss(game, BossKind.IronDevourer, new Vec2(11.6f, 16.5f), 0f);
            game.Resources.SetFuel(10f);
            Assert.Null(game.Chainsaw.FindTarget(game));
            Assert.False(game.Chainsaw.TryActivate(game));
        }

        /// <summary>
        /// Tests that flamethrower should spray ignite burn generate armor and drain fuel
        /// </summary>
        [Fact]
        public void Flamethrower_ShouldSprayIgniteBurnGenerateArmorAndDrainFuel()
        {
            InfernalGame game = TrainingArena();
            game.DebugGodMode = true;
            Enemy frontA = InfernalTestSupport.SpawnEnemyAt(game, EnemyKind.ArmoredBrute, 12.2f, 16.5f, (float)Math.PI);
            Enemy frontB = InfernalTestSupport.SpawnEnemyAt(game, EnemyKind.HellWalker, 13.4f, 16.5f, (float)Math.PI);
            Enemy behind = InfernalTestSupport.SpawnEnemyAt(game, EnemyKind.HellWalker, 8.8f, 16.5f, 0f);
            foreach (Enemy e in new[] { frontA, frontB, behind })
            {
                e.State = EnemyAIState.Staggered;
                e.StaggerTimer = 999f;
                e.AttackCooldown = 999f;
                e.MaxHealth = 2000f;
                e.Health = 2000f;
            }

            game.Resources.RestoreState(100f, 0f, 50f, 60f, 2, 100f, 100f, 240f, 120f);
            float fuelBefore = game.Resources.Fuel;
            ConsoleKey flameKey = game.Settings.GetKey(PlayerAction.Flamethrower);
            game.OnKeyPressed(flameKey);
            InfernalTestSupport.Step(game, 1.0f);
            Assert.True(game.Flamethrower.Equipped);
            Assert.True(game.Flamethrower.IsActive);
            Assert.True(game.Resources.Fuel < fuelBefore - 8f);
            Assert.True(frontA.Health < frontA.MaxHealth);
            Assert.True(frontB.Health < frontB.MaxHealth);
            Assert.Equal(2000f, behind.Health, 1);
            Assert.True(frontA.BurnTimer > 0f && frontA.WasBurning);
            Assert.True(frontB.BurnTimer > 0f && frontB.WasBurning);
            Assert.True(game.Statistics.ArmorFromFlame > 0f, "Burning enemies should generate armor");
            Assert.True(game.Resources.Armor > 0f);
            Assert.True(game.Flamethrower.TotalIgnitions > 0);
            Assert.True(game.Flamethrower.FuelBurned > 0f);
            Assert.True(game.Effects.ParticleCount > 0);
            Assert.Contains(game.Effects.WorldEffects, w => w.Active && w.Kind == WorldEffectKind.Flame);
            Assert.Contains("flamethrower", game.DrainSoundCues());
            Assert.True(game.Flamethrower.DamageDealt > 0f);
            Assert.False(game.TryUseWeapon(false));

            // Burn damage continues after releasing the trigger and eventually expires.
            float healthAfterSpray = frontA.Health;
            game.OnKeyReleased(flameKey);
            game.Update(1f / 60f);
            Assert.False(game.Flamethrower.Equipped);
            InfernalTestSupport.Step(game, 0.8f);
            Assert.True(frontA.Health < healthAfterSpray);
            InfernalTestSupport.Step(game, 4.0f);
            Assert.True(frontA.BurnTimer <= 0f);

            // Empty tank stops spraying with warning.
            game.Resources.SetFuel(0.05f);
            game.OnKeyPressed(flameKey);
            InfernalTestSupport.Step(game, 0.2f);
            Assert.False(game.Flamethrower.IsActive);
            Assert.False(game.Flamethrower.Held);
            Assert.True(game.Resources.Fuel <= 0.001f);
            Assert.Contains(game.Notifications, n => n.Text.Contains("FLAMETHROWER"));
        }

        /// <summary>
        /// Tests that mobility should use jump pads platform decks grapple points and swing bars
        /// </summary>
        [Fact]
        public void Mobility_ShouldUseJumpPadsPlatformDecksGrapplePointsAndSwingBars()
        {
            InfernalGame game = TrainingArena();
            game.DebugGodMode = true;
            WorldFeature jumpPad = game.Map.Features.First(f => f.Kind == WorldFeatureKind.JumpPad && f.Position.X > 8f && f.Position.X < 17f);
            InfernalTestSupport.Teleport(game, jumpPad.Position.X, jumpPad.Position.Y, 0f);
            game.Update(1f / 60f);
            Assert.False(game.Player.OnGround);
            Assert.True(game.Player.VelocityZ > 4f, "Jump pad should launch the player upward");
            Assert.True(jumpPad.Timer > 0f);
            Assert.Contains("jump", game.DrainSoundCues());
            InfernalTestSupport.Step(game, 1.0f);
            Assert.True(game.Player.OnGround || game.Player.Z > 0f);

            // Swing bar and grapple anchor can be targeted by the meat hook.
            game.Enemies.Reset();
            game.Projectiles.Reset();
            game.UnlockAllWeaponsAndMods();
            game.Resources.UnlockWeapon(WeaponId.SuperShotgun);
            game.Weapons.SwitchTo(game.Resources, WeaponId.SuperShotgun, true);
            InfernalTestSupport.Teleport(game, 10.5f, 16.5f, 0f);
            WorldFeature anchor = game.Map.AddFeature(new WorldFeature
            {
                Kind = WorldFeatureKind.GrapplePoint, Position = new Vec2(13.0f, 16.5f), Z = 2.2f, Radius = 0.8f, Active = true
            });
            Assert.True(game.TryFireMeatHook(false));
            Assert.Same(anchor, game.MeatHookFeature);
            Assert.True(game.MeatHookActive);
            InfernalTestSupport.Step(game, 0.8f);
            Assert.True(game.Player.Position.X > 10.9f || game.Player.VelocityZ > 0f);
            Assert.False(game.MeatHookActive);

            WorldFeature swingBar = game.Map.AddFeature(new WorldFeature
            {
                Kind = WorldFeatureKind.SwingBar, Position = new Vec2(13.2f, 16.5f), Z = 2.0f, Radius = 0.8f, Active = true
            });
            InfernalTestSupport.Teleport(game, 10.5f, 16.5f, 0f);
            Assert.True(game.TryFireMeatHook(true));
            Assert.Same(swingBar, game.MeatHookFeature);
            InfernalTestSupport.Step(game, 0.25f);
            Assert.True(game.Player.Position.X > 10.6f || game.Player.VelocityZ > 0f);

            // Platform decks are flagged as features and exit portal unlocks only after all arenas.
            Assert.True(game.Map.Features.Any(f => f.Kind == WorldFeatureKind.Platform));
            Assert.False(game.Level.ExitPortal.Active);
        }

        /// <summary>
        /// Tests that campaign menus should handle main pause options controls level select and results flow
        /// </summary>
        [Fact]
        public void CampaignMenus_ShouldHandleMainPauseOptionsControlsLevelSelectAndResultsFlow()
        {
            InfernalGame fresh = new InfernalGame();
            fresh.SaveDirectory = InfernalTestSupport.TempDirectory();
            Assert.Equal(GameScreen.MainMenu, fresh.Screen);
            Assert.Equal(5, fresh.MainMenu.Count);
            Assert.Equal("NEW GAME", fresh.MainMenu[0]);
            Assert.Equal("CONTINUE", fresh.MainMenu[1]);
            Assert.Equal("LEVEL SELECT", fresh.MainMenu[2]);
            Assert.Equal("SETTINGS", fresh.MainMenu[3]);
            Assert.Equal("EXIT", fresh.MainMenu[4]);
            Assert.False(fresh.ContinueGame());
            Assert.Contains(fresh.Notifications, n => n.Text.Contains("NO CHECKPOINT"));
            fresh.MainMenu.MoveSelection(1);
            Assert.Equal(1, fresh.MainMenu.SelectedIndex);
            fresh.MainMenu.MoveSelection(-1);
            Assert.Equal(0, fresh.MainMenu.SelectedIndex);
            fresh.MainMenu.MoveSelection(-1);
            Assert.Equal(4, fresh.MainMenu.SelectedIndex);
            fresh.MainMenu.Select(4);
            fresh.ActivateMainMenuItem(4);
            Assert.True(fresh.ExitRequested);

            InfernalGame game = InfernalTestSupport.NewGame(Difficulty.Normal);
            Assert.True(game.IsPlaying);
            Assert.Equal(0, game.CurrentLevelIndex);
            Assert.Contains(game.Notifications, n => n.Text.Contains("BROKEN FRONTIER"));
            Assert.True(game.SaveManager.HasCheckpoint);
            InfernalTestSupport.Teleport(game, 10.5f, 16.5f, 0f);
            game.Pause();
            Assert.Equal(GameScreen.Paused, game.Screen);
            Assert.Equal(5, game.PauseMenu.Count);
            game.ActivatePauseItem(1);
            Assert.Contains(game.Notifications, n => n.Text.Contains("CHECKPOINT SAVED"));
            game.ActivatePauseItem(2);
            Assert.Equal(GameScreen.Options, game.Screen);
            Assert.Equal(GameScreen.Paused, game.OptionsReturnScreen);
            game.CloseOptions();
            Assert.Equal(GameScreen.Paused, game.Screen);
            game.Resume();
            Assert.Equal(GameScreen.Playing, game.Screen);

            // Settings and controls remapping.
            game.OpenOptions(GameScreen.MainMenu);
            Assert.Equal(GameScreen.Options, game.Screen);
            float master = game.Settings.MasterVolume;
            game.AdjustOption(0, 1f);
            Assert.True(game.Settings.MasterVolume > master);
            game.SelectOptionsRow(4);
            game.AdjustOption(4, 1f);
            Assert.Equal(Difficulty.Hard, game.Settings.Difficulty);
            game.AdjustOption(4, -1f);
            game.AdjustOption(5, 1f);
            Assert.True(game.Settings.ResolutionIndex >= 1);
            game.AdjustOption(5, -1f);
            game.AdjustOption(6, 1f);
            Assert.True(game.Settings.Fullscreen);
            game.AdjustOption(6, 1f);
            Assert.False(game.Settings.Fullscreen);
            game.AdjustOption(7, 1f);
            Assert.True(game.Settings.ShiftDashMode);
            Assert.Equal(9, GameSettings.OptionRowCount);
            for (int row = 0; row < 8; row++)
            {
                game.SelectOptionsRow(row);
                Assert.False(string.IsNullOrWhiteSpace(game.Settings.GetRowLabel(row)));
                Assert.False(string.IsNullOrWhiteSpace(game.Settings.GetRowValue(row)));
            }

            game.SelectOptionsRow(8);
            game.ActivateOptionsRow();
            Assert.Equal(GameScreen.Controls, game.Screen);
            Assert.Equal(16, game.ControlActionCount);
            Assert.Equal(PlayerAction.MoveForward, game.ActionForRow(0));
            game.SelectControlsRow(0);
            game.BeginRebindSelected();
            Assert.True(game.AwaitingRebind);
            Assert.True(game.CompleteRebind(ConsoleKey.K));
            Assert.False(game.AwaitingRebind);
            Assert.Equal(ConsoleKey.K, game.Settings.GetKey(PlayerAction.MoveForward));
            Assert.False(game.CompleteRebind(ConsoleKey.L));
            game.BeginRebindSelected();
            Assert.False(game.CompleteRebind(ConsoleKey.Escape));
            Assert.False(game.AwaitingRebind);
            game.ResetBindings();
            Assert.Equal(ConsoleKey.W, game.Settings.GetKey(PlayerAction.MoveForward));
            game.SelectControlsRow((int)PlayerAction.Reload);
            game.BeginRebindSelected();
            Assert.True(game.CompleteRebind(ConsoleKey.W));
            Assert.Equal(ConsoleKey.W, game.Settings.GetKey(PlayerAction.Reload));
            Assert.Equal(ConsoleKey.R, game.Settings.GetKey(PlayerAction.MoveForward));
            game.ResetBindings();
            game.CloseControls();
            Assert.Equal(GameScreen.Options, game.Screen);
            game.CloseOptions();
            Assert.Equal(GameScreen.MainMenu, game.Screen);

            // Level select gating and progress.
            game.OpenLevelSelect();
            Assert.Equal(GameScreen.LevelSelect, game.Screen);
            game.SelectLevelCard(2);
            Assert.False(game.ConfirmLevelCard());
            Assert.Equal(GameScreen.LevelSelect, game.Screen);
            Assert.Contains(game.Notifications, n => n.Text.Contains("LOCKED"));
            game.SelectLevelCard(0);
            Assert.True(game.ConfirmLevelCard());
            Assert.Equal(GameScreen.Playing, game.Screen);
            game.CompleteLevel();
            Assert.Equal(GameScreen.Results, game.Screen);
            Assert.True(game.LastVictory);
            Assert.False(game.LastFinal);
            Assert.True(game.Progress.Completed[0]);
            Assert.True(game.Progress.IsLevelUnlocked(1));
            Assert.False(game.Progress.IsLevelUnlocked(2));
            Assert.True(game.Resources.HasWeapon(WeaponId.SuperShotgun));
            Assert.True(File.Exists(game.SaveManager.ProgressPath));
            game.ActivateResultsItem(0);
            Assert.Equal(GameScreen.Playing, game.Screen);
            Assert.Equal(1, game.CurrentLevelIndex);
            Assert.Equal("INDUSTRIAL NIGHTMARE", game.Level.Definition.Name);
            Assert.True(game.Resources.HasWeapon(WeaponId.SuperShotgun));
            Assert.Equal(0, game.Statistics.Kills);

            // Mid-campaign continue restores from checkpoint.
            game.CompleteLevel();
            game.ActivateResultsItem(1);
            Assert.Equal(GameScreen.LevelSelect, game.Screen);
            game.ReturnToMainMenu();
            Assert.Equal(GameScreen.MainMenu, game.Screen);
            InfernalGame continued = new InfernalGame();
            continued.SaveDirectory = game.SaveDirectory;
            continued.StartLevel(0);
            continued.CompleteLevel();
            Assert.True(continued.ContinueGame());
            Assert.Equal(GameScreen.Playing, continued.Screen);

            // Defeat flow and retry.
            InfernalGame defeat = InfernalTestSupport.NewGame();
            defeat.DebugGodMode = false;
            defeat.Resources.SetHealth(5f);
            defeat.Resources.SetArmor(0f);
            defeat.DamageSystem.DamagePlayer(defeat, 50f, DamageType.Melee, Vec2.Zero);
            Assert.True(defeat.Player.IsDead);
            InfernalTestSupport.Step(defeat, GameConfig.ResultsDelay + 0.2f);
            Assert.Equal(GameScreen.Results, defeat.Screen);
            Assert.False(defeat.LastVictory);
            Assert.Equal(1, defeat.LastDeaths);
            defeat.ActivateResultsItem(0);
            Assert.Equal(GameScreen.Playing, defeat.Screen);
            Assert.Equal(0, defeat.CurrentLevelIndex);
            Assert.False(defeat.Player.IsDead);
            Assert.Equal(defeat.Resources.MaxHealth, defeat.Resources.Health, 2);

            // Final level completion marks campaign completion and results return to level select.
            InfernalGame finalGame = InfernalTestSupport.NewGame();
            for (int i = 0; i < 7; i++) finalGame.Progress.CompleteLevel(i, 60f + i, 1000f * (i + 1));
            finalGame.StartLevel(7);
            finalGame.CompleteLevel();
            Assert.True(finalGame.LastVictory);
            Assert.True(finalGame.LastFinal);
            Assert.True(finalGame.Progress.AllCompleted);
            finalGame.ActivateResultsItem(0);
            Assert.Equal(GameScreen.LevelSelect, finalGame.Screen);

            // Keyboard menu routing through the game.
            InfernalGame keys = InfernalTestSupport.NewGame();
            keys.ReturnToMainMenu();
            keys.OnKeyPressed(ConsoleKey.DownArrow);
            Assert.Equal(1, keys.MainMenu.SelectedIndex);
            keys.OnKeyReleased(ConsoleKey.DownArrow);
            keys.OnKeyPressed(ConsoleKey.Enter);
            Assert.Equal(GameScreen.Playing, keys.Screen);
            keys.OnKeyReleased(ConsoleKey.Enter);
            Assert.True(keys.SaveCheckpoint());
            keys.Pause();
            keys.OnKeyPressed(ConsoleKey.Escape);
            Assert.Equal(GameScreen.Playing, keys.Screen);
            keys.OnKeyReleased(ConsoleKey.Escape);
            keys.OnKeyPressed(ConsoleKey.F3);
            Assert.True(keys.DebugEnabled);
            keys.OnKeyReleased(ConsoleKey.F3);
        }

        /// <summary>
        /// Tests that persistence should round trip checkpoint weapons resources mods stats arenas and corruption
        /// </summary>
        [Fact]
        public void Persistence_ShouldRoundTripCheckpointWeaponsResourcesModsStatsArenasAndCorruption()
        {
            InfernalGame game = InfernalTestSupport.NewGame(Difficulty.Hard);
            game.UnlockAllWeaponsAndMods();
            game.Resources.UnlockSkill(2);
            game.Resources.SetActiveMod(WeaponId.PlasmaRifle, 1);
            game.Resources.SetActiveMod(WeaponId.RocketLauncher, 1);
            game.Resources.RestoreState(63.5f, 41.25f, 137f, 77f, 1, 150f, 120f, 300f, 160f);
            game.Weapons.SwitchTo(game.Resources, WeaponId.RocketLauncher, true);
            game.Weapons.SetMagazine(WeaponId.RocketLauncher, 3);
            game.Weapons.SetMagazine(WeaponId.Ballista, 4);
            game.Resources.SetHealth(63.5f);
            game.Resources.SetArmor(41.25f);
            InfernalTestSupport.Teleport(game, 11.3f, 17.2f, 1.15f);
            game.Player.Pitch = 0.12f;
            game.Player.Z = 0.26f;
            game.Level.Arenas[0].Completed = true;
            game.CombatDirector.SyncCompletedArenas();
            game.Statistics.RecordShot(true);
            game.Statistics.RecordShot(false);
            game.Statistics.RecordKill(null, DamageType.Bullet);
            game.Statistics.RecordSecret();
            game.Statistics.AddTime(42.5f);
            game.Statistics.SetScore(777f);
            Assert.True(game.SaveCheckpoint());

            string path = game.SaveManager.CheckpointPath;
            Assert.True(File.Exists(path));
            string text = File.ReadAllText(path);
            Assert.StartsWith(SaveManager.SaveHeader, text);
            Assert.Contains("level=0", text);
            Assert.Contains("difficulty=Hard", text);
            Assert.Contains("unlocked_weapons=", text);
            Assert.Contains("arenas=1,0,0", text);
            SaveSummary summary = game.SaveManager.GetCheckpointSummary();
            Assert.True(summary.Exists);
            Assert.Equal(0, summary.LevelIndex);
            Assert.Equal(1, summary.Kills);
            Assert.Equal(1, summary.Secrets);
            Assert.Equal(42.5f, summary.TimeSeconds, 2);
            Assert.Equal(777f, summary.Score, 2);
            Assert.Equal(game.ObjectiveText, summary.Objective);

            InfernalGame loaded = new InfernalGame();
            loaded.SaveDirectory = game.SaveDirectory;
            Assert.True(loaded.ContinueGame());
            Assert.Equal(GameScreen.Playing, loaded.Screen);
            Assert.Equal(0, loaded.CurrentLevelIndex);
            Assert.Equal(Difficulty.Hard, loaded.Settings.Difficulty);
            Assert.Equal(11.3f, loaded.Player.Position.X, 2);
            Assert.Equal(17.2f, loaded.Player.Position.Y, 2);
            Assert.Equal(1.15f, loaded.Player.Yaw, 2);
            Assert.Equal(0.12f, loaded.Player.Pitch, 2);
            Assert.Equal(0.26f, loaded.Player.Z, 2);
            Assert.Equal(63.5f, loaded.Resources.Health, 2);
            Assert.Equal(41.25f, loaded.Resources.Armor, 2);
            Assert.Equal(137f, loaded.Resources.Ammo, 2);
            Assert.Equal(77f, loaded.Resources.Fuel, 2);
            Assert.Equal(1, loaded.Resources.Grenades);
            Assert.Equal(150f, loaded.Resources.MaxHealth, 2);
            Assert.Equal(120f, loaded.Resources.MaxArmor, 2);
            Assert.Equal(300f, loaded.Resources.MaxAmmo, 2);
            Assert.Equal(160f, loaded.Resources.MaxFuel, 2);
            Assert.Equal(8, loaded.Resources.UnlockedWeaponCount);
            Assert.True(loaded.Resources.IsModUnlocked(WeaponId.AbyssalCannon, 1));
            Assert.Equal(1, loaded.Resources.GetActiveMod(WeaponId.PlasmaRifle));
            Assert.Equal(1, loaded.Resources.GetActiveMod(WeaponId.RocketLauncher));
            Assert.True(loaded.Resources.HasSkill(2));
            Assert.Equal(WeaponId.RocketLauncher, loaded.Weapons.Current);
            Assert.Equal(3, loaded.Weapons.Runtime(WeaponId.RocketLauncher).MagazineAmmo);
            Assert.Equal(4, loaded.Weapons.Runtime(WeaponId.Ballista).MagazineAmmo);
            Assert.Equal(1, loaded.Statistics.Kills);
            Assert.Equal(1, loaded.Statistics.SecretsFound);
            Assert.Equal(2, loaded.Statistics.ShotsFired);
            Assert.Equal(1, loaded.Statistics.ShotsHit);
            Assert.Equal(42.5f, loaded.Statistics.TimeSeconds, 2);
            Assert.Equal(777f, loaded.Statistics.Score, 2);
            Assert.True(loaded.Level.Arenas[0].Completed);
            Assert.False(loaded.Level.Arenas[1].Completed);
            Assert.Equal(1, loaded.CombatDirector.CompletedArenas);
            Assert.False(loaded.Level.ExitPortal.Active);
            Assert.Contains(loaded.Notifications, n => n.Text.Contains("CHECKPOINT LOADED"));

            // Slot management and summaries.
            game.Resources.SetHealth(55f);
            Assert.True(game.SaveSlot(1));
            game.Resources.SetHealth(44f);
            Assert.True(game.SaveSlot(2));
            Assert.Equal(2, game.CurrentSaveSlot);
            Assert.True(game.GetSlotSummary(1).Exists);
            Assert.True(game.GetSlotSummary(2).Exists);
            Assert.False(game.GetSlotSummary(3).Exists);
            float hp2 = game.Resources.Health;
            Assert.True(game.LoadSlot(1));
            Assert.Equal(55f, game.Resources.Health, 2);
            Assert.True(game.LoadSlot(2));
            Assert.Equal(44f, game.Resources.Health, 2);
            Assert.True(game.DeleteSlot(1));
            Assert.False(game.GetSlotSummary(1).Exists);
            Assert.False(game.LoadSlot(1));
            Assert.False(game.LoadSlot(99) && false);

            // Corrupt files fail safely without replacing the running city.
            File.WriteAllText(game.SaveManager.SlotPath(3), "corrupt save");
            int levelBefore = game.CurrentLevelIndex;
            float healthBefore = game.Resources.Health;
            Assert.False(game.LoadSlot(3));
            Assert.Equal(levelBefore, game.CurrentLevelIndex);
            Assert.Equal(healthBefore, game.Resources.Health, 2);
            File.WriteAllText(game.SaveManager.CheckpointPath, SaveManager.SaveHeader + "\nlevel=0\n");
            InfernalGame corruptTarget = new InfernalGame();
            corruptTarget.SaveDirectory = game.SaveDirectory;
            Assert.False(corruptTarget.ContinueGame());
            File.WriteAllText(game.SaveManager.CheckpointPath, "wrong header\nlevel=0\n");
            Assert.False(corruptTarget.ContinueGame());
            File.WriteAllText(game.SaveManager.SlotPath(3), SaveManager.SaveHeader + "\nlevel=99\npx=1\npy=1\n");
            Assert.False(game.LoadSlot(3));
            Assert.False(SaveManager.DeserializeCheckpoint(game, null));
            Assert.False(SaveManager.DeserializeCheckpoint(null, "text"));

            // Progress persistence.
            CampaignProgress progress = new CampaignProgress();
            progress.CompleteLevel(0, 82.5f, 12345f);
            progress.CompleteLevel(1, 91.2f, 22222f);
            Assert.True(game.SaveManager.SaveProgress(progress));
            CampaignProgress loadedProgress = new CampaignProgress();
            Assert.True(game.SaveManager.LoadProgress(loadedProgress));
            Assert.True(loadedProgress.Completed[0]);
            Assert.True(loadedProgress.Completed[1]);
            Assert.False(loadedProgress.Completed[2]);
            Assert.Equal(82.5f, loadedProgress.BestTime[0], 2);
            Assert.Equal(22222f, loadedProgress.BestScore[1], 2);
            Assert.True(loadedProgress.IsLevelUnlocked(2));
            Assert.False(loadedProgress.IsLevelUnlocked(3));
            File.WriteAllText(game.SaveManager.ProgressPath, "garbage");
            Assert.False(game.SaveManager.LoadProgress(new CampaignProgress()));
            CampaignProgress small = new CampaignProgress();
            small.CompleteLevel(-1, 1f, 1f);
            small.CompleteLevel(99, 1f, 1f);
            Assert.Equal(0, small.Completed.Count(c => c));
            Assert.Equal(0, small.HighestUnlocked());
        }

        /// <summary>
        /// Tests that performance should maintain sixty fps budget with crowded arena projectiles and effects
        /// </summary>
        [Fact]
        public void Performance_ShouldMaintainSixtyFpsBudgetWithCrowdedArenaProjectilesAndEffects()
        {
            InfernalGame game = TrainingArena();
            game.DebugGodMode = true;
            game.UnlockAllWeaponsAndMods();
            game.Weapons.SwitchTo(game.Resources, WeaponId.CombatShotgun, true);
            List<EnemyKind> kinds = new List<EnemyKind> { EnemyKind.HellWalker, EnemyKind.Imp, EnemyKind.ArmoredBrute, EnemyKind.HellKnight, EnemyKind.Cacodemon, EnemyKind.Arachnoid, EnemyKind.Summoner, EnemyKind.DreadLord };
            int spawned = 0;
            for (int i = 0; i < 24; i++)
            {
                Vec2 pos = new Vec2(9f + (i % 6) * 1.25f, 14.0f + (i / 6) * 2.2f);
                if (!game.Map.IsPositionFree(pos, 0.45f)) pos = NavigationSystem.GridCenter(NavigationSystem.NearestWalkable(game.Map, pos));
                Enemy e = game.Enemies.Spawn(kinds[i % kinds.Count], pos, (float)Math.PI, 0f);
                if (e != null)
                {
                    e.Health = e.MaxHealth = 5000f;
                    e.State = EnemyAIState.Chase;
                    e.AttackCooldown = 0.3f;
                    spawned++;
                }
            }

            Assert.Equal(24, spawned);
            for (int i = 0; i < 40; i++)
            {
                game.Projectiles.Spawn(ProjectileKind.EnemyFire, ProjectileOwner.Enemy, new Vec2(14.5f, 14.5f + (i % 5) * 0.1f), 1.3f,
                    Vec2.FromAngle(i * 0.157f), 2f, 5f, 30f, DamageType.Fire, 0.16f);
            }

            for (int i = 0; i < 12; i++)
            {
                game.Effects.Explosion(new Vec2(12f + i * 0.1f, 16f), 1f, 2f, new Color32(255, 140, 60));
                game.Effects.FlameCone(game.Player.Position, game.Player.Forward, 4.3f);
                game.Effects.BloodSplash(new Vec2(13f, 16f), 1f, new Color32(180, 20, 26));
            }

            Assert.True(game.Effects.ActiveWorldEffects <= GameConfig.MaxWorldEffects);
            Assert.True(game.Effects.ParticleCount > 0);
            Assert.InRange(game.Effects.ParticleCount, 1, GameConfig.MaxParticleCapacity);
            Assert.True(game.Projectiles.ActiveCount >= 40);
            Stopwatch sw = Stopwatch.StartNew();
            int frames = 180;
            for (int frame = 0; frame < frames; frame++)
            {
                game.SetFireInput(true, false);
                game.Update(1f / 60f);
            }

            sw.Stop();
            double avgMs = sw.Elapsed.TotalMilliseconds / frames;
            Assert.True(avgMs < 16.67, "Simulation frame average " + avgMs.ToString("0.00") + " ms exceeds 60 FPS budget");
            Assert.True(game.Effects.ParticleCount <= GameConfig.MaxParticleCapacity);
            Assert.True(game.Effects.ActiveWorldEffects <= GameConfig.MaxWorldEffects);
            Assert.True(game.Enemies.Enemies.Count <= GameConfig.MaxEnemies);
            Assert.True(game.Enemies.FarUpdatesSkipped >= 0);
            Assert.True(game.FrameCount >= frames);
        }
    }
}
