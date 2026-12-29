using System;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>
    ///     Verifies full ImGui style serialization/applying, built-in themes and the cross-project
    ///     saved style library.
    /// </summary>
    public class EditorStylePersonalizationTests
    {
        /// <summary>Every ImGui style variable and color survives profile JSON round-tripping.</summary>
        [Fact]
        public void StyleProfile_RoundTripsAllFieldsAndColors()
        {
            EditorStyleProfile profile = EditorTheme.CreateDefaultStyleProfile();
            profile.Name = "Full Snapshot";
            profile.BasePreset = "Nord";
            profile.Alpha = 0.9f;
            profile.DisabledAlpha = 0.4f;
            profile.WindowPadding = new Vector2F(11f, 7f);
            profile.WindowRounding = 5f;
            profile.WindowBorderSize = 2f;
            profile.WindowMinSize = new Vector2F(64f, 48f);
            profile.WindowTitleAlign = new Vector2F(0.25f, 0.75f);
            profile.WindowMenuButtonPosition = ImGuiDir.Left;
            profile.ChildRounding = 6f;
            profile.ChildBorderSize = 3f;
            profile.PopupRounding = 7f;
            profile.PopupBorderSize = 4f;
            profile.FramePadding = new Vector2F(13f, 9f);
            profile.FrameRounding = 8f;
            profile.FrameBorderSize = 5f;
            profile.ItemSpacing = new Vector2F(9f, 6f);
            profile.ItemInnerSpacing = new Vector2F(5f, 3f);
            profile.CellPadding = new Vector2F(10f, 8f);
            profile.TouchExtraPadding = new Vector2F(2f, 3f);
            profile.IndentSpacing = 22f;
            profile.ColumnsMinSpacing = 9f;
            profile.ScrollbarSize = 15f;
            profile.ScrollbarRounding = 9f;
            profile.GrabMinSize = 14f;
            profile.GrabRounding = 10f;
            profile.LogSliderDeadzone = 5f;
            profile.TabRounding = 11f;
            profile.TabBorderSize = 2f;
            profile.TabMinWidthForCloseButton = 30f;
            profile.ColorButtonPosition = ImGuiDir.Right;
            profile.ButtonTextAlign = new Vector2F(0.4f, 0.6f);
            profile.SelectableTextAlign = new Vector2F(0.1f, 0.9f);
            profile.DisplayWindowPadding = new Vector2F(12f, 14f);
            profile.DisplaySafeAreaPadding = new Vector2F(4f, 5f);
            profile.MouseCursorScale = 1.5f;
            profile.AntiAliasedLines = 0;
            profile.AntiAliasedLinesUseTex = 0;
            profile.AntiAliasedFill = 0;
            profile.CurveTessellationTol = 2.5f;
            profile.CircleTessellationMaxError = 0.45f;
            for (int i = 0; i < EditorStyleProfile.ColorCount; i++)
            {
                profile.Colors[i] = new Vector4F(i / 100f, (i * 2 % 100) / 100f, (i * 3 % 100) / 100f,
                    ((i * 5) % 100) / 100f);
            }

            string json = profile.ToJson();
            Assert.True(EditorStyleProfile.TryParse(json, out EditorStyleProfile restored, out string error), error);

            Assert.Equal("Full Snapshot", restored.Name);
            Assert.Equal("Nord", restored.BasePreset);
            Assert.Equal(0.9f, restored.Alpha, 5);
            Assert.Equal(0.4f, restored.DisabledAlpha, 5);
            Assert.Equal(new Vector2F(11f, 7f), restored.WindowPadding);
            Assert.Equal(5f, restored.WindowRounding, 5);
            Assert.Equal(2f, restored.WindowBorderSize, 5);
            Assert.Equal(new Vector2F(64f, 48f), restored.WindowMinSize);
            Assert.Equal(new Vector2F(0.25f, 0.75f), restored.WindowTitleAlign);
            Assert.Equal(ImGuiDir.Left, restored.WindowMenuButtonPosition);
            Assert.Equal(6f, restored.ChildRounding, 5);
            Assert.Equal(3f, restored.ChildBorderSize, 5);
            Assert.Equal(7f, restored.PopupRounding, 5);
            Assert.Equal(4f, restored.PopupBorderSize, 5);
            Assert.Equal(new Vector2F(13f, 9f), restored.FramePadding);
            Assert.Equal(8f, restored.FrameRounding, 5);
            Assert.Equal(5f, restored.FrameBorderSize, 5);
            Assert.Equal(new Vector2F(9f, 6f), restored.ItemSpacing);
            Assert.Equal(new Vector2F(5f, 3f), restored.ItemInnerSpacing);
            Assert.Equal(new Vector2F(10f, 8f), restored.CellPadding);
            Assert.Equal(new Vector2F(2f, 3f), restored.TouchExtraPadding);
            Assert.Equal(22f, restored.IndentSpacing, 5);
            Assert.Equal(9f, restored.ColumnsMinSpacing, 5);
            Assert.Equal(15f, restored.ScrollbarSize, 5);
            Assert.Equal(9f, restored.ScrollbarRounding, 5);
            Assert.Equal(14f, restored.GrabMinSize, 5);
            Assert.Equal(10f, restored.GrabRounding, 5);
            Assert.Equal(5f, restored.LogSliderDeadzone, 5);
            Assert.Equal(11f, restored.TabRounding, 5);
            Assert.Equal(2f, restored.TabBorderSize, 5);
            Assert.Equal(30f, restored.TabMinWidthForCloseButton, 5);
            Assert.Equal(ImGuiDir.Right, restored.ColorButtonPosition);
            Assert.Equal(new Vector2F(0.4f, 0.6f), restored.ButtonTextAlign);
            Assert.Equal(new Vector2F(0.1f, 0.9f), restored.SelectableTextAlign);
            Assert.Equal(new Vector2F(12f, 14f), restored.DisplayWindowPadding);
            Assert.Equal(new Vector2F(4f, 5f), restored.DisplaySafeAreaPadding);
            Assert.Equal(1.5f, restored.MouseCursorScale, 5);
            Assert.Equal(0, restored.AntiAliasedLines);
            Assert.Equal(0, restored.AntiAliasedLinesUseTex);
            Assert.Equal(0, restored.AntiAliasedFill);
            Assert.Equal(2.5f, restored.CurveTessellationTol, 5);
            Assert.Equal(0.45f, restored.CircleTessellationMaxError, 5);
            for (int i = 0; i < EditorStyleProfile.ColorCount; i++)
            {
                Assert.Equal(profile.Colors[i].X, restored.Colors[i].X, 2);
                Assert.Equal(profile.Colors[i].Y, restored.Colors[i].Y, 2);
                Assert.Equal(profile.Colors[i].Z, restored.Colors[i].Z, 2);
                Assert.Equal(profile.Colors[i].W, restored.Colors[i].W, 2);
            }

            Assert.False(EditorStyleProfile.TryParse("{", out _, out error));
            Assert.False(EditorStyleProfile.TryParse("{\"schemaVersion\":99}", out _, out error));
        }

        /// <summary>A full style profile overrides the derived ImGui style and tracks palette/geometry changes.</summary>
        [Fact]
        public void StyleProfile_AppliesOverridesAndSyncsPaletteAndGeometry()
        {
            ScenePreferences prefs = new ScenePreferences();
            try
            {
                EditorStyleProfile profile = EditorTheme.CreateDefaultStyleProfile();
                profile.Name = "Test Override";
                profile.FramePadding = new Vector2F(14f, 8f);
                profile.WindowRounding = 12f;
                profile.Colors[(int) ImGuiCol.WindowBg] = new Vector4F(0.1f, 0.2f, 0.3f, 1f);
                profile.Colors[(int) ImGuiCol.CheckMark] = new Vector4F(0.4f, 0.5f, 0.6f, 1f);
                EditorTheme.SetStyleProfile(prefs, profile);
                Assert.Equal("Custom", prefs.ThemePreset);
                Assert.False(string.IsNullOrWhiteSpace(prefs.ImGuiStyleOverridesJson));

                ImGuiStyle style = default;
                EditorTheme.Apply(ref style);
                Assert.Equal(new Vector2F(14f, 8f), style.FramePadding);
                Assert.Equal(12f, style.WindowRounding);
                Assert.Equal(0.1f, style[(int) ImGuiCol.WindowBg].X, 2);
                Assert.Equal(0.2f, style[(int) ImGuiCol.WindowBg].Y, 2);
                Assert.Equal(0.3f, style[(int) ImGuiCol.WindowBg].Z, 2);

                prefs.AccentColor = "#112233";
                EditorTheme.ApplyPreferences(prefs);
                EditorTheme.SyncStyleProfilePalette(prefs);
                Assert.Equal(new Vector4F(0x11 / 255f, 0x22 / 255f, 0x33 / 255f, 1f),
                    EditorTheme.Accent);
                Assert.True(EditorStyleProfile.TryParse(prefs.ImGuiStyleOverridesJson, out EditorStyleProfile synced,
                    out string error), error);
                Assert.Equal(0x11, (int) MathF.Round(synced.Colors[(int) ImGuiCol.CheckMark].X * 255f));
                Assert.Equal(0x22, (int) MathF.Round(synced.Colors[(int) ImGuiCol.CheckMark].Y * 255f));
                Assert.Equal(0x33, (int) MathF.Round(synced.Colors[(int) ImGuiCol.CheckMark].Z * 255f));
                Assert.Equal(12f, synced.WindowRounding, 5);
                Assert.Equal(new Vector2F(14f, 8f), synced.FramePadding);

                prefs.CornerRadius = 9;
                prefs.CompactDensity = true;
                EditorTheme.ApplyPreferences(prefs);
                EditorTheme.SyncStyleProfileGeometry(prefs);
                Assert.True(EditorStyleProfile.TryParse(prefs.ImGuiStyleOverridesJson, out EditorStyleProfile geometry,
                    out error), error);
                Assert.Equal(9f, geometry.FrameRounding, 5);
                Assert.Equal(9f, geometry.TabRounding, 5);
                Assert.Equal(new Vector2F(6f, 4f), geometry.FramePadding);
                Assert.Equal(new Vector2F(6f, 3f), geometry.ItemSpacing);

                EditorTheme.ClearStyleProfile(prefs);
                Assert.Equal(string.Empty, prefs.ImGuiStyleOverridesJson);
                Assert.False(EditorTheme.HasStyleOverrides);
            }
            finally
            {
                ScenePreferences defaults = new ScenePreferences();
                EditorTheme.ApplyPreferences(defaults);
            }
        }

        /// <summary>Saved styles live in a user library shared across projects and restore all settings.</summary>
        [Fact]
        public void StyleLibrary_PersistsNamedStylesAcrossProjects()
        {
            MemorySaveStorageBackend backend = new MemorySaveStorageBackend();
            EditorStyleLibraryStore store = new EditorStyleLibraryStore(backend);
            ScenePreferences projectA = new ScenePreferences
            {
                ThemePreset = "Custom",
                AccentColor = "#AA5500",
                BackgroundColor = "#101010",
                PanelColor = "#202020",
                PanelAltColor = "#303030",
                CanvasColor = "#050505",
                TextColor = "#F0E0D0",
                SelectionColor = "#442200",
                SuccessColor = "#00AA00",
                WarningColor = "#AAAA00",
                ErrorColor = "#AA0000",
                SyntaxKeywordColor = "#FF8800",
                SyntaxTypeColor = "#88FF00",
                SyntaxMethodColor = "#0088FF",
                SyntaxStringColor = "#FFFF00",
                SyntaxNumberColor = "#FF00FF",
                SyntaxCommentColor = "#777777",
                SyntaxPreprocessorColor = "#00FFFF",
                CornerRadius = 10,
                CompactDensity = true
            };
            EditorStyleProfile profile = EditorTheme.CreateDefaultStyleProfile();
            profile.FrameRounding = 10f;
            profile.WindowPadding = new Vector2F(12f, 9f);
            profile.Colors[(int) ImGuiCol.WindowBg] = new Vector4F(0.12f, 0.12f, 0.12f, 1f);
            EditorTheme.SetStyleProfile(projectA, profile);

            EditorStylePreset saved = EditorStylePreset.Capture("Studio Amber", projectA);
            EditorStyleLibrary library = new EditorStyleLibrary();
            library.Upsert(saved);
            Assert.True(store.Save(library, out string error), error);
            Assert.NotNull(EditorStyleLibraryStore.CreateDefaultBackend());

            EditorStyleLibraryStore reloadedStore = new EditorStyleLibraryStore(backend);
            Assert.True(reloadedStore.TryLoad(out EditorStyleLibrary reloaded, out error), error);
            EditorStylePreset found = reloaded.Find("studio amber");
            Assert.NotNull(found);

            ScenePreferences projectB = new ScenePreferences();
            found.ApplyTo(projectB);
            Assert.Equal("Custom", projectB.ThemePreset);
            Assert.Equal("Studio Amber", projectB.ActiveStyleName);
            Assert.Equal("#AA5500", projectB.AccentColor);
            Assert.Equal("#101010", projectB.BackgroundColor);
            Assert.Equal("#F0E0D0", projectB.TextColor);
            Assert.Equal("#00FFFF", projectB.SyntaxPreprocessorColor);
            Assert.Equal(10, projectB.CornerRadius);
            Assert.True(projectB.CompactDensity);

            string codecJson = ScenePreferencesCodec.Serialize(projectB);
            Assert.True(ScenePreferencesCodec.TryDeserialize(codecJson, out ScenePreferences restored, out error),
                error);
            Assert.Equal("Studio Amber", restored.ActiveStyleName);
            Assert.Equal("Custom", restored.ThemePreset);
            EditorTheme.ApplyPreferences(restored);
            ImGuiStyle style = default;
            EditorTheme.Apply(ref style);
            Assert.Equal(10f, style.FrameRounding);
            Assert.Equal(new Vector2F(12f, 9f), style.WindowPadding);
            Assert.Equal(0.12f, style[(int) ImGuiCol.WindowBg].X, 2);

            Assert.True(reloaded.Remove("Studio Amber"));
            Assert.Empty(reloaded.Styles);
            Assert.NotNull(reloadedStore.LoadOrDefault(out _));
            Assert.True(EditorStyleLibraryCodec.TryDeserialize("{}", out EditorStyleLibrary empty, out _));
            Assert.Empty(empty.Styles);
            Assert.False(EditorStyleLibraryCodec.TryDeserialize("{", out _, out error));
            Assert.Throws<ArgumentNullException>(() => new EditorStyleLibraryStore(null));

            ScenePreferences defaults = new ScenePreferences();
            EditorTheme.ApplyPreferences(defaults);
        }

        /// <summary>Built-in presets include the expanded theme set and clear old overrides.</summary>
        [Fact]
        public void BuiltInPresets_IncludeExpandedThemesAndResetOverrides()
        {
            Assert.True(EditorTheme.BuiltInPresetNames.Length >= 12);
            Assert.True(ScenePreferences.IsKnownThemePreset("Dracula"));
            Assert.True(ScenePreferences.IsKnownThemePreset("SolarizedLight"));
            Assert.False(ScenePreferences.IsKnownThemePreset("NotATheme"));

            ScenePreferences prefs = new ScenePreferences();
            try
            {
                EditorTheme.SetStyleProfile(prefs, EditorTheme.CreateDefaultStyleProfile());
                Assert.False(string.IsNullOrWhiteSpace(prefs.ImGuiStyleOverridesJson));
                EditorTheme.ApplyPresetToPreferences(prefs, "Dracula");
                Assert.Equal("Dracula", prefs.ThemePreset);
                Assert.Equal(string.Empty, prefs.ActiveStyleName);
                Assert.Equal(string.Empty, prefs.ImGuiStyleOverridesJson);
                Assert.Equal("#BD93F9", prefs.AccentColor);
                EditorTheme.ApplyPresetToPreferences(prefs, "SolarizedLight");
                Assert.Equal("SolarizedLight", prefs.ThemePreset);
                Assert.Equal("#FDF6E3", prefs.BackgroundColor);
                EditorTheme.ApplyPresetToPreferences(prefs, "Custom");
                Assert.Equal("Custom", prefs.ThemePreset);
            }
            finally
            {
                ScenePreferences defaults = new ScenePreferences();
                EditorTheme.ApplyPreferences(defaults);
            }
        }
    }
}
