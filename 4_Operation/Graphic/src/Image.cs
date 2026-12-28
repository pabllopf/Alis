// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:Image.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.IO;
using Alis.Core.Aspect.Memory;

namespace Alis.Core.Graphic
{
    /// <summary>
    ///     The image class
    /// </summary>
    public class Image
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="Image" /> class
        /// </summary>
        /// <param name="width">The width of the image in pixels</param>
        /// <param name="height">The height of the image in pixels</param>
        /// <param name="data">The raw pixel data in RGBA format</param>
        private Image(int width, int height, byte[] data)
        {
            Width = width;
            Height = height;
            Data = data;
        }

        /// <summary>
        ///     Creates an image backed by raw RGBA pixel data.
        /// </summary>
        /// <param name="width">The image width in pixels.</param>
        /// <param name="height">The image height in pixels.</param>
        /// <param name="data">The raw pixel data in RGBA format (4 bytes per pixel).</param>
        /// <returns>The created image.</returns>
        public static Image FromRgba(int width, int height, byte[] data) => new Image(width, height, data);

        /// <summary>
        ///     Gets the value of the width
        /// </summary>
        public int Width { get; }

        /// <summary>
        ///     Gets the value of the height
        /// </summary>
        public int Height { get; }

        /// <summary>
        ///     Gets the value of the data
        /// </summary>
        public byte[] Data { get; }

        /// <summary>
        ///     Gets a read-only span over the pixel data.
        /// </summary>
        public ReadOnlySpan<byte> DataSpan => Data;

        /// <summary>
        ///     Loads the image from resources using the specified resource name
        /// </summary>
        /// <param name="resourceName">The name of the embedded resource to load</param>
        /// <exception cref="FileNotFoundException">Resource '{resourceName}' not found in 'assets.pack'.</exception>
        /// <exception cref="FileNotFoundException">Resource file 'assets.pack' not found in embedded resources.</exception>
        /// <returns>The loaded image instance</returns>
        public static Image LoadImageFromResources(string resourceName) => LoadFromStream(AssetRegistry.GetResourceMemoryStreamByName(resourceName));

        /// <summary>
        ///     Loads the from stream using the specified stream
        /// </summary>
        /// <param name="stream">The stream containing the BMP image data</param>
        /// <exception cref="InvalidDataException">Not a valid BMP file (missing BM header)</exception>
        /// <exception cref="NotSupportedException">Unsupported BMP compression type: {compression}</exception>
        /// <returns>The loaded image instance</returns>
        public static Image LoadFromStream(Stream stream)
        {
            using (BinaryReader reader = new BinaryReader(stream))
            {
                BmpHeader header = ReadBmpHeader(reader);
                ReadOnlySpan<byte> palette = LoadPalette(reader, header.HeaderSize, header.BitsPerPixel);
                byte[] rawData = DecodeBmpData(reader, header, palette);

                // BMP files with a positive height store rows bottom-up; normalize every
                // decoded BMP to the top-down row order used by PNG/JPEG and the previews.
                if (!header.TopDown)
                {
                    FlipRowsVertical(rawData, header.Width, header.Height);
                }

                return new Image(header.Width, header.Height, rawData);
            }
        }

        /// <summary>
        /// Reads the bmp header using the specified reader
        /// </summary>
        /// <param name="reader">The reader</param>
        /// <exception cref="InvalidDataException">Not a valid BMP file (missing BM header)</exception>
        /// <returns>The bmp header</returns>
        private static BmpHeader ReadBmpHeader(BinaryReader reader)
        {
            if (reader.ReadByte() != 'B' || reader.ReadByte() != 'M')
            {
                throw new InvalidDataException("Not a valid BMP file (missing BM header)");
            }

            reader.BaseStream.Seek(10, SeekOrigin.Begin);
            int pixelDataOffset = reader.ReadInt32();
            reader.BaseStream.Seek(14, SeekOrigin.Begin);
            int headerSize = reader.ReadInt32();
            reader.BaseStream.Seek(18, SeekOrigin.Begin);
            int width = reader.ReadInt32();
            int height = reader.ReadInt32();
            bool topDown = height < 0;
            if (height < 0)
            {
                height = -height;
            }

            reader.BaseStream.Seek(28, SeekOrigin.Begin);
            short bitsPerPixel = reader.ReadInt16();
            reader.BaseStream.Seek(30, SeekOrigin.Begin);
            int compression = reader.ReadInt32();
            return new BmpHeader
            {
                PixelDataOffset = pixelDataOffset,
                HeaderSize = headerSize,
                Width = width,
                Height = height,
                TopDown = topDown,
                BitsPerPixel = bitsPerPixel,
                Compression = compression
            };
        }

