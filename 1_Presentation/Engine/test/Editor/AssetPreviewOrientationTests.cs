using System;
using Alis.App.Engine.Editor;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>Regression tests for top-down asset and video preview frame preparation.</summary>
    public class AssetPreviewOrientationTests
    {
        /// <summary>
        /// Tests that build video preview rgba preserves top down row order
        /// </summary>
        [Fact]
        public void BuildVideoPreviewRgba_PreservesTopDownRowOrder()
        {
            // 2x2 RGB frame: top row red/green, bottom row blue/white.
            byte[] source =
            {
                255, 0, 0, 0, 255, 0,
                0, 0, 255, 255, 255, 255
            };
            byte[] rgba = AssetPreviewController.BuildVideoPreviewRgba(source, 2, 2, out int width, out int height);
            Assert.NotNull(rgba);
            Assert.Equal(2, width);
            Assert.Equal(2, height);
            AssertRgba(rgba, 0, 255, 0, 0, 255);
            AssertRgba(rgba, 4, 0, 255, 0, 255);
            AssertRgba(rgba, 8, 0, 0, 255, 255);
            AssertRgba(rgba, 12, 255, 255, 255, 255);
        }

        /// <summary>
        /// Tests that build video preview rgba rejects invalid frame
        /// </summary>
        [Fact]
        public void BuildVideoPreviewRgba_RejectsInvalidFrame()
        {
            Assert.Null(AssetPreviewController.BuildVideoPreviewRgba(null, 2, 2, out _, out _));
            Assert.Null(AssetPreviewController.BuildVideoPreviewRgba(new byte[3], 2, 2, out _, out _));
            Assert.Null(AssetPreviewController.BuildVideoPreviewRgba(new byte[12], 0, 2, out _, out _));
        }

        /// <summary>
        /// Asserts the rgba using the specified rgba
        /// </summary>
        /// <param name="rgba">The rgba</param>
        /// <param name="offset">The offset</param>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        /// <param name="a">The </param>
        private static void AssertRgba(byte[] rgba, int offset, byte r, byte g, byte b, byte a)
        {
            Assert.Equal(r, rgba[offset]);
            Assert.Equal(g, rgba[offset + 1]);
            Assert.Equal(b, rgba[offset + 2]);
            Assert.Equal(a, rgba[offset + 3]);
        }
    }
}
