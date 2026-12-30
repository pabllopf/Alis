using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using Alis.Extension.Language.Translator;
using Alis.Sample.GrandmasterChess;
using Xunit;

namespace Alis.Sample.GrandmasterChess.Tests
{
    /// <summary>
    /// The persistence assets tests class
    /// </summary>
    public sealed class PersistenceAssetsTests
    {
        /// <summary>
        /// Temps the dir
        /// </summary>
        /// <returns>The string</returns>
        private static string TempDir() => Path.Combine(Path.GetTempPath(), "GrandmasterChessTests", Guid.NewGuid().ToString("N"));

        /// <summary>
        /// Tests that save data should round trip settings stats puzzles achievements and games
        /// </summary>
        [Fact]
        public void SaveData_ShouldRoundTripSettingsStatsPuzzlesAchievementsAndGames()
        {
            string dir = TempDir();
            GameConfiguration config = new GameConfiguration(dir);
            config.Settings.Theme = BotTheme.Emerald;
            config.Settings.MusicVolume = 33;
            config.Settings.SfxVolume = 81;
            config.Settings.ShowCoordinates = false;
            config.Settings.ShowLegalMoves = false;
            config.Settings.ShowEvaluation = false;
            config.Settings.Animations = false;
            config.Settings.AutoPromoteQueen = true;
            config.Settings.ShowHints = false;
            config.Settings.DefaultDifficulty = DifficultyLevel.Expert;
            config.Stats.GamesPlayed = 12;
            config.Stats.Wins = 7;
            config.Stats.Losses = 4;
            config.Stats.Draws = 1;
            config.Stats.ElapsedSeconds = 4321.5;
            config.Stats.MovesPlayed = 500;
            config.Stats.PuzzlesSolved = 3;
            config.Stats.PuzzlePoints = 450;
            config.Stats.BestPuzzleStreak = 4;
            config.Stats.CurrentPuzzleStreak = 2;
            config.Stats.HighestDifficultyBeaten = 5;
            config.Stats.EstimatedRating = 1642;
            config.Stats.RatingHistory.Add(1210);
            config.Stats.RatingHistory.Add(1642);
            config.Stats.Achievements.Add("first_win");
            config.Data.CompletedPuzzles.Add("p01");
            config.Data.PuzzleScores["p01"] = 100;
            config.Data.CompletedPuzzles.Add("p03");
            config.Data.PuzzleScores["p03"] = 175;
            config.Data.CompletedLessons.Add("t01");

            ChessMatch match = ChessMatch.Create(GameMode.VsAI, PieceColor.White, DifficultyLevel.Hard,
                TimeControl.Preset(TimeControlKind.Rapid, "Rapid 10+5", 600, 5), "Hero", "Engine");
            foreach (string san in new[] { "e4", "e5", "Nf3", "Nc6", "Bc4" })
            {
                Assert.True(PGNManager.TryParseSan(match.Position, san, out ChessMove move));
                bool fromAi = match.Position.SideToMove != match.HumanColor;
                Assert.True(match.TryMakeMove(move, fromAi));
            }
            match.Tick(17.25);
            SavedGame saved = config.SaveMatch(match, "Rapid classic");
            Assert.NotNull(saved);
            Assert.True(config.Save());
            Assert.True(File.Exists(SaveManager.SavePath(dir)));
            Assert.False(File.ReadAllBytes(SaveManager.SavePath(dir)).Take(3).SequenceEqual(new byte[] { 0xEF, 0xBB, 0xBF }));

            GameConfiguration loaded = new GameConfiguration(dir);
            Assert.Equal(string.Empty, loaded.LastError);
            Assert.Equal(BotTheme.Emerald, loaded.Settings.Theme);
            Assert.Equal(33, loaded.Settings.MusicVolume);
            Assert.Equal(81, loaded.Settings.SfxVolume);
            Assert.False(loaded.Settings.ShowCoordinates);
            Assert.False(loaded.Settings.ShowLegalMoves);
            Assert.False(loaded.Settings.ShowEvaluation);
            Assert.False(loaded.Settings.Animations);
            Assert.True(loaded.Settings.AutoPromoteQueen);
            Assert.False(loaded.Settings.ShowHints);
            Assert.Equal(DifficultyLevel.Expert, loaded.Settings.DefaultDifficulty);
            Assert.Equal(12, loaded.Stats.GamesPlayed);
            Assert.Equal(7, loaded.Stats.Wins);
            Assert.Equal(4321.5, loaded.Stats.ElapsedSeconds, 3);
            Assert.Equal(1642, loaded.Stats.EstimatedRating);
            Assert.Equal(new[] { 1210, 1642 }, loaded.Stats.RatingHistory);
            Assert.Contains("first_win", loaded.Stats.Achievements);
            Assert.Contains("p01", loaded.Data.CompletedPuzzles);
            Assert.Equal(175, loaded.Data.PuzzleScores["p03"]);
            Assert.Contains("t01", loaded.Data.CompletedLessons);
            Assert.Single(loaded.Data.SavedGames);

            Assert.True(loaded.LoadSaved(saved.Id, out ChessMatch restored));
            Assert.NotNull(restored);
            Assert.Equal(GameMode.VsAI, restored.Mode);
            Assert.Equal(PieceColor.White, restored.HumanColor);
            Assert.Equal(DifficultyLevel.Hard, restored.Difficulty);
            Assert.Equal(match.Fen, restored.Fen);
            Assert.Equal(match.History.SanMoves(), restored.History.SanMoves());
            Assert.Equal(match.Clocks.WhiteMilliseconds, restored.Clocks.WhiteMilliseconds, 2);
            Assert.Equal(match.Clocks.BlackMilliseconds, restored.Clocks.BlackMilliseconds, 2);
            Assert.Equal("Hero", restored.WhiteName);
            Assert.Equal(175, loaded.Data.PuzzleScores["p03"]);
        }

