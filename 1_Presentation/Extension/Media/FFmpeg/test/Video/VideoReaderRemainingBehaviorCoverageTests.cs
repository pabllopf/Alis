using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Alis.Extension.Media.FFmpeg.BaseClasses;
using Alis.Extension.Media.FFmpeg.Video;
using Alis.Extension.Media.FFmpeg.Video.Models;
using Xunit;

namespace Alis.Extension.Media.FFmpeg.Test.Video
{
    /// <summary>
    ///     Covers remaining public/internal behavior of <see cref="VideoReader" /> without
    ///     requiring real video decoding or external assets.
    /// </summary>
    public class VideoReaderRemainingBehaviorCoverageTests
    {
        private sealed class CoverageVideoReader : VideoReader
        {
            public CoverageVideoReader(string filename, string ffmpeg = "echo", string ffprobe = "echo")
                : base(filename, ffmpeg, ffprobe)
            {
            }

            public void SetOpenedForReading(bool value) => OpenedForReading = value;
            public void SetDataStream(Stream stream) => DataStream = stream;
        }

        private static string ExistingFile() => typeof(VideoReader).Assembly.Location;

        private static string EchoExecutable()
        {
            if (File.Exists("/bin/echo"))
            {
                return "/bin/echo";
            }

            return File.Exists("/usr/bin/echo") ? "/usr/bin/echo" : null;
        }

        private static VideoMetadata CreateVideoMetadata(int width, int height, string pixelFormat = "yuv420p",
            string bitsPerRawSample = "8", string duration = "0.1")
        {
            return new VideoMetadata(
                string.Empty,
                string.Empty,
                string.Empty,
                (0, 0),
                0,
                0,
                0,
                0,
                string.Empty,
                0,
                new[]
                {
                    new MediaStream
                    {
                        CodecType = "video",
                        Width = width,
                        Height = height,
                        PixFmt = pixelFormat,
                        CodecName = "rawvideo",
                        CodecLongName = "Raw video",
                        BitRate = "1000",
                        BitsPerRawSample = bitsPerRawSample,
                        Duration = duration,
                        SampleAspectRatio = "1:1",
                        AvgFrameRateNumber = 10
                    }
                },
                new VideoFormat { Duration = duration });
        }

        /// <summary>
        ///     Verifies metadata with no video stream still loads and bit-depth parsing works
        ///     through the public apply method.
        /// </summary>
        [Fact]
        public void ApplyMetadata_NoVideoStreamAndBitDepthFallback_CoverBranches()
        {
            using VideoReader noVideoReader = new VideoReader(ExistingFile());
            VideoMetadata noVideo = new VideoMetadata(
                string.Empty, string.Empty, string.Empty, (0, 0), 0, 0, 0, 0, string.Empty, 0,
                new[] { new MediaStream { CodecType = "audio" } },
                new VideoFormat { Duration = "4" });
            noVideoReader.ApplyVideoMetadata(noVideo, false);
            Assert.True(noVideoReader.LoadedMetadata);
            Assert.Same(noVideo, noVideoReader.Metadata);

            using VideoReader bitDepthReader = new VideoReader(ExistingFile());
            VideoMetadata bitDepth = CreateVideoMetadata(4, 2, "yuv420p10le", null);
            bitDepthReader.ApplyVideoMetadata(bitDepth, false);
            Assert.Equal(10, bitDepth.BitDepth);

            using VideoReader jsonReader = new VideoReader(ExistingFile());
            jsonReader.ApplyVideoMetadataJson(
                "{\"streams\":[{\"codec_type\":\"video\",\"width\":6,\"height\":4,\"pix_fmt\":\"yuv420p\"," +
                "\"bit_rate\":\"800\",\"bits_per_raw_sample\":\"8\",\"duration\":\"2.0\"," +
                "\"sample_aspect_ratio\":\"1:1\",\"avg_frame_rate\":\"5/1\"}],\"format\":{\"duration\":\"2.0\"}}",
                false);
            Assert.True(jsonReader.LoadedMetadata);
            Assert.NotNull(jsonReader.Metadata);
        }

        /// <summary>
        ///     Verifies parameterless NextFrame reads a frame using metadata dimensions.
        /// </summary>
        [Fact]
        public void NextFrame_Parameterless_WithStreamData_ReturnsFrame()
        {
            CoverageVideoReader reader = new CoverageVideoReader(ExistingFile());
            try
            {
                reader.ApplyVideoMetadata(CreateVideoMetadata(2, 2), false);
                reader.SetDataStream(new MemoryStream(new byte[12]));
                reader.SetOpenedForReading(true);

                using VideoFrame frame = reader.NextFrame();

                Assert.NotNull(frame);
                Assert.Equal(1, reader.CurrentFrameOffset);
            }
            finally
            {
                reader.Dispose();
            }
        }

        /// <summary>
        ///     Verifies Load handles default and positive offsets with valid metadata and an
        ///     executable that exits immediately.
        /// </summary>
        [Fact]
        public void Load_DefaultAndPositiveOffset_OpenDataStreams()
        {
            string echo = EchoExecutable();
            if (echo == null)
            {
                return;
            }

            using (VideoReader defaultOffset = new VideoReader(ExistingFile(), echo, echo))
            {
                defaultOffset.ApplyVideoMetadata(CreateVideoMetadata(2, 2), false);
                defaultOffset.Load();
                Assert.True(defaultOffset.OpenedForReading);
                Assert.NotNull(defaultOffset.DataStream);
            }

            using (VideoReader positiveOffset = new VideoReader(ExistingFile(), echo, echo))
            {
                positiveOffset.ApplyVideoMetadata(CreateVideoMetadata(2, 2), false);
                positiveOffset.Load(0.5);
                Assert.True(positiveOffset.OpenedForReading);
                Assert.NotNull(positiveOffset.DataStream);
            }
        }

        /// <summary>
        ///     Verifies asynchronous metadata loading reaches the interpretation error path
        ///     when ffprobe output is not valid JSON.
        /// </summary>
        [Fact]
        public async Task LoadMetadataAsync_WithNonJsonExecutableOutput_ThrowsInvalidOperation()
        {
            string echo = EchoExecutable();
            if (echo == null)
            {
                return;
            }

            using VideoReader reader = new VideoReader(ExistingFile(), echo, echo);
            InvalidOperationException exception =
                await Assert.ThrowsAsync<InvalidOperationException>(() => reader.LoadMetadataAsync());
            Assert.Contains("Failed to interpret ffprobe video metadata output", exception.Message);
        }
    }
}
