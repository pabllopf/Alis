// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImageRleEdgeCoverageTests.cs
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

using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     The image rle edge coverage tests class
    /// </summary>
    public partial class ImageTest
    {
        /// <summary>
        ///     Tests that RLE8 encoded run exceeding the image height stops cleanly.
        /// </summary>
        [Fact]
        public void LoadFromStream_WhenRle8RunExceedsHeight_StopsAtImageBounds()
        {
            byte[] bmp = BuildRle8Header(2, 1, 4, 256 * 4);
            int offset = 14 + 40 + 256 * 4;
            bmp[offset++] = 5;
            bmp[offset++] = 1;
            bmp[offset++] = 0;
            bmp[offset++] = 0;

            string path = WriteTempBmp(bmp);
            Image image = Image.Load(path);

            Assert.Equal(1, image.Height);
            Assert.Equal(8, image.Data.Length);
        }

        /// <summary>
        ///     Tests that RLE8 absolute run exceeding the image height stops cleanly and skips no padding at end.
        /// </summary>
        [Fact]
        public void LoadFromStream_WhenRle8AbsoluteExceedsHeight_StopsAtImageBounds()
        {
            byte[] bmp = BuildRle8Header(2, 1, 8, 256 * 4);
            int offset = 14 + 40 + 256 * 4;
            bmp[offset++] = 0;
            bmp[offset++] = 5;
            bmp[offset++] = 1;
            bmp[offset++] = 2;
            bmp[offset++] = 3;
            bmp[offset++] = 4;
            bmp[offset++] = 5;
            bmp[offset++] = 0;

            string path = WriteTempBmp(bmp);
            Image image = Image.Load(path);

            Assert.Equal(8, image.Data.Length);
        }

        /// <summary>
        ///     Tests that RLE8 delta escape at the end of the stream stops the decoder.
        /// </summary>
        [Fact]
        public void LoadFromStream_WhenRle8DeltaAtStreamEnd_StopsCleanly()
        {
            byte[] bmp = BuildRle8Header(2, 2, 2, 256 * 4);
            int offset = 14 + 40 + 256 * 4;
            bmp[offset++] = 0;
            bmp[offset++] = 2;

            string path = WriteTempBmp(bmp);
            Image image = Image.Load(path);

            Assert.Equal(2, image.Height);
            Assert.Equal(16, image.Data.Length);
        }

        /// <summary>
        ///     Tests that RLE8 end-of-bitmap escape stops the decoder early.
        /// </summary>
        [Fact]
        public void LoadFromStream_WhenRle8EndOfBitmap_StopsEarly()
        {
            byte[] bmp = BuildRle8Header(2, 2, 4, 256 * 4);
            int offset = 14 + 40 + 256 * 4;
            bmp[offset++] = 0;
            bmp[offset++] = 1;
            bmp[offset++] = 0;
            bmp[offset++] = 0;

            string path = WriteTempBmp(bmp);
            Image image = Image.Load(path);

            Assert.Equal(2, image.Width);
            Assert.Equal(2, image.Height);
        }

        /// <summary>
        ///     Tests that RLE8 absolute odd run without trailing padding does not read past the stream.
        /// </summary>
        [Fact]
        public void LoadFromStream_WhenRle8AbsoluteOddAtStreamEnd_SkipsPaddingRead()
        {
            byte[] bmp = BuildRle8Header(3, 1, 5, 256 * 4);
            int offset = 14 + 40 + 256 * 4;
            bmp[offset++] = 0;
            bmp[offset++] = 3;
            bmp[offset++] = 1;
            bmp[offset++] = 2;
            bmp[offset++] = 3;

            string path = WriteTempBmp(bmp);
            Image image = Image.Load(path);

            Assert.Equal(3, image.Width);
            Assert.Equal(12, image.Data.Length);
        }
    }
}
