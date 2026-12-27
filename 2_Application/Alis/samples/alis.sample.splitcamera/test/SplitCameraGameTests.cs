// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SplitCameraGameTests.cs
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

namespace Alis.Sample.SplitCamera.Test
{
    /// <summary>
    ///     Verifies Split Camera movement, cameras, dash, star race and menus.
    /// </summary>
    public class SplitCameraGameTests
    {
        /// <summary>Verifies duel startup positions and cameras.</summary>
        [Fact]
        public void StartGame_ShouldInitializePlayersAndCameras()
        {
            SplitCameraGame game = new SplitCameraGame();
            Assert.Equal(SplitCameraScreen.Menu, game.Screen);
            game.StartGame();
            Assert.Equal(SplitCameraScreen.Playing, game.Screen);
            Assert.Equal(0, game.PlayerOne.Score);
            Assert.Equal(0, game.PlayerTwo.Score);
            Assert.Equal(0f, game.PlayerOne.CameraX, 3);
            Assert.Equal(SplitCameraGame.WorldWidth - 640f, game.PlayerTwo.CameraX, 3);
            Assert.Equal(3, game.Stars.Count);
        }

        /// <summary>Verifies movement clamps to the world and cameras follow players.</summary>
        [Fact]
        public void Update_Movement_ShouldClampAndFollowCameras()
        {
            SplitCameraGame game = new SplitCameraGame();
            game.StartGame();
            game.ClearStarsForTest();
            game.Update(2f, -1f, 0f, 1f, 0f);
            Assert.Equal(SplitCameraGame.PlayerRadius, game.PlayerOne.X, 3);
            Assert.Equal(SplitCameraGame.WorldWidth - SplitCameraGame.PlayerRadius, game.PlayerTwo.X, 3);
            Assert.Equal(0f, game.PlayerOne.CameraX, 3);
            Assert.Equal(SplitCameraGame.WorldWidth - 640f, game.PlayerTwo.CameraX, 3);
        }

        /// <summary>Verifies dash boosts movement and respects its cooldown.</summary>
        [Fact]
        public void TryDash_ShouldBoostMovementAndRespectCooldown()
        {
            SplitCameraGame game = new SplitCameraGame();
            game.StartGame();
            game.ClearStarsForTest();
            Assert.True(game.TryDash(0));
            Assert.False(game.TryDash(0));
            game.Update(0.05f, 1f, 0f, 0f, 0f);
            Assert.True(game.PlayerOne.X > 320f + SplitCameraGame.MoveSpeed * 0.05f);
            game.Update(1.3f, 0f, 0f, 0f, 0f);
            Assert.True(game.TryDash(0));
        }

        /// <summary>Verifies star collection scores and five stars win.</summary>
        [Fact]
        public void Update_CollectStars_ShouldWinAtTargetScore()
        {
            SplitCameraGame game = new SplitCameraGame();
            game.StartGame();
            game.SetPlayerPositions(400f, 400f, 1200f, 400f);
            for (int i = 0; i < SplitCameraGame.TargetScore; i++)
            {
                game.ClearStarsForTest();
                game.AddStar(400f, 400f);
                game.Update(0.016f, 0f, 0f, 0f, 0f);
            }

            Assert.Equal(SplitCameraGame.TargetScore, game.PlayerOne.Score);
            Assert.Equal(SplitCameraScreen.GameOver, game.Screen);
            Assert.Equal("Player 1 wins!", game.WinnerText);
        }

        /// <summary>Verifies pause, resume and menu transitions.</summary>
        [Fact]
        public void PauseResumeAndMenu_ShouldWork()
        {
            SplitCameraGame game = new SplitCameraGame();
            game.StartGame();
            game.Pause();
            Assert.Equal(SplitCameraScreen.Paused, game.Screen);
            game.Resume();
            Assert.Equal(SplitCameraScreen.Playing, game.Screen);
            game.ReturnToMenu();
            Assert.Equal(SplitCameraScreen.Menu, game.Screen);
        }
    }
}
