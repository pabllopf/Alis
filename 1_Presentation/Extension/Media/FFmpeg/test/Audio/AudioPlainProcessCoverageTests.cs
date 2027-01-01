using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Alis.Extension.Media.FFmpeg.Audio;
using Alis.Extension.Media.FFmpeg.Audio.Models;
using Alis.Extension.Media.FFmpeg.BaseClasses;
using Alis.Extension.Media.FFmpeg.Encoding;
using Alis.Extension.Media.FFmpeg.Test.Attributes;
using Xunit;

namespace Alis.Extension.Media.FFmpeg.Test.Audio
{
    /// <summary>
    ///     Covers audio reader, player and writer process paths without requiring a real FFmpeg
    ///     native library by using missing executables and temporary fake scripts.
    /// </summary>
    public class AudioPlainProcessCoverageTests : IDisposable
    {
        /// <summary>
        ///     Temporary directory holding fake executable scripts.
        /// </summary>
        private readonly string _tempDirectory;

        /// <summary>
        ///     Initializes a new instance of the <see cref="AudioPlainProcessCoverageTests" /> class.
        /// </summary>
        public AudioPlainProcessCoverageTests()
        {
            _tempDirectory = Path.Combine(Path.GetTempPath(), "alis-ffmpeg-plain-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDirectory);
        }

        /// <summary>
        ///     Deletes the temporary script directory.
        /// </summary>
        public void Dispose()
        {
            if (Directory.Exists(_tempDirectory))
            {
                Directory.Delete(_tempDirectory, true);
            }
        }

        /// <summary>
        ///     Verifies that a missing ffprobe executable is wrapped in an invalid operation
        ///     exception by the asynchronous metadata loader.
        /// </summary>
        [Fact]
        public async Task AudioReader_LoadMetadataAsync_WithMissingFfprobe_WrapsFailure()
        {
            string mediaFile = Path.Combine(_tempDirectory, "input.wav");
            File.WriteAllBytes(mediaFile, Array.Empty<byte>());
            using AudioReader reader = new AudioReader(mediaFile, "ffmpeg",
                "alis-missing-ffprobe-" + Guid.NewGuid().ToString("N"));

            InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => reader.LoadMetadataAsync());

            Assert.Contains("Failed to interpret ffprobe audio metadata output", exception.Message);
            Assert.False(reader.MetadataLoaded);
        }

        /// <summary>
        ///     Verifies that Load requires metadata before opening the data stream.
        /// </summary>
        [Fact]
        public void AudioReader_Load_WithoutMetadata_ThrowsInvalidOperationException()
        {
            string mediaFile = Path.Combine(_tempDirectory, "input.wav");
            File.WriteAllBytes(mediaFile, Array.Empty<byte>());
            using AudioReader reader = new AudioReader(mediaFile, "ffmpeg", "ffprobe");

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => reader.Load(16));

            Assert.Contains("load the audio metadata first", exception.Message);
            Assert.False(reader.OpenedForReading);
        }

        /// <summary>
        ///     Verifies that Load opens the data stream and NextFrame(samples) executes with loaded
        ///     metadata even when the fake ffmpeg process returns no audio data.
        /// </summary>
        [UnixOnly]
        public async Task AudioReader_LoadAndNextFrame_WithFakeScripts_ExecuteProcessPaths()
        {
            string mediaFile = Path.Combine(_tempDirectory, "input.wav");
            File.WriteAllBytes(mediaFile, Array.Empty<byte>());
            string ffmpegScript = CreateScript("ffmpeg", "#!/bin/bash\nexit 0\n");
            using AudioReader reader = new AudioReader(mediaFile, ffmpegScript, "ffprobe");
            AudioMetadata metadata = new AudioMetadata
            {
                Format = new AudioFormat { Duration = "0.5" },
                Streams = new List<MediaStream>
                {
                    new MediaStream
                    {
                        CodecType = "audio",
                        CodecName = "pcm_s16le",
                        CodecLongName = "PCM signed 16-bit little-endian",
                        SampleFmt = "s16",
                        SampleRate = "44100",
                        Channels = 2,
                        Duration = "0.5",
                        BitRate = "1411200",
                        BitsPerSample = 16
                    }
                }
            };

            reader.ApplyAudioMetadata(metadata, false);
            await Task.CompletedTask;
            reader.Load(16);

            Assert.True(reader.OpenedForReading);
            Assert.True(reader.MetadataLoaded);
            AudioFrame frame = reader.NextFrame(256);

            Assert.Null(frame);
            Assert.Equal(0, reader.CurrentSampleOffset);
        }

