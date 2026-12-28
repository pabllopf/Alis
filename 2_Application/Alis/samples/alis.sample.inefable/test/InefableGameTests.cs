// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:InefableGameTests.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using Xunit;

namespace Alis.Sample.Inefable.Test
{
    /// <summary>
    ///     Verifies Inefable wave spawning, shooting, pickups, damage and menus.
    /// </summary>
    public class InefableGameTests
    {
        /// <summary>Verifies dungeon startup values.</summary>
        [Fact]
        public void StartGame_ShouldSpawnFirstWave()
        {
            InefableGame game = new InefableGame();
            Assert.Equal(InefableScreen.Menu, game.Screen);
            game.StartGame();
            Assert.Equal(InefableScreen.Playing, game.Screen);
            Assert.Equal(1, game.Wave);
            Assert.Equal(InefableGame.MaxHealth, game.Health);
            Assert.NotEmpty(game.Enemies);
        }

        /// <summary>Verifies firing and projectile impacts defeat enemies and spawn loot.</summary>
        [Fact]
        public void TryShoot_ShouldFireAndDefeatEnemy()
        {
            InefableGame game = new InefableGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 500f, 1f, 0f);
            game.AddEnemy(700f, 500f, 1);
            Assert.True(game.TryShoot());
            Assert.False(game.TryShoot());
            game.Update(0.1f, 0f, 0f);
            Assert.Equal(15, game.Score);
            Assert.NotEmpty(game.Pickups);
            Assert.Equal(InefableEvent.Hit, game.LastEvent);
        }

        /// <summary>Verifies coin and heart pickups update score and health.</summary>
        [Fact]
        public void Update_Pickups_ShouldScoreAndHeal()
        {
            InefableGame game = new InefableGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 400f);
            game.AddPickup(600f, 400f, false);
            game.Update(0.016f, 0f, 0f);
            Assert.Equal(10, game.Score);

