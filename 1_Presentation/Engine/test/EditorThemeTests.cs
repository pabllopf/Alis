using Alis.App.Engine.Editor;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Verifies the central editor theme tokens and their application to ImGui.
    /// </summary>
    public class EditorThemeTests
    {
        /// <summary>
        ///     Applying the theme sets the compact dark surfaces, blue accent and status colours.
        /// </summary>
        [Fact]
        public void Apply_SetsCorePaletteAndCompactGeometry()
        {
            ImGuiStyle style = default;

            EditorTheme.Apply(ref style);

            Assert.Equal(EditorTheme.Panel, style[(int) ImGuiCol.WindowBg]);
            Assert.Equal(EditorTheme.Background, style[(int) ImGuiCol.MenuBarBg]);
            Assert.Equal(EditorTheme.Surface, style[(int) ImGuiCol.Button]);
            Assert.Equal(EditorTheme.Selection, style[(int) ImGuiCol.HeaderActive]);
            Assert.Equal(EditorTheme.Accent, style[(int) ImGuiCol.CheckMark]);
            Assert.Equal(EditorTheme.Accent, style[(int) ImGuiCol.DragDropTarget]);
            Assert.Equal(EditorTheme.Canvas, style[(int) ImGuiCol.DockingEmptyBg]);
            Assert.Equal(EditorTheme.PanelAlt, style[(int) ImGuiCol.TabActive]);
            Assert.Equal(0f, style.WindowRounding);
            Assert.Equal(4f, style.FrameRounding);
            Assert.Equal(6f, style.PopupRounding);
            Assert.Equal(1f, style.FrameBorderSize);
            Assert.Equal(new Vector2F(8f, 6f), style.WindowPadding);
            Assert.Equal(new Vector2F(8f, 6f), style.FramePadding);
            Assert.Equal(0.5f, style.DisabledAlpha);
        }

        /// <summary>
        ///     Surface hierarchy moves from darkest chrome to raised panels without losing text contrast.
        /// </summary>
        [Fact]
        public void Palette_MaintainsDarkSurfaceHierarchyAndReadableText()
        {
            Assert.True(Luminance(EditorTheme.Background) < Luminance(EditorTheme.Panel));
            Assert.True(Luminance(EditorTheme.Panel) < Luminance(EditorTheme.PanelAlt));
            Assert.True(Luminance(EditorTheme.PanelAlt) < Luminance(EditorTheme.SurfaceHover));
            Assert.True(Luminance(EditorTheme.TextPrimary) > Luminance(EditorTheme.TextSecondary));
            Assert.True(Luminance(EditorTheme.TextSecondary) > Luminance(EditorTheme.TextMuted));
            Assert.True(Luminance(EditorTheme.TextMuted) > Luminance(EditorTheme.TextDisabled));
            Assert.True(Luminance(EditorTheme.TextPrimary) > Luminance(EditorTheme.Panel) * 4f);
        }

        /// <summary>
        ///     The theme defines distinct semantic colours for statuses and asset families.
        /// </summary>
        [Fact]
        public void SemanticColors_AreDistinctAcrossStatusesAndAssetFamilies()
        {
            Assert.NotEqual(EditorTheme.Success, EditorTheme.Warning);
            Assert.NotEqual(EditorTheme.Warning, EditorTheme.Error);
            Assert.NotEqual(EditorTheme.Error, EditorTheme.Accent);
            Assert.NotEqual(EditorTheme.Cyan, EditorTheme.Pink);
            Assert.NotEqual(EditorTheme.Purple, EditorTheme.Orange);
            Assert.Equal(EditorTheme.Error, EditorIcons.ColorFor(EditorIconKind.Error));
            Assert.Equal(EditorTheme.Success, EditorIcons.ColorFor(EditorIconKind.Play));
            Assert.Equal(EditorTheme.Warning, EditorIcons.ColorFor(EditorIconKind.Warning));
            Assert.Equal(EditorTheme.Cyan, EditorIcons.ColorFor(EditorIconKind.Image));
            Assert.Equal(EditorTheme.Purple, EditorIcons.ColorFor(EditorIconKind.Code));
            Assert.Equal(EditorTheme.FolderIcon, EditorIcons.ColorFor(EditorIconKind.Folder));
            Assert.Equal(EditorTheme.Gold, EditorIcons.ColorFor(EditorIconKind.Font));
        }

        /// <summary>
        ///     Typography and toolbar metrics are fixed positive values used by the editor chrome.
        /// </summary>
        [Fact]
        public void TypographyAndMetrics_UseCompactEditorScale()
        {
            Assert.Equal("Engine_JetBrainsMonoNL-Regular.ttf", EditorTheme.FontRegularResource);
            Assert.Equal("Engine_JetBrainsMono-Bold.ttf", EditorTheme.FontBoldResource);
            Assert.True(EditorTheme.FontBodySize >= 12);
            Assert.True(EditorTheme.FontCaptionSize < EditorTheme.FontBodySize);
            Assert.True(EditorTheme.FontDisplaySize > EditorTheme.FontHeadingSize);
            Assert.True(EditorTheme.FontHeadingSize > EditorTheme.FontBodySize);
            Assert.Equal(40f, EditorTheme.ToolStripWidth);
            Assert.Equal(32f, EditorTheme.ToolButtonSize);
            Assert.Equal(26f, EditorTheme.StatusBarHeight);
        }

        /// <summary>
        ///     Scene toolbar buttons keep the default style when idle and use distinct engine
        ///     accent states while pressed or toggled on.
        /// </summary>
        [Fact]
        public void SceneToolbarButtons_UseEngineAccentOnlyForPressedAndActiveStates()
        {
            Assert.Equal(EditorTheme.Accent, EditorUi.GetSceneToolbarPressedColor(false));
            Assert.Equal(EditorTheme.AccentPressed, EditorUi.GetSceneToolbarPressedColor(true));
            Assert.NotEqual(EditorTheme.Surface, EditorUi.GetSceneToolbarPressedColor(false));
            Assert.NotEqual(EditorTheme.Accent, EditorUi.GetSceneToolbarPressedColor(true));
        }

        /// <summary>
        ///     Alpha helper keeps RGB channels intact and replaces only the alpha channel.
        /// </summary>
        [Fact]
        public void WithAlpha_PreservesRgbAndReplacesAlpha()
        {
            Vector4F original = new Vector4F(0.2f, 0.4f, 0.6f, 1f);
            Vector4F faded = EditorTheme.WithAlpha(original, 0.25f);

            Assert.Equal(original.X, faded.X);
            Assert.Equal(original.Y, faded.Y);
            Assert.Equal(original.Z, faded.Z);
            Assert.Equal(0.25f, faded.W);
        }

        /// <summary>
        /// Luminances the color
        /// </summary>
        /// <param name="color">The color</param>
        /// <returns>The float</returns>
        private static float Luminance(Vector4F color)
        {
            return (color.X * 0.2126f) + (color.Y * 0.7152f) + (color.Z * 0.0722f);
        }
    }
}
