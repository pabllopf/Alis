// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:EmptyGameTests.cs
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

namespace Alis.Sample.Empty.Test
{
    /// <summary>
    ///     Verifies the minimal base sample only exposes Start / Exit and a read-only health check.
    /// </summary>
    public class EmptyGameTests
    {
        /// <summary>Verifies the sample starts in a two-item Start / Exit menu.</summary>
        [Fact]
        public void NewGame_ShouldExposeOnlyStartAndExitMenu()
        {
            EmptyGame game = new EmptyGame();
            Assert.Equal(EmptyScreen.Menu, game.Screen);
            Assert.Equal(new[] { "Start", "Exit" }, game.MainMenu.Items);
            Assert.False(game.ExitRequested);
            Assert.Empty(game.Checks);
            Assert.False(game.AllSystemsOk);
        }

        /// <summary>Verifies Start switches to the health check screen and is idempotent.</summary>
        [Fact]
        public void Start_ShouldOpenReadOnlyHealthCheck()
        {
            EmptyGame game = new EmptyGame();
            game.Start();
            Assert.Equal(EmptyScreen.Running, game.Screen);
            game.Start();
            Assert.Equal(EmptyScreen.Running, game.Screen);
        }

        /// <summary>Verifies Exit requests application shutdown.</summary>
        [Fact]
        public void RequestExit_ShouldFlagShutdown()
        {
            EmptyGame game = new EmptyGame();
            game.RequestExit();
            Assert.True(game.ExitRequested);
        }

        /// <summary>Verifies system health rows are stored, updated and aggregated.</summary>
        [Fact]
        public void ReportSystem_ShouldStoreAndUpdateChecks()
        {
            EmptyGame game = new EmptyGame();
            game.ReportSystem("Graphics", true, "graphics manager");
            game.ReportSystem("Assets", false, "app.bmp missing");
            Assert.Equal(2, game.Checks.Count);
            Assert.False(game.AllSystemsOk);

            game.ReportSystem("Assets", true, "app.bmp loaded");
            Assert.Equal(2, game.Checks.Count);
            Assert.True(game.AllSystemsOk);

            game.ClearChecks();
            Assert.Empty(game.Checks);
            Assert.False(game.AllSystemsOk);
        }
    }
}
