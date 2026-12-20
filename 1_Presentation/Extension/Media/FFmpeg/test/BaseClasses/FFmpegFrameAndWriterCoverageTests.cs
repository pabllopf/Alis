// --------------------------------------------------------------------------
//  File:FFmpegFrameAndWriterCoverageTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Diagnostics;
using Alis.Extension.Media.FFmpeg.Audio;
using Alis.Extension.Media.FFmpeg.BaseClasses;
using Alis.Extension.Media.FFmpeg.Video;
using Xunit;

namespace Alis.Extension.Media.FFmpeg.Test.BaseClasses
{
    /// <summary>
    ///     Coverage for frame span accessors, disposal and writer stream creation failures.
    /// </summary>
    public class FFmpegFrameAndWriterCoverageTests
    {
        /// <summary>
        ///     Tests that MediaFrame.Dispose is safe and idempotent.
        /// </summary>
        [Fact]
        public void Dispose_MediaFrameTwice_ShouldNotThrow()
        {
            MediaFrame frame = new AudioFrame(1, 4);

            frame.Dispose();
            frame.Dispose();

            Assert.NotNull(frame.RawData);
        }

        /// <summary>
        ///     Tests that AudioFrame.GetSampleSpan returns one sample slice.
        /// </summary>
        [Fact]
        public void GetSampleSpan_WithValidIndices_ShouldReturnBytesPerSample()
        {
            AudioFrame frame = new AudioFrame(2, 8, 16);

            ReadOnlySpan<byte> sample = frame.GetSampleSpan(3, 1);

            Assert.Equal(2, sample.Length);
        }

        /// <summary>
        ///     Tests that VideoFrame.GetPixelsSpan returns three bytes per pixel.
        /// </summary>
        [Fact]
        public void GetPixelsSpan_WithValidCoordinates_ShouldReturnPixelBytes()
        {
            VideoFrame frame = new VideoFrame(4, 4);

            ReadOnlySpan<byte> pixels = frame.GetPixelsSpan(0, 0, 2);

            Assert.Equal(6, pixels.Length);
        }

        /// <summary>
        ///     Tests that VideoFrame.GetPixelsSpan validates the requested range.
        /// </summary>
        [Fact]
        public void GetPixelsSpan_WithOutOfRangeLength_ShouldThrowArgumentException()
        {
            VideoFrame frame = new VideoFrame(2, 2);

            Assert.Throws<ArgumentException>(() => frame.GetPixelsSpan(0, 0, 5));
        }

        /// <summary>
        ///     Tests that GetStreamForWriting propagates process start failures from a missing executable.
        /// </summary>
        [Fact]
        public void GetStreamForWriting_WhenExecutableMissing_ShouldThrow()
        {
            Process process = null;

            Assert.ThrowsAny<Exception>(() =>
                MediaWriter<AudioFrame>.GetStreamForWriting(
                    "rawvideo", string.Empty, out process, false,
                    "/alis-missing-ffplay-" + Guid.NewGuid().ToString("N")));
        }
    }
}