        /// <summary>
        ///     Verifies that Play executes the command path for both window and headless modes.
        /// </summary>
        [UnixOnly]
        public void AudioPlayer_Play_WithFakeScript_ExecutesCommandPaths()
        {
            string script = CreateScript("ffplay_play", "#!/bin/bash\nexit 0\n");
            using AudioPlayer player = new AudioPlayer("input.wav", script);

            Exception headless = Record.Exception(() => player.Play());
            Exception windowed = Record.Exception(() => player.Play(showWindow: true));

            Assert.Null(headless);
            Assert.Null(windowed);
            Assert.False(player.OpenedForWriting);
        }

        /// <summary>
        ///     Verifies that OpenWrite with a show-window flag opens the input stream and
        ///     CloseWrite tears it down.
        /// </summary>
        [UnixOnly]
        public void AudioPlayer_OpenWrite_WithFakeScriptAndShowWindow_OpensAndCloses()
        {
            string script = CreateScript("ffplay_stream", "#!/bin/bash\nexec cat > /dev/null\n");
            using AudioPlayer player = new AudioPlayer(null, script);

            player.OpenWrite(44100, 2, 16, showWindow: true);

            Assert.True(player.OpenedForWriting);
            Assert.NotNull(player.InputDataStream);

            player.CloseWrite();

            Assert.False(player.OpenedForWriting);
        }

        /// <summary>
        ///     Verifies that a non-FFmpeg-gated writer can open and close against a fake script
        ///     in both filename and stream output modes.
        /// </summary>
        [UnixOnly]
        public void AudioWriter_OpenWriteAndCloseWrite_WithFakeScript_ExecutesProcessPaths()
        {
            string script = CreateScript("ffmpeg_writer", "#!/bin/bash\nexec cat > /dev/null\n");
            string outputFile = Path.Combine(_tempDirectory, "output.mp3");
            using (AudioWriter filenameWriter = new AudioWriter(outputFile, 2, 44100, 16,
                       new EncoderOptions { Format = "mp3", EncoderName = "libmp3lame", EncoderArguments = "" }, script))
            {
                filenameWriter.OpenWrite();
                Assert.True(filenameWriter.OpenedForWriting);
                filenameWriter.CloseWrite();
                Assert.False(filenameWriter.OpenedForWriting);
            }

            using MemoryStream destination = new MemoryStream();
            using (AudioWriter streamWriter = new AudioWriter(destination, 2, 44100, 16,
                       new EncoderOptions { Format = "mp3", EncoderName = "libmp3lame", EncoderArguments = "" }, script))
            {
                streamWriter.OpenWrite();
                Assert.True(streamWriter.OpenedForWriting);
                streamWriter.CloseWrite();
                Assert.False(streamWriter.OpenedForWriting);
            }
        }

        /// <summary>
        ///     Creates an executable shell script in the temporary directory.
        /// </summary>
        private string CreateScript(string name, string content)
        {
            string scriptPath = Path.Combine(_tempDirectory, name);
            File.WriteAllText(scriptPath, content);
            File.SetUnixFileMode(
                scriptPath,
                UnixFileMode.UserRead |
                UnixFileMode.UserWrite |
                UnixFileMode.UserExecute |
                UnixFileMode.GroupRead |
                UnixFileMode.GroupExecute |
                UnixFileMode.OtherRead |
                UnixFileMode.OtherExecute);
            return scriptPath;
        }
    }
}
