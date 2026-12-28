// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:FlappyGameTests.cs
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

namespace Alis.Sample.Flappy.Bird.Test
{
    /// <summary>
    ///     Verifies Flappy Bird physics, obstacles, scoring, collision and menus.
    /// </summary>
    public class FlappyGameTests
    {
        /// <summary>Verifies the main menu and fresh run defaults.</summary>
        [Fact]
        public void StartGame_ShouldEnterPlayingState()
        {
            FlappyGame game = new FlappyGame();
            Assert.Equal(FlappyScreen.Menu, game.Screen);
            Assert.Equal(new[] { "Play", "Quit" }, game.MainMenu.Items);
            game.StartGame();
            Assert.Equal(FlappyScreen.Playing, game.Screen);
            Assert.Equal(0, game.Score);
        }

        /// <summary>Verifies flapping changes velocity and moves the bird upward.</summary>
        [Fact]
        public void Flap_ShouldJumpAndGravityShouldPullDown()
        {
            FlappyGame game = new FlappyGame();
            game.StartGame();
            game.ClearPipesForTest();
            float startY = game.BirdY;
            Assert.True(game.Flap());
            Assert.Equal(FlappyGame.FlapVelocity, game.BirdVelocity, 3);
            game.Update(0.1f);
            Assert.True(game.BirdY < startY);
            float midY = game.BirdY;
            game.Update(0.4f);
            Assert.True(game.BirdY > midY || game.Screen == FlappyScreen.GameOver);
        }

        /// <summary>Verifies passing a pipe awards one point once.</summary>
        [Fact]
        public void Update_PassingPipe_ShouldScore()
        {
            FlappyGame game = new FlappyGame();
            game.StartGame();
            game.ClearPipesForTest();
            game.SetBirdState(340f, 0f);
            game.SpawnPipe(FlappyGame.BirdX - 130f, 340f, 300f);
            game.Update(0.01f);
            game.Update(0.01f);
            Assert.Equal(1, game.Score);
        }

        /// <summary>Verifies colliding with a pipe or the ground ends the run.</summary>
        [Fact]
        public void Update_Collision_ShouldGameOver()
        {
            FlappyGame game = new FlappyGame();
            game.StartGame();
            game.ClearPipesForTest();
            game.SetBirdState(430f, 0f);
            game.SpawnPipe(FlappyGame.BirdX, 300f, 100f);
            game.Update(0.01f);
            Assert.Equal(FlappyScreen.GameOver, game.Screen);

            game.StartGame();
            game.ClearPipesForTest();
            game.SetBirdState(FlappyGame.GroundY, 100f);
            game.Update(0.01f);
            Assert.Equal(FlappyScreen.GameOver, game.Screen);
        }

        /// <summary>Verifies pause, resume and main-menu transitions.</summary>
        [Fact]
        public void PauseResumeAndMenu_ShouldWork()
        {
            FlappyGame game = new FlappyGame();
            game.StartGame();
            game.Pause();
            Assert.Equal(FlappyScreen.Paused, game.Screen);
            Assert.False(game.Flap());
            game.Resume();
            Assert.True(game.Flap());
            game.ReturnToMenu();
            Assert.Equal(FlappyScreen.Menu, game.Screen);
        }

        /// <summary>Verifies the original Flappy Bird sprite set decodes from the asset pack.</summary>
        [Fact]
        public void Sprites_ShouldDecodeFromAssetPack()
        {
            Image background = Image.LoadImageFromResources("background-day.bmp");
            Assert.Equal(288, background.Width);
            Assert.Equal(144, background.Height);
            Image pipe = Image.LoadImageFromResources("pipe-green.bmp");
            Assert.Equal(52, pipe.Width);
            Assert.Equal(320, pipe.Height);
            Image bird = Image.LoadImageFromResources("bluebird-up_flap.bmp");
            Assert.Equal(34, bird.Width);
            Assert.Equal(24, bird.Height);
            Assert.True(Array.IndexOf(bird.Data, (byte) 0) >= 0);
            Assert.Equal(184, Image.LoadImageFromResources("message.bmp").Width);
            Assert.Equal(267, Image.LoadImageFromResources("message.bmp").Height);
            Assert.Equal(192, Image.LoadImageFromResources("gameover.bmp").Width);
            Assert.Equal(336, Image.LoadImageFromResources("base.bmp").Width);
        }
    }
}
