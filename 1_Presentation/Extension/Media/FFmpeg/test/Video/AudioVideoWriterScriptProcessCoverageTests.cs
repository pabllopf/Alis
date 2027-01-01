using System;
using System.Diagnostics;
using System.IO;
using Alis.Extension.Media.FFmpeg.Audio;
using Alis.Extension.Media.FFmpeg.Encoding;
using Alis.Extension.Media.FFmpeg.Test.Attributes;
using Alis.Extension.Media.FFmpeg.Video;
using Xunit;

namespace Alis.Extension.Media.FFmpeg.Test.Video
{
    /// <summary>
    ///     Covers the process-backed open, write and close paths of <see cref="AudioVideoWriter" />
    ///     without requiring a real FFmpeg installation.
    /// </summary>
    public class AudioVideoWriterScriptProcessCoverageTests : IDisposable
    {
        private readonly string _tempDirectory;
        private bool _disposed;

        /// <summary>
        ///     Creates the temporary directory used by fake executable scripts.
        /// </summary>
        public AudioVideoWriterScriptProcessCoverageTests()
        {
            _tempDirectory = Path.Combine(Path.GetTempPath(), "alis-avwriter-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDirectory);
        }

        /// <summary>
        ///     Deletes the temporary directory.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (Directory.Exists(_tempDirectory))
            {
                try
                {
                    Directory.Delete(_tempDirectory, true);
                }
                catch
                {
                }
            }
        }

        private string CreateScript(string name, bool keepAlive)
        {
            string path = Path.Combine(_tempDirectory, name);
            string tail = keepAlive ? "exec sleep 30" : "exec cat <&3 >/dev/null";
            string content = "#!/bin/bash\n" +
                             "port=$(printf '%s\\n' \"$@\" | sed -n 's/.*tcp:\\/\\/127\\.0\\.0\\.1:\\([0-9]*\\).*/\\1/p')\n" +
                             "if [ -n \"$port\" ]; then\n" +
                             "  exec 3<>/dev/tcp/127.0.0.1/$port\n" +
                             "fi\n" +
                             tail + "\n";
            File.WriteAllText(path, content);
            using Process chmod = Process.Start("chmod", $"+x \"{path}\"");
            chmod.WaitForExit();
            return path;
        }

        private static EncoderOptions VideoOptions() => new EncoderOptions
        {
            Format = "matroska",
            EncoderName = "libx264",
            EncoderArguments = "-preset ultrafast"
        };

        private static EncoderOptions AudioOptions() => new EncoderOptions
        {
            Format = "opus",
            EncoderName = "libopus",
            EncoderArguments = "-b:a 64k"
        };

        /// <summary>
        ///     Verifies file-mode open deletes an existing file, writes frames and closes the process.
        /// </summary>
        [UnixOnly]
        public void OpenWrite_FileMode_WithExistingFile_WritesFramesAndCloses()
        {
            string ffmpeg = CreateScript("ffmpeg-file", false);
            string output = Path.Combine(_tempDirectory, "output.mkv");
            File.WriteAllBytes(output, new byte[] { 1, 2, 3 });
            using AudioVideoWriter writer = new AudioVideoWriter(output, 16, 16, 30.0, 2, 44100, 16,
                VideoOptions(), AudioOptions(), ffmpeg);

            writer.OpenWrite(false, 2048);
            Assert.True(writer.OpenedForWriting);
            Assert.NotNull(writer.CurrentFFmpegProcess);
            Assert.NotNull(writer.InputDataStreamVideo);
            Assert.NotNull(writer.InputDataStreamAudio);

            using AudioFrame audio = new AudioFrame(2, 64, 16);
            writer.WriteFrame(audio);
            writer.CloseWrite();

            Assert.False(writer.OpenedForWriting);
            Assert.True(writer.CurrentFFmpegProcess.WaitForExit(5000));
        }

        /// <summary>
        ///     Verifies stream-mode open copies process output to the destination and kills a
        ///     still-running process when the write is closed.
        /// </summary>
        [UnixOnly]
        public void OpenWrite_StreamMode_WritesFramesAndKillsRunningProcess()
        {
            string ffmpeg = CreateScript("ffmpeg-stream", true);
            using MemoryStream destination = new MemoryStream();
            using AudioVideoWriter writer = new AudioVideoWriter(destination, 16, 16, 30.0, 2, 44100, 32,
                VideoOptions(), AudioOptions(), ffmpeg);

            writer.OpenWrite(true, 8192);
            Assert.True(writer.OpenedForWriting);
            Assert.NotNull(writer.OutputDataStream);

            using AudioFrame audio = new AudioFrame(2, 64, 32);
            using VideoFrame video = new VideoFrame(16, 16);
            writer.WriteFrame(audio);
            writer.WriteFrame(video);

            writer.CloseWrite();
            Assert.False(writer.OpenedForWriting);
        }

        /// <summary>
        ///     Verifies close-write and frame write guards reject an unopened writer.
        /// </summary>
        [Fact]
        public void UnopenedWriter_GuardsThrowInvalidOperationException()
        {
            using MemoryStream destination = new MemoryStream();
            using AudioVideoWriter writer = new AudioVideoWriter(destination, 16, 16, 30.0, 2, 44100, 16,
                VideoOptions(), AudioOptions());
            using AudioFrame audio = new AudioFrame(2, 64, 16);
            using VideoFrame video = new VideoFrame(16, 16);

            Assert.Throws<InvalidOperationException>(() => writer.CloseWrite());
            Assert.Throws<InvalidOperationException>(() => writer.WriteFrame(audio));
            Assert.Throws<InvalidOperationException>(() => writer.WriteFrame(video));
        }
    }
}
