// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AsteroidGameTests.cs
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

namespace Alis.Sample.Asteroid.Test
{
    /// <summary>
    ///     Verifies Asteroids ship controls, weapons, splitting rocks, damage and menus.
    /// </summary>
    public class AsteroidGameTests
    {
        /// <summary>Verifies a fresh run starts with a wave and full lives.</summary>
        [Fact]
        public void StartGame_ShouldCreateWaveAndLives()
        {
            AsteroidGame game = new AsteroidGame();
            Assert.Equal(AsteroidScreen.Menu, game.Screen);
            game.StartGame();
            Assert.Equal(AsteroidScreen.Playing, game.Screen);
            Assert.Equal(AsteroidGame.InitialLives, game.Lives);
            Assert.Equal(1, game.Wave);
            Assert.NotEmpty(game.Asteroids);
        }

        /// <summary>Verifies firing spawns a bullet and respects the cooldown.</summary>
        [Fact]
        public void Fire_ShouldSpawnBulletWithCooldown()
        {
            AsteroidGame game = new AsteroidGame();
            game.StartGame();
            game.ClearFieldForTest();
            game.SetShipForTest(600f, 360f, 0f);
            Assert.True(game.Fire());
            Assert.Single(game.Bullets);
            Assert.True(game.Bullets[0].Vx > 0f);
            Assert.False(game.Fire());
        }

        /// <summary>Verifies bullets split large rocks and score points.</summary>
        [Fact]
        public void Update_BulletHit_ShouldSplitRockAndScore()
        {
            AsteroidGame game = new AsteroidGame();
            game.StartGame();
            game.ClearFieldForTest();
            game.SetShipForTest(600f, 360f, 0f);
            game.AddAsteroid(700f, 360f, 0f, 0f, 2);
            Assert.True(game.Fire());
            game.Update(0.1f, false, false, false);
            Assert.Equal(20, game.Score);
            Assert.Equal(2, game.Asteroids.Count);
            Assert.All(game.Asteroids, asteroid => Assert.Equal(1, asteroid.Tier));
            Assert.Equal(AsteroidEvent.Hit, game.LastEvent);
            Assert.Equal(700f, game.LastEventX, 3);
            Assert.Equal(360f, game.LastEventY, 3);
            Assert.Equal(92f, game.LastEventSize, 3);
        }

        /// <summary>Verifies rotation, thrust and wrapping keep the ship in bounds.</summary>
        [Fact]
        public void Update_ThrustAndWrap_ShouldMoveShip()
        {
            AsteroidGame game = new AsteroidGame();
            game.StartGame();
            game.ClearFieldForTest();
            game.SetShipForTest(400f, 360f, 0f);
            game.Update(0.1f, false, true, true);
            Assert.Equal(18.5f, game.ShipRotation, 3);
            Assert.True(game.ShipVx > 0f);
            Assert.True(game.ShipX > 400f);

            game.SetShipForTest(1279.5f, 360f, 0f);
            game.Update(0.1f, false, false, true);
            Assert.True(game.ShipX < 100f);
        }

        /// <summary>Verifies repeated ship collisions consume lives and end the run.</summary>
        [Fact]
        public void Update_ShipCollision_ShouldDamageAndGameOver()
        {
            AsteroidGame game = new AsteroidGame();
            game.StartGame();
            game.ClearFieldForTest();
            for (int i = 0; i < AsteroidGame.InitialLives; i++)
            {
                game.SetShipForTest(600f, 360f, 0f);
                game.AddAsteroid(600f, 360f, 0f, 0f, 2);
                game.Update(0.016f, false, false, false);
            }

            Assert.Equal(AsteroidScreen.GameOver, game.Screen);
            Assert.Equal(0, game.Lives);
            Assert.Equal(AsteroidEvent.Damage, game.LastEvent);
            Assert.Equal(600f, game.LastEventX, 3);
            Assert.Equal(360f, game.LastEventY, 3);
        }

        /// <summary>Verifies pause and resume transitions.</summary>
        [Fact]
        public void PauseResumeAndMenu_ShouldWork()
        {
            AsteroidGame game = new AsteroidGame();
            game.StartGame();
            game.Pause();
            Assert.Equal(AsteroidScreen.Paused, game.Screen);
            game.Resume();
            Assert.Equal(AsteroidScreen.Playing, game.Screen);
            game.ReturnToMenu();
            Assert.Equal(AsteroidScreen.Menu, game.Screen);
        }

        /// <summary>Verifies the new sprite set is embedded and decodes with the expected sizes and alpha.</summary>
        [Fact]
        public void Sprites_ShouldDecodeFromAssetPack()
        {
            Image ship = Image.LoadImageFromResources("ship_fighter.bmp");
            Assert.Equal(80, ship.Width);
            Assert.Equal(80, ship.Height);
            Assert.True(Array.IndexOf(ship.Data, (byte) 0) >= 0);
            Image asteroid = Image.LoadImageFromResources("asteroid_rock_0.bmp");
            Assert.Equal(96, asteroid.Width);
            Assert.Equal(96, asteroid.Height);
            Assert.Equal(96, Image.LoadImageFromResources("fx_explosion_0.bmp").Width);
            Assert.Equal(24, Image.LoadImageFromResources("bullet_plasma.bmp").Width);
            Assert.Equal(32, Image.LoadImageFromResources("fx_thrust_0.bmp").Width);
            Assert.Equal(128, Image.LoadImageFromResources("fx_shield.bmp").Width);
            Assert.Equal(480, Image.LoadImageFromResources("bg_nebula.bmp").Width);
            Assert.Equal(192, Image.LoadImageFromResources("bg_planet.bmp").Width);
            Assert.Equal(24, Image.LoadImageFromResources("star_bright.bmp").Width);
        }
    }
}
