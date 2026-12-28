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

using System;
using Alis.Core.Graphic;
using Xunit;

namespace Alis.Sample.Egg.Test
{
    /// <summary>
    ///     Verifies Egg cooking flow, pan heat, doneness scoring, rounds and records.
    /// </summary>
    public class EggGameTests
    {
        /// <summary>Verifies menu and run startup defaults.</summary>
        [Fact]
        public void StartGame_ShouldOpenEggSelection()
        {
            EggGame game = new EggGame();
            Assert.Equal(EggScreen.Menu, game.Screen);
            Assert.Equal(new[] { "Play", "Quit" }, game.MainMenu.Items);
            game.StartGame();
            Assert.Equal(EggScreen.ChoosingEgg, game.Screen);
            Assert.Equal(EggGame.InitialLives, game.Lives);
            Assert.Equal(0, game.Score);
            Assert.Equal(0, game.BestScore);
            Assert.Equal(1, game.Round);
            Assert.Equal(60, game.RoundGoal);
            Assert.Equal(EggType.Classic, game.SelectedType);
            Assert.Equal(4, EggGame.EggTypes.Count);
        }

        /// <summary>Verifies egg selection and alignment before cracking.</summary>
        [Fact]
        public void SelectAndCrack_ShouldRequireAlignedPan()
        {
            EggGame game = new EggGame();
            game.StartGame();
            Assert.True(game.SelectEgg(EggType.Duck));
            Assert.Equal(EggScreen.Cracking, game.Screen);
            Assert.Equal(EggType.Duck, game.SelectedType);

            game.SetPanForTest(300f, EggGame.BurnerY);
            Assert.False(game.IsPanUnderEgg);
            Assert.False(game.CrackEgg());
            Assert.Equal(EggScreen.Cracking, game.Screen);

            game.SetPanForTest(EggGame.ThrowX, EggGame.BurnerY);
            Assert.True(game.IsPanUnderEgg);
            Assert.True(game.CrackEgg());
            Assert.Equal(EggScreen.Cooking, game.Screen);
            Assert.True(game.CrackGrace > 0f);
        }

        /// <summary>Verifies pan movement, heat falloff and cooking only over the burner.</summary>
        [Fact]
        public void Update_PanHeat_ShouldCookOnlyOverBurner()
        {
            EggGame game = new EggGame();
            game.StartGame();
            game.SelectEgg(EggType.Classic);
            game.SetPanForTest(EggGame.BurnerX, EggGame.BurnerY);
            game.CrackEgg();
            game.Update(EggGame.CrackGraceDuration + 0.01f, EggGame.BurnerX, EggGame.BurnerY);
            game.Update(0.5f, EggGame.BurnerX, EggGame.BurnerY);
            Assert.True(game.Doneness > 0f);
            Assert.True(game.Heat > 0.99f);

            float doneness = game.Doneness;
            game.SetPanForTest(220f, 580f);
            game.Update(0.5f, 220f, 580f);
            Assert.Equal(0f, game.Heat, 3);
            Assert.Equal(doneness, game.Doneness, 4);

            game.Update(0.2f, EggGame.BurnerX, EggGame.BurnerY);
            Assert.True(game.PanX > 220f);
            Assert.True(game.Heat > 0f);
        }

        /// <summary>Verifies serving a perfect egg awards points and advances to the next round.</summary>
        [Fact]
        public void ServePerfectEgg_ShouldScoreAndAdvanceRound()
        {
            EggGame game = new EggGame();
            game.StartGame();
            game.SelectEgg(EggType.Classic);
            game.SetPanForTest(EggGame.BurnerX, EggGame.BurnerY);
            game.CrackEgg();
            game.Update(EggGame.CrackGraceDuration + 0.01f, EggGame.BurnerX, EggGame.BurnerY);
            game.SetDonenessForTest(game.SelectedEgg.PerfectCenter);
            Assert.Equal(EggDoneness.Perfect, game.CurrentDoneness);
            Assert.True(game.ServeEgg());
            Assert.Equal(EggScreen.RoundResult, game.Screen);
            Assert.Equal(EggDoneness.Perfect, game.LastDoneness);
            Assert.Equal(115, game.LastPoints);
            Assert.True(game.LastRoundSuccess);
            Assert.Equal(115, game.Score);
            Assert.Equal(115, game.BestScore);
            Assert.True(game.BeatRecordThisRun);

            Assert.True(game.ContinueAfterRound());
            Assert.Equal(EggScreen.ChoosingEgg, game.Screen);
            Assert.Equal(2, game.Round);
            Assert.Equal(78, game.RoundGoal);
            Assert.Equal(115, game.Score);
            Assert.Equal(EggGame.InitialLives, game.Lives);
        }

