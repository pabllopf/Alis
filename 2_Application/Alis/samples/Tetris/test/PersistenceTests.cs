using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using Alis.Sample.Tetris;
using Xunit;

namespace Alis.Sample.Tetris.Tests
{
    /// <summary>
    /// The persistence tests class
    /// </summary>
    public sealed class PersistenceTests
    {
        /// <summary>
        /// News the temp directory
        /// </summary>
        /// <returns>The dir</returns>
        private static string NewTempDirectory()
        {
            string dir = Path.Combine(Path.GetTempPath(), "alis_tetris_tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        /// <summary>
        /// Cleanups the dir
        /// </summary>
        /// <param name="dir">The dir</param>
        private static void Cleanup(string dir)
        {
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch (Exception) { }
        }

        /// <summary>
        /// Finishes the marathon tetris run
        /// </summary>
        /// <returns>The game</returns>
        private static TetrisGame FinishMarathonTetrisRun()
        {
            TetrisGameOptions options = TetrisModeCatalog.CreateOptions(GameMode.Marathon);
            options.StartLevel = 1;
            options.LevelProgression = false;
            options.FixedPieceSequence = new[] { TetrominoType.I, TetrominoType.I, TetrominoType.I, TetrominoType.I };
            options.Seed = 5;
            TetrisGame game = TetrisGame.Create(options);
            TestSupport.SetupTetris(game);
            game.ForceLock();
            Assert.Equal(800, game.Score);
            TestSupport.FinishByTopOut(game, TetrominoType.I);
            Assert.Equal(TetrisGameState.GameOver, game.State);
            return game;
        }

        /// <summary>
        /// Tests that settings all customisations survive save and reload
        /// </summary>
        [Fact]
        public void Settings_AllCustomisationsSurviveSaveAndReload()
        {
            string dir = NewTempDirectory();
            try
            {
                GameConfiguration config = new GameConfiguration(dir);
                Assert.Equal(string.Empty, config.LastError);
                TetrisSettings s = config.Settings;
                s.MusicEnabled = false;
                s.SfxEnabled = false;
                s.MusicVolume = 17;
                s.SfxVolume = 88;
                s.DasSeconds = 0.125;
                s.ArrSeconds = 0.021;
                s.LockDelay = 0.42;
                s.DefaultStartLevel = 6;
                s.GhostEnabled = false;
                s.GhostOpacity = 0.6;
                s.NextCount = 3;
                s.BoardSize = 2;
                s.Theme = VisualTheme.Neon;
                s.BlockStyle = BlockStyle.Glow;
                s.BackgroundStyle = 2;
                s.ShowGrid = false;
                s.SetKey(TetrisAction.Left, ConsoleKey.A);
                s.SetKey(TetrisAction.Right, ConsoleKey.D);
                s.SetKey(TetrisAction.SoftDrop, ConsoleKey.S);
                s.SetKey(TetrisAction.RotateClockwise, ConsoleKey.UpArrow);
                s.SetKey(TetrisAction.RotateCounterClockwise, ConsoleKey.Z);
                s.SetKey(TetrisAction.HardDrop, ConsoleKey.Enter);
                s.SetKey(TetrisAction.Hold, ConsoleKey.LeftWindows);
                s.SetKey(TetrisAction.Pause, ConsoleKey.P);
                s.PieceColorOverrides[0] = 0x123456;
                s.PieceColorOverrides[1] = 0xABCDEF;
                s.PieceColorOverrides[4] = 0x010203;
                Assert.True(config.Save());
                Assert.Equal(string.Empty, config.LastError);

                GameConfiguration reloaded = new GameConfiguration(dir);
                Assert.Equal(string.Empty, reloaded.LastError);
                TetrisSettings r = reloaded.Settings;
                Assert.False(r.MusicEnabled);
                Assert.False(r.SfxEnabled);
                Assert.Equal(17, r.MusicVolume);
                Assert.Equal(88, r.SfxVolume);
                Assert.Equal(0.125, r.DasSeconds, 9);
                Assert.Equal(0.021, r.ArrSeconds, 9);
                Assert.Equal(0.42, r.LockDelay, 9);
                Assert.Equal(6, r.DefaultStartLevel);
                Assert.False(r.GhostEnabled);
                Assert.Equal(0.6, r.GhostOpacity, 9);
                Assert.Equal(3, r.NextCount);
                Assert.Equal(2, r.BoardSize);
                Assert.Equal(VisualTheme.Neon, r.Theme);
                Assert.Equal(BlockStyle.Glow, r.BlockStyle);
                Assert.Equal(2, r.BackgroundStyle);
                Assert.False(r.ShowGrid);
                Assert.Equal(ConsoleKey.A, r.GetKey(TetrisAction.Left));
                Assert.Equal(ConsoleKey.D, r.GetKey(TetrisAction.Right));
                Assert.Equal(ConsoleKey.S, r.GetKey(TetrisAction.SoftDrop));
                Assert.Equal(ConsoleKey.UpArrow, r.GetKey(TetrisAction.RotateClockwise));
                Assert.Equal(ConsoleKey.Z, r.GetKey(TetrisAction.RotateCounterClockwise));
                Assert.Equal(ConsoleKey.Enter, r.GetKey(TetrisAction.HardDrop));
                Assert.Equal(ConsoleKey.LeftWindows, r.GetKey(TetrisAction.Hold));
                Assert.Equal(ConsoleKey.P, r.GetKey(TetrisAction.Pause));
                Assert.Equal(0x123456, r.PieceColorOverrides[0]);
                Assert.Equal(0xABCDEF, r.PieceColorOverrides[1]);
                Assert.Equal(-1, r.PieceColorOverrides[2]);
                Assert.Equal(0x010203, r.PieceColorOverrides[4]);

                // Defaults are complete when no save exists.
                GameConfiguration fresh = new GameConfiguration(NewTempDirectory());
                Assert.True(fresh.Settings.MusicEnabled);
                Assert.True(fresh.Settings.GhostEnabled);
                Assert.Equal(5, fresh.Settings.NextCount);
                Assert.Equal(VisualTheme.Classic, fresh.Settings.Theme);
                Assert.Equal(ConsoleKey.X, fresh.Settings.GetKey(TetrisAction.RotateClockwise));
                Assert.Equal(ConsoleKey.C, fresh.Settings.GetKey(TetrisAction.Hold));
                Assert.Equal(ConsoleKey.Escape, fresh.Settings.GetKey(TetrisAction.Pause));
                string header = File.ReadAllLines(TetrisSaveSystem.SavePath(dir))[0];
                Assert.Equal(TetrisSaveSystem.Header, header);
            }
            finally { Cleanup(dir); }
        }

        /// <summary>
        /// Tests that persistence records finished run exactly once with stats leaderboard achievements and history
        /// </summary>
        [Fact]
        public void Persistence_RecordsFinishedRunExactlyOnceWithStatsLeaderboardAchievementsAndHistory()
        {
            string dir = NewTempDirectory();
            try
            {
                GameConfiguration config = new GameConfiguration(dir);
                TetrisGame game = FinishMarathonTetrisRun();
                TetrisRunResult result = config.RecordFinished(game);
                Assert.NotNull(result);
                Assert.True(game.StatsRecorded);
                Assert.Null(config.RecordFinished(game)); // duplicate record is rejected
                Assert.True(config.LastRunNewHighScore);
                Assert.Contains("first_line", config.LastRunNewAchievements);
                Assert.Contains("tetris_clear", config.LastRunNewAchievements);
                Assert.DoesNotContain("perfect_clear", config.LastRunNewAchievements);
                Assert.DoesNotContain("speed_runner", config.LastRunNewAchievements);

                TetrisStatsBlock overall = config.Overall;
                Assert.Equal(1, overall.GamesPlayed);
                Assert.Equal(1, overall.GamesFinished);
                Assert.Equal(0, overall.GamesCompleted);
                Assert.Equal(800, overall.HighScore);
                Assert.Equal(1, overall.HighestLevel);
                Assert.Equal(4, overall.HighestLines);
                Assert.Equal(4, overall.TotalLines);
                Assert.Equal(1, overall.Tetrises);
                Assert.Equal(2, overall.PiecesUsed);
                Assert.Equal(4, overall.LinesByPiece[(int)TetrominoType.I]);
                Assert.Equal(1, overall.PiecesByType[(int)TetrominoType.I]); // the clearing I plus the harmless O used for top-out
                Assert.Equal(1, overall.PiecesByType[(int)TetrominoType.O]);
                Assert.Equal(100.0, overall.LineShare((int)TetrominoType.I), 6);
                Assert.Equal(50.0, overall.PieceShare((int)TetrominoType.I), 6);
                Assert.Equal(50.0, overall.PieceShare((int)TetrominoType.O), 6);
                Assert.Equal(0.0, overall.LineShare((int)TetrominoType.T));

                TetrisStatsBlock marathon = config.ModeStats(GameMode.Marathon);
                Assert.Equal(1, marathon.GamesPlayed);
                Assert.Equal(800, marathon.HighScore);
                Assert.Equal(1, marathon.Tetrises);
                Assert.Equal(0, config.ModeStats(GameMode.Sprint40).GamesPlayed);
                Assert.Equal(800, config.GetModeHighScore(GameMode.Marathon));
                Assert.Equal(0, config.GetModeHighScore(GameMode.Sprint40));

                Assert.Single(config.Data.Leaderboard);
                TetrisScoreEntry record = config.Data.Leaderboard[0];
                Assert.Equal(800, record.Score);
                Assert.Equal(GameMode.Marathon, record.Mode);
                Assert.Equal(1, record.Level);
                Assert.Equal(4, record.Lines);
                Assert.Equal(2, record.PiecesUsed);
                Assert.Equal(1, record.Tetrises);
                Assert.False(record.Completed);
                Assert.Single(config.Data.History);
                TetrisHistoryEntry history = config.Data.History[0];
                Assert.Equal(800, history.Score);
                Assert.False(history.Completed);
                Assert.False(history.ChallengeWon);
                Assert.False(history.ChallengeFailed);
                Assert.False(history.EndedByAbandon);
                Assert.Equal(2, history.PiecesUsed);
                Assert.True(config.IsAchievementUnlocked("first_line"));
                Assert.True(config.IsAchievementUnlocked("tetris_clear"));
                Assert.False(config.IsAchievementUnlocked("spin_doctor"));
                Assert.False(config.IsAchievementUnlocked("speed_runner"));

                // Real Sprint 40 completion: ten real Tetrises with I pieces, recorded as its own mode.
                TetrisGameOptions sprintOptions = TetrisModeCatalog.CreateOptions(GameMode.Sprint40);
                sprintOptions.FixedPieceSequence = new[] { TetrominoType.I, TetrominoType.I };
                TetrisGame sprint = TetrisGame.Create(sprintOptions);
                for (int i = 0; i < 10; i++)
                {
                    TestSupport.SetupTetris(sprint);
                    sprint.ForceLock();
                }
                Assert.Equal(TetrisGameState.Completed, sprint.State);
                Assert.Equal(40, sprint.LinesCleared);
                Assert.True(sprint.CompletedSuccessfully);
                TetrisRunResult sprintResult = config.RecordFinished(sprint);
                Assert.NotNull(sprintResult);
                Assert.True(sprintResult.Completed);
                Assert.Contains("speed_runner", config.LastRunNewAchievements);
                Assert.Contains("combo_master", config.LastRunNewAchievements);
                Assert.DoesNotContain("marathon_survivor", config.LastRunNewAchievements);
                Assert.Equal(1, config.ModeStats(GameMode.Sprint40).GamesPlayed);
                Assert.Equal(1, config.ModeStats(GameMode.Sprint40).GamesCompleted);
                Assert.Equal(sprint.Score, config.ModeStats(GameMode.Sprint40).HighScore);
                Assert.Equal(2, config.Overall.GamesPlayed);
                Assert.Equal(2, config.Overall.GamesFinished);
                Assert.Equal(1, config.Overall.GamesCompleted);
                Assert.Equal(11, config.Overall.Tetrises);
                Assert.Equal(12, config.Overall.PiecesUsed);
                Assert.Equal(44, config.Overall.TotalLines);
                Assert.Equal(2, config.Data.Leaderboard.Count);
                Assert.Equal(2, config.Data.History.Count);
                Assert.Equal(40, config.ModeStats(GameMode.Sprint40).LinesByPiece[(int)TetrominoType.I]);
                Assert.Equal(4, config.ModeStats(GameMode.Marathon).LinesByPiece[(int)TetrominoType.I]);

                // Abandoned run is saved to history but never counts as finished.
                TetrisGame abandoned = TestSupport.NewGame(o => { o.FixedPieceSequence = new[] { TetrominoType.T, TetrominoType.T, TetrominoType.T }; });
                TestSupport.SetupSingleLine(abandoned);
                abandoned.ForceLock();
                Assert.Equal(100, abandoned.Score);
                abandoned.Abandon();
                TetrisRunResult abandonResult = config.RecordFinished(abandoned);
                Assert.NotNull(abandonResult);
                Assert.True(abandonResult.Abandoned);
                Assert.True(abandonResult.GameOver);
                Assert.False(abandonResult.TopOut);
                Assert.Equal(3, config.Overall.GamesPlayed);
                Assert.Equal(2, config.Overall.GamesFinished);
                Assert.Equal(3, config.Data.History.Count);
                Assert.True(config.Data.History[2].EndedByAbandon);
                Assert.Equal(100, config.Data.History[2].Score);

                GameConfiguration reloaded = new GameConfiguration(dir);
                Assert.Equal(string.Empty, reloaded.LastError);
                Assert.Equal(3, reloaded.Overall.GamesPlayed);
                Assert.Equal(2, reloaded.Overall.GamesFinished);
                Assert.Equal(1, reloaded.Overall.GamesCompleted);
                Assert.Equal(config.Overall.HighScore, reloaded.Overall.HighScore);
                Assert.Equal(11, reloaded.Overall.Tetrises);
                Assert.Equal(13, reloaded.Overall.PiecesUsed); // 2 marathon + 10 sprint + 1 abandoned run
                Assert.Equal(3, reloaded.Data.Leaderboard.Count);
                Assert.Equal(3, reloaded.Data.History.Count);
                Assert.Equal(sprint.Score, reloaded.ModeStats(GameMode.Sprint40).HighScore);
                Assert.Equal(800, reloaded.ModeStats(GameMode.Marathon).HighScore);
                Assert.True(reloaded.IsAchievementUnlocked("speed_runner"));
                Assert.True(reloaded.IsAchievementUnlocked("combo_master"));
                Assert.True(reloaded.IsAchievementUnlocked("first_line"));
                Assert.True(reloaded.IsAchievementUnlocked("tetris_clear"));
                Assert.False(reloaded.IsAchievementUnlocked("perfect_clear"));
                Assert.Equal(40, reloaded.ModeStats(GameMode.Sprint40).LinesByPiece[(int)TetrominoType.I]);
                // Leaderboard is ordered by score descending and keeps mode tags.
                for (int i = 1; i < reloaded.Data.Leaderboard.Count; i++)
                    Assert.True(reloaded.Data.Leaderboard[i - 1].Score >= reloaded.Data.Leaderboard[i].Score);
            }
            finally { Cleanup(dir); }
        }

        /// <summary>
        /// Tests that persistence challenge progress and achievements survive and update on replay
        /// </summary>
        [Fact]
        public void Persistence_ChallengeProgressAndAchievementsSurviveAndUpdateOnReplay()
        {
            string dir = NewTempDirectory();
            try
            {
                GameConfiguration config = new GameConfiguration(dir);
                TetrisChallengeDefinition spin = TetrisChallengeCatalog.Find("spin_doctor");
                TetrisGame win = TetrisGame.Create(spin.CreateOptions());
                for (int i = 0; i < 3; i++)
                {
                    TestSupport.SetupTSpinMiniNoLine(win);
                    win.ForceLock();
                }
                Assert.True(win.ChallengeWon);
                TetrisRunResult winResult = config.RecordFinished(win);
                Assert.NotNull(winResult);
                Assert.True(winResult.ChallengeWon);
                Assert.True(winResult.Completed);
                Assert.DoesNotContain("first_line", config.LastRunNewAchievements);
                Assert.Contains("spin_doctor", config.LastRunNewAchievements);
                ChallengeProgress cp = config.GetChallengeProgress("spin_doctor");
                Assert.True(cp.Completed);
                Assert.Equal(1, cp.Attempts);
                Assert.Equal(300, cp.BestScore);
                Assert.Equal(0, cp.BestLines);
                Assert.Equal(3, cp.BestPieces);
                Assert.True(cp.CompletedUtc > new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc));
                Assert.Equal(1, config.Overall.GamesCompleted);
                Assert.Equal(1, config.ModeStats(GameMode.Challenge).GamesCompleted);
                Assert.Single(config.Data.History);
                Assert.True(config.Data.History[0].ChallengeWon);
                Assert.Equal("spin_doctor", config.Data.History[0].ChallengeId);
                Assert.Equal(300, config.Data.Leaderboard[0].Score);
                Assert.Equal("spin_doctor", config.Data.Leaderboard[0].ChallengeId);
                Assert.True(config.Data.Leaderboard[0].Completed);
                Assert.True(config.IsAchievementUnlocked("spin_doctor"));

                TetrisChallengeDefinition noHold = TetrisChallengeCatalog.Find("no_hold_ten");
                TetrisGame fail = TetrisGame.Create(noHold.CreateOptions());
                Assert.False(fail.Hold());
                Assert.True(fail.ChallengeFailed);
                TetrisRunResult failResult = config.RecordFinished(fail);
                Assert.NotNull(failResult);
                Assert.True(failResult.ChallengeFailed);
                Assert.False(failResult.Completed);
                ChallengeProgress failedProgress = config.GetChallengeProgress("no_hold_ten");
                Assert.False(failedProgress.Completed);
                Assert.Equal(1, failedProgress.Attempts);
                Assert.Equal(0, failedProgress.BestScore);
                Assert.Equal(2, config.Overall.GamesPlayed);
                Assert.Equal(2, config.Overall.GamesFinished);
                Assert.Equal(1, config.Overall.GamesCompleted);
                Assert.Equal(2, config.Data.History.Count);
                Assert.True(config.Data.History[1].ChallengeFailed);
                Assert.False(config.Data.History[1].ChallengeWon);
                Assert.Single(config.Data.Leaderboard); // failed run scored zero and is not a record

                GameConfiguration reloaded = new GameConfiguration(dir);
                Assert.Equal(string.Empty, reloaded.LastError);
                ChallengeProgress loadedSpin = reloaded.GetChallengeProgress("spin_doctor");
                Assert.NotNull(loadedSpin);
                Assert.True(loadedSpin.Completed);
                Assert.Equal(1, loadedSpin.Attempts);
                Assert.Equal(300, loadedSpin.BestScore);
                Assert.Equal(3, loadedSpin.BestPieces);
                Assert.Equal(cp.CompletedUtc.Ticks, loadedSpin.CompletedUtc.Ticks);
                ChallengeProgress loadedFail = reloaded.GetChallengeProgress("no_hold_ten");
                Assert.False(loadedFail.Completed);
                Assert.Equal(1, loadedFail.Attempts);
                Assert.True(reloaded.IsAchievementUnlocked("spin_doctor"));
                Assert.Equal(2, reloaded.Overall.GamesPlayed);
                Assert.Equal(1, reloaded.Overall.GamesCompleted);
                Assert.Equal("spin_doctor", reloaded.Data.History[0].ChallengeId);
                Assert.True(reloaded.Data.History[0].ChallengeWon);
                Assert.True(reloaded.Data.History[1].ChallengeFailed);

                // Replaying a won challenge improves the best score while keeping the completed flag.
                TetrisGame better = TetrisGame.Create(spin.CreateOptions());
                for (int i = 0; i < 3; i++)
                {
                    TestSupport.SetupTSpinFullNoLine(better);
                    better.ForceLock();
                }
                Assert.True(better.ChallengeWon);
                Assert.Equal(1200, better.Score);
                config.RecordFinished(better);
                ChallengeProgress improved = config.GetChallengeProgress("spin_doctor");
                Assert.True(improved.Completed);
                Assert.Equal(2, improved.Attempts);
                Assert.Equal(1200, improved.BestScore);
                Assert.Equal(3, improved.BestPieces);
                GameConfiguration reloadedAgain = new GameConfiguration(dir);
                Assert.Equal(2, reloadedAgain.GetChallengeProgress("spin_doctor").Attempts);
                Assert.Equal(1200, reloadedAgain.GetChallengeProgress("spin_doctor").BestScore);
            }
            finally { Cleanup(dir); }
        }

        /// <summary>
        /// Tests that persistence corrupted truncated and unknown files return clean defaults
        /// </summary>
        [Fact]
        public void Persistence_CorruptedTruncatedAndUnknownFilesReturnCleanDefaults()
        {
            string corruptDir = NewTempDirectory();
            string truncatedDir = NewTempDirectory();
            string unknownDir = NewTempDirectory();
            string validDir = NewTempDirectory();
            try
            {
                File.WriteAllText(TetrisSaveSystem.SavePath(corruptDir), "NOT_A_TETRIS_SAVE\nSETTINGS|1\nEND\n");
                TetrisSaveData corrupt = TetrisSaveSystem.Load(corruptDir, out string corruptError);
                Assert.Contains("header", corruptError);
                Assert.Equal(0, corrupt.Overall.GamesPlayed);
                GameConfiguration corruptConfig = new GameConfiguration(corruptDir);
                Assert.False(string.IsNullOrEmpty(corruptConfig.LastError));

                File.WriteAllText(TetrisSaveSystem.SavePath(truncatedDir), TetrisSaveSystem.Header + "\nSETTINGS|1|1|45|72|0.167|0.033|0.5|1|1|0.35|5|1|0|0|0|1\n");
                TetrisSaveData truncated = TetrisSaveSystem.Load(truncatedDir, out string truncatedError);
                Assert.Contains("truncated", truncatedError);
                Assert.Equal(0, truncated.Overall.HighScore);

                GameConfiguration validConfig = new GameConfiguration(validDir);
                validConfig.Overall.HighScore = 4321;
                validConfig.Overall.GamesPlayed = 9;
                validConfig.Settings.Theme = VisualTheme.Retro;
                Assert.True(validConfig.Save());
                string[] lines = File.ReadAllLines(TetrisSaveSystem.SavePath(validDir));
                List<string> withUnknown = new List<string>();
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i] == "END") withUnknown.Add("BOGUS|1|2|3");
                    withUnknown.Add(lines[i]);
                }
                File.WriteAllLines(TetrisSaveSystem.SavePath(unknownDir), withUnknown);
                TetrisSaveData unknown = TetrisSaveSystem.Load(unknownDir, out string unknownError);
                Assert.Contains("Unknown", unknownError);
                Assert.Equal(0, unknown.Overall.HighScore);
                Assert.Equal(VisualTheme.Classic, unknown.Settings.Theme);
                Assert.False(unknown.UnlockedAchievements.Count > 0);

