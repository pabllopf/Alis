using System;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for content/graphics utilities moved into Alis.Core.Graphic.</summary>
    public class CoreGraphicContentTests
    {
        [Fact]
        public void TextureImageLoader_DecodesPngThroughPortableZlibFallback()
        {
            byte[] png = Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAFElEQVR4nGP4z8DwHwyBNBAw/AcAR8oI+ItOQ4UAAAAASUVORK5CYII=");
            Image image = TextureImageLoader.LoadBytes(png);
            Assert.Equal(2, image.Width);
            Assert.Equal(2, image.Height);
            Assert.Equal(16, image.Data.Length);
            // Pixel (0,0) red, (1,0) green, (0,1) blue, (1,1) yellow (RGBA).
            Assert.Equal(255, image.Data[0]);
            Assert.Equal(0, image.Data[1]);
            Assert.Equal(0, image.Data[2]);
            Assert.Equal(255, image.Data[3]);
            Assert.Equal(0, image.Data[4]);
            Assert.Equal(255, image.Data[5]);
            Assert.Equal(0, image.Data[6]);
            Assert.Equal(0, image.Data[8]);
            Assert.Equal(0, image.Data[9]);
            Assert.Equal(255, image.Data[10]);
            Assert.Equal(255, image.Data[12]);
            Assert.Equal(255, image.Data[13]);
            Assert.Equal(0, image.Data[14]);
        }

        [Fact]
        public void TextureImageLoader_NormalizesBmpRowsToTopDownForPreviews()
        {
            foreach (bool topDown in new[] { false, true })
            {
                byte[] bmp = BuildBmp24(2, 2, topDown);
                Image image = TextureImageLoader.LoadBytes(bmp);
                Assert.Equal(2, image.Width);
                Assert.Equal(2, image.Height);
                // Top-left red, top-right green, bottom-left blue, bottom-right white.
                AssertRgba(image, 0, 0, 255, 0, 0);
                AssertRgba(image, 1, 0, 0, 255, 0);
                AssertRgba(image, 0, 1, 0, 0, 255);
                AssertRgba(image, 1, 1, 255, 255, 255);
            }
        }

        private static void AssertRgba(Image image, int x, int y, byte r, byte g, byte b)
        {
            int index = (y * image.Width + x) * 4;
            Assert.Equal(r, image.Data[index]);
            Assert.Equal(g, image.Data[index + 1]);
            Assert.Equal(b, image.Data[index + 2]);
            Assert.Equal(255, image.Data[index + 3]);
        }

        private static byte[] BuildBmp24(int width, int height, bool topDown)
        {
            int rowSize = (width * 3 + 3) & ~3;
            int pixelBytes = rowSize * height;
            byte[] bmp = new byte[54 + pixelBytes];
            bmp[0] = (byte) 'B';
            bmp[1] = (byte) 'M';
            WriteInt32(bmp, 2, bmp.Length);
            WriteInt32(bmp, 10, 54);
            WriteInt32(bmp, 14, 40);
            WriteInt32(bmp, 18, width);
            WriteInt32(bmp, 22, topDown ? -height : height);
            bmp[26] = 1;
            bmp[28] = 24;
            WriteInt32(bmp, 34, pixelBytes);
            byte[][] colors =
            {
                new byte[] {255, 0, 0},
                new byte[] {0, 255, 0},
                new byte[] {0, 0, 255},
                new byte[] {255, 255, 255}
            };
            for (int fileRow = 0; fileRow < height; fileRow++)
            {
                int imageY = topDown ? fileRow : height - 1 - fileRow;
                int offset = 54 + fileRow * rowSize;
                for (int x = 0; x < width; x++)
                {
                    byte[] rgb = colors[(imageY * width + x) % colors.Length];
                    bmp[offset + (x * 3)] = rgb[2];
                    bmp[offset + (x * 3) + 1] = rgb[1];
                    bmp[offset + (x * 3) + 2] = rgb[0];
                }
            }

            return bmp;
        }

        private static void WriteInt32(byte[] data, int offset, int value)
        {
            data[offset] = (byte) value;
            data[offset + 1] = (byte) (value >> 8);
            data[offset + 2] = (byte) (value >> 16);
            data[offset + 3] = (byte) (value >> 24);
        }

        [Fact]
        public void TextureImageLoader_RejectsInvalidData()
        {
            Assert.Throws<System.IO.InvalidDataException>(() => TextureImageLoader.LoadBytes(new byte[] {1}));
            Assert.Throws<System.IO.InvalidDataException>(() => TextureImageLoader.LoadBytes(null));
        }
    }
}