        /// <summary>Verifies poor cooking fails the round, costs lives and eventually ends the run.</summary>
        [Fact]
        public void ServeBadEggs_ShouldLoseLivesAndEndRun()
        {
            EggGame game = new EggGame();
            game.StartGame();
            game.SelectEgg(EggType.Classic);
            game.SetPanForTest(EggGame.BurnerX, EggGame.BurnerY);
            game.CrackEgg();
            game.Update(EggGame.CrackGraceDuration + 0.01f, EggGame.BurnerX, EggGame.BurnerY);
            game.SetDonenessForTest(0.5f);
            Assert.Equal(EggDoneness.Undercooked, game.CurrentDoneness);
            Assert.True(game.ServeEgg());
            Assert.Equal(35, game.LastPoints);
            Assert.False(game.LastRoundSuccess);
            Assert.Equal(2, game.Lives);
            Assert.Equal(EggScreen.RoundResult, game.Screen);
            Assert.True(game.ContinueAfterRound());
            Assert.Equal(1, game.Round);
            Assert.Equal(EggScreen.ChoosingEgg, game.Screen);

            for (int attempt = 0; attempt < 2; attempt++)
            {
                game.SelectEgg(EggType.Classic);
                game.SetPanForTest(EggGame.BurnerX, EggGame.BurnerY);
                game.CrackEgg();
                game.Update(EggGame.CrackGraceDuration + 0.01f, EggGame.BurnerX, EggGame.BurnerY);
                game.SetDonenessForTest(0f);
                Assert.True(game.ServeEgg());
                if (game.Screen == EggScreen.RoundResult)
                {
                    game.ContinueAfterRound();
                }
            }

            Assert.Equal(EggScreen.GameOver, game.Screen);
            Assert.Equal(0, game.Lives);
            Assert.Equal(35, game.Score);
            Assert.Equal(35, game.BestScore);
        }

        /// <summary>Verifies leaving a delicate egg on the burner burns it automatically.</summary>
        [Fact]
        public void Update_Overcooking_ShouldBurnAndFailRound()
        {
            EggGame game = new EggGame();
            game.StartGame();
            game.SelectEgg(EggType.Quail);
            game.SetPanForTest(EggGame.BurnerX, EggGame.BurnerY);
            game.CrackEgg();
            game.Update(EggGame.CrackGraceDuration + 0.01f, EggGame.BurnerX, EggGame.BurnerY);
            for (int i = 0; i < 200 && game.Screen == EggScreen.Cooking; i++)
            {
                game.Update(0.1f, EggGame.BurnerX, EggGame.BurnerY);
            }

            Assert.Equal(EggScreen.RoundResult, game.Screen);
            Assert.Equal(EggDoneness.Burnt, game.LastDoneness);
            Assert.Equal(0, game.LastPoints);
            Assert.False(game.LastRoundSuccess);
            Assert.Equal(2, game.Lives);
        }

        /// <summary>Verifies each egg type exposes distinct scoring and doneness windows.</summary>
        [Fact]
        public void EggTypes_ShouldHaveDistinctDefinitions()
        {
            Assert.Equal(EggType.Classic, EggGame.EggTypes[0].Type);
            Assert.Equal(EggType.DoubleYolk, EggGame.EggTypes[1].Type);
            Assert.Equal(EggType.Duck, EggGame.EggTypes[2].Type);
            Assert.Equal(EggType.Quail, EggGame.EggTypes[3].Type);
            Assert.Equal(150, EggGame.EggTypes[1].BasePoints);
            Assert.True(EggGame.EggTypes[3].PerfectMax < EggGame.EggTypes[0].PerfectMax);
            Assert.True(EggGame.EggTypes[3].HeatRate > EggGame.EggTypes[2].HeatRate);
            Assert.Equal(0, EggGame.CalculatePoints(EggGame.EggTypes[0], EggDoneness.Burnt, 2f));
            Assert.Equal(100, EggGame.CalculatePoints(EggGame.EggTypes[0], EggDoneness.Perfect, 0.8f));
        }

        /// <summary>Verifies pause, resume and menu transitions.</summary>
        [Fact]
        public void PauseResumeAndMenu_ShouldWork()
        {
            EggGame game = new EggGame();
            game.StartGame();
            game.SelectEgg(EggType.Classic);
            game.Pause();
            Assert.Equal(EggScreen.Paused, game.Screen);
            game.Resume();
            Assert.Equal(EggScreen.Cracking, game.Screen);
            game.SetPanForTest(EggGame.BurnerX, EggGame.BurnerY);
            game.CrackEgg();
            game.Pause();
            Assert.Equal(EggScreen.Paused, game.Screen);
            game.Resume();
            Assert.Equal(EggScreen.Cooking, game.Screen);
            game.ReturnToMenu();
            Assert.Equal(EggScreen.Menu, game.Screen);
        }

