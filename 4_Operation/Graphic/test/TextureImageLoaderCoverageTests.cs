using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using Alis.Core.Graphic;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers the PNG chunk parsing, filtering, color conversion, JPEG/BMP dispatch and
    ///     malformed input handling of <see cref="TextureImageLoader" />.
    /// </summary>
    public class TextureImageLoaderCoverageTests
    {
        private static readonly byte[] PngSignature = { 137, 80, 78, 71, 13, 10, 26, 10 };

        private static void WriteUInt32BigEndian(byte[] buffer, int offset, uint value)
        {
            buffer[offset] = (byte) (value >> 24);
            buffer[offset + 1] = (byte) (value >> 16);
            buffer[offset + 2] = (byte) (value >> 8);
            buffer[offset + 3] = (byte) value;
        }

        private static void WriteChunk(MemoryStream stream, string type, byte[] data)
        {
            byte[] length = new byte[4];
            WriteUInt32BigEndian(length, 0, (uint) data.Length);
            stream.Write(length, 0, 4);
            stream.Write(Encoding.ASCII.GetBytes(type), 0, 4);
            stream.Write(data, 0, data.Length);
            stream.Write(new byte[4], 0, 4);
        }

        private static byte[] BuildIhdr(int width, int height, int bitDepth, int colorType,
            int compression = 0, int filter = 0, int interlace = 0)
        {
            byte[] ihdr = new byte[13];
            WriteUInt32BigEndian(ihdr, 0, (uint) width);
            WriteUInt32BigEndian(ihdr, 4, (uint) height);
            ihdr[8] = (byte) bitDepth;
            ihdr[9] = (byte) colorType;
            ihdr[10] = (byte) compression;
            ihdr[11] = (byte) filter;
            ihdr[12] = (byte) interlace;
            return ihdr;
        }

        private static byte[] ZlibCompress(byte[] data)
        {
            using MemoryStream output = new MemoryStream();
            using (ZLibStream zlib = new ZLibStream(output, CompressionLevel.Optimal, true))
            {
                zlib.Write(data, 0, data.Length);
            }

            return output.ToArray();
        }

        private static byte[] BuildPng(int width, int height, int bitDepth, int colorType, byte[] raw,
            byte[] palette = null, byte[] transparency = null, byte[] idatOverride = null,
            int compression = 0, int filter = 0, int interlace = 0)
        {
            using MemoryStream png = new MemoryStream();
            png.Write(PngSignature, 0, PngSignature.Length);
            WriteChunk(png, "IHDR", BuildIhdr(width, height, bitDepth, colorType, compression, filter, interlace));
            if (palette != null)
            {
                WriteChunk(png, "PLTE", palette);
            }

            if (transparency != null)
            {
                WriteChunk(png, "tRNS", transparency);
            }

            WriteChunk(png, "IDAT", idatOverride ?? ZlibCompress(raw));
            WriteChunk(png, "IEND", Array.Empty<byte>());
            return png.ToArray();
        }

        private static byte[] PackSamples(int[] samples, int bitDepth)
        {
            int length = (samples.Length * bitDepth + 7) / 8;
            byte[] packed = new byte[length];
            for (int i = 0; i < samples.Length; i++)
            {
                int bitOffset = i * bitDepth;
                int byteIndex = bitOffset >> 3;
                int shift = 8 - bitDepth - (bitOffset & 7);
                packed[byteIndex] |= (byte) ((samples[i] & ((1 << bitDepth) - 1)) << shift);
            }

            return packed;
        }

        private static byte[] Row(int filter, byte[] data)
        {
            byte[] row = new byte[data.Length + 1];
            row[0] = (byte) filter;
            Buffer.BlockCopy(data, 0, row, 1, data.Length);
            return row;
        }

        private static int Paeth(int a, int b, int c)
        {
            int p = a + b - c;
            int pa = Math.Abs(p - a);
            int pb = Math.Abs(p - b);
            int pc = Math.Abs(p - c);
            if (pa <= pb && pa <= pc)
            {
                return a;
            }

            return pb <= pc ? b : c;
        }

        private static byte[] ApplyFilter(byte[][] rows, int width, int bpp, int filterType)
        {
            int stride = width * bpp;
            byte[] raw = new byte[rows.Length * (stride + 1)];
            byte[] previous = new byte[stride];
            for (int y = 0; y < rows.Length; y++)
            {
                int rowStart = y * (stride + 1);
                raw[rowStart] = (byte) filterType;
                for (int x = 0; x < stride; x++)
                {
                    int left = x >= bpp ? rows[y][x - bpp] : 0;
                    int up = previous[x];
                    int upLeft = x >= bpp ? previous[x - bpp] : 0;
                    int encoded;
                    switch (filterType)
                    {
                        case 1:
                            encoded = rows[y][x] - left;
                            break;
                        case 2:
                            encoded = rows[y][x] - up;
                            break;
                        case 3:
                            encoded = rows[y][x] - ((left + up) >> 1);
                            break;
                        case 4:
                            encoded = rows[y][x] - Paeth(left, up, upLeft);
                            break;
                        default:
                            encoded = rows[y][x];
                            break;
                    }

                    raw[rowStart + 1 + x] = (byte) encoded;
                }

                Buffer.BlockCopy(rows[y], 0, previous, 0, stride);
            }

            return raw;
        }

        private static void AssertPixel(Image image, int x, int y, byte r, byte g, byte b, byte a)
        {
            int index = (y * image.Width + x) * 4;
            Assert.Equal(r, image.Data[index]);
            Assert.Equal(g, image.Data[index + 1]);
            Assert.Equal(b, image.Data[index + 2]);
            Assert.Equal(a, image.Data[index + 3]);
        }

        /// <summary>
        ///     Verifies grayscale decoding for all supported bit depths and sample scaling.
        /// </summary>
        [Fact]
        public void LoadBytes_DecodesGrayscaleBitDepths()
        {
            byte[] oneBit = BuildPng(4, 1, 1, 0, Row(0, PackSamples(new[] { 0, 1, 0, 1 }, 1)));
            Image image1 = TextureImageLoader.LoadBytes(oneBit);
            AssertPixel(image1, 0, 0, 0, 0, 0, 255);
            AssertPixel(image1, 1, 0, 255, 255, 255, 255);
            AssertPixel(image1, 2, 0, 0, 0, 0, 255);
            AssertPixel(image1, 3, 0, 255, 255, 255, 255);

            byte[] twoBit = BuildPng(4, 1, 2, 0, Row(0, PackSamples(new[] { 0, 1, 2, 3 }, 2)));
            Image image2 = TextureImageLoader.LoadBytes(twoBit);
            AssertPixel(image2, 0, 0, 0, 0, 0, 255);
            AssertPixel(image2, 1, 0, 85, 85, 85, 255);
            AssertPixel(image2, 2, 0, 170, 170, 170, 255);
            AssertPixel(image2, 3, 0, 255, 255, 255, 255);

            byte[] fourBit = BuildPng(4, 1, 4, 0, Row(0, PackSamples(new[] { 0, 1, 2, 15 }, 4)));
            Image image4 = TextureImageLoader.LoadBytes(fourBit);
            AssertPixel(image4, 0, 0, 0, 0, 0, 255);
            AssertPixel(image4, 1, 0, 17, 17, 17, 255);
            AssertPixel(image4, 2, 0, 34, 34, 34, 255);
            AssertPixel(image4, 3, 0, 255, 255, 255, 255);

            byte[] eightBit = BuildPng(2, 1, 8, 0, Row(0, new byte[] { 10, 200 }));
            Image image8 = TextureImageLoader.LoadBytes(eightBit);
            AssertPixel(image8, 0, 0, 10, 10, 10, 255);
            AssertPixel(image8, 1, 0, 200, 200, 200, 255);
        }

        /// <summary>
        ///     Verifies RGB, RGBA, gray-alpha and palette PNG color types with transparency.
        /// </summary>
        [Fact]
        public void LoadBytes_DecodesAllPngColorTypes()
        {
            Image rgb = TextureImageLoader.LoadBytes(BuildPng(2, 1, 8, 2, Row(0, new byte[] { 255, 0, 0, 0, 255, 0 })));
            AssertPixel(rgb, 0, 0, 255, 0, 0, 255);
            AssertPixel(rgb, 1, 0, 0, 255, 0, 255);

            Image rgba = TextureImageLoader.LoadBytes(BuildPng(2, 1, 8, 6, Row(0, new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 })));
            AssertPixel(rgba, 0, 0, 1, 2, 3, 4);
            AssertPixel(rgba, 1, 0, 5, 6, 7, 8);

            Image grayAlpha = TextureImageLoader.LoadBytes(BuildPng(2, 1, 8, 4, Row(0, new byte[] { 100, 50, 200, 75 })));
            AssertPixel(grayAlpha, 0, 0, 100, 100, 100, 50);
            AssertPixel(grayAlpha, 1, 0, 200, 200, 200, 75);

            byte[] palette = { 1, 2, 3, 4, 5, 6 };
            Image paletteImage = TextureImageLoader.LoadBytes(BuildPng(2, 1, 8, 3,
                Row(0, new byte[] { 0, 1 }), palette, new byte[] { 128 }));
            AssertPixel(paletteImage, 0, 0, 1, 2, 3, 128);
            AssertPixel(paletteImage, 1, 0, 4, 5, 6, 255);

            Image smallPalette = TextureImageLoader.LoadBytes(BuildPng(2, 1, 8, 3,
                Row(0, new byte[] { 0, 1 }), new byte[] { 10, 20, 30 }, new byte[] { 200 }));
            AssertPixel(smallPalette, 0, 0, 10, 20, 30, 200);
            AssertPixel(smallPalette, 1, 0, 0, 0, 0, 255);

            Image noPalette = TextureImageLoader.LoadBytes(BuildPng(1, 1, 8, 3, Row(0, new byte[] { 0 })));
            AssertPixel(noPalette, 0, 0, 0, 0, 0, 255);

            Image subBytePalette = TextureImageLoader.LoadBytes(BuildPng(2, 1, 4, 3,
                Row(0, PackSamples(new[] { 0, 1 }, 4)), new byte[] { 9, 8, 7, 6, 5, 4 }, new byte[] { 100, 200 }));
            AssertPixel(subBytePalette, 0, 0, 9, 8, 7, 100);
            AssertPixel(subBytePalette, 1, 0, 6, 5, 4, 200);
        }

        /// <summary>
        ///     Verifies every PNG scanline filter decodes multi-row RGBA data correctly.
        /// </summary>
        [Fact]
        public void LoadBytes_DecodesAllPngFilterTypes()
        {
            byte[][] rows =
            {
                new byte[] { 10, 20, 30, 40, 50, 60, 70, 80 },
                new byte[] { 20, 40, 60, 80, 100, 120, 140, 160 },
                new byte[] { 5, 15, 25, 35, 45, 55, 65, 75 }
            };
            for (int filter = 0; filter <= 4; filter++)
            {
                byte[] png = BuildPng(2, 3, 8, 6, ApplyFilter(rows, 2, 4, filter));
                Image image = TextureImageLoader.LoadBytes(png);
                Assert.Equal(2, image.Width);
                Assert.Equal(3, image.Height);
                for (int y = 0; y < 3; y++)
                {
                    AssertPixel(image, 0, y, rows[y][0], rows[y][1], rows[y][2], rows[y][3]);
                    AssertPixel(image, 1, y, rows[y][4], rows[y][5], rows[y][6], rows[y][7]);
                }
            }
        }

        /// <summary>
        ///     Verifies malformed PNG headers, chunks, zlib streams and filters are rejected.
        /// </summary>
        [Fact]
        public void LoadBytes_MalformedPngs_ThrowExpectedExceptions()
        {
            NotSupportedException compression = Assert.Throws<NotSupportedException>(() =>
                TextureImageLoader.LoadBytes(BuildPng(1, 1, 8, 0, Row(0, new byte[] { 0 }), compression: 1)));
            Assert.Contains("compression", compression.Message, StringComparison.OrdinalIgnoreCase);

            Assert.Throws<NotSupportedException>(() =>
                TextureImageLoader.LoadBytes(BuildPng(1, 1, 8, 0, Row(0, new byte[] { 0 }), filter: 1)));
            Assert.Throws<NotSupportedException>(() =>
                TextureImageLoader.LoadBytes(BuildPng(0, 1, 8, 0, Row(0, new byte[] { 0 }))));
            Assert.Throws<NotSupportedException>(() =>
                TextureImageLoader.LoadBytes(BuildPng(1, 1, 8, 0, Row(0, new byte[] { 0 }), interlace: 1)));
            Assert.Throws<NotSupportedException>(() =>
                TextureImageLoader.LoadBytes(BuildPng(1, 1, 16, 0, Row(0, new byte[] { 0 }))));
            Assert.Throws<NotSupportedException>(() =>
                TextureImageLoader.LoadBytes(BuildPng(1, 1, 8, 5, Row(0, new byte[] { 0 }))));
            Assert.Throws<NotSupportedException>(() =>
                TextureImageLoader.LoadBytes(BuildPng(1, 1, 4, 2, Row(0, new byte[] { 0 }))));

            Assert.Throws<InvalidDataException>(() =>
                TextureImageLoader.LoadBytes(BuildPng(1, 1, 8, 6, Row(5, new byte[] { 1, 2, 3, 4 }))));

            byte[] tinyIdat = BuildPng(1, 1, 8, 6, Array.Empty<byte>(), idatOverride: new byte[] { 0x01 });
            InvalidDataException invalidZlib = Assert.Throws<InvalidDataException>(() => TextureImageLoader.LoadBytes(tinyIdat));
            Assert.Contains("Invalid zlib stream", invalidZlib.Message);

            byte[] badHeader = BuildPng(1, 1, 8, 6, Array.Empty<byte>(),
                idatOverride: new byte[] { 0x00, 0x00, 0, 0, 0, 0 });
            InvalidDataException unsupportedZlib = Assert.Throws<InvalidDataException>(() => TextureImageLoader.LoadBytes(badHeader));
            Assert.Contains("Unsupported zlib header", unsupportedZlib.Message);

            byte[] shortDeflate = BuildPng(1, 1, 8, 6, Array.Empty<byte>(),
                idatOverride: new byte[] { 0x78, 0x9C, 0, 0, 0, 0 });
            InvalidDataException truncatedStream = Assert.Throws<InvalidDataException>(() => TextureImageLoader.LoadBytes(shortDeflate));
            Assert.Contains("Truncated zlib stream", truncatedStream.Message);

            byte[] presetsDeflate = BuildPng(1, 1, 8, 6, Array.Empty<byte>(),
                idatOverride: new byte[] { 0x78, 0xBB, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 });
            Assert.ThrowsAny<Exception>(() => TextureImageLoader.LoadBytes(presetsDeflate));

            byte[] shortRaw = BuildPng(1, 1, 8, 6, new byte[] { 0 });
            InvalidDataException truncatedData = Assert.Throws<InvalidDataException>(() => TextureImageLoader.LoadBytes(shortRaw));
            Assert.Contains("Truncated PNG image data", truncatedData.Message);

            byte[] invalidLength = new byte[16];
            Buffer.BlockCopy(PngSignature, 0, invalidLength, 0, PngSignature.Length);
            WriteUInt32BigEndian(invalidLength, 8, 100u);
            Encoding.ASCII.GetBytes("IHDR").CopyTo(invalidLength, 12);
            InvalidDataException chunkLength = Assert.Throws<InvalidDataException>(() => TextureImageLoader.LoadBytes(invalidLength));
            Assert.Contains("Invalid PNG chunk length", chunkLength.Message);
        }

        /// <summary>
        ///     Verifies JPEG signature dispatch and BMP fallback branches in LoadBytes.
        /// </summary>
        [Fact]
        public void LoadBytes_JpegAndBmpDispatchWork()
        {
            Assert.ThrowsAny<Exception>(() => TextureImageLoader.LoadBytes(new byte[] { 0xFF, 0xD8 }));
            Assert.Throws<InvalidDataException>(() => TextureImageLoader.LoadBytes(null));
            Assert.Throws<InvalidDataException>(() => TextureImageLoader.LoadBytes(new byte[] { 1 }));

            byte[] bmp = CreateBmp24(1, 1);
            Image image = TextureImageLoader.LoadBytes(bmp);
            Assert.Equal(1, image.Width);
            Assert.Equal(1, image.Height);
            AssertPixel(image, 0, 0, 255, 0, 0, 255);
        }

        /// <summary>
        ///     Verifies LoadFile reports a missing path without side effects.
        /// </summary>
        [Fact]
        public void LoadFile_WithMissingPath_Throws()
        {
            Assert.ThrowsAny<IOException>(() =>
                TextureImageLoader.LoadFile(Path.Combine(Path.GetTempPath(), "alis-missing-texture-" + Guid.NewGuid().ToString("N") + ".png")));
        }

        private static byte[] CreateBmp24(int width, int height)
        {
            int rowSize = (width * 3 + 3) / 4 * 4;
            int pixelSize = rowSize * height;
            byte[] bmp = new byte[54 + pixelSize];
            bmp[0] = (byte) 'B';
            bmp[1] = (byte) 'M';
            WriteUInt32LittleEndian(bmp, 2, (uint) bmp.Length);
            WriteUInt32LittleEndian(bmp, 10, 54);
            WriteUInt32LittleEndian(bmp, 14, 40);
            WriteUInt32LittleEndian(bmp, 18, (uint) width);
            WriteUInt32LittleEndian(bmp, 22, (uint) height);
            bmp[26] = 1;
            bmp[28] = 24;
            WriteUInt32LittleEndian(bmp, 34, (uint) pixelSize);
            bmp[54] = 0;
            bmp[55] = 0;
            bmp[56] = 255;
            return bmp;
        }

        private static void WriteUInt32LittleEndian(byte[] buffer, int offset, uint value)
        {
            buffer[offset] = (byte) value;
            buffer[offset + 1] = (byte) (value >> 8);
            buffer[offset + 2] = (byte) (value >> 16);
            buffer[offset + 3] = (byte) (value >> 24);
        }
    }
}
