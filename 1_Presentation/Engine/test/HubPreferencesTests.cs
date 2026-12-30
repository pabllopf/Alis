using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Hub;
using Alis.App.Engine.Hub.Sections;
using Alis.Core.Graphic.Backends;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>Tests for the functional, persisted Hub preferences section.</summary>
    public class HubPreferencesTests
    {
        /// <summary>
        /// The memory preferences backend class
        /// </summary>
        /// <seealso cref="ISaveStorageBackend"/>
        private sealed class MemoryPreferencesBackend : ISaveStorageBackend
        {
            /// <summary>
            /// The dictionary
            /// </summary>
            private readonly Dictionary<string, string> _values = new Dictionary<string, string>();

            /// <summary>
            /// Tries the read using the specified key
            /// </summary>
            /// <param name="key">The key</param>
            /// <param name="value">The value</param>
            /// <param name="error">The error</param>
            /// <returns>The bool</returns>
            public bool TryRead(string key, out string value, out string error)
            {
                error = string.Empty;
                if (_values.TryGetValue(key, out value))
                {
                    return true;
                }

                value = null;
                error = "Save file not found: " + key;
                return false;
            }

            /// <summary>
            /// Tries the write using the specified key
            /// </summary>
            /// <param name="key">The key</param>
            /// <param name="value">The value</param>
            /// <param name="error">The error</param>
            /// <returns>The bool</returns>
            public bool TryWrite(string key, string value, out string error)
            {
                _values[key] = value;
                error = string.Empty;
                return true;
            }

            /// <summary>
            /// Tries the delete using the specified key
            /// </summary>
            /// <param name="key">The key</param>
            /// <param name="error">The error</param>
            /// <returns>The bool</returns>
            public bool TryDelete(string key, out string error)
            {
                _values.Remove(key);
                error = string.Empty;
                return true;
            }
        }

        /// <summary>
        /// Tests that preferences load from storage, apply to runtime services, persist changes and reset.
        /// </summary>
        [Fact]
        public void PreferencesSection_LoadsAppliesPersistsAndResets()
        {
            SpaceWork spaceWork = new SpaceWork();
            ScenePreferences previous = new ScenePreferences();
            EngineRuntimeSettings.Capture(previous);
            bool previousShowGrid = spaceWork.Editor.ShowGrid;
            ScenePreferencesStore store = new ScenePreferencesStore(new MemoryPreferencesBackend());
            Assert.True(store.Save(new ScenePreferences
            {
                LanguageCode = "es",
                UiScale = 1.25f,
                MasterVolume = 0.42f,
                MusicVolume = 0.65f,
                GraphicsQuality = "Low",
                RenderScale = 0.8f,
                TargetFps = 90,
                ShowGrid = false
            }, out string seedError), seedError);

            PreferencesSection section = new PreferencesSection(spaceWork, store);
            try
            {
                section.OnInit();
                Assert.Equal("es", section.Preferences.LanguageCode);
                Assert.Equal(1.25f, section.Preferences.UiScale, 3);
                Assert.Equal(0.42f, section.Preferences.MasterVolume, 3);
                Assert.Equal(90, section.Preferences.TargetFps);
                Assert.False(section.Preferences.ShowGrid);

                section.Preferences.UiScale = 1.1f;
                section.Preferences.MasterVolume = 0.25f;
                section.Preferences.MusicVolume = 0.35f;
                section.Preferences.GraphicsQuality = "Medium";
                section.Preferences.ShowGrid = false;
                spaceWork.Editor.ShowGrid = true;
                Assert.True(section.ApplyAndSave(false));
                Assert.False(section.StatusIsError);
                Assert.Equal(1.1f, EngineRuntimeSettings.UiScale, 3);
                Assert.Equal(0.25f, EngineRuntimeSettings.Audio.MasterVolume, 3);
                Assert.Equal(0.35f, EngineRuntimeSettings.Audio.MusicVolume, 3);
                Assert.Equal(GraphicsQualityPreset.Medium, EngineRuntimeSettings.Graphics.Quality);
                Assert.False(spaceWork.Editor.ShowGrid);

                Assert.True(store.TryLoad(out ScenePreferences persisted, out string loadError), loadError);
                Assert.Equal(1.1f, persisted.UiScale, 3);
                Assert.Equal(0.25f, persisted.MasterVolume, 3);
                Assert.Equal("Medium", persisted.GraphicsQuality);
                Assert.False(persisted.ShowGrid);

                section.ResetToDefaults();
                Assert.False(section.StatusIsError);
                Assert.True(store.TryLoad(out ScenePreferences defaults, out string resetError), resetError);
                Assert.Equal(1f, defaults.UiScale, 3);
                Assert.Equal(1f, defaults.MasterVolume, 3);
                Assert.Equal("High", defaults.GraphicsQuality);
                Assert.True(defaults.ShowGrid);
                Assert.Equal(1f, EngineRuntimeSettings.UiScale, 3);
                Assert.True(spaceWork.Editor.ShowGrid);
            }
            finally
            {
                section.OnDestroy();
                spaceWork.Editor.ShowGrid = previousShowGrid;
                EngineRuntimeSettings.Apply(previous);
            }
        }

        /// <summary>
        /// Tests that selecting preferences opens the dedicated Hub section instead of a placeholder modal.
        /// </summary>
        [Fact]
        public void HubWindow_SelectsPreferencesSectionAndClampsRange()
        {
            SpaceWork spaceWork = new SpaceWork();
            Assert.NotNull(spaceWork.HubWindow.PreferencesSection);
            spaceWork.HubWindow.RequestPreferences();
            Assert.Equal(4, spaceWork.HubWindow.SelectedSection);
            spaceWork.HubWindow.SelectSection(99);
            Assert.Equal(4, spaceWork.HubWindow.SelectedSection);
            spaceWork.HubWindow.SelectSection(-5);
            Assert.Equal(0, spaceWork.HubWindow.SelectedSection);
        }

        /// <summary>
        /// Tests that every preferences tab renders without exceptions or empty draw data.
        /// </summary>
        [NativeImGuiFact]
        public void PreferencesSection_RendersAllTabs()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            ScenePreferencesStore store = new ScenePreferencesStore(new MemoryPreferencesBackend());
            PreferencesSection section = new PreferencesSection(spaceWork, store);
            try
            {
                section.OnInit();
                for (int tab = 0; tab < 4; tab++)
                {
                    section.SelectTab(tab);
                    Assert.Equal(tab, section.ActiveTab);
                    ImDrawData drawData = session.RenderWindow(() =>
                    {
                        ImGui.Begin("PreferencesTest");
                        section.OnRender(1f);
                        ImGui.End();
                    });
                    Assert.True(drawData.Valid != 0);
                    Assert.True(drawData.TotalVtxCount > 0);
                }
            }
            finally
            {
                section.OnDestroy();
            }
        }

        /// <summary>
        /// Tests that the Hub shell renders all five sections including Preferences.
        /// </summary>
        [NativeImGuiFact]
        public void HubWindow_RendersPreferencesSectionInShell()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            HubWindow window = spaceWork.HubWindow;
            window.OnInit();
            try
            {
                window.SelectSection(4);
                ImDrawData drawData = session.RenderWindow(() => window.OnRender(1f));
                Assert.True(drawData.Valid != 0);
                Assert.True(drawData.TotalVtxCount > 0);
            }
            finally
            {
                window.OnDestroy();
            }
        }
    }
}