        /// <summary>
        /// Tests that save data should reject corrupt truncated and unknown files without throwing
        /// </summary>
        [Fact]
        public void SaveData_ShouldRejectCorruptTruncatedAndUnknownFilesWithoutThrowing()
        {
            string dir = TempDir();
            Directory.CreateDirectory(dir);
            string path = SaveManager.SavePath(dir);
            File.WriteAllText(path, "garbage\nSETTINGS|1");
            ChessSaveData corrupt = SaveManager.Load(dir, out string error);
            Assert.NotEqual(string.Empty, error);
            Assert.Equal(0, corrupt.Stats.GamesPlayed);
            Assert.Equal(ChessSettingsDefaults.Music, corrupt.Settings.MusicVolume);

            string goodDir = TempDir();
            Assert.True(SaveManager.Save(goodDir, new ChessSaveData(), out _));
            string goodPath = SaveManager.SavePath(goodDir);
            string[] lines = File.ReadAllLines(goodPath);
            File.WriteAllLines(goodPath, lines.Take(lines.Length - 1).ToArray());
            ChessSaveData truncated = SaveManager.Load(goodDir, out error);
            Assert.Contains("truncated", error, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(0, truncated.Stats.GamesPlayed);

            string unknownDir = TempDir();
            Directory.CreateDirectory(unknownDir);
            File.WriteAllText(SaveManager.SavePath(unknownDir), SaveManager.Header + "\nBOGUS|x\nEND\n");
            ChessSaveData unknown = SaveManager.Load(unknownDir, out error);
            Assert.Contains("Unknown", error);
            Assert.Equal(0, unknown.DataCount());

            string emptyDir = TempDir();
            ChessSaveData none = SaveManager.Load(emptyDir, out error);
            Assert.Equal("No save file.", error);
            Assert.NotNull(none.Settings);
        }

        /// <summary>
        /// Tests that saved game should preserve custom position castling and reject tampered moves
        /// </summary>
        [Fact]
        public void SavedGame_ShouldPreserveCustomPositionCastlingAndRejectTamperedMoves()
        {
            string dir = TempDir();
            GameConfiguration config = new GameConfiguration(dir);
            ChessMatch match = ChessMatch.Create(GameMode.Local, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(), "A", "B",
                "r3k2r/pppq1ppp/8/3p4/4P3/8/PPPP1PPP/R2QK2R w KQkq - 0 1");
            foreach (string san in new[] { "O-O", "O-O-O", "d4" })
            {
                Assert.True(PGNManager.TryParseSan(match.Position, san, out ChessMove move));
                Assert.True(match.TryMakeMove(move));
            }
            SavedGame saved = config.SaveMatch(match, "Castling lab");
            Assert.NotNull(saved);
            Assert.True(SaveManager.TryRestoreMatch(saved, out ChessMatch restored, out string error), error);
            Assert.Equal(match.Fen, restored.Fen);
            Assert.Equal(3, restored.History.TotalPlies);
            Assert.True(restored.Position.Get(62).Is(PieceColor.White, PieceType.King));
            Assert.True(restored.Position.Get(2).Is(PieceColor.Black, PieceType.King));

            SavedGame tampered = new SavedGame { Id = "bad", InitialFen = FENManager.StartFen, Mode = GameMode.Local };
            tampered.MovesUci.Add("e2e4");
            tampered.MovesUci.Add("e7e5");
            tampered.MovesUci.Add("e1e3"); // illegal king jump
            Assert.False(SaveManager.TryRestoreMatch(tampered, out _, out error));
            Assert.Contains("illegal", error, StringComparison.OrdinalIgnoreCase);
            SavedGame invalidFen = new SavedGame { Id = "bad2", InitialFen = "not a fen" };
            Assert.False(SaveManager.TryRestoreMatch(invalidFen, out _, out error));
            Assert.NotEqual(string.Empty, error);
        }

        /// <summary>
        /// Tests that configuration should record match once persist progression and unlock achievements
        /// </summary>
        [Fact]
        public void Configuration_ShouldRecordMatchOncePersistProgressionAndUnlockAchievements()
        {
            string dir = TempDir();
            GameConfiguration config = new GameConfiguration(dir);
            ChessMatch match = ChessMatch.Create(GameMode.VsAI, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(), "Player", "Engine");
            foreach (string san in new[] { "e4", "e5", "Bc4", "Nc6", "Qh5", "Nf6", "Qxf7#" })
            {
                Assert.True(PGNManager.TryParseSan(match.Position, san, out ChessMove move));
                bool fromAi = match.Position.SideToMove != match.HumanColor;
                Assert.True(match.TryMakeMove(move, fromAi));
            }
            Assert.True(match.IsFinished);
            List<string> unlocked = config.RecordFinishedMatch(match);
            Assert.Contains("first_win", unlocked);
            Assert.Contains("first_checkmate", unlocked);
            Assert.Contains("queen_mate", unlocked);
            Assert.Contains("flawless", unlocked);
            Assert.Equal(1, config.Stats.GamesPlayed);
            Assert.Equal(1, config.Stats.Wins);
            Assert.Equal(7, config.Stats.MovesPlayed);
            Assert.True(match.StatsRecorded);
            Assert.True(match.Outcome.RatingBefore > 0);
            Assert.True(match.Outcome.RatingAfter > match.Outcome.RatingBefore);
            Assert.Equal(match.Outcome.RatingAfter, config.Stats.EstimatedRating);
            Assert.Contains(config.Stats.EstimatedRating, config.Stats.RatingHistory);
            List<string> second = config.RecordFinishedMatch(match);
            Assert.Empty(second);
            Assert.Equal(1, config.Stats.GamesPlayed);

            GameConfiguration reloaded = new GameConfiguration(dir);
            Assert.Equal(1, reloaded.Stats.GamesPlayed);
            Assert.Equal(1, reloaded.Stats.Wins);
            Assert.Contains("queen_mate", reloaded.Stats.Achievements);
            Assert.Equal(config.Stats.EstimatedRating, reloaded.Stats.EstimatedRating);

            ChessMatch loss = ChessMatch.Create(GameMode.VsAI, PieceColor.White, DifficultyLevel.Master, TimeControl.None(), "Player", "Engine");
            loss.Resign(PieceColor.White);
            reloaded.RecordFinishedMatch(loss);
            Assert.Equal(2, reloaded.Stats.GamesPlayed);
            Assert.Equal(1, reloaded.Stats.Losses);
            Assert.Equal(1, reloaded.Stats.Wins);
            Assert.InRange(reloaded.Stats.EstimatedRating, 100, 4000);
        }

        /// <summary>
        /// Tests that puzzle progression should award points once and keep best score
        /// </summary>
        [Fact]
        public void PuzzleProgression_ShouldAwardPointsOnceAndKeepBestScore()
        {
            string dir = TempDir();
            GameConfiguration config = new GameConfiguration(dir);
            PuzzleSession session = new PuzzleSession(PuzzleManager.Get("p01"));
            Assert.True(PGNManager.TryParseSan(session.Match.Position, "Ra8#", out ChessMove move));
            Assert.True(session.TryMove(move));
            config.RecordPuzzleSession(session);
            Assert.Equal(1, config.Stats.PuzzlesSolved);
            Assert.Equal(100, config.Stats.PuzzlePoints);
            Assert.Equal(1, config.Stats.CurrentPuzzleStreak);
            config.RecordPuzzleSession(session); // same puzzle again must not inflate lifetime stats
            Assert.Equal(1, config.Stats.PuzzlesSolved);
            Assert.Equal(100, config.Stats.PuzzlePoints);
            GameConfiguration reloaded = new GameConfiguration(dir);
            Assert.Contains("p01", reloaded.Data.CompletedPuzzles);
            Assert.Equal(100, reloaded.Data.PuzzleScores["p01"]);
            Assert.Equal(1, reloaded.Stats.BestPuzzleStreak);
        }

        /// <summary>
        /// Tests that export import files should write and read pgn and fen with validation
        /// </summary>
        [Fact]
        public void ExportImportFiles_ShouldWriteAndReadPgnAndFenWithValidation()
        {
            string dir = TempDir();
            ChessMatch match = ChessMatch.Create(GameMode.Local, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(), "W", "B");
            foreach (string san in new[] { "e4", "c5", "Nf3", "d6", "d4", "cxd4", "Nxd4" })
            {
                Assert.True(PGNManager.TryParseSan(match.Position, san, out ChessMove move));
                Assert.True(match.TryMakeMove(move));
            }
            Assert.True(SaveManager.ExportText(dir, "sample.pgn", match.ExportPgn(), out string pgnPath, out string error), error);
            Assert.True(SaveManager.ExportText(dir, "sample.fen", match.Fen, out string fenPath, out error), error);
            Assert.True(SaveManager.TryReadText(pgnPath, out string pgn, out error), error);
            Assert.True(PGNManager.TryImport(pgn, out PgnGame imported, out error), error);
            Assert.Equal(match.History.SanMoves(), imported.SanMoves);
            Assert.True(SaveManager.TryReadText(fenPath, out string fen, out error), error);
            Assert.True(FENManager.TryParse(fen, out ChessPosition loaded, out error), error);
            Assert.Equal(match.Fen, FENManager.ToFen(loaded));
            List<string> exports = SaveManager.ListExports(dir);
            Assert.Equal(2, exports.Count);
            Assert.False(SaveManager.TryReadText(Path.Combine(dir, "missing.pgn"), out _, out error));
        }

        /// <summary>
        /// Tests that localization tables should exist in english spanish and french with parity
        /// </summary>
        [Fact]
        public void LocalizationTables_ShouldExistInEnglishSpanishAndFrenchWithParity()
        {
            SampleLocalization.Initialize(typeof(ChessPosition).Assembly);
            IReadOnlyDictionary<string, string> en = SampleLocalization.Table("en");
            IReadOnlyDictionary<string, string> es = SampleLocalization.Table("es");
            IReadOnlyDictionary<string, string> fr = SampleLocalization.Table("fr");
            Assert.True(en.Count > 100);
            Assert.Equal(en.Keys.OrderBy(k => k), es.Keys.OrderBy(k => k));
            Assert.Equal(en.Keys.OrderBy(k => k), fr.Keys.OrderBy(k => k));
            Assert.Equal("GRANDMASTER CHESS", en["GRANDMASTER CHESS"]);
            Assert.Equal("JUGAR", es["PLAY"]);
            Assert.Equal("JOUER", fr["PLAY"]);
            Assert.NotEqual(en["PLAY"], es["PLAY"]);
            Assert.NotEqual(en["PLAY"], fr["PLAY"]);
            Assert.NotEqual(en["STATISTICS"], es["STATISTICS"]);
            Assert.NotEqual(en["STATISTICS"], fr["STATISTICS"]);
            Assert.Equal("JUGAR", SampleLocalization.TranslateForLanguage("es", "PLAY"));
            Assert.Equal("JOUER", SampleLocalization.TranslateForLanguage("fr", "PLAY"));
            Assert.Equal("PLAY", SampleLocalization.TranslateForLanguage("en", "PLAY"));
            Assert.True(SampleLocalization.HasTranslation("fr", "OPTIONS"));
            Assert.True(SampleLocalization.HasTranslation("es", "OPENINGS"));
            foreach (string key in en.Keys) Assert.False(string.IsNullOrWhiteSpace(es[key]), "Empty Spanish translation: " + key);
            foreach (string key in en.Keys) Assert.False(string.IsNullOrWhiteSpace(fr[key]), "Empty French translation: " + key);
        }

        /// <summary>
        /// Tests that embedded assets should contain all sprites boards icons backgrounds and audio
        /// </summary>
        [Fact]
        public void EmbeddedAssets_ShouldContainAllSpritesBoardsIconsBackgroundsAndAudio()
        {
            Assembly assembly = typeof(ChessPosition).Assembly;
            string resource = assembly.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("Alis.Assets.assets.zip", StringComparison.Ordinal));
            Assert.False(string.IsNullOrEmpty(resource));
            using Stream stream = assembly.GetManifestResourceStream(resource);
            using ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read);
            HashSet<string> names = new HashSet<string>(zip.Entries.Select(e => e.FullName.Replace('\\', '/')), StringComparer.OrdinalIgnoreCase);
            string[] pieces = { "white_pawn", "white_knight", "white_bishop", "white_rook", "white_queen", "white_king", "black_pawn", "black_knight", "black_bishop", "black_rook", "black_queen", "black_king" };
            foreach (string p in pieces) Assert.Contains("Pieces/" + p + ".bmp", names);
            foreach (string theme in new[] { "wood", "marble", "dark", "blue", "emerald", "gold" })
            {
                Assert.Contains("Boards/board_" + theme + ".bmp", names);
                Assert.Contains("Backgrounds/bg_" + theme + ".bmp", names);
            }
            Assert.Contains("Backgrounds/bg_menu.bmp", names);
            Assert.Contains("app.bmp", names);
            foreach (string icon in new[] { "eval", "clock", "trophy", "puzzle", "undo", "hint" }) Assert.Contains("Icons/icon_" + icon + ".bmp", names);
            string[] sfx = { "select", "move", "capture", "check", "checkmate", "castle", "promote", "illegal", "clock", "victory", "defeat", "toggle" };
            foreach (string cue in sfx) Assert.Contains("Audio/sfx_" + cue + ".wav", names);
            Assert.Contains("Audio/music_menu.wav", names);
            Assert.Contains("Audio/music_train.wav", names);
            Assert.True(names.Count >= 46, "Expected complete asset pack, found " + names.Count + " files.");

