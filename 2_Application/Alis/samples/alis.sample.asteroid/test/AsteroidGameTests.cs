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
    }
}
