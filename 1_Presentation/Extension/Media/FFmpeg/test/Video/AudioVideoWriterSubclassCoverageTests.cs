using System;
using System.IO;
using Alis.Extension.Media.FFmpeg.Encoding;
using Alis.Extension.Media.FFmpeg.Video;
using Xunit;

namespace Alis.Extension.Media.FFmpeg.Test.Video
{
    /// <summary>
    ///     Covers the constructor state, opened guard and null-safe cleanup paths of
    ///     <see cref="AudioVideoWriter" /> without reflection or native processes.
    /// </summary>
    public class AudioVideoWriterSubclassCoverageTests
    {
        private sealed class TestWriter : AudioVideoWriter
        {
            public TestWriter(Stream outputStream)
                : base(outputStream, 16, 16, 30.0, 2, 44100, 16,
                    new EncoderOptions { Format = "mp4", EncoderName = "libx264", EncoderArguments = "-preset ultrafast" },
                    new EncoderOptions { Format = "aac", EncoderName = "aac", EncoderArguments = "-b:a 64k" })
            {
            }

            public void MarkOpenedForWriting() => OpenedForWriting = true;
        }

        /// <summary>
        ///     Verifies constructor state for stream-backed output is exposed through properties.
        /// </summary>
        [Fact]
        public void StreamConstructor_ExposesConfiguredPropertiesAndInitialState()
        {
            using MemoryStream destination = new MemoryStream();
            using AudioVideoWriter writer = new AudioVideoWriter(
                destination, 320, 200, 60.0, 2, 48000, 24,
                new EncoderOptions { Format = "mp4", EncoderName = "libx264", EncoderArguments = "-preset fast" },
                new EncoderOptions { Format = "aac", EncoderName = "aac", EncoderArguments = "-b:a 128k" });

            Assert.Same(destination, writer.DestinationStream);
            Assert.False(writer.UseFilename);
            Assert.Equal(320, writer.VideoWidth);
            Assert.Equal(200, writer.VideoHeight);
            Assert.Equal(60.0, writer.VideoFramerate);
            Assert.Equal(2, writer.AudioChannels);
            Assert.Equal(48000, writer.AudioSampleRate);
            Assert.Equal(24, writer.AudioBitDepth);
            Assert.Equal("mp4", writer.VideoEncoderOptions.Format);
            Assert.Equal("aac", writer.AudioEncoderOptions.EncoderName);
            Assert.False(writer.OpenedForWriting);
            Assert.Null(writer.CurrentFFmpegProcess);
            Assert.Null(writer.InputDataStreamVideo);
            Assert.Null(writer.InputDataStreamAudio);
            Assert.Null(writer.OutputDataStream);
        }

        /// <summary>
        ///     Verifies the already-open guard throws before starting any native process.
        /// </summary>
        [Fact]
        public void OpenWrite_WhenAlreadyOpened_ThrowsInvalidOperationException()
        {
            using MemoryStream destination = new MemoryStream();
            TestWriter writer = new TestWriter(destination);
            writer.MarkOpenedForWriting();

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => writer.OpenWrite());

            Assert.Equal("File/Stream was already opened for writing!", exception.Message);
        }

        /// <summary>
        ///     Verifies CloseWrite handles all null resources and resets the opened flag.
        /// </summary>
        [Fact]
        public void CloseWrite_WithNullResources_ResetsOpenedState()
        {
            using MemoryStream destination = new MemoryStream();
            TestWriter writer = new TestWriter(destination);
            writer.MarkOpenedForWriting();

            Exception exception = Record.Exception(() => writer.CloseWrite());

            Assert.Null(exception);
            Assert.False(writer.OpenedForWriting);
        }

        /// <summary>
        ///     Verifies Dispose closes an opened writer and disposes the destination stream.
        /// </summary>
        [Fact]
        public void Dispose_WhenOpened_ClosesWriterAndDisposesDestinationStream()
        {
            MemoryStream destination = new MemoryStream();
            TestWriter writer = new TestWriter(destination);
            writer.MarkOpenedForWriting();

            writer.Dispose();

            Assert.False(writer.OpenedForWriting);
            Assert.False(destination.CanRead);
        }
    }
}
