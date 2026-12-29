// --------------------------------------------------------------------------
//  File:GameConfiguration.cs
//  Alis: MINESWEEPER EVOLUTION - application coordinator for saves, stats, records, daily results and continue
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Minesweeper
{
    /// <summary>Coordinates persistence and progression updates outside the board rules.</summary>
    public sealed class GameConfiguration
    {
        public readonly string Directory;
        public MinesweeperSaveData Data;
        public string LastError = string.Empty;
        public readonly List<string> LastUnlocked = new List<string>();

        public GameConfiguration(string directory = null)
        {
            Directory = string.IsNullOrWhiteSpace(directory) ? MinesweeperSaveSystem.GetDefaultDirectory() : directory;
            Data = MinesweeperSaveSystem.Load(Directory, out string error);
            if (!string.IsNullOrEmpty(error) && error != "No save file.") LastError = error;
        }

        public MinesweeperSettings Settings => Data.Settings;
        public bool HasContinue => Data.ContinueSnapshot != null;

        public bool Save()
        {
            bool ok = MinesweeperSaveSystem.Save(Directory, Data, out string error);
            LastError = error;
            return ok;
        }

        public void Reload()
        {
            Data = MinesweeperSaveSystem.Load(Directory, out string error);
            LastError = string.IsNullOrEmpty(error) || error == "No save file." ? string.Empty : error;
        }

        /// <summary>Records a finished run exactly once and evaluates real achievement conditions.</summary>
        public List<string> RecordFinishedSession(GameSession session)
        {
            List<string> unlocked = new List<string>();
            LastUnlocked.Clear();
            if (session == null || !session.IsFinished || session.StatsRecorded) return unlocked;
            session.StatsRecorded = true;
            SessionOutcome outcome = session.CreateOutcome();
            UpdateStats(Data.Overall, outcome);
            UpdateStats(Data.GetBucket(session.BucketKey), outcome);

            HistoryEntry history = new HistoryEntry
            {
                Mode = outcome.Mode, Difficulty = outcome.Difficulty, BoardLabel = outcome.BoardLabel, Won = outcome.Won,
                Reason = outcome.Reason, TimeSeconds = outcome.TimeSeconds, Mines = outcome.Mines,
                FlagsPlaced = outcome.FlagsPlaced, Mistakes = outcome.Mistakes, Seed = outcome.Seed,
                DateUtc = DateTime.UtcNow, DailyKey = outcome.DailyKey, SurvivalLevel = outcome.SurvivalLevel,
                LevelsCleared = outcome.LevelsCleared, HintsUsed = outcome.HintsUsed, Perfect = outcome.Perfect
            };
            Data.History.Add(history);
            while (Data.History.Count > 100) Data.History.RemoveAt(0);

            if (outcome.Won)
            {
                Data.Leaderboard.Add(new ScoreEntry
                {
                    Mode = outcome.Mode, Difficulty = outcome.Difficulty, BoardLabel = outcome.BoardLabel,
                    TimeSeconds = outcome.TimeSeconds, Seed = outcome.Seed, DateUtc = history.DateUtc, HintsUsed = outcome.HintsUsed
                });
                Data.Leaderboard.Sort((a, b) => a.TimeSeconds.CompareTo(b.TimeSeconds));
                while (Data.Leaderboard.Count > 50) Data.Leaderboard.RemoveAt(Data.Leaderboard.Count - 1);
            }

            if (outcome.Mode == GameMode.DailyChallenge && !string.IsNullOrEmpty(outcome.DailyKey))
            {
                string key = DailyRecordKey(outcome.DailyKey, session.Difficulty);
                if (!Data.Daily.TryGetValue(key, out DailyRecord record))
                {
                    record = new DailyRecord
                    {
                        Key = key, DateKey = outcome.DailyKey, Difficulty = session.Difficulty,
                        BoardLabel = outcome.BoardLabel, Seed = outcome.Seed, BestTime = -1.0
                    };
                    Data.Daily[key] = record;
                }
                record.Attempts++;
                if (outcome.Won)
                {
                    record.Completed = true;
                    if (record.BestTime < 0 || outcome.TimeSeconds < record.BestTime) record.BestTime = outcome.TimeSeconds;
                }
            }

            unlocked.AddRange(AchievementCatalog.Evaluate(Data, session, outcome));
            LastUnlocked.AddRange(unlocked);
            Save();
            return unlocked;
        }

        private static void UpdateStats(PlayerStats stats, SessionOutcome outcome)
        {
            stats.GamesPlayed++;
            if (outcome.Won)
            {
                stats.Wins++;
                stats.CurrentStreak++;
                if (stats.CurrentStreak > stats.BestStreak) stats.BestStreak = stats.CurrentStreak;
                if (stats.BestTime < 0.0 || outcome.TimeSeconds < stats.BestTime) stats.BestTime = outcome.TimeSeconds;
                if (outcome.Perfect) stats.PerfectGames++;
            }
            else
            {
                stats.Losses++;
                stats.CurrentStreak = 0;
            }
            stats.TotalTime += Math.Max(0.0, outcome.TimeSeconds);
            stats.MaxMinesIdentified = Math.Max(stats.MaxMinesIdentified, outcome.Won ? outcome.Mines : outcome.CorrectFlags);
            stats.FlagsPlaced += Math.Max(0, outcome.FlagsPlaced);
            stats.Mistakes += Math.Max(0, outcome.Mistakes);
            if (outcome.Mode == GameMode.Survival)
                stats.BestSurvivalLevel = Math.Max(stats.BestSurvivalLevel, outcome.SurvivalLevel);
        }

        public static string DailyRecordKey(string dateKey, DifficultyLevel difficulty) => dateKey + "|" + (int)difficulty;

        public DailyRecord GetDailyRecord(DateTime utcDate, DifficultyLevel difficulty)
        {
            Data.Daily.TryGetValue(DailyRecordKey(SeedService.DailyKey(utcDate), difficulty), out DailyRecord record);
            return record;
        }

        public bool SaveContinue(GameSession session)
        {
            if (session == null || session.IsFinished) { LastError = "Only unfinished games can be continued."; return false; }
            Data.ContinueSnapshot = session.CreateSnapshot();
            return Save();
        }

        public bool TryLoadContinue(out GameSession session)
        {
            session = null;
            if (Data.ContinueSnapshot == null) { LastError = "No saved game to continue."; return false; }
            bool ok = GameSession.TryRestore(Data.ContinueSnapshot, out session, out string error);
            LastError = error;
            return ok;
        }

        public void DeleteContinue()
        {
            Data.ContinueSnapshot = null;
            Save();
        }
    }
}
