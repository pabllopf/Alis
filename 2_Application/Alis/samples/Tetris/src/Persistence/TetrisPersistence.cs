// --------------------------------------------------------------------------
//  File:TetrisPersistence.cs
//  Alis: TETRIS BLOCK MASTER - validated settings, statistics, records, achievements and challenge persistence
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Alis.Sample.Tetris
{
    public sealed class TetrisSettings
    {
        public bool MusicEnabled = true;
        public bool SfxEnabled = true;
        public int MusicVolume = 45;
        public int SfxVolume = 72;
        public double DasSeconds = 0.167;
        public double ArrSeconds = 0.033;
        public double LockDelay = 0.5;
        public int DefaultStartLevel = 1;
        public bool GhostEnabled = true;
        public double GhostOpacity = 0.35;
        public int NextCount = 5;
        public int BoardSize = 1;
        public VisualTheme Theme = VisualTheme.Classic;
        public BlockStyle BlockStyle = BlockStyle.Beveled;
        public int BackgroundStyle = 0;
        public bool ShowGrid = true;
        public int[] KeyBindings = DefaultKeys();
        public int[] PieceColorOverrides = DefaultColorOverrides();

        public static int[] DefaultKeys()
        {
            return new[]
            {
                (int)ConsoleKey.LeftArrow, (int)ConsoleKey.RightArrow, (int)ConsoleKey.DownArrow,
                (int)ConsoleKey.X, (int)ConsoleKey.Z, (int)ConsoleKey.Spacebar, (int)ConsoleKey.C,
                (int)ConsoleKey.Escape
            };
        }

        public static int[] DefaultColorOverrides()
        {
            return new[] { -1, -1, -1, -1, -1, -1, -1 };
        }

        public ConsoleKey GetKey(TetrisAction action)
        {
            int idx = (int)action;
            if (KeyBindings == null || idx < 0 || idx >= KeyBindings.Length) return ConsoleKey.None;
            int value = KeyBindings[idx];
            if (value < 0 || value > 255) return ConsoleKey.None;
            return (ConsoleKey)value;
        }

        public void SetKey(TetrisAction action, ConsoleKey key)
        {
            int idx = (int)action;
            if (idx < 0 || idx >= (int)TetrisAction.Count) return;
            if (KeyBindings == null || KeyBindings.Length != (int)TetrisAction.Count) KeyBindings = DefaultKeys();
            KeyBindings[idx] = (int)key;
        }

        public void Sanitize()
        {
            MusicVolume = Clamp(MusicVolume, 0, 100);
            SfxVolume = Clamp(SfxVolume, 0, 100);
            DasSeconds = SafeRange(DasSeconds, 0.0, 2.0, 0.167);
            ArrSeconds = SafeRange(ArrSeconds, 0.0, 1.0, 0.033);
            LockDelay = SafeRange(LockDelay, 0.0, 2.0, 0.5);
            DefaultStartLevel = Clamp(DefaultStartLevel, 1, 15);
            GhostOpacity = SafeRange(GhostOpacity, 0.1, 0.85, 0.35);
            NextCount = Clamp(NextCount, 1, 5);
            BoardSize = Clamp(BoardSize, 0, 2);
            if (!Enum.IsDefined(typeof(VisualTheme), Theme)) Theme = VisualTheme.Classic;
            if (!Enum.IsDefined(typeof(BlockStyle), BlockStyle)) BlockStyle = BlockStyle.Beveled;
            BackgroundStyle = Clamp(BackgroundStyle, 0, 2);
            if (KeyBindings == null || KeyBindings.Length != (int)TetrisAction.Count) KeyBindings = DefaultKeys();
            for (int i = 0; i < KeyBindings.Length; i++) if (KeyBindings[i] < 0 || KeyBindings[i] > 255) KeyBindings[i] = DefaultKeys()[i];
            if (PieceColorOverrides == null || PieceColorOverrides.Length != 7) PieceColorOverrides = DefaultColorOverrides();
            for (int i = 0; i < 7; i++) if (PieceColorOverrides[i] < -1 || PieceColorOverrides[i] > 0xFFFFFF) PieceColorOverrides[i] = -1;
        }

        internal static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));
        internal static double SafeRange(double value, double min, double max, double fallback)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return fallback;
            return Math.Max(min, Math.Min(max, value));
        }
    }

    public sealed class TetrisStatsBlock
    {
        public int GamesPlayed;
        public int GamesFinished;
        public int GamesCompleted;
        public int HighScore;
        public int HighestLevel = 1;
        public int HighestLines;
        public int TotalLines;
        public double TotalPlayTime;
        public int Tetrises;
        public int TSpins;
        public int TSpinMinis;
        public int TSpinFulls;
        public int PerfectClears;
        public int MaxCombo;
        public int MaxBackToBack;
        public int PiecesUsed;
        public int HoldUses;
        public int SoftDropCells;
        public int HardDropCells;
        public int[] LinesByPiece = new int[7];
        public int[] PiecesByType = new int[7];

        public void Record(TetrisRunResult r)
        {
            if (r == null) return;
            GamesPlayed++;
            if (!r.Abandoned && (r.Completed || r.ChallengeWon || r.ChallengeFailed || r.GameOver)) GamesFinished++;
            if (r.Completed || r.ChallengeWon) GamesCompleted++;
            HighScore = Math.Max(HighScore, Math.Max(0, r.Score));
            HighestLevel = Math.Max(HighestLevel, Math.Max(1, r.LevelReached));
            HighestLines = Math.Max(HighestLines, Math.Max(0, r.LinesCleared));
            TotalLines += Math.Max(0, r.LinesCleared);
            if (r.DurationSeconds > 0 && !double.IsNaN(r.DurationSeconds) && !double.IsInfinity(r.DurationSeconds)) TotalPlayTime += r.DurationSeconds;
            Tetrises += Math.Max(0, r.Tetrises);
            TSpins += Math.Max(0, r.TSpins);
            TSpinMinis += Math.Max(0, r.TSpinMinis);
            TSpinFulls += Math.Max(0, r.TSpinFulls);
            PerfectClears += Math.Max(0, r.PerfectClears);
            MaxCombo = Math.Max(MaxCombo, Math.Max(0, r.MaxCombo));
            MaxBackToBack = Math.Max(MaxBackToBack, Math.Max(0, r.MaxBackToBack));
            PiecesUsed += Math.Max(0, r.PiecesUsed);
            HoldUses += Math.Max(0, r.HoldUses);
            SoftDropCells += Math.Max(0, r.SoftDropCells);
            HardDropCells += Math.Max(0, r.HardDropCells);
            for (int i = 0; i < 7; i++)
            {
                if (r.LinesByPiece != null && i < r.LinesByPiece.Length) LinesByPiece[i] += Math.Max(0, r.LinesByPiece[i]);
                if (r.PiecesByType != null && i < r.PiecesByType.Length) PiecesByType[i] += Math.Max(0, r.PiecesByType[i]);
            }
        }

        public double LineShare(int pieceIndex)
        {
            if (pieceIndex < 0 || pieceIndex >= 7) return 0.0;
            int total = 0;
            for (int i = 0; i < 7; i++) total += Math.Max(0, LinesByPiece[i]);
            return total > 0 ? (double)Math.Max(0, LinesByPiece[pieceIndex]) / total * 100.0 : 0.0;
        }

        public double PieceShare(int pieceIndex)
        {
            if (pieceIndex < 0 || pieceIndex >= 7) return 0.0;
            int total = 0;
            for (int i = 0; i < 7; i++) total += Math.Max(0, PiecesByType[i]);
            return total > 0 ? (double)Math.Max(0, PiecesByType[pieceIndex]) / total * 100.0 : 0.0;
        }
    }

    public sealed class TetrisScoreEntry
    {
        public int Score;
        public GameMode Mode;
        public int Level;
        public int Lines;
        public double DurationSeconds;
        public int PiecesUsed;
        public int Tetrises;
        public int TSpins;
        public int MaxCombo;
        public bool Completed;
        public string ChallengeId = string.Empty;
        public DateTime DateUtc;
    }

    public sealed class TetrisHistoryEntry
    {
        public int Score;
        public GameMode Mode;
        public int Level;
        public int Lines;
        public double DurationSeconds;
        public int PiecesUsed;
        public int Tetrises;
        public int TSpins;
        public int MaxCombo;
        public bool Completed;
        public bool ChallengeWon;
        public bool ChallengeFailed;
        public bool EndedByAbandon;
        public bool TimeExpired;
        public string ChallengeId = string.Empty;
        public DateTime DateUtc;
    }

    public sealed class TetrisSaveData
    {
        public TetrisSettings Settings = new TetrisSettings();
        public TetrisStatsBlock Overall = new TetrisStatsBlock();
        public TetrisStatsBlock[] ModeStats = CreateModeStats();
        public readonly List<TetrisScoreEntry> Leaderboard = new List<TetrisScoreEntry>();
        public readonly List<TetrisHistoryEntry> History = new List<TetrisHistoryEntry>();
        public readonly Dictionary<string, DateTime> UnlockedAchievements = new Dictionary<string, DateTime>(StringComparer.Ordinal);
        public readonly Dictionary<string, ChallengeProgress> ChallengeProgress = new Dictionary<string, ChallengeProgress>(StringComparer.Ordinal);

        public static TetrisStatsBlock[] CreateModeStats()
        {
            TetrisStatsBlock[] data = new TetrisStatsBlock[7];
            for (int i = 0; i < data.Length; i++) data[i] = new TetrisStatsBlock();
            return data;
        }
    }

    public static class TetrisSaveSystem
    {
        public const string Header = "TETRIS_BLOCK_MASTER_SAVE_V1";
        private const string FileName = "tetris_block_master_v1.sav";
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private const int StatFieldCount = 33;

        public static string GetDefaultDirectory()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(root)) root = Path.GetTempPath();
            return Path.Combine(root, "TetrisBlockMaster", "Save");
        }

        public static string SavePath(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) directory = GetDefaultDirectory();
            return Path.Combine(directory, FileName);
        }

        private static string B64(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? string.Empty));
        private static string UnB64(string value) => Encoding.UTF8.GetString(Convert.FromBase64String(value ?? string.Empty));
        private static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));
        private static bool ParseBool(string value) => value == "1";
        private static double ParseDouble(string value, double fallback)
        {
            if (!double.TryParse(value, NumberStyles.Float, Inv, out double result) || double.IsNaN(result) || double.IsInfinity(result)) return fallback;
            return result;
        }
        private static double NonNegative(string value) => Math.Max(0.0, ParseDouble(value, 0.0));
        private static long ParseLong(string value, long fallback)
        {
            return long.TryParse(value, NumberStyles.Integer, Inv, out long result) ? result : fallback;
        }
        private static DateTime ParseDate(string value)
        {
            long ticks = ParseLong(value, 0);
            return ticks >= DateTime.MinValue.Ticks && ticks <= DateTime.MaxValue.Ticks ? new DateTime(ticks, DateTimeKind.Utc) : DateTime.UtcNow;
        }

        private static void AppendStats(StringBuilder sb, string key, TetrisStatsBlock st)
        {
            st = st ?? new TetrisStatsBlock();
            sb.Append("STAT|").Append(key).Append('|');
            sb.Append(st.GamesPlayed).Append('|').Append(st.GamesFinished).Append('|').Append(st.GamesCompleted).Append('|');
            sb.Append(st.HighScore).Append('|').Append(st.HighestLevel).Append('|').Append(st.HighestLines).Append('|');
            sb.Append(st.TotalLines).Append('|').Append(st.TotalPlayTime.ToString("R", Inv)).Append('|');
            sb.Append(st.Tetrises).Append('|').Append(st.TSpins).Append('|').Append(st.TSpinMinis).Append('|').Append(st.TSpinFulls).Append('|');
            sb.Append(st.PerfectClears).Append('|').Append(st.MaxCombo).Append('|').Append(st.MaxBackToBack).Append('|');
            sb.Append(st.PiecesUsed).Append('|').Append(st.HoldUses).Append('|').Append(st.SoftDropCells).Append('|').Append(st.HardDropCells);
            for (int i = 0; i < 7; i++) sb.Append('|').Append(st.LinesByPiece != null && i < st.LinesByPiece.Length ? Math.Max(0, st.LinesByPiece[i]) : 0);
            for (int i = 0; i < 7; i++) sb.Append('|').Append(st.PiecesByType != null && i < st.PiecesByType.Length ? Math.Max(0, st.PiecesByType[i]) : 0);
            sb.AppendLine();
        }

        private static TetrisStatsBlock ParseStats(string[] p, int offset)
        {
            TetrisStatsBlock st = new TetrisStatsBlock();
            if (p.Length < offset + StatFieldCount) return st;
            st.GamesPlayed = Math.Max(0, (int)ParseLong(p[offset + 0], 0));
            st.GamesFinished = Math.Max(0, (int)ParseLong(p[offset + 1], 0));
            st.GamesCompleted = Math.Max(0, (int)ParseLong(p[offset + 2], 0));
            st.HighScore = Math.Max(0, (int)ParseLong(p[offset + 3], 0));
            st.HighestLevel = Math.Max(1, (int)ParseLong(p[offset + 4], 1));
            st.HighestLines = Math.Max(0, (int)ParseLong(p[offset + 5], 0));
            st.TotalLines = Math.Max(0, (int)ParseLong(p[offset + 6], 0));
            st.TotalPlayTime = NonNegative(p[offset + 7]);
            st.Tetrises = Math.Max(0, (int)ParseLong(p[offset + 8], 0));
            st.TSpins = Math.Max(0, (int)ParseLong(p[offset + 9], 0));
            st.TSpinMinis = Math.Max(0, (int)ParseLong(p[offset + 10], 0));
            st.TSpinFulls = Math.Max(0, (int)ParseLong(p[offset + 11], 0));
            st.PerfectClears = Math.Max(0, (int)ParseLong(p[offset + 12], 0));
            st.MaxCombo = Math.Max(0, (int)ParseLong(p[offset + 13], 0));
            st.MaxBackToBack = Math.Max(0, (int)ParseLong(p[offset + 14], 0));
            st.PiecesUsed = Math.Max(0, (int)ParseLong(p[offset + 15], 0));
            st.HoldUses = Math.Max(0, (int)ParseLong(p[offset + 16], 0));
            st.SoftDropCells = Math.Max(0, (int)ParseLong(p[offset + 17], 0));
            st.HardDropCells = Math.Max(0, (int)ParseLong(p[offset + 18], 0));
            for (int i = 0; i < 7; i++) st.LinesByPiece[i] = Math.Max(0, (int)ParseLong(p[offset + 19 + i], 0));
            for (int i = 0; i < 7; i++) st.PiecesByType[i] = Math.Max(0, (int)ParseLong(p[offset + 26 + i], 0));
            return st;
        }

        public static bool Save(string directory, TetrisSaveData data, out string error)
        {
            error = string.Empty;
            try
            {
                if (data == null) { error = "No save data."; return false; }
                data.Settings = data.Settings ?? new TetrisSettings();
                data.Settings.Sanitize();
                string path = SavePath(directory);
                string parent = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine(Header);
                TetrisSettings s = data.Settings;
                sb.Append("SETTINGS|").Append(s.MusicEnabled ? '1' : '0').Append('|').Append(s.SfxEnabled ? '1' : '0').Append('|');
                sb.Append(s.MusicVolume).Append('|').Append(s.SfxVolume).Append('|');
                sb.Append(s.DasSeconds.ToString("R", Inv)).Append('|').Append(s.ArrSeconds.ToString("R", Inv)).Append('|').Append(s.LockDelay.ToString("R", Inv)).Append('|');
                sb.Append(s.DefaultStartLevel).Append('|').Append(s.GhostEnabled ? '1' : '0').Append('|');
                sb.Append(s.GhostOpacity.ToString("R", Inv)).Append('|').Append(s.NextCount).Append('|').Append(s.BoardSize).Append('|');
                sb.Append((int)s.Theme).Append('|').Append((int)s.BlockStyle).Append('|').Append(s.BackgroundStyle).Append('|');
                sb.Append(s.ShowGrid ? '1' : '0');
                for (int i = 0; i < (int)TetrisAction.Count; i++) sb.Append('|').Append(s.KeyBindings[i]);
                for (int i = 0; i < 7; i++) sb.Append('|').Append(s.PieceColorOverrides[i]);
                sb.AppendLine();

                AppendStats(sb, "OVERALL", data.Overall);
                for (int i = 0; i < 7; i++) AppendStats(sb, "MODE|" + i, data.ModeStats != null && i < data.ModeStats.Length ? data.ModeStats[i] : new TetrisStatsBlock());

                foreach (TetrisScoreEntry r in data.Leaderboard)
                {
                    if (r == null) continue;
                    sb.Append("RECORD|").Append(Math.Max(0, r.Score)).Append('|').Append((int)r.Mode).Append('|').Append(Math.Max(1, r.Level)).Append('|');
                    sb.Append(Math.Max(0, r.Lines)).Append('|').Append(Math.Max(0.0, r.DurationSeconds).ToString("R", Inv)).Append('|');
                    sb.Append(Math.Max(0, r.PiecesUsed)).Append('|').Append(Math.Max(0, r.Tetrises)).Append('|').Append(Math.Max(0, r.TSpins)).Append('|');
                    sb.Append(Math.Max(0, r.MaxCombo)).Append('|').Append(r.Completed ? '1' : '0').Append('|').Append(B64(r.ChallengeId)).Append('|');
                    sb.AppendLine(r.DateUtc.Ticks.ToString(Inv));
                }
                foreach (TetrisHistoryEntry h in data.History)
                {
                    if (h == null) continue;
                    sb.Append("HISTORY|").Append(Math.Max(0, h.Score)).Append('|').Append((int)h.Mode).Append('|').Append(Math.Max(1, h.Level)).Append('|');
                    sb.Append(Math.Max(0, h.Lines)).Append('|').Append(Math.Max(0.0, h.DurationSeconds).ToString("R", Inv)).Append('|');
                    sb.Append(Math.Max(0, h.PiecesUsed)).Append('|').Append(Math.Max(0, h.Tetrises)).Append('|').Append(Math.Max(0, h.TSpins)).Append('|');
                    sb.Append(Math.Max(0, h.MaxCombo)).Append('|').Append(h.Completed ? '1' : '0').Append('|').Append(h.ChallengeWon ? '1' : '0').Append('|');
                    sb.Append(h.ChallengeFailed ? '1' : '0').Append('|').Append(h.EndedByAbandon ? '1' : '0').Append('|').Append(h.TimeExpired ? '1' : '0').Append('|');
                    sb.Append(B64(h.ChallengeId)).Append('|').AppendLine(h.DateUtc.Ticks.ToString(Inv));
                }
                List<string> achKeys = new List<string>(data.UnlockedAchievements.Keys);
                achKeys.Sort(StringComparer.Ordinal);
                foreach (string id in achKeys) sb.AppendLine("ACH|" + B64(id) + "|" + data.UnlockedAchievements[id].Ticks.ToString(Inv));
                List<string> challengeKeys = new List<string>(data.ChallengeProgress.Keys);
                challengeKeys.Sort(StringComparer.Ordinal);
                foreach (string id in challengeKeys)
                {
                    ChallengeProgress cp = data.ChallengeProgress[id];
                    if (cp == null) continue;
                    sb.Append("CHALLENGE|").Append(B64(id)).Append('|').Append(cp.Completed ? '1' : '0').Append('|').Append(Math.Max(0, cp.Attempts)).Append('|');
                    sb.Append(Math.Max(0, cp.BestScore)).Append('|').Append(Math.Max(0, cp.BestLines)).Append('|').Append(Math.Max(0, cp.BestPieces)).Append('|');
                    sb.AppendLine(Math.Max(0.0, cp.BestTimeSeconds).ToString("R", Inv) + "|" + cp.CompletedUtc.Ticks.ToString(Inv));
                }
                sb.AppendLine("END");
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
                return true;
            }
            catch (Exception ex) { error = "Save failed: " + ex.Message; return false; }
        }

        public static TetrisSaveData Load(string directory, out string error)
        {
            error = string.Empty;
            TetrisSaveData defaults = new TetrisSaveData();
            string path = SavePath(directory);
            if (!File.Exists(path)) { error = "No save file."; return defaults; }
            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                if (lines.Length == 0 || lines[0].Trim().Trim('\uFEFF') != Header)
                { error = "Unsupported or corrupted save header."; return new TetrisSaveData(); }
                TetrisSaveData data = new TetrisSaveData();
                bool ended = false;
                for (int li = 1; li < lines.Length; li++)
                {
                    string raw = lines[li];
                    if (string.IsNullOrWhiteSpace(raw)) continue;
                    string[] p = raw.Trim().Split('|');
                    switch (p[0])
                    {
                        case "SETTINGS":
                            if (p.Length >= 32)
                            {
                                TetrisSettings s = data.Settings;
                                s.MusicEnabled = ParseBool(p[1]);
                                s.SfxEnabled = ParseBool(p[2]);
                                s.MusicVolume = Clamp((int)ParseLong(p[3], 45), 0, 100);
                                s.SfxVolume = Clamp((int)ParseLong(p[4], 72), 0, 100);
                                s.DasSeconds = ParseDouble(p[5], 0.167);
                                s.ArrSeconds = ParseDouble(p[6], 0.033);
                                s.LockDelay = ParseDouble(p[7], 0.5);
                                s.DefaultStartLevel = Clamp((int)ParseLong(p[8], 1), 1, 15);
                                s.GhostEnabled = ParseBool(p[9]);
                                s.GhostOpacity = ParseDouble(p[10], 0.35);
                                s.NextCount = Clamp((int)ParseLong(p[11], 5), 1, 5);
                                s.BoardSize = Clamp((int)ParseLong(p[12], 1), 0, 2);
                                s.Theme = (VisualTheme)Clamp((int)ParseLong(p[13], 0), 0, 5);
                                s.BlockStyle = (BlockStyle)Clamp((int)ParseLong(p[14], 0), 0, 2);
                                s.BackgroundStyle = Clamp((int)ParseLong(p[15], 0), 0, 2);
                                s.ShowGrid = ParseBool(p[16]);
                                for (int i = 0; i < (int)TetrisAction.Count; i++) s.KeyBindings[i] = Clamp((int)ParseLong(p[17 + i], s.KeyBindings[i]), 0, 255);
                                for (int i = 0; i < 7; i++)
                                {
                                    int rawColor = (int)ParseLong(p[25 + i], -1);
                                    s.PieceColorOverrides[i] = rawColor >= -1 && rawColor <= 0xFFFFFF ? rawColor : -1;
                                }
                                s.Sanitize();
                            }
                            break;
                        case "STAT":
                            if (p.Length >= 3 && p[1] == "OVERALL")
                            {
                                data.Overall = ParseStats(p, 2);
                            }
                            else if (p.Length >= 4 && p[1] == "MODE")
                            {
                                int mode = Clamp((int)ParseLong(p[2], 0), 0, 6);
                                data.ModeStats[mode] = ParseStats(p, 3);
                            }
                            else { error = "Load failed: Malformed STAT record."; return new TetrisSaveData(); }
                            break;
                        case "RECORD":
                            if (p.Length >= 13)
                            {
                                TetrisScoreEntry r = new TetrisScoreEntry
                                {
                                    Score = Math.Max(0, (int)ParseLong(p[1], 0)),
                                    Mode = (GameMode)Clamp((int)ParseLong(p[2], 0), 0, 6),
                                    Level = Math.Max(1, (int)ParseLong(p[3], 1)),
                                    Lines = Math.Max(0, (int)ParseLong(p[4], 0)),
                                    DurationSeconds = NonNegative(p[5]),
                                    PiecesUsed = Math.Max(0, (int)ParseLong(p[6], 0)),
                                    Tetrises = Math.Max(0, (int)ParseLong(p[7], 0)),
                                    TSpins = Math.Max(0, (int)ParseLong(p[8], 0)),
                                    MaxCombo = Math.Max(0, (int)ParseLong(p[9], 0)),
                                    Completed = ParseBool(p[10]),
                                    ChallengeId = UnB64(p[11]),
                                    DateUtc = ParseDate(p[12])
                                };
                                data.Leaderboard.Add(r);
                            }
                            break;
                        case "HISTORY":
                            if (p.Length >= 17)
                            {
                                TetrisHistoryEntry h = new TetrisHistoryEntry
                                {
                                    Score = Math.Max(0, (int)ParseLong(p[1], 0)),
                                    Mode = (GameMode)Clamp((int)ParseLong(p[2], 0), 0, 6),
                                    Level = Math.Max(1, (int)ParseLong(p[3], 1)),
                                    Lines = Math.Max(0, (int)ParseLong(p[4], 0)),
                                    DurationSeconds = NonNegative(p[5]),
                                    PiecesUsed = Math.Max(0, (int)ParseLong(p[6], 0)),
                                    Tetrises = Math.Max(0, (int)ParseLong(p[7], 0)),
                                    TSpins = Math.Max(0, (int)ParseLong(p[8], 0)),
                                    MaxCombo = Math.Max(0, (int)ParseLong(p[9], 0)),
                                    Completed = ParseBool(p[10]),
                                    ChallengeWon = ParseBool(p[11]),
                                    ChallengeFailed = ParseBool(p[12]),
                                    EndedByAbandon = ParseBool(p[13]),
                                    TimeExpired = ParseBool(p[14]),
                                    ChallengeId = UnB64(p[15]),
                                    DateUtc = ParseDate(p[16])
                                };
                                data.History.Add(h);
                            }
                            break;
                        case "ACH":
                            if (p.Length >= 3)
                            {
                                string id = UnB64(p[1]);
                                if (TetrisAchievementCatalog.Find(id) != null) data.UnlockedAchievements[id] = ParseDate(p[2]);
                            }
                            break;
                        case "CHALLENGE":
                            if (p.Length >= 9)
                            {
                                string id = UnB64(p[1]);
                                ChallengeProgress cp = new ChallengeProgress
                                {
                                    Completed = ParseBool(p[2]),
                                    Attempts = Math.Max(0, (int)ParseLong(p[3], 0)),
                                    BestScore = Math.Max(0, (int)ParseLong(p[4], 0)),
                                    BestLines = Math.Max(0, (int)ParseLong(p[5], 0)),
                                    BestPieces = Math.Max(0, (int)ParseLong(p[6], 0)),
                                    BestTimeSeconds = NonNegative(p[7]),
                                    CompletedUtc = ParseDate(p[8])
                                };
                                if (TetrisChallengeCatalog.Find(id) != null) data.ChallengeProgress[id] = cp;
                            }
                            break;
                        case "END":
                            ended = true;
                            break;
                        default:
                            error = "Load failed: Unknown save record: " + p[0];
                            return new TetrisSaveData();
                    }
                }
                if (!ended) { error = "Load failed: Save file is truncated (missing END record)."; return new TetrisSaveData(); }
                SortAndTrim(data);
                return data;
            }
            catch (Exception ex)
            {
                error = "Load failed: " + ex.Message;
                return new TetrisSaveData();
            }
        }

        private static void SortAndTrim(TetrisSaveData data)
        {
            data.Leaderboard.Sort((a, b) => b.Score != a.Score ? b.Score.CompareTo(a.Score) : b.DateUtc.CompareTo(a.DateUtc));
            // Keep the ten best scores for each mode, then sort globally for display convenience.
            Dictionary<int, int> perMode = new Dictionary<int, int>();
            for (int i = 0; i < data.Leaderboard.Count; )
            {
                int key = (int)data.Leaderboard[i].Mode;
                perMode.TryGetValue(key, out int count);
                if (count >= 10) data.Leaderboard.RemoveAt(i);
                else { perMode[key] = count + 1; i++; }
            }
            if (data.History.Count > 30) data.History.RemoveRange(0, data.History.Count - 30);
        }
    }

    /// <summary>Coordinates persistence, statistics, records, achievements and challenge progress outside the simulation.</summary>
    public sealed class GameConfiguration
    {
        public readonly string Directory;
        public readonly HashSet<string> LastRunNewAchievements = new HashSet<string>(StringComparer.Ordinal);
        public TetrisSaveData Data;
        public string LastError = string.Empty;
        public bool LastRunNewHighScore;

        public GameConfiguration(string directory = null)
        {
            Directory = string.IsNullOrWhiteSpace(directory) ? TetrisSaveSystem.GetDefaultDirectory() : directory;
            Data = TetrisSaveSystem.Load(Directory, out string error);
            if (!string.IsNullOrEmpty(error) && error != "No save file.") LastError = error;
        }

        public TetrisSettings Settings => Data.Settings;
        public TetrisStatsBlock Overall => Data.Overall;
        public TetrisStatsBlock Stats => Data.Overall;

        public TetrisStatsBlock ModeStats(GameMode mode)
        {
            int idx = (int)mode;
            if (idx < 0 || idx >= Data.ModeStats.Length) idx = 0;
            return Data.ModeStats[idx];
        }

        public int GetModeHighScore(GameMode mode) => ModeStats(mode).HighScore;

        public bool Save()
        {
            bool ok = TetrisSaveSystem.Save(Directory, Data, out string error);
            LastError = error;
            return ok;
        }

        public void Reload()
        {
            Data = TetrisSaveSystem.Load(Directory, out string error);
            LastError = string.IsNullOrEmpty(error) || error == "No save file." ? string.Empty : error;
        }

        public bool IsAchievementUnlocked(string id) => !string.IsNullOrEmpty(id) && Data.UnlockedAchievements.ContainsKey(id);

        public ChallengeProgress GetChallengeProgress(string id, bool create = false)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (!Data.ChallengeProgress.TryGetValue(id, out ChallengeProgress cp) && create)
            {
                cp = new ChallengeProgress();
                Data.ChallengeProgress[id] = cp;
            }
            return cp;
        }

        private bool UnlockFromResult(TetrisRunResult result, bool collect)
        {
            bool changed = false;
            if (result == null) return false;
            for (int i = 0; i < TetrisAchievementCatalog.All.Count; i++)
            {
                TetrisAchievementDefinition def = TetrisAchievementCatalog.All[i];
                bool achieved = false;
                try { achieved = def.Condition != null && def.Condition(result); } catch (Exception) { achieved = false; }
                if (!achieved || Data.UnlockedAchievements.ContainsKey(def.Id)) continue;
                Data.UnlockedAchievements[def.Id] = DateTime.UtcNow;
                if (collect) LastRunNewAchievements.Add(def.Id);
                changed = true;
            }
            return changed;
        }

        /// <summary>Unlocks achievements that are already true during an active run and saves immediately.</summary>
        public void SyncAchievements(TetrisGame game)
        {
            if (game == null) return;
            TetrisRunResult snapshot = game.CreateResult();
            if (UnlockFromResult(snapshot, false)) Save();
        }

        /// <summary>Records each finished or abandoned run exactly once and updates every persisted system.</summary>
        public TetrisRunResult RecordFinished(TetrisGame game)
        {
            if (game == null || !game.GameEnded || game.StatsRecorded) return null;
            LastRunNewHighScore = false;
            LastRunNewAchievements.Clear();
            game.StatsRecorded = true;
            TetrisRunResult result = game.CreateResult();
            int modeIndex = (int)result.Mode;
            if (modeIndex < 0 || modeIndex >= Data.ModeStats.Length) modeIndex = 0;
            int previousModeHigh = Data.ModeStats[modeIndex].HighScore;
            Data.Overall.Record(result);
            Data.ModeStats[modeIndex].Record(result);
            LastRunNewHighScore = result.Score > previousModeHigh && result.Score > 0;

            DateTime now = DateTime.UtcNow;
            if (result.Score > 0)
            {
                Data.Leaderboard.Add(new TetrisScoreEntry
                {
                    Score = result.Score, Mode = result.Mode, Level = result.LevelReached, Lines = result.LinesCleared,
                    DurationSeconds = result.DurationSeconds, PiecesUsed = result.PiecesUsed, Tetrises = result.Tetrises,
                    TSpins = result.TSpins, MaxCombo = result.MaxCombo, Completed = result.Completed,
                    ChallengeId = result.ChallengeId ?? string.Empty, DateUtc = now
                });
                Data.Leaderboard.Sort((a, b) => b.Score != a.Score ? b.Score.CompareTo(a.Score) : b.DateUtc.CompareTo(a.DateUtc));
                Dictionary<int, int> perMode = new Dictionary<int, int>();
                for (int i = 0; i < Data.Leaderboard.Count;)
                {
                    int key = (int)Data.Leaderboard[i].Mode;
                    perMode.TryGetValue(key, out int count);
                    if (count >= 10) Data.Leaderboard.RemoveAt(i);
                    else { perMode[key] = count + 1; i++; }
                }
            }

            Data.History.Add(new TetrisHistoryEntry
            {
                Score = result.Score, Mode = result.Mode, Level = result.LevelReached, Lines = result.LinesCleared,
                DurationSeconds = result.DurationSeconds, PiecesUsed = result.PiecesUsed, Tetrises = result.Tetrises,
                TSpins = result.TSpins, MaxCombo = result.MaxCombo, Completed = result.Completed,
                ChallengeWon = result.ChallengeWon, ChallengeFailed = result.ChallengeFailed, EndedByAbandon = result.Abandoned,
                TimeExpired = result.TimeExpired, ChallengeId = result.ChallengeId ?? string.Empty, DateUtc = now
            });
            while (Data.History.Count > 30) Data.History.RemoveAt(0);

            if (result.Mode == GameMode.Challenge && !string.IsNullOrEmpty(result.ChallengeId))
            {
                ChallengeProgress cp = GetChallengeProgress(result.ChallengeId, true);
                cp.Attempts++;
                if (result.ChallengeWon)
                {
                    if (!cp.Completed) cp.CompletedUtc = now;
                    cp.Completed = true;
                }
                cp.BestScore = Math.Max(cp.BestScore, Math.Max(0, result.Score));
                cp.BestLines = Math.Max(cp.BestLines, Math.Max(0, result.LinesCleared));
                if (result.Abandoned) { }
                else
                {
                    if (result.PiecesUsed > 0 && (cp.BestPieces <= 0 || result.PiecesUsed < cp.BestPieces)) cp.BestPieces = result.PiecesUsed;
                    if (result.DurationSeconds > 0 && (cp.BestTimeSeconds <= 0 || result.DurationSeconds < cp.BestTimeSeconds)) cp.BestTimeSeconds = result.DurationSeconds;
                }
            }

            UnlockFromResult(result, true);
            Save();
            return result;
        }
    }
}
