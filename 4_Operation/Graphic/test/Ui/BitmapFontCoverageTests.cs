using System;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Core.Graphic.Test.Ui
{
    /// <summary>
    ///     Coverage tests for the generated bitmap font atlas and measurement helpers.
    /// </summary>
    public class BitmapFontCoverageTests
    {
        /// <summary>Verifies the default atlas dimensions and generated image match the glyph table.</summary>
        [Fact]
        public void Default_AtlasMetadata_IsConsistentWithGlyphs()
        {
            BitmapFont font = BitmapFont.Default;
            Assert.NotNull(font);
            Assert.NotNull(font.AtlasImage);
            Assert.True(font.AtlasWidth > 0);
            Assert.True(font.AtlasHeight > 0);
            Assert.Equal(font.AtlasWidth, font.AtlasImage.Width);
            Assert.Equal(font.AtlasHeight, font.AtlasImage.Height);
            Assert.Equal(font.AtlasWidth * font.AtlasHeight * 4, font.AtlasImage.Data.Length);
            Assert.Equal(7, BitmapFont.CellWidth);
            Assert.Equal(13, BitmapFont.CellHeight);
            Assert.Equal(8, BitmapFont.Advance);
            Assert.Equal(14, BitmapFont.LineHeight);
        }

        /// <summary>Verifies glyph lookups return normalized rectangles and unsupported characters fall back to '?'.</summary>
        [Fact]
        public void TryGetGlyph_SupportedAndUnsupportedCharacters_UseAtlasOrFallback()
        {
            BitmapFont font = BitmapFont.Default;
            Assert.True(font.TryGetGlyph('A', out BitmapFont.AtlasRect upper));
            Assert.True(font.TryGetGlyph('a', out BitmapFont.AtlasRect lower));
            Assert.True(font.TryGetGlyph('0', out BitmapFont.AtlasRect digit));
            Assert.True(font.TryGetGlyph('é', out BitmapFont.AtlasRect accented));
            Assert.True(font.TryGetGlyph(' ', out BitmapFont.AtlasRect space));
            Assert.True(upper.U0 != lower.U0 || upper.V0 != lower.V0);
            Assert.True(upper.U0 != digit.U0 || upper.V0 != digit.V0);
            Assert.True(upper.U0 != accented.U0 || upper.V0 != accented.V0);
            Assert.True(space.U0 >= 0f && space.U0 <= 1f);
            Assert.True(upper.U0 < upper.U1);
            Assert.True(upper.V0 < upper.V1);
            Assert.InRange(upper.U1, 0f, 1f);
            Assert.InRange(upper.V1, 0f, 1f);

            Assert.True(font.TryGetGlyph('?', out BitmapFont.AtlasRect question));
            Assert.True(font.TryGetGlyph('\u2603', out BitmapFont.AtlasRect fallback));
            Assert.True(font.TryGetGlyph('\u0001', out BitmapFont.AtlasRect asciiFallback));
            Assert.Equal(question.U0, fallback.U0);
            Assert.Equal(question.V0, fallback.V0);
            Assert.Equal(question.U1, asciiFallback.U1);
            Assert.Equal(question.V1, asciiFallback.V1);
        }

        /// <summary>Verifies multiline measurement uses the widest line and applies scale to width and height.</summary>
        [Fact]
        public void MeasureWidthAndHeight_HandleEmptyMultilineAndScale()
        {
            Assert.Equal(0f, BitmapFont.MeasureWidth(null));
            Assert.Equal(0f, BitmapFont.MeasureWidth(string.Empty));
            Assert.Equal(0f, BitmapFont.MeasureHeight(null));
            Assert.Equal(0f, BitmapFont.MeasureHeight(string.Empty));
            Assert.Equal(16f, BitmapFont.MeasureWidth("AB"));
            Assert.Equal(24f, BitmapFont.MeasureWidth("AB\nCDE"));
            Assert.Equal(48f, BitmapFont.MeasureWidth("AB\nCDE", 2f));
            Assert.Equal(16f, BitmapFont.MeasureWidth("\nAB\nCD"), 1);
            Assert.Equal(14f, BitmapFont.MeasureHeight("A"));
            Assert.Equal(42f, BitmapFont.MeasureHeight("A\nB\nC"));
            Assert.Equal(84f, BitmapFont.MeasureHeight("A\nB\nC", 2f));
        }

        /// <summary>Verifies atlas rectangles expose their constructor coordinates unchanged.</summary>
        [Fact]
        public void AtlasRect_Constructor_StoresCoordinates()
        {
            BitmapFont.AtlasRect rect = new BitmapFont.AtlasRect(0.125f, 0.25f, 0.5f, 0.75f);
            Assert.Equal(0.125f, rect.U0);
            Assert.Equal(0.25f, rect.V0);
            Assert.Equal(0.5f, rect.U1);
            Assert.Equal(0.75f, rect.V1);
        }
    }
}
