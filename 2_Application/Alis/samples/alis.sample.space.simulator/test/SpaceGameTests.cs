// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SpaceGameTests.cs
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

namespace Alis.Sample.Space.Simulator.Test
{
    /// <summary>
    ///     Verifies Space Simulator flight, cargo, docking, asteroids and menus.
    /// </summary>
    public class SpaceGameTests
    {
        /// <summary>Verifies mission startup values.</summary>
        [Fact]
        public void StartGame_ShouldInitializeMission()
        {
            SpaceGame game = new SpaceGame();
            Assert.Equal(SpaceScreen.Menu, game.Screen);
            game.StartGame();
            Assert.Equal(SpaceScreen.Playing, game.Screen);
            Assert.Equal(3, game.Shields);
            Assert.Equal(100f, game.Fuel, 3);
            Assert.Equal(0, game.Deliveries);
        }

        /// <summary>Verifies thrust consumes fuel and accelerates the ship.</summary>
        [Fact]
        public void Update_Thrust_ShouldMoveAndConsumeFuel()
        {
            SpaceGame game = new SpaceGame();
            game.StartGame();
            game.ClearFieldForTest();
            game.SetShipForTest(400f, 400f, 0f);
            game.Update(0.1f, false, true, true);
            Assert.True(game.ShipRotation > 0f);
            Assert.True(game.ShipVx > 0f);
            Assert.True(game.Fuel < 100f);
        }

        /// <summary>Verifies collecting cargo and docking delivers and refuels.</summary>
        [Fact]
        public void Update_PickupAndDock_ShouldDeliverCargo()
        {
            SpaceGame game = new SpaceGame();
            game.StartGame();
            game.ClearFieldForTest();
            game.SetShipForTest(360f, 500f, 0f);
            game.AddCrystal(360f, 500f);
            game.Update(0.016f, false, false, false);
            Assert.Equal(1, game.Cargo);
            Assert.Equal(SpaceEvent.Pickup, game.LastEvent);

            game.SetShipForTest(SpaceGame.StationX, SpaceGame.StationY, 0f);
            game.Update(0.016f, false, false, false);
            Assert.Equal(1, game.Deliveries);
            Assert.Equal(0, game.Cargo);
            Assert.Equal(125, game.Score);
            Assert.Equal(SpaceEvent.Dock, game.LastEvent);
        }

        /// <summary>Verifies asteroid hits damage shields and end the mission.</summary>
        [Fact]
        public void Update_AsteroidCollision_ShouldDamageAndGameOver()
        {
            SpaceGame game = new SpaceGame();
            game.StartGame();
            game.ClearFieldForTest();
            for (int i = 0; i < 3; i++)
            {
                game.SetShipForTest(500f, 500f, 0f);
                game.AddAsteroid(500f, 500f, 50f);
                game.Update(0.016f, false, false, false);
            }

            Assert.Equal(0, game.Shields);
            Assert.Equal(SpaceScreen.GameOver, game.Screen);
        }

        /// <summary>Verifies five deliveries complete the mission.</summary>
        [Fact]
        public void Update_FiveDeliveries_ShouldWin()
        {
            SpaceGame game = new SpaceGame();
            game.StartGame();
            game.ClearFieldForTest();
            for (int i = 0; i < SpaceGame.TargetDeliveries; i++)
            {
                game.SetShipForTest(360f, 500f, 0f);
                game.AddCrystal(360f, 500f);
                game.Update(0.016f, false, false, false);
                game.SetShipForTest(SpaceGame.StationX, SpaceGame.StationY, 0f);
                game.Update(0.016f, false, false, false);
            }

            Assert.Equal(SpaceGame.TargetDeliveries, game.Deliveries);
            Assert.Equal(SpaceScreen.Victory, game.Screen);
        }

        /// <summary>Verifies pause, resume and menu transitions.</summary>
        [Fact]
        public void PauseResumeAndMenu_ShouldWork()
        {
            SpaceGame game = new SpaceGame();
            game.StartGame();
            game.Pause();
            Assert.Equal(SpaceScreen.Paused, game.Screen);
            game.Resume();
            Assert.Equal(SpaceScreen.Playing, game.Screen);
            game.ReturnToMenu();
            Assert.Equal(SpaceScreen.Menu, game.Screen);
        }
    }
}
