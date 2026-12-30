using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Alis.Extension.Language.Translator;
using Xunit;

namespace Alis.Sample.Breakout.Tests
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
        private static string TempDir() => Path.Combine(Path.GetTempPath(), "BreakoutTests", Guid.NewGuid().ToString("N"));

        /// <summary>
        /// Tests that settings records and continue should round trip and reject corrupt files
        /// </summary>
        [Fact]
        public void SettingsRecordsAndContinue_ShouldRoundTripAndRejectCorruptFiles()
        {
            string dir = TempDir();
            BreakoutGame g = new BreakoutGame(dir);
            g.Settings.MusicVolume = 25;
            g.Settings.SfxVolume = 65;
            g.Settings.PaddleSpeed = 920f;
            g.Settings.MouseSensitivity = 1.4f;
            g.Settings.ShowTrails = false;
            g.Settings.ScreenShake = false;
            g.Settings.UseMouse = false;
            g.Records.HighScore = 12345;
            g.Records.BestLevel = 12;
            g.Records.TotalPlayTime = 321.5f;
            g.Records.TotalBlocksDestroyed = 456;
            g.Records.GamesWon = 3;
            g.Records.GamesLost = 4;
            g.Records.MaxCombo = 17;
            g.Records.RunsPlayed = 7;
            g.Records.ChallengeScores["no_miss"] = 777;
            g.Records.CompletedChallenges.Add("no_miss");
            Assert.True(g.SaveProgress());

            BreakoutGame loaded = new BreakoutGame(dir);
            Assert.Equal(25, loaded.Settings.MusicVolume);
            Assert.Equal(65, loaded.Settings.SfxVolume);
            Assert.Equal(920f, loaded.Settings.PaddleSpeed, 2);
            Assert.Equal(1.4f, loaded.Settings.MouseSensitivity, 2);
            Assert.False(loaded.Settings.ShowTrails);
            Assert.False(loaded.Settings.ScreenShake);
            Assert.False(loaded.Settings.UseMouse);
            Assert.Equal(12345, loaded.Records.HighScore);
            Assert.Equal(12, loaded.Records.BestLevel);
            Assert.Equal(321.5f, loaded.Records.TotalPlayTime, 1);
            Assert.Equal(456, loaded.Records.TotalBlocksDestroyed);
            Assert.Equal(3, loaded.Records.GamesWon);
            Assert.Equal(4, loaded.Records.GamesLost);
            Assert.Equal(17, loaded.Records.MaxCombo);
            Assert.Equal(7, loaded.Records.RunsPlayed);
            Assert.Equal(777, loaded.Records.ChallengeScores["no_miss"]);
            Assert.Contains("no_miss", loaded.Records.CompletedChallenges);

            BreakoutGame run = new BreakoutGame(TempDir());
            run.StartClassic();
            Block damaged = new Block { Id = 4444, Type = BlockType.Resistant, X = 320, Y = 180, Width = 64, Height = 26, Hp = 2, MaxHp = 2, BaseScore = 20, Alive = true };
            run.Blocks.Add(damaged);
            run.DamageBlock(damaged, 1);
            run.CollectPowerUp(PowerUpType.Shield);
            run.Paddle.X = 333f;
            double score = run.Score;
            int lives = run.Lives;
            int levelNumber = run.LevelNumber;
            Assert.True(run.SaveContinue());
            Assert.True(run.HasContinue);

            BreakoutGame continued = new BreakoutGame(run.SaveDirectory);
            Assert.True(continued.HasContinue);
            Assert.True(continued.ContinueRun());
            Assert.Equal(BreakoutScreen.Playing, continued.Screen);
            Assert.Equal(BreakoutMode.Classic, continued.Mode);
            Assert.Equal(levelNumber, continued.LevelNumber);
            Assert.Equal(score, continued.Score);
            Assert.Equal(lives, continued.Lives);
            Assert.InRange(continued.Paddle.X, 332.9f, 333.1f);
            Assert.True(continued.HasEffect(PowerUpType.Shield));
            Assert.Single(continued.Balls);
            Assert.Equal(BallState.Stuck, continued.Balls[0].State);
            Assert.Contains(continued.Blocks, b => b.Alive && b.MaxHp > 1 && b.Hp < b.MaxHp);
            continued.DeleteContinue();
            Assert.False(continued.HasContinue);

            string path = BreakoutSaveSystem.SavePath(dir);
            File.WriteAllText(path, "THIS IS NOT A BREAKOUT SAVE");
            BreakoutGame corrupt = new BreakoutGame(dir);
            Assert.True(corrupt.Records.HighScore == 0);
            Assert.False(string.IsNullOrEmpty(corrupt.LastSaveError));
            File.WriteAllText(path, BreakoutSaveSystem.Header + "\nSETTINGS|55|80\nRUN|99|bad");
            BreakoutGame broken = new BreakoutGame(dir);
            Assert.Equal(0, broken.Records.HighScore);
            Assert.True(BreakoutSaveSystem.Delete(dir, out _));
            Assert.False(File.Exists(path));
        }

        /// <summary>
        /// Tests that game over should persist records and detect new high score
        /// </summary>
        [Fact]
        public void GameOver_ShouldPersistRecordsAndDetectNewHighScore()
        {
            string dir = TempDir();
            BreakoutGame g = new BreakoutGame(dir);
            g.StartMode(BreakoutMode.Hardcore);
            Assert.Equal(0, g.Records.GamesLost);
            g.Blocks.Clear();
            g.Obstacles.Clear();
            // Earn some score through a block and then lose the single life.
            Block bonus = new Block { Id = 1, Type = BlockType.Bonus, X = 100, Y = 100, Width = 64, Height = 26, Hp = 1, MaxHp = 1, BaseScore = 100, Alive = true };
            g.Blocks.Add(bonus);
            g.DamageBlock(bonus, 1);
            double gained = g.Score;
            Assert.True(gained >= 200);
            g.Balls.Clear();
            g.Balls.Add(new Ball { X = 480, Y = BreakoutGame.FieldHeight - 10, VX = 0, VY = 500, Radius = 8, State = BallState.Active });
            // keep one destructible block so level complete does not trigger before falling
            g.Blocks.Add(new Block { Id = 2, Type = BlockType.Indestructible, X = 850, Y = 40, Width = 40, Height = 24, Hp = -1, MaxHp = -1, Alive = true });
            g.Blocks.Add(new Block { Id = 3, Type = BlockType.Basic, X = 720, Y = 40, Width = 40, Height = 24, Hp = 1, MaxHp = 1, Alive = true, BaseScore = 10 });
            for (int i = 0; i < 20 && g.Screen == BreakoutScreen.Playing; i++) g.StepFixed(BreakoutGame.FixedStep);
            Assert.Equal(BreakoutScreen.GameOver, g.Screen);
            Assert.Equal(1, g.Records.GamesLost);
            Assert.True(g.Records.HighScore >= (int)gained);
            Assert.True(g.Records.BestLevel >= 1);
            Assert.False(g.HasContinue);
            BreakoutGame loaded = new BreakoutGame(dir);
            Assert.Equal(g.Records.HighScore, loaded.Records.HighScore);
            Assert.Equal(1, loaded.Records.GamesLost);
        }

        /// <summary>
        /// Tests that localization and embedded assets should be complete and playable
        /// </summary>
        [Fact]
        public void LocalizationAndEmbeddedAssets_ShouldBeCompleteAndPlayable()
        {
            SampleLocalization.Initialize(typeof(BreakoutDirector).Assembly);
            var en = SampleLocalization.Table("en");
            var es = SampleLocalization.Table("es");
            var fr = SampleLocalization.Table("fr");
            Assert.True(en.Count > 140);
            Assert.Equal(en.Keys.OrderBy(k => k, StringComparer.Ordinal), es.Keys.OrderBy(k => k, StringComparer.Ordinal));
            Assert.Equal(en.Keys.OrderBy(k => k, StringComparer.Ordinal), fr.Keys.OrderBy(k => k, StringComparer.Ordinal));
            foreach (string key in new[] { "PLAY", "CONTINUE", "GAME MODES", "LEVEL SELECT", "RECORDS", "OPTIONS", "HIGH SCORE", "GAME OVER" })
            {
                Assert.True(en.ContainsKey(key), key);
                Assert.NotEmpty(es[key]);
                Assert.NotEmpty(fr[key]);
            }
            Assert.NotEqual(en["GAME MODES"], es["GAME MODES"]);
            Assert.NotEqual(en["CONTINUE"], fr["CONTINUE"]);
            string active = SampleLocalization.CurrentLanguage;
            Assert.Equal(es["CONTINUE"], SampleLocalization.TranslateForLanguage("es", "CONTINUE"));
            Assert.Equal(active, SampleLocalization.CurrentLanguage);

            using Stream stream = typeof(BreakoutGame).Assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            Assert.NotNull(stream);
            using ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read);
            Dictionary<string, ZipArchiveEntry> entries = zip.Entries.Where(e => !string.IsNullOrEmpty(e.Name))
                .ToDictionary(e => e.FullName.Replace('\\', '/'), e => e, StringComparer.OrdinalIgnoreCase);
            Assert.True(entries.Count >= 40);
            foreach (string image in new[] { "app.bmp", "Sprites/ball.bmp", "Sprites/paddle.bmp" })
            {
                Assert.True(entries.ContainsKey(image), image);
                AssertBmp(entries[image]);
            }
            foreach (string style in new[] { "neon", "sunset", "ocean", "forest", "void" })
            {
                string key = "Backgrounds/bg_" + style + ".bmp";
                Assert.True(entries.ContainsKey(key), key);
                AssertBmp(entries[key]);
            }
            foreach (string block in new[] { "basic", "resistant", "armored", "explosive", "indestructible", "bonus", "powerup", "regenerative", "electric", "multicolor" })
            {
                string key = "Sprites/block_" + block + ".bmp";
                Assert.True(entries.ContainsKey(key), key);
                AssertBmp(entries[key]);
            }
            foreach (PowerUpType type in PowerUpSystem.AllTypes)
            {
                string key = "Sprites/" + PowerUpSystem.IconKey(type) + ".bmp";
                Assert.True(entries.ContainsKey(key), key);
                AssertBmp(entries[key]);
            }
            foreach (string audio in new[]
                     {
                         "Audio/music_arcade.wav", "Audio/sfx_bounce_wall.wav", "Audio/sfx_bounce_paddle.wav",
                         "Audio/sfx_block_hit.wav", "Audio/sfx_block_break.wav", "Audio/sfx_explosion.wav",
                         "Audio/sfx_powerup.wav", "Audio/sfx_life_lost.wav", "Audio/sfx_level_complete.wav",
                         "Audio/sfx_game_over.wav", "Audio/sfx_record.wav", "Audio/sfx_laser.wav",
                         "Audio/sfx_launch.wav", "Audio/sfx_shield.wav", "Audio/sfx_toggle.wav"
                     })
            {
                Assert.True(entries.ContainsKey(audio), audio);
                using Stream s = entries[audio].Open();
                byte[] header = new byte[4];
                Assert.Equal(4, s.Read(header, 0, 4));
                Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(header));
                Assert.True(entries[audio].Length > 200);
            }
        }

        /// <summary>
        /// Asserts the bmp using the specified entry
        /// </summary>
        /// <param name="entry">The entry</param>
        private static void AssertBmp(ZipArchiveEntry entry)
        {
            using Stream s = entry.Open();
            byte[] h = new byte[2];
            Assert.Equal(2, s.Read(h, 0, 2));
            Assert.Equal((byte)'B', h[0]);
            Assert.Equal((byte)'M', h[1]);
            Assert.True(entry.Length > 150);
        }
    }
}