                // Malformed numbers are clamped or replaced instead of throwing.
                string[] tolerant = File.ReadAllLines(TetrisSaveSystem.SavePath(validDir));
                for (int i = 0; i < tolerant.Length; i++)
                {
                    if (tolerant[i].StartsWith("SETTINGS|"))
                    {
                        string[] p = tolerant[i].Split('|');
                        p[3] = "9999"; // music volume out of range
                        p[5] = "NaN";  // das
                        p[7] = "-5";   // lock delay
                        p[25] = "999999999"; // illegal custom colour
                        tolerant[i] = string.Join("|", p);
                    }
                }
                string tolerantDir = NewTempDirectory();
                try
                {
                    File.WriteAllLines(TetrisSaveSystem.SavePath(tolerantDir), tolerant);
                    TetrisSaveData tolerantData = TetrisSaveSystem.Load(tolerantDir, out string tolerantError);
                    Assert.Equal(string.Empty, tolerantError);
                    Assert.Equal(100, tolerantData.Settings.MusicVolume);
                    Assert.Equal(0.167, tolerantData.Settings.DasSeconds, 9);
                    Assert.Equal(0.0, tolerantData.Settings.LockDelay, 9);
                    Assert.Equal(-1, tolerantData.Settings.PieceColorOverrides[0]);
                    Assert.Equal(4321, tolerantData.Overall.HighScore);
                }
                finally { Cleanup(tolerantDir); }
            }
            finally
            {
                Cleanup(corruptDir); Cleanup(truncatedDir); Cleanup(unknownDir); Cleanup(validDir);
            }
        }

        /// <summary>
        /// Tests that persistence load retains top ten per mode and only recent thirty history entries
        /// </summary>
        [Fact]
        public void Persistence_LoadRetainsTopTenPerModeAndOnlyRecentThirtyHistoryEntries()
        {
            string dir = NewTempDirectory();
            try
            {
                TetrisSaveData data = new TetrisSaveData();
                DateTime now = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                for (int i = 0; i < 14; i++)
                {
                    data.Leaderboard.Add(new TetrisScoreEntry
                    {
                        Score = 100 * i, Mode = GameMode.Marathon, Level = i + 1, Lines = i * 10,
                        DateUtc = now.AddMinutes(i), ChallengeId = string.Empty
                    });
                }
                data.Leaderboard.Add(new TetrisScoreEntry { Score = 50, Mode = GameMode.Ultra, Level = 2, Lines = 3, DateUtc = now, ChallengeId = string.Empty });
                data.Leaderboard.Add(new TetrisScoreEntry { Score = 5000, Mode = GameMode.Sprint40, Level = 1, Lines = 40, Completed = true, DateUtc = now, ChallengeId = string.Empty });
                for (int i = 0; i < 35; i++)
                    data.History.Add(new TetrisHistoryEntry { Score = i, Mode = GameMode.Marathon, Level = 1, DateUtc = now.AddMinutes(i), ChallengeId = string.Empty });
                Assert.True(TetrisSaveSystem.Save(dir, data, out string saveError), saveError);
                TetrisSaveData loaded = TetrisSaveSystem.Load(dir, out string error);
                Assert.Equal(string.Empty, error);
                List<TetrisScoreEntry> marathon = loaded.Leaderboard.Where(r => r.Mode == GameMode.Marathon).ToList();
                Assert.Equal(10, marathon.Count);
                Assert.Equal(1300, marathon[0].Score);
                Assert.Equal(400, marathon[9].Score);
                Assert.All(marathon, r => Assert.Equal(GameMode.Marathon, r.Mode));
                Assert.Single(loaded.Leaderboard.Where(r => r.Mode == GameMode.Ultra));
                Assert.Single(loaded.Leaderboard.Where(r => r.Mode == GameMode.Sprint40));
                Assert.Equal(12, loaded.Leaderboard.Count);
                Assert.Equal(30, loaded.History.Count);
                Assert.Equal(5, loaded.History[0].Score); // oldest five entries were dropped
                Assert.Equal(34, loaded.History[29].Score);
                for (int i = 1; i < loaded.Leaderboard.Count; i++)
                    Assert.True(loaded.Leaderboard[i - 1].Score >= loaded.Leaderboard[i].Score);
            }
            finally { Cleanup(dir); }
        }

        /// <summary>
        /// Tests that achievements catalog has nine distinct conditions that match run facts
        /// </summary>
        [Fact]
        public void Achievements_CatalogHasNineDistinctConditionsThatMatchRunFacts()
        {
            Assert.Equal(9, TetrisAchievementCatalog.All.Count);
            Assert.Equal(9, TetrisAchievementCatalog.All.Select(a => a.Id).Distinct().Count());
            Assert.All(TetrisAchievementCatalog.All, a => Assert.NotNull(a.Condition));
            Func<string, TetrisRunResult, bool> check = (id, r) => TetrisAchievementCatalog.Find(id).Condition(r);
            TetrisRunResult blank = new TetrisRunResult();
            foreach (TetrisAchievementDefinition def in TetrisAchievementCatalog.All) Assert.False(def.Condition(blank), def.Id + " should not trigger on an empty run");
            Assert.True(check("first_line", new TetrisRunResult { LinesCleared = 1 }));
            Assert.False(check("first_line", new TetrisRunResult { Score = 100 }));
            Assert.True(check("double_trouble", new TetrisRunResult { DoubleLines = 1 }));
            Assert.True(check("triple_master", new TetrisRunResult { TripleLines = 1 }));
            Assert.True(check("tetris_clear", new TetrisRunResult { Tetrises = 1 }));
            Assert.True(check("combo_master", new TetrisRunResult { MaxCombo = 5 }));
            Assert.False(check("combo_master", new TetrisRunResult { MaxCombo = 4 }));
            Assert.True(check("spin_doctor", new TetrisRunResult { TSpins = 1 }));
            Assert.True(check("speed_runner", new TetrisRunResult { Mode = GameMode.Sprint40, Completed = true }));
            Assert.False(check("speed_runner", new TetrisRunResult { Mode = GameMode.Ultra, Completed = true }));
            Assert.True(check("marathon_survivor", new TetrisRunResult { Mode = GameMode.Marathon, LevelReached = 10 }));
            Assert.False(check("marathon_survivor", new TetrisRunResult { Mode = GameMode.Marathon, LevelReached = 9 }));
            Assert.False(check("marathon_survivor", new TetrisRunResult { Mode = GameMode.Sprint40, LevelReached = 10 }));
            Assert.True(check("perfect_clear", new TetrisRunResult { PerfectClears = 1 }));
        }

        /// <summary>
        /// Tests that embedded assets contain logo three backgrounds all audio and valid formats
        /// </summary>
        [Fact]
        public void EmbeddedAssets_ContainLogoThreeBackgroundsAllAudioAndValidFormats()
        {
            Assembly assembly = typeof(TetrisGame).Assembly;
            string resource = assembly.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("Alis.Assets.assets.zip", StringComparison.Ordinal));
            Assert.False(string.IsNullOrEmpty(resource));
            using Stream stream = assembly.GetManifestResourceStream(resource);
            using ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read);
            HashSet<string> names = new HashSet<string>(zip.Entries.Select(e => e.FullName.Replace('\\', '/')), StringComparer.OrdinalIgnoreCase);
            Assert.Contains("app.bmp", names);
            Assert.Contains("Backgrounds/bg_arcade.bmp", names);
            Assert.Contains("Backgrounds/bg_grid.bmp", names);
            Assert.Contains("Backgrounds/bg_aurora.bmp", names);
            foreach (string sfx in new[] { "move", "rotate", "lock", "softdrop", "harddrop", "hold", "line", "double", "triple", "tetris", "tspin", "levelup", "complete", "gameover", "button" })
                Assert.Contains("Audio/sfx_" + sfx + ".wav", names);
            Assert.Contains("Audio/music_menu.wav", names);
            Assert.Contains("Audio/music_game.wav", names);
            Assert.True(names.Count >= 21, "Expected complete asset pack, found " + names.Count + " files.");

            foreach (string probe in new[] { "app.bmp", "Backgrounds/bg_arcade.bmp" })
            {
                ZipArchiveEntry entry = zip.GetEntry(probe);
                Assert.NotNull(entry);
                using Stream s = entry.Open();
                byte[] header = new byte[2];
                Assert.Equal(2, s.Read(header, 0, 2));
                Assert.Equal((byte)'B', header[0]);
                Assert.Equal((byte)'M', header[1]);
            }
            foreach (string probe in new[] { "Audio/sfx_move.wav", "Audio/music_game.wav" })
            {
                ZipArchiveEntry entry = zip.GetEntry(probe);
                Assert.NotNull(entry);
                using Stream s = entry.Open();
                using BinaryReader reader = new BinaryReader(s);
                Assert.Equal("RIFF", new string(reader.ReadChars(4)));
                reader.ReadInt32();
                Assert.Equal("WAVE", new string(reader.ReadChars(4)));
                Assert.True(entry.Length > 1000);
            }
        }
    }
}
