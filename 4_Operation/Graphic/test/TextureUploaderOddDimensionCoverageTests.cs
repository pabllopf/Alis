using Alis.Core.Graphic;
using Alis.Core.Graphic.OpenGL;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers midpoint rounding of odd-sized images during <see cref="TextureUploader.Downscale" />.
    /// </summary>
    public class TextureUploaderOddDimensionCoverageTests
    {
        /// <summary>
        ///     Verifies a 3x3 image at half scale rounds up to 2x2 and preserves opaque alpha.
        /// </summary>
        [Fact]
        public void Downscale_OddDimensions_RoundsAwayFromZeroToTwoByTwo()
        {
            byte[] pixels = new byte[3 * 3 * 4];
            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = 10;
                pixels[i + 1] = 20;
                pixels[i + 2] = 30;
                pixels[i + 3] = 255;
            }

            Image result = TextureUploader.Downscale(Image.FromRgba(3, 3, pixels), 0.5f);

            Assert.Equal(2, result.Width);
            Assert.Equal(2, result.Height);
            Assert.Equal(16, result.Data.Length);
            for (int i = 0; i < result.Data.Length; i += 4)
            {
                Assert.Equal(10, result.Data[i]);
                Assert.Equal(20, result.Data[i + 1]);
                Assert.Equal(30, result.Data[i + 2]);
                Assert.Equal(255, result.Data[i + 3]);
            }
        }
    }
}
