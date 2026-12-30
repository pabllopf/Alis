// --------------------------------------------------------------------------
//  File:AchievementCatalog.cs
//  Alis: TETRIS BLOCK MASTER - achievement definitions backed by real run events
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Tetris
{
    /// <summary>
    /// The tetris achievement definition class
    /// </summary>
    public sealed class TetrisAchievementDefinition
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ConditionText = string.Empty;
        /// <summary>
        /// The badge
        /// </summary>
        public string Badge = "*";
        /// <summary>
        /// The 
        /// </summary>
        public Func<TetrisRunResult, bool> Condition = _ => false;
    }

    /// <summary>
    /// The tetris achievement catalog class
    /// </summary>
    public static class TetrisAchievementCatalog
    {
        /// <summary>
        /// The build
        /// </summary>
        public static readonly IReadOnlyList<TetrisAchievementDefinition> All = Build();
        /// <summary>
        /// The count
        /// </summary>
        public const int Count = 9;

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>A read only list of tetris achievement definition</returns>
        private static IReadOnlyList<TetrisAchievementDefinition> Build()
        {
            return new List<TetrisAchievementDefinition>
            {
                new TetrisAchievementDefinition
                {
                    Id = "first_line", Name = "First Line", Badge = "1",
                    Description = "Clear your very first line.", ConditionText = "Clear at least 1 line in a run.",
                    Condition = r => r.LinesCleared >= 1
                },
                new TetrisAchievementDefinition
                {
                    Id = "double_trouble", Name = "Double Trouble", Badge = "2",
                    Description = "Clear two lines with a single piece.", ConditionText = "Clear a double.",
                    Condition = r => r.ScoredDouble || r.DoubleLines > 0
                },
                new TetrisAchievementDefinition
                {
                    Id = "triple_master", Name = "Triple Master", Badge = "3",
                    Description = "Clear three lines with a single piece.", ConditionText = "Clear a triple.",
                    Condition = r => r.ScoredTriple || r.TripleLines > 0
                },
                new TetrisAchievementDefinition
                {
                    Id = "tetris_clear", Name = "Tetris!", Badge = "4",
                    Description = "Clear four lines with a single piece.", ConditionText = "Clear a Tetris.",
                    Condition = r => r.ScoredTetris || r.Tetrises > 0
                },
                new TetrisAchievementDefinition
                {
                    Id = "combo_master", Name = "Combo Master", Badge = "C",
                    Description = "Chain five consecutive line clears.", ConditionText = "Reach a combo chain of 5.",
                    Condition = r => r.MaxCombo >= 5
                },
                new TetrisAchievementDefinition
                {
                    Id = "spin_doctor", Name = "Spin Doctor", Badge = "T",
                    Description = "Perform a T-Spin rotation lock.", ConditionText = "Detect any T-Spin (Mini or full).",
                    Condition = r => r.UsedTSpin || r.TSpins > 0
                },
                new TetrisAchievementDefinition
                {
                    Id = "speed_runner", Name = "Speed Runner", Badge = "40",
                    Description = "Complete Sprint 40 Lines.", ConditionText = "Clear 40 lines in Sprint mode.",
                    Condition = r => r.Mode == GameMode.Sprint40 && r.Completed
                },
                new TetrisAchievementDefinition
                {
                    Id = "marathon_survivor", Name = "Marathon Survivor", Badge = "10",
                    Description = "Reach level 10 in Classic Marathon.", ConditionText = "Reach level 10 in Marathon.",
                    Condition = r => r.Mode == GameMode.Marathon && r.LevelReached >= 10
                },
                new TetrisAchievementDefinition
                {
                    Id = "perfect_clear", Name = "Perfect Clear", Badge = "PC",
                    Description = "Empty the entire board with a line clear.", ConditionText = "Clear every block from the board.",
                    Condition = r => r.HadPerfectClear || r.PerfectClears > 0
                }
            };
        }

        /// <summary>
        /// Finds the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The tetris achievement definition</returns>
        public static TetrisAchievementDefinition Find(string id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Id == id) return All[i];
            return null;
        }
    }
}
