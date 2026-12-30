// --------------------------------------------------------------------------
//  File:PacManSaveSystem.cs
//  Alis: PAC-MAN THE MAZE MASTER - validated settings, statistics, leaderboard and history persistence
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Alis.Sample.PacMan
{
    /// <summary>
    /// The pac man settings class
    /// </summary>
    public sealed class PacManSettings
    {
        /// <summary>
        /// The music enabled
        /// </summary>
        public bool MusicEnabled = true;
        /// <summary>
        /// The sfx enabled
        /// </summary>
        public bool SfxEnabled = true;
        /// <summary>
        /// The music volume
        /// </summary>
        public int MusicVolume = 45;
        /// <summary>
        /// The sfx volume
        /// </summary>
        public int SfxVolume = 72;
        /// <summary>
        /// The alternative controls
        /// </summary>
        public bool AlternativeControls = true;
        /// <summary>
        /// The show ghost states
        /// </summary>
        public bool ShowGhostStates = true;
    }

    /// <summary>
    /// The pac man stats class
    /// </summary>
    public sealed class PacManStats
    {
        /// <summary>
        /// The high score
        /// </summary>
        public int HighScore;
        /// <summary>
        /// The games played
        /// </summary>
        public int GamesPlayed;
        /// <summary>
        /// The games completed
        /// </summary>
        public int GamesCompleted;
        /// <summary>
        /// The levels reached
        /// </summary>
        public int LevelsReached = 1;
        /// <summary>
        /// The total levels cleared
        /// </summary>
        public int TotalLevelsCleared;
        /// <summary>
        /// The ghosts eaten
        /// </summary>
        public int GhostsEaten;
        /// <summary>
        /// The fruits collected
        /// </summary>
        public int FruitsCollected;
        /// <summary>
        /// The pellets collected
        /// </summary>
        public int PelletsCollected;
        /// <summary>
        /// The max ghost chain
        /// </summary>
        public int MaxGhostChain;
        /// <summary>
        /// The total play time
        /// </summary>
        public double TotalPlayTime;
    }

    /// <summary>
    /// The pac man score entry class
    /// </summary>
    public sealed class PacManScoreEntry
    {
        /// <summary>
        /// The score
        /// </summary>
        public int Score;
        /// <summary>
        /// The mode
        /// </summary>
        public GameMode Mode;
        /// <summary>
        /// The level
        /// </summary>
        public int Level;
        /// <summary>
        /// The ghosts eaten
        /// </summary>
        public int GhostsEaten;
        /// <summary>
        /// The fruits collected
        /// </summary>
        public int FruitsCollected;
        /// <summary>
        /// The duration seconds
        /// </summary>
        public double DurationSeconds;
        /// <summary>
        /// The date utc
        /// </summary>
        public DateTime DateUtc;
        /// <summary>
        /// The variant
        /// </summary>
        public MazeVariant Variant;
        /// <summary>
        /// The difficulty
        /// </summary>
        public DifficultyPreset Difficulty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ChallengeId = string.Empty;
    }

    /// <summary>
    /// The pac man history entry class
    /// </summary>
    public sealed class PacManHistoryEntry
    {
        /// <summary>
        /// The score
        /// </summary>
        public int Score;
        /// <summary>
        /// The mode
        /// </summary>
        public GameMode Mode;
        /// <summary>
        /// The level
        /// </summary>
        public int Level;
        /// <summary>
        /// The levels cleared
        /// </summary>
        public int LevelsCleared;
        /// <summary>
        /// The ghosts eaten
        /// </summary>
        public int GhostsEaten;
        /// <summary>
        /// The fruits collected
        /// </summary>
        public int FruitsCollected;
        /// <summary>
        /// The pellets collected
        /// </summary>
        public int PelletsCollected;
        /// <summary>
        /// The duration seconds
        /// </summary>
        public double DurationSeconds;
        /// <summary>
        /// The max ghost chain
        /// </summary>
        public int MaxGhostChain;
        /// <summary>
        /// The empty
        /// </summary>
        public string ChallengeId = string.Empty;
        /// <summary>
        /// The challenge won
        /// </summary>
        public bool ChallengeWon;
        /// <summary>
        /// The challenge failed
        /// </summary>
        public bool ChallengeFailed;
        /// <summary>
        /// The ended by abandon
        /// </summary>
        public bool EndedByAbandon;
        /// <summary>
        /// The time up
        /// </summary>
        public bool TimeUp;
        /// <summary>
        /// The variant
        /// </summary>
        public MazeVariant Variant;
        /// <summary>
        /// The difficulty
        /// </summary>
        public DifficultyPreset Difficulty;
        /// <summary>
        /// The date utc
        /// </summary>
        public DateTime DateUtc;
    }

    /// <summary>
    /// The pac man save data class
    /// </summary>
    public sealed class PacManSaveData
    {
        /// <summary>
        /// The pac man settings
        /// </summary>
        public PacManSettings Settings = new PacManSettings();
        /// <summary>
        /// The pac man stats
        /// </summary>
        public PacManStats Stats = new PacManStats();
        /// <summary>
        /// The pac man score entry
        /// </summary>
        public readonly List<PacManScoreEntry> Leaderboard = new List<PacManScoreEntry>();
        /// <summary>
        /// The pac man history entry
        /// </summary>
        public readonly List<PacManHistoryEntry> History = new List<PacManHistoryEntry>();
    }

    /// <summary>
    /// The pac man save system class
    /// </summary>
    public static class PacManSaveSystem
    {
        /// <summary>
        /// The header
        /// </summary>
        public const string Header = "PACMAN_MAZE_MASTER_SAVE_V1";
        /// <summary>
        /// The file name
        /// </summary>
        private const string FileName = "pacman_maze_master_v1.sav";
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
            return Path.Combine(root, "PacManMazeMaster", "Save");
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
        public static bool Save(string directory, PacManSaveData data, out string error)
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
                PacManSettings s = data.Settings ?? new PacManSettings();
                sb.AppendLine("SETTINGS|" + (s.MusicEnabled ? "1" : "0") + "|" + (s.SfxEnabled ? "1" : "0") + "|" +
                              s.MusicVolume + "|" + s.SfxVolume + "|" + (s.AlternativeControls ? "1" : "0") + "|" + (s.ShowGhostStates ? "1" : "0"));
                PacManStats st = data.Stats ?? new PacManStats();
                sb.AppendLine("STAT|" + st.HighScore + "|" + st.GamesPlayed + "|" + st.GamesCompleted + "|" + st.LevelsReached + "|" +
                              st.TotalLevelsCleared + "|" + st.GhostsEaten + "|" + st.FruitsCollected + "|" + st.PelletsCollected + "|" +
                              st.MaxGhostChain + "|" + st.TotalPlayTime.ToString("R", Inv));
                foreach (PacManScoreEntry r in data.Leaderboard)
                    sb.AppendLine("RECORD|" + r.Score + "|" + (int)r.Mode + "|" + r.Level + "|" + r.GhostsEaten + "|" + r.FruitsCollected + "|" +
                                  r.DurationSeconds.ToString("R", Inv) + "|" + r.DateUtc.Ticks + "|" + (int)r.Variant + "|" + (int)r.Difficulty + "|" + B64(r.ChallengeId));
                foreach (PacManHistoryEntry h in data.History)
                    sb.AppendLine("HISTORY|" + h.Score + "|" + (int)h.Mode + "|" + h.Level + "|" + h.LevelsCleared + "|" + h.GhostsEaten + "|" +
                                  h.FruitsCollected + "|" + h.PelletsCollected + "|" + h.DurationSeconds.ToString("R", Inv) + "|" + h.MaxGhostChain + "|" +
                                  B64(h.ChallengeId) + "|" + (h.ChallengeWon ? "1" : "0") + "|" + (h.ChallengeFailed ? "1" : "0") + "|" +
                                  (h.EndedByAbandon ? "1" : "0") + "|" + (h.TimeUp ? "1" : "0") + "|" + (int)h.Variant + "|" + (int)h.Difficulty + "|" + h.DateUtc.Ticks);
                sb.AppendLine("END");
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
                return true;
            }
            catch (Exception ex) { error = "Save failed: " + ex.Message; return false; }
        }

        /// <summary>
        /// Loads the directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="error">The error</param>
        /// <returns>The pac man save data</returns>
        public static PacManSaveData Load(string directory, out string error)
        {
            error = string.Empty;
            string path = SavePath(directory);
            if (!File.Exists(path)) { error = "No save file."; return new PacManSaveData(); }
            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                if (lines.Length == 0 || lines[0].Trim().Trim('\uFEFF') != Header)
                { error = "Unsupported or corrupted save header."; return new PacManSaveData(); }
                PacManSaveData data = new PacManSaveData();
                bool ended = false;
                for (int li = 1; li < lines.Length; li++)
                {
                    string raw = lines[li];
                    if (string.IsNullOrWhiteSpace(raw)) continue;
                    string[] p = raw.Trim().Split('|');
                    switch (p[0])
                    {
                        case "SETTINGS":
                            if (p.Length >= 7)
                            {
                                PacManSettings s = data.Settings;
                                s.MusicEnabled = p[1] == "1";
                                s.SfxEnabled = p[2] == "1";
                                s.MusicVolume = Clamp(int.Parse(p[3], Inv), 0, 100);
                                s.SfxVolume = Clamp(int.Parse(p[4], Inv), 0, 100);
                                s.AlternativeControls = p[5] == "1";
                                s.ShowGhostStates = p[6] == "1";
                            }
                            break;
                        case "STAT":
                            if (p.Length >= 11)
                            {
                                PacManStats st = data.Stats;
                                st.HighScore = Math.Max(0, int.Parse(p[1], Inv));
                                st.GamesPlayed = Math.Max(0, int.Parse(p[2], Inv));
                                st.GamesCompleted = Math.Max(0, int.Parse(p[3], Inv));
                                st.LevelsReached = Math.Max(1, int.Parse(p[4], Inv));
                                st.TotalLevelsCleared = Math.Max(0, int.Parse(p[5], Inv));
                                st.GhostsEaten = Math.Max(0, int.Parse(p[6], Inv));
                                st.FruitsCollected = Math.Max(0, int.Parse(p[7], Inv));
                                st.PelletsCollected = Math.Max(0, int.Parse(p[8], Inv));
                                st.MaxGhostChain = Math.Max(0, int.Parse(p[9], Inv));
                                st.TotalPlayTime = Math.Max(0, double.Parse(p[10], Inv));
                            }
                            break;
                        case "RECORD":
                            if (p.Length >= 11)
                            {
                                PacManScoreEntry r = new PacManScoreEntry
                                {
                                    Score = Math.Max(0, int.Parse(p[1], Inv)),
                                    Mode = (GameMode)Clamp(int.Parse(p[2], Inv), 0, 4),
                                    Level = Math.Max(1, int.Parse(p[3], Inv)),
                                    GhostsEaten = Math.Max(0, int.Parse(p[4], Inv)),
                                    FruitsCollected = Math.Max(0, int.Parse(p[5], Inv)),
                                    DurationSeconds = Math.Max(0, double.Parse(p[6], Inv)),
                                    Variant = (MazeVariant)Clamp(int.Parse(p[8], Inv), 0, 2),
                                    Difficulty = (DifficultyPreset)Clamp(int.Parse(p[9], Inv), 0, 3),
                                    ChallengeId = UnB64(p[10])
                                };
                                long ticks = long.Parse(p[7], Inv);
                                r.DateUtc = ticks >= DateTime.MinValue.Ticks && ticks <= DateTime.MaxValue.Ticks ? new DateTime(ticks, DateTimeKind.Utc) : DateTime.UtcNow;
                                data.Leaderboard.Add(r);
                            }
                            break;
                        case "HISTORY":
                            if (p.Length >= 18)
                            {
                                PacManHistoryEntry h = new PacManHistoryEntry
                                {
                                    Score = Math.Max(0, int.Parse(p[1], Inv)),
                                    Mode = (GameMode)Clamp(int.Parse(p[2], Inv), 0, 4),
                                    Level = Math.Max(1, int.Parse(p[3], Inv)),
                                    LevelsCleared = Math.Max(0, int.Parse(p[4], Inv)),
                                    GhostsEaten = Math.Max(0, int.Parse(p[5], Inv)),
                                    FruitsCollected = Math.Max(0, int.Parse(p[6], Inv)),
                                    PelletsCollected = Math.Max(0, int.Parse(p[7], Inv)),
                                    DurationSeconds = Math.Max(0, double.Parse(p[8], Inv)),
                                    MaxGhostChain = Math.Max(0, int.Parse(p[9], Inv)),
                                    ChallengeId = UnB64(p[10]),
                                    ChallengeWon = p[11] == "1",
                                    ChallengeFailed = p[12] == "1",
                                    EndedByAbandon = p[13] == "1",
                                    TimeUp = p[14] == "1",
                                    Variant = (MazeVariant)Clamp(int.Parse(p[15], Inv), 0, 2),
                                    Difficulty = (DifficultyPreset)Clamp(int.Parse(p[16], Inv), 0, 3)
                                };
                                long ticks = long.Parse(p[17], Inv);
                                h.DateUtc = ticks >= DateTime.MinValue.Ticks && ticks <= DateTime.MaxValue.Ticks ? new DateTime(ticks, DateTimeKind.Utc) : DateTime.UtcNow;
                                data.History.Add(h);
                            }
                            break;
                        case "END":
                            ended = true;
                            break;
                        default:
                            error = "Load failed: Unknown save record: " + p[0];
                            return new PacManSaveData();
                    }
                }
                if (!ended && lines.Length > 1) { error = "Load failed: Save file is truncated (missing END record)."; return new PacManSaveData(); }
                data.Leaderboard.Sort((a, b) => b.Score != a.Score ? b.Score.CompareTo(a.Score) : b.DateUtc.CompareTo(a.DateUtc));
                if (data.Leaderboard.Count > 10) data.Leaderboard.RemoveRange(10, data.Leaderboard.Count - 10);
                if (data.History.Count > 30) data.History.RemoveRange(0, data.History.Count - 30);
                return data;
            }
            catch (Exception ex)
            {
                error = "Load failed: " + ex.Message;
                return new PacManSaveData();
            }
        }
    }

    /// <summary>Coordinates saves, statistics, leaderboard placement and run history outside the simulation.</summary>
    public sealed class GameConfiguration
    {
        /// <summary>
        /// The directory
        /// </summary>
        public readonly string Directory;
        /// <summary>
        /// The data
        /// </summary>
        public PacManSaveData Data;
        /// <summary>
        /// The empty
        /// </summary>
        public string LastError = string.Empty;
        /// <summary>
        /// The last run new high score
        /// </summary>
        public bool LastRunNewHighScore;

        /// <summary>
        /// Initializes a new instance of the <see cref="GameConfiguration"/> class
        /// </summary>
        /// <param name="directory">The directory</param>
        public GameConfiguration(string directory = null)
        {
            Directory = string.IsNullOrWhiteSpace(directory) ? PacManSaveSystem.GetDefaultDirectory() : directory;
            Data = PacManSaveSystem.Load(Directory, out string error);
            if (!string.IsNullOrEmpty(error) && error != "No save file.") LastError = error;
        }

        /// <summary>
        /// Gets the value of the settings
        /// </summary>
        public PacManSettings Settings => Data.Settings;
        /// <summary>
        /// Gets the value of the stats
        /// </summary>
        public PacManStats Stats => Data.Stats;

        /// <summary>
        /// Saves this instance
        /// </summary>
        /// <returns>The ok</returns>
        public bool Save()
        {
            bool ok = PacManSaveSystem.Save(Directory, Data, out string error);
            LastError = error;
            return ok;
        }

        /// <summary>
        /// Reloads this instance
        /// </summary>
        public void Reload()
        {
            Data = PacManSaveSystem.Load(Directory, out string error);
            LastError = string.IsNullOrEmpty(error) || error == "No save file." ? string.Empty : error;
        }

        /// <summary>Records each finished run exactly once and updates every persisted statistic.</summary>
        public PacManRunResult RecordFinished(PacManGame game)
        {
            LastRunNewHighScore = false;
            if (game == null || !game.GameEnded || game.StatsRecorded) return null;
            game.StatsRecorded = true;
            PacManRunResult result = game.CreateResult();
            PacManStats st = Data.Stats;
            int previousHigh = st.HighScore;
            st.GamesPlayed++;
            if (result.ChallengeWon) st.GamesCompleted++;
            st.HighScore = Math.Max(st.HighScore, Math.Max(0, result.Score));
            LastRunNewHighScore = result.Score > previousHigh && result.Score > 0;
            st.LevelsReached = Math.Max(st.LevelsReached, Math.Max(1, result.LevelReached));
            st.TotalLevelsCleared += Math.Max(0, result.LevelsCleared);
            st.GhostsEaten += Math.Max(0, result.GhostsEaten);
            st.FruitsCollected += Math.Max(0, result.FruitsCollected);
            st.PelletsCollected += Math.Max(0, result.PelletsCollected);
            st.MaxGhostChain = Math.Max(st.MaxGhostChain, result.MaxGhostChain);
            st.TotalPlayTime += Math.Max(0.0, result.ElapsedTime);
            DateTime now = DateTime.UtcNow;
            if (result.Score > 0)
            {
                Data.Leaderboard.Add(new PacManScoreEntry
                {
                    Score = result.Score, Mode = result.Mode, Level = result.LevelReached, GhostsEaten = result.GhostsEaten,
                    FruitsCollected = result.FruitsCollected, DurationSeconds = result.ElapsedTime, DateUtc = now,
                    Variant = result.Variant, Difficulty = result.Difficulty, ChallengeId = result.ChallengeId
                });
                Data.Leaderboard.Sort((a, b) => b.Score != a.Score ? b.Score.CompareTo(a.Score) : b.DateUtc.CompareTo(a.DateUtc));
                while (Data.Leaderboard.Count > 10) Data.Leaderboard.RemoveAt(Data.Leaderboard.Count - 1);
            }
            Data.History.Add(new PacManHistoryEntry
            {
                Score = result.Score, Mode = result.Mode, Level = result.LevelReached, LevelsCleared = result.LevelsCleared,
                GhostsEaten = result.GhostsEaten, FruitsCollected = result.FruitsCollected, PelletsCollected = result.PelletsCollected,
                DurationSeconds = result.ElapsedTime, MaxGhostChain = result.MaxGhostChain, ChallengeId = result.ChallengeId,
                ChallengeWon = result.ChallengeWon, ChallengeFailed = result.ChallengeFailed, EndedByAbandon = result.EndedByAbandon,
                TimeUp = result.TimeUp, Variant = result.Variant, Difficulty = result.Difficulty, DateUtc = now
            });
            while (Data.History.Count > 30) Data.History.RemoveAt(0);
            Save();
            return result;
        }
    }
}