        /// <summary>
        /// Decodes the bmp data using the specified reader
        /// </summary>
        /// <param name="reader">The reader</param>
        /// <param name="header">The header</param>
        /// <param name="palette">The palette</param>
        /// <exception cref="NotSupportedException">Unsupported BMP compression type: {compression}</exception>
        /// <returns>The raw data</returns>
        private static byte[] DecodeBmpData(BinaryReader reader, BmpHeader header, ReadOnlySpan<byte> palette)
        {
            short bitsPerPixel = header.BitsPerPixel;
            int width = header.Width;
            int height = header.Height;
            int compression = header.Compression;
            int bytesPerPixel = bitsPerPixel / 8;
            int rowPadded = (width * bitsPerPixel + 31) / 32 * 4;
            byte[] rawData = new byte[height * width * 4];
            if (compression == 3)
            {
                reader.BaseStream.Seek(header.HeaderSize + 14, SeekOrigin.Begin);
                int[] bitfieldsMasks = new int[bitsPerPixel == 32 ? 4 : 3];
                for (int i = 0; i < bitfieldsMasks.Length; i++)
                {
                    bitfieldsMasks[i] = reader.ReadInt32();
                }
            }

            if (compression == 0 || compression == 1 || compression == 2 || compression == 3)
            {
                reader.BaseStream.Seek(header.PixelDataOffset, SeekOrigin.Begin);
            }

            if (compression == 0 || compression == 3)
            {
                LoadBmpRgb(reader, width, height, bitsPerPixel, rawData, palette, rowPadded, bytesPerPixel);
            }
            else if ((compression == 1) && (bitsPerPixel == 8))
            {
                LoadBmpRle8(reader, width, height, rawData, palette);
            }
            else if ((compression == 2) && (bitsPerPixel == 4))
            {
                LoadBmpRle4(reader, width, height, rawData, palette);
            }
            else
            {
                throw new NotSupportedException($"Unsupported BMP compression type: {compression}");
            }

            return rawData;
        }

