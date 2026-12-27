// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:EggGameTests.cs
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

namespace Alis.Sample.Egg.Test
{
    /// <summary>
    ///     Verifies Egg catcher movement, item values, hazards and menu behavior.
    /// </summary>
    public class EggGameTests
    {
        /// <summary>Verifies menu and run startup defaults.</summary>
        [Fact]
        public void StartGame_ShouldInitializeRun()
        {
            EggGame game = new EggGame();
            Assert.Equal(EggScreen.Menu, game.Screen);
            Assert.Equal(new[] { "Play", "Quit" }, game.MainMenu.Items);
            game.StartGame();
            Assert.Equal(EggScreen.Playing, game.Screen);
            Assert.Equal(EggGame.InitialLives, game.Lives);
            Assert.Equal(0, game.Score);
        }

        /// <summary>Verifies pan movement clamps to the playfield bounds.</summary>
        [Fact]
        public void Update_Movement_ShouldClampPan()
        {
            EggGame game = new EggGame();
            game.StartGame();
            for (int i = 0; i < 60; i++)
            {
                game.Update(0.1f, true, false);
            }

            Assert.Equal(EggGame.PanWidth * 0.5f, game.PanX, 3);
            for (int i = 0; i < 60; i++)
            {
                game.Update(0.1f, false, true);
            }

            Assert.Equal(EggGame.DesignWidth - EggGame.PanWidth * 0.5f, game.PanX, 3);
        }

        /// <summary>Verifies each good item grants its configured score.</summary>
        [Fact]
        public void Update_CatchingGoodItems_ShouldScore()
        {
            EggGame game = new EggGame();
            game.StartGame();
            game.ClearItemsForTest();
            game.SpawnItem(game.PanX, EggGame.PanY, 0f, EggItemKind.Egg);
            game.Update(0.016f, false, false);
            Assert.Equal(10, game.Score);
            Assert.Equal(EggItemKind.Egg, game.LastCatch);

            game.SpawnItem(game.PanX, EggGame.PanY, 0f, EggItemKind.Yolk);
            game.Update(0.016f, false, false);
            Assert.Equal(35, game.Score);

            game.SpawnItem(game.PanX, EggGame.PanY, 0f, EggItemKind.White);
            game.Update(0.016f, false, false);
            Assert.Equal(40, game.Score);
        }

        /// <summary>Verifies catching glass costs lives and ends the run at zero.</summary>
        [Fact]
        public void Update_CatchingGlass_ShouldDamageAndGameOver()
        {
            EggGame game = new EggGame();
            game.StartGame();
            game.ClearItemsForTest();
            for (int i = 0; i < EggGame.InitialLives; i++)
            {
                game.SpawnItem(game.PanX, EggGame.PanY, 0f, EggItemKind.Glass);
                game.Update(0.016f, false, false);
            }

            Assert.Equal(0, game.Lives);
            Assert.Equal(EggScreen.GameOver, game.Screen);
            Assert.Equal(EggItemKind.Glass, game.LastCatch);
        }

        /// <summary>Verifies pause and resume behavior.</summary>
        [Fact]
        public void PauseResumeAndMenu_ShouldWork()
        {
            EggGame game = new EggGame();
            game.StartGame();
            game.Pause();
            Assert.Equal(EggScreen.Paused, game.Screen);
            game.Resume();
            Assert.Equal(EggScreen.Playing, game.Screen);
            game.ReturnToMenu();
            Assert.Equal(EggScreen.Menu, game.Screen);
        }
    }
}
