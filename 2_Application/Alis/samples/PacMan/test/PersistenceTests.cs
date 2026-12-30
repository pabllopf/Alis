using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using Alis.Sample.PacMan;
using Xunit;

namespace Alis.Sample.PacMan.Tests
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
        private static string TempDir() => Path.Combine(Path.GetTempPath(), "PacManTests", Guid.NewGuid().ToString("N"));

        /// <summary>
        /// Simples the classic using the specified extra life at
        /// </summary>
        /// <param name="extraLifeAt">The extra life at</param>
        /// <returns>The game</returns>
        private static PacManGame SimpleClassic(int extraLifeAt = 0)
        {
            PacManGame game = PacManGame.Create(new PacManGameOptions
            {
                Mode = GameMode.ClassicArcade, ReadyDelay = 0, EnableGhosts = false,
                FruitThresholdsOverride = new[] { 9998, 9999 }, ExtraLifeAtOverride = extraLifeAt
            });
            game.PacMan.RequestDirection(Direction.Left);
            for (int i = 0; i < 18; i++) game.TickFixed(PacManGame.FixedStep);
            return game;
        }

        /// <summary>
        /// Collects the all using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private static void CollectAll(PacManGame game)
        {
            foreach (MazeCell cell in game.Maze.Cells)
                if (cell.HasActivePellet) game.Maze.TryCollectPellet(cell.X, cell.Y, out _);
        }

        /// <summary>
        /// Tests that record finished should update stats leaderboard and history exactly once
        /// </summary>
        [Fact]
        public void RecordFinished_ShouldUpdateStatsLeaderboardAndHistoryExactlyOnce()
        {
            string dir = TempDir();
            GameConfiguration config = new GameConfiguration(dir);
            PacManGame game = SimpleClassic();
            Assert.Equal(10, game.Score);
            game.PacMan.CurrentDir = Direction.None; game.PacMan.DesiredDir = Direction.None;
            game.TickFixed(0.5); // accumulate a measurable duration while standing still
            game.Abandon();
            Assert.True(game.GameEnded);
            PacManRunResult result = config.RecordFinished(game);
            Assert.NotNull(result);
            Assert.True(result.EndedByAbandon);
            Assert.Equal(10, result.Score);
            Assert.Equal(1, config.Stats.GamesPlayed);
            Assert.Equal(0, config.Stats.GamesCompleted);
            Assert.Equal(10, config.Stats.HighScore);
            Assert.Equal(1, config.Stats.PelletsCollected);
            Assert.Equal(1, config.Stats.LevelsReached);
            Assert.True(config.Stats.TotalPlayTime > 0.0);
            Assert.True(config.LastRunNewHighScore);
            Assert.Single(config.Data.History);
            Assert.Single(config.Data.Leaderboard);
            Assert.Null(config.RecordFinished(game)); // never counts the same run twice
            Assert.Equal(1, config.Stats.GamesPlayed);
            Assert.Single(config.Data.History);

            // Challenge victory increments completed runs and enters the leaderboard.
            GhostChallengeDefinition sweep = new GhostChallengeDefinition
            {
                Id = "persist_sweep", Name = "Persist Sweep", LevelsToClear = 1, TimeLimitSeconds = 30.0, Lives = 3, ActiveGhostMask = 15
            };
            PacManGame challenge = PacManGame.Create(new PacManGameOptions
            {
                Mode = GameMode.GhostChallenge, Challenge = sweep, ReadyDelay = 0, EnableGhosts = false,
                FruitThresholdsOverride = new[] { 9998, 9999 }
            });
            challenge.PacMan.RequestDirection(Direction.Left);
            for (int i = 0; i < 18; i++) challenge.TickFixed(PacManGame.FixedStep);
            CollectAll(challenge);
            challenge.TickFixed(PacManGame.FixedStep * 2);
            Assert.Equal(GameState.ChallengeWon, challenge.State);
            PacManRunResult challengeResult = config.RecordFinished(challenge);
            Assert.NotNull(challengeResult);
            Assert.True(challengeResult.ChallengeWon);
            Assert.Equal(2, config.Stats.GamesPlayed);
            Assert.Equal(1, config.Stats.GamesCompleted);
            Assert.Equal(10, config.Stats.HighScore);
            Assert.False(config.LastRunNewHighScore);
            Assert.Equal(2, config.Data.History.Count);
            Assert.Equal(2, config.Data.Leaderboard.Count);
            Assert.Equal("persist_sweep", config.Data.Leaderboard[0].ChallengeId);

            // Clearing a level then abandoning records multiple levels reached/cleared.
            PacManGame levelRun = SimpleClassic();
            CollectAll(levelRun);
            levelRun.TickFixed(PacManGame.FixedStep * 2);
            Assert.Equal(GameState.LevelTransition, levelRun.State);
            for (int i = 0; i < 260; i++) levelRun.TickFixed(PacManGame.FixedStep);
            Assert.Equal(2, levelRun.Level);
            Assert.Equal(GameState.Playing, levelRun.State);
            levelRun.Abandon();
            config.RecordFinished(levelRun);
            Assert.Equal(3, config.Stats.GamesPlayed);
            Assert.Equal(2, config.Stats.LevelsReached);
            Assert.Equal(2, config.Stats.TotalLevelsCleared);
            Assert.Equal(3, config.Data.History.Count);
            Assert.True(config.Data.Leaderboard.Count >= 2);
            Assert.Equal(3, config.Stats.GamesPlayed);
        }

        /// <summary>
        /// Tests that settings stats and leaderboard should persist and validate
        /// </summary>
        [Fact]
        public void SettingsStatsAndLeaderboard_ShouldPersistAndValidate()
        {
            string dir = TempDir();
            GameConfiguration config = new GameConfiguration(dir);
            config.Settings.MusicEnabled = false;
            config.Settings.SfxEnabled = true;
            config.Settings.MusicVolume = 13;
            config.Settings.SfxVolume = 91;
            config.Settings.AlternativeControls = false;
            config.Settings.ShowGhostStates = false;
            config.Stats.HighScore = 54321;
            config.Stats.GamesPlayed = 7;
            config.Stats.GamesCompleted = 2;
            config.Stats.LevelsReached = 6;
            config.Stats.TotalLevelsCleared = 5;
            config.Stats.GhostsEaten = 31;
            config.Stats.FruitsCollected = 4;
            config.Stats.PelletsCollected = 800;
            config.Stats.MaxGhostChain = 4;
            config.Stats.TotalPlayTime = 1234.5;
            for (int i = 0; i < 14; i++)
                config.Data.Leaderboard.Add(new PacManScoreEntry { Score = 100 + i * 10, Mode = GameMode.ClassicArcade, Level = 1 + i / 5, DateUtc = DateTime.UtcNow.AddMinutes(-i) });
            for (int i = 0; i < 35; i++)
                config.Data.History.Add(new PacManHistoryEntry { Score = i, Mode = GameMode.Endless, Level = 1, DateUtc = DateTime.UtcNow.AddMinutes(-i) });
            Assert.True(config.Save());
            Assert.False(File.ReadAllBytes(PacManSaveSystem.SavePath(dir)).Take(3).SequenceEqual(new byte[] { 0xEF, 0xBB, 0xBF }));

            GameConfiguration loaded = new GameConfiguration(dir);
            Assert.Equal(string.Empty, loaded.LastError);
            Assert.False(loaded.Settings.MusicEnabled);
            Assert.True(loaded.Settings.SfxEnabled);
            Assert.Equal(13, loaded.Settings.MusicVolume);
            Assert.Equal(91, loaded.Settings.SfxVolume);
            Assert.False(loaded.Settings.AlternativeControls);
            Assert.False(loaded.Settings.ShowGhostStates);
            Assert.Equal(54321, loaded.Stats.HighScore);
            Assert.Equal(7, loaded.Stats.GamesPlayed);
            Assert.Equal(2, loaded.Stats.GamesCompleted);
            Assert.Equal(6, loaded.Stats.LevelsReached);
            Assert.Equal(5, loaded.Stats.TotalLevelsCleared);
            Assert.Equal(31, loaded.Stats.GhostsEaten);
            Assert.Equal(4, loaded.Stats.FruitsCollected);
            Assert.Equal(800, loaded.Stats.PelletsCollected);
            Assert.Equal(4, loaded.Stats.MaxGhostChain);
            Assert.Equal(1234.5, loaded.Stats.TotalPlayTime, 3);
            Assert.Equal(10, loaded.Data.Leaderboard.Count);
            Assert.Equal(230, loaded.Data.Leaderboard[0].Score);
            Assert.True(loaded.Data.Leaderboard.Zip(loaded.Data.Leaderboard.Skip(1), (a, b) => a.Score >= b.Score).All(x => x));
            Assert.Equal(30, loaded.Data.History.Count);
            Assert.Equal(34, loaded.Data.History.Last().Score);
        }

        /// <summary>
        /// Tests that corrupt truncated unknown and missing files should be rejected safely
        /// </summary>
        [Fact]
        public void CorruptTruncatedUnknownAndMissingFiles_ShouldBeRejectedSafely()
        {
            string dir = TempDir();
            Directory.CreateDirectory(dir);
            string path = PacManSaveSystem.SavePath(dir);
            File.WriteAllText(path, "garbage\nSETTINGS|1");
            PacManSaveData d = PacManSaveSystem.Load(dir, out string error);
            Assert.NotEqual(string.Empty, error);
            Assert.Equal(0, d.Stats.GamesPlayed);
            Assert.True(d.Settings.MusicEnabled);

            string good = TempDir();
            Assert.True(PacManSaveSystem.Save(good, new PacManSaveData(), out _));
            string[] lines = File.ReadAllLines(PacManSaveSystem.SavePath(good));
            File.WriteAllLines(PacManSaveSystem.SavePath(good), lines.Take(lines.Length - 1).ToArray());
            PacManSaveSystem.Load(good, out error);
            Assert.Contains("truncated", error, StringComparison.OrdinalIgnoreCase);

            string unknown = TempDir();
            Directory.CreateDirectory(unknown);
            File.WriteAllText(PacManSaveSystem.SavePath(unknown), PacManSaveSystem.Header + "\nBOGUS|x\nEND\n");
            PacManSaveSystem.Load(unknown, out error);
            Assert.Contains("Unknown", error);

            string missing = TempDir();
            PacManSaveData none = PacManSaveSystem.Load(missing, out error);
            Assert.Equal("No save file.", error);
            Assert.NotNull(none.Settings);
            Assert.NotNull(none.Stats);
        }

        /// <summary>
        /// Tests that embedded assets should contain all character frames fruit audio backgrounds and logo
        /// </summary>
        [Fact]
        public void EmbeddedAssets_ShouldContainAllCharacterFramesFruitAudioBackgroundsAndLogo()
        {
            Assembly assembly = typeof(PacManGame).Assembly;
            string resource = assembly.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("Alis.Assets.assets.zip", StringComparison.Ordinal));
            Assert.False(string.IsNullOrEmpty(resource));
            using Stream stream = assembly.GetManifestResourceStream(resource);
            using ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read);
            HashSet<string> names = new HashSet<string>(zip.Entries.Select(e => e.FullName.Replace('\\', '/')), StringComparer.OrdinalIgnoreCase);
            Assert.Contains("app.bmp", names);
            Assert.Contains("Backgrounds/bg_arcade.bmp", names);
            Assert.Contains("Sprites/pellet.bmp", names);
            Assert.Contains("Sprites/power_pellet.bmp", names);
            foreach (string dir in new[] { "right", "left", "up", "down" })
            {
                for (int f = 0; f < 4; f++) Assert.Contains("Sprites/pac_" + dir + "_" + f + ".bmp", names);
                Assert.Contains("Sprites/ghost_eyes_" + dir + ".bmp", names);
                foreach (string color in new[] { "blinky", "pinky", "inky", "clyde" })
                    for (int f = 0; f < 2; f++) Assert.Contains("Sprites/ghost_" + color + "_" + dir + "_" + f + ".bmp", names);
            }
            for (int f = 0; f < 8; f++) Assert.Contains("Sprites/pac_death_" + f + ".bmp", names);
            for (int f = 0; f < 2; f++)
            {
                Assert.Contains("Sprites/ghost_frightened_" + f + ".bmp", names);
                Assert.Contains("Sprites/ghost_frightened_blink_" + f + ".bmp", names);
            }
            foreach (string fruit in new[] { "cherry", "strawberry", "orange", "apple", "melon", "galaxian", "bell", "key" }) Assert.Contains("Sprites/fruit_" + fruit + ".bmp", names);
            foreach (string sfx in new[] { "chomp1", "chomp2", "power", "ghost_eaten", "fruit", "death", "extra_life", "level_start", "game_over", "button", "level_complete" })
                Assert.Contains("Audio/sfx_" + sfx + ".wav", names);
            Assert.Contains("Audio/music_intro.wav", names);
            Assert.Contains("Audio/music_game.wav", names);
            Assert.True(names.Count >= 89, "Expected complete asset pack, found " + names.Count + " files.");

            foreach (string probe in new[] { "Sprites/pac_right_2.bmp", "Sprites/ghost_blinky_down_0.bmp", "Sprites/fruit_cherry.bmp" })
            {
                ZipArchiveEntry entry = zip.GetEntry(probe);
                Assert.NotNull(entry);
                using (Stream s = entry.Open())
                {
                    byte[] header = new byte[2];
                    Assert.Equal(2, s.Read(header, 0, 2));
                    Assert.Equal((byte)'B', header[0]);
                    Assert.Equal((byte)'M', header[1]);
                }
                Assert.True(entry.Length > 1000);
            }
            ZipArchiveEntry music = zip.GetEntry("Audio/music_intro.wav");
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