            game.SetPlayerForTest(600f, 400f);
            game.AddEnemy(600f, 400f, 1, 0f);
            game.Update(0.016f, 0f, 0f);
            Assert.Equal(InefableGame.MaxHealth - 1, game.Health);
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 400f);
            game.AddPickup(600f, 400f, true);
            game.Update(0.016f, 0f, 0f);
            Assert.Equal(InefableGame.MaxHealth, game.Health);
        }

        /// <summary>Verifies repeated enemy hits end the run.</summary>
        [Fact]
        public void Update_EnemyContact_ShouldGameOver()
        {
            InefableGame game = new InefableGame();
            game.StartGame();
            for (int i = 0; i < InefableGame.MaxHealth; i++)
            {
                game.ClearEnemiesForTest();
                game.SetPlayerForTest(600f, 400f);
                game.AddEnemy(600f, 400f, 1, 0f);
                game.Update(0.016f, 0f, 0f);
            }

            Assert.Equal(InefableScreen.GameOver, game.Screen);
            Assert.Equal(0, game.Health);
        }

        /// <summary>Verifies clearing waves progresses and five waves win.</summary>
        [Fact]
        public void Update_ClearedWaves_ShouldAdvanceAndWin()
        {
            InefableGame game = new InefableGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.Update(0.016f, 0f, 0f);
            game.Update(1.3f, 0f, 0f);
            Assert.Equal(2, game.Wave);

            game.SetWaveForTest(InefableGame.TotalWaves);
            game.ClearEnemiesForTest();
            game.Update(0.016f, 0f, 0f);
            game.Update(1.3f, 0f, 0f);
            Assert.Equal(InefableScreen.Victory, game.Screen);
        }

        /// <summary>Verifies pause, resume and menu transitions.</summary>
        [Fact]
        public void PauseResumeAndMenu_ShouldWork()
        {
            InefableGame game = new InefableGame();
            game.StartGame();
            game.Pause();
            Assert.Equal(InefableScreen.Paused, game.Screen);
            game.Resume();
            Assert.Equal(InefableScreen.Playing, game.Screen);
            game.ReturnToMenu();
            Assert.Equal(InefableScreen.Menu, game.Screen);
        }

        /// <summary>Verifies dashing moves the player, grants a brief dodge and respects cooldown.</summary>
        [Fact]
        public void TryDash_ShouldMoveDashAndRespectCooldown()
        {
            InefableGame game = new InefableGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 360f, 1f, 0f);
            float startX = game.PlayerX;
            Assert.True(game.TryDash());
            Assert.True(game.PlayerX > startX + 100f);
            Assert.True(game.InvulnerableSeconds > 0f);
            Assert.True(game.DashCooldown > 0f);
            Assert.Equal(InefableEvent.Dash, game.LastEvent);
            Assert.False(game.TryDash());
            game.Update(2f, 0f, 0f);
            Assert.True(game.TryDash());
        }

        /// <summary>Verifies overcharge pickups enable faster triple shots.</summary>
        [Fact]
        public void Overcharge_ShouldEnableTripleShotAndExpire()
        {
            InefableGame game = new InefableGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 360f, 1f, 0f);
            game.AddPickup(600f, 360f, false, true);
            game.Update(0.016f, 0f, 0f);
            Assert.True(game.IsPowerActive);
            Assert.Equal(InefableEvent.Powerup, game.LastEvent);
            game.SetPlayerForTest(600f, 360f, 1f, 0f);
            Assert.True(game.TryShoot());
            Assert.Equal(3, game.Shots.Count);
            Assert.False(game.TryShoot());
            game.Update(0.13f, 0f, 0f);
            Assert.True(game.TryShoot());
            game.SetPowerForTest(0.01f);
            game.Update(0.02f, 0f, 0f);
            Assert.False(game.IsPowerActive);
        }

        /// <summary>Verifies enemy projectile damage, obstacle blocking and radial boss bursts.</summary>
        [Fact]
        public void EnemyProjectilesAndBoss_ShouldUseRangedAttacksAndObstacles()
        {
            InefableGame game = new InefableGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.ClearEnemyShotsForTest();
            game.SetPlayerForTest(600f, 400f, 1f, 0f);
            game.AddEnemyShot(600f, 400f, 0f, 0f);
            game.Update(0.016f, 0f, 0f);
            Assert.Equal(InefableGame.MaxHealth - 1, game.Health);
            Assert.Empty(game.EnemyShots);

            game.ClearEnemiesForTest();
            game.ClearEnemyShotsForTest();
            game.SetPlayerForTest(600f, 400f);
            game.AddEnemyShot(379f, 245f, 0f, 0f);
            game.Update(0.016f, 0f, 0f);
            Assert.Equal(InefableGame.MaxHealth - 1, game.Health);
            Assert.Empty(game.EnemyShots);

            game.ClearEnemiesForTest();
            game.ClearEnemyShotsForTest();
            game.SetPlayerForTest(600f, 400f);
            game.AddEnemy(900f, 400f, 3, 0f, InefableEnemy.WitchKind);
            game.Update(1f, 0f, 0f);
            Assert.NotEmpty(game.EnemyShots);
            Assert.Equal(InefableEvent.EnemyShot, game.LastEvent);
            Assert.True(game.EnemyShots[0].Vx < 0f);

            game.ClearEnemiesForTest();
            game.ClearEnemyShotsForTest();
            game.SetPlayerForTest(640f, 360f);
            game.AddEnemy(640f, 160f, 24, 0f, InefableEnemy.WardenKind);
            game.Update(1.6f, 0f, 0f);
            Assert.True(game.Enemies[0].IsBoss);
            Assert.True(game.EnemyShots.Count >= 6);
            Assert.Equal(InefableEvent.EnemyShot, game.LastEvent);
        }

        /// <summary>Verifies obstacles block player movement and player shots.</summary>
        [Fact]
        public void Obstacles_ShouldBlockPlayerMovementAndShots()
        {
            InefableGame game = new InefableGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(440f, 245f, -1f, 0f);
            game.Update(0.1f, -1f, 0f);
            Assert.InRange(game.PlayerX, 430f, 440f);

            InefableGame shotGame = new InefableGame();
            shotGame.StartGame();
            shotGame.ClearEnemiesForTest();
            shotGame.SetPlayerForTest(440f, 245f, -1f, 0f);
            shotGame.AddEnemy(300f, 245f, 1, 0f);
            Assert.True(shotGame.TryShoot());
            shotGame.Update(0.1f, 0f, 0f);
            Assert.Equal(1, shotGame.Enemies[0].Health);
            Assert.Equal(0, shotGame.Score);
            Assert.Empty(shotGame.Shots);
        }

        /// <summary>Verifies combo multipliers increase score across rapid kills and expire.</summary>
        [Fact]
        public void Combo_ShouldMultiplyKillScoreAndExpire()
        {
            InefableGame game = new InefableGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 500f, 1f, 0f);
            game.AddEnemy(700f, 500f, 1);
            Assert.True(game.TryShoot());
            game.Update(0.1f, 0f, 0f);
            Assert.Equal(15, game.Score);
            Assert.Equal(2, game.Combo);
            Assert.Equal(1, game.Kills);
            Assert.True(game.ComboSeconds > 0f);

            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 500f, 1f, 0f);
            game.AddEnemy(700f, 500f, 1);
            Assert.True(game.TryShoot());
            game.Update(0.1f, 0f, 0f);
            Assert.Equal(45, game.Score);
            Assert.Equal(3, game.Combo);
            Assert.Equal(2, game.Kills);

            game.Update(InefableGame.ComboDuration + 0.1f, 0f, 0f);
            Assert.Equal(1, game.Combo);
        }

        /// <summary>Verifies the final wave spawns the Warden boss and fires a radial burst.</summary>
        [Fact]
        public void FinalWave_ShouldSpawnWardenBoss()
        {
            InefableGame game = new InefableGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetWaveForTest(InefableGame.TotalWaves - 1);
            game.Update(0.016f, 0f, 0f);
            game.Update(1.3f, 0f, 0f);
            Assert.Equal(InefableGame.TotalWaves, game.Wave);
            Assert.Contains(game.Enemies, enemy => enemy.IsBoss && enemy.Kind == InefableEnemy.WardenKind);
            Assert.Equal(InefableEvent.Boss, game.LastEvent);
        }

        /// <summary>Verifies enemy contact resets the combo and restart keeps the session best score.</summary>
        [Fact]
        public void DamageAndRestart_ShouldResetComboAndKeepBestScore()
        {
            InefableGame game = new InefableGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 500f, 1f, 0f);
            game.AddEnemy(700f, 500f, 1);
            Assert.True(game.TryShoot());
            game.Update(0.1f, 0f, 0f);
            Assert.True(game.Combo > 1);
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 400f);
            game.AddEnemy(600f, 400f, 1, 0f);
            game.Update(0.016f, 0f, 0f);
            Assert.Equal(1, game.Combo);
            int best = game.BestScore;
            game.StartGame();
            Assert.Equal(best, game.BestScore);
            Assert.Equal(0, game.Score);
            Assert.Equal(InefableGame.MaxHealth, game.Health);
            Assert.Equal(InefableEvent.None, game.LastEvent);
        }
    }
}