        /// <summary>Verifies the new egg cooking sprites are embedded and decode with expected dimensions.</summary>
        [Fact]
        public void Sprites_ShouldDecodeFromAssetPack()
        {
            Image raw = Image.LoadImageFromResources("egg_classic_raw.bmp");
            Assert.Equal(88, raw.Width);
            Assert.Equal(112, raw.Height);
            Assert.True(Array.IndexOf(raw.Data, (byte) 0) >= 0);
            Image fried = Image.LoadImageFromResources("egg_classic_2.bmp");
            Assert.Equal(180, fried.Width);
            Assert.Equal(130, fried.Height);
            Assert.Equal(130, Image.LoadImageFromResources("egg_double_0.bmp").Height);
            Assert.Equal(280, Image.LoadImageFromResources("pan_top.bmp").Width);
            Assert.Equal(180, Image.LoadImageFromResources("pan_top.bmp").Height);
            Assert.Equal(480, Image.LoadImageFromResources("bg_kitchen.bmp").Width);
            Assert.Equal(220, Image.LoadImageFromResources("flame_0.bmp").Width);
            Assert.Equal(260, Image.LoadImageFromResources("plate.bmp").Width);
            Assert.Equal(32, Image.LoadImageFromResources("ui_heart.bmp").Width);
        }

        /// <summary>Verifies ingredient sprites exist and decode with transparency.</summary>
        [Fact]
        public void IngredientSprites_ShouldDecodeWithTransparency()
        {
            string[] names = { "ingredient_salt.bmp", "ingredient_pepper.bmp", "ingredient_chili.bmp", "ingredient_herb.bmp" };
            foreach (string name in names)
            {
                Image image = Image.LoadImageFromResources(name);
                Assert.Equal(32, image.Width);
                Assert.Equal(32, image.Height);
                Assert.Contains(image.Data, value => value == 0);
                Assert.Contains(image.Data, value => value > 0);
            }
        }

        /// <summary>Verifies chef orders rotate and describe their modifiers.</summary>
        [Fact]
        public void Orders_ShouldRotateAndDescribeModifiers()
        {
            Assert.Equal(EggOrder.Standard, EggGame.GetOrderForRound(1));
            Assert.Equal(EggOrder.Golden, EggGame.GetOrderForRound(2));
            Assert.Equal(EggOrder.Rush, EggGame.GetOrderForRound(3));
            Assert.Equal(EggOrder.Harvest, EggGame.GetOrderForRound(4));
            Assert.Equal(EggOrder.Standard, EggGame.GetOrderForRound(5));
            foreach (EggOrder order in Enum.GetValues(typeof(EggOrder)))
            {
                Assert.False(string.IsNullOrWhiteSpace(EggGame.GetOrderName(order)));
                Assert.False(string.IsNullOrWhiteSpace(EggGame.GetOrderDescription(order)));
            }

            EggGame game = new EggGame();
            game.StartGame();
            Assert.Equal(EggOrder.Standard, game.Order);
            Assert.Equal(8, game.IngredientBonusPerItem);
            game.SetOrderForTest(EggOrder.Harvest);
            Assert.Equal(20, game.IngredientBonusPerItem);
            Assert.False(game.HasTimeLimit);
            game.SetOrderForTest(EggOrder.Rush);
            Assert.True(game.HasTimeLimit);
            Assert.Equal(EggGame.RushTimeLimit, game.TimeRemaining);
        }

        /// <summary>Verifies perfect streaks and golden orders stack bonus points.</summary>
        [Fact]
        public void StreakAndGoldenOrder_ShouldStackBonusPoints()
        {
            EggGame game = new EggGame();
            game.StartGame();
            game.SelectEgg(EggType.Classic);
            game.SetPanForTest(EggGame.BurnerX, EggGame.BurnerY);
            Assert.True(game.CrackEgg());
            game.Update(EggGame.CrackGraceDuration + 0.01f, EggGame.BurnerX, EggGame.BurnerY);
            game.SetDonenessForTest(game.SelectedEgg.PerfectCenter);
            Assert.True(game.ServeEgg());
            Assert.Equal(115, game.LastBasePoints);
            Assert.Equal(0, game.LastBonus);
            Assert.Equal(115, game.LastPoints);
            Assert.Equal(1, game.Streak);
            Assert.Equal("A", game.LastGrade);

            Assert.True(game.ContinueAfterRound());
            Assert.Equal(2, game.Round);
            Assert.Equal(EggOrder.Golden, game.Order);
            Assert.True(game.SelectEgg(EggType.Classic));
            game.SetPanForTest(EggGame.BurnerX, EggGame.BurnerY);
            Assert.True(game.CrackEgg());
            game.Update(EggGame.CrackGraceDuration + 0.01f, EggGame.BurnerX, EggGame.BurnerY);
            game.SetDonenessForTest(game.SelectedEgg.PerfectCenter);
            Assert.True(game.ServeEgg());
            Assert.Equal(115, game.LastBasePoints);
            Assert.Equal(73, game.LastBonus);
            Assert.Equal(188, game.LastPoints);
            Assert.Equal(2, game.Streak);
            Assert.Equal(2, game.BestStreak);
            Assert.Equal("S", game.LastGrade);
            Assert.Equal(303, game.Score);
        }

