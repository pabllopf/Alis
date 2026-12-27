// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:RuinsGameTests.cs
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

namespace Alis.Sample.RuinsOfTartarus.Test
{
    /// <summary>
    ///     Verifies Ruins of Tartarus movement, shots, waves, damage and menus.
    /// </summary>
    public class RuinsGameTests
    {
        /// <summary>Verifies arena startup creates pillars and first wave.</summary>
        [Fact]
        public void StartGame_ShouldInitializeArena()
        {
            RuinsGame game = new RuinsGame();
            Assert.Equal(RuinsScreen.Menu, game.Screen);
            game.StartGame();
            Assert.Equal(RuinsScreen.Playing, game.Screen);
            Assert.Equal(1, game.Wave);
            Assert.Equal(5, game.Obstacles.Count);
            Assert.NotEmpty(game.Enemies);
        }

        /// <summary>Verifies ruin pillars block player movement.</summary>
        [Fact]
        public void Update_Movement_ShouldBeBlockedByPillar()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            RuinsObstacle pillar = game.Obstacles[0];
            float startX = pillar.X - RuinsGame.PlayerRadius - 2f;
            game.SetPlayerForTest(startX, pillar.Y + 48f);
            game.Update(0.2f, 1f, 0f);
            Assert.True(game.PlayerX <= startX + 0.001f);
            Assert.Equal(startX, game.PlayerX, 3);
        }

        /// <summary>Verifies bullets hit enemies and drop loot.</summary>
        [Fact]
        public void TryShoot_ShouldDefeatEnemy()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 500f, 1f, 0f);
            game.AddEnemy(700f, 500f, 1, 0f);
            Assert.True(game.TryShoot());
            game.Update(0.1f, 0f, 0f);
            Assert.Equal(15, game.Score);
            Assert.NotEmpty(game.Pickups);
        }

        /// <summary>Verifies five cleared waves lead to victory.</summary>
        [Fact]
        public void Update_ClearedWaves_ShouldWin()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.SetWaveForTest(RuinsGame.FinalWave);
            game.ClearEnemiesForTest();
            game.Update(0.016f, 0f, 0f);
            game.Update(1.3f, 0f, 0f);
            Assert.Equal(RuinsScreen.Victory, game.Screen);
        }

        /// <summary>Verifies repeated contact damage ends the run.</summary>
        [Fact]
        public void Update_EnemyContact_ShouldGameOver()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            for (int i = 0; i < RuinsGame.MaxHealth; i++)
            {
                game.ClearEnemiesForTest();
                game.SetPlayerForTest(600f, 500f);
                game.AddEnemy(600f, 500f, 1, 0f);
                game.Update(0.016f, 0f, 0f);
            }

            Assert.Equal(RuinsScreen.GameOver, game.Screen);
            Assert.Equal(0, game.Health);
        }

        /// <summary>Verifies pause, resume and menu transitions.</summary>
        [Fact]
        public void PauseResumeAndMenu_ShouldWork()
        {
            RuinsGame game = new RuinsGame();
            game.StartGame();
            game.Pause();
            Assert.Equal(RuinsScreen.Paused, game.Screen);
            game.Resume();
            Assert.Equal(RuinsScreen.Playing, game.Screen);
            game.ReturnToMenu();
            Assert.Equal(RuinsScreen.Menu, game.Screen);
        }
    }
}
