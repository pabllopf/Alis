// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:RogueGameTests.cs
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

namespace Alis.Sample.Rogue.Test
{
    /// <summary>
    ///     Verifies Rogue floor layout, movement, combat, treasure, portals and menus.
    /// </summary>
    public class RogueGameTests
    {
        /// <summary>Verifies starting a run creates treasures and enemies.</summary>
        [Fact]
        public void StartGame_ShouldPopulateFloor()
        {
            RogueGame game = new RogueGame();
            Assert.Equal(RogueScreen.Menu, game.Screen);
            game.StartGame();
            Assert.Equal(RogueScreen.Playing, game.Screen);
            Assert.Equal(1, game.Level);
            Assert.NotEmpty(game.Treasures);
            Assert.NotEmpty(game.Enemies);
            Assert.False(game.ExitOpen);
        }

        /// <summary>Verifies walls block player movement.</summary>
        [Fact]
        public void Update_Movement_ShouldStayInsideWallBounds()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(RogueGame.BoardX + RogueGame.TileSize + 18f, RogueGame.BoardY + RogueGame.TileSize + 18f);
            for (int i = 0; i < 20; i++)
            {
                game.Update(0.05f, -1f, 0f);
            }

            Assert.True(game.PlayerX >= RogueGame.BoardX + RogueGame.TileSize);
            Assert.True(game.PlayerX > 0f);
        }

        /// <summary>Verifies melee attacks damage and defeat enemies.</summary>
        [Fact]
        public void Attack_ShouldDamageAndDefeatEnemy()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 400f);
            game.AddEnemyForTest(640f, 400f);
            Assert.True(game.Attack());
            Assert.Equal(1, game.Enemies[0].Health);
            game.Update(0.5f, 0f, 0f);
            Assert.True(game.Enemies[0].Health <= 1);
            Assert.True(game.Attack());
            Assert.False(game.Enemies[0].Alive);
            Assert.True(game.Score >= 35);
        }

        /// <summary>Verifies treasure collection opens the exit and advances floors.</summary>
        [Fact]
        public void Update_CollectTreasuresAndExit_ShouldAdvanceFloor()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            for (int i = 0; i < game.Treasures.Count; i++)
            {
                RogueTreasure treasure = game.Treasures[i];
                game.SetPlayerForTest(treasure.X, treasure.Y);
                game.Update(0.016f, 0f, 0f);
            }

            Assert.True(game.ExitOpen);
            Assert.Equal(game.TotalTreasures, game.CollectedTreasures);
            game.SetPlayerForTest(game.ExitX, game.ExitY);
            game.Update(0.016f, 0f, 0f);
            Assert.Equal(2, game.Level);
        }

        /// <summary>Verifies clearing the final floor opens victory.</summary>
        [Fact]
        public void Update_ClearFinalFloor_ShouldWin()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.SetLevelForTest(RogueGame.FinalLevel);
            game.ClearEnemiesForTest();
            for (int i = 0; i < game.Treasures.Count; i++)
            {
                RogueTreasure treasure = game.Treasures[i];
                game.SetPlayerForTest(treasure.X, treasure.Y);
                game.Update(0.016f, 0f, 0f);
            }

            game.SetPlayerForTest(game.ExitX, game.ExitY);
            game.Update(0.016f, 0f, 0f);
            Assert.Equal(RogueScreen.Victory, game.Screen);
        }

        /// <summary>Verifies enemy contact drains health and ends the run.</summary>
        [Fact]
        public void Update_EnemyContact_ShouldDamageAndGameOver()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            for (int i = 0; i < 4; i++)
            {
                game.SetPlayerForTest(600f, 400f);
                game.AddEnemyForTest(600f, 400f);
                game.Update(0.016f, 0f, 0f);
            }

            Assert.Equal(RogueScreen.GameOver, game.Screen);
            Assert.Equal(0, game.Health);
        }

        /// <summary>Verifies pause, resume and menu transitions.</summary>
        [Fact]
        public void PauseResumeAndMenu_ShouldWork()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.Pause();
            Assert.Equal(RogueScreen.Paused, game.Screen);
            game.Resume();
            Assert.Equal(RogueScreen.Playing, game.Screen);
            game.ReturnToMenu();
            Assert.Equal(RogueScreen.Menu, game.Screen);
        }
    }
}
