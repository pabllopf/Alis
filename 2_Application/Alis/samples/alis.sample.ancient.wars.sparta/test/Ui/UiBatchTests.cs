//  --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:UiBatchTests.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Xunit;

using System;
namespace Alis.Sample.Ancient.Wars.Sparta.Test.Ui
{
    /// <summary>
    ///     Tests the immediate-mode UI command buffer, the embedded bitmap font and the vertex
    ///     generation of the overlay renderer without requiring an OpenGL context.
    /// </summary>
    public class UiBatchTests
    {
        /// <summary>
        ///     A fully opaque white color used across the tests.
        /// </summary>
        private static readonly Color White = new Color(255, 255, 255, 255);

        /// <summary>
        ///     A translucent black color used across the tests.
        /// </summary>
        private static readonly Color TranslucentBlack = new Color(0, 0, 0, 128);

        /// <summary>
        ///     Verifies that rectangles with non-positive size or zero alpha are ignored.
        /// </summary>
        [Theory]
        [InlineData(0f, 10f, 255)]
        [InlineData(-5f, 10f, 255)]
        [InlineData(10f, 0f, 255)]
        [InlineData(10f, -2f, 255)]
        [InlineData(10f, 10f, 0)]
        public void ShouldIgnoreRectWhenSizeIsNotPositiveOrAlphaIsZero(float width, float height, byte alpha)
        {
            UiBatch batch = new UiBatch();

            batch.Rect(0f, 0f, width, height, new Color(255, 255, 255, (int)alpha));

            Assert.Equal(0, batch.Count);
        }

        /// <summary>
        ///     Verifies that a panel queues the fill first and then the four border rectangles.
        /// </summary>
        [Fact]
        public void ShouldQueueFillAndFourBorderRectsWhenPanelIsAdded()
        {
            UiBatch batch = new UiBatch();

            batch.Panel(10f, 20f, 100f, 50f, TranslucentBlack, White, 2f);

            Assert.Equal(5, batch.Rects.Count);
            Assert.Equal(5, batch.Count);
            UiRect fill = batch.Rects[0];
            Assert.Equal(10f, fill.X);
            Assert.Equal(20f, fill.Y);
            Assert.Equal(100f, fill.Width);
            Assert.Equal(50f, fill.Height);
            Assert.Equal(TranslucentBlack, fill.Color);
            Assert.Equal(100f, batch.Rects[1].Width);
            Assert.Equal(2f, batch.Rects[1].Height);
            Assert.Equal(100f, batch.Rects[2].Width);
            Assert.Equal(2f, batch.Rects[2].Height);
            Assert.Equal(2f, batch.Rects[3].Width);
            Assert.Equal(46f, batch.Rects[3].Height);
            Assert.Equal(2f, batch.Rects[4].Width);
            Assert.Equal(46f, batch.Rects[4].Height);
        }

        /// <summary>
        ///     Verifies that zero-thickness lines and zero-alpha lines are ignored.
        /// </summary>
        [Theory]
        [InlineData(0f, 255)]
        [InlineData(-1f, 255)]
        [InlineData(1f, 0)]
        public void ShouldIgnoreLineWhenThicknessIsNotPositiveOrAlphaIsZero(float thickness, byte alpha)
        {
            UiBatch batch = new UiBatch();

            batch.Line(0f, 0f, 10f, 10f, thickness, new Color(255, 255, 255, (int)alpha));

            Assert.Equal(0, batch.Count);
        }

        /// <summary>
        ///     Verifies that text commands with empty text, zero alpha or non-positive scale are ignored.
        /// </summary>
        [Theory]
        [InlineData("", 1f, 255)]
        [InlineData(null, 1f, 255)]
        [InlineData("hola", 0f, 255)]
        [InlineData("hola", -1f, 255)]
        [InlineData("hola", 1f, 0)]
        public void ShouldIgnoreTextWhenContentOrStyleIsInvalid(string text, float scale, byte alpha)
        {
            UiBatch batch = new UiBatch();

            batch.Text(text, 0f, 0f, new Color(255, 255, 255, (int)alpha), scale);

            Assert.Equal(0, batch.Count);
        }

        /// <summary>
        ///     Verifies that image commands with valid pixels are queued on the requested layer.
        /// </summary>
        [Fact]
        public void ShouldQueueBackgroundAndForegroundImagesWhenPixelsAreProvided()
        {
            UiBatch batch = new UiBatch();
            Alis.Core.Graphic.Image image = Alis.Core.Graphic.Image.FromRgba(1, 1, new byte[] { 255, 255, 255, 255 });

            batch.BackgroundImage(image, 0f, 0f, 100f, 50f);
            batch.Image(image, 10f, 20f, 30f, 40f, new Color(255, 128, 64, 128));

            Assert.Equal(2, batch.Count);
            Assert.Equal(2, batch.Images.Count);
            Assert.True(batch.Images[0].Background);
            Assert.False(batch.Images[1].Background);
            Assert.Equal(128, batch.Images[1].Tint.G);
        }

