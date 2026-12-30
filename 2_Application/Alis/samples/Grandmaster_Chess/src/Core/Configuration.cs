// --------------------------------------------------------------------------
//  File:Configuration.cs
//  Alis: GRANDMASTER CHESS - visual themes, screen list and persistent application data
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>
    /// The rgba
    /// </summary>
    public struct Rgba
    {
        /// <summary>
        /// The 
        /// </summary>
        public byte R, G, B, A;
        /// <summary>
        /// Initializes a new instance of the <see cref="Rgba"/> class
        /// </summary>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        /// <param name="a">The </param>
        public Rgba(int r, int g, int b, int a = 255) { R = (byte)r; G = (byte)g; B = (byte)b; A = (byte)a; }
        /// <summary>
        /// Adds the alpha using the specified alpha
        /// </summary>
        /// <param name="alpha">The alpha</param>
        /// <returns>The rgba</returns>
        public Rgba WithAlpha(int alpha) => new Rgba(R, G, B, alpha);
        /// <summary>
        /// Lerps the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="t">The </param>
        /// <returns>The rgba</returns>
        public static Rgba Lerp(Rgba a, Rgba b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return new Rgba((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t), (int)(a.A + (b.A - a.A) * t));
        }
    }

    /// <summary>
    /// The board palette class
    /// </summary>
    public sealed class BoardPalette
    {
        /// <summary>
        /// The theme
        /// </summary>
        public BotTheme Theme;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string BackgroundImage = string.Empty;
        /// <summary>
        /// The muted
        /// </summary>
        public Rgba Light, Dark, Select, Legal, LastMove, Check, CheckText, Frame, HighlightText, BackgroundTop, BackgroundBottom, Accent, Muted;
    }

    /// <summary>
    /// The board themes class
    /// </summary>
    public static class BoardThemes
    {
        /// <summary>
        /// The rgba
        /// </summary>
        private static readonly BoardPalette[] Palettes =
        {
            new BoardPalette { Theme = BotTheme.ClassicWood, Name = "Classic Wood", BackgroundImage = "Backgrounds/bg_wood.bmp",
                Light = new Rgba(238, 217, 181), Dark = new Rgba(154, 104, 62), Select = new Rgba(246, 205, 84, 190), Legal = new Rgba(54, 136, 88, 175),
                LastMove = new Rgba(236, 190, 72, 115), Check = new Rgba(206, 52, 48, 210), CheckText = new Rgba(255, 245, 238), Frame = new Rgba(86, 52, 28),
                HighlightText = new Rgba(255, 248, 228), BackgroundTop = new Rgba(36, 25, 18), BackgroundBottom = new Rgba(16, 11, 8), Accent = new Rgba(224, 172, 86), Muted = new Rgba(174, 148, 116) },
            new BoardPalette { Theme = BotTheme.Marble, Name = "Marble", BackgroundImage = "Backgrounds/bg_marble.bmp",
                Light = new Rgba(238, 238, 234), Dark = new Rgba(126, 136, 148), Select = new Rgba(112, 196, 244, 195), Legal = new Rgba(56, 142, 186, 175),
                LastMove = new Rgba(124, 186, 232, 120), Check = new Rgba(214, 62, 72, 215), CheckText = new Rgba(255, 248, 248), Frame = new Rgba(70, 80, 94),
                HighlightText = new Rgba(250, 252, 255), BackgroundTop = new Rgba(42, 48, 58), BackgroundBottom = new Rgba(20, 24, 30), Accent = new Rgba(168, 198, 226), Muted = new Rgba(156, 168, 184) },
            new BoardPalette { Theme = BotTheme.DarkTournament, Name = "Dark Tournament", BackgroundImage = "Backgrounds/bg_dark.bmp",
                Light = new Rgba(132, 144, 160), Dark = new Rgba(58, 66, 84), Select = new Rgba(255, 196, 74, 195), Legal = new Rgba(92, 232, 182, 175),
                LastMove = new Rgba(255, 180, 62, 105), Check = new Rgba(236, 58, 78, 225), CheckText = new Rgba(255, 244, 244), Frame = new Rgba(26, 30, 44),
                HighlightText = new Rgba(255, 244, 214), BackgroundTop = new Rgba(16, 18, 28), BackgroundBottom = new Rgba(6, 7, 12), Accent = new Rgba(255, 192, 92), Muted = new Rgba(146, 154, 176) },
            new BoardPalette { Theme = BotTheme.ModernBlue, Name = "Modern Blue", BackgroundImage = "Backgrounds/bg_blue.bmp",
                Light = new Rgba(214, 230, 246), Dark = new Rgba(72, 114, 164), Select = new Rgba(255, 208, 96, 195), Legal = new Rgba(88, 226, 206, 175),
                LastMove = new Rgba(120, 204, 255, 120), Check = new Rgba(232, 64, 96, 220), CheckText = new Rgba(255, 248, 250), Frame = new Rgba(24, 48, 82),
                HighlightText = new Rgba(244, 250, 255), BackgroundTop = new Rgba(8, 24, 48), BackgroundBottom = new Rgba(3, 8, 20), Accent = new Rgba(86, 196, 255), Muted = new Rgba(128, 158, 198) },
            new BoardPalette { Theme = BotTheme.Emerald, Name = "Emerald", BackgroundImage = "Backgrounds/bg_emerald.bmp",
                Light = new Rgba(226, 236, 218), Dark = new Rgba(76, 124, 92), Select = new Rgba(246, 210, 96, 195), Legal = new Rgba(36, 188, 132, 175),
                LastMove = new Rgba(244, 226, 128, 105), Check = new Rgba(214, 56, 74, 220), CheckText = new Rgba(255, 250, 244), Frame = new Rgba(24, 62, 42),
                HighlightText = new Rgba(250, 255, 238), BackgroundTop = new Rgba(8, 32, 22), BackgroundBottom = new Rgba(3, 12, 8), Accent = new Rgba(118, 226, 162), Muted = new Rgba(126, 170, 146) },
            new BoardPalette { Theme = BotTheme.RoyalGold, Name = "Royal Gold", BackgroundImage = "Backgrounds/bg_gold.bmp",
                Light = new Rgba(246, 232, 200), Dark = new Rgba(122, 82, 128), Select = new Rgba(255, 214, 88, 205), Legal = new Rgba(255, 190, 86, 175),
                LastMove = new Rgba(255, 214, 122, 110), Check = new Rgba(218, 48, 80, 220), CheckText = new Rgba(255, 248, 240), Frame = new Rgba(58, 30, 58),
                HighlightText = new Rgba(255, 248, 224), BackgroundTop = new Rgba(28, 12, 34), BackgroundBottom = new Rgba(8, 4, 14), Accent = new Rgba(244, 194, 86), Muted = new Rgba(178, 152, 180) }
        };

        /// <summary>
        /// Gets the value of the all
        /// </summary>
        public static IReadOnlyList<BoardPalette> All => Palettes;

        /// <summary>
        /// Gets the theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The board palette</returns>
        public static BoardPalette Get(BotTheme theme)
        {
            for (int i = 0; i < Palettes.Length; i++) if (Palettes[i].Theme == theme) return Palettes[i];
            return Palettes[0];
        }

        /// <summary>
        /// Nexts the theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The bot theme</returns>
        public static BotTheme Next(BotTheme theme) => (BotTheme)(((int)theme + 1) % Palettes.Length);
        /// <summary>
        /// Previouses the theme
        /// </summary>
        /// <param name="theme">The theme</param>
        /// <returns>The bot theme</returns>
        public static BotTheme Previous(BotTheme theme) => (BotTheme)(((int)theme + Palettes.Length - 1) % Palettes.Length);
    }

    /// <summary>
    /// The chess screen enum
    /// </summary>
    public enum ChessScreen
    {
        /// <summary>
        /// The main menu chess screen
        /// </summary>
        MainMenu, /// <summary>
/// The play setup chess screen
/// </summary>
PlaySetup, /// <summary>
/// The game chess screen
/// </summary>
Game, /// <summary>
/// The puzzles chess screen
/// </summary>
Puzzles, /// <summary>
/// The training chess screen
/// </summary>
Training, /// <summary>
/// The analysis chess screen
/// </summary>
Analysis, /// <summary>
/// The openings chess screen
/// </summary>
Openings, /// <summary>
/// The statistics chess screen
/// </summary>
Statistics, /// <summary>
/// The options chess screen
/// </summary>
Options, /// <summary>
/// The editor chess screen
/// </summary>
Editor, /// <summary>
/// The saved games chess screen
/// </summary>
SavedGames
    }

    /// <summary>
    /// The game setup mode enum
    /// </summary>
    public enum GameSetupMode { /// <summary>
/// The play vs ai game setup mode
/// </summary>
PlayVsAI, /// <summary>
/// The local two players game setup mode
/// </summary>
LocalTwoPlayers, /// <summary>
/// The analysis board game setup mode
/// </summary>
AnalysisBoard, /// <summary>
/// The free play game setup mode
/// </summary>
FreePlay }

    /// <summary>Application-level coordinator for persistence, settings, saved games and progression.</summary>
    public sealed class GameConfiguration
    {
        /// <summary>
        /// The directory
        /// </summary>
        public readonly string Directory;
        /// <summary>
        /// The data
        /// </summary>
        public ChessSaveData Data;
        /// <summary>
        /// The empty
        /// </summary>
        public string LastError = string.Empty;
        /// <summary>
        /// The last unlocked count
        /// </summary>
        public int LastUnlockedCount;
        /// <summary>
        /// The list
        /// </summary>
        public readonly List<string> LastUnlocked = new List<string>();

        /// <summary>
        /// Initializes a new instance of the <see cref="GameConfiguration"/> class
        /// </summary>
        /// <param name="directory">The directory</param>
        public GameConfiguration(string directory = null)
        {
            Directory = string.IsNullOrWhiteSpace(directory) ? SaveManager.GetDefaultDirectory() : directory;
            Data = SaveManager.Load(Directory, out string error);
            if (!string.IsNullOrEmpty(error) && error != "No save file.") LastError = error;
        }

        /// <summary>
        /// Gets the value of the settings
        /// </summary>
        public ChessSettings Settings => Data.Settings;
        /// <summary>
        /// Gets the value of the stats
        /// </summary>
        public PlayerStatistics Stats => Data.Stats;
        /// <summary>
        /// Gets the value of the palette
        /// </summary>
        public BoardPalette Palette => BoardThemes.Get(Settings.Theme);

        /// <summary>
        /// Saves this instance
        /// </summary>
        /// <returns>The ok</returns>
        public bool Save()
        {
            bool ok = SaveManager.Save(Directory, Data, out string error);
            LastError = error;
            return ok;
        }

        /// <summary>
        /// Reloads this instance
        /// </summary>
        public void Reload()
        {
            Data = SaveManager.Load(Directory, out string error);
            LastError = string.IsNullOrEmpty(error) || error == "No save file." ? string.Empty : error;
        }

        /// <summary>
        /// Records the finished match using the specified match
        /// </summary>
        /// <param name="match">The match</param>
        /// <returns>The ids</returns>
        public List<string> RecordFinishedMatch(ChessMatch match)
        {
            List<string> ids = StatisticsManager.RecordGame(Data, match);
            LastUnlocked.Clear();
            LastUnlocked.AddRange(ids);
            LastUnlockedCount = ids.Count;
            if (ids.Count > 0 || match != null) Save();
            return ids;
        }

        /// <summary>
        /// Records the puzzle session using the specified session
        /// </summary>
        /// <param name="session">The session</param>
        /// <param name="lesson">The lesson</param>
        /// <param name="training">The training</param>
        /// <returns>The ids</returns>
        public List<string> RecordPuzzleSession(PuzzleSession session, bool lesson = false, TrainingLesson training = null)
        {
            List<string> ids = StatisticsManager.RecordPuzzle(Data, session);
            if (lesson && training != null && session != null && session.Solved) StatisticsManager.RecordLesson(Data, training);
            LastUnlocked.Clear();
            LastUnlocked.AddRange(ids);
            LastUnlockedCount = ids.Count;
            if (session != null && session.Solved) Save();
            return ids;
        }

        /// <summary>
        /// Saves the match using the specified match
        /// </summary>
        /// <param name="match">The match</param>
        /// <param name="name">The name</param>
        /// <returns>The snapshot</returns>
        public SavedGame SaveMatch(ChessMatch match, string name = null)
        {
            if (match == null || match.IsFinished) return null;
            SavedGame snapshot = SaveManager.CaptureMatch(match, name);
            if (snapshot == null) return null;
            int existing = Data.SavedGames.FindIndex(g => g.Mode == snapshot.Mode && g.InitialFen == snapshot.InitialFen &&
                                                         g.MovesUci.SequenceEqual(snapshot.MovesUci) && g.HumanColor == snapshot.HumanColor);
            if (existing >= 0) Data.SavedGames.RemoveAt(existing);
            Data.SavedGames.Insert(0, snapshot);
            while (Data.SavedGames.Count > 12) Data.SavedGames.RemoveAt(Data.SavedGames.Count - 1);
            Save();
            return snapshot;
        }

        /// <summary>
        /// Loads the saved using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="match">The match</param>
        /// <returns>The ok</returns>
        public bool LoadSaved(string id, out ChessMatch match)
        {
            match = null;
            SavedGame game = Data.SavedGames.FirstOrDefault(g => g.Id == id) ?? Data.SavedGames.FirstOrDefault();
            if (game == null) { LastError = "No saved game available."; return false; }
            bool ok = SaveManager.TryRestoreMatch(game, out match, out string error);
            LastError = error;
            return ok;
        }

        /// <summary>
        /// Deletes the saved using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        public void DeleteSaved(string id)
        {
            Data.SavedGames.RemoveAll(g => g.Id == id);
            Save();
        }

        /// <summary>
        /// Mosts the recent saved
        /// </summary>
        /// <returns>The best</returns>
        public SavedGame MostRecentSaved()
        {
            SavedGame best = null;
            for (int i = 0; i < Data.SavedGames.Count; i++)
                if (best == null || Data.SavedGames[i].SavedUtc > best.SavedUtc) best = Data.SavedGames[i];
            return best;
        }
    }
}
