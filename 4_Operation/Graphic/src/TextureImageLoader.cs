using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using Alis.Core.Aspect.Memory;
using Alis.Core.Graphic;

namespace Alis.Core.Graphic
{
    /// <summary>
    ///     Loads BMP images through the existing image module and decodes PNG images with the BCL.
    /// </summary>
    public static class TextureImageLoader
    {
        /// <summary>
        /// The png signature
        /// </summary>
        private static readonly byte[] PngSignature = {137, 80, 78, 71, 13, 10, 26, 10};

        /// <summary>
        ///     Loads an image from a project file.
        /// </summary>
        public static Image LoadFile(string path)
        {
            byte[] header = new byte[8];
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                int read = stream.Read(header, 0, header.Length);
                if (read >= 2 && IsJpeg(header))
                {
                    return JpegDecoder.Decode(File.ReadAllBytes(path));
                }

                if (read == header.Length && IsPng(header))
                {
                    return DecodePng(File.ReadAllBytes(path));
                }
            }

            return Image.Load(path);
        }

        /// <summary>
        ///     Loads an image from the embedded asset pack.
        /// </summary>
        public static Image LoadEmbedded(string resourceName)
        {
            using MemoryStream stream = AssetRegistry.GetResourceMemoryStreamByName(resourceName);
            byte[] header = new byte[8];
            int read = stream.Read(header, 0, header.Length);
            stream.Position = 0;
            if (read >= 2 && IsJpeg(header))
            {
                return DecodeJpeg(stream);
            }

            if (read == header.Length && IsPng(header))
            {
                return DecodePng(stream);
            }

            return Image.LoadImageFromResources(resourceName);
        }

        /// <summary>
        ///     Decodes image bytes from any supported format (BMP, PNG or baseline JPEG).
        /// </summary>
        public static Image LoadBytes(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 2)
            {
                throw new InvalidDataException("Not a valid image.");
            }

            if (IsJpeg(bytes))
            {
                return JpegDecoder.Decode(bytes);
            }

            if (bytes.Length >= PngSignature.Length && IsPng(bytes))
            {
                return DecodePng(bytes);
            }