        /// <summary>
        ///     Verifies that invalid image commands are ignored.
        /// </summary>
        [Fact]
        public void ShouldIgnoreImageWhenImageOrSizeIsInvalid()
        {
            UiBatch batch = new UiBatch();
            Alis.Core.Graphic.Image image = Alis.Core.Graphic.Image.FromRgba(1, 1, new byte[] { 255, 255, 255, 255 });

            batch.Image(null, 0f, 0f, 10f, 10f);
            batch.Image(image, 0f, 0f, 0f, 10f);
            batch.BackgroundImage(image, 0f, 0f, 10f, 10f, new Color(255, 255, 255, 0));

            Assert.Equal(0, batch.Count);
            Assert.Empty(batch.Images);
        }

        /// <summary>
        ///     Verifies that clearing the batch removes commands from all three lists.
        /// </summary>
        [Fact]
        public void ShouldRemoveEveryCommandWhenClearIsCalled()
        {
            UiBatch batch = new UiBatch();
            batch.Rect(0f, 0f, 10f, 10f, White);
            batch.Line(0f, 0f, 10f, 10f, 1f, White);
            batch.Text("hola", 0f, 0f, White);

            batch.Clear();

            Assert.Equal(0, batch.Count);
            Assert.Empty(batch.Rects);
            Assert.Empty(batch.Lines);
            Assert.Empty(batch.Texts);
            Assert.Empty(batch.Images);
        }

        /// <summary>
        ///     Verifies that the embedded font measures monospace text from the advance width.
        /// </summary>
        [Theory]
        [InlineData("", 1f, 0f)]
        [InlineData("A", 1f, 8f)]
        [InlineData("AB", 1f, 16f)]
        [InlineData("AB", 2f, 32f)]
        [InlineData("AB\nABCD", 1f, 32f)]
        [InlineData("AB\nABCD", 2f, 64f)]
        public void ShouldMeasureWidthWhenTextIsProvided(string text, float scale, float expected)
        {
            float width = BitmapFont.MeasureWidth(text, scale);

            Assert.Equal(expected, width, 4);
        }

        /// <summary>
        ///     Verifies that text height grows with each new line and with the scale.
        /// </summary>
        [Theory]
        [InlineData("", 1f, 0f)]
        [InlineData("A", 1f, 14f)]
        [InlineData("A\nB", 1f, 28f)]
        [InlineData("A\nB\nC", 2f, 84f)]
        public void ShouldMeasureHeightWhenTextIsProvided(string text, float scale, float expected)
        {
            float height = BitmapFont.MeasureHeight(text, scale);

            Assert.Equal(expected, height, 4);
        }

        /// <summary>
        ///     Verifies that the generated font atlas has the expected size and contains pixels.
        /// </summary>
        [Fact]
        public void ShouldGenerateAtlasWhenDefaultFontIsCreated()
        {
            BitmapFont font = BitmapFont.Default;

            Assert.Equal(128, font.AtlasWidth);
            Assert.Equal(140, font.AtlasHeight);
            Assert.Equal(128 * 140 * 4, font.AtlasImage.Data.Length);
            bool hasOpaquePixel = false;
            for (int i = 3; i < font.AtlasImage.Data.Length; i += 4)
            {
                if (font.AtlasImage.Data[i] != 0)
                {
                    hasOpaquePixel = true;
                    break;
                }
            }

            Assert.True(hasOpaquePixel);
        }

        /// <summary>
        ///     Verifies that supported characters resolve to distinct atlas regions and unknown
        ///     characters fall back to the question mark glyph.
        /// </summary>
        [Fact]
        public void ShouldResolveKnownAndUnknownGlyphsWhenLookingUpCharacters()
        {
            BitmapFont font = BitmapFont.Default;

            Assert.True(font.TryGetGlyph('A', out BitmapFont.AtlasRect a));
            Assert.True(font.TryGetGlyph('B', out BitmapFont.AtlasRect b));
            Assert.True(font.TryGetGlyph('ñ', out BitmapFont.AtlasRect enie));
            Assert.True(font.TryGetGlyph('\u2603', out BitmapFont.AtlasRect unknown));
            Assert.True(font.TryGetGlyph('?', out BitmapFont.AtlasRect question));

            Assert.NotEqual(a.U0, b.U0);
            Assert.True(a.U1 > a.U0);
            Assert.True(a.V1 > a.V0);
            Assert.True(enie.U0 >= 0f && enie.U1 <= 1f && enie.V1 <= 1f);
            Assert.Equal(question.U0, unknown.U0);
            Assert.Equal(question.V0, unknown.V0);

            foreach (char extended in "°’àâèêëîïôùûÿœÀÂÈÊËÎÏÔÙÛŸŒ•—–…×♥★✓♦")
            {
                Assert.True(font.TryGetGlyph(extended, out BitmapFont.AtlasRect glyph));
                Assert.True(glyph.U0 != question.U0 || glyph.V0 != question.V0, $"Extended glyph {extended} (U+{(int) extended:X4}) fell back to the question mark.");
            }
        }

