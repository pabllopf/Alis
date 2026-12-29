// --------------------------------------------------------------------------
//  File:Achievements.cs
//  Alis: MINESWEEPER EVOLUTION - achievement definitions and condition evaluation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.Minesweeper
{
    public sealed class AchievementDefinition
    {
        public string Id = string.Empty;
        public string Title = string.Empty;
        public string Description = string.Empty;
        public AchievementDefinition(string id, string title, string description) { Id = id; Title = title; Description = description; }
    }

    /// <summary>Every achievement is evaluated from real recorded outcomes; nothing is unlocked by UI clicks.</summary>
    public static class AchievementCatalog
    {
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

        public static IReadOnlyList<AchievementDefinition> All => Definitions;

        public static AchievementDefinition Get(string id)
        {
            for (int i = 0; i < Definitions.Length; i++) if (Definitions[i].Id == id) return Definitions[i];
            return null;
        }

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

        private static void Unlock(MinesweeperSaveData data, List<string> unlocked, string id)
        {
            if (data.Achievements.Add(id)) unlocked.Add(id);
        }
    }
}
