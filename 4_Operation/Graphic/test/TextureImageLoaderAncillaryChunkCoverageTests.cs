// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:TextureImageLoaderAncillaryChunkCoverageTests.cs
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
using System.Text;
using Alis.Core.Graphic;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers ancillary PNG chunk handling in <see cref="TextureImageLoader" />.
    /// </summary>
    public class TextureImageLoaderAncillaryChunkCoverageTests
    {
        /// <summary>
        ///     Verifies an unknown ancillary chunk between IHDR and IDAT is ignored while decoding the image.
        /// </summary>
        [Fact]
        public void LoadBytes_WithUnknownAncillaryChunk_DecodesImagePayload()
        {
            byte[] png = CoverageAssetFixtures.MinimalPng();
            int firstChunkEnd = 8 + 12 + ReadInt32BigEndian(png, 8);
            byte[] chunk = new byte[15];
            chunk[3] = 3;
            Encoding.ASCII.GetBytes("tEXt").CopyTo(chunk, 4);
            chunk[8] = (byte) 'A';
            chunk[9] = (byte) 'B';
            chunk[10] = (byte) 'C';
            byte[] withChunk = new byte[png.Length + chunk.Length];
            Buffer.BlockCopy(png, 0, withChunk, 0, firstChunkEnd);
            Buffer.BlockCopy(chunk, 0, withChunk, firstChunkEnd, chunk.Length);
            Buffer.BlockCopy(png, firstChunkEnd, withChunk, firstChunkEnd + chunk.Length, png.Length - firstChunkEnd);

            Image image = TextureImageLoader.LoadBytes(withChunk);

            Assert.Equal(1, image.Width);
            Assert.Equal(1, image.Height);
            Assert.Equal(10, image.Data[0]);
            Assert.Equal(20, image.Data[1]);
            Assert.Equal(30, image.Data[2]);
            Assert.Equal(255, image.Data[3]);
        }

        /// <summary>
        ///     Reads a big-endian 32-bit integer from the buffer.
        /// </summary>
        /// <param name="buffer">Source buffer.</param>
        /// <param name="offset">Read offset.</param>
        /// <returns>The decoded value.</returns>
        private static int ReadInt32BigEndian(byte[] buffer, int offset) =>
            (buffer[offset] << 24) | (buffer[offset + 1] << 16) | (buffer[offset + 2] << 8) | buffer[offset + 3];
    }
}
