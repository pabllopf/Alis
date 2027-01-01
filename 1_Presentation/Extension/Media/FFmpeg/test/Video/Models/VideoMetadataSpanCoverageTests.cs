// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:VideoMetadataSpanCoverageTests.cs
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
using Alis.Extension.Media.FFmpeg.BaseClasses;
using Alis.Extension.Media.FFmpeg.Video.Models;
using Xunit;

namespace Alis.Extension.Media.FFmpeg.Test.Video.Models
{
    /// <summary>
    ///     The video metadata span coverage tests class
    /// </summary>
    public class VideoMetadataSpanCoverageTests
    {
        /// <summary>
        ///     Tests that StreamsSpan exposes the metadata streams
        /// </summary>
        [Fact]
        public void StreamsSpan_ReturnsSameEntriesAsStreams()
        {
            MediaStream[] streams = { new MediaStream(), new MediaStream() };
            VideoMetadata metadata = new VideoMetadata("yuv420p", "codec", "h264", (1920, 1080), 1.0, 30.0, 0, 8,
                "1:1", 30, streams, new VideoFormat());

            ReadOnlySpan<MediaStream> span = metadata.StreamsSpan;

            Assert.Equal(2, span.Length);
            Assert.Same(streams[0], span[0]);
            Assert.Same(streams[1], span[1]);
        }
    }
}
