// --------------------------------------------------------------------------
//  File:DifficultyCatalog.cs
//  Alis: MINESWEEPER EVOLUTION - centralized difficulty presets and mode rules
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;

namespace Alis.Sample.Minesweeper
{
    /// <summary>Single source of truth for difficulty values.</summary>
    public static class DifficultyCatalog
    {
        /// <summary>
        /// The description
        /// </summary>
        private static readonly DifficultyDefinition[] Definitions =
        {
            new DifficultyDefinition { Level = DifficultyLevel.Beginner, Name = "Beginner", ShortName = "BEGINNER", Width = 9, Height = 9, Mines = 10, TimeAttackSeconds = 60, ParTimeSeconds = 30, Description = "9 x 9 board with 10 mines. Ideal for learning the rules and chaining deductions." },
            new DifficultyDefinition { Level = DifficultyLevel.Intermediate, Name = "Intermediate", ShortName = "INTERMEDIATE", Width = 16, Height = 16, Mines = 40, TimeAttackSeconds = 180, ParTimeSeconds = 120, Description = "16 x 16 board with 40 mines. The classic balanced challenge." },
            new DifficultyDefinition { Level = DifficultyLevel.Expert, Name = "Expert", ShortName = "EXPERT", Width = 30, Height = 16, Mines = 99, TimeAttackSeconds = 480, ParTimeSeconds = 420, Description = "30 x 16 board with 99 mines. Dense patterns and tough endgames." },
            new DifficultyDefinition { Level = DifficultyLevel.Master, Name = "Master", ShortName = "MASTER", Width = 30, Height = 24, Mines = 180, TimeAttackSeconds = 900, ParTimeSeconds = 900, Description = "30 x 24 board with 180 mines. Large-scale deduction under pressure." },
            new DifficultyDefinition { Level = DifficultyLevel.Insane, Name = "Insane", ShortName = "INSANE", Width = 40, Height = 30, Mines = 300, TimeAttackSeconds = 1500, ParTimeSeconds = 1500, Description = "40 x 30 board with 300 mines. The ultimate Minesweeper test." }
        };

        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyList<DifficultyDefinition> All => Definitions;

        /// <summary>
        /// Gets the level
        /// </summary>
        /// <param name="level">The level</param>
        /// <returns>The difficulty definition</returns>
        public static DifficultyDefinition Get(DifficultyLevel level)
        {
            int i = (int)level;
            if (i < 0 || i >= Definitions.Length)
                return new DifficultyDefinition { Level = DifficultyLevel.Custom, Name = "Custom", ShortName = "CUSTOM", Width = 12, Height = 12, Mines = 24, TimeAttackSeconds = 240, ParTimeSeconds = 180, Description = "User-defined board." };
            return Definitions[i];
        }

        /// <summary>
        /// Customs the config
        /// </summary>
        /// <param name="config">The config</param>
        /// <returns>The difficulty definition</returns>
        public static DifficultyDefinition Custom(BoardConfig config)
        {
            return new DifficultyDefinition
            {
                Level = DifficultyLevel.Custom, Name = "Custom", ShortName = "CUSTOM",
                Width = config.Width, Height = config.Height, Mines = config.Mines,
                TimeAttackSeconds = Math.Max(30, config.CellCount / 3), ParTimeSeconds = Math.Max(20, (int)(config.CellCount * 0.18)),
                Description = "Custom " + config.Signature + " board."
            };
        }

        /// <summary>
        /// Names the level
        /// </summary>
        /// <param name="level">The level</param>
        /// <returns>The string</returns>
        public static string Name(DifficultyLevel level) => Get(level).Name;

