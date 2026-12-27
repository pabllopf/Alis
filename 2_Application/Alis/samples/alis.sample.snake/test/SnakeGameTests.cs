// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SnakeGameTests.cs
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

namespace Alis.Sample.Snake.Test
{
    /// <summary>
    ///     Verifies Snake movement, food, collisions, menu and pause behavior.
    /// </summary>
    public class SnakeGameTests
    {
        /// <summary>Verifies the initial menu and game startup state.</summary>
        [Fact]
        public void StartGame_ShouldCreateSnakeAndFood()
        {
            SnakeGame game = new SnakeGame();
            Assert.Equal(SnakeScreen.Menu, game.Screen);
            game.StartGame();
            Assert.Equal(SnakeScreen.Playing, game.Screen);
            Assert.Equal(3, game.Snake.Count);
            Assert.Equal(0, game.Score);
            Assert.NotEqual(game.Snake[0], game.Food);
        }

        /// <summary>Verifies one simulation step advances the head.</summary>
        [Fact]
        public void Step_ShouldMoveHeadForward()
        {
            SnakeGame game = new SnakeGame();
            game.StartGame();
            SnakePoint before = game.Snake[0];
            game.Step();
            Assert.Equal(before.X + 1, game.Snake[0].X);
            Assert.Equal(before.Y, game.Snake[0].Y);
        }

        /// <summary>Verifies queued turns apply and direct reversals are ignored.</summary>
        [Fact]
        public void QueueDirection_ShouldIgnoreReversalAndApplyTurn()
        {
            SnakeGame game = new SnakeGame();
            game.StartGame();
            game.QueueDirection(-1, 0);
            game.Step();
            Assert.Equal(1, game.DirectionX);

            game.QueueDirection(0, 1);
            game.Step();
            Assert.Equal(0, game.DirectionX);
            Assert.Equal(1, game.DirectionY);
        }

        /// <summary>Verifies eating food grows the snake and awards points.</summary>
        [Fact]
        public void Step_IntoFood_ShouldGrowAndScore()
        {
            SnakeGame game = new SnakeGame();
            game.StartGame();
            SnakePoint head = game.Snake[0];
            game.SetFoodForTest(new SnakePoint(head.X + 1, head.Y));
            game.Step();
            Assert.Equal(10, game.Score);
            Assert.Equal(4, game.Snake.Count);
            Assert.True(game.BestScore >= 10);
        }

        /// <summary>Verifies hitting the border ends the run.</summary>
        [Fact]
        public void Step_IntoWall_ShouldGameOver()
        {
            SnakeGame game = new SnakeGame();
            game.StartGame();
            game.QueueDirection(0, 1);
            for (int i = 0; i < SnakeGame.GridHeight + 2; i++)
            {
                game.Step();
            }

            Assert.Equal(SnakeScreen.GameOver, game.Screen);
        }

        /// <summary>Verifies pause, resume and menu transitions.</summary>
        [Fact]
        public void PauseAndResume_ShouldPreserveSnake()
        {
            SnakeGame game = new SnakeGame();
            game.StartGame();
            game.Step();
            SnakePoint head = game.Snake[0];
            game.Pause();
            game.Update(5f);
            Assert.Equal(head, game.Snake[0]);
            game.Resume();
            game.Update(game.TickSeconds + 0.001f);
            Assert.NotEqual(head, game.Snake[0]);
            game.ReturnToMenu();
            Assert.Equal(SnakeScreen.Menu, game.Screen);
        }
    }
}