        /// <summary>
        ///     Verifies that a single rectangle produces six solid vertices with normalized color components.
        /// </summary>
        [Fact]
        public void ShouldBuildSixVerticesWhenRenderingOneRect()
        {
            UiBatch batch = new UiBatch();
            batch.Rect(10f, 20f, 30f, 40f, new Color(255, 0, 0, 128));

            UiRenderer.BuildVertexData(batch, out float[] solid, out float[] text);

            Assert.Empty(text);
            Assert.Equal(36, solid.Length);
            Assert.Equal(10f, solid[0]);
            Assert.Equal(20f, solid[1]);
            Assert.Equal(1f, solid[2]);
            Assert.Equal(0f, solid[3]);
            Assert.Equal(0f, solid[4]);
            Assert.Equal(128f / 255f, solid[5], 4);
            Assert.Equal(20f, solid[7]);
            Assert.Equal(10f, solid[30]);
            Assert.Equal(60f, solid[31]);
        }

        /// <summary>
        ///     Verifies that a line segment produces a six-vertex quad that spans the segment endpoints.
        /// </summary>
        [Fact]
        public void ShouldBuildQuadWhenRenderingLine()
        {
            UiBatch batch = new UiBatch();
            batch.Line(10f, 50f, 110f, 50f, 2f, White);

            UiRenderer.BuildVertexData(batch, out float[] solid, out float[] text);

            Assert.Empty(text);
            Assert.Equal(36, solid.Length);
            Assert.Equal(10f, solid[0]);
            Assert.Equal(51f, solid[1]);
            Assert.Equal(110f, solid[6]);
            Assert.Equal(51f, solid[19]);
            Assert.Equal(49f, solid[31]);
        }

        /// <summary>
        ///     Verifies that zero-length lines are skipped.
        /// </summary>
        [Fact]
        public void ShouldSkipLineWhenStartAndEndAreEqual()
        {
            UiBatch batch = new UiBatch();
            batch.Line(5f, 5f, 5f, 5f, 3f, White);

            UiRenderer.BuildVertexData(batch, out float[] solid, out float[] text);

            Assert.Empty(solid);
            Assert.Empty(text);
        }

        /// <summary>
        ///     Verifies that text produces a shadow pass plus a main pass for every visible glyph,
        ///     while spaces only advance the cursor.
        /// </summary>
        [Fact]
        public void ShouldBuildShadowAndMainGlyphsWhenRenderingText()
        {
            UiBatch batch = new UiBatch();
            batch.Text("A B", 100f, 50f, White, 1f);

            UiRenderer.BuildVertexData(batch, out float[] solid, out float[] text);

            Assert.Empty(solid);
            // Two visible glyphs, each rendered twice (shadow + main), 6 vertices of 8 floats per glyph.
            Assert.Equal(2 * 2 * 6 * 8, text.Length);
            // Shadow pass of the first glyph, offset by one pixel.
            Assert.Equal(101f, text[0]);
            Assert.Equal(51f, text[1]);
            Assert.Equal(0f, text[2]);
            Assert.Equal(0.35f, text[5], 4);
            // Main pass of the first glyph starts after every shadow glyph.
            int mainOffset = 96;
            Assert.Equal(100f, text[mainOffset]);
            Assert.Equal(50f, text[mainOffset + 1]);
            Assert.Equal(1f, text[mainOffset + 2]);
            Assert.Equal(1f, text[mainOffset + 5]);
            // The second visible glyph starts after "A " (two advances) in the shadow pass.
            int secondGlyphShadow = 48;
            Assert.Equal(101f + 16f, text[secondGlyphShadow]);
        }

