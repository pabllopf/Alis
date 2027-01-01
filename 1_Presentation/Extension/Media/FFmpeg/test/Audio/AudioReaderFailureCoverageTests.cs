// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AudioReaderFailureCoverageTests.cs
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
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Alis.Extension.Media.FFmpeg.Audio;
using Alis.Extension.Media.FFmpeg.Audio.Models;
using Alis.Extension.Media.FFmpeg.BaseClasses;
using Xunit;

namespace Alis.Extension.Media.FFmpeg.Test.Audio
{
    /// <summary>
    ///     Covers metadata loading and stream parsing failure branches of <see cref="AudioReader" />.
    /// </summary>
    public class AudioReaderFailureCoverageTests
    {
        /// <summary>
        ///     Verifies a missing ffprobe executable is wrapped in an invalid-operation error.
        /// </summary>
        [Fact]
        public async Task LoadMetadataAsync_WithMissingFfprobe_WrapsFailure()
        {
            using AudioReader reader = new AudioReader(typeof(AudioReader).Assembly.Location,
                "ffmpeg", "alis-missing-ffprobe-executable");

            InvalidOperationException exception =
                await Assert.ThrowsAsync<InvalidOperationException>(() => reader.LoadMetadataAsync());

            Assert.Contains("Failed to interpret ffprobe audio metadata output", exception.Message);
        }

        /// <summary>
        ///     Verifies invalid metadata JSON is wrapped in an invalid-operation error.
        /// </summary>
        [Fact]
        public void ApplyAudioMetadataJson_WithInvalidJson_ThrowsInvalidOperationException()
        {
            using AudioReader reader = new AudioReader(typeof(AudioReader).Assembly.Location);

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => reader.ApplyAudioMetadataJson("not valid json", false));

            Assert.Contains("Failed to interpret ffprobe audio metadata output", exception.Message);
        }

        /// <summary>
        ///     Verifies malformed stream data throws unless stream errors are ignored, and ignoring still marks metadata loaded.
        /// </summary>
        [Fact]
        public void ApplyAudioMetadata_WithInvalidSampleRate_RespectsIgnoreStreamErrorsFlag()
        {
            using AudioReader reader = new AudioReader(typeof(AudioReader).Assembly.Location);
            AudioMetadata malformed = new AudioMetadata
            {
                Format = new AudioFormat { Duration = "1.0" },
                Streams = new List<MediaStream>
                {
                    new MediaStream { CodecType = "audio", SampleRate = "not-a-number" }
                }
            };

            InvalidDataException exception = Assert.Throws<InvalidDataException>(
                () => reader.ApplyAudioMetadata(malformed, false));
            Assert.Contains("Failed to parse audio stream data", exception.Message);
            Assert.False(reader.MetadataLoaded);

            reader.ApplyAudioMetadata(malformed, true);

            Assert.True(reader.MetadataLoaded);
            Assert.Same(malformed, reader.Metadata);
        }
    }
}