        /// <summary>
        /// The bmp header
        /// </summary>
        private struct BmpHeader
        {
            /// <summary>
            /// The pixel data offset
            /// </summary>
            public int PixelDataOffset;
            /// <summary>
            /// The header size
            /// </summary>
            public int HeaderSize;
            /// <summary>
            /// The width
            /// </summary>
            public int Width;
            /// <summary>
            /// The height
            /// </summary>
            public int Height;
            /// <summary>
            /// The top down
            /// </summary>
            public bool TopDown;
            /// <summary>
            /// The bits per pixel
            /// </summary>
            public short BitsPerPixel;
            /// <summary>
            /// The compression
            /// </summary>
            public int Compression;
        }
        /// <summary>
        ///     Loads the path
        /// </summary>
        /// <param name="path">The file path to the BMP image</param>
        /// <returns>The loaded image</returns>
        public static Image Load(string path)
        {
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read))
            {
                return LoadFromStream(stream);
            }
        }

        /// <summary>
        /// Flips the rows vertical using the specified rgba
        /// </summary>
        /// <param name="rgba">The rgba</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        private static void FlipRowsVertical(byte[] rgba, int width, int height)
        {
            if (rgba == null || width <= 0 || height <= 1)
            {
                return;
            }

            int rowSize = width * 4;
            if (rgba.Length < rowSize * height)
            {
                return;
            }

            byte[] scratch = new byte[rowSize];
            for (int top = 0, bottom = height - 1; top < bottom; top++, bottom--)
            {
                int topOffset = top * rowSize;
                int bottomOffset = bottom * rowSize;
                Buffer.BlockCopy(rgba, topOffset, scratch, 0, rowSize);
                Buffer.BlockCopy(rgba, bottomOffset, rgba, topOffset, rowSize);
                Buffer.BlockCopy(scratch, 0, rgba, bottomOffset, rowSize);
            }
        }

        /// <summary>
        /// Loads the palette using the specified reader
        /// </summary>
        /// <param name="reader">The reader</param>
        /// <param name="headerSize">The header size</param>
        /// <param name="bitsPerPixel">The bits per pixel</param>
        /// <returns>The palette</returns>
        private static byte[] LoadPalette(BinaryReader reader, int headerSize, short bitsPerPixel)
        {
            int paletteSize = 0;
            if (bitsPerPixel == 8)
            {
                paletteSize = 256;
            }
            else if (bitsPerPixel == 4)
            {
                paletteSize = 16;
            }
            else if (bitsPerPixel == 1)
            {
                paletteSize = 2;
            }

            if (paletteSize == 0)
            {
                return Array.Empty<byte>();
            }

            reader.BaseStream.Seek(headerSize + 14, SeekOrigin.Begin);
            byte[] palette = new byte[paletteSize * 4];
            for (int i = 0; i < paletteSize; i++)
            {
                byte blue = reader.ReadByte();
                byte green = reader.ReadByte();
                byte red = reader.ReadByte();
                reader.ReadByte();
                int offset = i * 4;
                palette[offset] = red;
                palette[offset + 1] = green;
                palette[offset + 2] = blue;
                palette[offset + 3] = 255;
            }

            return palette;
        }

        /// <summary>
        ///     Loads the bmp rgb using the specified reader
        /// </summary>
        /// <param name="reader">The binary reader used to read the BMP data</param>
        /// <param name="width">The width of the image in pixels</param>
        /// <param name="height">The height of the image in pixels</param>
        /// <param name="bitsPerPixel">The number of bits per pixel</param>
        /// <param name="rawData">The raw pixel data array to fill</param>
        /// <param name="palette">The color palette for indexed formats</param>
        /// <param name="rowPadded">The padded row size in bytes</param>
        /// <param name="bytesPerPixel">The number of bytes per pixel</param>
        /// <exception cref="NotSupportedException">Unsupported bits per pixel: {bitsPerPixel}</exception>
        private static void LoadBmpRgb(BinaryReader reader, int width, int height, short bitsPerPixel, Span<byte> rawData, ReadOnlySpan<byte> palette, int rowPadded, int bytesPerPixel)
        {
            for (int y = 0; y < height; y++)
            {
                // Rows are written in BMP storage order; LoadFromStream normalizes bottom-up
                // files to top-down after decoding.
                int row = y;
                switch (bitsPerPixel)
                {
                    case 24:
                    case 32:
                        LoadRgbRow(reader, width, row, bitsPerPixel == 32, rawData);
                        SkipPadding(reader, rowPadded, width * bytesPerPixel);
                        break;
                    case 8 when palette.Length > 0:
                        LoadIndexedRow(reader, width, row, palette, rawData);
                        SkipPadding(reader, rowPadded, width);
                        break;
                    case 4 when palette.Length > 0:
                        Load4BitRow(reader, width, row, palette, rawData);
                        SkipPadding(reader, rowPadded, (width + 1) / 2);
                        break;
                    case 1 when palette.Length > 0:
                        Load1BitRow(reader, width, row, palette, rawData);
                        SkipPadding(reader, rowPadded, (width + 7) / 8);
                        break;
                    default:
                        throw new NotSupportedException($"Unsupported bits per pixel: {bitsPerPixel}");
                }
            }
        }

        /// <summary>
        /// Loads the rgb row using the specified reader
        /// </summary>
        /// <param name="reader">The reader</param>
        /// <param name="width">The width</param>
        /// <param name="row">The row</param>
        /// <param name="hasAlpha">The has alpha</param>
        /// <param name="rawData">The raw data</param>
        private static void LoadRgbRow(BinaryReader reader, int width, int row, bool hasAlpha, Span<byte> rawData)
        {
            for (int x = 0; x < width; x++)
            {
                byte blue = reader.ReadByte();
                byte green = reader.ReadByte();
                byte red = reader.ReadByte();
                byte alpha = hasAlpha ? reader.ReadByte() : (byte) 255;
                int index = (row * width + x) * 4;
                rawData[index + 0] = red;
                rawData[index + 1] = green;
                rawData[index + 2] = blue;
                rawData[index + 3] = alpha;
            }
        }

        /// <summary>
        /// Loads the indexed row using the specified reader
        /// </summary>
        /// <param name="reader">The reader</param>
        /// <param name="width">The width</param>
        /// <param name="row">The row</param>
        /// <param name="palette">The palette</param>
        /// <param name="rawData">The raw data</param>
        private static void LoadIndexedRow(BinaryReader reader, int width, int row, ReadOnlySpan<byte> palette, Span<byte> rawData)
        {
            for (int x = 0; x < width; x++)
            {
                byte colorIndex = reader.ReadByte();
                int index = (row * width + x) * 4;
                rawData[index + 0] = palette[(colorIndex) * 4 + 0];
                rawData[index + 1] = palette[(colorIndex) * 4 + 1];
                rawData[index + 2] = palette[(colorIndex) * 4 + 2];
                rawData[index + 3] = palette[(colorIndex) * 4 + 3];
            }
        }

        /// <summary>
        /// Loads the 4 bit row using the specified reader
        /// </summary>
        /// <param name="reader">The reader</param>
        /// <param name="width">The width</param>
        /// <param name="row">The row</param>
        /// <param name="palette">The palette</param>
        /// <param name="rawData">The raw data</param>
        private static void Load4BitRow(BinaryReader reader, int width, int row, ReadOnlySpan<byte> palette, Span<byte> rawData)
        {
            for (int x = 0; x < width; x += 2)
            {
                byte b = reader.ReadByte();
                for (int i = 0; (i < 2) && (x + i < width); i++)
                {
                    byte colorIndex = (byte) (i == 0 ? b >> 4 : b & 0x0F);
                    int index = (row * width + x + i) * 4;
                    rawData[index + 0] = palette[(colorIndex) * 4 + 0];
                    rawData[index + 1] = palette[(colorIndex) * 4 + 1];
                    rawData[index + 2] = palette[(colorIndex) * 4 + 2];
                    rawData[index + 3] = palette[(colorIndex) * 4 + 3];
                }
            }
        }

        /// <summary>
        /// Loads the 1 bit row using the specified reader
        /// </summary>
        /// <param name="reader">The reader</param>
        /// <param name="width">The width</param>
        /// <param name="row">The row</param>
        /// <param name="palette">The palette</param>
        /// <param name="rawData">The raw data</param>
        private static void Load1BitRow(BinaryReader reader, int width, int row, ReadOnlySpan<byte> palette, Span<byte> rawData)
        {
            for (int x = 0; x < width; x += 8)
            {
                byte b = reader.ReadByte();
                for (int i = 0; (i < 8) && (x + i < width); i++)
                {
                    byte colorIndex = (byte) ((b >> (7 - i)) & 0x01);
                    int index = (row * width + x + i) * 4;
                    rawData[index + 0] = palette[(colorIndex) * 4 + 0];
                    rawData[index + 1] = palette[(colorIndex) * 4 + 1];
                    rawData[index + 2] = palette[(colorIndex) * 4 + 2];
                    rawData[index + 3] = palette[(colorIndex) * 4 + 3];
                }
            }
        }

        /// <summary>
        /// Skips the padding using the specified reader
        /// </summary>
        /// <param name="reader">The reader</param>
        /// <param name="rowPadded">The row padded</param>
        /// <param name="rowSize">The row size</param>
        private static void SkipPadding(BinaryReader reader, int rowPadded, int rowSize)
        {
            int padding = rowPadded - rowSize;
            if (padding > 0)
            {
                reader.BaseStream.Seek(padding, SeekOrigin.Current);
            }
        }

        /// <summary>
        ///     Loads the bmp rle 8 using the specified reader
        /// </summary>
        /// <param name="reader">The binary reader used to read the BMP data</param>
        /// <param name="width">The width of the image in pixels</param>
        /// <param name="height">The height of the image in pixels</param>
        /// <param name="bitsPerPixel">The number of bits per pixel</param>
        /// <param name="rawData">The raw pixel data array to fill</param>
        /// <param name="palette">The color palette for indexed formats</param>
        /// <param name="rowPadded">The padded row size in bytes</param>
        /// <param name="bytesPerPixel">The number of bytes per pixel</param>
        private static void LoadBmpRle8(BinaryReader reader, int width, int height, Span<byte> rawData, ReadOnlySpan<byte> palette)
        {
            int x = 0, y = 0; // Corrected: start from the first row
            while ((reader.BaseStream.Position < reader.BaseStream.Length) && (y < height))
            {
                byte count = reader.ReadByte();
                byte value = reader.ReadByte();
                if (count > 0)
                {
                    WriteEncodedPixels(reader, palette, rawData, width, ref x, y, count);
                }
                else
                {
                    HandleEscapeCode(reader, palette, rawData, width, ref x, ref y, value);
                }
            }
        }

        /// <summary>
        /// Writes the encoded pixels using the specified reader
        /// </summary>
        /// <param name="reader">The reader</param>
        /// <param name="palette">The palette</param>
        /// <param name="rawData">The raw data</param>
        /// <param name="width">The width</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        private static void WriteEncodedPixels(BinaryReader reader, ReadOnlySpan<byte> palette, Span<byte> rawData, int width, ref int x, int y, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (x >= width)
                {
                    x = 0;
                    y++;
                }

                int index = (y * width + x) * 4;
                rawData[index + 0] = palette[(reader.ReadByte()) * 4 + 0];
                rawData[index + 1] = palette[(reader.ReadByte()) * 4 + 1];
                rawData[index + 2] = palette[(reader.ReadByte()) * 4 + 2];
                rawData[index + 3] = palette[(reader.ReadByte()) * 4 + 3];
                x++;
            }
        }

        /// <summary>
        /// Handles the escape code using the specified reader
        /// </summary>
        /// <param name="reader">The reader</param>
        /// <param name="palette">The palette</param>
        /// <param name="rawData">The raw data</param>
        /// <param name="width">The width</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="value">The value</param>
        private static void HandleEscapeCode(BinaryReader reader, ReadOnlySpan<byte> palette, Span<byte> rawData, int width, ref int x, ref int y, byte value)
        {
            if (value == 0) // End of line
            {
                x = 0;
                y++;
            }
            else if (value == 2) // Delta
            {
                byte dx = reader.ReadByte();
                byte dy = reader.ReadByte();
                x += dx;
                y += dy;
            }
            else // Absolute mode
            {
                int absCount = value;
                WriteAbsolutePixels(reader, palette, rawData, width, ref x, y, absCount);
                if ((absCount & 1) == 1)
                {
                    reader.ReadByte(); // Padding
                }
            }
        }

        /// <summary>
        /// Writes the absolute pixels using the specified reader
        /// </summary>
        /// <param name="reader">The reader</param>
        /// <param name="palette">The palette</param>
        /// <param name="rawData">The raw data</param>
        /// <param name="width">The width</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="absCount">The abs count</param>
        private static void WriteAbsolutePixels(BinaryReader reader, ReadOnlySpan<byte> palette, Span<byte> rawData, int width, ref int x, int y, int absCount)
        {
            for (int i = 0; i < absCount; i++)
            {
                if (x >= width)
                {
                    x = 0;
                    y++;
                }

                int index = (y * width + x) * 4;
                byte absValue = reader.ReadByte();
                rawData[index + 0] = palette[(absValue) * 4 + 0];
                rawData[index + 1] = palette[(absValue) * 4 + 1];
                rawData[index + 2] = palette[(absValue) * 4 + 2];
                rawData[index + 3] = palette[(absValue) * 4 + 3];
                x++;
            }
        }

        /// <summary>
        ///     Loads the bmp rle 4 using the specified reader
        /// </summary>
        /// <param name="reader">The binary reader used to read the BMP data</param>
        /// <param name="width">The width of the image in pixels</param>
        /// <param name="height">The height of the image in pixels</param>
        /// <param name="bitsPerPixel">The number of bits per pixel</param>
        /// <param name="rawData">The raw pixel data array to fill</param>
        /// <param name="palette">The color palette for indexed formats</param>
        /// <param name="rowPadded">The padded row size in bytes</param>
        /// <param name="bytesPerPixel">The number of bytes per pixel</param>
        private static void LoadBmpRle4(BinaryReader reader, int width, int height, Span<byte> rawData, ReadOnlySpan<byte> palette)
        {
            int x = 0, y = 0; // Corrected: start from the first row
            while ((reader.BaseStream.Position < reader.BaseStream.Length) && (y < height))
            {
                byte count = reader.ReadByte();
                byte value = reader.ReadByte();
                if (count > 0)
                {
                    WriteRle4Pixels(palette, rawData, width, ref x, y, count, value);
                }
                else
                {
                    HandleRle4EscapeCode(reader, palette, rawData, width, ref x, ref y, value);
                }
            }
        }

        /// <summary>
        /// Writes the rle 4 pixels using the specified palette
        /// </summary>
        /// <param name="palette">The palette</param>
        /// <param name="rawData">The raw data</param>
        /// <param name="width">The width</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="count">The count</param>
        /// <param name="value">The value</param>
        private static void WriteRle4Pixels(ReadOnlySpan<byte> palette, Span<byte> rawData, int width, ref int x, int y, int count, byte value)
        {
            byte first = (byte)(value >> 4);
            byte second = (byte)(value & 0x0F);
            for (int i = 0; i < count; i++)
            {
                byte colorIndex = i % 2 == 0 ? first : second;
                if (x >= width)
                {
                    x = 0;
                    y++;
                }

                int index = (y * width + x) * 4;
                rawData[index + 0] = palette[(colorIndex) * 4 + 0];
                rawData[index + 1] = palette[(colorIndex) * 4 + 1];
                rawData[index + 2] = palette[(colorIndex) * 4 + 2];
                rawData[index + 3] = palette[(colorIndex) * 4 + 3];
                x++;
            }
        }

        /// <summary>
        /// Handles the rle 4 escape code using the specified reader
        /// </summary>
        /// <param name="reader">The reader</param>
        /// <param name="palette">The palette</param>
        /// <param name="rawData">The raw data</param>
        /// <param name="width">The width</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="value">The value</param>
        private static void HandleRle4EscapeCode(BinaryReader reader, ReadOnlySpan<byte> palette, Span<byte> rawData, int width, ref int x, ref int y, byte value)
        {
            if (value == 0) // End of line
            {
                x = 0;
                y++;
            }
            else if (value == 2) // Delta
            {
                byte dx = reader.ReadByte();
                byte dy = reader.ReadByte();
                x += dx;
                y += dy;
            }
            else // Absolute mode
            {
                int absCount = value;
                WriteRle4AbsolutePixels(reader, palette, rawData, width, ref x, y, absCount);
                if ((absCount & 3) == 1 || (absCount & 3) == 2)
                {
                    reader.ReadByte(); // Padding
                }
            }
        }

        /// <summary>
        /// Writes the rle 4 absolute pixels using the specified reader
        /// </summary>
        /// <param name="reader">The reader</param>
        /// <param name="palette">The palette</param>
        /// <param name="rawData">The raw data</param>
        /// <param name="width">The width</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="absCount">The abs count</param>
        private static void WriteRle4AbsolutePixels(BinaryReader reader, ReadOnlySpan<byte> palette, Span<byte> rawData, int width, ref int x, int y, int absCount)
        {
            int pairs = (absCount + 1) / 2;
            for (int i = 0; i < pairs; i++)
            {
                byte absValue = reader.ReadByte();
                byte first = (byte)(absValue >> 4);
                byte second = (byte)(absValue & 0x0F);
                for (int j = 0; (j < 2) && (i * 2 + j < absCount); j++)
                {
                    byte colorIndex = j == 0 ? first : second;
                    if (x >= width)
                    {
                        x = 0;
                        y++;
                    }

                    int index = (y * width + x) * 4;
                    rawData[index + 0] = palette[(colorIndex) * 4 + 0];
                    rawData[index + 1] = palette[(colorIndex) * 4 + 1];
                    rawData[index + 2] = palette[(colorIndex) * 4 + 2];
                    rawData[index + 3] = palette[(colorIndex) * 4 + 3];
                    x++;
                }
            }
        }
    }
}