        /// <summary>
        ///     Verifies that centered and right aligned text shifts the anchor before generating glyphs.
        /// </summary>
        [Theory]
        [InlineData(UiTextAlign.Left, 0f)]
        [InlineData(UiTextAlign.Center, -8f)]
        [InlineData(UiTextAlign.Right, -16f)]
        public void ShouldShiftAnchorWhenAligningText(UiTextAlign align, float expectedOffset)
        {
            UiBatch batch = new UiBatch();
            batch.Text("AB", 100f, 50f, White, 1f, align, false);

            UiRenderer.BuildVertexData(batch, out float[] solid, out float[] text);

            Assert.Empty(solid);
            Assert.Equal(2 * 6 * 8, text.Length);
            Assert.Equal(100f + expectedOffset, text[0]);
            Assert.Equal(50f, text[1]);
        }

        /// <summary>
        ///     Verifies fractional text origins snap to whole pixels for crisp glyph quads.
        /// </summary>
        [Fact]
        public void ShouldSnapTextOriginWhenRenderingFractionalCoordinates()
        {
            UiBatch batch = new UiBatch();
            batch.Text("A", 10.6f, 20.4f, White, 1f, UiTextAlign.Left, false);

            UiRenderer.BuildVertexData(batch, out float[] solid, out float[] text);

            Assert.Empty(solid);
            Assert.Equal(11f, text[0]);
            Assert.Equal(20f, text[1]);
            Assert.Equal(18f, text[8]);
            Assert.Equal(20f, text[9]);
            Assert.Equal(33f, text[17]);
        }

        /// <summary>
        ///     Verifies that multi-line text moves subsequent lines down by the line height and resets X.
        /// </summary>
        [Fact]
        public void ShouldAdvanceLineWhenRenderingMultilineText()
        {
            UiBatch batch = new UiBatch();
            batch.Text("A\nB", 20f, 30f, White, 1f, UiTextAlign.Left, false);

            UiRenderer.BuildVertexData(batch, out float[] solid, out float[] text);

            Assert.Equal(2 * 6 * 8, text.Length);
            Assert.Equal(20f, text[0]);
            Assert.Equal(30f, text[1]);
            // Second line glyph starts one glyph later in the buffer and 14 pixels lower.
            Assert.Equal(20f, text[48]);
            Assert.Equal(44f, text[49]);
        }
        /// <summary>UiBatch.Scale multiplies geometry, stroke width and text scale for accessibility scaling.</summary>
        [Fact]
        public void ShouldScaleAllCommandsWhenUiScaleIsApplied()
        {
            UiBatch batch = new UiBatch();
            batch.Rect(10f, 20f, 100f, 40f, White);
            batch.Line(0f, 0f, 10f, 10f, 2f, White);
            batch.Text("Hi", 30f, 40f, White, 1f, UiTextAlign.Left, false);

            batch.Scale(1.5f);

            Assert.Equal(15f, batch.Rects[0].X, 3);
            Assert.Equal(150f, batch.Rects[0].Width, 3);
            Assert.Equal(3f, batch.Lines[0].Thickness, 3);
            Assert.Equal(45f, batch.Texts[0].X, 3);
            Assert.Equal(1.5f, batch.Texts[0].Scale, 3);
        }

        /// <summary>UiBatch.Transform scales and offsets rectangles, lines, text and images.</summary>
        [Fact]
        public void ShouldScaleAndTranslateAllCommandsWhenTransformIsApplied()
        {
            UiBatch batch = new UiBatch();
            Image image = Image.FromRgba(1, 1, new byte[] { 255, 255, 255, 255 });
            batch.Rect(10f, 20f, 100f, 40f, White);
            batch.Line(1f, 2f, 3f, 4f, 2f, White);
            batch.Text("Hi", 30f, 40f, White, 1f, UiTextAlign.Left, false);
            batch.Image(image, 5f, 6f, 7f, 8f);

            batch.Transform(2f, 10f, 20f);

            Assert.Equal(30f, batch.Rects[0].X, 3);
            Assert.Equal(60f, batch.Rects[0].Y, 3);
            Assert.Equal(200f, batch.Rects[0].Width, 3);
            Assert.Equal(80f, batch.Rects[0].Height, 3);
            Assert.Equal(12f, batch.Lines[0].X1, 3);
            Assert.Equal(24f, batch.Lines[0].Y1, 3);
            Assert.Equal(16f, batch.Lines[0].X2, 3);
            Assert.Equal(28f, batch.Lines[0].Y2, 3);
            Assert.Equal(4f, batch.Lines[0].Thickness, 3);
            Assert.Equal(70f, batch.Texts[0].X, 3);
            Assert.Equal(100f, batch.Texts[0].Y, 3);
            Assert.Equal(2f, batch.Texts[0].Scale, 3);
            Assert.Equal(20f, batch.Images[0].X, 3);
            Assert.Equal(32f, batch.Images[0].Y, 3);
            Assert.Equal(14f, batch.Images[0].Width, 3);
            Assert.Equal(16f, batch.Images[0].Height, 3);
        }
    }
}
