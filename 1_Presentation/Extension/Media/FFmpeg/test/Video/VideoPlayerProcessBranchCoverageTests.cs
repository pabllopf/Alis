using System;
using System.Diagnostics;
using System.IO;
using Alis.Extension.Media.FFmpeg.Video;
using Xunit;

namespace Alis.Extension.Media.FFmpeg.Test.Video
{
    /// <summary>
    ///     Covers the running/exited previous-process branches of <see cref="VideoPlayer.OpenWrite" />
    ///     without requiring ffmpeg or temporary scripts.
    /// </summary>
    public class VideoPlayerProcessBranchCoverageTests
    {
        private sealed class ProcessVideoPlayer : VideoPlayer
        {
            public ProcessVideoPlayer(string input, string executable) : base(input, executable)
            {
            }
        }

        /// <summary>
        ///     Verifies a running previous process is killed before opening a new stream.
        /// </summary>
        [Fact]
        public void OpenWrite_WithRunningPreviousProcess_KillsItAndOpensStream()
        {
            if (!File.Exists("/bin/sh"))
            {
                return;
            }

            ProcessVideoPlayer player = new ProcessVideoPlayer("input.mp4", "/bin/sh");
            try
            {
                Process previous = player.PlayInBackground(false, "-c \"sleep 5\" #");
                Assert.NotNull(previous);
                Assert.False(previous.HasExited);

                player.OpenWrite(64, 48, "30", "-c \"sleep 5\" #");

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
        ///     Verifies an exited previous process skips killing and still opens a stream.
        /// </summary>
        [Fact]
        public void OpenWrite_WithExitedPreviousProcess_SkipsKillAndOpensStream()
        {
            if (!File.Exists("/bin/sh"))
            {
                return;
            }

            ProcessVideoPlayer player = new ProcessVideoPlayer("input.mp4", "/bin/sh");
            try
            {
                Process previous = player.PlayInBackground(false, "-c \"true\" #");
                Assert.NotNull(previous);
                Assert.True(previous.WaitForExit(5000));
                Assert.True(previous.HasExited);

                player.OpenWrite(64, 48, "30", "-c \"true\" #");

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
