//  --------------------------------------------------------------------------
//  File:AiEconomyAndDifficultyTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Ai
{
    /// <summary>Tests AI difficulty profiles and the worker-based economic AI mode.</summary>
    public class AiEconomyAndDifficultyTests
    {
        /// <summary>
        /// Scripteds the ai using the specified difficulty
        /// </summary>
        /// <param name="difficulty">The difficulty</param>
        /// <returns>The ai config</returns>
        private static AiConfig ScriptedAi(string difficulty)
        {
            return new AiConfig
            {
                Owner = 1,
                IncomePerSecond = new Dictionary<string, float> { { "gold", 1f }, { "food", 1f }, { "wood", 1f } },
                Barracks = "persian_barracks",
                Composition = new List<string> { "persian_spearman" },
                MaxUnits = 10,
                Garrison = 1,
                WaveFirstSeconds = 1000f,
                WaveIntervalSeconds = 55f,
                WaveBaseSize = 2,
                WaveSizeGrowth = 1,
                RallyX = 35.5f,
                RallyY = 10f,
                Difficulty = difficulty
            };
        }

        /// <summary>Difficulty scales scripted income and the first wave delay.</summary>
        [Fact]
        public void ShouldScaleIncomeAndWaveDelayByDifficulty()
        {
            MissionDef easyMission = TestWorld.FlatMission(40, 30);
            easyMission.Ai = ScriptedAi("easy");
            MissionDef hardMission = TestWorld.FlatMission(40, 30);
            hardMission.Ai = ScriptedAi("hard");

            SimWorld easy = TestWorld.Create(easyMission);
            SimWorld hard = TestWorld.Create(hardMission);
            Assert.Equal(1250f, easy.Ai.NextWaveIn, 1);
            Assert.Equal(750f, hard.Ai.NextWaveIn, 1);

            float easyGoldStart = easy.Player(1).Gold;
            float hardGoldStart = hard.Player(1).Gold;
            TestWorld.Run(easy, 10f);
            TestWorld.Run(hard, 10f);

            Assert.Equal(7f, easy.Player(1).Gold - easyGoldStart, 1);
            Assert.Equal(13f, hard.Player(1).Gold - hardGoldStart, 1);
        }

        /// <summary>Economic AI trains workers, builds storage/food/gold/barracks and gathers without free income.</summary>
        [Fact]
        public void ShouldGrowEconomyWithWorkersAndNoMagicIncomeWhenEconomicModeIsEnabled()
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            mission.Ai = new AiConfig
            {
                Owner = 1,
                EconomicMode = true,
                Barracks = "persian_barracks",
                Composition = new List<string> { "persian_spearman" },
                MaxUnits = 8,
                Garrison = 1,
                WaveFirstSeconds = 1000f,
                WaveIntervalSeconds = 55f,
                WaveBaseSize = 2,
                WaveSizeGrowth = 1,
                RallyX = 35.5f,
                RallyY = 10f,
                Difficulty = "normal",
                IncomePerSecond = new Dictionary<string, float> { { "gold", 1000f }, { "wood", 1000f }, { "food", 1000f } }
            };
            SimWorld world = TestWorld.Create(mission);

            TestWorld.Run(world, 80f);

            Assert.True(TestWorld.CountUnits(world, 1, "persian_slave") >= 2, "AI must train workers at its main building.");
            Assert.NotNull(TestWorld.FindBuilding(world, 1, "persian_wood_storehouse"));
            Assert.NotNull(TestWorld.FindBuilding(world, 1, "persian_food_storehouse"));
            Assert.NotNull(TestWorld.FindBuilding(world, 1, "sheepfold"));
            Assert.NotNull(TestWorld.FindBuilding(world, 1, "persian_barracks"));
            Assert.True(world.Player(1).Gold < 700f, "Economic mode must not receive the scripted 1000 gold/s income.");
            Assert.True(world.Player(1).TotalWoodCollected > 0f || world.Player(1).TotalFoodCollected > 0f,
                "Workers must deliver real gathered resources.");
        }
    }
}