        /// <summary>
        /// Modes the name using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        public static string ModeName(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Classic: return "Classic";
                case GameMode.TimeAttack: return "Time Attack";
                case GameMode.Survival: return "Survival";
                case GameMode.Hardcore: return "Hardcore";
                case GameMode.DailyChallenge: return "Daily Challenge";
                default: return "Custom";
            }
        }

        /// <summary>
        /// Modes the description using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        public static string ModeDescription(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Classic:
                    return "The traditional rules with a safe first click, flags, optional question marks and zero time pressure.";
                case GameMode.TimeAttack:
                    return "Race a countdown clock based on the difficulty. Hints add a configurable penalty and best times enter the leaderboard.";
                case GameMode.Survival:
                    return "Clear the board to advance a level. Every level grows the board, adds mines and tightens the clock. Progress continues until a mine or timeout ends the run.";
                case GameMode.Hardcore:
                    return "Enlarged, denser boards with no question marks, no hints and strict rules. Only pure deduction keeps you alive.";
                case GameMode.DailyChallenge:
                    return "A deterministic board generated from today's UTC date. Everyone with the same date and difficulty receives the same mine layout. Hints are disabled.";
                default:
                    return "Configure width, height, mines, first-click neighborhood protection, optional question marks, no-guessing generation and a seed.";
            }
        }
    }

    /// <summary>Mode-specific configuration and rule helpers.</summary>
    public static class ModeRules
    {
        /// <summary>
        /// The max survival level
        /// </summary>
        public const int MaxSurvivalLevel = 40;
        /// <summary>
        /// The max board width
        /// </summary>
        public const int MaxBoardWidth = 40;
        /// <summary>
        /// The max board height
        /// </summary>
        public const int MaxBoardHeight = 30;
        /// <summary>
        /// The max no guess attempts
        /// </summary>
        public const int MaxNoGuessAttempts = 20;

        /// <summary>
        /// Allowses the hints using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The bool</returns>
        public static bool AllowsHints(GameMode mode) => mode != GameMode.Hardcore && mode != GameMode.DailyChallenge;

        /// <summary>
        /// Allowses the question marks using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <param name="settingEnabled">The setting enabled</param>
        /// <returns>The bool</returns>
        public static bool AllowsQuestionMarks(GameMode mode, bool settingEnabled) => mode != GameMode.Hardcore && settingEnabled;

        /// <summary>
        /// Ises the competitive no assist using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The bool</returns>
        public static bool IsCompetitiveNoAssist(GameMode mode) => mode == GameMode.Hardcore || mode == GameMode.DailyChallenge;

        /// <summary>
        /// Builds the config using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <param name="difficulty">The difficulty</param>
        /// <param name="customConfig">The custom config</param>
        /// <param name="questionMarksSetting">The question marks setting</param>
        /// <param name="preferNoGuessing">The prefer no guessing</param>
        /// <returns>The cfg</returns>
        public static BoardConfig BuildConfig(GameMode mode, DifficultyLevel difficulty, BoardConfig customConfig, bool questionMarksSetting, bool preferNoGuessing)
        {
            DifficultyDefinition def = DifficultyCatalog.Get(difficulty);
            if (mode == GameMode.Custom)
            {
                BoardConfig cfg = customConfig != null ? customConfig.Clone() : def.ToConfig();
                cfg.ProtectNeighbors = customConfig != null && customConfig.ProtectNeighbors;
                cfg.NoGuessing = customConfig != null && customConfig.NoGuessing;
                cfg.AllowQuestionMarks = customConfig != null ? customConfig.AllowQuestionMarks : questionMarksSetting;
                return cfg;
            }
            if (mode == GameMode.DailyChallenge)
            {
                BoardConfig daily = def.ToConfig();
                daily.AllowQuestionMarks = true;
                daily.ProtectNeighbors = true;
                daily.NoGuessing = false;
                return daily;
            }
            if (mode == GameMode.Hardcore) return HardcoreConfig(def, questionMarksSetting);
            if (mode == GameMode.Survival) return SurvivalConfig(def, 1, questionMarksSetting);
            BoardConfig cfg2 = def.ToConfig();
            cfg2.AllowQuestionMarks = questionMarksSetting;
            cfg2.NoGuessing = preferNoGuessing && (mode == GameMode.Classic || mode == GameMode.TimeAttack);
            return cfg2;
        }

        /// <summary>
        /// Hardcores the config using the specified def
        /// </summary>
        /// <param name="def">The def</param>
        /// <param name="questionMarksSetting">The question marks setting</param>
        /// <returns>The board config</returns>
        public static BoardConfig HardcoreConfig(DifficultyDefinition def, bool questionMarksSetting)
        {
            BoardConfig baseCfg = def.ToConfig();
            int width = Math.Min(MaxBoardWidth, Math.Max(4, baseCfg.Width + 4));
            int height = Math.Min(MaxBoardHeight, Math.Max(4, baseCfg.Height + 4));
            int cells = width * height;
            double density = Math.Min(0.42, baseCfg.Density + 0.06);
            int mines = Math.Min(cells - 1, Math.Max(baseCfg.Mines + 4, (int)Math.Ceiling(cells * density)));
            return new BoardConfig { Width = width, Height = height, Mines = mines, ProtectNeighbors = true, AllowQuestionMarks = false, NoGuessing = false };
        }

        /// <summary>
        /// Survivals the config using the specified def
        /// </summary>
        /// <param name="def">The def</param>
        /// <param name="level">The level</param>
        /// <param name="questionMarksSetting">The question marks setting</param>
        /// <returns>The board config</returns>
        public static BoardConfig SurvivalConfig(DifficultyDefinition def, int level, bool questionMarksSetting = true)
        {
            level = Math.Max(1, level);
            int width = Math.Min(MaxBoardWidth, Math.Max(4, def.Width + (level - 1) * 2));
            int height = Math.Min(MaxBoardHeight, Math.Max(4, def.Height + (level - 1)));
            int cells = width * height;
            int mines = Math.Min(cells - 1, def.Mines + (level - 1) * (Math.Max(2, def.Mines / 10) + 2));
            return new BoardConfig { Width = width, Height = height, Mines = mines, ProtectNeighbors = true, AllowQuestionMarks = questionMarksSetting, NoGuessing = false };
        }

        /// <summary>
        /// Times the limit seconds using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <param name="def">The def</param>
        /// <param name="survivalLevel">The survival level</param>
        /// <returns>The int</returns>
        public static int TimeLimitSeconds(GameMode mode, DifficultyDefinition def, int survivalLevel)
        {
            if (mode == GameMode.TimeAttack) return Math.Max(10, def.TimeAttackSeconds);
            if (mode == GameMode.Survival) return Math.Max(35, def.TimeAttackSeconds / 2 + 20 - (Math.Max(1, survivalLevel) - 1) * 4);
            return 0;
        }

        /// <summary>
        /// Pars the time seconds using the specified config
        /// </summary>
        /// <param name="config">The config</param>
        /// <param name="difficulty">The difficulty</param>
        /// <returns>The int</returns>
        public static int ParTimeSeconds(BoardConfig config, DifficultyLevel difficulty)
        {
            if (difficulty == DifficultyLevel.Custom || config == null)
                return config == null ? 180 : Math.Max(20, (int)Math.Round(config.CellCount * 0.16));
            return DifficultyCatalog.Get(difficulty).ParTimeSeconds;
        }

        /// <summary>
        /// Buckets the key using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <param name="difficulty">The difficulty</param>
        /// <param name="config">The config</param>
        /// <returns>The string</returns>
        public static string BucketKey(GameMode mode, DifficultyLevel difficulty, BoardConfig config)
        {
            if (mode == GameMode.Custom || difficulty == DifficultyLevel.Custom)
                return "Custom|" + (config != null ? config.Signature : "9x9/10");
            return mode + "|" + difficulty;
        }

        /// <summary>
        /// Buckets the label using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>The string</returns>
        public static string BucketLabel(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            string[] parts = key.Split('|');
            if (parts.Length != 2) return key;
            if (parts[0] == "Custom") return "Custom " + parts[1];
            GameMode mode = Enum.TryParse(parts[0], out GameMode m) ? m : GameMode.Classic;
            DifficultyLevel diff = Enum.TryParse(parts[1], out DifficultyLevel d) ? d : DifficultyLevel.Beginner;
            return DifficultyCatalog.ModeName(mode) + " / " + DifficultyCatalog.Name(diff);
        }
    }

    /// <summary>Deterministic date seed and random seed helpers.</summary>
    public static class SeedService
    {
        /// <summary>
        /// The counter
        /// </summary>
        private static long _counter;
        /// <summary>
        /// The sync
        /// </summary>
        private static readonly object Sync = new object();

        /// <summary>
        /// Dailies the key using the specified utc date
        /// </summary>
        /// <param name="utcDate">The utc date</param>
        /// <returns>The string</returns>
        public static string DailyKey(DateTime utcDate) => utcDate.ToUniversalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>FNV-1a hash of the UTC date key: identical date => identical seed on every platform.</summary>
        public static ulong DailySeed(DateTime utcDate)
        {
            string key = DailyKey(utcDate);
            ulong hash = 14695981039346656037UL;
            for (int i = 0; i < key.Length; i++)
            {
                hash ^= key[i];
                hash *= 1099511628211UL;
            }
            return hash;
        }

        /// <summary>
        /// Dailies the seed using the specified utc date
        /// </summary>
        /// <param name="utcDate">The utc date</param>
        /// <param name="difficulty">The difficulty</param>
        /// <returns>The ulong</returns>
        public static ulong DailySeed(DateTime utcDate, DifficultyLevel difficulty)
        {
            ulong baseSeed = DailySeed(utcDate);
            return Mix(baseSeed, (ulong)((int)difficulty + 1) * 0x9E3779B97F4A7C15UL);
        }

        /// <summary>
        /// News the seed
        /// </summary>
        /// <returns>The ulong</returns>
        public static ulong NewSeed()
        {
            lock (Sync)
            {
                _counter++;
                ulong ticks = (ulong)DateTime.UtcNow.Ticks;
                return Mix(ticks, (ulong)_counter * 0x9E3779B97F4A7C15UL);
            }
        }

        /// <summary>
        /// Mixes the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The ulong</returns>
        public static ulong Mix(ulong a, ulong b)
        {
            ulong z = a ^ (b + 0x9E3779B97F4A7C15UL + (a << 6) + (a >> 2));
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
