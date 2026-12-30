using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using Alis.Extension.Language.Translator;
using Alis.Sample.Minesweeper;
using Xunit;

namespace Alis.Sample.Minesweeper.Tests
{
    /// <summary>
    /// The persistence tests class
    /// </summary>
    public sealed class PersistenceTests
    {
        /// <summary>
        /// Temps the dir
        /// </summary>
        /// <returns>The string</returns>
        private static string TempDir() => Path.Combine(Path.GetTempPath(), "MinesweeperTests", Guid.NewGuid().ToString("N"));

        /// <summary>
        /// Configs the w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="mines">The mines</param>
        /// <param name="questions">The questions</param>
        /// <param name="noGuessing">The no guessing</param>
        /// <returns>The board config</returns>
        private static BoardConfig Config(int w, int h, int mines, bool questions = true, bool noGuessing = false)
            => new BoardConfig { Width = w, Height = h, Mines = mines, AllowQuestionMarks = questions, NoGuessing = noGuessing, ProtectNeighbors = true };

        /// <summary>
        /// Wins the session using the specified session
        /// </summary>
        /// <param name="session">The session</param>
        /// <param name="first">The first</param>
        private static void WinSession(GameSession session, int first = 0)
        {
            if (!session.Board.Generated) session.Reveal(first);
            int guard = 0;
            while (!session.IsFinished && guard++ < session.Config.CellCount + 8)
            {
                bool progress = false;
                for (int i = 0; i < session.Board.CellCount; i++)
                {
                    if (session.Board.IsMineAt(i) || session.Board.IsRevealedAt(i) || session.Board.IsFlagged(i)) continue;
                    session.Reveal(i);
                    progress = true;
                    if (session.IsFinished) return;
                }
                if (!progress) return;
            }
        }

        /// <summary>
        /// Tests that settings stats achievements records and history should round trip
        /// </summary>
        [Fact]
        public void SettingsStatsAchievementsRecordsAndHistory_ShouldRoundTrip()
        {
            string dir = TempDir();
            GameConfiguration config = new GameConfiguration(dir);
            MinesweeperSettings s = config.Settings;
            s.Theme = VisualTheme.Neon;
            s.MusicVolume = 17;
            s.SfxVolume = 83;
            s.CellSize = CellSizeOption.Large;
            s.Animations = false;
            s.Particles = false;
            s.InteractionSounds = false;
            s.ConfirmRestart = false;
            s.QuestionMarksEnabled = false;
            s.ReducedMotion = true;
            s.KeyboardCursor = false;
            s.LeftHandedMouse = true;
            s.NoGuessing = true;
            s.TimeAttackPenaltySeconds = 9;
            s.ShowSolverStatus = false;

            DateTime day = new DateTime(2026, 12, 29, 0, 0, 0, DateTimeKind.Utc);
            GameSession daily = GameSession.Create(GameMode.DailyChallenge, DifficultyLevel.Beginner, null, null, day, true, false, 5);
            WinSession(daily, 0);
            Assert.True(daily.Status == BoardStatus.Won);
            List<string> unlocked = config.RecordFinishedSession(daily);
            Assert.Contains("first_win", unlocked);
            Assert.Contains("daily_champion", unlocked);

            GameSession custom = GameSession.Create(GameMode.Custom, DifficultyLevel.Custom, Config(6, 6, 5), 777UL, null, true, false, 5);
            WinSession(custom, 0);
            config.RecordFinishedSession(custom);
            Assert.Equal(2, config.Data.Overall.Wins);
            Assert.Equal(2, config.Data.History.Count);
            Assert.Equal(2, config.Data.Leaderboard.Count);
            Assert.Equal(1, config.Data.Daily.Count);
            Assert.True(config.Save());

            GameConfiguration loaded = new GameConfiguration(dir);
            Assert.Equal(string.Empty, loaded.LastError);
            MinesweeperSettings ls = loaded.Settings;
            Assert.Equal(VisualTheme.Neon, ls.Theme);
            Assert.Equal(17, ls.MusicVolume);
            Assert.Equal(83, ls.SfxVolume);
            Assert.Equal(CellSizeOption.Large, ls.CellSize);
            Assert.False(ls.Animations);
            Assert.False(ls.Particles);
            Assert.False(ls.InteractionSounds);
            Assert.False(ls.ConfirmRestart);
            Assert.False(ls.QuestionMarksEnabled);
            Assert.True(ls.ReducedMotion);
            Assert.False(ls.KeyboardCursor);
            Assert.True(ls.LeftHandedMouse);
            Assert.True(ls.NoGuessing);
            Assert.Equal(9, ls.TimeAttackPenaltySeconds);
            Assert.False(ls.ShowSolverStatus);
            Assert.Equal(2, loaded.Data.Overall.GamesPlayed);
            Assert.Equal(2, loaded.Data.Overall.Wins);
            Assert.Equal(0, loaded.Data.Overall.Losses);
            Assert.Equal(2, loaded.Data.Overall.CurrentStreak);
            Assert.Equal(2, loaded.Data.Overall.BestStreak);
            Assert.Equal(2, loaded.Data.Overall.PerfectGames);
            Assert.Equal(2, loaded.Data.History.Count);
            Assert.Equal(2, loaded.Data.Leaderboard.Count);
            Assert.True(loaded.Data.Leaderboard[0].TimeSeconds <= loaded.Data.Leaderboard[1].TimeSeconds);
            Assert.Contains("first_win", loaded.Data.Achievements);
            Assert.Contains("daily_champion", loaded.Data.Achievements);
            Assert.Contains("perfect_sweep", loaded.Data.Achievements);
            DailyRecord record = loaded.GetDailyRecord(day, DifficultyLevel.Beginner);
            Assert.NotNull(record);
            Assert.True(record.Completed);
            Assert.Equal(1, record.Attempts);
            Assert.True(record.BestTime >= 0);
            string bucketKey = ModeRules.BucketKey(GameMode.Custom, DifficultyLevel.Custom, Config(6, 6, 5));
            Assert.Equal(1, loaded.Data.Buckets[bucketKey].Wins);
            Assert.Equal(1, loaded.Data.Buckets[bucketKey].GamesPlayed);
            string dailyKey = ModeRules.BucketKey(GameMode.DailyChallenge, DifficultyLevel.Beginner, Config(9, 9, 10));
            Assert.Equal(1, loaded.Data.Buckets[dailyKey].Wins);
        }

