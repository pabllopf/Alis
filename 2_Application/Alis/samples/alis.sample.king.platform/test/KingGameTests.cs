// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:KingGameTests.cs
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

namespace Alis.Sample.King.Platform.Test
{
    /// <summary>
    ///     Verifies King Platform gravity, movement, coins, enemies, goal and menus.
    /// </summary>
    public class KingGameTests
    {
        /// <summary>Verifies level startup values.</summary>
        [Fact]
        public void StartGame_ShouldResetLevelState()
        {
            KingGame game = new KingGame();
            Assert.Equal(KingScreen.Menu, game.Screen);
            Assert.NotEmpty(game.Platforms);
            Assert.NotEmpty(game.Coins);
            Assert.NotEmpty(game.Enemies);
            game.StartGame();
            Assert.Equal(KingScreen.Playing, game.Screen);
            Assert.Equal(KingGame.InitialLives, game.Lives);
            Assert.Equal(0, game.Score);
        }

        /// <summary>Verifies gravity lands the player on a platform and jumping leaves it.</summary>
        [Fact]
        public void Update_ShouldLandAndJump()
        {
            KingGame game = new KingGame();
            game.StartGame();
            for (int i = 0; i < 30; i++)
            {
                game.Update(0.05f, false, false, false);
            }

            Assert.True(game.IsGrounded);
            game.Update(0.016f, false, false, true);
            Assert.False(game.IsGrounded);
            Assert.True(game.PlayerVy < 0f);
        }

        /// <summary>Verifies movement and coin collection update score and position.</summary>
        [Fact]
        public void Update_MoveAndCoin_ShouldChangePlayerAndScore()
        {
            KingGame game = new KingGame();
            game.StartGame();
            float startX = game.PlayerX;
            game.Update(0.1f, false, true, false);
            Assert.True(game.PlayerX > startX);

            KingCoin coin = game.Coins[0];
            game.SetPlayerForTest(coin.X - KingGame.PlayerWidth * 0.5f, coin.Y - KingGame.PlayerHeight * 0.5f);
            game.Update(0.016f, false, false, false);
            Assert.True(coin.Collected);
            Assert.True(game.Score >= 10);
        }

        /// <summary>Verifies enemies can be stomped and side contact costs a life.</summary>
        [Fact]
        public void Update_EnemyContact_ShouldStompOrDamage()
        {
            KingGame game = new KingGame();
            game.StartGame();
            KingEnemy enemy = game.Enemies[0];
            game.SetPlayerForTest(enemy.X, enemy.Y - 62f, 0f, 260f);
            game.Update(0.016f, false, false, false);
            Assert.False(enemy.Alive);
            Assert.True(game.Score >= 25);

            game.StartGame();
            KingEnemy second = game.Enemies[0];
            game.SetPlayerForTest(second.X, second.Y, 0f, 0f);
            game.Update(0.016f, false, false, false);
            Assert.Equal(KingGame.InitialLives - 1, game.Lives);
        }

        /// <summary>Verifies reaching the goal ends in victory.</summary>
        [Fact]
        public void Update_ReachGoal_ShouldWin()
        {
            KingGame game = new KingGame();
            game.StartGame();
            game.SetPlayerForTest(game.GoalX - 40f, 556f);
            game.Update(0.016f, false, false, false);
            Assert.Equal(KingScreen.Victory, game.Screen);
        }

        /// <summary>Verifies pause, resume and menu transitions.</summary>
        [Fact]
        public void PauseResumeAndMenu_ShouldWork()
        {
            KingGame game = new KingGame();
            game.StartGame();
            game.Pause();
            Assert.Equal(KingScreen.Paused, game.Screen);
            game.Resume();
            Assert.Equal(KingScreen.Playing, game.Screen);
            game.ReturnToMenu();
            Assert.Equal(KingScreen.Menu, game.Screen);
        }
    }
}