            ZipArchiveEntry piece = zip.GetEntry("Pieces/white_queen.bmp");
            Assert.NotNull(piece);
            using (Stream s = piece.Open())
            {
                byte[] header = new byte[2];
                Assert.Equal(2, s.Read(header, 0, 2));
                Assert.Equal((byte)'B', header[0]);
                Assert.Equal((byte)'M', header[1]);
            }
            ZipArchiveEntry music = zip.GetEntry("Audio/music_menu.wav");
            Assert.NotNull(music);
            using (Stream s = music.Open())
            {
                byte[] header = new byte[4];
                Assert.Equal(4, s.Read(header, 0, 4));
                Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(header));
            }
            ZipArchiveEntry board = zip.GetEntry("Boards/board_emerald.bmp");
            Assert.NotNull(board);
            Assert.True(board.Length > 10000);
            Assert.True(music.Length > 100000);
        }

        /// <summary>
        /// Tests that themes should expose six distinct palettes and descriptions
        /// </summary>
        [Fact]
        public void Themes_ShouldExposeSixDistinctPalettesAndDescriptions()
        {
            Assert.Equal(6, BoardThemes.All.Count);
            Assert.Equal(6, BoardThemes.All.Select(t => t.Theme).Distinct().Count());
            Assert.Equal(6, BoardThemes.All.Select(t => t.Name).Distinct().Count());
            Assert.Equal(BoardThemes.All.Select(t => t.Light.R + "," + t.Light.G + "," + t.Light.B).Distinct().Count(), 6);
            BotTheme theme = BotTheme.ClassicWood;
            for (int i = 0; i < 6; i++) theme = BoardThemes.Next(theme);
            Assert.Equal(BotTheme.ClassicWood, theme);
            Assert.Equal(BotTheme.RoyalGold, BoardThemes.Previous(BotTheme.ClassicWood));
        }
    }

    /// <summary>
    /// The chess settings defaults class
    /// </summary>
    internal static class ChessSettingsDefaults
    {
        /// <summary>
        /// The music
        /// </summary>
        public const int Music = 55;
    }

    /// <summary>
    /// The save test extensions class
    /// </summary>
    internal static class SaveTestExtensions
    {
        /// <summary>
        /// Datas the count using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <returns>The int</returns>
        public static int DataCount(this ChessSaveData data) => data.SavedGames.Count + data.CompletedPuzzles.Count + data.CompletedLessons.Count + data.Stats.GamesPlayed;
    }
}