        /// <summary>Verifies collected ingredients add standard and harvest bonuses.</summary>
        [Fact]
        public void Ingredients_ShouldBeCollectedByPanAndAddBonusPoints()
        {
            EggGame game = new EggGame();
            game.StartGame();
            game.SelectEgg(EggType.Classic);
            game.SetPanForTest(EggGame.BurnerX, EggGame.BurnerY);
            Assert.True(game.CrackEgg());
            game.Update(EggGame.CrackGraceDuration + 0.01f, EggGame.BurnerX, EggGame.BurnerY);
            game.AddIngredientForTest(EggIngredientKind.Chili);
            game.Update(0.016f, EggGame.BurnerX, EggGame.BurnerY);
            Assert.Equal(1, game.CollectedIngredients);
            Assert.Equal(EggIngredientKind.Chili, game.LastCollectedIngredient);
            Assert.Equal(1, game.CollectSerial);
            Assert.Empty(game.Ingredients);
            game.SetDonenessForTest(game.SelectedEgg.PerfectCenter);
            Assert.True(game.ServeEgg());
            Assert.Equal(8, game.LastBonus);
            Assert.Equal(123, game.LastPoints);
            Assert.Equal("A+", game.LastGrade);

            EggGame harvest = new EggGame();
            harvest.StartGame();
            harvest.SelectEgg(EggType.Classic);
            harvest.SetOrderForTest(EggOrder.Harvest);
            harvest.SetPanForTest(EggGame.BurnerX, EggGame.BurnerY);
            Assert.True(harvest.CrackEgg());
            harvest.Update(EggGame.CrackGraceDuration + 0.01f, EggGame.BurnerX, EggGame.BurnerY);
            harvest.AddIngredientForTest(EggIngredientKind.Herb);
            harvest.Update(0.016f, EggGame.BurnerX, EggGame.BurnerY);
            harvest.SetDonenessForTest(harvest.SelectedEgg.PerfectCenter);
            Assert.True(harvest.ServeEgg());
            Assert.Equal(20, harvest.LastBonus);
            Assert.Equal(135, harvest.LastPoints);
        }

        /// <summary>Verifies the rush order awards time bonus on perfect serves and fails on timeout.</summary>
        [Fact]
        public void RushOrder_ShouldAwardTimeBonusAndTimeoutWhenClockRunsOut()
        {
            EggGame game = new EggGame();
            game.StartGame();
            game.SelectEgg(EggType.Classic);
            game.SetOrderForTest(EggOrder.Rush);
            game.SetPanForTest(EggGame.BurnerX, EggGame.BurnerY);
            Assert.True(game.CrackEgg());
            game.Update(EggGame.CrackGraceDuration + 0.01f, EggGame.BurnerX, EggGame.BurnerY);
            game.Update(4f, EggGame.BurnerX, EggGame.BurnerY);
            Assert.True(game.TimeRemaining > 0f);
            game.SetDonenessForTest(game.SelectedEgg.PerfectCenter);
            Assert.True(game.ServeEgg());
            Assert.Equal(115, game.LastBasePoints);
            Assert.Equal(65, game.LastBonus);
            Assert.Equal(180, game.LastPoints);

            EggGame timeout = new EggGame();
            timeout.StartGame();
            timeout.SelectEgg(EggType.Classic);
            timeout.SetOrderForTest(EggOrder.Rush);
            timeout.SetPanForTest(EggGame.BurnerX, EggGame.BurnerY);
            Assert.True(timeout.CrackEgg());
            timeout.Update(EggGame.CrackGraceDuration + 0.01f, EggGame.BurnerX, EggGame.BurnerY);
            timeout.SetPanForTest(220f, 580f);
            for (int i = 0; i < 40 && timeout.Screen == EggScreen.Cooking; i++)
            {
                timeout.Update(0.5f, 220f, 580f);
            }

            Assert.Equal(EggScreen.RoundResult, timeout.Screen);
            Assert.True(timeout.TimedOut);
            Assert.Equal(EggDoneness.Burnt, timeout.LastDoneness);
            Assert.Equal(0, timeout.LastPoints);
            Assert.Equal(2, timeout.Lives);
            Assert.Equal(0f, timeout.TimeRemaining);
        }
    }
}
