// --------------------------------------------------------------------------
//  File:SurvivalPresentationTests.cs
//  Alis: WILDERNESS - The Last Survivor - audio, effects, rendering and asset tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Audio;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Sample.Survival.Test
{
    /// <summary>
    ///     Presentation-layer tests for WILDERNESS: ALIS audio buses and clip catalog, particle
    ///     effects and floating text limits, every rendered screen/panel/debug/weather state and
    ///     completeness of the embedded BMP/WAV asset pack.
    /// </summary>
    public class SurvivalPresentationTests
    {
        /// <summary>
        /// Tests that audio should configure independent buses and register all clips
        /// </summary>
        [Fact]
        public void Audio_ShouldConfigureIndependentBusesAndRegisterAllClips()
        {
            SurvivalSettings settings = new SurvivalSettings();
            settings.SetMaster(0.5f);
            settings.SetMusic(0.4f);
            settings.SetSfx(0.25f);
            using SurvivalAudio audio = new SurvivalAudio(null, false);
            audio.ApplySettings(settings);
            Assert.Equal(0.5f, audio.Mixer.GetEffectiveVolume(AudioBus.Master), 3);
            Assert.Equal(0.2f, audio.Mixer.GetEffectiveVolume(AudioBus.Music), 3);
            Assert.Equal(0.075f, audio.Mixer.GetEffectiveVolume(AudioBus.Ambience), 3);
            Assert.Equal(0.125f, audio.Mixer.GetEffectiveVolume(AudioBus.Effects), 3);
            settings.SetMusic(2f);
            Assert.Equal(1f, settings.MusicVolume);
            settings.SetMaster(-1f);
            Assert.Equal(0f, settings.MasterVolume);
            settings.Adjust(0, 5f);
            Assert.Equal(1f, settings.MasterVolume);
            settings.Adjust(2, -5f);
            Assert.Equal(0f, settings.SfxVolume);
            audio.ApplySettings(settings);
            Assert.Equal(1f, audio.Mixer.GetEffectiveVolume(AudioBus.Master), 3);
            Assert.Equal(0f, audio.Mixer.GetEffectiveVolume(AudioBus.Effects), 3);
            Assert.Equal(0f, audio.Mixer.GetEffectiveVolume(AudioBus.Ambience), 3);
            settings.SetMaster(0f);
            audio.ApplySettings(settings);
            Assert.Equal(0f, audio.Mixer.GetEffectiveVolume(AudioBus.Master), 3);
            Assert.Equal(0f, audio.Mixer.GetEffectiveVolume(AudioBus.Music), 3);
            Assert.Equal(0.65f, new SurvivalSettings().MusicVolume, 3);
            settings.SetMaster(float.NaN);
            Assert.Equal(0f, settings.MasterVolume);
            settings.Adjust(9, 1f);
            Assert.Equal(0f, settings.GetVolume(9));

            Assert.True(audio.Library.Count >= 27, "Expected day/night music, rain and 24 SFX clips");
            string[] required =
            {
                "music_day", "music_night", "amb_rain", "step_grass", "step_sand", "step_stone", "chop",
                "mine", "pickup", "build", "chest_open", "craft", "eat", "drink", "attack", "hit", "creature",
                "creature_die", "player_hurt", "water_splash", "thunder", "fire", "death", "door", "sleep",
                "ui_click", "ui_deny"
            };
            foreach (string id in required)
            {
                Assert.True(audio.Library.TryGet(id, out AudioClip clip), "Missing clip " + id);
                Assert.NotNull(clip);
                Assert.StartsWith("Audio/", clip.Resource);
                Assert.EndsWith(".wav", clip.Resource);
                if (id.StartsWith("music", StringComparison.Ordinal))
                {
                    Assert.Equal(AudioBus.Music, clip.Bus);
                    Assert.True(clip.Loop);
                }
                else if (id == "amb_rain")
                {
                    Assert.Equal(AudioBus.Ambience, clip.Bus);
                    Assert.True(clip.Loop);
                }
                else
                {
                    Assert.Equal(AudioBus.Effects, clip.Bus);
                    Assert.False(clip.Loop);
                }
            }

            // Silent facade should tolerate playback calls and disposal.
            audio.SetMusic("music_day");
            audio.SetMusic("music_night");
            audio.SetAmbience("amb_rain");
            audio.SetAmbience(string.Empty);
            audio.PlaySfx("ui_click");
            audio.Update(0.1f);
            audio.Dispose();
            audio.Dispose();
            audio.PlaySfx("ui_click");
            audio.Update(0.1f);
            Assert.True(true);
        }

        /// <summary>
        /// Tests that effects should emit all particle families and respect limits
        /// </summary>
        [Fact]
        public void Effects_ShouldEmitAllParticleFamiliesAndRespectLimits()
        {
            SurvivalGame game = new SurvivalGame();
            SurvivalEffects effects = game.Effects;
            effects.Clear();
            Assert.Equal(0, effects.ParticleCount);
            Assert.IsType<ParticleSystem>(effects.Particles);
            Color accent = new Color(120, 220, 160, 255);
            effects.WoodChips(100f, 100f);
            effects.RockDebris(100f, 100f, false);
            effects.RockDebris(100f, 100f, true);
            effects.GroundDust(100f, 100f, accent, 4);
            effects.WaterSplash(100f, 100f);
            effects.Sparks(100f, 100f, accent, 8);
            effects.PickupSparkle(100f, 100f);
            effects.FireMote(100f, 100f, accent);
            effects.AmbientMote(100f, 100f, accent);
            effects.DeathBurst(100f, 100f, accent);
            effects.BuildDust(100f, 100f);
            effects.SmokePuff(100f, 100f, 5);
            Assert.True(effects.ParticleCount > 20);
            effects.FloatingText(100f, 100f, "TEST", accent, 0.7f, 1f);
            Assert.Single(effects.FloatingTexts);
            effects.FloatingText(110f, 100f, "TEST2", accent);
            Assert.Equal(2, effects.FloatingTexts.Count);
            effects.Update(0.2f);
            Assert.True(effects.ParticleCount > 0);
            effects.Update(3f);
            Assert.Empty(effects.FloatingTexts);
            effects.Clear();
            Assert.Equal(0, effects.ParticleCount);
            Assert.Empty(effects.FloatingTexts);

            for (int i = 0; i < 400; i++)
            {
                effects.FloatingText(1f, 1f, i.ToString(), accent);
                effects.SmokePuff(100f, 100f, 12);
                effects.Sparks(100f, 100f, accent, 20);
            }

            Assert.True(effects.FloatingTexts.Count <= SurvivalConfig.MaxFloatingTexts);
            Assert.True(effects.ParticleCount <= SurvivalConfig.ParticleCapacity);
            Assert.True(effects.ParticleCount > 0);
        }

        /// <summary>
        /// Tests that director should load every asset and render every screen panel and weather state
        /// </summary>
        [Fact]
        public void Director_ShouldLoadEveryAssetAndRenderEveryScreenPanelAndWeatherState()
        {
            SurvivalDirector director = new SurvivalDirector();
            SurvivalGame game = director.Game;
            Assert.Same(game, director.Game);
            Assert.True(director.HasImageForTest("Tiles/grass_1.bmp"));
            Assert.True(director.HasImageForTest("Characters/alex_idle.bmp"));
            Assert.True(director.HasImageForTest("Animals/wolf.bmp"));
            Assert.True(director.HasImageForTest("Enemies/dark_knight.bmp"));
            Assert.True(director.HasImageForTest("Items/wood.bmp"));
            Assert.True(director.HasImageForTest("Structures/campfire.bmp"));
            Assert.True(director.HasImageForTest("Resources/tree.bmp"));
            Assert.True(director.HasImageForTest("UI/bg_title.bmp"));
            Assert.True(director.HasImageForTest("UI/ui_health.bmp"));
            Assert.False(director.HasImageForTest("missing/nope.bmp"));
            Assert.False(director.HasImageForTest(null));

            // Decode every referenced sprite through the director's image loader.
            for (int i = 1; i <= 2; i++)
            {
                foreach (string tile in new[]
                         {
                             "grass", "dark_grass", "sand", "water", "shallow_water", "rock", "mud", "snow"
                         })
                {
                    Assert.True(director.HasImageForTest("Tiles/" + tile + "_" + i + ".bmp"), "tile " + tile);
                }
            }

            foreach (ResourceDef def in ResourceCatalog.All.Values)
            {
                Assert.True(director.HasImageForTest(def.SpriteResource), "resource " + def.SpriteResource);
                if (!string.IsNullOrEmpty(def.DepletedResource))
                {
                    Assert.True(director.HasImageForTest(def.DepletedResource), "depleted " + def.DepletedResource);
                }
            }

            foreach (StructureDef def in StructureCatalog.All.Values)
            {
                Assert.True(director.HasImageForTest(def.SpriteResource), "structure " + def.SpriteResource);
            }

            Assert.True(director.HasImageForTest("Structures/campfire_out.bmp"));
            Assert.True(director.HasImageForTest("Structures/wooden_door_open.bmp"));
            foreach (ItemDef def in ItemDatabase.All.Values)
            {
                Assert.True(director.HasImageForTest(def.IconResource), "item " + def.IconResource);
            }

            foreach (AnimalDef def in AnimalCatalog.All.Values)
            {
                Assert.True(director.HasImageForTest(def.SpriteResource), "animal " + def.SpriteResource);
            }

            foreach (EnemyDef def in EnemyCatalog.All.Values)
            {
                Assert.True(director.HasImageForTest(def.SpriteResource), "enemy " + def.SpriteResource);
            }

            foreach (string state in new[]
                     {
                         "idle", "walk", "run", "attack", "gather", "chop", "mine", "build", "pickup", "hurt",
                         "dodge", "sleep", "fishing", "death"
                     })
            {
                Assert.True(director.HasImageForTest("Characters/alex_" + state + ".bmp"), "alex " + state);
            }

            foreach (string icon in new[] { "app.bmp", "bg_title.bmp", "ui_health.bmp", "ui_hunger.bmp", "ui_thirst.bmp", "ui_energy.bmp" })
            {
                Assert.True(director.HasImageForTest("UI/" + icon), "UI " + icon);
            }

            UiBatch ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);

            // Main menu with notice, options screen.
            game.ShowNotice("NO SAVE FILE FOUND", 2f);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.OpenOptions(SurvivalScreen.MainMenu);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.AdjustOption(0, 0.1f);
            game.AdjustOption(3, 1f);
            game.CloseOptions();

            // Playing world with all enemy and animal archetypes, effects, drops and weather states.
            game.SaveFilePath = Path.Combine(Path.GetTempPath(), "alis-survival-tests",
                Guid.NewGuid().ToString("N") + ".sav");
            game.NewGame(SurvivalConfig.DefaultSeed);
            SurvivalPlayer p = game.Player;
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            foreach (EnemyKind kind in Enum.GetValues(typeof(EnemyKind)))
            {
                game.SpawnEnemy(kind, p.X + 22f + (int) kind * 12f, p.Y + 12f, true);
            }

            game.SetDebug(true);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.SetDebug(false);

            game.Clock.JumpToPhase(TimePhase.Night);
            game.Weather.SetWeather(WeatherType.Rainy, 30f);
            game.Update(0.1f);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.Weather.SetWeather(WeatherType.Foggy, 30f);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.Weather.SetWeather(WeatherType.Storm, 30f);
            game.Weather.Update(0.1f, game.Clock);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.Clock.JumpToPhase(TimePhase.Day);
            game.Weather.SetWeather(WeatherType.Sunny, 30f);

            // Every modal panel.
            game.OpenInventoryPanel();
            game.SelectInventorySlot(0);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.ClosePanel();

            game.OpenCraftingPanel();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.MoveCraftingCategory(1);
            game.SelectRecipeIndex(0);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.ClosePanel();

            game.OpenBuildPanel();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.ClosePanel();

            game.ToggleMapPanel();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.ClosePanel();

            StructureEntity chest = new StructureEntity
            {
                Id = 99, Kind = StructureKind.WoodenChest, X = p.X + 20f, Y = p.Y, Lit = false
            };
            chest.EnsureStorage();
            chest.Storage.TryAdd(ItemIds.Wood, 5);
            game.OpenStoragePanel(chest);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.ClosePanel();

            StructureEntity campfire = new StructureEntity
            {
                Id = 100, Kind = StructureKind.Campfire, X = p.X + 30f, Y = p.Y, Lit = true
            };
            campfire.StartJob(RecipeDatabase.Get("cook_meat"));
            game.OpenStationPanel(campfire);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.ClosePanel();

            StructureEntity furnace = new StructureEntity
            {
                Id = 101, Kind = StructureKind.Furnace, X = p.X + 40f, Y = p.Y
            };
            game.OpenStationPanel(furnace);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.ClosePanel();

            // Placement preview requires a hammer; grant one and try a wall place mode.
            game.TryAddItem(ItemIds.WoodenHammer, 1);
            game.TryAddItem(ItemIds.Wood, 8);
            game.BeginPlacement(StructureKind.WoodenWall);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.CancelPlacement();

            // Pause and death overlays.
            game.Pause();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.Resume();

            p.InvulnerableTimer = 0f;
            p.HasRespawnBed = false;
            game.ApplyDamageToPlayer(999f, p.X + 10f, p.Y);
            Assert.Equal(SurvivalScreen.Death, game.Screen);
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
            game.ReturnToMenu();
            ui = new UiBatch();
            director.RenderForTest(ui);
            Assert.True(ui.Count > 0);
        }

        /// <summary>
        /// Tests that assets should contain all referenced bmp and wav files in embedded pack
        /// </summary>
        [Fact]
        public void Assets_ShouldContainAllReferencedBmpAndWavFilesInEmbeddedPack()
        {
            using Stream stream = typeof(SurvivalGame).Assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            Assert.NotNull(stream);
            using ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read);
            Dictionary<string, ZipArchiveEntry> entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                string name = entry.FullName.Replace('\\', '/');
                entries[name] = entry;
                entries[entry.Name] = entry;
            }

            void Require(string resource)
            {
                Assert.False(string.IsNullOrWhiteSpace(resource));
                string normalized = resource.Replace('\\', '/');
                string file = Path.GetFileName(normalized);
                Assert.True(entries.ContainsKey(normalized) || entries.ContainsKey(file), "Missing asset: " + resource);
                ZipArchiveEntry entry = entries.ContainsKey(normalized) ? entries[normalized] : entries[file];
                Assert.True(entry.Length > 0, "Empty asset: " + resource);
            }

            for (int i = 1; i <= 2; i++)
            {
                foreach (string tile in new[]
                         {
                             "grass", "dark_grass", "sand", "water", "shallow_water", "rock", "mud", "snow"
                         })
                {
                    Require("Tiles/" + tile + "_" + i + ".bmp");
                }
            }

            foreach (ResourceDef def in ResourceCatalog.All.Values)
            {
                Require(def.SpriteResource);
                if (!string.IsNullOrEmpty(def.DepletedResource))
                {
                    Require(def.DepletedResource);
                }
            }

            foreach (StructureDef def in StructureCatalog.All.Values)
            {
                Require(def.SpriteResource);
            }

            Require("Structures/campfire_out.bmp");
            Require("Structures/wooden_door_open.bmp");
            foreach (ItemDef def in ItemDatabase.All.Values)
            {
                Require(def.IconResource);
            }

            foreach (AnimalDef def in AnimalCatalog.All.Values)
            {
                Require(def.SpriteResource);
            }

            foreach (EnemyDef def in EnemyCatalog.All.Values)
            {
                Require(def.SpriteResource);
            }

            foreach (string state in new[]
                     {
                         "idle", "walk", "run", "attack", "gather", "chop", "mine", "build", "pickup", "hurt",
                         "dodge", "sleep", "fishing", "death"
                     })
            {
                Require("Characters/alex_" + state + ".bmp");
            }

            foreach (string icon in new[] { "app.bmp", "bg_title.bmp", "ui_health.bmp", "ui_hunger.bmp", "ui_thirst.bmp", "ui_energy.bmp" })
            {
                Require("UI/" + icon);
            }

            AudioLibrary library = SurvivalAudioCatalog.BuildLibrary();
            Assert.True(library.Count >= 27);
            foreach (AudioClip clip in library.Clips)
            {
                Require(clip.Resource);
                ZipArchiveEntry entry = entries[clip.Resource.Replace('\\', '/')];
                using Stream audioStream = entry.Open();
                using BinaryReader reader = new BinaryReader(audioStream);
                string riff = Encoding.ASCII.GetString(reader.ReadBytes(4));
                reader.ReadInt32();
                string wave = Encoding.ASCII.GetString(reader.ReadBytes(4));
                string fmt = Encoding.ASCII.GetString(reader.ReadBytes(4));
                int fmtSize = reader.ReadInt32();
                short format = reader.ReadInt16();
                short channels = reader.ReadInt16();
                int sampleRate = reader.ReadInt32();
                reader.ReadInt32();
                reader.ReadInt16();
                short bits = reader.ReadInt16();
                Assert.Equal("RIFF", riff);
                Assert.Equal("WAVE", wave);
                Assert.Equal("fmt ", fmt);
                Assert.Equal(16, fmtSize);
                Assert.Equal(1, format);
                Assert.Equal(1, channels);
                Assert.Equal(22050, sampleRate);
                Assert.Equal(16, bits);
                Assert.True(entry.Length > 44, "WAV should contain samples: " + clip.Resource);
            }

            // BMP headers are valid uncompressed 32-bit images.
            foreach (string resource in new[]
                     {
                         "Tiles/grass_1.bmp", "UI/bg_title.bmp", "Characters/alex_idle.bmp", "Items/wood.bmp",
                         "Animals/deer.bmp", "Enemies/cave_monster.bmp", "Structures/campfire.bmp",
                         "Resources/tree.bmp"
                     })
            {
                ZipArchiveEntry entry = entries[resource];
                using Stream imageStream = entry.Open();
                using BinaryReader reader = new BinaryReader(imageStream);
                Assert.Equal((byte) 'B', reader.ReadByte());
                Assert.Equal((byte) 'M', reader.ReadByte());
                reader.ReadInt32();
                reader.ReadInt16();
                reader.ReadInt16();
                int offset = reader.ReadInt32();
                int dibSize = reader.ReadInt32();
                int width = reader.ReadInt32();
                int height = reader.ReadInt32();
                reader.ReadInt16();
                short bpp = reader.ReadInt16();
                Assert.Equal(54, offset);
                Assert.Equal(40, dibSize);
                Assert.True(width > 0 && height > 0);
                Assert.Equal(32, bpp);
                Assert.True(entry.Length == 54 + width * height * 4);
            }

            // Asset pack also contains no corrupt zero-byte files.
            Assert.All(archive.Entries, e => Assert.True(e.Length > 0 || string.IsNullOrEmpty(e.Name)));
        }

        /// <summary>
        /// Tests that sprite sheets should match authored frame grids for crisp native rendering
        /// </summary>
        [Fact]
        public void SpriteSheets_ShouldMatchAuthoredFrameGridsForCrispNativeRendering()
        {
            using Stream stream = typeof(SurvivalGame).Assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            Assert.NotNull(stream);
            using ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read);
            Dictionary<string, ZipArchiveEntry> entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                string name = entry.FullName.Replace('\\', '/');
                entries[name] = entry;
                entries[entry.Name] = entry;
            }

            (int width, int height) ReadSize(string resource)
            {
                string normalized = resource.Replace('\\', '/');
                Assert.True(entries.ContainsKey(normalized) || entries.ContainsKey(Path.GetFileName(normalized)),
                    "Missing asset: " + resource);
                ZipArchiveEntry entry = entries.ContainsKey(normalized) ? entries[normalized] : entries[Path.GetFileName(normalized)];
                using Stream imageStream = entry.Open();
                using BinaryReader reader = new BinaryReader(imageStream);
                reader.ReadBytes(18);
                int width = reader.ReadInt32();
                int height = Math.Abs(reader.ReadInt32());
                return (width, height);
            }

            foreach (string state in new[]
                     {
                         "idle", "walk", "run", "attack", "gather", "chop", "mine", "build", "pickup", "hurt",
                         "dodge", "sleep", "fishing", "death"
                     })
            {
                (int width, int height) = ReadSize("Characters/alex_" + state + ".bmp");
                Assert.Equal(64, width);
                Assert.Equal(96, height);
            }

            foreach (AnimalDef def in AnimalCatalog.All.Values)
            {
                (int width, int height) = ReadSize(def.SpriteResource);
                Assert.True(def.FrameWidth > 0 && def.FrameHeight > 0, def.SpriteResource);
                Assert.Equal(def.FrameWidth * 6, width);
                Assert.Equal(def.FrameHeight * 4, height);
            }

            foreach (EnemyDef def in EnemyCatalog.All.Values)
            {
                (int width, int height) = ReadSize(def.SpriteResource);
                Assert.True(def.FrameWidth > 0 && def.FrameHeight > 0, def.SpriteResource);
                Assert.Equal(def.FrameWidth * 6, width);
                Assert.Equal(def.FrameHeight * 4, height);
            }

            (int titleWidth, int titleHeight) = ReadSize("UI/bg_title.bmp");
            Assert.Equal(SurvivalConfig.DesignWidth, titleWidth);
            Assert.Equal(SurvivalConfig.DesignHeight, titleHeight);
        }
    }
}
