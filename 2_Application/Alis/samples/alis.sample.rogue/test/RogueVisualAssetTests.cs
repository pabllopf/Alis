// --------------------------------------------------------------------------
//  File:RogueVisualAssetTests.cs
//  Alis: Rogue sample - owned sprites, tiles, effects, new enemies and ambience tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Xunit;

namespace Alis.Sample.Rogue.Test
{
    /// <summary>
    /// The rogue visual asset tests class
    /// </summary>
    public class RogueVisualAssetTests
    {
        /// <summary>
        /// Opens the assets
        /// </summary>
        /// <returns>The entries</returns>
        private static Dictionary<string, ZipArchiveEntry> OpenAssets()
        {
            Stream stream = typeof(RogueGame).Assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            Assert.NotNull(stream);
            ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read);
            Dictionary<string, ZipArchiveEntry> entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                entries[entry.FullName.Replace('\\', '/')] = entry;
                entries[entry.Name] = entry;
            }

            return entries;
        }

        /// <summary>
        /// Reads the bmp size using the specified entry
        /// </summary>
        /// <param name="entry">The entry</param>
        /// <returns>The int width int height</returns>
        private static (int width, int height) ReadBmpSize(ZipArchiveEntry entry)
        {
            using Stream stream = entry.Open();
            using BinaryReader reader = new BinaryReader(stream);
            reader.ReadBytes(18);
            int width = reader.ReadInt32();
            int height = Math.Abs(reader.ReadInt32());
            return (width, height);
        }

        /// <summary>
        /// Tests that owned art pack should contain hero enemy tile prop and logo sheets with authored dimensions
        /// </summary>
        [Fact]
        public void OwnedArtPack_ShouldContainHeroEnemyTilePropAndLogoSheetsWithAuthoredDimensions()
        {
            Dictionary<string, ZipArchiveEntry> entries = OpenAssets();
            (string file, int width, int height)[] expected =
            {
                ("player_sheet.bmp", 128, 160),
                ("enemy_goblin.bmp", 128, 160),
                ("enemy_skeleton.bmp", 128, 160),
                ("enemy_cultist.bmp", 128, 160),
                ("enemy_brute.bmp", 128, 160),
                ("enemy_wraith.bmp", 128, 160),
                ("enemy_rat.bmp", 96, 96),
                ("enemy_boss.bmp", 192, 224),
                ("tiles_cellar.bmp", 192, 48),
                ("tiles_flooded.bmp", 192, 48),
                ("tiles_ember.bmp", 192, 48),
                ("tiles_throne.bmp", 192, 48),
                ("chest_closed.bmp", 32, 32),
                ("chest_open.bmp", 32, 32),
                ("exit_portal.bmp", 192, 48),
                ("relic_bloom.bmp", 128, 32),
                ("gold.bmp", 64, 16),
                ("potion.bmp", 16, 20),
                ("equipment.bmp", 20, 20),
                ("brazier.bmp", 96, 32),
                ("projectile_friendly.bmp", 96, 24),
                ("projectile_enemy.bmp", 96, 24),
                ("slash.bmp", 256, 64),
                ("glow.bmp", 64, 64),
                ("shadow.bmp", 32, 16),
                ("logo.bmp", 128, 128)
            };

            foreach ((string file, int width, int height) in expected)
            {
                Assert.True(entries.ContainsKey(file), "Missing Rogue art asset " + file);
                (int actualWidth, int actualHeight) = ReadBmpSize(entries[file]);
                Assert.Equal(width, actualWidth);
                Assert.Equal(height, actualHeight);
                Assert.True(entries[file].Length == 54 + width * height * 4, file);
            }
        }

        /// <summary>
        /// Tests that owned audio pack should contain footsteps enemy voices and per floor ambience
        /// </summary>
        [Fact]
        public void OwnedAudioPack_ShouldContainFootstepsEnemyVoicesAndPerFloorAmbience()
        {
            Dictionary<string, ZipArchiveEntry> entries = OpenAssets();
            string[] files =
            {
                "sfx_footstep_0.wav", "sfx_footstep_1.wav", "sfx_goblin.wav", "sfx_skeleton.wav",
                "sfx_cultist.wav", "sfx_brute.wav", "sfx_rat.wav", "sfx_wraith.wav",
                "sfx_boss_ambient.wav", "sfx_projectile.wav", "ambience_cellar.wav",
                "ambience_flooded.wav", "ambience_ember.wav", "ambience_throne.wav"
            };
            foreach (string file in files)
            {
                Assert.True(entries.ContainsKey(file), "Missing Rogue audio asset " + file);
                ZipArchiveEntry entry = entries[file];
                using Stream stream = entry.Open();
                using BinaryReader reader = new BinaryReader(stream);
                Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(reader.ReadBytes(4)));
                reader.ReadInt32();
                Assert.Equal("WAVE", System.Text.Encoding.ASCII.GetString(reader.ReadBytes(4)));
                Assert.True(entry.Length > 500, file);
            }
        }

        /// <summary>
        /// Tests that new enemy archetypes should spawn use stats and keep distinct identities
        /// </summary>
        [Fact]
        public void NewEnemyArchetypes_ShouldSpawnUseStatsAndKeepDistinctIdentities()
        {
            RogueGame game = new RogueGame();
            game.StartGame();
            game.ClearEnemiesForTest();
            game.SetPlayerForTest(600f, 400f);
            game.AddEnemyForTest(660f, 400f, (int) RogueEnemyKind.Rat);
            game.AddEnemyForTest(700f, 420f, (int) RogueEnemyKind.Wraith);
            Assert.Contains(game.Enemies, enemy => enemy.Type == RogueEnemyKind.Rat);
            Assert.Contains(game.Enemies, enemy => enemy.Type == RogueEnemyKind.Wraith);
            RogueEnemy rat = game.Enemies.First(enemy => enemy.Type == RogueEnemyKind.Rat);
            RogueEnemy wraith = game.Enemies.First(enemy => enemy.Type == RogueEnemyKind.Wraith);
            Assert.True(rat.MoveSpeed > wraith.MoveSpeed);
            Assert.True(wraith.RangedAttack);
            Assert.False(rat.RangedAttack);
            Assert.True(RogueLoc.HasKey("enemy.rat.name"));
            Assert.True(RogueLoc.HasKey("enemy.wraith.name"));
            Assert.NotEqual(RogueEnemyCatalog.NameKey(rat.Type), RogueEnemyCatalog.NameKey(wraith.Type));
            int before = game.Projectiles.Count;
            for (int i = 0; i < 90; i++)
            {
                game.Update(1f / 30f, 0f, 0f);
            }

            Assert.True(game.Projectiles.Count >= before);
        }
    }
}
