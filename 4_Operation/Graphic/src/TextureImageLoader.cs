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

            using MemoryStream idat = new MemoryStream();
            PngState state = new PngState(idat);
            ReadPngChunks(bytes, state);
            ValidatePngHeader(state);
            int channels = GetPngChannels(state.ColorType);
            ValidatePngPixelFormat(state.BitDepth, state.ColorType);
            int stride = (state.Width * channels * state.BitDepth + 7) / 8;
            byte[] raw = InflatePngData(idat, state.Height * (stride + 1));
            byte[] rgba = new byte[state.Width * state.Height * 4];
            DecodePngRows(raw, state, channels, stride, rgba);
            return Image.FromRgba(state.Width, state.Height, rgba);
        }

        /// <summary>Parses PNG chunks into the decode state.</summary>
        private static void ReadPngChunks(byte[] bytes, PngState state)
        {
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

                if (type == "IEND")
                {
                    break;
                }

                ReadPngChunk(bytes, state, type, offset, length);
                offset += length + 4;
            }
        }

        /// <summary>Processes one PNG chunk payload.</summary>
        private static void ReadPngChunk(byte[] bytes, PngState state, string type, int offset, int length)
        {
            if (type == "IHDR")
            {
                ReadPngHeader(bytes, state, offset);
            }
            else if (type == "PLTE")
            {
                state.Palette = new byte[length];
                Buffer.BlockCopy(bytes, offset, state.Palette, 0, length);
            }
            else if (type == "tRNS")
            {
                state.Transparency = new byte[length];
                Buffer.BlockCopy(bytes, offset, state.Transparency, 0, length);
            }
            else if (type == "IDAT")
            {
                state.Idat.Write(bytes, offset, length);
            }
        }

        /// <summary>Reads PNG header fields and validates compression and filtering.</summary>
        private static void ReadPngHeader(byte[] bytes, PngState state, int offset)
        {
            state.Width = ReadInt32BigEndian(bytes, offset);
            state.Height = ReadInt32BigEndian(bytes, offset + 4);
            state.BitDepth = bytes[offset + 8];
            state.ColorType = bytes[offset + 9];
            int compression = bytes[offset + 10];
            int filter = bytes[offset + 11];
            state.Interlace = bytes[offset + 12];
            if (compression != 0 || filter != 0)
            {
                throw new NotSupportedException("Unsupported PNG compression or filter method.");
            }
        }

        /// <summary>Validates decoded PNG dimensions and interlace mode.</summary>
        private static void ValidatePngHeader(PngState state)
        {
            if (state.Width <= 0 || state.Height <= 0 || state.Interlace != 0)
            {
                throw new NotSupportedException("Only non-interlaced PNG images are supported.");
            }

            if (state.BitDepth != 1 && state.BitDepth != 2 && state.BitDepth != 4 && state.BitDepth != 8)
            {
                throw new NotSupportedException("Only 1, 2, 4 and 8-bit PNG images are supported.");
            }
        }

        /// <summary>Resolves the channel count for a PNG color type.</summary>
        private static int GetPngChannels(int colorType)
        {
            switch (colorType)
            {
                case 0:
                case 3:
                    return 1;
                case 2:
                    return 3;
                case 4:
                    return 2;
                case 6:
                    return 4;
                default:
                    throw new NotSupportedException("Unsupported PNG color type.");
            }
        }

        /// <summary>Validates sub-byte sample support for the PNG color type.</summary>
        private static void ValidatePngPixelFormat(int bitDepth, int colorType)
        {
            if (bitDepth != 8 && colorType != 0 && colorType != 3)
            {
                throw new NotSupportedException("Sub-byte PNG samples are only supported for grayscale and palette images.");
            }
        }

        /// <summary>Inflates and validates the expected PNG image data length.</summary>
        private static byte[] InflatePngData(MemoryStream idat, int expected)
        {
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

            return raw;
        }

        /// <summary>Unfilters PNG scanlines and converts them to RGBA pixels.</summary>
        private static void DecodePngRows(byte[] raw, PngState state, int channels, int stride, byte[] rgba)
        {
            byte[] previous = new byte[stride];
            byte[] current = new byte[stride];
            int bytesPerPixel = Math.Max(1, (channels * state.BitDepth + 7) / 8);
            for (int y = 0; y < state.Height; y++)
            {
                int rowStart = y * (stride + 1);
                int filterType = raw[rowStart];
                for (int x = 0; x < stride; x++)
                {
                    int value = raw[rowStart + 1 + x];
                    int left = x >= bytesPerPixel ? current[x - bytesPerPixel] : 0;
                    int up = previous[x];
                    int upLeft = x >= bytesPerPixel ? previous[x - bytesPerPixel] : 0;
                    current[x] = (byte) UnfilterPngByte(filterType, value, left, up, upLeft);
                }

                WriteDecodedRow(current, rgba, y, state.Width, state.ColorType, state.BitDepth,
                    state.Palette, state.Transparency);
                byte[] swap = previous;
                previous = current;
                current = swap;
            }
        }

        /// <summary>Applies one PNG scanline filter to a byte value.</summary>
        private static int UnfilterPngByte(int filterType, int value, int left, int up, int upLeft)
        {
            switch (filterType)
            {
                case 0:
                    return value;
                case 1:
                    return value + left;
                case 2:
                    return value + up;
                case 3:
                    return value + ((left + up) >> 1);
                case 4:
                    return value + PaethPredictor(left, up, upLeft);
                default:
                    throw new InvalidDataException("Invalid PNG filter type.");
            }
        }

        /// <summary>Decode state accumulated while reading PNG chunks.</summary>
        private sealed class PngState
        {
            /// <summary>Initializes a state that writes image data to the supplied stream.</summary>
            public PngState(MemoryStream idat)
            {
                Idat = idat;
            }

            /// <summary>Gets the image width.</summary>
            public int Width;

            /// <summary>Gets the image height.</summary>
            public int Height;

            /// <summary>Gets the sample bit depth.</summary>
            public int BitDepth;

            /// <summary>Gets the PNG color type.</summary>
            public int ColorType;

            /// <summary>Gets the interlace method.</summary>
            public int Interlace;

            /// <summary>Gets the decoded palette bytes.</summary>
            public byte[] Palette;

            /// <summary>Gets the decoded transparency bytes.</summary>
            public byte[] Transparency;

            /// <summary>Gets the concatenated IDAT stream.</summary>
            public MemoryStream Idat;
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
        /// <param name="palette">The palette</param>
        /// <param name="transparency">The transparency</param>
        private static void WriteDecodedRow(byte[] row, byte[] rgba, int y, int width, int colorType, int bitDepth, byte[] palette, byte[] transparency)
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
