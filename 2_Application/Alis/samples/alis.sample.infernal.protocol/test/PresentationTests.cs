// --------------------------------------------------------------------------
//  File: PresentationTests.cs
//  Alis: INFERNAL PROTOCOL - renderer, HUD, weapons, lighting, effects, audio, layout, input, assets tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Sample.InfernalProtocol.Test
{
    /// <summary>
    /// The presentation tests class
    /// </summary>
    public class PresentationTests
    {
        /// <summary>
        /// The expected wall textures
        /// </summary>
        private static readonly string[] ExpectedWallTextures =
        {
            "Textures/wall_metal.bmp", "Textures/wall_industrial.bmp", "Textures/wall_concrete.bmp",
            "Textures/wall_rock.bmp", "Textures/wall_flesh.bmp", "Textures/wall_energy.bmp",
            "Textures/wall_crystal.bmp", "Textures/wall_tech.bmp", "Textures/wall_infernal.bmp",
            "Textures/wall_military.bmp", "Textures/wall_cathedral.bmp", "Textures/wall_core.bmp",
            "Textures/wall_door_metal.bmp", "Textures/wall_door_hell.bmp", "Textures/wall_door_energy.bmp"
        };

        /// <summary>
        /// The expected floor textures
        /// </summary>
        private static readonly string[] ExpectedFloorTextures =
        {
            "Floors/metal.bmp", "Floors/grate.bmp", "Floors/concrete.bmp", "Floors/rock.bmp", "Floors/blood.bmp",
            "Floors/obsidian.bmp", "Floors/tech.bmp", "Floors/ash.bmp", "Floors/ceil_metal.bmp", "Floors/ceil_dark.bmp",
            "Floors/ceil_hell.bmp", "Floors/ceil_energy.bmp"
        };

        /// <summary>
        /// The expected effects
        /// </summary>
        private static readonly string[] ExpectedEffects =
        {
            "Effects/white.bmp", "Effects/glow.bmp", "Effects/vignette.bmp", "Effects/damage_vignette.bmp",
            "Effects/crosshair.bmp", "Effects/muzzle_flash.bmp", "Effects/plasma_bolt.bmp", "Effects/rocket.bmp",
            "Effects/fireball.bmp", "Effects/explosion.bmp", "Effects/blood.bmp", "Effects/spark.bmp",
            "Effects/smoke.bmp", "Effects/shard.bmp", "Effects/prop_torch.bmp", "Effects/prop_core.bmp",
            "Effects/prop_crate.bmp", "Effects/prop_pillar.bmp", "Effects/pickup_health.bmp", "Effects/pickup_armor.bmp",
            "Effects/pickup_ammo.bmp", "Effects/pickup_fuel.bmp"
        };

        /// <summary>
        /// The expected ui
        /// </summary>
        private static readonly string[] ExpectedUi =
        {
            "UI/app.bmp", "UI/bg_title.bmp", "UI/icon_health.bmp", "UI/icon_armor.bmp", "UI/icon_ammo.bmp",
            "UI/icon_fuel.bmp", "UI/icon_glory.bmp", "UI/icon_chainsaw.bmp", "UI/icon_flame.bmp", "UI/icon_skull.bmp",
            "UI/icon_healthcross.bmp", "UI/icon_shield.bmp",
            "UI/level_01.bmp", "UI/level_02.bmp", "UI/level_03.bmp", "UI/level_04.bmp", "UI/level_05.bmp",
            "UI/level_06.bmp", "UI/level_07.bmp", "UI/level_08.bmp"
        };

        /// <summary>
        /// Alls the image resources
        /// </summary>
        /// <returns>The list</returns>
        private static List<string> AllImageResources()
        {
            List<string> list = new List<string>();
            list.AddRange(ExpectedWallTextures);
            list.AddRange(ExpectedFloorTextures);
            list.AddRange(ExpectedEffects);
            list.AddRange(ExpectedUi);
            foreach (WeaponDefinition w in WeaponCatalog.All) list.Add(w.SpriteSheet);
            list.Add("Weapons/chainsaw.bmp");
            list.Add("Weapons/flamethrower.bmp");
            list.Add("Player/glory_arms.bmp");
            foreach (EnemyKind k in Enum.GetValues(typeof(EnemyKind))) list.Add(EnemyDatabase.Get(k).Sheet);
            foreach (BossKind b in EnemyDatabase.BossKinds) list.Add(EnemyDatabase.GetBoss(b).Sheet);
            return list;
        }

        /// <summary>
        /// Renders the director
        /// </summary>
        /// <param name="director">The director</param>
        /// <param name="batch">The batch</param>
        /// <returns>The int</returns>
        private static int Render(InfernalDirector director, out UiBatch batch)
        {
            batch = new UiBatch();
            director.RenderForTest(batch);
            return batch.Count;
        }

        /// <summary>
        /// Renders the director
        /// </summary>
        /// <param name="director">The director</param>
        /// <returns>The int</returns>
        private static int Render(InfernalDirector director)
        {
            return Render(director, out _);
        }

        /// <summary>
        /// Centers the r
        /// </summary>
        /// <param name="r">The </param>
        /// <returns>The vector</returns>
        private static Vector2F Center(InfernalRect r) => new Vector2F(r.CenterX, r.CenterY);
        /// <summary>
        /// Tests that assets should contain complete validated bmp and wav set
        /// </summary>
        [Fact]
        public void Assets_ShouldContainCompleteValidatedBmpAndWavSet()
        {
            List<string> images = AllImageResources();
            Assert.Equal(91, images.Count);
            Assert.Equal(91, images.Distinct().Count());
            using Stream stream = typeof(InfernalGame).Assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            Assert.NotNull(stream);
            using ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read);
            Dictionary<string, ZipArchiveEntry> entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
            List<ZipArchiveEntry> files = new List<ZipArchiveEntry>();
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                if (string.IsNullOrEmpty(entry.Name)) continue;
                string name = entry.FullName.Replace('\\', '/');
                Assert.False(entries.ContainsKey(name), "Duplicate asset " + name);
                entries[name] = entry;
                files.Add(entry);
            }

            Assert.Equal(122, files.Count);
            Assert.Equal(91, files.Count(e => e.Name.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase)));
            Assert.Equal(31, files.Count(e => e.Name.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)));
            Assert.All(files, e => Assert.True(e.Length > 0, "Zero-byte asset " + e.FullName));
            Assert.All(files, e => Assert.True(e.Name.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase) ||
                                                    e.Name.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)));
            foreach (string resource in images)
            {
                ZipArchiveEntry entry = RequireAsset(entries, resource);
                using BinaryReader reader = new BinaryReader(entry.Open());
                Assert.Equal((byte)'B', reader.ReadByte());
                Assert.Equal((byte)'M', reader.ReadByte());
                int fileSize = reader.ReadInt32();
                Assert.Equal(0, reader.ReadInt16());
                Assert.Equal(0, reader.ReadInt16());
                int offset = reader.ReadInt32();
                int dib = reader.ReadInt32();
                int width = reader.ReadInt32();
                int height = reader.ReadInt32();
                short planes = reader.ReadInt16();
                short bpp = reader.ReadInt16();
                int compression = reader.ReadInt32();
                int imgSize = reader.ReadInt32();
                Assert.Equal(54, offset);
                Assert.Equal(40, dib);
                Assert.Equal(1, planes);
                Assert.Equal(32, bpp);
                Assert.Equal(0, compression);
                Assert.Equal(54 + width * height * 4, fileSize);
                Assert.Equal(width * height * 4, imgSize);
                Assert.Equal(fileSize, entry.Length);
                AssertExpectedDimensions(resource, width, height);
            }

            AudioLibrary library = AudioCatalog.BuildLibrary();
            Assert.Equal(31, library.Count);
            Assert.Equal(4, AudioCatalog.MusicIds.Length);
            Assert.Equal(26, AudioCatalog.EffectIds.Length);
            foreach (string id in AudioCatalog.MusicIds.Concat(AudioCatalog.EffectIds).Append("ambience"))
            {
                Assert.True(library.TryGet(id, out AudioClip clip), "Missing audio clip " + id);
                ZipArchiveEntry entry = RequireAsset(entries, clip.Resource);
                using BinaryReader reader = new BinaryReader(entry.Open());
                string riff = Encoding.ASCII.GetString(reader.ReadBytes(4));
                int riffSize = reader.ReadInt32();
                string wave = Encoding.ASCII.GetString(reader.ReadBytes(4));
                string fmt = Encoding.ASCII.GetString(reader.ReadBytes(4));
                int fmtSize = reader.ReadInt32();
                short format = reader.ReadInt16();
                short channels = reader.ReadInt16();
                int sampleRate = reader.ReadInt32();
                int byteRate = reader.ReadInt32();
                short blockAlign = reader.ReadInt16();
                short bits = reader.ReadInt16();
                string data = Encoding.ASCII.GetString(reader.ReadBytes(4));
                int dataSize = reader.ReadInt32();
                Assert.Equal("RIFF", riff);
                Assert.Equal("WAVE", wave);
                Assert.Equal("fmt ", fmt);
                Assert.Equal(16, fmtSize);
                Assert.Equal(1, format);
                Assert.Equal(1, channels);
                Assert.Equal(22050, sampleRate);
                Assert.Equal(44100, byteRate);
                Assert.Equal(2, blockAlign);
                Assert.Equal(16, bits);
                Assert.Equal("data", data);
                Assert.True(dataSize > 0 && dataSize % 2 == 0);
                Assert.Equal(44L + dataSize, entry.Length);
                Assert.Equal(riffSize, entry.Length - 8);
            }

            Assert.Equal(122, entries.Count);
            foreach (WeaponDefinition w in WeaponCatalog.All) RequireAsset(entries, w.SpriteSheet);
        }

        /// <summary>
        /// Requires the asset using the specified entries
        /// </summary>
        /// <param name="entries">The entries</param>
        /// <param name="resource">The resource</param>
        /// <returns>The zip archive entry</returns>
        private static ZipArchiveEntry RequireAsset(Dictionary<string, ZipArchiveEntry> entries, string resource)
        {
            string normalized = resource.Replace('\\', '/');
            Assert.True(entries.ContainsKey(normalized), "Missing embedded asset: " + resource);
            Assert.True(entries[normalized].Length > 0);
            return entries[normalized];
        }

        /// <summary>
        /// Asserts the expected dimensions using the specified resource
        /// </summary>
        /// <param name="resource">The resource</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        private static void AssertExpectedDimensions(string resource, int width, int height)
        {
            if (resource.StartsWith("Textures/", StringComparison.Ordinal)) Assert.True(width == 128 && height == 128, resource);
            else if (resource.StartsWith("Floors/", StringComparison.Ordinal)) Assert.True(width == 64 && height == 64, resource);
            else if (resource.StartsWith("Weapons/", StringComparison.Ordinal)) Assert.True(width == 1120 && height == 160, resource);
            else if (resource == "Player/glory_arms.bmp") Assert.True(width == 1280 && height == 200, resource);
            else if (resource.StartsWith("Enemies/", StringComparison.Ordinal)) Assert.True(width == 512 && height == 768, resource);
            else if (resource.StartsWith("Bosses/", StringComparison.Ordinal)) Assert.True(width == 704 && height == 1024, resource);
            else if (resource == "Effects/white.bmp") Assert.True(width == 4 && height == 4, resource);
            else if (resource == "Effects/glow.bmp") Assert.True(width == 128 && height == 128, resource);
            else if (resource == "Effects/explosion.bmp") Assert.True(width == 512 && height == 64, resource);
            else if (resource == "Effects/plasma_bolt.bmp") Assert.True(width == 48 && height == 24, resource);
            else if (resource == "Effects/rocket.bmp") Assert.True(width == 40 && height == 24, resource);
            else if (resource == "Effects/fireball.bmp") Assert.True(width == 48 && height == 48, resource);
            else if (resource == "Effects/crosshair.bmp" || resource == "Effects/muzzle_flash.bmp") Assert.True(width == 64 && height == 64, resource);
            else if (resource == "UI/app.bmp") Assert.True(width == 64 && height == 64, resource);
            else if (resource == "UI/bg_title.bmp") Assert.True(width == 960 && height == 540, resource);
            else if (resource.StartsWith("UI/icon_", StringComparison.Ordinal)) Assert.True(width == 32 && height == 32, resource);
            else if (resource.StartsWith("UI/level_", StringComparison.Ordinal)) Assert.True(width == 160 && height == 90, resource);
            else if (resource.Contains("vignette")) Assert.True(width == 160 && height == 90, resource);
            else Assert.True(width == 48 || width == 32 || width == 40, resource + " " + width + "x" + height);
        }

        /// <summary>
        /// Tests that audio and effects should configure mixer catalog screen fx particles and lights
        /// </summary>
        [Fact]
        public void AudioAndEffects_ShouldConfigureMixerCatalogScreenFxParticlesAndLights()
        {
            GameSettings settings = new GameSettings();
            settings.SetMaster(0.5f);
            settings.SetMusic(0.4f);
            settings.SetSfx(0.25f);
            using AudioManager audio = new AudioManager(null, false);
            audio.ApplySettings(settings);
            Assert.Equal(0.5f, audio.Mixer.GetEffectiveVolume(AudioBus.Master), 3);
            Assert.Equal(0.2f, audio.Mixer.GetEffectiveVolume(AudioBus.Music), 3);
            Assert.Equal(0.5f * 0.25f * 0.5f, audio.Mixer.GetEffectiveVolume(AudioBus.Ambience), 3);
            Assert.Equal(0.125f, audio.Mixer.GetEffectiveVolume(AudioBus.Effects), 3);
            Assert.Equal(0.5f, audio.Mixer.GetEffectiveVolume(AudioBus.Voices), 3);
            settings.SetMaster(2f);
            settings.SetMusic(-1f);
            settings.SetSfx(float.NaN);
            Assert.Equal(1f, settings.MasterVolume, 3);
            Assert.Equal(0f, settings.MusicVolume, 3);
            Assert.Equal(0f, settings.SfxVolume, 3);
            settings.SetMouseSensitivity(99f);
            Assert.Equal(0.008f, settings.MouseSensitivity, 4);
            settings.SetMouseSensitivity(-5f);
            Assert.Equal(0.0004f, settings.MouseSensitivity, 4);
            settings.SetResolutionIndex(99);
            Assert.Equal(GameSettings.Resolutions.Length - 1, settings.ResolutionIndex);
            settings.SetResolutionIndex(-5);
            Assert.Equal(0, settings.ResolutionIndex);
            settings.SetDifficulty(Difficulty.UltraNightmare);
            Assert.Equal(Difficulty.UltraNightmare, settings.Difficulty);
            Assert.True(GameSettings.DifficultyHealthMultiplier(Difficulty.Hard) > 1f);
            Assert.True(GameSettings.DifficultyDamageMultiplier(Difficulty.Hard) > 1f);
            Assert.True(GameSettings.DifficultyHealthMultiplier(Difficulty.Easy) < 1f);
            audio.ApplySettings(null);
            audio.SetMusic("music_menu");
            Assert.Equal("music_menu", audio.CurrentMusic);
            audio.SetMusic("music_combat");
            Assert.Equal("music_combat", audio.CurrentMusic);
            audio.SetMusic(null);
            Assert.Equal("music_combat", audio.CurrentMusic);
            audio.SetAmbience("ambience");
            Assert.Equal("ambience", audio.CurrentAmbience);
            audio.SetAmbience(null);
            Assert.Equal("ambience", audio.CurrentAmbience);
            audio.PlaySfx("ui_click");
            audio.PlaySfx(null);
            audio.PlaySfx(string.Empty);
            audio.Update(0.1f);
            audio.Dispose();
            audio.Dispose();
            Assert.Equal(string.Empty, audio.CurrentMusic);
            Assert.Equal(string.Empty, audio.CurrentAmbience);
            audio.SetMusic("music_menu");
            audio.SetAmbience("ambience");
            Assert.Equal(string.Empty, audio.CurrentMusic);
            Assert.Equal(string.Empty, audio.CurrentAmbience);

            AudioLibrary lib = AudioCatalog.BuildLibrary();
            Assert.Equal(31, lib.Count);
            foreach (string id in AudioCatalog.MusicIds)
            {
                Assert.True(lib.TryGet(id, out AudioClip clip));
                Assert.Equal(AudioBus.Music, clip.Bus);
                Assert.True(clip.Loop);
                Assert.StartsWith("Audio/", clip.Resource);
                Assert.EndsWith(".wav", clip.Resource);
            }

            Assert.True(lib.TryGet("ambience", out AudioClip amb));
            Assert.Equal(AudioBus.Ambience, amb.Bus);
            Assert.True(amb.Loop);
            foreach (string id in AudioCatalog.EffectIds)
            {
                Assert.True(lib.TryGet(id, out AudioClip clip), id);
                Assert.Equal(AudioBus.Effects, clip.Bus);
                Assert.False(clip.Loop);
                Assert.True(clip.CooldownSeconds > 0f);
                Assert.True(clip.MaxInstances >= 1);
                Assert.True(clip.Priority > 0);
            }

            Assert.False(lib.TryGet("missing", out _));
            Assert.False(lib.TryGet(null, out _));

            ExplosionSystem fx = new ExplosionSystem();
            Assert.Equal(0, fx.ParticleCount);
            Assert.NotNull(fx.Particles);
            fx.MuzzleFlash(new Vec2(5f, 5f), 1.4f, false);
            fx.Explosion(new Vec2(6f, 5f), 1f, 2.8f, new Color32(255, 130, 50));
            fx.SpawnPortal(new Vec2(5f, 6f), 1.6f);
            fx.ImpactSpark(new Vec2(5.5f, 5.5f), 1.2f, new Color32(180, 220, 255));
            fx.BloodSplash(new Vec2(5.4f, 5.5f), 1.1f, new Color32(180, 24, 28));
            fx.FlameCone(new Vec2(5f, 5f), Vec2.UnitX, 4.3f);
            fx.ArmorSpark(new Vec2(5f, 5f), 1f);
            fx.GlorySlash(new Vec2(5f, 5f), 1f, 1);
            fx.GloryImpact(new Vec2(5f, 5f), 1f, 1);
            fx.ChainsawSpray(new Vec2(5f, 5f), 1f);
            fx.MeleeImpact(new Vec2(5f, 5f), new Vec2(6f, 5f));
            fx.StaggerBurst(new Vec2(5f, 5f), 1f);
            fx.DamageNumber(new Vec2(5f, 5f), 2f, 123, true, false);
            Assert.True(fx.ParticleCount > 100);
            Assert.True(fx.ActiveWorldEffects > 8);
            Assert.True(fx.Lighting.ActiveCount > 0);
            Assert.True(fx.Screen.MuzzleFlash > 0f || fx.Screen.DamageFlash > 0f || fx.Screen.GloryFlash > 0f);
            Assert.Equal(1, fx.FloatingNumbers.Count(n => n.Active));
            fx.DamageNumber(new Vec2(5f, 5f), 2f, 44, false, true);
            Assert.Equal(2, fx.FloatingNumbers.Count(n => n.Active));
            fx.Update(0.08f);
            Assert.True(fx.Screen.HitMarker >= 0f);
            for (int i = 0; i < 6; i++) fx.Update(0.3f);
            Assert.True(fx.ActiveWorldEffects < fx.WorldEffects.Count);
            for (int i = 0; i < 60; i++) fx.Update(0.2f);
            Assert.Equal(0, fx.ActiveWorldEffects);
            Assert.Equal(0, fx.ParticleCount);
            Assert.Equal(0, fx.Lighting.ActiveCount);
            Assert.True(fx.Lighting.DynamicLights.Count(d => d.Active) == 0);
            fx.Screen.TriggerDamageFlash(2f);
            fx.Screen.TriggerPickupFlash(2f);
            fx.Screen.TriggerHitMarker(true);
            fx.Screen.TriggerGloryFlash();
            fx.Update(0.1f);
            Assert.True(fx.Screen.DamageFlash > 0f && fx.Screen.PickupFlash > 0f && fx.Screen.HitMarker > 0f && fx.Screen.GloryFlash > 0f);
            fx.Update(2f);
            Assert.Equal(0f, fx.Screen.DamageFlash, 3);
            Assert.Equal(0f, fx.Screen.PickupFlash, 3);
            Assert.Equal(0f, fx.Screen.HitMarker, 3);
            Assert.Equal(0f, fx.Screen.GloryFlash, 3);
            fx.LevelEmbers(0.016f, true);
            Assert.True(fx.ParticleCount > 0);
            for (int i = 0; i < 400; i++)
            {
                fx.FlameCone(new Vec2(1f, 1f), Vec2.UnitX, 4.3f);
                fx.BloodSplash(Vec2.Zero, 1f, new Color32(180, 20, 20));
                fx.Explosion(Vec2.Zero, 1f, 3f, new Color32(255, 140, 60));
            }

            Assert.True(fx.ParticleCount <= GameConfig.MaxParticleCapacity);
            Assert.True(fx.ActiveWorldEffects <= GameConfig.MaxWorldEffects);
            Assert.True(fx.Particles.Count > 0);
            fx.Clear();
            Assert.Equal(0, fx.ParticleCount);
            fx.Update(-1f);
            fx.Update(0f);
            fx.Screen.Reset();
            fx.Lighting.Reset();
        }

        /// <summary>
        /// Tests that ui layout should expose valid hitboxes for hud menus settings controls levels and results
        /// </summary>
        [Fact]
        public void UiLayout_ShouldExposeValidHitboxesForHudMenusSettingsControlsLevelsAndResults()
        {
            InfernalRect rect = new InfernalRect(10f, 20f, 100f, 50f);
            Assert.Equal(110f, rect.Right);
            Assert.Equal(70f, rect.Bottom);
            Assert.Equal(60f, rect.CenterX);
            Assert.Equal(45f, rect.CenterY);
            Assert.True(rect.Contains(10f, 20f));
            Assert.True(rect.Contains(110f, 70f));
            Assert.False(rect.Contains(9f, 20f));
            foreach (InfernalRect panel in new[]
                     {
                         InfernalUiLayout.HealthPanel, InfernalUiLayout.WeaponPanel, InfernalUiLayout.EquipmentPanel,
                         InfernalUiLayout.ObjectivePanel, InfernalUiLayout.CombatStatsPanel, InfernalUiLayout.BossBar,
                         InfernalUiLayout.MainMenuPanel, InfernalUiLayout.SettingsPanel, InfernalUiLayout.ControlsPanel,
                         InfernalUiLayout.PausePanel, InfernalUiLayout.ResultsPanel, InfernalUiLayout.LevelSelectPanel
                     })
            {
                Assert.True(panel.Width > 0f && panel.Height > 0f);
                Assert.True(panel.X >= 0f && panel.Y >= 0f);
                Assert.True(panel.Right <= GameConfig.DesignWidth);
                Assert.True(panel.Bottom <= GameConfig.DesignHeight);
            }

            Assert.True(InfernalUiLayout.MainMenuPanel.Contains(950f, 300f));
            Assert.True(InfernalUiLayout.SettingsPanel.Contains(InfernalUiLayout.SettingsBackButton.CenterX, InfernalUiLayout.SettingsBackButton.CenterY));
            Assert.True(InfernalUiLayout.ControlsPanel.Contains(InfernalUiLayout.ControlsBackButton.CenterX, InfernalUiLayout.ControlsBackButton.CenterY));
            Assert.True(InfernalUiLayout.ResultsPanel.Contains(InfernalUiLayout.ResultsRow(2).CenterX, InfernalUiLayout.ResultsRow(2).CenterY));
            for (int i = 0; i < GameConfig.LevelCount; i++)
            {
                InfernalRect card = InfernalUiLayout.LevelCard(i);
                Assert.True(InfernalUiLayout.LevelSelectPanel.Contains(card.X, card.Y));
                Assert.True(InfernalUiLayout.LevelSelectPanel.Contains(card.Right, card.Bottom));
                Assert.Equal(i, InfernalUiLayout.HitTestLevelCard(card.CenterX, card.CenterY));
                if (i % 4 < 3) Assert.True(card.Right < InfernalUiLayout.LevelCard(i + 1).X);
            }

            Assert.Equal(-1, InfernalUiLayout.HitTestLevelCard(-1f, -1f));
            for (int i = 0; i < GameSettings.OptionRowCount; i++)
            {
                InfernalRect row = InfernalUiLayout.SettingsRow(i);
                Assert.True(InfernalUiLayout.SettingsPanel.Contains(row.X, row.Y));
                Assert.True(InfernalUiLayout.SettingsPanel.Contains(row.Right, row.Bottom));
                Assert.Equal(i, InfernalUiLayout.HitTestSettingsRow(row.CenterX, row.CenterY));
                if (i < 8)
                {
                    Assert.True(row.Contains(InfernalUiLayout.SettingsMinusButton(i).CenterX, InfernalUiLayout.SettingsMinusButton(i).CenterY));
                    Assert.True(row.Contains(InfernalUiLayout.SettingsPlusButton(i).CenterX, InfernalUiLayout.SettingsPlusButton(i).CenterY));
                }
            }

            Assert.Equal(-1, InfernalUiLayout.HitTestSettingsRow(1f, 1f));
            int controls = Enum.GetValues(typeof(PlayerAction)).Length;
            for (int i = 0; i < controls; i++)
            {
                InfernalRect row = InfernalUiLayout.ControlsRow(i);
                Assert.True(InfernalUiLayout.ControlsPanel.Contains(row.X, row.Y));
                Assert.True(InfernalUiLayout.ControlsPanel.Contains(row.Right, row.Bottom));
                Assert.Equal(i, InfernalUiLayout.HitTestControlsRow(row.CenterX, row.CenterY));
            }

            Assert.Equal(-1, InfernalUiLayout.HitTestControlsRow(1f, 1f));
            for (int i = 0; i < InfernalUiLayout.ResultsMenuItemCount; i++)
            {
                InfernalRect row = InfernalUiLayout.ResultsRow(i);
                Assert.True(InfernalUiLayout.ResultsPanel.Contains(row.X, row.Y));
                Assert.Equal(i, InfernalUiLayout.HitTestResultsRow(row.CenterX, row.CenterY));
            }

            Assert.Equal(-1, InfernalUiLayout.HitTestResultsRow(1f, 1f));
            Assert.Equal(5, InfernalUiLayout.MainMenuItemCount);
            Assert.Equal(5, InfernalUiLayout.PauseMenuItemCount);
            Assert.Equal(3, InfernalUiLayout.ResultsMenuItemCount);

            // Item rectangles stay within their panels.
            for (int i = 0; i < 5; i++)
            {
                float y = InfernalUiLayout.MainMenuTopY + InfernalUiLayout.MainMenuTitleHeight +
                          i * (InfernalUiLayout.MainMenuItemHeight + InfernalUiLayout.MainMenuSpacing);
                InfernalRect item = new InfernalRect(InfernalUiLayout.MainMenuCenterX - InfernalUiLayout.MainMenuWidth * 0.5f, y,
                    InfernalUiLayout.MainMenuWidth, InfernalUiLayout.MainMenuItemHeight);
                Assert.True(InfernalUiLayout.MainMenuPanel.Contains(item.X, item.Y));
                Assert.True(InfernalUiLayout.MainMenuPanel.Contains(item.Right, item.Bottom));
                float py = InfernalUiLayout.PauseMenuTopY + InfernalUiLayout.PauseMenuTitleHeight +
                           i * (InfernalUiLayout.PauseMenuItemHeight + InfernalUiLayout.PauseMenuSpacing);
                InfernalRect pauseItem = new InfernalRect(InfernalUiLayout.PauseMenuCenterX - InfernalUiLayout.PauseMenuWidth * 0.5f, py,
                    InfernalUiLayout.PauseMenuWidth, InfernalUiLayout.PauseMenuItemHeight);
                Assert.True(InfernalUiLayout.PausePanel.Contains(pauseItem.X, pauseItem.Y));
                Assert.True(InfernalUiLayout.PausePanel.Contains(pauseItem.Right, pauseItem.Bottom));
            }
        }

        /// <summary>
        /// Tests that world renderer should draw projected floor ceiling walls billboards glows and occlusion
        /// </summary>
        [Fact]
        public void WorldRenderer_ShouldDrawProjectedFloorCeilingWallsBillboardsGlowsAndOcclusion()
        {
            InfernalDirector director = new InfernalDirector();
            director.Game.SaveDirectory = InfernalTestSupport.TempDirectory();
            director.Game.NewGame(Difficulty.Normal);
            InfernalGame game = director.Game;
            game.DebugGodMode = true;
            game.UnlockAllWeaponsAndMods();
            InfernalTestSupport.Teleport(game, 3.0f, 16.5f, 0f);

            // Occlusion clipping: a billboard behind a wall column produces no image command.
            BillboardRenderer bb = new BillboardRenderer();
            List<BillboardItem> items = new List<BillboardItem>
            {
                new BillboardItem
                {
                    Depth = 5f, SortKey = 1, Resource = "Effects/glow.bmp", SourceX = 0f, SourceY = 0f, SourceWidth = 128f,
                    SourceHeight = 128f, ScreenX = 100f, Top = 100f, Width = 120f, Height = 160f,
                    Tint = new Color(255, 255, 255, 255), Alpha = 1f
                },
                new BillboardItem
                {
                    Depth = 2f, SortKey = 2, Resource = "Effects/glow.bmp", SourceX = 0f, SourceY = 0f, SourceWidth = 128f,
                    SourceHeight = 128f, ScreenX = 300f, Top = 80f, Width = 90f, Height = 130f,
                    Tint = new Color(255, 60, 40, 255), Alpha = 0.8f
                }
            };
            DepthSorter.SortFarToNear(items);
            Assert.Equal(5f, items[0].Depth);
            float[] depth = new float[GameConfig.RayColumnCount];
            for (int i = 0; i < depth.Length; i++) depth[i] = 1.0f;
            UiBatch occluded = new UiBatch();
            bb.Render(occluded, items, depth, director.ResolveImageForTest);
            Assert.Equal(0, occluded.Count);
            for (int i = 0; i < depth.Length; i++) depth[i] = 100f;
            UiBatch visible = new UiBatch();
            bb.Render(visible, items, depth, director.ResolveImageForTest);
            Assert.True(visible.Count >= 2);
            // Partial occlusion: only columns where the wall is farther than the sprite are drawn.
            for (int i = 0; i < depth.Length; i++) depth[i] = i < 80 ? 0.5f : 100f;
            UiBatch partial = new UiBatch();
            bb.Render(partial, items, depth, director.ResolveImageForTest);
            Assert.True(partial.Count >= 1);
            Assert.True(partial.Images[0].X >= 160f, "Occluded left part of sprite should be clipped");

            // Material textures and lighting exist for every material enum.
            foreach (WallMaterial w in Enum.GetValues(typeof(WallMaterial)))
            {
                if (w == WallMaterial.None) continue;
                Assert.True(director.HasImageForTest(MaterialDatabase.WallTexture(w)));
            }

            foreach (FloorMaterial f in Enum.GetValues(typeof(FloorMaterial)))
            {
                Assert.True(director.HasImageForTest(MaterialDatabase.FloorTexture(f)));
            }

            foreach (CeilingMaterial c in Enum.GetValues(typeof(CeilingMaterial)))
            {
                Assert.True(director.HasImageForTest(MaterialDatabase.CeilingTexture(c)));
            }

            LightingRenderer lighting = new LightingRenderer();
            LightingSample ambient = lighting.Sample(LevelManager.GetDefinition(0), game.Map, game.Effects, game.Time, new Vec2(3.2f, 16.5f), 1.2f);
            LightSource light = game.Map.AddLight(3.2f, 16.5f, 1.2f, 4f, 1f, 0.8f, 0.6f, 1.2f, false);
            LightingSample lit = lighting.Sample(LevelManager.GetDefinition(0), game.Map, game.Effects, game.Time, new Vec2(3.2f, 16.5f), 1.2f);
            Assert.True(lit.R > ambient.R && lit.G > ambient.G);
            LightingSample far = lighting.Sample(LevelManager.GetDefinition(0), game.Map, game.Effects, game.Time, new Vec2(3.2f + 5f, 16.5f), 1.2f);
            Assert.True(far.R < lit.R);
            light.Flicker = true;
            light.Intensity = 0.3f;
            float minR = float.MaxValue, maxR = float.MinValue;
            for (int i = 0; i < 24; i++)
            {
                LightingSample sample = lighting.Sample(LevelManager.GetDefinition(0), game.Map, game.Effects, i * 0.07f, new Vec2(3.2f, 16.5f), 1.2f);
                minR = Math.Min(minR, sample.R);
                maxR = Math.Max(maxR, sample.R);
            }

            Assert.True(maxR - minR > 0.0002f, "Flickering light intensity should vary over time: " + minR + " - " + maxR);
            Assert.True(LightingRenderer.FogFactor(0f) > LightingRenderer.FogFactor(10f));
            Assert.True(LightingRenderer.FogFactor(10f) > LightingRenderer.FogFactor(30f));
            Assert.Equal(GameConfig.FogMinFactor, LightingRenderer.FogFactor(100f), 3);
            Color tint = LightingRenderer.ToTint(lit, 2f, 0.8f);
            Assert.InRange(tint.R, 0, 255);
            Assert.Equal(255, tint.A);
            Color shaded = LightingRenderer.ShadeSample(new Color32(200, 120, 60), lit, 2f);
            Assert.True(shaded.R > shaded.B);

            // Full world render builds floor/ceiling bands, wall columns, billboards and glows.
            UiBatch batch = new UiBatch();
            WorldRenderer renderer = new WorldRenderer();
            renderer.Render(batch, game, director.ResolveImageForTest);
            Assert.Equal(GameConfig.RayColumnCount, renderer.WallDepth.Length);
            Assert.True(renderer.LastOccludedColumnCount > 100, "Room walls should be visible from the start room");
            Assert.Equal(180, renderer.LastFloorBandCount);
            Assert.True(renderer.LastBillboardCount > 5);
            Assert.True(batch.Count > 3000);
            Assert.True(batch.Texts.Count == 0 || batch.Count > batch.Texts.Count);
            Assert.Equal(0, director.WorldRenderer.LastBillboardCount);

            // World render with enemies, projectiles, explosions, pickups, portal and boss bar.
            Enemy enemy = InfernalTestSupport.SpawnEnemyAt(game, EnemyKind.HellWalker, 4.4f, 16.5f, (float)Math.PI);
            enemy.Health = enemy.MaxHealth * 0.5f;
            enemy.BeginStagger(4f);
            game.Enemies.Spawn(EnemyKind.Imp, new Vec2(4.2f, 17.4f), (float)Math.PI, 0f);
            game.Bosses.SpawnBoss(game, BossKind.IronDevourer, new Vec2(14f, 16.5f), 0f);
            game.Projectiles.Spawn(ProjectileKind.Plasma, ProjectileOwner.Player, new Vec2(4f, 16f), 1.2f, Vec2.UnitX, 12f, 10f, 10f, DamageType.Plasma);
            game.Projectiles.Spawn(ProjectileKind.EnemyFire, ProjectileOwner.Enemy, new Vec2(4f, 17f), 1.2f, -Vec2.UnitX, 6f, 10f, 10f, DamageType.Fire);
            game.Effects.Explosion(new Vec2(4.5f, 16.5f), 1f, 2.5f, new Color32(255, 130, 50));
            game.Effects.FlameCone(game.Player.Position, playerForward(game), 4.3f);
            game.Effects.DamageNumber(new Vec2(4.4f, 16.5f), 1.8f, 999, true, false);
            game.Map.AddPickup(PickupKind.Fuel, 4.0f, 16.0f, 30f);
            game.Level.ExitPortal.Active = true;
            renderer.Render(batch = new UiBatch(), game, director.ResolveImageForTest);
            Assert.True(renderer.LastBillboardCount > 12);
            Assert.True(batch.Count > 3000);
        }

        /// <summary>
        /// Players the forward using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <returns>The vec</returns>
        private static Vec2 playerForward(InfernalGame game) => game.Player.Forward;

        /// <summary>
        /// Tests that director should render every screen hud weapon state enemy orientation and overlay
        /// </summary>
        [Fact]
        public void Director_ShouldRenderEveryScreenHudWeaponStateEnemyOrientationAndOverlay()
        {
            InfernalDirector director = new InfernalDirector();
            string directory = InfernalTestSupport.TempDirectory();
            InfernalGame game = director.Game;
            game.SaveDirectory = directory;
            Assert.Same(game, director.Game);
            Assert.True(director.SmoothedFps > 0f);
            foreach (string resource in AllImageResources())
            {
                Assert.True(director.HasImageForTest(resource), "Missing image " + resource);
            }

            Assert.False(director.HasImageForTest("missing/nope.bmp"));
            Assert.False(director.HasImageForTest(null));
            Assert.False(director.HasImageForTest(string.Empty));

            // Main menu, hover, options, controls, load screen.
            Assert.True(Render(director) > 40);
            director.MoveMouseForTest(950f, 260f);
            Assert.True(Render(director) > 40);
            game.OpenOptions(GameScreen.MainMenu);
            Assert.True(Render(director) > 40);
            game.SelectOptionsRow(4);
            Assert.True(Render(director) > 40);
            game.SelectOptionsRow(8);
            game.ActivateOptionsRow();
            Assert.Equal(GameScreen.Controls, game.Screen);
            Assert.True(Render(director) > 40);
            game.BeginRebindSelected();
            Assert.True(Render(director) > 40);
            game.CancelRebind();
            game.CloseControls();
            game.CloseOptions();
            game.OpenLevelSelect();
            Assert.True(Render(director) > 40);
            game.Progress.CompleteLevel(0, 100f, 12000f);
            game.SelectLevelCard(0);
            Assert.True(Render(director) > 40);
            game.SelectLevelCard(1);
            Assert.True(Render(director) > 40);
            game.ReturnToMainMenu();

            // New game -> playing; render base HUD and inspect all weapons, frames and special tools.
            game.NewGame(Difficulty.Normal);
            game.UnlockAllWeaponsAndMods();
            game.DebugGodMode = true;
            InfernalTestSupport.Teleport(game, 10.5f, 16.5f, 0f);
            InfernalTestSupport.CompleteArenasBefore(game, 2);
            UiBatch playingBatch;
            Assert.True(Render(director, out playingBatch) > 1000);
            Assert.True(director.WorldRenderer.LastOccludedColumnCount > 0);
            Assert.True(playingBatch.Texts.Count > 10);
            Assert.True(playingBatch.Images.Count > 300);
            Assert.True(playingBatch.Images.Count > playingBatch.Rects.Count);

            foreach (WeaponId id in Enum.GetValues(typeof(WeaponId)))
            {
                game.UnlockAllWeaponsAndMods();
                Assert.True(game.Weapons.SwitchTo(game.Resources, id, true));
                foreach (WeaponAnimState state in Enum.GetValues(typeof(WeaponAnimState)))
                {
                    game.Weapons.BeginFireAnimation(state, 0.4f);
                    game.Weapons.CurrentRuntime.StateTime = 0.15f;
                    Assert.True(Render(director) > 1000, id + " " + state);
                }

                game.Weapons.CurrentRuntime.State = WeaponAnimState.Idle;
            }

            // Chainsaw equip/active, flamethrower, glory kill arms overlay.
            Enemy victim = InfernalTestSupport.SpawnEnemyAt(game, EnemyKind.HellWalker, 11.8f, 16.5f, (float)Math.PI);
            game.Resources.SetFuel(10f);
            Assert.True(game.Chainsaw.TryActivate(game));
            Assert.True(Render(director) > 1000);
            InfernalTestSupport.Step(game, 0.8f);
            Enemy near = InfernalTestSupport.SpawnEnemyAt(game, EnemyKind.Imp, 11.7f, 16.8f, (float)Math.PI);
            near.MaxHealth = 100f;
            near.Health = 100f;
            near.State = EnemyAIState.Chase;
            game.DamageSystem.DamageEnemy(game, near, new DamageInfo
            {
                Amount = 75f, Type = DamageType.Bullet, Origin = game.Player.Position, FromPlayer = true
            });
            game.Glory.UpdatePrompt(game);
            if (game.TryInteract())
            {
                Assert.True(Render(director) > 1000);
                InfernalTestSupport.Step(game, 0.3f);
                Assert.True(Render(director) > 1000);
                InfernalTestSupport.Step(game, 0.4f);
            }

            game.OnKeyPressed(game.Settings.GetKey(PlayerAction.Flamethrower));
            InfernalTestSupport.Step(game, 0.2f);
            Assert.True(Render(director) > 1000);
            game.OnKeyReleased(game.Settings.GetKey(PlayerAction.Flamethrower));

            // Enemy orientations and states render with all sheet cells and overlays.
            game.Enemies.Reset();
            game.Projectiles.Reset();
            game.Bosses.Reset();
            int index = 0;
            foreach (EnemyOrientation orientation in Enum.GetValues(typeof(EnemyOrientation)))
            {
                Enemy e = InfernalTestSupport.SpawnEnemyAt(game, (EnemyKind)(index % 8), 12.2f + (index % 3) * 0.7f, 14.8f + index * 0.42f, 0f);
                e.Orientation = orientation;
                e.Health = e.MaxHealth * 0.6f;
                e.State = index % 4 == 0 ? EnemyAIState.Staggered : index % 4 == 1 ? EnemyAIState.Chase : index % 4 == 2 ? EnemyAIState.Dying : EnemyAIState.Idle;
                if (e.State == EnemyAIState.Staggered) e.StaggerTimer = 3f;
                if (index % 3 == 0) e.BurnTimer = 2f;
                if (index % 2 == 0) e.HitFlash = 0.6f;
                index++;
            }

            Assert.True(Render(director) > 1000);
            game.Bosses.SpawnBoss(game, BossKind.VoidSovereign, new Vec2(15.2f, 16.5f), 0f);
            game.Projectiles.Spawn(ProjectileKind.AbyssalCannon, ProjectileOwner.Player, new Vec2(13f, 16.5f), 1.2f, Vec2.UnitX, 10f, 100f, 20f, DamageType.Explosive);
            game.Projectiles.Spawn(ProjectileKind.EnemyFire, ProjectileOwner.Enemy, new Vec2(14f, 15.8f), 1.2f, -Vec2.UnitX, 6f, 10f, 20f, DamageType.Fire);
            game.Effects.Explosion(new Vec2(13.6f, 16.2f), 1f, 3f, new Color32(255, 120, 50));
            game.Effects.GloryImpact(new Vec2(13f, 16f), 1f, 2);
            game.ShowNotification("RENDER CHECK", NotificationSeverity.Positive, 3f);
            game.ShowNotification("WARNING", NotificationSeverity.Warning, 3f);
            Assert.True(Render(director) > 1000);
            game.ShowNotification("DANGER", NotificationSeverity.Danger, 3f);

            // Paused, debug overlay and options/pause screens.
            game.Pause();
            Assert.True(Render(director) > 500);
            game.OpenOptions(GameScreen.Paused);
            Assert.True(Render(director) > 500);
            game.CloseOptions();
            game.Resume();
            game.SetDebug(true);
            Assert.True(Render(director) > 1000);
            game.SetDebug(false);
            game.Player.Pitch = 0.25f;
            Assert.True(Render(director) > 1000);
            game.Player.Pitch = -0.25f;
            Assert.True(Render(director) > 1000);
            game.Player.Pitch = 0f;

            // Results (victory) and death fade.
            game.Level.ExitPortal.Active = true;
            game.CompleteLevel();
            Assert.Equal(GameScreen.Results, game.Screen);
            Assert.True(Render(director) > 40);
            game.ActivateResultsItem(2);
            Assert.Equal(GameScreen.MainMenu, game.Screen);

            // Defeat rendering on a separate director.
            InfernalDirector deathDirector = new InfernalDirector();
            deathDirector.Game.SaveDirectory = InfernalTestSupport.TempDirectory();
            deathDirector.Game.NewGame(Difficulty.Normal);
            deathDirector.Game.DebugGodMode = false;
            deathDirector.Game.Resources.SetHealth(1f);
            deathDirector.Game.Resources.SetArmor(0f);
            deathDirector.Game.DamageSystem.DamagePlayer(deathDirector.Game, 99f, DamageType.Melee, Vec2.Zero);
            Assert.True(Render(deathDirector) > 500);
            InfernalTestSupport.Step(deathDirector.Game, GameConfig.ResultsDelay + 0.2f);
            Assert.Equal(GameScreen.Results, deathDirector.Game.Screen);
            Assert.False(deathDirector.Game.LastVictory);
            Assert.True(Render(deathDirector) > 40);
        }

        /// <summary>
        /// Tests that director should route clicks and keys across menus options controls pause and gameplay
        /// </summary>
        [Fact]
        public void Director_ShouldRouteClicksAndKeysAcrossMenusOptionsControlsPauseAndGameplay()
        {
            InfernalDirector director = new InfernalDirector();
            InfernalGame game = director.Game;
            game.SaveDirectory = InfernalTestSupport.TempDirectory();

            // Main menu mouse routing: SETTINGS opens options, plus/minus adjust volume, back returns.
            float settingsCenterX = InfernalUiLayout.MainMenuCenterX;
            float settingsY = InfernalUiLayout.MainMenuTopY + InfernalUiLayout.MainMenuTitleHeight +
                              3 * (InfernalUiLayout.MainMenuItemHeight + InfernalUiLayout.MainMenuSpacing) + InfernalUiLayout.MainMenuItemHeight * 0.5f;
            director.ClickForTest(settingsCenterX, settingsY);
            Assert.Equal(GameScreen.Options, game.Screen);
            float master = game.Settings.MasterVolume;
            director.ClickForTest(Center(InfernalUiLayout.SettingsPlusButton(0)).X, Center(InfernalUiLayout.SettingsPlusButton(0)).Y);
            Assert.True(game.Settings.MasterVolume > master);
            director.ClickForTest(Center(InfernalUiLayout.SettingsMinusButton(0)).X, Center(InfernalUiLayout.SettingsMinusButton(0)).Y);
            Assert.Equal(master, game.Settings.MasterVolume, 3);
            director.ClickForTest(Center(InfernalUiLayout.SettingsRow(8)).X, Center(InfernalUiLayout.SettingsRow(8)).Y);
            Assert.Equal(GameScreen.Controls, game.Screen);
            director.ClickForTest(Center(InfernalUiLayout.ControlsRow(2)).X, Center(InfernalUiLayout.ControlsRow(2)).Y);
            Assert.Equal(2, game.ControlsRowIndex);
            director.ClickForTest(Center(InfernalUiLayout.ControlsBackButton).X, Center(InfernalUiLayout.ControlsBackButton).Y);
            Assert.Equal(GameScreen.Options, game.Screen);
            director.ClickForTest(Center(InfernalUiLayout.SettingsBackButton).X, Center(InfernalUiLayout.SettingsBackButton).Y);
            Assert.Equal(GameScreen.MainMenu, game.Screen);

            // Level select mouse selection and locked card rejection.
            float levelY = InfernalUiLayout.MainMenuTopY + InfernalUiLayout.MainMenuTitleHeight +
                           2 * (InfernalUiLayout.MainMenuItemHeight + InfernalUiLayout.MainMenuSpacing) + InfernalUiLayout.MainMenuItemHeight * 0.5f;
            director.ClickForTest(settingsCenterX, levelY);
            Assert.Equal(GameScreen.LevelSelect, game.Screen);
            InfernalRect lockedCard = InfernalUiLayout.LevelCard(3);
            director.ClickForTest(lockedCard.CenterX, lockedCard.CenterY);
            Assert.Equal(3, game.LevelCardIndex);
            director.ClickForTest(lockedCard.CenterX, lockedCard.CenterY);
            Assert.Equal(GameScreen.LevelSelect, game.Screen);
            Assert.Contains(game.Notifications, n => n.Text.Contains("LOCKED"));
            InfernalRect firstCard = InfernalUiLayout.LevelCard(0);
            director.ClickForTest(firstCard.CenterX, firstCard.CenterY);
            director.ClickForTest(firstCard.CenterX, firstCard.CenterY);
            Assert.Equal(GameScreen.Playing, game.Screen);
            Assert.Equal(0, game.CurrentLevelIndex);

            // New game click on main menu.
            director.PressKeyForTest(ConsoleKey.Escape);
            Assert.Equal(GameScreen.Paused, game.Screen);
            director.PressKeyForTest(ConsoleKey.Escape);
            Assert.Equal(GameScreen.Playing, game.Screen);
            game.ReturnToMainMenu();
            float newGameY = InfernalUiLayout.MainMenuTopY + InfernalUiLayout.MainMenuTitleHeight + InfernalUiLayout.MainMenuItemHeight * 0.5f;
            director.ClickForTest(settingsCenterX, newGameY);
            Assert.Equal(GameScreen.Playing, game.Screen);

            // Gameplay keys: movement, jump, debug, save, weapon slots, pause menu.
            game.DebugGodMode = true;
            game.UnlockAllWeaponsAndMods();
            game.ClearHeldKeys();
            InfernalTestSupport.Teleport(game, 10.5f, 16.5f, 0f);
            game.Level.Arenas[0].Completed = true;
            game.Level.Arenas[1].Completed = true;
            game.CombatDirector.SyncCompletedArenas();
            float startX = game.Player.Position.X;
            director.PressKeyForTest(game.Settings.GetKey(PlayerAction.MoveForward));
            InfernalTestSupport.StepDirector(director, 0.4f);
            director.ReleaseKeyForTest(game.Settings.GetKey(PlayerAction.MoveForward));
            Assert.True(game.Player.Position.X > startX + 0.5f);
            director.PressKeyForTest(ConsoleKey.F3);
            Assert.True(game.DebugEnabled);
            director.PressKeyForTest(ConsoleKey.F3);
            Assert.False(game.DebugEnabled);
            director.PressKeyForTest(ConsoleKey.F5);
            Assert.Contains(game.Notifications, n => n.Text.Contains("CHECKPOINT SAVED"));
            director.PressKeyForTest(ConsoleKey.D4);
            InfernalTestSupport.StepDirector(director, 0.3f);
            director.ReleaseKeyForTest(ConsoleKey.D4);
            Assert.Equal(WeaponId.RocketLauncher, game.Weapons.Current);
            director.PressKeyForTest(game.Settings.GetKey(PlayerAction.Reload));
            director.ReleaseKeyForTest(game.Settings.GetKey(PlayerAction.Reload));
            director.PressKeyForTest(ConsoleKey.F11);
            director.PressKeyForTest(ConsoleKey.Spacebar);
            director.ReleaseKeyForTest(ConsoleKey.Spacebar);
            InfernalTestSupport.StepDirector(director, 0.1f);
            Assert.True(game.Player.Z >= 0f);

            // Pause menu mouse save, settings, resume and main menu.
            director.PressKeyForTest(ConsoleKey.Escape);
            Assert.Equal(GameScreen.Paused, game.Screen);
            director.PressKeyForTest(ConsoleKey.Escape);
            Assert.Equal(GameScreen.Playing, game.Screen);
            game.Pause();
            director.ClickForTest(Center(InfernalUiLayout.SettingsBackButton).X, Center(InfernalUiLayout.SettingsBackButton).Y);
            Assert.Equal(GameScreen.Paused, game.Screen);
            float saveY = InfernalUiLayout.PauseMenuTopY + InfernalUiLayout.PauseMenuTitleHeight +
                          1 * (InfernalUiLayout.PauseMenuItemHeight + InfernalUiLayout.PauseMenuSpacing) + InfernalUiLayout.PauseMenuItemHeight * 0.5f;
            director.ClickForTest(InfernalUiLayout.PauseMenuCenterX, saveY);
            Assert.Equal(GameScreen.Paused, game.Screen);
            Assert.Contains(game.Notifications, n => n.Text.Contains("CHECKPOINT SAVED"));
            float settingsPauseY = InfernalUiLayout.PauseMenuTopY + InfernalUiLayout.PauseMenuTitleHeight +
                                   2 * (InfernalUiLayout.PauseMenuItemHeight + InfernalUiLayout.PauseMenuSpacing) + InfernalUiLayout.PauseMenuItemHeight * 0.5f;
            director.ClickForTest(InfernalUiLayout.PauseMenuCenterX, settingsPauseY);
            Assert.Equal(GameScreen.Options, game.Screen);
            Assert.Equal(GameScreen.Paused, game.OptionsReturnScreen);
            director.ClickForTest(Center(InfernalUiLayout.SettingsBackButton).X, Center(InfernalUiLayout.SettingsBackButton).Y);
            Assert.Equal(GameScreen.Paused, game.Screen);
            float resumeY = InfernalUiLayout.PauseMenuTopY + InfernalUiLayout.PauseMenuTitleHeight + InfernalUiLayout.PauseMenuItemHeight * 0.5f;
            director.ClickForTest(InfernalUiLayout.PauseMenuCenterX, resumeY);
            Assert.Equal(GameScreen.Playing, game.Screen);
            game.Pause();
            float mainY = InfernalUiLayout.PauseMenuTopY + InfernalUiLayout.PauseMenuTitleHeight +
                          4 * (InfernalUiLayout.PauseMenuItemHeight + InfernalUiLayout.PauseMenuSpacing) + InfernalUiLayout.PauseMenuItemHeight * 0.5f;
            director.ClickForTest(InfernalUiLayout.PauseMenuCenterX, mainY);
            Assert.Equal(GameScreen.MainMenu, game.Screen);

            // Continue via main menu mouse click.
            float continueY = InfernalUiLayout.MainMenuTopY + InfernalUiLayout.MainMenuTitleHeight +
                              (InfernalUiLayout.MainMenuItemHeight + InfernalUiLayout.MainMenuSpacing) + InfernalUiLayout.MainMenuItemHeight * 0.5f;
            director.ClickForTest(settingsCenterX, continueY);
            Assert.Equal(GameScreen.Playing, game.Screen);

            // Results menu click: retry on defeat / next on victory.
            game.CompleteLevel();
            Assert.Equal(GameScreen.Results, game.Screen);
            director.ClickForTest(Center(InfernalUiLayout.ResultsRow(2)).X, Center(InfernalUiLayout.ResultsRow(2)).Y);
            Assert.Equal(GameScreen.MainMenu, game.Screen);
            director.UpdateForTest(1f / 60f);
            Assert.True(director.SmoothedFps > 0f);
            Assert.False(game.ExitRequested);
            director.PressKeyForTest(ConsoleKey.Escape);
            Assert.True(game.ExitRequested);
        }
    }
}
