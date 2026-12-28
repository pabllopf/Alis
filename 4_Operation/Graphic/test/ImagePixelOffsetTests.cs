//  --------------------------------------------------------------------------
//  File:ImagePixelOffsetTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.IO;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>Regression tests for seeking to the BMP pixel-data offset before decoding rows.</summary>
    public class ImagePixelOffsetTests
    {
        /// <summary>
        ///     A 32-bit BMP row must decode from its declared pixel offset without leaking header bytes
        ///     into the first row (which previously shifted every row and wrapped edge pixels).
        /// </summary>
        [Fact]
        public void Load_ShouldReadPixelsStartingAtDeclaredOffset()
        {
            const int width = 8;
            const int height = 3;
            byte[] bytes = BuildBmp32(width, height, 70);
            using MemoryStream stream = new MemoryStream(bytes);
            Image image = LoadFromStream(stream);

            Assert.Equal(width, image.Width);
            Assert.Equal(height, image.Height);
            for (int dataY = 0; dataY < height; dataY++)
            {
                // Decoded images are normalized to top-down rows: row 0 is the image top.
                int logicalY = dataY;
                for (int x = 0; x < width; x++)
                {
                    int index = (dataY * width + x) * 4;
                    Assert.Equal((byte) (10 + x), image.Data[index]);
                    Assert.Equal((byte) (20 + logicalY), image.Data[index + 1]);
                    Assert.Equal(80, image.Data[index + 2]);
                    Assert.Equal((byte) (150 + x), image.Data[index + 3]);
                }
            }
        }

        /// <summary>
        /// Loads the from stream using the specified stream
        /// </summary>
        /// <param name="stream">The stream</param>
        /// <returns>The image</returns>
        private static Image LoadFromStream(Stream stream)
        {
            // Image exposes only path and resource loaders publicly; write the same bytes to a temp file.
            string path = Path.Combine(Path.GetTempPath(), "alis_pixel_offset_" + Guid.NewGuid().ToString("N") + ".bmp");
            try
            {
                using (FileStream output = File.Create(path))
                {
                    stream.Position = 0;
                    stream.CopyTo(output);
                }

                return Image.Load(path);
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }

        /// <summary>
        /// Builds the bmp 32 using the specified width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="extraHeaderBytes">The extra header bytes</param>
        /// <returns>The data</returns>
        private static byte[] BuildBmp32(int width, int height, int extraHeaderBytes)
        {
            int pixelOffset = 54 + extraHeaderBytes;
            int rowSize = width * 4;
            int pixelSize = rowSize * height;
            byte[] data = new byte[pixelOffset + pixelSize];
            data[0] = (byte) 'B';
            data[1] = (byte) 'M';
            WriteInt(data, 2, data.Length);
            WriteInt(data, 10, pixelOffset);
            WriteInt(data, 14, 40);
            WriteInt(data, 18, width);
            WriteInt(data, 22, height);
            data[26] = 1;
            data[28] = 32;
            WriteInt(data, 30, 0);
            WriteInt(data, 34, pixelSize);
            // Non-zero bytes in the extra header region would corrupt pixel rows if read.
            for (int i = 54; i < pixelOffset; i++)
            {
                data[i] = 0xCC;
            }

            // Bottom-up rows as stored by the generated BMP writer.
            for (int fileRow = 0; fileRow < height; fileRow++)
            {
                int logicalY = height - 1 - fileRow;
                for (int x = 0; x < width; x++)
                {
                    int offset = pixelOffset + fileRow * rowSize + x * 4;
                    data[offset] = 80;
                    data[offset + 1] = (byte) (20 + logicalY);
                    data[offset + 2] = (byte) (10 + x);
                    data[offset + 3] = (byte) (150 + x);
                }
            }

            return data;
        }

        /// <summary>
        /// Writes the int using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="offset">The offset</param>
        /// <param name="value">The value</param>
        private static void WriteInt(byte[] data, int offset, int value)
        {
            data[offset] = (byte) (value & 0xFF);
            data[offset + 1] = (byte) ((value >> 8) & 0xFF);
            data[offset + 2] = (byte) ((value >> 16) & 0xFF);
            data[offset + 3] = (byte) ((value >> 24) & 0xFF);
        }
    }
}
