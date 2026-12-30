// --------------------------------------------------------------------------
//  File:Achievements.cs
//  Alis: MINESWEEPER EVOLUTION - achievement definitions and condition evaluation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.Minesweeper
{
    /// <summary>
    /// The achievement definition class
    /// </summary>
    public sealed class AchievementDefinition
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Title = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// Initializes a new instance of the <see cref="AchievementDefinition"/> class
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="title">The title</param>
        /// <param name="description">The description</param>
        public AchievementDefinition(string id, string title, string description) { Id = id; Title = title; Description = description; }
    }

    /// <summary>Every achievement is evaluated from real recorded outcomes; nothing is unlocked by UI clicks.</summary>
    public static class AchievementCatalog
    {
        /// <summary>
        /// The achievement definition
        /// </summary>
        private static readonly AchievementDefinition[] Definitions =
        {
            new AchievementDefinition("first_win", "First Win", "Win your first board."),
            new AchievementDefinition("perfect_sweep", "Perfect Sweep", "Win without placing an incorrect flag."),
            new AchievementDefinition("speed_demon", "Speed Demon", "Win a board at or below its par time."),
            new AchievementDefinition("expert_player", "Expert Player", "Win on Expert difficulty."),
            new AchievementDefinition("mine_master", "Mine Master", "Win on Master difficulty."),
            new AchievementDefinition("unstoppable", "Unstoppable", "Win ten consecutive games."),
            new AchievementDefinition("no_guessing", "No Guessing", "Win a proven no-guess board."),
            new AchievementDefinition("daily_champion", "Daily Champion", "Complete a Daily Challenge."),
            new AchievementDefinition("flag_artisan", "Flag Artisan", "Place one hundred flags across all games."),
            new AchievementDefinition("insane_legend", "Insane Legend", "Win on Insane difficulty.")
        };

        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyList<AchievementDefinition> All => Definitions;

        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The achievement definition</returns>
        public static AchievementDefinition Get(string id)
        {
            for (int i = 0; i < Definitions.Length; i++) if (Definitions[i].Id == id) return Definitions[i];
            return null;
        }

        /// <summary>
        /// Evaluates the data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="session">The session</param>
        /// <param name="outcome">The outcome</param>
        /// <returns>The unlocked</returns>
        public static List<string> Evaluate(MinesweeperSaveData data, GameSession session, SessionOutcome outcome)
        {
            List<string> unlocked = new List<string>();
            if (data == null || session == null || outcome == null) return unlocked;
            PlayerStats overall = data.Overall;
            if (outcome.Won && overall.Wins >= 1) Unlock(data, unlocked, "first_win");
            if (outcome.Won && outcome.WrongFlagPlacements == 0 && outcome.IncorrectFlags == 0) Unlock(data, unlocked, "perfect_sweep");
            if (outcome.Won && outcome.SpeedDemonEligible) Unlock(data, unlocked, "speed_demon");
            if (outcome.Won && outcome.Difficulty == DifficultyLevel.Expert) Unlock(data, unlocked, "expert_player");
            if (outcome.Won && outcome.Difficulty == DifficultyLevel.Master) Unlock(data, unlocked, "mine_master");
            if (overall.CurrentStreak >= 10) Unlock(data, unlocked, "unstoppable");
            if (outcome.Won && outcome.UsedNoGuessing && outcome.NoGuessProven) Unlock(data, unlocked, "no_guessing");
            if (outcome.Won && outcome.Mode == GameMode.DailyChallenge) Unlock(data, unlocked, "daily_champion");
            if (overall.FlagsPlaced >= 100) Unlock(data, unlocked, "flag_artisan");
            if (outcome.Won && outcome.Difficulty == DifficultyLevel.Insane) Unlock(data, unlocked, "insane_legend");
            return unlocked;
        }

        /// <summary>
        /// Unlocks the data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="unlocked">The unlocked</param>
        /// <param name="id">The id</param>
        private static void Unlock(MinesweeperSaveData data, List<string> unlocked, string id)
        {
            if (data.Achievements.Add(id)) unlocked.Add(id);
        }
    }
}
