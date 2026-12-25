using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using Alis.Core.Aspect.Memory;
using Alis.Core.Graphic;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Loads BMP images through the existing image module and decodes PNG images with the BCL.
    /// </summary>
    public static class TextureImageLoader
    {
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
            if (read == header.Length && IsPng(header))
            {
                return DecodePng(stream);
            }

            return Image.LoadImageFromResources(resourceName);
        }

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

        private static Image DecodePng(string path)
        {
            return DecodePng(File.ReadAllBytes(path));
        }

        private static Image DecodePng(Stream stream)
        {
            using MemoryStream memory = new MemoryStream();
            stream.CopyTo(memory);
            return DecodePng(memory.ToArray());
        }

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

            if (width <= 0 || height <= 0 || bitDepth != 8 || interlace != 0)
            {
                throw new NotSupportedException("Only non-interlaced 8-bit PNG images are supported.");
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

            int stride = width * channels;
            int expected = height * (stride + 1);
            byte[] raw = new byte[expected];
            using (ZLibStream zLib = new ZLibStream(new MemoryStream(idat.ToArray()), CompressionMode.Decompress))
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
            int bytesPerPixel = Math.Max(1, channels);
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

                WriteDecodedRow(current, rgba, y, width, colorType, palette, transparency);
                byte[] swap = previous;
                previous = current;
                current = swap;
            }

            return Image.FromRgba(width, height, rgba);
        }

        private static void WriteDecodedRow(byte[] row, byte[] rgba, int y, int width, int colorType, byte[] palette, byte[] transparency)
        {
            int output = y * width * 4;
            for (int x = 0; x < width; x++)
            {
                int index = output + x * 4;
                switch (colorType)
                {
                    case 0:
                        byte gray = row[x];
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
                        int paletteIndex = row[x];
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

        private static int ReadInt32BigEndian(byte[] data, int offset)
        {
            return (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
        }
    }
}
