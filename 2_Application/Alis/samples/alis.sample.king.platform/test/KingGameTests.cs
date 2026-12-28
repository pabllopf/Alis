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

using System;
using Alis.Core.Graphic;
using Xunit;

namespace Alis.Sample.King.Platform.Test
{
    /// <summary>
    ///     Verifies King Platform gravity, movement, coins, enemies, levels, moving platforms and menus.
    /// </summary>
    public class KingGameTests
    {
        /// <summary>Verifies the expanded level startup values and enemy variety.</summary>
        [Fact]
        public void StartGame_ShouldResetExpandedLevelState()
        {
            KingGame game = new KingGame();
            Assert.Equal(KingScreen.Menu, game.Screen);
            Assert.NotEmpty(game.Platforms);
            Assert.True(game.Coins.Count >= 20);
            Assert.True(game.Enemies.Count >= 6);
            Assert.Contains(game.Platforms, platform => platform.Motion != KingPlatformMotion.Static);
            Assert.Contains(game.Enemies, enemy => enemy.Kind == KingEnemyKind.Walker);
            Assert.Contains(game.Enemies, enemy => enemy.Kind == KingEnemyKind.Flyer);
            Assert.Contains(game.Enemies, enemy => enemy.Kind == KingEnemyKind.Spiker);
            game.StartGame();
            Assert.Equal(KingScreen.Playing, game.Screen);
            Assert.Equal(KingGame.InitialLives, game.Lives);
            Assert.Equal(0, game.Score);
            Assert.Equal(0, game.CoinsCollected);
            Assert.Equal(0, game.LevelIndex);
            Assert.Equal(1, game.LevelNumber);
            Assert.Equal(KingTheme.Grasslands, game.Theme);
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

        /// <summary>Verifies movement and coin collection update score and counters.</summary>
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
            Assert.Equal(1, game.CoinsCollected);
            Assert.True(game.Score >= KingGame.CoinPoints);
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

        /// <summary>Verifies moving platforms move and carry a standing player.</summary>
        [Fact]
        public void Update_MovingPlatform_ShouldMoveAndCarryPlayer()
        {
            KingGame game = new KingGame();
            game.StartGame();
            KingPlat moving = null;
            for (int i = 0; i < game.Platforms.Count; i++)
            {
                if (game.Platforms[i].Motion == KingPlatformMotion.Horizontal)
                {
                    moving = game.Platforms[i];
                    break;
                }
            }

            Assert.NotNull(moving);
            float startX = moving.X;
            game.SetPlayerForTest(moving.X + 20f, moving.Y - KingGame.PlayerHeight, 0f, 0f);
            game.Update(0.016f, false, false, false);
            Assert.True(game.IsGrounded);
            float offset = game.PlayerX - moving.X;
            for (int i = 0; i < 20; i++)
            {
                game.Update(0.05f, false, false, false);
            }

            Assert.NotEqual(startX, moving.X);
            Assert.True(Math.Abs((game.PlayerX - moving.X) - offset) < 2f);
        }

        /// <summary>Verifies every level loads distinct data and reaching the final goal wins the game.</summary>
        [Fact]
        public void Update_ReachGoal_ShouldAdvanceLevelsAndWin()
        {
            KingGame game = new KingGame();
            game.StartGame();
            string[] names = { "Green Meadows", "Sunset Ruins", "Castle Rooftops" };
            Assert.Equal(KingGame.LevelCount, names.Length);
            for (int level = 0; level < KingGame.LevelCount; level++)
            {
                Assert.Equal(level, game.LevelIndex);
                Assert.Equal(names[level], game.LevelName);
                game.SetPlayerForTest(game.GoalX - 40f, 556f);
                game.Update(0.016f, false, false, false);
                if (level < KingGame.LevelCount - 1)
                {
                    Assert.Equal(KingScreen.LevelComplete, game.Screen);
                    Assert.True(game.NextLevel());
                    Assert.Equal(KingScreen.Playing, game.Screen);
                    Assert.Equal(level + 1, game.LevelIndex);
                }
            }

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

        /// <summary>Verifies the new platformer sprite set decodes from the asset pack.</summary>
        [Fact]
        public void Sprites_ShouldDecodeFromAssetPack()
        {
            Image coin = Image.LoadImageFromResources("coin_0.bmp");
            Assert.Equal(28, coin.Width);
            Assert.Equal(36, coin.Height);
            Assert.True(Array.IndexOf(coin.Data, (byte) 0) >= 0);
            Assert.Equal(40, Image.LoadImageFromResources("bat_0.bmp").Width);
            Assert.Equal(34, Image.LoadImageFromResources("bat_0.bmp").Height);
            Assert.Equal(36, Image.LoadImageFromResources("spiker_0.bmp").Height);
            Assert.Equal(112, Image.LoadImageFromResources("goal_flag.bmp").Width);
            Assert.Equal(244, Image.LoadImageFromResources("goal_flag.bmp").Height);
            Assert.Equal(32, Image.LoadImageFromResources("tile_grass.bmp").Width);
            Assert.Equal(32, Image.LoadImageFromResources("tile_castle.bmp").Height);
            Assert.Equal(480, Image.LoadImageFromResources("bg_king_0.bmp").Width);
            Assert.Equal(270, Image.LoadImageFromResources("bg_king_2.bmp").Height);
        }
    }
}
