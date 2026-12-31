using System;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Core.Graphic.Test.Ui
{
    /// <summary>
    ///     Covers viewport fitting defaults, invalid logical sizes, constructor scale clamping,
    ///     letterbox detection and null batch application.
    /// </summary>
    public class UiViewportCoverageTests
    {
        /// <summary>
        ///     Verifies non-positive viewport and logical dimensions fall back safely.
        /// </summary>
        [Fact]
        public void Fit_WithNonPositiveDimensions_UsesFallbackLogicalDimensions()
        {
            UiViewport defaultViewport = UiViewport.Fit(0, -5);
            Assert.Equal(1280, defaultViewport.ViewportWidth);
            Assert.Equal(720, defaultViewport.ViewportHeight);
            Assert.Equal(1280f, defaultViewport.LogicalWidth, 4);
            Assert.Equal(720f, defaultViewport.LogicalHeight, 4);
            Assert.Equal(1f, defaultViewport.Scale, 4);
            Assert.False(defaultViewport.Letterboxed);

            UiViewport custom = UiViewport.Fit(-1, 0, 0f, -10f);
            Assert.Equal(1280, custom.ViewportWidth);
            Assert.Equal(720, custom.ViewportHeight);
            Assert.Equal(1280f, custom.LogicalWidth, 4);
            Assert.Equal(720f, custom.LogicalHeight, 4);

            UiViewport infinity = UiViewport.Fit(100, 100, float.PositiveInfinity, float.PositiveInfinity);
            Assert.Equal(1f, infinity.Scale, 4);
        }

        /// <summary>
        ///     Verifies explicit constructor scale fallback and letterbox offsets.
        /// </summary>
        [Fact]
        public void Constructor_ClampsNonPositiveScaleAndDetectsLetterboxOffsets()
        {
            UiViewport zeroScale = new UiViewport(100, 50, 200f, 100f, 0f, 0f, 0f);
            Assert.Equal(1f, zeroScale.Scale, 4);
            Assert.False(zeroScale.Letterboxed);

            UiViewport negativeScale = new UiViewport(100, 50, 200f, 100f, -3f, 1f, 0f);
            Assert.Equal(1f, negativeScale.Scale, 4);
            Assert.True(negativeScale.Letterboxed);
            Assert.Equal(1f, negativeScale.OffsetX, 4);

            UiViewport horizontalOffset = new UiViewport(100, 50, 200f, 100f, 0.5f, 0.001f, 0f);
            Assert.True(horizontalOffset.Letterboxed);
        }

        /// <summary>
        ///     Verifies horizontal letterboxing and null batch application are safe.
        /// </summary>
        [Fact]
        public void Fit_HorizontalLetterboxAndApplyNullBatch_AreSafe()
        {
            UiViewport wide = UiViewport.Fit(2000, 720, 1280f, 720f);
            Assert.True(wide.OffsetX > 0f);
            Assert.True(wide.Letterboxed);
            Assert.Null(Record.Exception(() => wide.Apply(null)));
        }
    }
}
