// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:JpegDecoderSegmentPaddingCoverageTests.cs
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
using Alis.Core.Graphic;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers minimal grayscale JPEG decoding with ignored metadata segments.
    /// </summary>
    public class JpegDecoderSegmentPaddingCoverageTests
    {
        /// <summary>
        ///     Verifies a comment metadata segment is skipped while the grayscale image still decodes.
        /// </summary>
        [Fact]
        public void Decode_WithCommentSegmentBeforeTables_ReturnsGrayscaleRgbaImage()
        {
            byte[] jpeg = CoverageAssetFixtures.MinimalGrayscaleJpeg(8, 8);
            byte[] comment = { 0xFF, 0xFE, 0x00, 0x06, (byte) 't', (byte) 'e', (byte) 's', (byte) 't' };
            byte[] withComment = new byte[jpeg.Length + comment.Length];
            withComment[0] = jpeg[0];
            withComment[1] = jpeg[1];
            Buffer.BlockCopy(comment, 0, withComment, 2, comment.Length);
            Buffer.BlockCopy(jpeg, 2, withComment, 2 + comment.Length, jpeg.Length - 2);

            Image image = JpegDecoder.Decode(withComment);

            Assert.Equal(8, image.Width);
            Assert.Equal(8, image.Height);
            Assert.Equal(8 * 8 * 4, image.Data.Length);
            for (int i = 0; i < image.Data.Length; i += 4)
            {
                Assert.Equal(image.Data[i], image.Data[i + 1]);
                Assert.Equal(image.Data[i], image.Data[i + 2]);
                Assert.Equal(255, image.Data[i + 3]);
            }
        }
    }
}
