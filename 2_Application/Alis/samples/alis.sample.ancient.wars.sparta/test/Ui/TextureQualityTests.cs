//  --------------------------------------------------------------------------
//  File:TextureQualityTests.cs
//  Alis Sample RTS - tests for CPU texture downscaling used by texture quality options
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Core.Graphic;
using Alis.Core.Graphic.OpenGL;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Ui
{
    /// <summary>Tests the alpha-weighted downscale used when texture quality is lowered.</summary>
    public class TextureQualityTests
    {
        /// <summary>A 2x2 image downscaled to 1x1 averages opaque colour weighted by alpha.</summary>
        [Fact]
        public void ShouldDownscaleImageWithAlphaWeightedAverage()
        {
            byte[] pixels =
            {
                200, 0, 0, 255,
                0, 200, 0, 255,
                0, 0, 200, 255,
                255, 255, 255, 0
            };
            Image source = Image.FromRgba(2, 2, pixels);

            Image half = TextureUploader.Downscale(source, 0.5f);

            Assert.Equal(1, half.Width);
            Assert.Equal(1, half.Height);
            Assert.Equal((byte) 67, half.Data[0]);
            Assert.Equal((byte) 67, half.Data[1]);
            Assert.Equal((byte) 67, half.Data[2]);
            Assert.Equal(191, half.Data[3]);
        }

        /// <summary>Scales at or above 1 and small non-downscaled images keep the original instance.</summary>
        [Fact]
        public void ShouldReturnSourceWhenNoDownscaleIsNeeded()
        {
            Image source = Image.FromRgba(1, 1, new byte[] { 10, 20, 30, 255 });
            Assert.Same(source, TextureUploader.Downscale(source, 1f));
            Assert.Same(source, TextureUploader.Downscale(source, 2f));
            Assert.Null(TextureUploader.Downscale(null, 0.5f));

            Image full = TextureUploader.Downscale(source, 0.75f);
            Assert.Equal(1, full.Width);
            Assert.Equal(1, full.Height);
            Assert.Equal(10, full.Data[0]);
            Assert.Equal(20, full.Data[1]);
            Assert.Equal(30, full.Data[2]);
            Assert.Equal(255, full.Data[3]);
        }
    }
}
