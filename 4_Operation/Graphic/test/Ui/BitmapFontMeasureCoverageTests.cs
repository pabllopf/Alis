using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Core.Graphic.Test.Ui
{
    /// <summary>
    ///     Characterization tests for BitmapFont line measurement before optimizing the scanner.
    /// </summary>
    public class BitmapFontMeasureCoverageTests
    {
        /// <summary>Verifies empty and null inputs measure as zero.</summary>
        [Fact]
        public void MeasureWidthAndHeight_NullOrEmpty_ReturnZero()
        {
            Assert.Equal(0f, BitmapFont.MeasureWidth(null));
            Assert.Equal(0f, BitmapFont.MeasureWidth(string.Empty));
            Assert.Equal(0f, BitmapFont.MeasureHeight(null));
            Assert.Equal(0f, BitmapFont.MeasureHeight(string.Empty));
        }

        /// <summary>Verifies single-line width and height scale linearly.</summary>
        [Theory]
        [InlineData("A", 1f, 8f, 14f)]
        [InlineData("ABCDE", 1f, 40f, 14f)]
        [InlineData("ABCDE", 2f, 80f, 28f)]
        [InlineData("ABCDE", 0.5f, 20f, 7f)]
        [InlineData("ABCDE", 0f, 0f, 0f)]
        public void Measure_SingleLine_ScalesWidthAndHeight(string text, float scale, float width, float height)
        {
            Assert.Equal(width, BitmapFont.MeasureWidth(text, scale));
            Assert.Equal(height, BitmapFont.MeasureHeight(text, scale));
        }

        /// <summary>Verifies multiline measurement uses the widest line and counts every line.</summary>
        [Theory]
        [InlineData("AB\nCDE", 1f, 24f, 28f)]
        [InlineData("\nABC\nDE\n", 1f, 24f, 56f)]
        [InlineData("A\n\nBC", 1f, 16f, 42f)]
        [InlineData("\n", 1f, 0f, 28f)]
        [InlineData("AB\nCDE", 2f, 48f, 56f)]
        public void Measure_Multiline_UsesWidestLineAndLineCount(string text, float scale, float width, float height)
        {
            Assert.Equal(width, BitmapFont.MeasureWidth(text, scale));
            Assert.Equal(height, BitmapFont.MeasureHeight(text, scale));
        }

        /// <summary>Verifies measurement counts UTF-16 code units consistently for BMP and supplementary characters.</summary>
        [Fact]
        public void Measure_Unicode_CountsUtf16CodeUnits()
        {
            Assert.Equal(BitmapFont.Advance, BitmapFont.MeasureWidth("é"));
            Assert.Equal(BitmapFont.Advance * 2, BitmapFont.MeasureWidth("😀"));
            Assert.Equal(BitmapFont.LineHeight * 2, BitmapFont.MeasureHeight("é\n😀"));
        }
    }
}