            using MemoryStream stream = new MemoryStream(bytes, false);
            return Image.LoadFromStream(stream);
        }

        /// <summary>
        /// Opens the zlib stream using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <exception cref="InvalidDataException">Invalid zlib stream in PNG image.</exception>
        /// <exception cref="InvalidDataException">Truncated zlib stream in PNG image.</exception>
        /// <exception cref="InvalidDataException">Unsupported zlib header in PNG image.</exception>
        /// <returns>The stream</returns>
        private static Stream OpenZlibStream(byte[] data)
        {
            if (data == null || data.Length < 6)
            {
                throw new InvalidDataException("Invalid zlib stream in PNG image.");
            }

            int cmf = data[0];
            int flg = data[1];
            if ((cmf & 0x0F) != 8 || (((cmf << 8) | flg) % 31) != 0)
            {
                throw new InvalidDataException("Unsupported zlib header in PNG image.");
            }

            int offset = (flg & 0x20) != 0 ? 6 : 2;
            if (data.Length <= offset + 4)
            {
                throw new InvalidDataException("Truncated zlib stream in PNG image.");
            }

            return new DeflateStream(new MemoryStream(data, offset, data.Length - offset - 4, false),
                CompressionMode.Decompress);
        }

        /// <summary>
        /// Ises the png using the specified header
        /// </summary>
        /// <param name="header">The header</param>
        /// <returns>The bool</returns>
        private static bool IsPng(byte[] header)
        {
            if (header == null || header.Length < PngSignature.Length)
            {
                return false;
            }

            for (int i = 0; i < PngSignature.Length; i++)
            {
                if (header[i] != PngSignature[i])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Ises the jpeg using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <returns>The bool</returns>
        private static bool IsJpeg(byte[] data)
        {
            return data != null && data.Length >= 2 && data[0] == 0xFF && data[1] == 0xD8;
        }

        /// <summary>
        /// Decodes the jpeg using the specified stream
        /// </summary>
        /// <param name="stream">The stream</param>
        /// <returns>The image</returns>
        private static Image DecodeJpeg(Stream stream)
        {
            using MemoryStream memory = new MemoryStream();
            stream.CopyTo(memory);
            return JpegDecoder.Decode(memory.ToArray());
        }

        /// <summary>
        /// Decodes the png using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <returns>The image</returns>
        private static Image DecodePng(string path)
        {
            return DecodePng(File.ReadAllBytes(path));
        }

        /// <summary>
        /// Decodes the png using the specified stream
        /// </summary>
        /// <param name="stream">The stream</param>
        /// <returns>The image</returns>
        private static Image DecodePng(Stream stream)
        {
            using MemoryStream memory = new MemoryStream();
            stream.CopyTo(memory);
            return DecodePng(memory.ToArray());
        }

        /// <summary>
        /// Decodes the png using the specified bytes
        /// </summary>
        /// <param name="bytes">The bytes</param>
        /// <exception cref="InvalidDataException">Invalid PNG chunk length.</exception>
        /// <exception cref="InvalidDataException">Invalid PNG filter type.</exception>
        /// <exception cref="InvalidDataException">Not a valid PNG image.</exception>
        /// <exception cref="NotSupportedException">Only 1, 2, 4 and 8-bit PNG images are supported.</exception>
        /// <exception cref="NotSupportedException">Only non-interlaced PNG images are supported.</exception>
        /// <exception cref="NotSupportedException">Sub-byte PNG samples are only supported for grayscale and palette images.</exception>
        /// <exception cref="InvalidDataException">Truncated PNG image data.</exception>
        /// <exception cref="NotSupportedException">Unsupported PNG color type.</exception>
        /// <exception cref="NotSupportedException">Unsupported PNG compression or filter method.</exception>
        /// <returns>The image</returns>
        private static Image DecodePng(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 8 || !IsPng(bytes))
            {
                throw new InvalidDataException("Not a valid PNG image.");
            }

            int width = 0;
            int height = 0;
            int bitDepth = 0;
            int colorType = 0;
            int interlace = 0;
            byte[] palette = null;
            byte[] transparency = null;
            using MemoryStream idat = new MemoryStream();

            int offset = 8;
            while (offset + 8 <= bytes.Length)
            {
                int length = ReadInt32BigEndian(bytes, offset);
                string type = Encoding.ASCII.GetString(bytes, offset + 4, 4);
                offset += 8;
                if (length < 0 || offset + length + 4 > bytes.Length)
                {
                    throw new InvalidDataException("Invalid PNG chunk length.");
                }

                if (type == "IHDR")
                {
                    width = ReadInt32BigEndian(bytes, offset);
                    height = ReadInt32BigEndian(bytes, offset + 4);
                    bitDepth = bytes[offset + 8];
                    colorType = bytes[offset + 9];
                    int compression = bytes[offset + 10];
                    int filter = bytes[offset + 11];
                    interlace = bytes[offset + 12];
                    if (compression != 0 || filter != 0)
                    {
                        throw new NotSupportedException("Unsupported PNG compression or filter method.");
                    }
                }
                else if (type == "PLTE")
                {
                    palette = new byte[length];
                    Buffer.BlockCopy(bytes, offset, palette, 0, length);
                }
                else if (type == "tRNS")
                {
                    transparency = new byte[length];
                    Buffer.BlockCopy(bytes, offset, transparency, 0, length);
                }
                else if (type == "IDAT")
                {
                    idat.Write(bytes, offset, length);
                }
                else if (type == "IEND")
                {
                    break;
                }

                offset += length + 4;
            }

            if (width <= 0 || height <= 0 || interlace != 0)
            {
                throw new NotSupportedException("Only non-interlaced PNG images are supported.");
            }

            if (bitDepth != 1 && bitDepth != 2 && bitDepth != 4 && bitDepth != 8)
            {
                throw new NotSupportedException("Only 1, 2, 4 and 8-bit PNG images are supported.");
            }

            int channels;
            switch (colorType)
            {
                case 0:
                case 3:
                    channels = 1;
                    break;
                case 2:
                    channels = 3;
                    break;
                case 4:
                    channels = 2;
                    break;
                case 6:
                    channels = 4;
                    break;
                default:
                    throw new NotSupportedException("Unsupported PNG color type.");
            }

            if (bitDepth != 8 && colorType != 0 && colorType != 3)
            {
                throw new NotSupportedException("Sub-byte PNG samples are only supported for grayscale and palette images.");
            }

            int stride = (width * channels * bitDepth + 7) / 8;
            int expected = height * (stride + 1);
            byte[] raw = new byte[expected];
            using (Stream zLib = OpenZlibStream(idat.ToArray()))
            {
                int readTotal = 0;
                while (readTotal < expected)
                {
                    int read = zLib.Read(raw, readTotal, expected - readTotal);
                    if (read <= 0)
                    {
                        break;
                    }

                    readTotal += read;
                }

                if (readTotal < expected)
                {
                    throw new InvalidDataException("Truncated PNG image data.");
                }
            }

            byte[] previous = new byte[stride];
            byte[] current = new byte[stride];
            byte[] rgba = new byte[width * height * 4];
            int bytesPerPixel = Math.Max(1, (channels * bitDepth + 7) / 8);
            for (int y = 0; y < height; y++)
            {
                int rowStart = y * (stride + 1);
                int filterType = raw[rowStart];
                for (int x = 0; x < stride; x++)
                {
                    int value = raw[rowStart + 1 + x];
                    int left = x >= bytesPerPixel ? current[x - bytesPerPixel] : 0;
                    int up = previous[x];
                    int upLeft = x >= bytesPerPixel ? previous[x - bytesPerPixel] : 0;
                    switch (filterType)
                    {
                        case 0:
                            break;
                        case 1:
                            value += left;
                            break;
                        case 2:
                            value += up;
                            break;
                        case 3:
                            value += (left + up) >> 1;
                            break;
                        case 4:
                            value += PaethPredictor(left, up, upLeft);
                            break;
                        default:
                            throw new InvalidDataException("Invalid PNG filter type.");
                    }

                    current[x] = (byte) value;
                }

                WriteDecodedRow(current, rgba, y, width, colorType, bitDepth, channels, palette, transparency);
                byte[] swap = previous;
                previous = current;
                current = swap;
            }

            return Image.FromRgba(width, height, rgba);
        }

        /// <summary>
        /// Reads the png sample using the specified row
        /// </summary>
        /// <param name="row">The row</param>
        /// <param name="sampleIndex">The sample index</param>
        /// <param name="bitDepth">The bit depth</param>
        /// <param name="scaleToByte">The scale to byte</param>
        /// <returns>The int</returns>
        private static int ReadPngSample(byte[] row, int sampleIndex, int bitDepth, bool scaleToByte)
        {
            if (bitDepth == 8)
            {
                return row[sampleIndex];
            }

            int bitOffset = sampleIndex * bitDepth;
            int byteIndex = bitOffset >> 3;
            int shift = 8 - bitDepth - (bitOffset & 7);
            int mask = (1 << bitDepth) - 1;
            int value = (row[byteIndex] >> shift) & mask;
            if (!scaleToByte)
            {
                return value;
            }

            return bitDepth switch
            {
                1 => value == 0 ? 0 : 255,
                2 => value * 85,
                4 => value * 17,
                _ => value
            };
        }

        /// <summary>
        /// Writes the decoded row using the specified row
        /// </summary>
        /// <param name="row">The row</param>
        /// <param name="rgba">The rgba</param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="colorType">The color type</param>
        /// <param name="bitDepth">The bit depth</param>
        /// <param name="channels">The channels</param>
        /// <param name="palette">The palette</param>
        /// <param name="transparency">The transparency</param>
        private static void WriteDecodedRow(byte[] row, byte[] rgba, int y, int width, int colorType, int bitDepth, int channels, byte[] palette, byte[] transparency)
        {
            int output = y * width * 4;
            for (int x = 0; x < width; x++)
            {
                int index = output + x * 4;
                switch (colorType)
                {
                    case 0:
                        byte gray = (byte) ReadPngSample(row, x, bitDepth, true);
                        rgba[index] = gray;
                        rgba[index + 1] = gray;
                        rgba[index + 2] = gray;
                        rgba[index + 3] = 255;
                        break;
                    case 2:
                        rgba[index] = row[x * 3];
                        rgba[index + 1] = row[x * 3 + 1];
                        rgba[index + 2] = row[x * 3 + 2];
                        rgba[index + 3] = 255;
                        break;
                    case 3:
                    {
                        int paletteIndex = ReadPngSample(row, x, bitDepth, false);
                        if (palette != null && paletteIndex * 3 + 2 < palette.Length)
                        {
                            rgba[index] = palette[paletteIndex * 3];
                            rgba[index + 1] = palette[paletteIndex * 3 + 1];
                            rgba[index + 2] = palette[paletteIndex * 3 + 2];
                        }

                        rgba[index + 3] = transparency != null && paletteIndex < transparency.Length
                            ? transparency[paletteIndex]
                            : (byte) 255;
                        break;
                    }
                    case 4:
                        rgba[index] = row[x * 2];
                        rgba[index + 1] = row[x * 2];
                        rgba[index + 2] = row[x * 2];
                        rgba[index + 3] = row[x * 2 + 1];
                        break;
                    default:
                        rgba[index] = row[x * 4];
                        rgba[index + 1] = row[x * 4 + 1];
                        rgba[index + 2] = row[x * 4 + 2];
                        rgba[index + 3] = row[x * 4 + 3];
                        break;
                }
            }
        }

        /// <summary>
        /// Paeths the predictor using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="c">The </param>
        /// <returns>The int</returns>
        private static int PaethPredictor(int a, int b, int c)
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

        /// <summary>
        /// Reads the int 32 big endian using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="offset">The offset</param>
        /// <returns>The int</returns>
        private static int ReadInt32BigEndian(byte[] data, int offset)
        {
            return (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
        }
    }
}
