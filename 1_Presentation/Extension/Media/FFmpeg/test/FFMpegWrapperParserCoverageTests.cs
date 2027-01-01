using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Xunit;

namespace Alis.Extension.Media.FFmpeg.Test
{
    /// <summary>
    ///     Covers codec and format output parsing of <see cref="FfMpegWrapper" /> with fake executables.
    /// </summary>
    public class FFMpegWrapperParserCoverageTests : IDisposable
    {
        private readonly string _tempDir;
        private bool _disposed;

        /// <summary>
        ///     Initializes a new instance of the <see cref="FFMpegWrapperParserCoverageTests" /> class.
        /// </summary>
        public FFMpegWrapperParserCoverageTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "FFmpegParserCoverage_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        /// <summary>
        ///     Creates an executable shell script with the given output body.
        /// </summary>
        /// <param name="name">The script file name.</param>
        /// <param name="body">The script body.</param>
        /// <returns>The script path.</returns>
        private string CreateScript(string name, string body)
        {
            string path = Path.Combine(_tempDir, name);
            File.WriteAllText(path, "#!/bin/sh\n" + body + "\n");
            using Process chmod = Process.Start("chmod", $"+x \"{path}\"");
            chmod.WaitForExit();
            return path;
        }

        /// <summary>
        ///     Removes the temporary script directory.
        /// </summary>
        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                try
                {
                    Directory.Delete(_tempDir, true);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }

        /// <summary>
        ///     Verifies encoder and decoder outputs with audio, video and subtitle entries are parsed.
        /// </summary>
        [Fact]
        public void ShouldParseEncodersAndDecodersFromFakeOutput()
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.OSX) && !RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                return;
            }

            string fake = CreateScript("fake_codecs",
                "printf ' V..... libx264         libx264 H.264 encoder\\n A..... aac            AAC encoder\\n S..... subrip         SubRip subtitle encoder\\n'");

            Dictionary<string, (string Description, MediaType Type)> encoders = FfMpegWrapper.GetEncoders(fake);
            Dictionary<string, (string Description, MediaType Type)> decoders = FfMpegWrapper.GetDecoders(fake);

            Assert.Equal(3, encoders.Count);
            Assert.Equal(MediaType.Video, encoders["libx264"].Type);
            Assert.Equal(MediaType.Audio, encoders["aac"].Type);
            Assert.Equal(MediaType.Subtitle, encoders["subrip"].Type);
            Assert.Equal(3, decoders.Count);
            Assert.Equal(MediaType.Video, decoders["libx264"].Type);
            Assert.Equal(MediaType.Audio, decoders["aac"].Type);
            Assert.Equal(MediaType.Subtitle, decoders["subrip"].Type);
        }

        /// <summary>
        ///     Verifies format outputs with demux, mux and combined entries are parsed.
        /// </summary>
        [Fact]
        public void ShouldParseFormatsFromFakeOutput()
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.OSX) && !RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                return;
            }

            string fake = CreateScript("fake_formats",
                "printf ' D  mp3 MP3 audio\\nDE  mp4 MP4 container\\n E  mkv Matroska container\\n'");

            Dictionary<string, (string Description, MuxingSupport Support)> formats = FfMpegWrapper.GetFormats(fake);

            Assert.Equal(3, formats.Count);
            Assert.Equal(MuxingSupport.Demux, formats["mp3"].Support);
            Assert.Equal(MuxingSupport.MuxDemux, formats["mp4"].Support);
            Assert.Equal(MuxingSupport.Mux, formats["mkv"].Support);
        }
    }
}
