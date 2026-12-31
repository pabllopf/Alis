using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Backends;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers value equality hashing, texture validation, image conversion, clipping guards,
    ///     same-size resize, coordinate validation and single-pixel grading of the software
    ///     rendering types.
    /// </summary>
    public class SoftwareFramebufferBranchCoverageTests
    {
        /// <summary>
        ///     Verifies pixel equality, hashing and non-pixel object comparisons.
        /// </summary>
        [Fact]
        public void Rgba32_EqualsHashCodeAndObjectComparisons_BehaveAsValueType()
        {
            Rgba32 first = new Rgba32(10, 20, 30, 40);
            Rgba32 second = new Rgba32(10, 20, 30, 40);

            Assert.True(first.Equals(second));
            Assert.True(first == second);
            Assert.False(first != second);
            Assert.Equal(first.GetHashCode(), second.GetHashCode());
            Assert.False(first.Equals("not a pixel"));
            Assert.False(first.Equals(null));
        }

        /// <summary>
        ///     Verifies texture construction rejects non-positive dimensions and null or small buffers.
        /// </summary>
        [Fact]
        public void SoftwareTexture_WithInvalidDimensionsOrBuffer_ThrowsExpectedExceptions()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoftwareTexture(0, 1, new byte[4]));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoftwareTexture(1, 0, new byte[4]));
            Assert.Throws<ArgumentException>(() => new SoftwareTexture(1, 1, null));
            Assert.Throws<ArgumentException>(() => new SoftwareTexture(2, 1, new byte[4]));
        }

        /// <summary>
        ///     Verifies image conversion copies RGBA data and rejects a null image.
        /// </summary>
        [Fact]
        public void SoftwareTexture_FromImage_CopiesPixelsAndRejectsNull()
        {
            Assert.Throws<ArgumentNullException>(() => SoftwareTexture.FromImage(null));

            byte[] data = { 1, 2, 3, 4, 5, 6, 7, 8 };
            SoftwareTexture texture = SoftwareTexture.FromImage(Image.FromRgba(2, 1, data));

            Assert.Equal(2, texture.Width);
            Assert.Equal(1, texture.Height);
            Assert.Equal(new Rgba32(1, 2, 3, 4), texture.GetPixel(0, 0));
            Assert.Equal(new Rgba32(5, 6, 7, 8), texture.GetPixel(1, 0));
            data[0] = 99;
            Assert.Equal((byte) 1, texture.GetPixel(0, 0).R);
        }

        /// <summary>
        ///     Verifies same-size resize preserves the buffer, in-bounds sample reads pixels and
        ///     invalid coordinates are rejected.
        /// </summary>
        [Fact]
        public void Framebuffer_ResizeSampleAndGetPixel_CoverNoOpAndValidationBranches()
        {
            SoftwareFramebuffer framebuffer = new SoftwareFramebuffer(2, 2);
            framebuffer.Clear(new Vector4F(1f, 0f, 0f, 1f));
            byte[] originalPixels = framebuffer.Pixels;

            framebuffer.Resize(2, 2);

            Assert.Same(originalPixels, framebuffer.Pixels);
            Assert.Equal(new Rgba32(255, 0, 0, 255), framebuffer.SamplePixel(1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => framebuffer.GetPixel(-1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => framebuffer.GetPixel(0, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => framebuffer.GetPixel(2, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => framebuffer.GetPixel(0, 2));
        }

        /// <summary>
        ///     Verifies fully clipped circles and rotated rectangles return without drawing.
        /// </summary>
        [Fact]
        public void Framebuffer_ShapesOutsideBounds_DoNotRecordDrawsOrPixels()
        {
            SoftwareFramebuffer framebuffer = new SoftwareFramebuffer(4, 4);
            Vector4F color = new Vector4F(0f, 1f, 0f, 1f);

            framebuffer.FillCircle(-10f, 2f, 1f, color);
            framebuffer.FillCircle(2f, -10f, 1f, color);
            framebuffer.FillRotatedRect(new Vector2F(-10f, 2f), new Vector2F(2f, 2f), 0f, color);
            framebuffer.FillRotatedRect(new Vector2F(2f, 10f), new Vector2F(2f, 2f), 0f, color);

            Assert.Equal(0, framebuffer.DrawCalls);
            Assert.Equal(0, framebuffer.PixelsWritten);
        }

        /// <summary>
        ///     Verifies null textures are rejected by sprite drawing.
        /// </summary>
        [Fact]
        public void DrawSprite_WithNullTexture_ThrowsArgumentNullException()
        {
            SoftwareFramebuffer framebuffer = new SoftwareFramebuffer(4, 4);

            Assert.Throws<ArgumentNullException>(() =>
                framebuffer.DrawSprite(null, new Vector2F(2f, 2f), new Vector2F(2f, 2f), 0f,
                    new Vector4F(1f, 1f, 1f, 1f)));
        }

        /// <summary>
        ///     Verifies single-pixel color grading uses zero axis scaling and applies center vignette.
        /// </summary>
        [Fact]
        public void ApplyColorGrading_WithSinglePixelBuffer_AppliesCenterVignette()
        {
            SoftwareFramebuffer framebuffer = new SoftwareFramebuffer(1, 1);
            framebuffer.Clear(new Vector4F(1f, 0f, 0f, 1f));

            framebuffer.ApplyColorGrading(1f, 1f, 1f, 1f, 0.5f);

            Rgba32 pixel = framebuffer.GetPixel(0, 0);
            Assert.InRange(pixel.R, (byte) 127, (byte) 128);
            Assert.Equal((byte) 0, pixel.G);
            Assert.Equal((byte) 0, pixel.B);
            Assert.Equal((byte) 255, pixel.A);
        }
    }
}
