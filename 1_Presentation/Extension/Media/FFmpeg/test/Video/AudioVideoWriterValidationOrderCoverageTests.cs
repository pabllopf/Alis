// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AudioVideoWriterValidationOrderCoverageTests.cs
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
using Alis.Extension.Media.FFmpeg.Encoding;
using Alis.Extension.Media.FFmpeg.Video;
using Xunit;

namespace Alis.Extension.Media.FFmpeg.Test.Video
{
    /// <summary>
    ///     Verifies constructor validation ordering of <see cref="AudioVideoWriter" /> before resources are allocated.
    /// </summary>
    public class AudioVideoWriterValidationOrderCoverageTests
    {
        /// <summary>
        ///     Verifies invalid video dimensions are reported before the null filename check.
        /// </summary>
        [Fact]
        public void FilenameConstructor_InvalidDimensionsAndNullFilename_ThrowsInvalidDataException()
        {
            EncoderOptions options = new EncoderOptions { Format = "mp4", EncoderName = "libx264" };

            Assert.Throws<InvalidDataException>(() => new AudioVideoWriter(
                (string) null, 0, 10, 30.0, 2, 44100, 16, options, options));
        }

        /// <summary>
        ///     Verifies invalid audio bit depth is reported before the null output stream check.
        /// </summary>
        [Fact]
        public void StreamConstructor_InvalidBitDepthAndNullStream_ThrowsInvalidOperationException()
        {
            EncoderOptions options = new EncoderOptions { Format = "mp4", EncoderName = "libx264" };

            Assert.Throws<InvalidOperationException>(() => new AudioVideoWriter(
                (Stream) null, 10, 10, 30.0, 2, 44100, 20, options, options));
        }

        /// <summary>
        ///     Verifies invalid framerate is reported before the null output stream check.
        /// </summary>
        [Fact]
        public void StreamConstructor_InvalidFramerateAndNullStream_ThrowsInvalidDataException()
        {
            EncoderOptions options = new EncoderOptions { Format = "mp4", EncoderName = "libx264" };

            Assert.Throws<InvalidDataException>(() => new AudioVideoWriter(
                (Stream) null, 10, 10, 0.0, 2, 44100, 16, options, options));
        }
    }
}
