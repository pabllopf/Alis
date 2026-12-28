//  --------------------------------------------------------------------------
//  File:ImageLoadingTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.IO;
using Alis.Core.Graphic;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Ui
{
    /// <summary>Regression tests for BMP pixel loading in the engine image decoder.</summary>
    public class ImageLoadingTests
    {
        /// <summary>Rows must start at the declared pixel-data offset instead of reading header bytes.</summary>
        [Fact]
        public void LoadShouldNotShiftRowsWhenHeaderHasExtraBytes()
        {
            const int width = 7;
            const int height = 3;
            const int pixelOffset = 54 + 20;
            int rowSize = width * 4;
            byte[] bytes = new byte[pixelOffset + rowSize * height];
            bytes[0] = (byte) 'B';
            bytes[1] = (byte) 'M';
            WriteInt(bytes, 2, bytes.Length);
            WriteInt(bytes, 10, pixelOffset);
            WriteInt(bytes, 14, 40);
            WriteInt(bytes, 18, width);
            WriteInt(bytes, 22, height);
            bytes[26] = 1;
            bytes[28] = 32;
            WriteInt(bytes, 30, 0);
            WriteInt(bytes, 34, rowSize * height);
            for (int i = 54; i < pixelOffset; i++)
            {
                bytes[i] = 0x7F;
            }

            for (int fileRow = 0; fileRow < height; fileRow++)
            {
                int logicalY = height - 1 - fileRow;
                for (int x = 0; x < width; x++)
                {
                    int offset = pixelOffset + fileRow * rowSize + x * 4;
                    bytes[offset] = (byte) (90 + x);
                    bytes[offset + 1] = (byte) (40 + logicalY);
                    bytes[offset + 2] = (byte) (10 + logicalY * 10 + x);
                    bytes[offset + 3] = 255;
                }
            }

            string path = Path.Combine(Path.GetTempPath(), "alis_bmp_offset_" + Guid.NewGuid().ToString("N") + ".bmp");
            try
            {
                File.WriteAllBytes(path, bytes);
                Image image = Image.Load(path);
                Assert.Equal(width, image.Width);
                Assert.Equal(height, image.Height);
                // Decoded images are normalized to top-down rows: row 0 is the image top.
                for (int dataY = 0; dataY < height; dataY++)
                {
                    int logicalY = dataY;
                    for (int x = 0; x < width; x++)
                    {
                        int index = (dataY * width + x) * 4;
                        Assert.Equal((byte) (10 + logicalY * 10 + x), image.Data[index]);
                        Assert.Equal((byte) (40 + logicalY), image.Data[index + 1]);
                        Assert.Equal((byte) (90 + x), image.Data[index + 2]);
                    }
                }
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }

        /// <summary>The generated UI icon set is embedded and decodes with exact 32x32 dimensions.</summary>
        [Fact]
        public void ShouldLoadGeneratedGuideIconFromAssetPack()
        {
            Image image = Image.LoadImageFromResources("ui_i_guide.bmp");
            Assert.NotNull(image);
            Assert.Equal(32, image.Width);
            Assert.Equal(32, image.Height);
            Image keys = Image.LoadImageFromResources("ui_i_keys.bmp");
            Assert.NotNull(keys);
            Image tech = Image.LoadImageFromResources("ui_i_tech.bmp");
            Assert.NotNull(tech);
            Image faction = Image.LoadImageFromResources("ui_i_faction.bmp");
            Assert.NotNull(faction);
        }

        /// <summary>The refined Spartan emblem, backgrounds and minimap ring decode with updated sizes.</summary>
        [Fact]
        public void ShouldLoadRefinedSpartanEmblemBackgroundsAndMinimapRing()
        {
            Image emblem = Image.LoadImageFromResources("ui_emblem.bmp");
            Assert.NotNull(emblem);
            Assert.Equal(160, emblem.Width);
            Assert.Equal(160, emblem.Height);
            Image main = Image.LoadImageFromResources("ui_bg_main.bmp");
            Assert.NotNull(main);
            Assert.Equal(1280, main.Width);
            Assert.Equal(720, main.Height);
            Image campaign = Image.LoadImageFromResources("ui_bg_campaign.bmp");
            Assert.NotNull(campaign);
            Assert.Equal(1280, campaign.Width);
            Assert.Equal(720, campaign.Height);
            Image ring = Image.LoadImageFromResources("ui_minimap_ring.bmp");
            Assert.NotNull(ring);
            Assert.Equal(152, ring.Width);
            Assert.Equal(152, ring.Height);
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