        /// <summary>
        /// Tests that save file should reject corrupt truncated unknown and impossible data
        /// </summary>
        [Fact]
        public void SaveFile_ShouldRejectCorruptTruncatedUnknownAndImpossibleData()
        {
            string dir = TempDir();
            Directory.CreateDirectory(dir);
            string path = MinesweeperSaveSystem.SavePath(dir);
            File.WriteAllText(path, "garbage\nSETTINGS|1");
            MinesweeperSaveData d = MinesweeperSaveSystem.Load(dir, out string error);
            Assert.NotEqual(string.Empty, error);
            Assert.Equal(0, d.Overall.GamesPlayed);
            Assert.Equal(VisualTheme.Classic, d.Settings.Theme);

            string goodDir = TempDir();
            Assert.True(MinesweeperSaveSystem.Save(goodDir, new MinesweeperSaveData(), out _));
            string[] lines = File.ReadAllLines(MinesweeperSaveSystem.SavePath(goodDir));
            File.WriteAllLines(MinesweeperSaveSystem.SavePath(goodDir), lines.Take(lines.Length - 1).ToArray());
            MinesweeperSaveSystem.Load(goodDir, out error);
            Assert.Contains("truncated", error, StringComparison.OrdinalIgnoreCase);

            string unknownDir = TempDir();
            Directory.CreateDirectory(unknownDir);
            File.WriteAllText(MinesweeperSaveSystem.SavePath(unknownDir), MinesweeperSaveSystem.Header + "\nBOGUS|x\nEND\n");
            MinesweeperSaveSystem.Load(unknownDir, out error);
            Assert.Contains("Unknown", error);

            string emptyDir = TempDir();
            MinesweeperSaveData none = MinesweeperSaveSystem.Load(emptyDir, out error);
            Assert.Equal("No save file.", error);
            Assert.NotNull(none.Settings);

            string corruptContinueDir = TempDir();
            GameConfiguration cfg = new GameConfiguration(corruptContinueDir);
            GameSession session = GameSession.Create(GameMode.Classic, DifficultyLevel.Beginner, null, 99UL, null, true, false, 5);
            session.Reveal(40);
            Assert.True(cfg.SaveContinue(session));
            string[] saveLines = File.ReadAllLines(MinesweeperSaveSystem.SavePath(corruptContinueDir));
            for (int i = 0; i < saveLines.Length; i++)
            {
                if (!saveLines[i].StartsWith("CONTINUE|", StringComparison.Ordinal)) continue;
                string[] parts = saveLines[i].Split('|');
                parts[34] = "0101"; // revealed bits no longer match board dimensions
                saveLines[i] = string.Join("|", parts);
            }
            File.WriteAllLines(MinesweeperSaveSystem.SavePath(corruptContinueDir), saveLines);
            MinesweeperSaveData rejected = MinesweeperSaveSystem.Load(corruptContinueDir, out error);
            Assert.NotEqual(string.Empty, error);
            Assert.Contains("continue", error, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(0, rejected.Overall.GamesPlayed);
            Assert.Null(rejected.ContinueSnapshot);
        }

        /// <summary>
        /// Tests that continue game should preserve exact board marks mines timer and rules
        /// </summary>
        [Fact]
        public void ContinueGame_ShouldPreserveExactBoardMarksMinesTimerAndRules()
        {
            string dir = TempDir();
            GameConfiguration config = new GameConfiguration(dir);
            BoardConfig cfg = Config(8, 8, 10, questions: true);
            cfg.ProtectNeighbors = false;
            GameSession session = GameSession.Create(GameMode.Custom, DifficultyLevel.Custom, cfg, 31337UL, null, true, false, 6);
            session.Reveal(20);
            int hidden = Enumerable.Range(0, 64).First(i => !session.Board.IsRevealedAt(i) && !session.Board.IsMineAt(20));
            session.ToggleFlag(hidden);
            int hidden2 = Enumerable.Range(0, 64).First(i => i != hidden && !session.Board.IsRevealedAt(i));
            session.CycleMark(hidden2);
            session.CycleMark(hidden2); // question mark
            session.Tick(3.25);
            HintResult hint = session.RequestHint();
            Assert.True(hint.Kind != HintKind.Disabled);
            string minesBefore = session.Board.MineBits();
            string revealedBefore = session.Board.RevealedBits();
            string marksBefore = session.Board.MarkDigits();
            ulong seedBefore = session.Board.Seed;
            double elapsedBefore = session.ElapsedSeconds;
            int hintsBefore = session.HintsUsed;
            double penaltyBefore = session.PenaltySeconds;
            int flagsBefore = session.FlagsPlacedTotal;
            int wrongFlagsBefore = session.WrongFlagPlacements;
            Assert.True(config.SaveContinue(session));

            GameConfiguration loaded = new GameConfiguration(dir);
            Assert.True(loaded.HasContinue);
            Assert.True(loaded.TryLoadContinue(out GameSession restored));
            Assert.Equal(GameMode.Custom, restored.Mode);
            Assert.Equal(DifficultyLevel.Custom, restored.Difficulty);
            Assert.Equal(seedBefore, restored.Board.Seed);
            Assert.Equal(minesBefore, restored.Board.MineBits());
            Assert.Equal(revealedBefore, restored.Board.RevealedBits());
            Assert.Equal(marksBefore, restored.Board.MarkDigits());
            Assert.Equal(elapsedBefore, restored.ElapsedSeconds, 4);
            Assert.Equal(hintsBefore, restored.HintsUsed);
            Assert.Equal(penaltyBefore, restored.PenaltySeconds, 4);
            Assert.Equal(flagsBefore, restored.FlagsPlacedTotal);
            Assert.Equal(wrongFlagsBefore, restored.WrongFlagPlacements);
            Assert.Equal(session.Board.MarkAt(hidden), restored.Board.MarkAt(hidden));
            Assert.Equal(session.Board.MarkAt(hidden2), restored.Board.MarkAt(hidden2));
            Assert.False(restored.Paused);
            Assert.Equal(BoardStatus.Playing, restored.Status);
            double elapsed = restored.ElapsedSeconds;
            restored.Tick(1.5);
            Assert.Equal(elapsed + 1.5, restored.ElapsedSeconds, 4);
            restored.Pause();
            restored.Tick(10.0);
            Assert.Equal(elapsed + 1.5, restored.ElapsedSeconds, 4);

            // Damage the saved mine count and ensure loading rejects the corrupted snapshot.
            restored.Resume();
            Assert.True(loaded.SaveContinue(restored));
            string[] lines = File.ReadAllLines(MinesweeperSaveSystem.SavePath(dir));
            for (int i = 0; i < lines.Length; i++)
            {
                if (!lines[i].StartsWith("CONTINUE|", StringComparison.Ordinal)) continue;
                string[] p = lines[i].Split('|');
                p[11] = "63"; // mine count no longer equals mine bits
                lines[i] = string.Join("|", p);
            }
            File.WriteAllLines(MinesweeperSaveSystem.SavePath(dir), lines);
            Assert.False(new GameConfiguration(dir).TryLoadContinue(out _));
        }

        /// <summary>
        /// Tests that save continue should reject finished sessions and support delete
        /// </summary>
        [Fact]
        public void SaveContinue_ShouldRejectFinishedSessionsAndSupportDelete()
        {
            string dir = TempDir();
            GameConfiguration config = new GameConfiguration(dir);
            GameSession session = GameSession.Create(GameMode.Classic, DifficultyLevel.Beginner, null, 5UL, null, true, false, 5);
            session.Reveal(40);
            Assert.True(config.SaveContinue(session));
            Assert.True(config.HasContinue);
            Assert.True(File.Exists(MinesweeperSaveSystem.SavePath(dir)));
            Assert.False(config.SaveContinue(null));
            WinSession(session, 40);
            Assert.True(session.IsFinished);
            Assert.False(config.SaveContinue(session));
            config.DeleteContinue();
            Assert.False(config.HasContinue);
            GameConfiguration reloaded = new GameConfiguration(dir);
            Assert.False(reloaded.HasContinue);
        }

        /// <summary>
        /// Tests that daily record key should separate dates and difficulties
        /// </summary>
        [Fact]
        public void DailyRecordKey_ShouldSeparateDatesAndDifficulties()
        {
            DateTime day = new DateTime(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc);
            string k1 = GameConfiguration.DailyRecordKey(SeedService.DailyKey(day), DifficultyLevel.Beginner);
            string k2 = GameConfiguration.DailyRecordKey(SeedService.DailyKey(day), DifficultyLevel.Expert);
            string k3 = GameConfiguration.DailyRecordKey(SeedService.DailyKey(day.AddDays(1)), DifficultyLevel.Beginner);
            Assert.Equal("2026-12-29|0", k1);
            Assert.Equal("2026-12-29|2", k2);
            Assert.Equal("2026-12-30|0", k3);
            Assert.NotEqual(k1, k2);
            Assert.NotEqual(k1, k3);
        }

        /// <summary>
        /// Tests that localization tables should exist in english spanish and french with parity
        /// </summary>
        [Fact]
        public void LocalizationTables_ShouldExistInEnglishSpanishAndFrenchWithParity()
        {
            SampleLocalization.Initialize(typeof(MinesweeperBoard).Assembly);
            IReadOnlyDictionary<string, string> en = SampleLocalization.Table("en");
            IReadOnlyDictionary<string, string> es = SampleLocalization.Table("es");
            IReadOnlyDictionary<string, string> fr = SampleLocalization.Table("fr");
            Assert.True(en.Count >= 100);
            Assert.Equal(en.Keys.OrderBy(k => k), es.Keys.OrderBy(k => k));
            Assert.Equal(en.Keys.OrderBy(k => k), fr.Keys.OrderBy(k => k));
            Assert.Equal("JUGAR", es["PLAY"]);
            Assert.Equal("JOUER", fr["PLAY"]);
            Assert.NotEqual(en["PLAY"], es["PLAY"]);
            Assert.NotEqual(en["PLAY"], fr["PLAY"]);
            Assert.NotEqual(en["STATISTICS"], es["STATISTICS"]);
            Assert.NotEqual(en["STATISTICS"], fr["STATISTICS"]);
            Assert.NotEqual(en["SETTINGS"], es["SETTINGS"]);
            Assert.NotEqual(en["SETTINGS"], fr["SETTINGS"]);
            Assert.NotEqual(en["DAILY CHALLENGE"], es["DAILY CHALLENGE"]);
            Assert.NotEqual(en["DAILY CHALLENGE"], fr["DAILY CHALLENGE"]);
            Assert.Equal("JUGAR", SampleLocalization.TranslateForLanguage("es", "PLAY"));
            Assert.Equal("JOUER", SampleLocalization.TranslateForLanguage("fr", "PLAY"));
            Assert.Equal("PLAY", SampleLocalization.TranslateForLanguage("en", "PLAY"));
            Assert.True(SampleLocalization.HasTranslation("fr", "HINT"));
            Assert.True(SampleLocalization.HasTranslation("es", "GAME MODES"));
            foreach (string key in en.Keys)
            {
                Assert.False(string.IsNullOrWhiteSpace(es[key]), "Empty Spanish translation: " + key);
                Assert.False(string.IsNullOrWhiteSpace(fr[key]), "Empty French translation: " + key);
            }
        }

        /// <summary>
        /// Tests that embedded assets should contain all themes cells icons backgrounds audio and logo
        /// </summary>
        [Fact]
        public void EmbeddedAssets_ShouldContainAllThemesCellsIconsBackgroundsAudioAndLogo()
        {
            Assembly assembly = typeof(MinesweeperBoard).Assembly;
            string resource = assembly.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("Alis.Assets.assets.zip", StringComparison.Ordinal));
            Assert.False(string.IsNullOrEmpty(resource));
            using Stream stream = assembly.GetManifestResourceStream(resource);
            using ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read);
            HashSet<string> names = new HashSet<string>(zip.Entries.Select(e => e.FullName.Replace('\\', '/')), StringComparer.OrdinalIgnoreCase);
            Assert.Contains("app.bmp", names);
            string[] themes = { "classic", "modern", "dark", "neon", "retro", "highcontrast" };
            string[] states = { "hidden", "revealed", "flag", "question", "mine", "exploded", "wrong" };
            foreach (string theme in themes)
            {
                Assert.Contains("Backgrounds/bg_" + theme + ".bmp", names);
                foreach (string state in states) Assert.Contains("Cells/" + theme + "_" + state + ".bmp", names);
            }
            foreach (string icon in new[] { "flag", "mine", "clock", "trophy", "hint", "chart" }) Assert.Contains("Icons/icon_" + icon + ".bmp", names);
            foreach (string cue in new[] { "reveal", "flag", "unflag", "question", "empty", "explode", "win", "lose", "click", "hint", "warning" })
                Assert.Contains("Audio/sfx_" + cue + ".wav", names);
            Assert.Contains("Audio/music_menu.wav", names);
            Assert.Contains("Audio/music_game.wav", names);
            Assert.True(names.Count >= 68, "Expected complete asset pack, found " + names.Count + " files.");

            ZipArchiveEntry cell = zip.GetEntry("Cells/neon_mine.bmp");
            Assert.NotNull(cell);
            using (Stream cs = cell.Open())
            {
                byte[] header = new byte[2];
                Assert.Equal(2, cs.Read(header, 0, 2));
                Assert.Equal((byte)'B', header[0]);
                Assert.Equal((byte)'M', header[1]);
            }
            ZipArchiveEntry background = zip.GetEntry("Backgrounds/bg_highcontrast.bmp");
            Assert.NotNull(background);
            Assert.True(background.Length > 10000);
            ZipArchiveEntry music = zip.GetEntry("Audio/music_game.wav");
            Assert.NotNull(music);
            using (Stream ms = music.Open())
            {
                byte[] header = new byte[4];
                Assert.Equal(4, ms.Read(header, 0, 4));
                Assert.Equal("RIFF", Encoding.ASCII.GetString(header));
            }
            Assert.True(music.Length > 50000);
        }
    }
}
