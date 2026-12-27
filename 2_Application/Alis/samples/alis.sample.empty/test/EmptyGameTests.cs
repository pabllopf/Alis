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
    ///     Verifies the starter sample menus, movement, pickups, hazards and pause behavior.
    /// </summary>
    public class EmptyGameTests
    {
        /// <summary>Verifies menu and fresh run defaults.</summary>
        [Fact]
        public void NewGame_ShouldStartInMenuAndRunHasFullLives()
        {
            EmptyGame game = new EmptyGame();
            Assert.Equal(EmptyScreen.Menu, game.Screen);
            Assert.Equal(new[] { "Play", "Quit" }, game.MainMenu.Items);
            game.StartGame();
            Assert.Equal(EmptyScreen.Playing, game.Screen);
            Assert.Equal(EmptyGame.InitialLives, game.Lives);
        }

        /// <summary>Verifies horizontal movement clamps inside the playfield.</summary>
        [Fact]
        public void Update_Movement_ShouldClampInsidePlayfield()
        {
            EmptyGame game = new EmptyGame();
            game.StartGame();
            for (int i = 0; i < 40; i++)
            {
                game.Update(0.1f, true, false);
            }

            Assert.Equal(EmptyGame.PlayerSize * 0.5f, game.PlayerX, 3);
            for (int i = 0; i < 40; i++)
            {
                game.Update(0.1f, false, true);
            }

            Assert.Equal(EmptyGame.DesignWidth - EmptyGame.PlayerSize * 0.5f, game.PlayerX, 3);
        }

        /// <summary>Verifies stars award points and hazards remove lives.</summary>
        [Fact]
        public void Update_Items_ShouldScoreAndDamagePlayer()
        {
            EmptyGame game = new EmptyGame();
            game.StartGame();
            game.SpawnItem(game.PlayerX, EmptyGame.PlayerY, 0f, true);
            game.Update(0.016f, false, false);
            Assert.Equal(EmptyGame.StarPoints, game.Score);

            for (int i = 0; i < EmptyGame.InitialLives; i++)
            {
                game.SpawnItem(game.PlayerX, EmptyGame.PlayerY, 0f, false);
                game.Update(0.016f, false, false);
            }

            Assert.Equal(0, game.Lives);
            Assert.Equal(EmptyScreen.GameOver, game.Screen);
        }

        /// <summary>Verifies pause and resume transitions.</summary>
        [Fact]
        public void PauseResumeAndMenu_ShouldWork()
        {
            EmptyGame game = new EmptyGame();
            game.StartGame();
            game.Pause();
            Assert.Equal(EmptyScreen.Paused, game.Screen);
            game.Resume();
            Assert.Equal(EmptyScreen.Playing, game.Screen);
            game.ReturnToMenu();
            Assert.Equal(EmptyScreen.Menu, game.Screen);
        }
    }
}
