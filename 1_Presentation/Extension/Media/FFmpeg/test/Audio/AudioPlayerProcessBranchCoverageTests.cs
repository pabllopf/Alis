using System;
using System.Diagnostics;
using System.IO;
using Alis.Extension.Media.FFmpeg.Audio;
using Xunit;

namespace Alis.Extension.Media.FFmpeg.Test.Audio
{
    /// <summary>
    ///     Covers the previous-process kill and exited-process branches of
    ///     <see cref="AudioPlayer.OpenWrite" /> without requiring ffmpeg.
    /// </summary>
    public class AudioPlayerProcessBranchCoverageTests
    {
        private sealed class ProcessAudioPlayer : AudioPlayer
        {
            public ProcessAudioPlayer(string input, string executable) : base(input, executable)
            {
            }
        }

        /// <summary>
        ///     Verifies a still-running previous process is killed before opening a new stream.
        /// </summary>
        [Fact]
        public void OpenWrite_WithRunningPreviousProcess_KillsItAndOpensStream()
        {
            if (!File.Exists("/bin/sh"))
            {
                return;
            }

            ProcessAudioPlayer player = new ProcessAudioPlayer("input.wav", "/bin/sh");
            try
            {
                Process previous = player.PlayInBackground("-c \"sleep 5\" #", false, false);
                Assert.NotNull(previous);
                Assert.False(previous.HasExited);

                player.OpenWrite(44100, 2, 16, "-c \"sleep 5\" #");

                Assert.True(player.OpenedForWriting);
                Assert.NotNull(player.InputDataStream);
                Assert.True(previous.WaitForExit(5000));
                Assert.True(previous.HasExited);
            }
            finally
            {
                player.Dispose();
            }
        }

        /// <summary>
        ///     Verifies an already-exited previous process skips killing and still opens a stream.
        /// </summary>
        [Fact]
        public void OpenWrite_WithExitedPreviousProcess_SkipsKillAndOpensStream()
        {
            if (!File.Exists("/bin/sh"))
            {
                return;
            }

            ProcessAudioPlayer player = new ProcessAudioPlayer("input.wav", "/bin/sh");
            try
            {
                Process previous = player.PlayInBackground("-c \"true\" #", false, false);
                Assert.NotNull(previous);
                Assert.True(previous.WaitForExit(5000));
                Assert.True(previous.HasExited);

                player.OpenWrite(44100, 2, 16, "-c \"true\" #");

                Assert.True(player.OpenedForWriting);
                Assert.NotNull(player.InputDataStream);
            }
            finally
            {
                player.Dispose();
            }
        }
    }
}
