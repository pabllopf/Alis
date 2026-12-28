// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:DinoGameTests.cs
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

namespace Alis.Sample.Dino.Test
{
    /// <summary>
    ///     Verifies Dino jumping, ducking, obstacles, scoring and menus.
    /// </summary>
    public class DinoGameTests
    {
        /// <summary>Verifies run startup values.</summary>
        [Fact]
        public void StartGame_ShouldResetRunner()
        {
            DinoGame game = new DinoGame();
            Assert.Equal(DinoScreen.Menu, game.Screen);
            game.StartGame();
            Assert.Equal(DinoScreen.Playing, game.Screen);
            Assert.True(game.IsGrounded);
            Assert.Equal(0, game.Score);
        }

        /// <summary>Verifies jumping leaves the ground and gravity lands again.</summary>
        [Fact]
        public void Jump_ShouldLaunchAndLand()
        {
            DinoGame game = new DinoGame();
            game.StartGame();
            Assert.True(game.Jump());
            Assert.False(game.IsGrounded);
            game.Update(0.1f);
            Assert.True(game.DinoY < DinoGame.GroundY);
            for (int i = 0; i < 100; i++)
            {
                game.Update(0.02f);
            }

            Assert.True(game.IsGrounded);
            Assert.Equal(DinoGame.GroundY, game.DinoY, 3);
        }

        /// <summary>Verifies ducking reduces the collision box height.</summary>
        [Fact]
        public void SetDucking_ShouldReduceCollisionHeight()
        {
            DinoGame game = new DinoGame();
            game.StartGame();
            game.SetDinoState(DinoGame.GroundY, 0f);
            game.SetDucking(false);
            game.GetDinoBox(out _, out float topStanding, out _, out float bottomStanding);
            game.SetDucking(true);
            game.GetDinoBox(out _, out float topDuck, out _, out float bottomDuck);
            Assert.True(bottomStanding - topStanding > bottomDuck - topDuck);
        }

        /// <summary>Verifies colliding with an obstacle ends the run and score increases.</summary>
        [Fact]
        public void Update_ObstacleCollision_ShouldGameOver()
        {
            DinoGame game = new DinoGame();
            game.StartGame();
            game.Update(0.1f);
            Assert.True(game.Score > 0);
            game.SetDinoState(DinoGame.GroundY, 0f);
            game.SpawnObstacle(DinoGame.DinoX, DinoGame.GroundY - 58f, 62f, 58f, false);
            game.Update(0.016f);
            Assert.Equal(DinoScreen.GameOver, game.Screen);
        }

        /// <summary>Verifies pause, resume and menu transitions.</summary>
        [Fact]
        public void PauseResumeAndMenu_ShouldWork()
        {
            DinoGame game = new DinoGame();
            game.StartGame();
            game.Pause();
            Assert.Equal(DinoScreen.Paused, game.Screen);
            game.Resume();
            Assert.Equal(DinoScreen.Playing, game.Screen);
            game.ReturnToMenu();
            Assert.Equal(DinoScreen.Menu, game.Screen);
        }

        /// <summary>Verifies the new animation sprites are embedded and decode with the expected dimensions.</summary>
        [Fact]
        public void Sprites_ShouldDecodeFromAssetPack()
        {
            Image run = Image.LoadImageFromResources("dino_run_0.bmp");
            Assert.Equal(62, run.Width);
            Assert.Equal(66, run.Height);
            Assert.True(Array.IndexOf(run.Data, (byte) 0) >= 0);
            Assert.Equal(66, Image.LoadImageFromResources("dino_jump.bmp").Height);
            Assert.Equal(66, Image.LoadImageFromResources("dino_hit.bmp").Height);
            Assert.Equal(38, Image.LoadImageFromResources("dino_duck_0.bmp").Height);
            Assert.Equal(34, Image.LoadImageFromResources("cactus_single.bmp").Width);
            Assert.Equal(58, Image.LoadImageFromResources("cactus_cluster.bmp").Height);
            Assert.Equal(60, Image.LoadImageFromResources("bird_0.bmp").Width);
            Assert.Equal(120, Image.LoadImageFromResources("cloud_0.bmp").Width);
            Assert.Equal(100, Image.LoadImageFromResources("sun.bmp").Width);
            Assert.Equal(480, Image.LoadImageFromResources("bg_desert.bmp").Width);
            Assert.Equal(80, Image.LoadImageFromResources("ground_tile.bmp").Width);
            Assert.Equal(20, Image.LoadImageFromResources("fx_dust.bmp").Width);
        }
    }
}
