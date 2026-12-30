// --------------------------------------------------------------------------
//  File:SaveManager.cs
//  Alis: GRANDMASTER CHESS - validated persistence for settings, stats, saved games and puzzles
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>
    /// The chess settings class
    /// </summary>
    public sealed class ChessSettings
    {
        /// <summary>
        /// The classic wood
        /// </summary>
        public BotTheme Theme = BotTheme.ClassicWood;
        /// <summary>
        /// The music volume
        /// </summary>
        public int MusicVolume = 55;
        /// <summary>
        /// The sfx volume
        /// </summary>
        public int SfxVolume = 75;
        /// <summary>
        /// The show coordinates
        /// </summary>
        public bool ShowCoordinates = true;
        /// <summary>
        /// The show legal moves
        /// </summary>
        public bool ShowLegalMoves = true;
        /// <summary>
        /// The show evaluation
        /// </summary>
        public bool ShowEvaluation = true;
        /// <summary>
        /// The animations
        /// </summary>
        public bool Animations = true;
        /// <summary>
        /// The auto promote queen
        /// </summary>
        public bool AutoPromoteQueen = false;
        /// <summary>
        /// The show hints
        /// </summary>
        public bool ShowHints = true;
        /// <summary>
        /// The normal
        /// </summary>
        public DifficultyLevel DefaultDifficulty = DifficultyLevel.Normal;
    }

    /// <summary>
    /// The player statistics class
    /// </summary>
    public sealed class PlayerStatistics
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
        /// The draws
        /// </summary>
        public int Draws;
        /// <summary>
        /// The elapsed seconds
        /// </summary>
        public double ElapsedSeconds;
        /// <summary>
        /// The moves played
        /// </summary>
        public int MovesPlayed;
        /// <summary>
        /// The puzzles solved
        /// </summary>
        public int PuzzlesSolved;
        /// <summary>
        /// The puzzle points
        /// </summary>
        public int PuzzlePoints;
        /// <summary>
        /// The best puzzle streak
        /// </summary>
        public int BestPuzzleStreak;
        /// <summary>
        /// The current puzzle streak
        /// </summary>
        public int CurrentPuzzleStreak;
        /// <summary>
        /// The highest difficulty beaten
        /// </summary>
        public int HighestDifficultyBeaten;
        /// <summary>
        /// The estimated rating
        /// </summary>
        public int EstimatedRating = 1200;
        /// <summary>
        /// The list
        /// </summary>
        public readonly List<int> RatingHistory = new List<int>();
        /// <summary>
        /// The ordinal
        /// </summary>
        public readonly HashSet<string> Achievements = new HashSet<string>(StringComparer.Ordinal);
        /// <summary>
        /// Gets the value of the win rate
        /// </summary>
        public double WinRate => GamesPlayed <= 0 ? 0.0 : (Wins * 100.0) / GamesPlayed;
    }

    /// <summary>
    /// The saved game class
    /// </summary>
    public sealed class SavedGame
    {
        /// <summary>
        /// The to string
        /// </summary>
        public string Id = Guid.NewGuid().ToString("N");
        /// <summary>
        /// The name
        /// </summary>
        public string Name = "Saved game";
        /// <summary>
        /// The utc now
        /// </summary>
        public DateTime SavedUtc = DateTime.UtcNow;
        /// <summary>
        /// The vs ai
        /// </summary>
        public GameMode Mode = GameMode.VsAI;
        /// <summary>
        /// The normal
        /// </summary>
        public DifficultyLevel Difficulty = DifficultyLevel.Normal;
        /// <summary>
        /// The white
        /// </summary>
        public PieceColor HumanColor = PieceColor.White;
        /// <summary>
        /// The start fen
        /// </summary>
        public string InitialFen = FENManager.StartFen;
        /// <summary>
        /// The list
        /// </summary>
        public readonly List<string> MovesUci = new List<string>();
        /// <summary>
        /// The none
        /// </summary>
        public TimeControl TimeControlConfig = TimeControl.None();
        /// <summary>
        /// The white ms
        /// </summary>
        public double WhiteMs;
        /// <summary>
        /// The black ms
        /// </summary>
        public double BlackMs;
        /// <summary>
        /// The ongoing
        /// </summary>
        public GameResultKind Result = GameResultKind.Ongoing;
        /// <summary>
        /// The none
        /// </summary>
        public TerminationReason Reason = TerminationReason.None;
        /// <summary>
        /// The elapsed seconds
        /// </summary>
        public double ElapsedSeconds;
        /// <summary>
        /// The empty
        /// </summary>
        public string Summary = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string WhiteName = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string BlackName = string.Empty;
    }

    /// <summary>
    /// The chess save data class
    /// </summary>
    public sealed class ChessSaveData
    {
        /// <summary>
        /// The chess settings
        /// </summary>
        public ChessSettings Settings = new ChessSettings();
        /// <summary>
        /// The player statistics
        /// </summary>
        public PlayerStatistics Stats = new PlayerStatistics();
        /// <summary>
        /// The saved game
        /// </summary>
        public readonly List<SavedGame> SavedGames = new List<SavedGame>();
        /// <summary>
        /// The ordinal
        /// </summary>
        public readonly Dictionary<string, int> PuzzleScores = new Dictionary<string, int>(StringComparer.Ordinal);
        /// <summary>
        /// The ordinal
        /// </summary>
        public readonly HashSet<string> CompletedPuzzles = new HashSet<string>(StringComparer.Ordinal);
        /// <summary>
        /// The ordinal
        /// </summary>
        public readonly HashSet<string> CompletedLessons = new HashSet<string>(StringComparer.Ordinal);
    }

    /// <summary>
    /// The achievement definition class
    /// </summary>
    public sealed class AchievementDefinition
    {
        /// <summary>
        /// The description
        /// </summary>
        public string Id, Title, Description;
        /// <summary>
        /// Initializes a new instance of the <see cref="AchievementDefinition"/> class
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="title">The title</param>
        /// <param name="description">The description</param>
        public AchievementDefinition(string id, string title, string description) { Id = id; Title = title; Description = description; }
    }

    /// <summary>
    /// The save manager class
    /// </summary>
    public static class SaveManager
    {
        /// <summary>
        /// The header
        /// </summary>
        public const string Header = "GRANDMASTER_CHESS_SAVE_V1";
        /// <summary>
        /// The file name
        /// </summary>
        private const string FileName = "grandmaster_chess_v1.sav";
        /// <summary>
        /// The invariant culture
        /// </summary>
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>
        /// The achievement definition
        /// </summary>
        public static readonly AchievementDefinition[] Achievements =
        {
            new AchievementDefinition("first_win", "First victory", "Win your first game."),
            new AchievementDefinition("first_checkmate", "First checkmate", "Finish a game by checkmate."),
            new AchievementDefinition("ten_wins", "Ten games won", "Win ten games."),
            new AchievementDefinition("hundred_moves", "Hundred moves", "Make one hundred moves across games."),
            new AchievementDefinition("ten_puzzles", "Puzzle solver", "Solve ten puzzles."),
            new AchievementDefinition("expert_slayer", "Expert slayer", "Defeat the Expert AI."),
            new AchievementDefinition("flawless", "Flawless victory", "Win without losing a single piece."),
            new AchievementDefinition("rook_mate", "Rook mate", "Finish a game with a rook checkmate."),
            new AchievementDefinition("queen_mate", "Queen mate", "Finish a game with a queen checkmate.")
        };

        /// <summary>
        /// Gets the default directory
        /// </summary>
        /// <returns>The string</returns>
        public static string GetDefaultDirectory()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(root)) root = Path.GetTempPath();
            return Path.Combine(root, "GrandmasterChess", "Save");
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
        /// Saves the directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="data">The data</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool Save(string directory, ChessSaveData data, out string error)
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
                ChessSettings s = data.Settings ?? new ChessSettings();
                sb.AppendLine("SETTINGS|" + (int)s.Theme + "|" + s.MusicVolume + "|" + s.SfxVolume + "|" + Bool(s.ShowCoordinates) + "|" +
                              Bool(s.ShowLegalMoves) + "|" + Bool(s.ShowEvaluation) + "|" + Bool(s.Animations) + "|" +
                              Bool(s.AutoPromoteQueen) + "|" + Bool(s.ShowHints) + "|" + (int)s.DefaultDifficulty);
                PlayerStatistics st = data.Stats ?? new PlayerStatistics();
                sb.AppendLine("STATS|" + st.GamesPlayed + "|" + st.Wins + "|" + st.Losses + "|" + st.Draws + "|" +
                              st.ElapsedSeconds.ToString("R", Inv) + "|" + st.MovesPlayed + "|" + st.PuzzlesSolved + "|" +
                              st.PuzzlePoints + "|" + st.BestPuzzleStreak + "|" + st.CurrentPuzzleStreak + "|" +
                              st.HighestDifficultyBeaten + "|" + st.EstimatedRating);
                foreach (int rating in st.RatingHistory) sb.AppendLine("RATING|" + rating);
                foreach (string a in st.Achievements) sb.AppendLine("ACHIEVEMENT|" + B64(a));
                foreach (string id in data.CompletedPuzzles) sb.AppendLine("PUZZLE|" + B64(id) + "|" + (data.PuzzleScores.TryGetValue(id, out int pts) ? pts : 0));
                foreach (string id in data.CompletedLessons) sb.AppendLine("LESSON|" + B64(id));
                foreach (SavedGame g in data.SavedGames)
                {
                    sb.AppendLine("GAME|" + B64(g.Id) + "|" + B64(g.Name) + "|" + g.SavedUtc.Ticks + "|" + (int)g.Mode + "|" +
                                  (int)g.Difficulty + "|" + (int)g.HumanColor + "|" + B64(g.InitialFen) + "|" +
                                  ((int)g.TimeControlConfig.Kind) + "|" + g.TimeControlConfig.InitialSeconds + "|" + g.TimeControlConfig.IncrementSeconds + "|" +
                                  g.WhiteMs.ToString("R", Inv) + "|" + g.BlackMs.ToString("R", Inv) + "|" + (int)g.Result + "|" +
                                  (int)g.Reason + "|" + g.ElapsedSeconds.ToString("R", Inv) + "|" + B64(g.Summary) + "|" +
                                  string.Join(",", g.MovesUci) + "|" + B64(g.WhiteName) + "|" + B64(g.BlackName));
                }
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
        /// <returns>The chess save data</returns>
        public static ChessSaveData Load(string directory, out string error)
        {
            error = string.Empty;
            string path = SavePath(directory);
            if (!File.Exists(path)) { error = "No save file."; return new ChessSaveData(); }
            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                if (lines.Length == 0 || lines[0].Trim().Trim('\uFEFF') != Header)
                { error = "Unsupported or corrupted save header."; return new ChessSaveData(); }
                ChessSaveData data = new ChessSaveData();
                bool ended = false;
                for (int li = 1; li < lines.Length; li++)
                {
                    string raw = lines[li];
                    if (string.IsNullOrWhiteSpace(raw)) continue;
                    string[] p = raw.Trim().Split('|');
                    switch (p[0])
                    {
                        case "SETTINGS":
                            if (p.Length >= 11)
                            {
                                ChessSettings s = data.Settings;
                                s.Theme = (BotTheme)Clamp(int.Parse(p[1], Inv), 0, 5);
                                s.MusicVolume = Clamp(int.Parse(p[2], Inv), 0, 100);
                                s.SfxVolume = Clamp(int.Parse(p[3], Inv), 0, 100);
                                s.ShowCoordinates = p[4] == "1";
                                s.ShowLegalMoves = p[5] == "1";
                                s.ShowEvaluation = p[6] == "1";
                                s.Animations = p[7] == "1";
                                s.AutoPromoteQueen = p[8] == "1";
                                s.ShowHints = p[9] == "1";
                                s.DefaultDifficulty = (DifficultyLevel)Clamp(int.Parse(p[10], Inv), 1, 6);
                            }
                            break;
                        case "STATS":
                            if (p.Length >= 13)
                            {
                                PlayerStatistics st = data.Stats;
                                st.GamesPlayed = Math.Max(0, int.Parse(p[1], Inv));
                                st.Wins = Math.Max(0, int.Parse(p[2], Inv));
                                st.Losses = Math.Max(0, int.Parse(p[3], Inv));
                                st.Draws = Math.Max(0, int.Parse(p[4], Inv));
                                st.ElapsedSeconds = Math.Max(0, double.Parse(p[5], Inv));
                                st.MovesPlayed = Math.Max(0, int.Parse(p[6], Inv));
                                st.PuzzlesSolved = Math.Max(0, int.Parse(p[7], Inv));
                                st.PuzzlePoints = Math.Max(0, int.Parse(p[8], Inv));
                                st.BestPuzzleStreak = Math.Max(0, int.Parse(p[9], Inv));
                                st.CurrentPuzzleStreak = Math.Max(0, int.Parse(p[10], Inv));
                                st.HighestDifficultyBeaten = Clamp(int.Parse(p[11], Inv), 0, 6);
                                st.EstimatedRating = Clamp(int.Parse(p[12], Inv), 100, 4000);
                            }
                            break;
                        case "RATING":
                            if (p.Length >= 2 && data.Stats.RatingHistory.Count < 30)
                                data.Stats.RatingHistory.Add(Clamp(int.Parse(p[1], Inv), 100, 4000));
                            break;
                        case "ACHIEVEMENT":
                            if (p.Length >= 2) data.Stats.Achievements.Add(UnB64(p[1]));
                            break;
                        case "PUZZLE":
                            if (p.Length >= 3)
                            {
                                string id = UnB64(p[1]);
                                data.CompletedPuzzles.Add(id);
                                data.PuzzleScores[id] = Math.Max(0, int.Parse(p[2], Inv));
                            }
                            break;
                        case "LESSON":
                            if (p.Length >= 2) data.CompletedLessons.Add(UnB64(p[1]));
                            break;
                        case "GAME":
                            if (p.Length >= 17)
                            {
                                SavedGame g = new SavedGame
                                {
                                    Id = UnB64(p[1]), Name = UnB64(p[2])
                                };
                                long ticks = long.Parse(p[3], Inv);
                                g.SavedUtc = ticks >= DateTime.MinValue.Ticks && ticks <= DateTime.MaxValue.Ticks ? new DateTime(ticks, DateTimeKind.Utc) : DateTime.UtcNow;
                                g.Mode = (GameMode)Clamp(int.Parse(p[4], Inv), 0, 7);
                                g.Difficulty = (DifficultyLevel)Clamp(int.Parse(p[5], Inv), 1, 6);
                                g.HumanColor = (PieceColor)Clamp(int.Parse(p[6], Inv), 1, 2);
                                g.InitialFen = UnB64(p[7]);
                                g.TimeControlConfig = new TimeControl
                                {
                                    Kind = (TimeControlKind)Clamp(int.Parse(p[8], Inv), 0, 5),
                                    InitialSeconds = Clamp(int.Parse(p[9], Inv), 0, 86400),
                                    IncrementSeconds = Clamp(int.Parse(p[10], Inv), 0, 600)
                                };
                                g.TimeControlConfig.Name = g.TimeControlConfig.Kind.ToString();
                                g.WhiteMs = Math.Max(0, double.Parse(p[11], Inv));
                                g.BlackMs = Math.Max(0, double.Parse(p[12], Inv));
                                g.Result = (GameResultKind)Clamp(int.Parse(p[13], Inv), 0, 3);
                                g.Reason = (TerminationReason)Clamp(int.Parse(p[14], Inv), 0, 11);
                                g.ElapsedSeconds = Math.Max(0, double.Parse(p[15], Inv));
                                g.Summary = UnB64(p[16]);
                                if (p.Length >= 18 && !string.IsNullOrWhiteSpace(p[17]))
                                    g.MovesUci.AddRange(p[17].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                                if (p.Length >= 20) { g.WhiteName = UnB64(p[18]); g.BlackName = UnB64(p[19]); }
                                data.SavedGames.Add(g);
                            }
                            break;
                        case "END":
                            ended = true;
                            break;
                        default:
                            error = "Load failed: Unknown save record: " + p[0];
                            return new ChessSaveData();
                    }
                }
                if (!ended && lines.Length > 1) { error = "Load failed: Save file is truncated (missing END record)."; return new ChessSaveData(); }
                return data;
            }
            catch (Exception ex)
            {
                error = "Load failed: " + ex.Message;
                return new ChessSaveData();
            }
        }

        /// <summary>
        /// Clamps the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <returns>The int</returns>
        private static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));


        /// <summary>
        /// Exports the text using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="fileName">The file name</param>
        /// <param name="content">The content</param>
        /// <param name="path">The path</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool ExportText(string directory, string fileName, string content, out string path, out string error)
        {
            path = string.Empty; error = string.Empty;
            try
            {
                string root = Path.Combine(string.IsNullOrWhiteSpace(directory) ? GetDefaultDirectory() : directory, "Exports");
                Directory.CreateDirectory(root);
                string safe = Path.GetFileName(fileName ?? "export.pgn");
                if (string.IsNullOrWhiteSpace(safe)) safe = "export.pgn";
                path = Path.Combine(root, safe);
                File.WriteAllText(path, content ?? string.Empty, new UTF8Encoding(false));
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        /// <summary>
        /// Tries the read text using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="content">The content</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool TryReadText(string path, out string content, out string error)
        {
            content = string.Empty; error = string.Empty;
            try
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) { error = "File not found."; return false; }
                FileInfo info = new FileInfo(path);
                if (info.Length > 1024 * 1024) { error = "File is larger than 1 MB."; return false; }
                content = File.ReadAllText(path, Encoding.UTF8);
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        /// <summary>
        /// Lists the exports using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <returns>The files</returns>
        public static List<string> ListExports(string directory)
        {
            List<string> files = new List<string>();
            try
            {
                string root = Path.Combine(string.IsNullOrWhiteSpace(directory) ? GetDefaultDirectory() : directory, "Exports");
                if (!Directory.Exists(root)) return files;
                string[] found = Directory.GetFiles(root, "*.pgn");
                string[] fens = Directory.GetFiles(root, "*.fen");
                files.AddRange(found);
                files.AddRange(fens);
                files.Sort(StringComparer.OrdinalIgnoreCase);
                files.Reverse();
                if (files.Count > 6) files.RemoveRange(6, files.Count - 6);
            }
            catch (Exception) { }
            return files;
        }

        /// <summary>
        /// Captures the match using the specified match
        /// </summary>
        /// <param name="match">The match</param>
        /// <param name="name">The name</param>
        /// <returns>The </returns>
        public static SavedGame CaptureMatch(ChessMatch match, string name = null)
        {
            if (match == null || match.IsFinished) return null;
            SavedGame g = new SavedGame
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = string.IsNullOrWhiteSpace(name) ? match.WhiteName + " vs " + match.BlackName : name,
                SavedUtc = DateTime.UtcNow,
                Mode = match.Mode,
                Difficulty = match.Difficulty,
                HumanColor = match.HumanColor,
                InitialFen = match.InitialFen,
                TimeControlConfig = match.TimeControlConfig ?? TimeControl.None(),
                WhiteMs = match.Clocks.WhiteMilliseconds,
                BlackMs = match.Clocks.BlackMilliseconds,
                Result = match.Outcome != null ? match.Outcome.Result : GameResultKind.Ongoing,
                Reason = match.Outcome != null ? match.Outcome.Reason : TerminationReason.None,
                ElapsedSeconds = match.ElapsedSeconds,
                Summary = match.Outcome != null ? match.Outcome.Summary : string.Empty,
                WhiteName = match.WhiteName,
                BlackName = match.BlackName
            };
            foreach (ChessMove move in match.History.Moves()) g.MovesUci.Add(move.ToUci());
            return g;
        }

        /// <summary>Rebuilds a complete playable match from a persisted snapshot, validating every move.</summary>
        public static bool TryRestoreMatch(SavedGame saved, out ChessMatch match, out string error)
        {
            match = null;
            error = string.Empty;
            if (saved == null) { error = "No saved game."; return false; }
            try
            {
                TimeControl tc = saved.TimeControlConfig ?? TimeControl.None();
                string white = string.IsNullOrWhiteSpace(saved.WhiteName) ? null : saved.WhiteName;
                string black = string.IsNullOrWhiteSpace(saved.BlackName) ? null : saved.BlackName;
                match = ChessMatch.Create(saved.Mode, saved.HumanColor, saved.Difficulty, tc, white, black, saved.InitialFen, saved.Name);
                for (int i = 0; i < saved.MovesUci.Count; i++)
                {
                    if (!ChessMove.TryParseUci(saved.MovesUci[i], out ChessMove move))
                    { error = "Saved game contains an invalid move at ply " + (i + 1) + "."; match = null; return false; }
                    bool fromAi = saved.Mode == GameMode.VsAI && match.Position.SideToMove != saved.HumanColor;
                    if (!match.TryMakeMove(move, fromAi))
                    { error = "Saved game contains an illegal move at ply " + (i + 1) + "."; match = null; return false; }
                }
                match.Clocks.SetRemaining(PieceColor.White, saved.WhiteMs);
                match.Clocks.SetRemaining(PieceColor.Black, saved.BlackMs);
                match.ElapsedSeconds = saved.ElapsedSeconds;
                if (match.Outcome == null && saved.Result != GameResultKind.Ongoing)
                    match.Finish(saved.Result, saved.Reason, saved.Summary);
                return true;
            }
            catch (Exception ex)
            {
                error = "Restore failed: " + ex.Message;
                match = null;
                return false;
            }
        }
    }
}
