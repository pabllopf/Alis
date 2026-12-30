// --------------------------------------------------------------------------
//  File: PresentationTests.cs
//  Alis: METROPOLIS - CITY ARCHITECT - UI layout, rendering, input, audio, effects, debug and asset tests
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
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Sample.CityBuilder.Test
{
    /// <summary>Presentation layer tests: layout, director rendering/input, audio, particles, debug and assets.</summary>
    public class PresentationTests
    {
        /// <summary>
        /// The audio ids
        /// </summary>
        private static readonly string[] AudioIds =
        {
            "music_menu", "music_city", "music_night", "ambience_city",
            "build", "demolish", "select", "ui_click", "ui_deny", "road", "zone", "upgrade", "alarm",
            "fire_start", "fire_out", "event_positive", "event_negative", "goal", "vehicle"
        };

        /// <summary>
        /// Alls the image resources
        /// </summary>
        /// <returns>The resources</returns>
        private static List<string> AllImageResources()
        {
            List<string> resources = new List<string>
            {
                "Terrain/dirt.bmp", "Terrain/forest.bmp", "Terrain/grass.bmp", "Terrain/rock.bmp",
                "Terrain/sand.bmp", "Terrain/sidewalk.bmp", "Terrain/water.bmp",
                "Effects/glow.bmp", "Effects/tile_highlight.bmp",
                "UI/app.bmp", "UI/bg_title.bmp", "UI/icon_demolish.bmp",
                "UI/icon_zone_commercial.bmp", "UI/icon_zone_industrial.bmp", "UI/icon_zone_residential.bmp"
            };
            foreach (RoadDefinition def in RoadCatalog.All)
            {
                for (int mask = 0; mask < 16; mask++)
                {
                    resources.Add(def.SpriteForMask(mask));
                }
            }

            foreach (BuildingDefinition def in BuildingDatabase.All)
            {
                resources.Add(def.SpriteResource);
            }

            resources.Add("Vehicles/car.bmp");
            resources.Add("Vehicles/bus.bmp");
            resources.Add("Vehicles/truck.bmp");
            resources.Add("Vehicles/emergency.bmp");
            for (int i = 0; i < 5; i++)
            {
                resources.Add("Citizens/citizen_" + i + ".bmp");
            }

            return resources;
        }

        /// <summary>
        /// Renders the director
        /// </summary>
        /// <param name="director">The director</param>
        /// <returns>The int</returns>
        private static int Render(CityDirector director)
        {
            UiBatch ui = new UiBatch();
            director.RenderForTest(ui);
            return ui.Count;
        }

        /// <summary>
        /// Centers the rect
        /// </summary>
        /// <param name="rect">The rect</param>
        /// <returns>The vector</returns>
        private static Vector2F Center(CityUiRect rect)
        {
            return new Vector2F(rect.CenterX, rect.CenterY);
        }

        /// <summary>
        /// Menus the center using the specified menu
        /// </summary>
        /// <param name="menu">The menu</param>
        /// <param name="index">The index</param>
        /// <param name="mainMenu">The main menu</param>
        /// <returns>The vector</returns>
        private static Vector2F MenuCenter(UiMenu menu, int index, bool mainMenu)
        {
            UiRect item = UiMenu.GetItemRect(index,
                mainMenu ? CityUiLayout.MainMenuCenterX : CityUiLayout.PauseMenuCenterX,
                mainMenu ? CityUiLayout.MainMenuTopY : CityUiLayout.PauseMenuTopY,
                mainMenu ? CityUiLayout.MainMenuWidth : CityUiLayout.PauseMenuWidth,
                mainMenu ? CityUiLayout.MainMenuItemHeight : CityUiLayout.PauseMenuItemHeight,
                mainMenu ? CityUiLayout.MainMenuSpacing : CityUiLayout.PauseMenuSpacing,
                mainMenu ? CityUiLayout.MainMenuTitleHeight : CityUiLayout.PauseMenuTitleHeight);
            return new Vector2F(item.X + item.Width * 0.5f, item.Y + item.Height * 0.5f);
        }

        /// <summary>
        /// Tests that ui layout should expose valid hitboxes inside canvas and panels
        /// </summary>
        [Fact]
        public void UiLayout_ShouldExposeValidHitboxesInsideCanvasAndPanels()
        {
            CityUiRect rect = new CityUiRect(10f, 20f, 30f, 40f);
            Assert.Equal(40f, rect.Right);
            Assert.Equal(60f, rect.Bottom);
            Assert.Equal(25f, rect.CenterX);
            Assert.Equal(40f, rect.CenterY);
            Assert.True(rect.Contains(10f, 20f));
            Assert.True(rect.Contains(40f, 60f));
            Assert.False(rect.Contains(9.9f, 20f));
            Assert.False(rect.Contains(40.1f, 20f));
            Assert.False(new CityUiRect(-10f, -10f, 5f, 5f).Contains(0f, 0f));

            foreach (CityUiRect panel in new[]
                     {
                         CityUiLayout.HudBar, CityUiLayout.BuildBar, CityUiLayout.ModalPanel,
                         CityUiLayout.BuildingPanel, CityUiLayout.OptionsPanel, CityUiLayout.LoadPanel,
                         CityUiLayout.DebugPanel
                     })
            {
                Assert.True(panel.Width > 0f && panel.Height > 0f);
                Assert.True(panel.X >= 0f && panel.Y >= 0f);
                Assert.True(panel.Right <= CityConfig.DesignWidth);
                Assert.True(panel.Bottom <= CityConfig.DesignHeight);
            }

            Assert.True(CityUiLayout.ModalCloseButton.Contains(CityUiLayout.ModalCloseButton.CenterX,
                CityUiLayout.ModalCloseButton.CenterY));
            Assert.True(CityUiLayout.ModalPanel.Contains(CityUiLayout.ModalCloseButton.CenterX,
                CityUiLayout.ModalCloseButton.CenterY));
            Assert.True(CityUiLayout.OptionsPanel.Contains(CityUiLayout.OptionsBackButton.CenterX,
                CityUiLayout.OptionsBackButton.CenterY));
            Assert.True(CityUiLayout.BuildBar.Contains(CityUiLayout.BrushMinusButton.CenterX,
                CityUiLayout.BrushMinusButton.CenterY));
            Assert.True(CityUiLayout.BuildBar.Contains(CityUiLayout.BrushPlusButton.CenterX,
                CityUiLayout.BrushPlusButton.CenterY));
            Assert.True(CityUiLayout.BrushMinusButton.Right < CityUiLayout.BrushPlusButton.X);
            Assert.True(CityUiLayout.LoadBackButton.Bottom <= CityConfig.DesignHeight);
            Assert.True(CityUiLayout.OptionsPanel.Contains(480f, 200f));

            Assert.Equal(CityUiLayout.CategoryCount, 6);
            Assert.Equal(CityUiLayout.HudButtonCount, 7);
            Assert.Equal(CityUiLayout.VisibleBuildItems, 26);
            for (int i = 0; i < CityUiLayout.CategoryCount; i++)
            {
                CityUiRect tab = CityUiLayout.CategoryTab(i);
                Assert.True(CityUiLayout.BuildBar.Contains(tab.CenterX, tab.CenterY));
                Assert.True(tab.Right <= CityConfig.DesignWidth);
                Assert.False(string.IsNullOrWhiteSpace(CityUiLayout.CategoryLabel(i)));
                Assert.Equal(i, CityUiLayout.HitTestCategory(tab.CenterX, tab.CenterY));
                if (i + 1 < CityUiLayout.CategoryCount)
                {
                    Assert.True(tab.Right <= CityUiLayout.CategoryTab(i + 1).X);
                }
            }

            Assert.Equal(string.Empty, CityUiLayout.CategoryLabel(-1));
            Assert.Equal(string.Empty, CityUiLayout.CategoryLabel(99));
            Assert.Equal(-1, CityUiLayout.HitTestCategory(480f, 300f));

            for (int i = 0; i < CityUiLayout.VisibleBuildItems; i++)
            {
                CityUiRect button = CityUiLayout.BuildItemButton(i);
                Assert.True(CityUiLayout.BuildBar.Contains(button.CenterX, button.CenterY));
                Assert.Equal(i, CityUiLayout.HitTestBuildItem(button.CenterX, button.CenterY, 26));
                Assert.Equal(-1, CityUiLayout.HitTestBuildItem(button.CenterX, button.CenterY, i));
                if (i + 1 < CityUiLayout.VisibleBuildItems)
                {
                    CityUiRect next = CityUiLayout.BuildItemButton(i + 1);
                    if (i % CityUiLayout.BuildItemColumns == CityUiLayout.BuildItemColumns - 1)
                    {
                        Assert.True(button.Bottom <= next.Y);
                    }
                    else
                    {
                        Assert.True(button.Right <= next.X);
                    }
                }
            }

            Assert.Equal(-1, CityUiLayout.HitTestBuildItem(1f, 1f, 26));

            for (int i = 0; i < CityUiLayout.HudButtonCount; i++)
            {
                CityUiRect button = CityUiLayout.HudButtonRect(i);
                Assert.True(CityUiLayout.HudBar.Contains(button.CenterX, button.CenterY));
                Assert.True(button.Right <= CityConfig.DesignWidth);
                Assert.Equal(i, CityUiLayout.HitTestHudButton(button.CenterX, button.CenterY));
                Assert.False(string.IsNullOrWhiteSpace(CityUiLayout.HudButtonLabel(i)));
                if (i > 0)
                {
                    Assert.True(CityUiLayout.HudButtonRect(i - 1).Right <= button.X);
                }
            }

            Assert.Equal(string.Empty, CityUiLayout.HudButtonLabel(-1));
            Assert.Equal(string.Empty, CityUiLayout.HudButtonLabel(10));
            Assert.Equal(-1, CityUiLayout.HitTestHudButton(480f, 100f));
            Assert.Equal(-1, CityUiLayout.HitTestHudButton(1f, 1f));

            for (int i = 0; i < 5; i++)
            {
                CityUiRect action = CityUiLayout.BuildingActionButton(i);
                Assert.True(CityUiLayout.BuildingPanel.Contains(action.X, action.Y));
                Assert.True(CityUiLayout.BuildingPanel.Contains(action.Right, action.Bottom));
                Assert.Equal(i, CityUiLayout.HitTestBuildingAction(action.CenterX, action.CenterY));
            }

            Assert.Equal(-1, CityUiLayout.HitTestBuildingAction(1f, 1f));

            for (int row = 0; row < 3; row++)
            {
                Assert.True(CityUiLayout.ModalPanel.Contains(CityUiLayout.TaxRow(row).CenterX,
                    CityUiLayout.TaxRow(row).CenterY));
                Assert.True(CityUiLayout.TaxRow(row).Contains(CityUiLayout.TaxMinusButton(row).CenterX,
                    CityUiLayout.TaxMinusButton(row).CenterY));
                Assert.True(CityUiLayout.TaxRow(row).Contains(CityUiLayout.TaxPlusButton(row).CenterX,
                    CityUiLayout.TaxPlusButton(row).CenterY));
            }

            for (int i = 0; i < 9; i++)
            {
                CityUiRect layerButton = CityUiLayout.InfoLayerButton(i);
                Assert.True(CityUiLayout.ModalPanel.Contains(layerButton.X, layerButton.Y));
                Assert.True(CityUiLayout.ModalPanel.Contains(layerButton.Right, layerButton.Bottom));
                Assert.Equal(i, CityUiLayout.HitTestInfoLayer(layerButton.CenterX, layerButton.CenterY));
            }

            Assert.Equal(-1, CityUiLayout.HitTestInfoLayer(1f, 1f));
            for (int i = 0; i <= CitySaveManager.MaxSlot; i++)
            {
                CityUiRect row = CityUiLayout.LoadSlotRow(i);
                Assert.True(CityUiLayout.LoadPanel.Contains(row.X, row.Y));
                Assert.True(CityUiLayout.LoadPanel.Contains(row.Right, row.Bottom));
                if (i > 0) Assert.True(CityUiLayout.LoadSlotRow(i - 1).Bottom <= row.Y);
            }

            for (int row = 0; row < 3; row++)
            {
                Assert.True(CityUiLayout.OptionsPanel.Contains(CityUiLayout.OptionRow(row).X,
                    CityUiLayout.OptionRow(row).Y));
                Assert.True(CityUiLayout.OptionsPanel.Contains(CityUiLayout.OptionMinusButton(row).CenterX,
                    CityUiLayout.OptionMinusButton(row).CenterY));
                Assert.True(CityUiLayout.OptionsPanel.Contains(CityUiLayout.OptionPlusButton(row).CenterX,
                    CityUiLayout.OptionPlusButton(row).CenterY));
            }

            for (int i = 0; i < CityDebug.AllFlags.Length; i++)
            {
                CityUiRect row = CityUiLayout.DebugFlagRow(i);
                Assert.True(CityUiLayout.DebugPanel.Contains(row.X, row.Y));
                Assert.True(CityUiLayout.DebugPanel.Contains(row.Right, row.Bottom));
                if (i > 0) Assert.True(CityUiLayout.DebugFlagRow(i - 1).Bottom <= row.Y);
            }

            UiMenu menu = new UiMenu(new[] { "ONE", "TWO", "THREE" });
            for (int i = 0; i < 3; i++)
            {
                Vector2F mainCenter = MenuCenter(menu, i, true);
                Assert.Equal(i, CityUiLayout.HitTestMenu(menu, mainCenter.X, mainCenter.Y, true));
                Vector2F pauseCenter = MenuCenter(menu, i, false);
                Assert.Equal(i, CityUiLayout.HitTestMenu(menu, pauseCenter.X, pauseCenter.Y, false));
            }

            Assert.Equal(-1, CityUiLayout.HitTestMenu(menu, 1f, 1f, true));
            Assert.Equal(-1, CityUiLayout.HitTestMenu(menu, 1f, 1f, false));
            Assert.Equal(-1, CityUiLayout.HitTestMenu(null, 500f, 200f, true));
        }

        /// <summary>
        /// Tests that city audio and effects should configure mixer catalog and particle families
        /// </summary>
        [Fact]
        public void CityAudioAndEffects_ShouldConfigureMixerCatalogAndParticleFamilies()
        {
            CitySettings settings = new CitySettings();
            Assert.Equal(0.85f, settings.MasterVolume, 3);
            Assert.Equal(0.62f, settings.MusicVolume, 3);
            Assert.Equal(0.85f, settings.SfxVolume, 3);
            Assert.Equal(4, CitySettings.OptionRowCount);
            settings.SetMaster(0.5f);
            settings.SetMusic(0.4f);
            settings.SetSfx(0.25f);
            using CityAudio audio = new CityAudio(null, false);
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
            Assert.Equal(1f, settings.GetVolume(0), 3);
            Assert.Equal(0f, settings.GetVolume(-1), 3);
            Assert.Equal(0f, settings.GetVolume(99), 3);
            settings.Adjust(0, -2f);
            settings.Adjust(1, 2f);
            settings.Adjust(2, 2f);
            settings.Adjust(9, 1f);
            Assert.Equal(0f, settings.MasterVolume, 3);
            Assert.Equal(1f, settings.MusicVolume, 3);
            Assert.Equal(1f, settings.SfxVolume, 3);
            audio.ApplySettings(settings);
            Assert.Equal(0f, audio.Mixer.GetEffectiveVolume(AudioBus.Master), 3);
            audio.ApplySettings(null);
            Assert.Equal(0f, audio.Mixer.GetEffectiveVolume(AudioBus.Master), 3);

            AudioLibrary library = CityAudioCatalog.BuildLibrary();
            Assert.Equal(19, library.Count);
            Assert.Equal(19, AudioIds.Length);
            Assert.Equal(19, AudioIds.Distinct().Count());
            Assert.Equal(library.Count, audio.Library.Count);
            foreach (string id in AudioIds)
            {
                Assert.True(library.TryGet(id, out AudioClip clip), "Missing clip " + id);
                Assert.NotNull(clip);
                Assert.StartsWith("Audio/", clip.Resource);
                Assert.EndsWith(".wav", clip.Resource);
                if (id.StartsWith("music", StringComparison.Ordinal))
                {
                    Assert.Equal(AudioBus.Music, clip.Bus);
                    Assert.True(clip.Loop);
                    Assert.True(clip.BaseVolume > 0.3f);
                }
                else if (id == "ambience_city")
                {
                    Assert.Equal(AudioBus.Ambience, clip.Bus);
                    Assert.True(clip.Loop);
                    Assert.True(clip.BaseVolume > 0.3f);
                }
                else
                {
                    Assert.Equal(AudioBus.Effects, clip.Bus);
                    Assert.False(clip.Loop);
                    Assert.True(clip.CooldownSeconds > 0f);
                    Assert.True(clip.MaxInstances >= 1);
                    Assert.True(clip.Priority > 0);
                }
            }

            Assert.False(library.TryGet(null, out _));
            Assert.False(library.TryGet("missing", out _));
            audio.SetMusic("music_menu");
            Assert.Equal("music_menu", audio.CurrentMusic);
            audio.SetMusic("music_city");
            Assert.Equal("music_city", audio.CurrentMusic);
            audio.SetMusic(string.Empty);
            Assert.Equal("music_city", audio.CurrentMusic);
            audio.SetMusic(null);
            Assert.Equal("music_city", audio.CurrentMusic);
            audio.SetAmbience("ambience_city");
            Assert.Equal("ambience_city", audio.CurrentAmbience);
            audio.SetAmbience(null);
            Assert.Equal("ambience_city", audio.CurrentAmbience);
            audio.PlaySfx("ui_click");
            audio.PlaySfx("build", 0.5f);
            audio.PlaySfx(null);
            audio.PlaySfx(string.Empty);
            audio.Update(0.1f);
            audio.Update(-1f);
            audio.Dispose();
            audio.Dispose();
            Assert.Equal(string.Empty, audio.CurrentMusic);
            Assert.Equal(string.Empty, audio.CurrentAmbience);
            audio.SetMusic("music_menu");
            audio.SetAmbience("ambience_city");
            Assert.Equal(string.Empty, audio.CurrentMusic);
            Assert.Equal(string.Empty, audio.CurrentAmbience);
            audio.PlaySfx("ui_click");
            audio.Update(0.1f);

            CityEffects effects = new CityEffects();
            Assert.Equal(0, effects.ParticleCount);
            Assert.IsType<ParticleSystem>(effects.Particles);
            Color accent = new Color(160, 230, 190, 255);
            effects.IndustrialSmoke(100f, 100f, 1f);
            effects.FireSmoke(110f, 100f, 1.2f);
            effects.ConstructionDust(120f, 100f, 1f);
            effects.RainSplash(130f, 100f, 0.8f);
            effects.Celebration(new Vector2F(140f, 100f));
            effects.AmbientMote(150f, 100f, accent);
            Assert.True(effects.ParticleCount > 20);
            effects.Update(0.16f);
            effects.Update(0f);
            effects.Update(-1f);
            for (int i = 0; i < 10; i++)
            {
                effects.Update(1f);
            }

            Assert.Equal(0, effects.ParticleCount);
            for (int i = 0; i < 300; i++)
            {
                effects.IndustrialSmoke(1f, 1f, 2f);
                effects.FireSmoke(2f, 2f, 2f);
                effects.ConstructionDust(3f, 3f, 2f);
                effects.RainSplash(4f, 4f, 1f);
                effects.Celebration(Vector2F.Zero);
                effects.AmbientMote(5f, 5f, accent);
            }

            Assert.True(effects.ParticleCount > 0);
            Assert.True(effects.ParticleCount <= CityConfig.ParticleCapacity);
            effects.Clear();
            Assert.Equal(0, effects.ParticleCount);

            CityEffects tiny = new CityEffects(12);
            for (int i = 0; i < 100; i++)
            {
                tiny.Celebration(Vector2F.Zero);
                tiny.FireSmoke(1f, 1f, 2f);
            }

            Assert.True(tiny.ParticleCount <= 12);
            Assert.True(tiny.ParticleCount > 0);
            tiny.Clear();
            Assert.Equal(0, tiny.ParticleCount);
        }

        /// <summary>
        /// Tests that debug and notifications should toggle flags build stats and manage messages
        /// </summary>
        [Fact]
        public void DebugAndNotifications_ShouldToggleFlagsBuildStatsAndManageMessages()
        {
            CityDebug debug = new CityDebug();
            Assert.False(debug.Enabled);
            Assert.Equal(CityDebug.AllFlags.Length, debug.ActiveVisualizationCount);
            Assert.Equal(7, CityDebug.AllFlags.Length);
            Assert.Equal(CityDebug.AllFlags.Length, CityDebug.AllFlags.Distinct().Count());
            foreach (DebugOverlayFlag flag in CityDebug.AllFlags)
            {
                Assert.True(debug.IsEnabled(flag));
            }

            debug.Toggle(DebugOverlayFlag.Grid);
            Assert.False(debug.IsEnabled(DebugOverlayFlag.Grid));
            debug.Toggle(DebugOverlayFlag.Grid);
            Assert.True(debug.IsEnabled(DebugOverlayFlag.Grid));
            debug.Set(DebugOverlayFlag.Zones, false);
            Assert.False(debug.IsEnabled(DebugOverlayFlag.Zones));
            Assert.Equal(CityDebug.AllFlags.Length - 1, debug.ActiveVisualizationCount);
            debug.ResetAllOff();
            Assert.Equal(0, debug.ActiveVisualizationCount);
            debug.ResetAllOn();
            Assert.Equal(CityDebug.AllFlags.Length, debug.ActiveVisualizationCount);

            CityGame game = CityTestSupport.NewGame();
            Assert.False(game.DebugEnabled);
            game.ToggleDebug();
            Assert.True(game.DebugEnabled);
            Assert.True(game.IsDebugFlagEnabled(DebugOverlayFlag.Grid));
            game.ToggleDebugFlag(DebugOverlayFlag.Grid);
            Assert.False(game.IsDebugFlagEnabled(DebugOverlayFlag.Grid));
            game.SetDebugFlag(DebugOverlayFlag.Grid, true);
            Assert.True(game.IsDebugFlagEnabled(DebugOverlayFlag.Grid));
            game.SetDebug(false);
            Assert.False(game.DebugEnabled);
            game.SetDebug(true);
            Assert.True(game.DebugEnabled);
            List<string> lines = game.Debug.BuildStatsLines(game, 60f, 1f / 60f);
            Assert.Equal(7, lines.Count);
            string joined = string.Join("\n", lines);
            Assert.Contains("FPS 60.0", joined);
            Assert.Contains("BUILDINGS", joined);
            Assert.Contains("OCCUPIED CELLS", joined);
            Assert.Contains("POWER", joined);
            Assert.Contains("WATER", joined);
            Assert.Contains("MONEY", joined);
            Assert.Contains("TIME", joined);
            Assert.Empty(game.Debug.BuildStatsLines(null, 60f, 0.016f));

            game.ShowNotification("ALPHA", NotificationType.Info, 2f);
            int initialCount = game.Notifications.Count;
            int alphaIndex = IndexOfNotification(game, "ALPHA");
            Assert.True(alphaIndex >= 0);
            float beforeAlpha = game.Notifications[alphaIndex].RemainingSeconds;
            game.ShowNotification("ALPHA", NotificationType.Warning, 1f);
            Assert.Equal(initialCount, game.Notifications.Count);
            Assert.Equal(NotificationType.Warning, game.Notifications[IndexOfNotification(game, "ALPHA")].Type);
            Assert.True(game.Notifications[IndexOfNotification(game, "ALPHA")].RemainingSeconds >= beforeAlpha);
            game.ShowNotification(null);
            game.ShowNotification("   ");
            Assert.Equal(initialCount, game.Notifications.Count);
            for (int i = 0; i < 20; i++)
            {
                game.ShowNotification("MESSAGE " + i, NotificationType.Info, 1f);
            }

            Assert.True(game.Notifications.Count <= CityConfig.MaxNotifications);
            Assert.True(game.Notifications.Count > 0);
            Assert.NotNull(game.Notifications[0].Text);
            for (int i = 0; i < 25; i++)
            {
                game.Update(0.1f);
            }

            Assert.Equal(0, game.Notifications.Count);
            game.ShowNotification("TEMP", NotificationType.Positive, 1f);
            game.Update(0.1f);
            Assert.True(game.Notifications.Any(n => n.Text == "TEMP"));
            for (int i = 0; i < 25; i++)
            {
                game.Update(0.1f);
            }

            Assert.DoesNotContain(game.Notifications, n => n.Text == "TEMP");

            game.DrainSoundCues();
            for (int i = 0; i < 100; i++)
            {
                game.QueueSound("cue" + i);
            }

            List<string> cues = game.DrainSoundCues();
            Assert.True(cues.Count <= 64);
            Assert.Equal("cue99", cues[cues.Count - 1]);
            Assert.Empty(game.DrainSoundCues());
            game.QueueSound(null);
            game.QueueSound(string.Empty);
            Assert.Empty(game.DrainSoundCues());
            Assert.False(game.ExitRequested);
            game.RequestExit();
            Assert.True(game.ExitRequested);
        }

        /// <summary>
        /// Indexes the of notification using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="text">The text</param>
        /// <returns>The int</returns>
        private static int IndexOfNotification(CityGame game, string text)
        {
            for (int i = 0; i < game.Notifications.Count; i++)
            {
                if (game.Notifications[i].Text == text) return i;
            }

            return -1;
        }

        /// <summary>
        /// Tests that director should render every screen panel layer state and preview
        /// </summary>
        [Fact]
        public void Director_ShouldRenderEveryScreenPanelLayerStateAndPreview()
        {
            CityDirector director = new CityDirector();
            CityGame game = director.Game;
            game.SaveDirectory = CityTestSupport.TempDirectory();
            game.AutosaveEnabled = false;
            game.Events.AutoEventsEnabled = false;
            Assert.Same(game, director.Game);
            Assert.Equal(CityScreen.MainMenu, game.Screen);
            Assert.True(director.SmoothedFps > 0f);

            List<string> allImages = AllImageResources();
            Assert.Equal(133, allImages.Count);
            Assert.Equal(133, allImages.Distinct().Count());
            foreach (string resource in allImages)
            {
                Assert.True(director.HasImageForTest(resource), "Missing image " + resource);
            }

            Assert.False(director.HasImageForTest("missing/nope.bmp"));
            Assert.False(director.HasImageForTest(null));
            Assert.False(director.HasImageForTest(string.Empty));

            // Main menu, options and load screens.
            Assert.True(Render(director) > 30);
            game.ShowNotification("MENU NOTICE", NotificationType.Info, 2f);
            Render(director);
            game.OpenOptions(CityScreen.MainMenu);
            Assert.True(Render(director) > 10);
            game.MoveOptionsRow(1);
            game.AdjustOption(0, -0.1f);
            game.AdjustOption(1, 0.2f);
            game.AdjustOption(2, -0.2f);
            game.SelectOptionsRow(3);
            Assert.True(Render(director) > 10);
            game.CloseOptions();
            Assert.Equal(CityScreen.MainMenu, game.Screen);
            game.OpenLoadGame();
            Assert.True(Render(director) > 20);
            game.MoveLoadSlot(1);
            Assert.True(Render(director) > 20);
            game.MenuBack();
            Assert.Equal(CityScreen.MainMenu, game.Screen);

            // Playing world and every build category/tool with previews.
            game.NewCity(101);
            game.SaveDirectory = CityTestSupport.TempDirectory();
            game.AutosaveEnabled = false;
            game.Events.AutoEventsEnabled = false;
            game.Economy.SetMoney(500000f);
            CityTestSupport.ClearLand(game, 2, 2, 34, 30);
            Assert.True(Render(director) > 50);
            foreach (BuildCategory category in Enum.GetValues(typeof(BuildCategory)))
            {
                game.SelectCategory(category);
                List<BuildMenuItem> items = game.GetBuildMenuItems();
                Assert.NotEmpty(items);
                Assert.True(items.Count <= CityUiLayout.VisibleBuildItems);
                foreach (BuildMenuItem item in items)
                {
                    Assert.False(string.IsNullOrWhiteSpace(item.Id));
                    Assert.False(string.IsNullOrWhiteSpace(item.DisplayName));
                    Assert.False(string.IsNullOrWhiteSpace(item.Description));
                    Assert.True(item.Cost >= 0);
                    Assert.True(director.HasImageForTest(item.IconResource), "Missing item icon " + item.IconResource);
                }

                Assert.True(game.SelectBuildMenuItem(items[0].Id));
                Assert.True(Render(director) > 50);
                game.CancelTool();
                Assert.True(Render(director) > 50);
            }

            CityTestSupport.Layout layout = CityTestSupport.BuildStandardUtilities(game);
            int cx = layout.CenterX;
            int cy = layout.CenterY;
            CityTestSupport.ZoneCells(game, ZoneType.Residential, cx - 4, cy - 2, 2, 2);
            Building house = CityTestSupport.PlaceNorth(game, layout, "SMALL_HOUSE", cx - 4);
            CityTestSupport.PlaceNorth(game, layout, "SHOP", cx + 3);
            game.Simulation.ForceUpdateAll();

            // Green, yellow and red building previews.
            game.SelectBuildingTool("SMALL_HOUSE");
            game.UpdateHoverCell(cx - 4, cy - 2);
            game.Camera.SnapTo(IsoMath.GridToWorld(cx - 4, cy - 2));
            Assert.Equal(PlacementStatus.Invalid, game.GetPlacementCheck(cx - 4, cy - 2).Status);
            Assert.True(Render(director) > 50);
            CityTestSupport.ZoneCells(game, ZoneType.Residential, 4, 4, 2, 2);
            game.UpdateHoverCell(4, 4);
            game.Camera.SnapTo(IsoMath.GridToWorld(4, 4));
            Assert.Equal(PlacementStatus.ValidNoConnections, game.GetPlacementCheck(4, 4).Status);
            Assert.True(Render(director) > 50);
            game.CancelTool();
            game.SelectBuildingTool("TREE");
            game.UpdateHoverCell(4, 4);
            Assert.True(Render(director) > 50);
            game.CancelTool();

            // Road, zone and demolish previews.
            game.SelectRoadTool(RoadType.SmallRoad);
            game.UpdateHoverCell(cx, cy + 1);
            game.Camera.SnapTo(IsoMath.GridToWorld(cx, cy + 1));
            Assert.True(Render(director) > 50);
            game.UpdateHoverCell(12, 21);
            Assert.True(Render(director) > 50);
            game.CancelTool();
            game.SelectZoneTool(ZoneType.Commercial);
            game.ZoneBrushSize = 3;
            game.UpdateHoverCell(8, 8);
            Assert.True(Render(director) > 50);
            game.ZoneBrushSize = 1;
            game.SelectDemolishTool();
            game.UpdateHoverCell(house.OriginX, house.OriginY);
            Assert.True(Render(director) > 50);
            game.UpdateHoverCell(4, 4);
            Assert.True(Render(director) > 50);
            game.CancelTool();

            // Building selection panel and all building states/buttons.
            game.ClearSelection();
            Assert.True(game.SelectBuildingAt(house.OriginX, house.OriginY));
            Assert.True(Render(director) > 50);
            house.Level = 3;
            Assert.True(Render(director) > 50);
            house.Level = 1;
            game.TryUpgradeSelected();
            Assert.True(house.IsUpgrading);
            Assert.True(Render(director) > 50);
            house.IsUpgrading = false;
            house.UpgradeHoursRemaining = 0f;
            house.UpgradeHoursTotal = 0f;
            house.Enabled = false;
            Assert.True(Render(director) > 50);
            house.Enabled = true;
            house.State = BuildingState.Damaged;
            Assert.True(Render(director) > 50);
            house.State = BuildingState.Burning;
            Assert.True(Render(director) > 50);
            house.State = BuildingState.Destroyed;
            Assert.True(Render(director) > 50);
            house.State = BuildingState.Normal;
            house.ConstructionProgress = 0.5f;
            Assert.True(Render(director) > 50);
            house.ConstructionProgress = 1f;
            game.Simulation.ForceUpdateAll();

            // Every modal panel including no-snapshot and populated statistics graphs.
            foreach (CityPanel panel in Enum.GetValues(typeof(CityPanel)))
            {
                game.OpenPanel(panel);
                Assert.True(Render(director) > 20);
                if (panel == CityPanel.Statistics)
                {
                    game.Statistics.Reset();
                    Assert.True(Render(director) > 20);
                    for (int i = 0; i < 6; i++)
                    {
                        game.Time.AdvanceGameMinutes(60);
                        game.Simulation.ForceUpdateAll();
                        game.Statistics.Capture(game);
                    }

                    Assert.True(Render(director) > 50);
                }

                if (panel == CityPanel.InformationLayers)
                {
                    foreach (InfoLayer layer in Enum.GetValues(typeof(InfoLayer)))
                    {
                        game.SetInfoLayer(layer);
                        game.ClosePanel();
                        Assert.True(Render(director) > 50);
                    }
                }

                game.ClosePanel();
            }

            // Extra world overlays and layers with service/utility data.
            game.Effects.Celebration(house.CenterWorld);
            game.Effects.FireSmoke(house.CenterWorld.X, house.CenterWorld.Y - 8f, 1f);
            game.Effects.IndustrialSmoke(cx * 32f, cy * 16f, 1f);
            game.Effects.RainSplash(100f, 100f, 1f);
            game.ShowNotification("RENDER TEST", NotificationType.Positive, 3f);
            Assert.True(Render(director) > 50);

            // Night, lamps/windows, fog, rain and storm overlays.
            game.SetDebug(false);
            game.Time.SetDateTime(1, 1, 1, 22, 0);
            game.Weather.SetWeather(WeatherType.Rainy, 120f);
            game.Lighting.Update(game);
            Assert.True(Render(director) > 50);
            game.Weather.SetWeather(WeatherType.Storm, 120f);
            game.Lighting.Update(game);
            Assert.True(Render(director) > 50);
            game.Weather.SetWeather(WeatherType.Foggy, 120f);
            game.Lighting.Update(game);
            Assert.True(Render(director) > 50);
            game.Time.SetDateTime(1, 1, 1, 12, 0);
            game.Weather.SetWeather(WeatherType.Sunny, 120f);
            game.Lighting.Update(game);

            // Debug overlay with grid, bounds, radii, routes, networks and zones.
            game.SetDebug(true);
            Assert.True(Render(director) > 50);
            game.SetDebugFlag(DebugOverlayFlag.Grid, false);
            game.SetDebugFlag(DebugOverlayFlag.BuildingBounds, false);
            Assert.True(Render(director) > 40);
            game.Debug.ResetAllOn();
            game.SetInfoLayer(InfoLayer.Electricity);
            Assert.True(Render(director) > 50);
            game.SetInfoLayer(InfoLayer.Water);
            Assert.True(Render(director) > 50);
            game.SetInfoLayer(InfoLayer.Normal);
            game.SetDebug(false);

            // Paused, options-from-pause and return to main menu screens.
            game.Pause();
            Assert.True(Render(director) > 50);
            game.OpenOptions(CityScreen.Paused);
            Assert.True(Render(director) > 10);
            game.CloseOptions();
            game.Resume();
            game.ReturnToMenu();
            Assert.True(Render(director) > 30);
        }

        /// <summary>
        /// Tests that director should route clicks and keys across menus panels build bar and world
        /// </summary>
        [Fact]
        public void Director_ShouldRouteClicksAndKeysAcrossMenusPanelsBuildBarAndWorld()
        {
            CityDirector director = new CityDirector();
            CityGame game = director.Game;
            string directory = CityTestSupport.TempDirectory();
            game.SaveDirectory = directory;
            game.AutosaveEnabled = false;
            game.Events.AutoEventsEnabled = false;

            // Keyboard main menu navigation, load/options screens and new city activation.
            Assert.Equal(0, game.MainMenu.SelectedIndex);
            director.PressKeyForTest(ConsoleKey.DownArrow);
            Assert.Equal(1, game.MainMenu.SelectedIndex);
            director.PressKeyForTest(ConsoleKey.Enter);
            Assert.Equal(CityScreen.LoadGame, game.Screen);
            director.PressKeyForTest(ConsoleKey.DownArrow);
            Assert.Equal(1, game.LoadSlotIndex);
            director.PressKeyForTest(ConsoleKey.UpArrow);
            Assert.Equal(0, game.LoadSlotIndex);
            director.PressKeyForTest(ConsoleKey.Escape);
            Assert.Equal(CityScreen.MainMenu, game.Screen);
            Assert.Equal(0, game.MainMenu.SelectedIndex);
            director.PressKeyForTest(ConsoleKey.Enter);
            Assert.True(game.IsPlaying);
            Assert.Equal(CityScreen.Playing, game.Screen);

            // Mouse interaction on main menu, options and load screen.
            director.PressKeyForTest(ConsoleKey.Escape);
            Assert.Equal(CityScreen.Paused, game.Screen);
            game.Resume();
            game.ReturnToMenu();
            Vector2F optionsCenter = MenuCenter(game.MainMenu, 2, true);
            director.ClickForTest(optionsCenter.X, optionsCenter.Y);
            Assert.Equal(CityScreen.Options, game.Screen);
            float musicBefore = game.Settings.MusicVolume;
            Vector2F plus = Center(CityUiLayout.OptionPlusButton(1));
            director.ClickForTest(plus.X, plus.Y);
            Assert.True(game.Settings.MusicVolume > musicBefore);
            Vector2F back = Center(CityUiLayout.OptionsBackButton);
            director.ClickForTest(back.X, back.Y);
            Assert.Equal(CityScreen.MainMenu, game.Screen);
            Vector2F loadCenter = MenuCenter(game.MainMenu, 1, true);
            director.ClickForTest(loadCenter.X, loadCenter.Y);
            Assert.Equal(CityScreen.LoadGame, game.Screen);
            Vector2F emptySlot = Center(CityUiLayout.LoadSlotRow(2));
            director.ClickForTest(emptySlot.X, emptySlot.Y);
            Assert.Equal(CityScreen.LoadGame, game.Screen);
            Assert.Contains(game.Notifications, n => n.Text.Contains("EMPTY"));
            Vector2F loadBack = Center(CityUiLayout.LoadBackButton);
            director.ClickForTest(loadBack.X, loadBack.Y);
            Assert.Equal(CityScreen.MainMenu, game.Screen);

            // Start a new city with a mouse click on NEW CITY.
            Vector2F newCityCenter = MenuCenter(game.MainMenu, 0, true);
            director.ClickForTest(newCityCenter.X, newCityCenter.Y);
            Assert.True(game.IsPlaying);
            game.SaveDirectory = directory;
            game.AutosaveEnabled = false;
            game.Events.AutoEventsEnabled = false;
            game.Economy.SetMoney(500000f);
            CityTestSupport.ClearLand(game, 4, 4, 26, 22);

            // HUD buttons, economy tax buttons, info layer panel and close button.
            Vector2F economyHud = Center(CityUiLayout.HudButtonRect(0));
            director.ClickForTest(economyHud.X, economyHud.Y);
            Assert.Equal(CityPanel.Economy, game.ActivePanel);
            float taxBefore = game.Economy.Tax.ResidentialTax;
            Vector2F taxPlus = Center(CityUiLayout.TaxPlusButton(0));
            director.ClickForTest(taxPlus.X, taxPlus.Y);
            Assert.Equal(taxBefore + 0.02f, game.Economy.Tax.ResidentialTax, 3);
            Vector2F taxMinus = Center(CityUiLayout.TaxMinusButton(0));
            director.ClickForTest(taxMinus.X, taxMinus.Y);
            Assert.Equal(taxBefore, game.Economy.Tax.ResidentialTax, 3);
            Vector2F close = Center(CityUiLayout.ModalCloseButton);
            director.ClickForTest(close.X, close.Y);
            Assert.Equal(CityPanel.None, game.ActivePanel);

            Vector2F layersHud = Center(CityUiLayout.HudButtonRect(4));
            director.ClickForTest(layersHud.X, layersHud.Y);
            Assert.Equal(CityPanel.InformationLayers, game.ActivePanel);
            Vector2F trafficLayer = Center(CityUiLayout.InfoLayerButton((int)InfoLayer.Traffic));
            director.ClickForTest(trafficLayer.X, trafficLayer.Y);
            Assert.Equal(InfoLayer.Traffic, game.CurrentInfoLayer);
            director.ClickForTest(close.X, close.Y);
            Assert.Equal(CityPanel.None, game.ActivePanel);
            game.SetInfoLayer(InfoLayer.Normal);

            Vector2F speedHud = Center(CityUiLayout.HudButtonRect(5));
            director.ClickForTest(speedHud.X, speedHud.Y);
            Assert.Equal(GameSpeed.Fast, game.Time.Speed);
            director.ClickForTest(speedHud.X, speedHud.Y);
            Assert.Equal(GameSpeed.VeryFast, game.Time.Speed);
            director.ClickForTest(speedHud.X, speedHud.Y);
            Assert.Equal(GameSpeed.Paused, game.Time.Speed);
            director.ClickForTest(speedHud.X, speedHud.Y);
            Assert.Equal(GameSpeed.Normal, game.Time.Speed);

            // Build bar: road tool -> place road with a world click; brush; zone; building; demolish.
            Vector2F roadsTab = Center(CityUiLayout.CategoryTab((int)BuildCategory.Roads));
            director.ClickForTest(roadsTab.X, roadsTab.Y);
            Assert.Equal(BuildCategory.Roads, game.SelectedCategory);
            List<BuildMenuItem> roadItems = game.GetBuildMenuItems();
            Vector2F roadItem = Center(CityUiLayout.BuildItemButton(1));
            director.ClickForTest(roadItem.X, roadItem.Y);
            Assert.Equal(BuildToolKind.Road, game.ToolKind);
            RoadType roadType = RoadCatalog.GetById(roadItems[1].Id).Type;
            Vector2F worldCenter = new Vector2F(480f, 270f);
            game.Camera.SnapTo(IsoMath.GridToWorld(10, 10));
            director.ClickForTest(worldCenter.X, worldCenter.Y);
            Assert.Equal(roadType, game.Map.GetCell(10, 10).Road);
            Assert.Equal(30f, game.Map.GetCell(10, 10).BuildCost, 1);

            Vector2F buildBarRightClick = new Vector2F(480f, 470f);
            director.ClickForTest(buildBarRightClick.X, buildBarRightClick.Y, false, true);
            Assert.Equal(BuildToolKind.None, game.ToolKind);

            Vector2F residentialTab = Center(CityUiLayout.CategoryTab((int)BuildCategory.Residential));
            director.ClickForTest(residentialTab.X, residentialTab.Y);
            Assert.Equal(BuildCategory.Residential, game.SelectedCategory);
            Vector2F zoneItem = Center(CityUiLayout.BuildItemButton(0));
            director.ClickForTest(zoneItem.X, zoneItem.Y);
            Assert.Equal(BuildToolKind.Zone, game.ToolKind);
            Assert.Equal(ZoneType.Residential, game.PlacementZoneType);
            Vector2F brushPlus = Center(CityUiLayout.BrushPlusButton);
            Vector2F brushMinus = Center(CityUiLayout.BrushMinusButton);
            director.ClickForTest(brushPlus.X, brushPlus.Y);
            Assert.Equal(2, game.ZoneBrushSize);
            director.ClickForTest(brushMinus.X, brushMinus.Y);
            Assert.Equal(1, game.ZoneBrushSize);
            director.ClickForTest(brushPlus.X, brushPlus.Y);
            Assert.Equal(2, game.ZoneBrushSize);
            game.Camera.SnapTo(IsoMath.GridToWorld(12, 12));
            director.ClickForTest(worldCenter.X, worldCenter.Y);
            Assert.Equal(ZoneType.Residential, game.Map.GetCell(12, 12).Zone);
            Assert.Equal(ZoneType.Residential, game.Map.GetCell(13, 13).Zone);

            Vector2F houseItem = Center(CityUiLayout.BuildItemButton(1));
            director.ClickForTest(houseItem.X, houseItem.Y);
            Assert.Equal(BuildToolKind.Building, game.ToolKind);
            Assert.Equal("SMALL_HOUSE", game.PlacementBuildingId);
            game.Camera.SnapTo(IsoMath.GridToWorld(12, 12));
            director.ClickForTest(worldCenter.X, worldCenter.Y);
            Building placed = game.Buildings.GetAt(12, 12);
            Assert.NotNull(placed);
            Assert.Equal("SMALL_HOUSE", placed.DefinitionId);

            Vector2F roadsTabAgain = Center(CityUiLayout.CategoryTab((int)BuildCategory.Roads));
            director.ClickForTest(roadsTabAgain.X, roadsTabAgain.Y);
            List<BuildMenuItem> demolishItems = game.GetBuildMenuItems();
            Vector2F demolishItem = Center(CityUiLayout.BuildItemButton(demolishItems.Count - 1));
            director.ClickForTest(demolishItem.X, demolishItem.Y);
            Assert.Equal(BuildToolKind.Demolish, game.ToolKind);
            game.Camera.SnapTo(IsoMath.GridToWorld(12, 12));
            director.ClickForTest(worldCenter.X, worldCenter.Y);
            Assert.Null(game.Buildings.GetAt(12, 12));
            Assert.False(game.Map.GetCell(12, 12).Occupied);

            // Right click in the world cancels tools and clears selection.
            Assert.True(game.TryPlaceBuildingAt("SMALL_HOUSE", 12, 12).Success);
            Assert.True(game.SelectBuildingAt(12, 12));
            game.CancelTool();
            Vector2F worldClick = worldCenter;
            director.ClickForTest(worldClick.X, worldClick.Y, false, true);
            Assert.Null(game.SelectedBuilding);

            // Building selection with a world click and action buttons.
            game.Camera.SnapTo(IsoMath.GridToWorld(12, 12));
            director.ClickForTest(worldCenter.X, worldCenter.Y);
            Assert.NotNull(game.SelectedBuilding);
            Vector2F toggleAction = Center(CityUiLayout.BuildingActionButton(1));
            director.ClickForTest(toggleAction.X, toggleAction.Y);
            Assert.False(game.SelectedBuilding.Enabled);
            director.ClickForTest(toggleAction.X, toggleAction.Y);
            Assert.True(game.SelectedBuilding.Enabled);
            Vector2F statsAction = Center(CityUiLayout.BuildingActionButton(4));
            director.ClickForTest(statsAction.X, statsAction.Y);
            Assert.Equal(CityPanel.Statistics, game.ActivePanel);
            director.ClickForTest(close.X, close.Y);
            Assert.Equal(CityPanel.None, game.ActivePanel);
            Vector2F demolishAction = Center(CityUiLayout.BuildingActionButton(3));
            director.ClickForTest(demolishAction.X, demolishAction.Y);
            Assert.Null(game.SelectedBuilding);
            Assert.Null(game.Buildings.GetAt(12, 12));

            // Debug overlay flag click.
            game.SetDebug(true);
            Vector2F debugRow = Center(CityUiLayout.DebugFlagRow(0));
            bool gridFlag = game.IsDebugFlagEnabled(DebugOverlayFlag.Grid);
            director.ClickForTest(debugRow.X, debugRow.Y);
            Assert.Equal(!gridFlag, game.IsDebugFlagEnabled(DebugOverlayFlag.Grid));
            game.SetDebug(false);

            // Pause menu via HUD: save, options, resume and main menu.
            Vector2F pauseHud = Center(CityUiLayout.HudButtonRect(6));
            director.ClickForTest(pauseHud.X, pauseHud.Y);
            Assert.Equal(CityScreen.Paused, game.Screen);
            Vector2F pauseSave = MenuCenter(game.PauseMenu, 1, false);
            director.ClickForTest(pauseSave.X, pauseSave.Y);
            Assert.Equal(CityScreen.Playing, game.Screen);
            Assert.True(File.Exists(Path.Combine(directory, "slot1.txt")));
            Assert.True(game.GetSaveInfo(1).Exists);
            director.ClickForTest(pauseHud.X, pauseHud.Y);
            Vector2F pauseOptions = MenuCenter(game.PauseMenu, 2, false);
            director.ClickForTest(pauseOptions.X, pauseOptions.Y);
            Assert.Equal(CityScreen.Options, game.Screen);
            Assert.Equal(CityScreen.Paused, game.OptionsReturnScreen);
            float masterBefore = game.Settings.MasterVolume;
            Vector2F optionPlus = Center(CityUiLayout.OptionPlusButton(0));
            director.ClickForTest(optionPlus.X, optionPlus.Y);
            Assert.True(game.Settings.MasterVolume > masterBefore || game.Settings.MasterVolume <= 1f);
            director.ClickForTest(back.X, back.Y);
            Assert.Equal(CityScreen.Paused, game.Screen);
            Vector2F pauseResume = MenuCenter(game.PauseMenu, 0, false);
            director.ClickForTest(pauseResume.X, pauseResume.Y);
            Assert.Equal(CityScreen.Playing, game.Screen);
            director.ClickForTest(pauseHud.X, pauseHud.Y);
            Vector2F pauseMain = MenuCenter(game.PauseMenu, 3, false);
            director.ClickForTest(pauseMain.X, pauseMain.Y);
            Assert.Equal(CityScreen.MainMenu, game.Screen);

            // Load the saved city from the main menu mouse path.
            director.ClickForTest(loadCenter.X, loadCenter.Y);
            Assert.Equal(CityScreen.LoadGame, game.Screen);
            Vector2F savedSlot = Center(CityUiLayout.LoadSlotRow(1));
            director.ClickForTest(savedSlot.X, savedSlot.Y);
            Assert.Equal(CityScreen.Playing, game.Screen);
            Assert.Equal(1, game.CurrentSaveSlot);

            // Playing keyboard shortcuts.
            game.Economy.SetMoney(500000f);
            CityTestSupport.ClearLand(game, 4, 4, 26, 22);
            CityTestSupport.ZoneCells(game, ZoneType.Residential, 12, 12, 2, 2);
            PlacementResult built = game.TryPlaceBuildingAt("SMALL_HOUSE", 12, 12);
            Assert.True(built.Success);
            Building house = built.Building;
            Assert.True(game.SelectBuildingAt(12, 12));
            director.PressKeyForTest(ConsoleKey.F3);
            Assert.True(game.DebugEnabled);
            director.PressKeyForTest(ConsoleKey.F3);
            Assert.False(game.DebugEnabled);
            director.PressKeyForTest(ConsoleKey.F1);
            Assert.Equal(GameSpeed.Paused, game.Time.Speed);
            director.PressKeyForTest(ConsoleKey.F2);
            Assert.Equal(GameSpeed.Normal, game.Time.Speed);
            director.PressKeyForTest(ConsoleKey.F4);
            Assert.Equal(GameSpeed.Fast, game.Time.Speed);
            director.PressKeyForTest(ConsoleKey.F6);
            Assert.Equal(GameSpeed.VeryFast, game.Time.Speed);
            director.PressKeyForTest(ConsoleKey.Spacebar);
            Assert.Equal(GameSpeed.Paused, game.Time.Speed);
            director.PressKeyForTest(ConsoleKey.Spacebar);
            Assert.Equal(GameSpeed.Normal, game.Time.Speed);
            director.PressKeyForTest(ConsoleKey.T);
            Assert.Equal(GameSpeed.Fast, game.Time.Speed);
            game.SetSpeed(GameSpeed.Normal);
            InfoLayer layerBefore = game.CurrentInfoLayer;
            director.PressKeyForTest(ConsoleKey.Tab);
            Assert.NotEqual(layerBefore, game.CurrentInfoLayer);
            Assert.Equal((InfoLayer)(((int)layerBefore + 1) % 9), game.CurrentInfoLayer);
            director.PressKeyForTest(ConsoleKey.Tab);
            Assert.Equal((InfoLayer)(((int)layerBefore + 2) % 9), game.CurrentInfoLayer);

            director.PressKeyForTest(ConsoleKey.E);
            Assert.Equal(CityPanel.Economy, game.ActivePanel);
            director.PressKeyForTest(ConsoleKey.Escape);
            Assert.Equal(CityPanel.None, game.ActivePanel);
            director.PressKeyForTest(ConsoleKey.P);
            Assert.Equal(CityPanel.Population, game.ActivePanel);
            director.PressKeyForTest(ConsoleKey.Escape);
            director.PressKeyForTest(ConsoleKey.S);
            Assert.Equal(CityPanel.Statistics, game.ActivePanel);
            director.PressKeyForTest(ConsoleKey.Escape);
            director.PressKeyForTest(ConsoleKey.G);
            Assert.Equal(CityPanel.Objectives, game.ActivePanel);
            director.PressKeyForTest(ConsoleKey.Escape);
            director.PressKeyForTest(ConsoleKey.I);
            Assert.Equal(CityPanel.InformationLayers, game.ActivePanel);
            director.PressKeyForTest(ConsoleKey.Escape);
            Assert.Equal(CityPanel.None, game.ActivePanel);

            Assert.True(game.SelectBuildingAt(12, 12));
            director.PressKeyForTest(ConsoleKey.H);
            Assert.False(house.Enabled);
            director.PressKeyForTest(ConsoleKey.H);
            Assert.True(house.Enabled);
            house.State = BuildingState.Damaged;
            director.PressKeyForTest(ConsoleKey.Y);
            Assert.Equal(BuildingState.Normal, house.State);
            director.PressKeyForTest(ConsoleKey.U);
            Assert.True(house.IsUpgrading);
            director.PressKeyForTest(ConsoleKey.X);
            Assert.Null(game.SelectedBuilding);
            Assert.Null(game.Buildings.GetAt(12, 12));

            game.CurrentSaveSlot = 2;
            director.PressKeyForTest(ConsoleKey.F5);
            Assert.True(File.Exists(Path.Combine(directory, "slot2.txt")));
            Assert.Contains(game.Notifications, n => n.Text.Contains("CITY SAVED"));
            float zoomBefore = game.Camera.Zoom;
            director.PressKeyForTest(ConsoleKey.Add);
            Assert.True(game.Camera.Zoom > zoomBefore);
            float zoomHigh = game.Camera.Zoom;
            director.PressKeyForTest(ConsoleKey.Subtract);
            Assert.True(game.Camera.Zoom < zoomHigh);
            director.PressKeyForTest(ConsoleKey.F11);

            // Held pan keys feed camera input and release stops it.
            director.PressKeyForTest(ConsoleKey.D);
            director.UpdateForTest(0.1f);
            Assert.True(game.PanInputX > 0.99f);
            director.ReleaseKeyForTest(ConsoleKey.D);
            director.UpdateForTest(0.1f);
            Assert.Equal(0f, game.PanInputX);
            director.PressKeyForTest(ConsoleKey.LeftArrow);
            director.UpdateForTest(0.1f);
            Assert.True(game.PanInputX < -0.99f);
            director.ReleaseKeyForTest(ConsoleKey.LeftArrow);
            director.UpdateForTest(0.1f);
            Assert.Equal(0f, game.PanInputX);
            Assert.False(game.ExitRequested);

            director.PressKeyForTest(ConsoleKey.Escape);
            Assert.Equal(CityScreen.Paused, game.Screen);
            director.PressKeyForTest(ConsoleKey.Escape);
            Assert.Equal(CityScreen.Playing, game.Screen);

            // Escape on main menu requests exit.
            game.ReturnToMenu();
            director.PressKeyForTest(ConsoleKey.Escape);
            Assert.True(game.ExitRequested);
        }

        /// <summary>
        /// Tests that embedded assets should contain complete validated bmp and wav set
        /// </summary>
        [Fact]
        public void EmbeddedAssets_ShouldContainCompleteValidatedBmpAndWavSet()
        {
            List<string> images = AllImageResources();
            Assert.Equal(133, images.Count);
            Assert.Equal(133, images.Distinct().Count());
            using Stream stream = typeof(CityGame).Assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            Assert.NotNull(stream);
            using ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read);
            Dictionary<string, ZipArchiveEntry> entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
            List<ZipArchiveEntry> files = new List<ZipArchiveEntry>();
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                if (string.IsNullOrEmpty(entry.Name))
                {
                    continue;
                }

                string name = entry.FullName.Replace('\\', '/');
                Assert.False(entries.ContainsKey(name), "Duplicate asset " + name);
                entries[name] = entry;
                files.Add(entry);
            }

            Assert.Equal(152, files.Count);
            Assert.Equal(133, files.Count(e => e.Name.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase)));
            Assert.Equal(19, files.Count(e => e.Name.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)));
            Assert.All(files, e => Assert.True(e.Length > 0, "Zero-byte asset: " + e.FullName));
            Assert.All(files, e => Assert.True(
                e.Name.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase) ||
                e.Name.EndsWith(".wav", StringComparison.OrdinalIgnoreCase),
                "Unexpected asset type: " + e.FullName));

            foreach (string resource in images)
            {
                ZipArchiveEntry entry = RequireAsset(entries, resource);
                using Stream imageStream = entry.Open();
                using BinaryReader reader = new BinaryReader(imageStream);
                Assert.Equal((byte)'B', reader.ReadByte());
                Assert.Equal((byte)'M', reader.ReadByte());
                int fileSize = reader.ReadInt32();
                Assert.Equal(0, reader.ReadInt16());
                Assert.Equal(0, reader.ReadInt16());
                int offset = reader.ReadInt32();
                int dibSize = reader.ReadInt32();
                int width = reader.ReadInt32();
                int height = reader.ReadInt32();
                short planes = reader.ReadInt16();
                short bpp = reader.ReadInt16();
                int compression = reader.ReadInt32();
                int imageSize = reader.ReadInt32();
                Assert.Equal(54, offset);
                Assert.Equal(40, dibSize);
                Assert.Equal(1, planes);
                Assert.Equal(32, bpp);
                Assert.Equal(0, compression);
                Assert.Equal(54 + width * height * 4, fileSize);
                Assert.Equal(width * height * 4, imageSize);
                Assert.Equal(fileSize, entry.Length);
                Assert.Equal(54L + width * height * 4L, entry.Length);
                AssertExpectedDimensions(resource, width, height);
            }

            AudioLibrary library = CityAudioCatalog.BuildLibrary();
            Assert.Equal(19, library.Count);
            foreach (string id in AudioIds)
            {
                Assert.True(library.TryGet(id, out AudioClip clip), "Missing clip " + id);
                ZipArchiveEntry entry = RequireAsset(entries, clip.Resource);
                using Stream audioStream = entry.Open();
                using BinaryReader reader = new BinaryReader(audioStream);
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
                Assert.True(dataSize > 0);
                Assert.Equal(0, dataSize % 2);
                Assert.Equal(entry.Length, 44L + dataSize);
                Assert.Equal(riffSize, entry.Length - 8);
            }

            Assert.Equal(152, entries.Count);
            Assert.All(images, r => RequireAsset(entries, r));
        }

        /// <summary>
        /// Requires the asset using the specified entries
        /// </summary>
        /// <param name="entries">The entries</param>
        /// <param name="resource">The resource</param>
        /// <returns>The entry</returns>
        private static ZipArchiveEntry RequireAsset(Dictionary<string, ZipArchiveEntry> entries, string resource)
        {
            Assert.False(string.IsNullOrWhiteSpace(resource));
            string normalized = resource.Replace('\\', '/');
            Assert.True(entries.ContainsKey(normalized), "Missing embedded asset: " + resource);
            ZipArchiveEntry entry = entries[normalized];
            Assert.True(entry.Length > 0, "Empty embedded asset: " + resource);
            return entry;
        }

        /// <summary>
        /// Asserts the expected dimensions using the specified resource
        /// </summary>
        /// <param name="resource">The resource</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        private static void AssertExpectedDimensions(string resource, int width, int height)
        {
            if (resource == "UI/bg_title.bmp")
            {
                Assert.Equal(960, width);
                Assert.Equal(540, height);
            }
            else if (resource == "UI/app.bmp")
            {
                Assert.Equal(64, width);
                Assert.Equal(64, height);
            }
            else if (resource.StartsWith("UI/icon_", StringComparison.Ordinal))
            {
                Assert.Equal(24, width);
                Assert.Equal(24, height);
            }
            else if (resource == "Effects/glow.bmp")
            {
                Assert.Equal(32, width);
                Assert.Equal(32, height);
            }
            else if (resource.StartsWith("Effects/", StringComparison.Ordinal))
            {
                Assert.Equal(64, width);
                Assert.Equal(32, height);
            }
            else if (resource.StartsWith("Buildings/", StringComparison.Ordinal))
            {
                Assert.Equal(96, width);
                Assert.Equal(128, height);
            }
            else if (resource.StartsWith("Vehicles/", StringComparison.Ordinal))
            {
                Assert.Equal(32, width);
                Assert.Equal(20, height);
            }
            else if (resource.StartsWith("Citizens/", StringComparison.Ordinal))
            {
                Assert.Equal(8, width);
                Assert.Equal(12, height);
            }
            else
            {
                Assert.Equal(64, width);
                Assert.Equal(32, height);
            }
        }
    }
}
