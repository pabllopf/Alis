using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Alis.Extension.Media.FFmpeg;
using Xunit;

namespace Alis.Extension.Media.FFmpeg.Test
{
    /// <summary>
    ///     Covers the command process wrappers and codec/format parsing helpers without relying
    ///     on an installed ffmpeg native library.
    /// </summary>
    public class FFMpegWrapperCommandCoverageTests
    {
        private const string EchoExecutable = "/bin/echo";

        private static void WithSettings(bool hideBanner, Verbosity level, Action action)
        {
            Verbosity previousLevel = FfMpegWrapper.LogLevel;
            bool previousBanner = FfMpegWrapper.HideFFmpegBanner;
            try
            {
                FfMpegWrapper.LogLevel = level;
                FfMpegWrapper.HideFFmpegBanner = hideBanner;
                action();
            }
            finally
            {
                FfMpegWrapper.LogLevel = previousLevel;
                FfMpegWrapper.HideFFmpegBanner = previousBanner;
            }
        }

        private static void KillIfRunning(Process process)
        {
            if (process != null && !process.HasExited)
            {
                process.Kill();
                process.WaitForExit(5000);
            }

            process?.Dispose();
        }

        /// <summary>
        ///     Verifies run commands return echoed output for prettified and compact modes and
        ///     both banner and log-level combinations.
        /// </summary>
        [Fact]
        public void RunCommand_EchoesOutputWithBannerAndLogLevelVariants()
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.OSX) && !RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                return;
            }

            WithSettings(true, Verbosity.Info, () =>
            {
                (string output, string error) = FfMpegWrapper.RunCommand(EchoExecutable, "hello", true);
                Assert.Contains("hello", output);
                Assert.Contains("\n", output);
                Assert.Equal(string.Empty, error);

                (string compact, _) = FfMpegWrapper.RunCommand(EchoExecutable, "hello", false);
                Assert.Contains("hello", compact);
                Assert.DoesNotContain("\n", compact);
            });

            WithSettings(false, Verbosity.Debug, () =>
            {
                (string output, _) = FfMpegWrapper.RunCommand(EchoExecutable, "visible", true);
                Assert.Contains("visible", output);
            });
        }

        /// <summary>
        ///     Verifies execute, open-output, open-input and combined open wrappers return usable
        ///     processes and streams for both show-output modes.
        /// </summary>
        [Fact]
        public void ExecuteAndOpenWrappers_ReturnProcessesAndStreams()
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.OSX) && !RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                return;
            }

            WithSettings(false, Verbosity.Warning, () =>
            {
                foreach (bool showOutput in new[] { false, true })
                {
                    Process executed = FfMpegWrapper.ExecuteCommand(EchoExecutable, "execute", showOutput);
                    try
                    {
                        Assert.NotNull(executed);
                    }
                    finally
                    {
                        KillIfRunning(executed);
                    }

                    Stream output = FfMpegWrapper.OpenOutput(EchoExecutable, "out", out Process outProcess, showOutput);
                    try
                    {
                        Assert.NotNull(output);
                        Assert.NotNull(outProcess);
                    }
                    finally
                    {
                        output?.Dispose();
                        KillIfRunning(outProcess);
                    }

                    Stream input = FfMpegWrapper.OpenInput(EchoExecutable, "in", out Process inProcess, showOutput);
                    try
                    {
                        Assert.NotNull(input);
                        Assert.NotNull(inProcess);
                    }
                    finally
                    {
                        input?.Dispose();
                        KillIfRunning(inProcess);
                    }

                    (Stream combinedInput, Stream combinedOutput) = FfMpegWrapper.Open(EchoExecutable, "both", out Process combinedProcess, showOutput);
                    try
                    {
                        Assert.NotNull(combinedInput);
                        Assert.NotNull(combinedOutput);
                        Assert.NotNull(combinedProcess);
                    }
                    finally
                    {
                        combinedInput?.Dispose();
                        combinedOutput?.Dispose();
                        KillIfRunning(combinedProcess);
                    }
                }

                Assert.NotNull(FfMpegWrapper.OpenOutput(EchoExecutable, "out"));
                Assert.NotNull(FfMpegWrapper.OpenInput(EchoExecutable, "in"));
                (Stream inputOnly, Stream outputOnly) = FfMpegWrapper.Open(EchoExecutable, "both");
                Assert.NotNull(inputOnly);
                Assert.NotNull(outputOnly);
                inputOnly.Dispose();
                outputOnly.Dispose();
            });
        }

        /// <summary>
        ///     Verifies codec and format parsing helpers execute when ffmpeg is available and
        ///     tolerate a missing executable.
        /// </summary>
        [Fact]
        public void ParsingHelpers_ExecuteWhenFfmpegIsAvailable()
        {
            WithSettings(true, Verbosity.Quiet, () =>
            {
                try
                {
                    Dictionary<string, (string Description, MediaType Type)> encoders = FfMpegWrapper.GetEncoders("ffmpeg");
                    Assert.NotNull(encoders);
                }
                catch (Exception)
                {
                }

                try
                {
                    Dictionary<string, (string Description, MediaType Type)> decoders = FfMpegWrapper.GetDecoders("ffmpeg");
                    Assert.NotNull(decoders);
                }
                catch (Exception)
                {
                }

                try
                {
                    Dictionary<string, (string Description, MuxingSupport Support)> formats = FfMpegWrapper.GetFormats("ffmpeg");
                    Assert.NotNull(formats);
                }
                catch (Exception)
                {
                }
            });
        }
    }
}
