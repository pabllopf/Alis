// --------------------------------------------------------------------------
//  File:MinesweeperSaveSystem.cs
//  Alis: MINESWEEPER EVOLUTION - validated persistence for settings, statistics, records, achievements and continue state
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Alis.Sample.Minesweeper
{
    /// <summary>
    /// The minesweeper settings class
    /// </summary>
    public sealed class MinesweeperSettings
    {
        /// <summary>
        /// The classic
        /// </summary>
        public VisualTheme Theme = VisualTheme.Classic;
        /// <summary>
        /// The music volume
        /// </summary>
        public int MusicVolume = 45;
        /// <summary>
        /// The sfx volume
        /// </summary>
        public int SfxVolume = 72;
        /// <summary>
        /// The normal
        /// </summary>
        public CellSizeOption CellSize = CellSizeOption.Normal;
        /// <summary>
        /// The animations
        /// </summary>
        public bool Animations = true;
        /// <summary>
        /// The particles
        /// </summary>
        public bool Particles = true;
        /// <summary>
        /// The interaction sounds
        /// </summary>
        public bool InteractionSounds = true;
        /// <summary>
        /// The confirm restart
        /// </summary>
        public bool ConfirmRestart = true;
        /// <summary>
        /// The question marks enabled
        /// </summary>
        public bool QuestionMarksEnabled = true;
        /// <summary>
        /// The reduced motion
        /// </summary>
        public bool ReducedMotion = false;
        /// <summary>
        /// The keyboard cursor
        /// </summary>
        public bool KeyboardCursor = true;
        /// <summary>
        /// The left handed mouse
        /// </summary>
        public bool LeftHandedMouse = false;
        /// <summary>
        /// The no guessing
        /// </summary>
        public bool NoGuessing = false;
        /// <summary>
        /// The time attack penalty seconds
        /// </summary>
        public int TimeAttackPenaltySeconds = 5;
        /// <summary>
        /// The show solver status
        /// </summary>
        public bool ShowSolverStatus = true;

        /// <summary>
        /// Gets the value of the cell pixels
        /// </summary>
        public int CellPixels
        {
            get
            {
                switch (CellSize)
                {
                    case CellSizeOption.Compact: return 24;
                    case CellSizeOption.Large: return 42;
                    default: return 32;
                }
            }
        }
    }

    /// <summary>Per-mode and per-difficulty statistics bucket.</summary>
    public sealed class PlayerStats
    {
        /// <summary>
        /// The games played
        /// </summary>
        public int GamesPlayed;
        /// <summary>
        /// The wins
        /// </summary>
        public int Wins;
        /// <summary>
        /// The losses
        /// </summary>
        public int Losses;
        /// <summary>
        /// The best time
        /// </summary>
        public double BestTime = -1.0;
        /// <summary>
        /// The total time
        /// </summary>
        public double TotalTime;
        /// <summary>
        /// The best streak
        /// </summary>
        public int BestStreak;
        /// <summary>
        /// The current streak
        /// </summary>
        public int CurrentStreak;
        /// <summary>
        /// The max mines identified
        /// </summary>
        public int MaxMinesIdentified;
        /// <summary>
        /// The flags placed
        /// </summary>
        public int FlagsPlaced;
        /// <summary>
        /// The mistakes
        /// </summary>
        public int Mistakes;
        /// <summary>
        /// The perfect games
        /// </summary>
        public int PerfectGames;
        /// <summary>
        /// The best survival level
        /// </summary>
        public int BestSurvivalLevel;
        /// <summary>
        /// Gets the value of the win rate
        /// </summary>
        public double WinRate => GamesPlayed <= 0 ? 0.0 : (Wins * 100.0) / GamesPlayed;
        /// <summary>
        /// Gets the value of the average time
        /// </summary>
        public double AverageTime => Wins <= 0 ? 0.0 : TotalTime / GamesPlayed;
    }

    /// <summary>
    /// The score entry class
    /// </summary>
    public sealed class ScoreEntry
    {
        /// <summary>
        /// The mode
        /// </summary>
        public GameMode Mode;
        /// <summary>
        /// The difficulty
        /// </summary>
        public DifficultyLevel Difficulty;
        /// <summary>
        /// The empty
        /// </summary>
        public string BoardLabel = string.Empty;
        /// <summary>
        /// The time seconds
        /// </summary>
        public double TimeSeconds;
        /// <summary>
        /// The seed
        /// </summary>
        public ulong Seed;
        /// <summary>
        /// The date utc
        /// </summary>
        public DateTime DateUtc;
        /// <summary>
        /// The hints used
        /// </summary>
        public int HintsUsed;
    }

    /// <summary>
    /// The history entry class
    /// </summary>
    public sealed class HistoryEntry
    {
        /// <summary>
        /// The mode
        /// </summary>
        public GameMode Mode;
        /// <summary>
        /// The difficulty
        /// </summary>
        public DifficultyLevel Difficulty;
        /// <summary>
        /// The empty
        /// </summary>
        public string BoardLabel = string.Empty;
        /// <summary>
        /// The won
        /// </summary>
        public bool Won;
        /// <summary>
        /// The reason
        /// </summary>
        public LossReason Reason;
        /// <summary>
        /// The time seconds
        /// </summary>
        public double TimeSeconds;
        /// <summary>
        /// The mines
        /// </summary>
        public int Mines;
        /// <summary>
        /// The flags placed
        /// </summary>
        public int FlagsPlaced;
        /// <summary>
        /// The mistakes
        /// </summary>
        public int Mistakes;
        /// <summary>
        /// The seed
        /// </summary>
        public ulong Seed;
        /// <summary>
        /// The date utc
        /// </summary>
        public DateTime DateUtc;
        /// <summary>
        /// The empty
        /// </summary>
        public string DailyKey = string.Empty;
        /// <summary>
        /// The survival level
        /// </summary>
        public int SurvivalLevel;
        /// <summary>
        /// The levels cleared
        /// </summary>
        public int LevelsCleared;
        /// <summary>
        /// The hints used
        /// </summary>
        public int HintsUsed;
        /// <summary>
        /// The perfect
        /// </summary>
        public bool Perfect;
    }

    /// <summary>
    /// The daily record class
    /// </summary>
    public sealed class DailyRecord
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Key = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string DateKey = string.Empty;
        /// <summary>
        /// The difficulty
        /// </summary>
        public DifficultyLevel Difficulty;
        /// <summary>
        /// The empty
        /// </summary>
        public string BoardLabel = string.Empty;
        /// <summary>
        /// The seed
        /// </summary>
        public ulong Seed;
        /// <summary>
        /// The attempts
        /// </summary>
        public int Attempts;
        /// <summary>
        /// The completed
        /// </summary>
        public bool Completed;
        /// <summary>
        /// The best time
        /// </summary>
        public double BestTime = -1.0;
    }

    /// <summary>
    /// The minesweeper save data class
    /// </summary>
    public sealed class MinesweeperSaveData
    {
        /// <summary>
        /// The minesweeper settings
        /// </summary>
        public MinesweeperSettings Settings = new MinesweeperSettings();
        /// <summary>
        /// The player stats
        /// </summary>
        public PlayerStats Overall = new PlayerStats();
        /// <summary>
        /// The ordinal
        /// </summary>
        public readonly Dictionary<string, PlayerStats> Buckets = new Dictionary<string, PlayerStats>(StringComparer.Ordinal);
        /// <summary>
        /// The ordinal
        /// </summary>
        public readonly HashSet<string> Achievements = new HashSet<string>(StringComparer.Ordinal);
        /// <summary>
        /// The score entry
        /// </summary>
        public readonly List<ScoreEntry> Leaderboard = new List<ScoreEntry>();
        /// <summary>
        /// The history entry
        /// </summary>
        public readonly List<HistoryEntry> History = new List<HistoryEntry>();
        /// <summary>
        /// The ordinal
        /// </summary>
        public readonly Dictionary<string, DailyRecord> Daily = new Dictionary<string, DailyRecord>(StringComparer.Ordinal);
        /// <summary>
        /// The continue snapshot
        /// </summary>
        public SessionSnapshot ContinueSnapshot;

        /// <summary>
        /// Gets the bucket using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>The stats</returns>
        public PlayerStats GetBucket(string key)
        {
            if (key == "Overall") return Overall;
            if (!Buckets.TryGetValue(key, out PlayerStats stats))
            {
                stats = new PlayerStats();
                Buckets[key] = stats;
            }
            return stats;
        }
    }

    /// <summary>
    /// The minesweeper save system class
    /// </summary>
    public static class MinesweeperSaveSystem
    {
        /// <summary>
        /// The header
        /// </summary>
        public const string Header = "MINESWEEPER_EVOLUTION_SAVE_V1";
        /// <summary>
        /// The file name
        /// </summary>
        private const string FileName = "minesweeper_evolution_v1.sav";
        /// <summary>
        /// The invariant culture
        /// </summary>
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>
        /// Gets the default directory
        /// </summary>
        /// <returns>The string</returns>
        public static string GetDefaultDirectory()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(root)) root = Path.GetTempPath();
            return Path.Combine(root, "MinesweeperEvolution", "Save");
        }

        /// <summary>
        /// Saves the path using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <returns>The string</returns>
        public static string SavePath(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) directory = GetDefaultDirectory();
            return Path.Combine(directory, FileName);
        }

        /// <summary>
        /// Bs the 64 using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string B64(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? string.Empty));
        /// <summary>
        /// Uns the b 64 using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string UnB64(string value) => Encoding.UTF8.GetString(Convert.FromBase64String(value ?? string.Empty));
        /// <summary>
        /// Bools the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string Bool(bool value) => value ? "1" : "0";
        /// <summary>
        /// Clamps the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The int</returns>
        private static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));

        /// <summary>
        /// Saves the directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="data">The data</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool Save(string directory, MinesweeperSaveData data, out string error)
        {
            error = string.Empty;
            try
            {
                if (data == null) { error = "No save data."; return false; }
                string path = SavePath(directory);
                string parent = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine(Header);
                MinesweeperSettings s = data.Settings ?? new MinesweeperSettings();
                sb.AppendLine("SETTINGS|" + (int)s.Theme + "|" + s.MusicVolume + "|" + s.SfxVolume + "|" + (int)s.CellSize + "|" +
                              Bool(s.Animations) + "|" + Bool(s.Particles) + "|" + Bool(s.InteractionSounds) + "|" +
                              Bool(s.ConfirmRestart) + "|" + Bool(s.QuestionMarksEnabled) + "|" + Bool(s.ReducedMotion) + "|" +
                              Bool(s.KeyboardCursor) + "|" + Bool(s.LeftHandedMouse) + "|" + Bool(s.NoGuessing) + "|" +
                              s.TimeAttackPenaltySeconds + "|" + Bool(s.ShowSolverStatus));
                WriteStats(sb, "Overall", data.Overall);
                foreach (KeyValuePair<string, PlayerStats> pair in data.Buckets) WriteStats(sb, pair.Key, pair.Value);
                foreach (string achievement in data.Achievements.OrderBy(a => a, StringComparer.Ordinal))
                    sb.AppendLine("ACHIEVEMENT|" + B64(achievement));
                foreach (ScoreEntry r in data.Leaderboard)
                    sb.AppendLine("RECORD|" + (int)r.Mode + "|" + (int)r.Difficulty + "|" + B64(r.BoardLabel) + "|" +
                                  r.TimeSeconds.ToString("R", Inv) + "|" + r.Seed + "|" + r.DateUtc.Ticks + "|" + r.HintsUsed);
                foreach (HistoryEntry h in data.History)
                    sb.AppendLine("HISTORY|" + (int)h.Mode + "|" + (int)h.Difficulty + "|" + B64(h.BoardLabel) + "|" + Bool(h.Won) + "|" +
                                  h.TimeSeconds.ToString("R", Inv) + "|" + h.Mines + "|" + h.FlagsPlaced + "|" + h.Mistakes + "|" +
                                  h.Seed + "|" + h.DateUtc.Ticks + "|" + B64(h.DailyKey) + "|" + h.SurvivalLevel + "|" + h.HintsUsed + "|" +
                                  Bool(h.Perfect) + "|" + h.LevelsCleared);
                foreach (DailyRecord d in data.Daily.Values)
                    sb.AppendLine("DAILY|" + B64(d.Key) + "|" + B64(d.DateKey) + "|" + (int)d.Difficulty + "|" + B64(d.BoardLabel) + "|" +
                                  d.Seed + "|" + d.Attempts + "|" + Bool(d.Completed) + "|" + d.BestTime.ToString("R", Inv));
                SessionSnapshot c = data.ContinueSnapshot;
                if (c != null)
                {
                    BoardConfig b = c.BaseConfig ?? new BoardConfig();
                    BoardConfig cfg = c.Config ?? new BoardConfig();
                    sb.AppendLine("CONTINUE|" + (int)c.Mode + "|" + (int)c.Difficulty + "|" + b.Width + "|" + b.Height + "|" + b.Mines + "|" +
                                  Bool(b.ProtectNeighbors) + "|" + Bool(b.AllowQuestionMarks) + "|" + Bool(b.NoGuessing) + "|" +
                                  cfg.Width + "|" + cfg.Height + "|" + cfg.Mines + "|" + Bool(cfg.ProtectNeighbors) + "|" +
                                  Bool(cfg.AllowQuestionMarks) + "|" + Bool(cfg.NoGuessing) + "|" + c.Seed + "|" + B64(c.DailyKey) + "|" +
                                  c.SurvivalLevel + "|" + c.LevelsCleared + "|" + c.ElapsedSeconds.ToString("R", Inv) + "|" +
                                  c.TimeRemaining.ToString("R", Inv) + "|" + c.PenaltySeconds.ToString("R", Inv) + "|" + Bool(c.HasTimeLimit) + "|" +
                                  c.HintsUsed + "|" + c.HintPenaltySeconds + "|" + c.FlagsPlacedTotal + "|" + c.WrongFlagPlacements + "|" +
                                  c.Mistakes + "|" + Bool(c.Generated) + "|" + (int)c.Status + "|" + (int)c.Reason + "|" + c.DetonatedIndex + "|" +
                                  c.FirstRevealIndex + "|" + c.MineBits + "|" + c.RevealedBits + "|" + c.MarkDigits + "|" +
                                  Bool(c.NoGuessProven) + "|" + c.NoGuessAttempts);
                }
                sb.AppendLine("END");
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
                return true;
            }
            catch (Exception ex) { error = "Save failed: " + ex.Message; return false; }
        }

        /// <summary>
        /// Writes the stats using the specified sb
        /// </summary>
        /// <param name="sb">The sb</param>
        /// <param name="key">The key</param>
        /// <param name="st">The st</param>
        private static void WriteStats(StringBuilder sb, string key, PlayerStats st)
        {
            sb.AppendLine("STAT|" + B64(key) + "|" + st.GamesPlayed + "|" + st.Wins + "|" + st.Losses + "|" +
                          st.BestTime.ToString("R", Inv) + "|" + st.TotalTime.ToString("R", Inv) + "|" + st.BestStreak + "|" +
                          st.CurrentStreak + "|" + st.MaxMinesIdentified + "|" + st.FlagsPlaced + "|" + st.Mistakes + "|" +
                          st.PerfectGames + "|" + st.BestSurvivalLevel);
        }

        /// <summary>
        /// Loads the directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="error">The error</param>
        /// <returns>The minesweeper save data</returns>
        public static MinesweeperSaveData Load(string directory, out string error)
        {
            error = string.Empty;
            string path = SavePath(directory);
            if (!File.Exists(path)) { error = "No save file."; return new MinesweeperSaveData(); }
            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                if (lines.Length == 0 || lines[0].Trim().Trim('\uFEFF') != Header)
                { error = "Unsupported or corrupted save header."; return new MinesweeperSaveData(); }
                MinesweeperSaveData data = new MinesweeperSaveData();
                bool ended = false;
                for (int li = 1; li < lines.Length; li++)
                {
                    string raw = lines[li];
                    if (string.IsNullOrWhiteSpace(raw)) continue;
                    string[] p = raw.Trim().Split('|');
                    switch (p[0])
                    {
                        case "SETTINGS":
                            if (p.Length >= 16)
                            {
                                MinesweeperSettings s = data.Settings;
                                s.Theme = (VisualTheme)Clamp(int.Parse(p[1], Inv), 0, 5);
                                s.MusicVolume = Clamp(int.Parse(p[2], Inv), 0, 100);
                                s.SfxVolume = Clamp(int.Parse(p[3], Inv), 0, 100);
                                s.CellSize = (CellSizeOption)Clamp(int.Parse(p[4], Inv), 0, 2);
                                s.Animations = p[5] == "1";
                                s.Particles = p[6] == "1";
                                s.InteractionSounds = p[7] == "1";
                                s.ConfirmRestart = p[8] == "1";
                                s.QuestionMarksEnabled = p[9] == "1";
                                s.ReducedMotion = p[10] == "1";
                                s.KeyboardCursor = p[11] == "1";
                                s.LeftHandedMouse = p[12] == "1";
                                s.NoGuessing = p[13] == "1";
                                s.TimeAttackPenaltySeconds = Clamp(int.Parse(p[14], Inv), 0, 60);
                                s.ShowSolverStatus = p[15] == "1";
                            }
                            break;
                        case "STAT":
                            if (p.Length >= 14)
                            {
                                string key = UnB64(p[1]);
                                PlayerStats st = data.GetBucket(key);
                                st.GamesPlayed = Math.Max(0, int.Parse(p[2], Inv));
                                st.Wins = Math.Max(0, int.Parse(p[3], Inv));
                                st.Losses = Math.Max(0, int.Parse(p[4], Inv));
                                st.BestTime = double.Parse(p[5], Inv);
                                st.TotalTime = Math.Max(0, double.Parse(p[6], Inv));
                                st.BestStreak = Math.Max(0, int.Parse(p[7], Inv));
                                st.CurrentStreak = Math.Max(0, int.Parse(p[8], Inv));
                                st.MaxMinesIdentified = Math.Max(0, int.Parse(p[9], Inv));
                                st.FlagsPlaced = Math.Max(0, int.Parse(p[10], Inv));
                                st.Mistakes = Math.Max(0, int.Parse(p[11], Inv));
                                st.PerfectGames = Math.Max(0, int.Parse(p[12], Inv));
                                st.BestSurvivalLevel = Math.Max(0, int.Parse(p[13], Inv));
                            }
                            break;
                        case "ACHIEVEMENT":
                            if (p.Length >= 2) data.Achievements.Add(UnB64(p[1]));
                            break;
                        case "RECORD":
                            if (p.Length >= 8)
                            {
                                ScoreEntry r = new ScoreEntry
                                {
                                    Mode = (GameMode)Clamp(int.Parse(p[1], Inv), 0, 5),
                                    Difficulty = (DifficultyLevel)Clamp(int.Parse(p[2], Inv), 0, 5),
                                    BoardLabel = UnB64(p[3]), TimeSeconds = Math.Max(0, double.Parse(p[4], Inv)),
                                    Seed = ulong.Parse(p[5], Inv), HintsUsed = Math.Max(0, int.Parse(p[7], Inv))
                                };
                                long ticks = long.Parse(p[6], Inv);
                                r.DateUtc = ticks >= DateTime.MinValue.Ticks && ticks <= DateTime.MaxValue.Ticks ? new DateTime(ticks, DateTimeKind.Utc) : DateTime.UtcNow;
                                data.Leaderboard.Add(r);
                            }
                            break;
                        case "HISTORY":
                            if (p.Length >= 16)
                            {
                                HistoryEntry h = new HistoryEntry
                                {
                                    Mode = (GameMode)Clamp(int.Parse(p[1], Inv), 0, 5),
                                    Difficulty = (DifficultyLevel)Clamp(int.Parse(p[2], Inv), 0, 5),
                                    BoardLabel = UnB64(p[3]), Won = p[4] == "1", TimeSeconds = Math.Max(0, double.Parse(p[5], Inv)),
                                    Mines = Math.Max(0, int.Parse(p[6], Inv)), FlagsPlaced = Math.Max(0, int.Parse(p[7], Inv)),
                                    Mistakes = Math.Max(0, int.Parse(p[8], Inv)), Seed = ulong.Parse(p[9], Inv),
                                    DailyKey = UnB64(p[11]), SurvivalLevel = Math.Max(1, int.Parse(p[12], Inv)),
                                    HintsUsed = Math.Max(0, int.Parse(p[13], Inv)), Perfect = p[14] == "1",
                                    LevelsCleared = Math.Max(0, int.Parse(p[15], Inv))
                                };
                                long ticks = long.Parse(p[10], Inv);
                                h.DateUtc = ticks >= DateTime.MinValue.Ticks && ticks <= DateTime.MaxValue.Ticks ? new DateTime(ticks, DateTimeKind.Utc) : DateTime.UtcNow;
                                if (!h.Won) h.Reason = LossReason.Abandoned;
                                data.History.Add(h);
                            }
                            break;
                        case "DAILY":
                            if (p.Length >= 9)
                            {
                                DailyRecord d = new DailyRecord
                                {
                                    Key = UnB64(p[1]), DateKey = UnB64(p[2]),
                                    Difficulty = (DifficultyLevel)Clamp(int.Parse(p[3], Inv), 0, 4),
                                    BoardLabel = UnB64(p[4]), Seed = ulong.Parse(p[5], Inv),
                                    Attempts = Math.Max(0, int.Parse(p[6], Inv)), Completed = p[7] == "1"
                                };
                                d.BestTime = Math.Max(-1.0, double.Parse(p[8], Inv));
                                if (!string.IsNullOrEmpty(d.Key)) data.Daily[d.Key] = d;
                            }
                            break;
                        case "CONTINUE":
                            if (p.Length >= 38)
                            {
                                SessionSnapshot c = new SessionSnapshot
                                {
                                    Mode = (GameMode)Clamp(int.Parse(p[1], Inv), 0, 5),
                                    Difficulty = (DifficultyLevel)Clamp(int.Parse(p[2], Inv), 0, 5),
                                    BaseConfig = new BoardConfig
                                    {
                                        Width = int.Parse(p[3], Inv), Height = int.Parse(p[4], Inv), Mines = int.Parse(p[5], Inv),
                                        ProtectNeighbors = p[6] == "1", AllowQuestionMarks = p[7] == "1", NoGuessing = p[8] == "1"
                                    },
                                    Config = new BoardConfig
                                    {
                                        Width = int.Parse(p[9], Inv), Height = int.Parse(p[10], Inv), Mines = int.Parse(p[11], Inv),
                                        ProtectNeighbors = p[12] == "1", AllowQuestionMarks = p[13] == "1", NoGuessing = p[14] == "1"
                                    },
                                    Seed = ulong.Parse(p[15], Inv), DailyKey = UnB64(p[16]),
                                    SurvivalLevel = int.Parse(p[17], Inv), LevelsCleared = Math.Max(0, int.Parse(p[18], Inv)),
                                    ElapsedSeconds = Math.Max(0, double.Parse(p[19], Inv)), TimeRemaining = Math.Max(0, double.Parse(p[20], Inv)),
                                    PenaltySeconds = Math.Max(0, double.Parse(p[21], Inv)), HasTimeLimit = p[22] == "1",
                                    HintsUsed = Math.Max(0, int.Parse(p[23], Inv)), HintPenaltySeconds = Clamp(int.Parse(p[24], Inv), 0, 60),
                                    FlagsPlacedTotal = Math.Max(0, int.Parse(p[25], Inv)), WrongFlagPlacements = Math.Max(0, int.Parse(p[26], Inv)),
                                    Mistakes = Math.Max(0, int.Parse(p[27], Inv)), Generated = p[28] == "1",
                                    Status = (BoardStatus)Clamp(int.Parse(p[29], Inv), 0, 3),
                                    Reason = (LossReason)Clamp(int.Parse(p[30], Inv), 0, 3),
                                    DetonatedIndex = int.Parse(p[31], Inv), FirstRevealIndex = int.Parse(p[32], Inv),
                                    MineBits = p[33], RevealedBits = p[34], MarkDigits = p[35],
                                    NoGuessProven = p[36] == "1", NoGuessAttempts = Math.Max(0, int.Parse(p[37], Inv))
                                };
                                // Deep validation: corrupt snapshots must never produce an impossible game state.
                                if (!GameSession.TryRestore(c, out _, out string snapshotError))
                                { error = "Load failed: Invalid continue state: " + snapshotError; return new MinesweeperSaveData(); }
                                data.ContinueSnapshot = c;
                            }
                            break;
                        case "END":
                            ended = true;
                            break;
                        default:
                            error = "Load failed: Unknown save record: " + p[0];
                            return new MinesweeperSaveData();
                    }
                }
                if (!ended && lines.Length > 1) { error = "Load failed: Save file is truncated (missing END record)."; return new MinesweeperSaveData(); }
                data.Leaderboard.Sort((a, b) => a.TimeSeconds.CompareTo(b.TimeSeconds));
                if (data.Leaderboard.Count > 50) data.Leaderboard.RemoveRange(50, data.Leaderboard.Count - 50);
                if (data.History.Count > 100) data.History.RemoveRange(0, data.History.Count - 100);
                return data;
            }
            catch (Exception ex)
            {
                error = "Load failed: " + ex.Message;
                return new MinesweeperSaveData();
            }
        }
    }
}
