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
    }
}
