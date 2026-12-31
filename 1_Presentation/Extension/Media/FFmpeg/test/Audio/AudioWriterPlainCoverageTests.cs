using System;
using System.IO;
using Alis.Extension.Media.FFmpeg.Audio;
using Alis.Extension.Media.FFmpeg.Encoding;
using Xunit;

namespace Alis.Extension.Media.FFmpeg.Test.Audio
{
    /// <summary>
    ///     Covers writer construction, validation, property exposure, failure to start a missing
    ///     executable and disposal without depending on the FFmpeg native library.
    /// </summary>
    public class AudioWriterPlainCoverageTests
    {
        /// <summary>
        ///     Verifies filename and stream constructors expose configured state and defaults.
        /// </summary>
        [Fact]
        public void Constructors_ExposeConfiguredStateAndDefaultOptions()
        {
            AudioWriter filenameDefault = new AudioWriter("output.mp3", 2, 44100);
            Assert.True(filenameDefault.UseFilename);
            Assert.Equal("output.mp3", filenameDefault.Filename);
            Assert.Equal(2, filenameDefault.Channels);
            Assert.Equal(44100, filenameDefault.SampleRate);
            Assert.Equal(16, filenameDefault.BitDepth);
            Assert.Null(filenameDefault.DestinationStream);
            Assert.NotNull(filenameDefault.EncoderOptions);
            Assert.False(filenameDefault.OpenedForWriting);
            Assert.Null(filenameDefault.CurrentFFmpegProcess);
            Assert.Null(filenameDefault.InputDataStream);
            Assert.Null(filenameDefault.OutputDataStream);

            EncoderOptions custom = new EncoderOptions { Format = "wav", EncoderName = "pcm_s16le", EncoderArguments = "-ar 48000" };
            AudioWriter filenameCustom = new AudioWriter("out.wav", 1, 48000, 24, custom, "/custom/ffmpeg");
            Assert.Equal(24, filenameCustom.BitDepth);
            Assert.Same(custom, filenameCustom.EncoderOptions);
            Assert.Equal("/custom/ffmpeg", filenameCustom.ffmpeg);

            using MemoryStream destination = new MemoryStream();
            AudioWriter streamDefault = new AudioWriter(destination, 2, 44100);
            Assert.False(streamDefault.UseFilename);
            Assert.Same(destination, streamDefault.DestinationStream);
            Assert.Null(streamDefault.Filename);
            Assert.NotNull(streamDefault.EncoderOptions);

            AudioWriter streamCustom = new AudioWriter(destination, 1, 22050, 32, custom, "/custom/ffmpeg2");
            Assert.Equal(1, streamCustom.Channels);
            Assert.Equal(22050, streamCustom.SampleRate);
            Assert.Equal(32, streamCustom.BitDepth);
            Assert.Same(custom, streamCustom.EncoderOptions);
            Assert.Equal("/custom/ffmpeg2", streamCustom.ffmpeg);
        }

        /// <summary>
        ///     Verifies invalid channels, sample rate, bit depth, filename and stream inputs are rejected.
        /// </summary>
        [Fact]
        public void Constructors_ValidateInputs()
        {
            Assert.Throws<InvalidDataException>(() => new AudioWriter("out.mp3", 0, 44100));
            Assert.Throws<InvalidDataException>(() => new AudioWriter("out.mp3", -1, 44100));
            Assert.Throws<InvalidDataException>(() => new AudioWriter("out.mp3", 1, 0));
            Assert.Throws<InvalidDataException>(() => new AudioWriter("out.mp3", 1, -1));
            Assert.Throws<InvalidOperationException>(() => new AudioWriter("out.mp3", 1, 44100, 8));
            Assert.Throws<InvalidOperationException>(() => new AudioWriter("out.mp3", 1, 44100, 64));
            Assert.Throws<ArgumentException>(() => new AudioWriter((string) null, 1, 44100));
            Assert.Throws<ArgumentException>(() => new AudioWriter(string.Empty, 1, 44100));

            Assert.Throws<InvalidDataException>(() => new AudioWriter((Stream) null, 0, 44100));
            Assert.Throws<InvalidOperationException>(() => new AudioWriter((Stream) null, 1, 44100, 8));
            Assert.Throws<ArgumentNullException>(() => new AudioWriter((Stream) null, 1, 44100));
        }

        /// <summary>
        ///     Verifies a missing ffmpeg executable fails safely without marking the writer opened.
        /// </summary>
        [Fact]
        public void OpenWrite_WithMissingExecutable_ThrowsAndRemainsClosed()
        {
            string missingExecutable = Path.Combine(Path.GetTempPath(), "alis-missing-ffmpeg-" + Guid.NewGuid().ToString("N"));
            AudioWriter filenameWriter = new AudioWriter("out.mp3", 2, 44100, 16, null, missingExecutable);
            Assert.ThrowsAny<Exception>(() => filenameWriter.OpenWrite());
            Assert.False(filenameWriter.OpenedForWriting);

            using MemoryStream destination = new MemoryStream();
            AudioWriter streamWriter = new AudioWriter(destination, 2, 44100, 16, null, missingExecutable);
            Assert.ThrowsAny<Exception>(() => streamWriter.OpenWrite());
            Assert.False(streamWriter.OpenedForWriting);
        }

        /// <summary>
        ///     Verifies dispose releases the destination stream and is idempotent.
        /// </summary>
        [Fact]
        public void Dispose_ReleasesDestinationStreamAndIsIdempotent()
        {
            AudioWriter filenameWriter = new AudioWriter("out.mp3", 2, 44100);
            Assert.Null(Record.Exception(() => filenameWriter.Dispose()));
            Assert.Null(Record.Exception(() => filenameWriter.Dispose()));

            MemoryStream destination = new MemoryStream();
            AudioWriter streamWriter = new AudioWriter(destination, 2, 44100);
            streamWriter.Dispose();
            Assert.False(destination.CanRead);
            Assert.Null(Record.Exception(() => streamWriter.Dispose()));
        }
    }
}
