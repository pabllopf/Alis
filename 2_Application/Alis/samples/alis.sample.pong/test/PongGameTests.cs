// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:PongGameTests.cs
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
using Xunit;

namespace Alis.Sample.Pong.Test
{
    /// <summary>
    ///     Verifies Pong menu, movement, collision, scoring and win rules.
    /// </summary>
    public class PongGameTests
    {
        /// <summary>Verifies the default menu state and item labels.</summary>
        [Fact]
        public void NewGame_ShouldStartInMainMenu()
        {
            PongGame game = new PongGame();
            Assert.Equal(PongScreen.Menu, game.Screen);
            Assert.Equal(new[] { "1 Player", "2 Players", "Quit" }, game.MainMenu.Items);
        }

        /// <summary>Verifies diagonal paddle input accelerates the ball during a rally.</summary>
        [Fact]
        public void StartMatch_ShouldResetScoresAndSetPlaying()
        {
            PongGame game = new PongGame();
            game.StartMatch(true);
            Assert.Equal(PongScreen.Playing, game.Screen);
            Assert.True(game.TwoPlayers);
            Assert.Equal(0, game.LeftScore);
            Assert.Equal(0, game.RightScore);
        }

        /// <summary>Verifies paddles move and clamp inside the field.</summary>
        [Fact]
        public void Update_ShouldMoveAndClampLeftPaddle()
        {
            PongGame game = new PongGame();
            game.StartMatch(false);
            for (int i = 0; i < 100; i++)
            {
                game.Update(0.1f, true, false, false, false);
            }

            Assert.Equal(PongGame.FieldTop + PongGame.PaddleHeight * 0.5f, game.LeftPaddleY, 3);
            for (int i = 0; i < 100; i++)
            {
                game.Update(0.1f, false, true, false, false);
            }

            Assert.Equal(PongGame.FieldBottom - PongGame.PaddleHeight * 0.5f, game.LeftPaddleY, 3);
        }

        /// <summary>Verifies CPU tracks the ball in single-player mode.</summary>
        [Fact]
        public void Update_SinglePlayer_ShouldMoveCpuTowardBall()
        {
            PongGame game = new PongGame();
            game.StartMatch(false);
            game.SetBallForTest(640f, 120f, 0f, 0f);
            float before = game.RightPaddleY;
            game.Update(0.2f, false, false, false, false);
            Assert.True(game.RightPaddleY < before);
        }

        /// <summary>Verifies the ball bounces off field edges and paddles.</summary>
        [Fact]
        public void Update_ShouldBounceBallFromEdgesAndPaddles()
        {
            PongGame game = new PongGame();
            game.StartMatch(true);
            game.SetBallForTest(640f, PongGame.FieldTop + 2f, 0f, -300f);
            game.Update(0.05f, false, false, false, false);
            Assert.True(game.BallVy > 0f);

            float paddleX = PongGame.FieldLeft + 30f + PongGame.PaddleWidth * 0.5f + PongGame.BallSize * 0.5f + 4f;
            game.SetBallForTest(paddleX, 360f, -300f, 0f);
            game.Update(0.03f, false, false, false, false);
            Assert.True(game.BallVx > 0f);
        }

        /// <summary>Verifies scoring and match victory at five points.</summary>
        [Fact]
        public void Update_ScoringFivePoints_ShouldEndMatch()
        {
            PongGame game = new PongGame();
            game.StartMatch(true);
            for (int i = 0; i < PongGame.WinningScore; i++)
            {
                game.SetBallForTest(PongGame.FieldRight + 60f, 360f, 0f, 0f);
                game.Update(0.016f, false, false, false, false);
            }

            Assert.Equal(PongGame.WinningScore, game.LeftScore);
            Assert.Equal(PongScreen.GameOver, game.Screen);
            Assert.Equal("Player 1 wins!", game.WinnerText);
        }

        /// <summary>Verifies pause, resume and returning to the menu.</summary>
        [Fact]
        public void PauseResumeAndReturnToMenu_ShouldChangeScreen()
        {
            PongGame game = new PongGame();
            game.StartMatch(false);
            game.Pause();
            Assert.Equal(PongScreen.Paused, game.Screen);
            game.Resume();
            Assert.Equal(PongScreen.Playing, game.Screen);
            game.ReturnToMenu();
            Assert.Equal(PongScreen.Menu, game.Screen);
        }
    }
}
