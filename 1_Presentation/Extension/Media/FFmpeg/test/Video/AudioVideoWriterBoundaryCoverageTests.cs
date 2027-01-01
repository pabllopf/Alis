using System;
using System.IO;
using Alis.Extension.Media.FFmpeg.Encoding;
using Alis.Extension.Media.FFmpeg.Video;
using Xunit;

namespace Alis.Extension.Media.FFmpeg.Test.Video
{
    /// <summary>
    ///     Covers argument validation boundaries of the <see cref="AudioVideoWriter" /> constructors.
    /// </summary>
    public class AudioVideoWriterBoundaryCoverageTests
    {
        private static EncoderOptions VideoOptions() => new EncoderOptions {Format = "mp4", EncoderName = "libx264"};

        private static EncoderOptions AudioOptions() => new EncoderOptions {Format = "aac", EncoderName = "aac"};

        /// <summary>
        ///     Verifies non-positive video dimensions and framerate are rejected by the filename constructor.
        /// </summary>
        /// <param name="width">Video width.</param>
        /// <param name="height">Video height.</param>
        /// <param name="framerate">Video framerate.</param>
        [Theory]
        [InlineData(0, 10, 30.0)]
        [InlineData(-1, 10, 30.0)]
        [InlineData(10, 0, 30.0)]
        [InlineData(10, -1, 30.0)]
        [InlineData(10, 10, 0.0)]
        [InlineData(10, 10, -30.0)]
        public void FilenameConstructor_InvalidVideoParameters_ThrowsInvalidDataException(int width, int height,
            double framerate)
        {
            Assert.Throws<InvalidDataException>(() => new AudioVideoWriter(
                "out.mp4", width, height, framerate, 2, 44100, 16, VideoOptions(), AudioOptions()));
        }

        /// <summary>
        ///     Verifies non-positive audio parameters are rejected by both constructors.
        /// </summary>
        /// <param name="channels">Audio channels.</param>
        /// <param name="sampleRate">Audio sample rate.</param>
        [Theory]
        [InlineData(0, 44100)]
        [InlineData(-1, 44100)]
        [InlineData(2, 0)]
        [InlineData(2, -44100)]
        public void Constructors_InvalidAudioParameters_ThrowInvalidDataException(int channels, int sampleRate)
        {
            Assert.Throws<InvalidDataException>(() => new AudioVideoWriter(
                "out.mp4", 10, 10, 30.0, channels, sampleRate, 16, VideoOptions(), AudioOptions()));

            using MemoryStream stream = new MemoryStream();
            Assert.Throws<InvalidDataException>(() => new AudioVideoWriter(
                stream, 10, 10, 30.0, channels, sampleRate, 16, VideoOptions(), AudioOptions()));
        }

        /// <summary>
        ///     Verifies unsupported audio bit depths are rejected by both constructors.
        /// </summary>
        /// <param name="bitDepth">Unsupported bit depth.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(8)]
        [InlineData(15)]
        [InlineData(23)]
        [InlineData(25)]
        [InlineData(31)]
        [InlineData(33)]
        [InlineData(64)]
        public void Constructors_UnsupportedBitDepth_ThrowInvalidOperationException(int bitDepth)
        {
            Assert.Throws<InvalidOperationException>(() => new AudioVideoWriter(
                "out.mp4", 10, 10, 30.0, 2, 44100, bitDepth, VideoOptions(), AudioOptions()));

            using MemoryStream stream = new MemoryStream();
            Assert.Throws<InvalidOperationException>(() => new AudioVideoWriter(
                stream, 10, 10, 30.0, 2, 44100, bitDepth, VideoOptions(), AudioOptions()));
        }

        /// <summary>
        ///     Verifies all supported audio bit depths construct valid stream-backed writers.
        /// </summary>
        /// <param name="bitDepth">Supported bit depth.</param>
        [Theory]
        [InlineData(16)]
        [InlineData(24)]
        [InlineData(32)]
        public void StreamConstructor_SupportedBitDepth_ExposesConfiguredState(int bitDepth)
        {
            using MemoryStream stream = new MemoryStream();
            using AudioVideoWriter writer = new AudioVideoWriter(
                stream, 10, 10, 30.0, 2, 44100, bitDepth, VideoOptions(), AudioOptions(), "custom-ffmpeg");

            Assert.False(writer.UseFilename);
            Assert.Same(stream, writer.DestinationStream);
            Assert.Equal(bitDepth, writer.AudioBitDepth);
            Assert.Equal("custom-ffmpeg", writer.ffmpeg);
            Assert.False(writer.OpenedForWriting);
        }
    }
}
