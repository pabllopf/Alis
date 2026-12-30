using System;
using Alis.Core.Graphic;
using Alis.Core.Graphic.OpenGL;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Pure managed coverage for texture downscaling and sprite texture cache helpers.
    /// </summary>
    public class TextureUploaderManagedCoverageTests
    {
        /// <summary>Verifies Downscale returns the source for invalid or non-downscaling factors.</summary>
        [Fact]
        public void Downscale_InvalidOrNoOpScale_ReturnsSource()
        {
            byte[] data = { 10, 20, 30, 255, 40, 50, 60, 255, 70, 80, 90, 255, 100, 110, 120, 255 };
            Image source = Image.FromRgba(2, 2, data);
            Assert.Null(TextureUploader.Downscale(null, 0.5f));
            Assert.Same(source, TextureUploader.Downscale(source, 1f));
            Assert.Same(source, TextureUploader.Downscale(source, 1.5f));
            Assert.Same(source, TextureUploader.Downscale(source, 0f));
            Assert.Same(source, TextureUploader.Downscale(source, -0.5f));
            Assert.Same(source, TextureUploader.Downscale(source, float.NaN));
            Image tiny = Image.FromRgba(1, 1, new byte[4]);
            Assert.Same(tiny, TextureUploader.Downscale(tiny, 0.5f));
            Image half = TextureUploader.Downscale(source, 0.5f);
            Assert.NotSame(source, half);
            Assert.Equal(1, half.Width);
            Assert.Equal(1, half.Height);
        }

        /// <summary>Verifies box filtering averages opaque pixels and preserves alpha.</summary>
        [Fact]
        public void Downscale_OpaqueImage_AveragesColorAndAlpha()
        {
            byte[] data =
            {
                255, 0, 0, 255, 0, 255, 0, 255,
                0, 0, 255, 255, 255, 255, 255, 255
            };
            Image result = TextureUploader.Downscale(Image.FromRgba(2, 2, data), 0.5f);
            Assert.Equal(1, result.Width);
            Assert.Equal(1, result.Height);
            Assert.Equal(4, result.Data.Length);
            Assert.Equal(128, result.Data[0]);
            Assert.Equal(128, result.Data[1]);
            Assert.Equal(128, result.Data[2]);
            Assert.Equal(255, result.Data[3]);
        }

        /// <summary>Verifies alpha weighting favors opaque pixels and zero-alpha pixels stay transparent.</summary>
        [Fact]
        public void Downscale_AlphaWeightsColorsAndTransparentPixels()
        {
            byte[] weighted =
            {
                255, 0, 0, 255, 0, 0, 255, 1
            };
            Image result = TextureUploader.Downscale(Image.FromRgba(2, 1, weighted), 0.5f);
            Assert.Equal(1, result.Width);
            Assert.Equal(1, result.Height);
            Assert.True(result.Data[0] > 250);
            Assert.InRange(result.Data[2], 0, 2);
            Assert.Equal(128, result.Data[3]);

            byte[] transparent = { 10, 20, 30, 0, 40, 50, 60, 0 };
            Image empty = TextureUploader.Downscale(Image.FromRgba(2, 1, transparent), 0.5f);
            Assert.Equal(0, empty.Data[0]);
            Assert.Equal(0, empty.Data[1]);
            Assert.Equal(0, empty.Data[2]);
            Assert.Equal(0, empty.Data[3]);
        }

        /// <summary>Verifies null-image uploads return zero and do not invoke the scale resolver.</summary>
        [Fact]
        public void CreateTexture_NullImage_ReturnsZeroWithoutResolver()
        {
            Func<string, float> previous = TextureUploader.ResourceScaleProvider;
            bool invoked = false;
            try
            {
                TextureUploader.ResourceScaleProvider = _ => { invoked = true; return 0.5f; };
                Assert.Equal(0u, TextureUploader.CreateTexture(null));
                Assert.Equal(0u, TextureUploader.CreateTexture(null, "sprite"));
                Assert.False(invoked);
            }
            finally
            {
                TextureUploader.ResourceScaleProvider = previous;
            }
        }

        /// <summary>Verifies sprite cache helpers tolerate null/missing entries and clear safely.</summary>
        [Fact]
        public void SpriteCacheHelpers_HandleNullMissingAndClear()
        {
            Assert.Equal(0u, TextureUploader.GetOrCreateSpriteTexture("name", null, out int width, out int height));
            Assert.Equal(0, width);
            Assert.Equal(0, height);
            Assert.Equal(0u, TextureUploader.GetOrCreateSpriteTexture("name", () => null, out width, out height));
            Assert.Equal(0, width);
            Assert.Equal(0, height);
            Assert.False(TextureUploader.ReleaseSpriteTexture(null));
            Assert.False(TextureUploader.ReleaseSpriteTexture(string.Empty));
            Assert.False(TextureUploader.ReleaseSpriteTexture("missing"));
            TextureUploader.ClearSpriteTextureCache();
            Assert.Equal(0, TextureUploader.CachedSpriteTextureCount);
        }
    }
}
