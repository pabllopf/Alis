using System;
using System.IO;
using Alis.Extension.Media.FFmpeg.Encoding;
using Alis.Extension.Media.FFmpeg.Video;
using Xunit;

namespace Alis.Extension.Media.FFmpeg.Test.Video
{
    /// <summary>Additional constructor-validation and property coverage for AudioVideoWriter.</summary>
    public class AudioVideoWriterAdditionalCoverageTests
    {
        /// <summary>
        /// Optionses
        /// </summary>
        /// <returns>The encoder options</returns>
        private static EncoderOptions Options() => new EncoderOptions();

        /// <summary>Verifies the stream constructor validates all numeric arguments and null stream.</summary>
        [Fact]
        public void StreamConstructor_InvalidArguments_Throw()
        {
            using MemoryStream stream = new MemoryStream();
            Assert.Throws<InvalidDataException>(() => new AudioVideoWriter(stream, 10, -1, 30, 2, 44100, 16, Options(), Options()));
            Assert.Throws<InvalidDataException>(() => new AudioVideoWriter(stream, 10, 10, -1, 2, 44100, 16, Options(), Options()));
            Assert.Throws<InvalidDataException>(() => new AudioVideoWriter(stream, 10, 10, 30, 0, 44100, 16, Options(), Options()));
            Assert.Throws<InvalidDataException>(() => new AudioVideoWriter(stream, 10, 10, 30, 2, 0, 16, Options(), Options()));
            Assert.Throws<InvalidOperationException>(() => new AudioVideoWriter(stream, 10, 10, 30, 2, 44100, 8, Options(), Options()));
            Assert.Throws<InvalidOperationException>(() => new AudioVideoWriter(stream, 10, 10, 30, 2, 44100, 64, Options(), Options()));
            Assert.Throws<ArgumentNullException>(() => new AudioVideoWriter((Stream) null, 10, 10, 30, 2, 44100, 16, Options(), Options()));
        }

        /// <summary>Verifies the filename constructor validates dimensions, framerate and audio settings.</summary>
        [Fact]
        public void FilenameConstructor_InvalidArguments_Throw()
        {
            Assert.Throws<InvalidDataException>(() => new AudioVideoWriter("out.avi", -1, 10, 30, 2, 44100, 16, Options(), Options()));
            Assert.Throws<InvalidDataException>(() => new AudioVideoWriter("out.avi", 10, 0, 30, 2, 44100, 16, Options(), Options()));
            Assert.Throws<InvalidDataException>(() => new AudioVideoWriter("out.avi", 10, 10, -0.5, 2, 44100, 16, Options(), Options()));
            Assert.Throws<InvalidDataException>(() => new AudioVideoWriter("out.avi", 10, 10, 30, -1, 44100, 16, Options(), Options()));
            Assert.Throws<InvalidDataException>(() => new AudioVideoWriter("out.avi", 10, 10, 30, 2, -10, 16, Options(), Options()));
            Assert.Throws<InvalidOperationException>(() => new AudioVideoWriter("out.avi", 10, 10, 30, 2, 44100, 20, Options(), Options()));
        }

        /// <summary>Verifies successful construction exposes all configured properties and valid bit depths.</summary>
        [Fact]
        public void Constructors_ValidSettings_ExposeConfiguredProperties()
        {
            EncoderOptions video = Options();
            EncoderOptions audio = Options();
            using MemoryStream stream = new MemoryStream();
            using (AudioVideoWriter streamWriter = new AudioVideoWriter(stream, 640, 480, 29.97, 1, 48000, 32, video, audio, "custom-ffmpeg"))
            {
                Assert.False(streamWriter.UseFilename);
                Assert.Null(streamWriter.Filename);
                Assert.Same(stream, streamWriter.DestinationStream);
                Assert.Equal(640, streamWriter.VideoWidth);
                Assert.Equal(480, streamWriter.VideoHeight);
                Assert.Equal(29.97, streamWriter.VideoFramerate);
                Assert.Equal(1, streamWriter.AudioChannels);
                Assert.Equal(48000, streamWriter.AudioSampleRate);
                Assert.Equal(32, streamWriter.AudioBitDepth);
                Assert.Same(video, streamWriter.VideoEncoderOptions);
                Assert.Same(audio, streamWriter.AudioEncoderOptions);
                Assert.False(streamWriter.OpenedForWriting);
                Assert.Null(streamWriter.CurrentFFmpegProcess);
            }

            using (AudioVideoWriter fileWriter = new AudioVideoWriter("out.avi", 320, 240, 24, 2, 44100, 24, video, audio))
            {
                Assert.True(fileWriter.UseFilename);
                Assert.Equal("out.avi", fileWriter.Filename);
                Assert.Equal(24, fileWriter.AudioBitDepth);
                Assert.Equal(320, fileWriter.VideoWidth);
                Assert.Equal(240, fileWriter.VideoHeight);
            }
        }
    }
}
