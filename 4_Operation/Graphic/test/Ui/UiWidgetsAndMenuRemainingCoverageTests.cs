using System;
using System.Reflection;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Core.Graphic.Test.Ui
{
    /// <summary>
    ///     Covers remaining interaction-state, ornament, selection and null-image branches of the
    ///     immediate-mode UI batch, widgets and menu.
    /// </summary>
    public class UiWidgetsAndMenuRemainingCoverageTests
    {
        private static void AssertContainsColor(UiBatch batch, Color color)
        {
            bool found = false;
            for (int i = 0; i < batch.Rects.Count; i++)
            {
                UiRect rect = batch.Rects[i];
                if (rect.Color.R == color.R && rect.Color.G == color.G &&
                    rect.Color.B == color.B && rect.Color.A == color.A)
                {
                    found = true;
                }
            }

            Assert.True(found, "Expected a queued rectangle with the requested color.");
        }

        /// <summary>
        ///     Verifies idle, hovered, disabled and ornate button states select their documented
        ///     palette entries and disabled labels use muted text.
        /// </summary>
        [Fact]
        public void Button_InteractionStatesAndDisabledLabel_SelectExpectedColors()
        {
            UiWidgetTheme theme = new UiWidgetTheme
            {
                Shape = UiWidgetShape.Sharp,
                ButtonFill = new Color(1, 2, 3, 255),
                ButtonHover = new Color(4, 5, 6, 255),
                ButtonSelected = new Color(7, 8, 9, 255),
                ButtonDisabled = new Color(10, 11, 12, 255),
                Border = new Color(13, 14, 15, 255),
                AccentSoft = new Color(16, 17, 18, 255),
                MutedText = new Color(19, 20, 21, 255),
                Text = new Color(22, 23, 24, 255),
                SelectedText = new Color(25, 26, 27, 255)
            };

            UiBatch idle = new UiBatch();
            UiWidgets.Button(idle, 0f, 0f, 100f, 30f, "Idle", selected: false, hovered: false, theme);
            AssertContainsColor(idle, theme.ButtonFill);
            UiText idleText = Assert.Single(idle.Texts);
            Assert.Equal(theme.Text.R, idleText.Color.R);
            Assert.Equal(theme.Text.G, idleText.Color.G);

            UiBatch hovered = new UiBatch();
            UiWidgets.Button(hovered, 0f, 0f, 100f, 30f, "Hover", selected: false, hovered: true, theme);
            AssertContainsColor(hovered, theme.ButtonHover);
            AssertContainsColor(hovered, theme.AccentSoft);

            UiBatch disabled = new UiBatch();
            UiWidgets.Button(disabled, 0f, 0f, 100f, 30f, "Off", selected: true, hovered: true, theme,
                1f, enabled: false);
            AssertContainsColor(disabled, theme.ButtonDisabled);
            UiText disabledText = Assert.Single(disabled.Texts);
            Assert.Equal("Off", disabledText.Text);
            Assert.Equal(theme.MutedText.R, disabledText.Color.R);
            Assert.Equal(theme.MutedText.G, disabledText.Color.G);
            Assert.Equal(theme.MutedText.B, disabledText.Color.B);

            UiWidgetTheme ornateTheme = new UiWidgetTheme
            {
                Shape = UiWidgetShape.Ornate,
                Border = new Color(31, 32, 33, 255),
                Accent = new Color(34, 35, 36, 255)
            };
            UiBatch ornate = new UiBatch();
            UiWidgets.Button(ornate, 0f, 0f, 100f, 30f, "Ornate", selected: false, hovered: false, ornateTheme);
            UiRect diamond = Assert.Single(ornate.Rects, rect => rect.X == 5f && rect.Y == 14f &&
                                                                rect.Width == 6f && rect.Height == 2f);
            Assert.Equal(ornateTheme.Border.R, diamond.Color.R);
            Assert.Equal(ornateTheme.Border.G, diamond.Color.G);
            Assert.Equal(ornateTheme.Border.B, diamond.Color.B);
        }

        /// <summary>
        ///     Verifies moving selection on a populated menu with no active selection starts from the
        ///     first item before applying the delta.
        /// </summary>
        [Fact]
        public void Menu_MoveSelectionWhenSelectionIsNegative_StartsFromFirstItem()
        {
            UiMenu menu = new UiMenu(new[] { "A", "B", "C" });
            FieldInfo selectedField = typeof(UiMenu).GetField("<SelectedIndex>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(selectedField);
            selectedField.SetValue(menu, -1);
            Assert.Equal(-1, menu.SelectedIndex);

            menu.MoveSelection(1);

            Assert.Equal(1, menu.SelectedIndex);
            Assert.Equal("B", menu.SelectedItem);
        }

        /// <summary>
        ///     Verifies background image queuing rejects null images for both default and explicit tints.
        /// </summary>
        [Fact]
        public void BackgroundImage_NullImageWithDefaultAndExplicitTint_QueuesNothing()
        {
            UiBatch batch = new UiBatch();
            batch.BackgroundImage(null, 0f, 0f, 10f, 10f);
            batch.BackgroundImage(null, 0f, 0f, 10f, 10f, new Color(255, 0, 0, 255));

            Assert.Empty(batch.Images);
            Assert.Equal(0, batch.Count);
        }
    }
}
