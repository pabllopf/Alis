using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Core.Graphic.Test.Ui
{
    /// <summary>
    ///     Covers guard clauses, shape frames, interaction states, clamping, optional
    ///     labels/colors and theme cloning for <see cref="UiWidgets" />.
    /// </summary>
    public class UiWidgetsCoverageTests
    {
        private static readonly UiWidgetShape[] Shapes =
        {
            UiWidgetShape.Sharp, UiWidgetShape.CutCorner, UiWidgetShape.Beveled,
            UiWidgetShape.Pixel, UiWidgetShape.Ornate
        };

        /// <summary>
        ///     Verifies null and non-positive size guards queue no geometry for every widget.
        /// </summary>
        [Fact]
        public void Widgets_WithNullOrInvalidInputs_QueueNothing()
        {
            UiBatch batch = new UiBatch();
            UiWidgetTheme theme = new UiWidgetTheme();

            UiWidgets.Panel(null, 0, 0, 10, 10, theme);
            UiWidgets.Panel(batch, 0, 0, 10, 10, null);
            UiWidgets.Panel(batch, 0, 0, 0, 10, theme);
            UiWidgets.Panel(batch, 0, 0, 10, -1, theme);

            UiWidgets.Button(null, 0, 0, 10, 10, "x", false, false, theme);
            UiWidgets.Button(batch, 0, 0, 10, 10, "x", false, false, null);
            UiWidgets.Button(batch, 0, 0, 0, 10, "x", false, false, theme);
            UiWidgets.Button(batch, 0, 0, 10, 0, "x", false, false, theme);

            UiWidgets.Slider(null, 0, 0, 10, "l", 0, "v", theme, false);
            UiWidgets.Slider(batch, 0, 0, 10, "l", 0, "v", null, false);
            UiWidgets.Slider(batch, 0, 0, 0, "l", 0, "v", theme, false);

            UiWidgets.Toggle(null, 0, 0, 10, 10, "l", false, false, theme);
            UiWidgets.Toggle(batch, 0, 0, 10, 10, "l", false, false, null);
            UiWidgets.Toggle(batch, 0, 0, 0, 10, "l", false, false, theme);
            UiWidgets.Toggle(batch, 0, 0, 10, -1, "l", false, false, theme);

            UiWidgets.ProgressBar(null, 0, 0, 10, 10, 0.5f, Color.White, theme);
            UiWidgets.ProgressBar(batch, 0, 0, 10, 10, 0.5f, Color.White, null);
            UiWidgets.ProgressBar(batch, 0, 0, 0, 10, 0.5f, Color.White, theme);
            UiWidgets.ProgressBar(batch, 0, 0, 10, 0, 0.5f, Color.White, theme);

            UiWidgets.Chip(null, 0, 0, 10, 10, "l", theme);
            UiWidgets.Chip(batch, 0, 0, 10, 10, "l", null);
            UiWidgets.Chip(batch, 0, 0, -1, 10, "l", theme);
            UiWidgets.Chip(batch, 0, 0, 10, 0, "l", theme);

            UiWidgets.ModalScrim(null, 10, 10);
            UiWidgets.ModalScrim(batch, 0, 10);
            UiWidgets.ModalScrim(batch, 10, -1);

            Assert.Empty(batch.Rects);
            Assert.Empty(batch.Lines);
            Assert.Empty(batch.Texts);
        }

        /// <summary>
        ///     Verifies all panel shapes, modal shadows and selected frame paths.
        /// </summary>
        [Fact]
        public void Panel_ShapesAndFlags_QueueExpectedGeometry()
        {
            foreach (UiWidgetShape shape in Shapes)
            {
                UiWidgetTheme theme = new UiWidgetTheme { Shape = shape };
                UiBatch batch = new UiBatch();
                UiWidgets.Panel(batch, 10, 20, 12, 10, theme, selected: false, modal: true);
                Assert.NotEmpty(batch.Rects);
                Assert.Empty(batch.Texts);
                Assert.True(batch.Rects.Count + batch.Lines.Count > 0);
            }

            UiBatch sharp = new UiBatch();
            UiWidgets.Panel(sharp, 0, 0, 100, 60, new UiWidgetTheme { Shape = UiWidgetShape.Sharp },
                selected: false, modal: false);
            Assert.Contains(sharp.Rects, rect => rect.Width == 98f && rect.Height == 1f);
        }

        /// <summary>
        ///     Verifies button shapes, disabled/hover/selected fills, empty labels and scale clamping.
        /// </summary>
        [Fact]
        public void Button_ShapesAndStates_QueueExpectedGeometryAndText()
        {
            foreach (UiWidgetShape shape in Shapes)
            {
                UiWidgetTheme theme = new UiWidgetTheme { Shape = shape };
                UiBatch batch = new UiBatch();
                UiWidgets.Button(batch, 0, 0, 80, 30, "label", selected: true, hovered: true, theme, 0.1f);
                Assert.NotEmpty(batch.Rects);
                UiText text = Assert.Single(batch.Texts);
                Assert.Equal("label", text.Text);
                Assert.Equal(0.65f, text.Scale, 4);
                Assert.True(batch.Lines.Count + batch.Rects.Count >= 4);
            }

            UiBatch disabled = new UiBatch();
            UiWidgetTheme disabledTheme = new UiWidgetTheme();
            UiWidgets.Button(disabled, 0, 0, 100, 30, null, selected: true, hovered: true, disabledTheme,
                1.0f, enabled: false);
            Assert.Empty(disabled.Texts);
            Assert.Contains(disabled.Rects, rect => rect.Color.R == disabledTheme.ButtonDisabled.R &&
                                                    rect.Color.G == disabledTheme.ButtonDisabled.G &&
                                                    rect.Color.B == disabledTheme.ButtonDisabled.B);

            UiBatch hovered = new UiBatch();
            UiWidgets.Button(hovered, 0, 0, 100, 30, string.Empty, selected: false, hovered: true,
                new UiWidgetTheme { Shape = UiWidgetShape.CutCorner }, 1.0f, enabled: true);
            Assert.Empty(hovered.Texts);
            Assert.NotEmpty(hovered.Lines);

            UiBatch selectedCut = new UiBatch();
            UiWidgets.Button(selectedCut, 0, 0, 100, 30, "s", selected: true, hovered: false,
                new UiWidgetTheme { Shape = UiWidgetShape.CutCorner });
            Assert.Contains(selectedCut.Rects, rect => rect.Width == 3f && rect.Height == 22f);
        }

        /// <summary>
        ///     Verifies slider clamping, labels, focus and value-text branches.
        /// </summary>
        [Fact]
        public void Slider_ValueClampingLabelsAndFocus_QueueExpectedGeometry()
        {
            UiBatch low = new UiBatch();
            UiWidgetTheme theme = new UiWidgetTheme { Shape = UiWidgetShape.Ornate };
            UiWidgets.Slider(low, 10, 20, 200, null, -5f, null, theme, focused: false, labelScale: 0.1f);
            Assert.Empty(low.Texts);
            Assert.Contains(low.Rects, rect => rect.Width == 10f && rect.Height == 10f);

            UiBatch tiny = new UiBatch();
            UiWidgets.Slider(tiny, 10, 20, 200, "low", 0f, string.Empty, theme, focused: false, labelScale: 0.1f);
            UiText label = Assert.Single(tiny.Texts);
            Assert.Equal("low", label.Text);
            Assert.Equal(0.65f, label.Scale, 4);

            UiBatch high = new UiBatch();
            UiWidgets.Slider(high, 10, 20, 200, "label", 5f, "100%", theme, focused: true, labelScale: 2f);
            Assert.Equal(2, high.Texts.Count);
            UiText value = Assert.Single(high.Texts, text => text.Text == "100%");
            Assert.Equal(UiTextAlign.Right, value.Align);
            Assert.Contains(high.Rects, rect => rect.Width == 200f && rect.Height == 10f);
        }

        /// <summary>
        ///     Verifies toggle, progress bar and chip alternate states and optional labels/colors.
        /// </summary>
        [Fact]
        public void ToggleProgressAndChip_AlternateStatesAndOptionalContent()
        {
            UiBatch toggleBatch = new UiBatch();
            UiWidgetTheme theme = new UiWidgetTheme { Shape = UiWidgetShape.Pixel };
            UiWidgets.Toggle(toggleBatch, 0, 0, 120, 30, null, on: false, focused: false, theme, textScale: 0.1f);
            Assert.Empty(toggleBatch.Texts);
            Assert.Contains(toggleBatch.Rects, rect => rect.Width == 42f && rect.Height == 18f);

            UiBatch progressEmpty = new UiBatch();
            UiWidgets.ProgressBar(progressEmpty, 0, 0, 100, 10, 0f, theme.Positive, theme, ticks: 0);
            Assert.NotEmpty(progressEmpty.Rects);
            Assert.DoesNotContain(progressEmpty.Rects, rect => rect.Width == 100f && rect.Height == 10f && rect.Color.R == theme.Positive.R);

            UiBatch progressFull = new UiBatch();
            UiWidgets.ProgressBar(progressFull, 0, 0, 100, 10, 5f, theme.Positive, theme, ticks: 2);
            Assert.Contains(progressFull.Rects, rect => rect.Width == 100f && rect.Height == 10f);
            Assert.True(progressFull.Rects.Count >= 5);

            UiBatch chipDefault = new UiBatch();
            UiWidgets.Chip(chipDefault, 0, 0, 100, 24, null, theme);
            Assert.Empty(chipDefault.Texts);
            Assert.Contains(chipDefault.Rects, rect => rect.Width == 4f && rect.Color.R == theme.Accent.R);

            UiBatch chipLabel = new UiBatch();
            UiWidgets.Chip(chipLabel, 0, 0, 100, 24, "chip", theme, accent: new Color(1, 2, 3, 255), textScale: 2f);
            Assert.Single(chipLabel.Texts);
            Assert.Equal(2f, chipLabel.Texts[0].Scale, 4);
        }

        /// <summary>
        ///     Verifies modal scrim defaults, tint and alpha clamping plus theme clone isolation.
        /// </summary>
        [Fact]
        public void ModalScrimAndThemeClone_CoverDefaultsClampingAndCopies()
        {
            UiBatch defaultBatch = new UiBatch();
            UiWidgets.ModalScrim(defaultBatch, 100, 50);
            UiRect defaultRect = Assert.Single(defaultBatch.Rects);
            Assert.Equal(210, defaultRect.Color.A);
            Assert.Equal(0, defaultRect.Color.R);

            UiBatch clamped = new UiBatch();
            UiWidgets.ModalScrim(clamped, 100, 50, -20, new Color(10, 20, 30, 255));
            Assert.Empty(clamped.Rects);

            UiBatch high = new UiBatch();
            UiWidgets.ModalScrim(high, 100, 50, 999, new Color(10, 20, 30, 255));
            Assert.Equal(255, high.Rects[0].Color.A);

            UiWidgetTheme original = new UiWidgetTheme
            {
                Shape = UiWidgetShape.Ornate,
                Accent = new Color(1, 2, 3, 255)
            };
            UiWidgetTheme clone = original.Clone();
            Assert.NotSame(original, clone);
            Assert.Equal(original.Shape, clone.Shape);
            Assert.Equal(original.Accent.R, clone.Accent.R);
            clone.Accent = new Color(9, 8, 7, 255);
            clone.Shape = UiWidgetShape.Pixel;
            Assert.Equal(1, original.Accent.R);
            Assert.Equal(UiWidgetShape.Ornate, original.Shape);
        }
    }
}
