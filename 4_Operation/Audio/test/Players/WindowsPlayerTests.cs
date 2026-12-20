// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:WindowsPlayerTests.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Alis.Core.Audio.Interfaces;
using Alis.Core.Audio.Players;
using Alis.Core.Audio.Test.Players.Attributes;
using Xunit;

namespace Alis.Core.Audio.Test.Players
{
    /// <summary>
    ///     Tests for WindowsPlayer internal methods and uncovered code paths.
    /// </summary>
    public class WindowsPlayerTests
    {
        /// <summary>
        ///     Whether the current host is Windows (winmm is available).
        /// </summary>
        private static bool IsWindows => RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
        /// <summary>
        ///     Tests that constructor initializes Playing and Paused to false.
        /// </summary>
        [Fact]
        public void Constructor_PlayingAndPaused_False()
        {
            WindowsPlayer player = new WindowsPlayer();
            Assert.False(player.Playing);
            Assert.False(player.Paused);
        }

        /// <summary>
        ///     Tests that WindowsPlayer implements IPlayer.
        /// </summary>
        [Fact]
        public void WindowsPlayer_Implements_IPlayer()
        {
            WindowsPlayer player = new WindowsPlayer();
            Assert.IsAssignableFrom<IPlayer>(player);
        }

        /// <summary>
        ///     Tests that WindowsPlayer implements IDisposable.
        /// </summary>
        [Fact]
        public void WindowsPlayer_Implements_IDisposable()
        {
            WindowsPlayer player = new WindowsPlayer();
            Assert.IsAssignableFrom<IDisposable>(player);
        }

        /// <summary>
        ///     Tests that Dispose does not throw.
        /// </summary>
        [Fact]
        public void Dispose_ShouldNotThrow()
        {
            WindowsPlayer player = new WindowsPlayer();
            player.Dispose();
        }

        /// <summary>
        ///     Tests that multiple Dispose calls do not throw.
        /// </summary>
        [Fact]
        public void Dispose_MultipleCalls_ShouldNotThrow()
        {
            WindowsPlayer player = new WindowsPlayer();
            player.Dispose();
            player.Dispose();
            player.Dispose();
        }

        /// <summary>
        ///     Tests that Dispose via using statement works.
        /// </summary>
        [Fact]
        public void Dispose_ViaUsing_ShouldNotThrow()
        {
            using (WindowsPlayer player = new WindowsPlayer())
            {
                Assert.NotNull(player);
            }
        }

        /// <summary>
        ///     Tests that PlaybackFinished event can be subscribed and unsubscribed.
        /// </summary>
        [Fact]
        public void PlaybackFinished_CanSubscribeAndUnsubscribe()
        {
            WindowsPlayer player = new WindowsPlayer();
            EventHandler handler = (sender, e) => { };
            player.PlaybackFinished += handler;
            player.PlaybackFinished -= handler;
        }

        /// <summary>
        ///     Sets up a timer on the player via reflection for HandlePlaybackFinished tests.
        /// </summary>
        private static void SetupTimer(WindowsPlayer player)
        {
            FieldInfo timerField = typeof(WindowsPlayer).GetField("_playbackTimer", BindingFlags.NonPublic | BindingFlags.Instance);
            timerField.SetValue(player, new System.Timers.Timer(100) { AutoReset = false });
        }

        /// <summary>
        ///     Tests that HandlePlaybackFinished sets Playing to false.
        /// </summary>
        [Fact]
        public void HandlePlaybackFinished_SetsPlayingFalse()
        {
            WindowsPlayer player = new WindowsPlayer();
            SetupTimer(player);
            player.HandlePlaybackFinished(null, null);
            Assert.False(player.Playing);
        }

        /// <summary>
        ///     Tests that HandlePlaybackFinished invokes PlaybackFinished event.
        /// </summary>
        [Fact]
        public void HandlePlaybackFinished_InvokesEvent()
        {
            WindowsPlayer player = new WindowsPlayer();
            SetupTimer(player);
            bool invoked = false;
            player.PlaybackFinished += (sender, e) => invoked = true;
            player.HandlePlaybackFinished(null, null);
            Assert.True(invoked);
        }

        /// <summary>
        ///     Tests that HandlePlaybackFinished passes sender and args.
        /// </summary>
        [Fact]
        public void HandlePlaybackFinished_PassesSenderAndArgs()
        {
            WindowsPlayer player = new WindowsPlayer();
            SetupTimer(player);
            object capturedSender = null;
            object capturedArgs = null;
            player.PlaybackFinished += (sender, e) => { capturedSender = sender; capturedArgs = e; };
            player.HandlePlaybackFinished(player, null);
            Assert.Same(player, capturedSender);
            Assert.Null(capturedArgs);
        }

        /// <summary>
        ///     Tests that HandlePlaybackFinished passes null ElapsedEventArgs.
        /// </summary>
        [Fact]
        public void HandlePlaybackFinished_PassesEventArgs()
        {
            WindowsPlayer player = new WindowsPlayer();
            SetupTimer(player);
            EventArgs capturedArgs = new EventArgs();
            player.PlaybackFinished += (sender, e) => capturedArgs = e;
            player.HandlePlaybackFinished(null, null);
            Assert.Null(capturedArgs);
        }

        /// <summary>
        ///     Tests that ExecuteMsiCommand is accessible and throws DllNotFoundException on non-Windows.
        /// </summary>
        [UnixOnly]
        public void ExecuteMsiCommand_OnNonWindows_ThrowsDllNotFoundException()
        {
            WindowsPlayer player = new WindowsPlayer();
            Assert.Throws<DllNotFoundException>(() => player.ExecuteMsiCommand("Status test.wav Length"));
        }

        /// <summary>
        ///     Tests that ExecuteMsiCommand throws with empty command.
        /// </summary>
        [UnixOnly]
        public void ExecuteMsiCommand_WithEmptyCommand_Throws()
        {
            WindowsPlayer player = new WindowsPlayer();
            Assert.Throws<DllNotFoundException>(() => player.ExecuteMsiCommand(string.Empty));
        }

        /// <summary>
        ///     Tests that Play with non-existent file throws FileNotFoundException.
        /// </summary>
        [Fact]
        public async Task Play_NonExistentFile_ThrowsFileNotFoundException()
        {
            WindowsPlayer player = new WindowsPlayer();
            string nonExistent = Path.Combine(Path.GetTempPath(), $"nonexistent_{Guid.NewGuid()}.wav");
            FileNotFoundException ex = await Assert.ThrowsAsync<FileNotFoundException>(() => player.Play(nonExistent));
            Assert.Contains("not found", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        ///     Tests that PlayLoop with non-existent file throws FileNotFoundException.
        /// </summary>
        [Fact]
        public async Task PlayLoop_NonExistentFile_ThrowsFileNotFoundException()
        {
            WindowsPlayer player = new WindowsPlayer();
            string nonExistent = Path.Combine(Path.GetTempPath(), $"nonexistent_{Guid.NewGuid()}.wav");
            FileNotFoundException ex = await Assert.ThrowsAsync<FileNotFoundException>(() => player.PlayLoop(nonExistent, false));
            Assert.Contains("not found", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        ///     Tests that Play with null file name throws FileNotFoundException.
        /// </summary>
        [Fact]
        public async Task Play_NullFileName_ThrowsFileNotFoundException()
        {
            WindowsPlayer player = new WindowsPlayer();
            await Assert.ThrowsAsync<FileNotFoundException>(() => player.Play(null));
        }

        /// <summary>
        ///     Tests that PlayLoop with null file name throws FileNotFoundException.
        /// </summary>
        [Fact]
        public async Task PlayLoop_NullFileName_ThrowsFileNotFoundException()
        {
            WindowsPlayer player = new WindowsPlayer();
            await Assert.ThrowsAsync<FileNotFoundException>(() => player.PlayLoop(null, false));
        }

        /// <summary>
        ///     Tests that Pause when not playing does not change state.
        /// </summary>
        [Fact]
        public async Task Pause_WhenNotPlaying_StateUnchanged()
        {
            WindowsPlayer player = new WindowsPlayer();
            await player.Pause();
            Assert.False(player.Paused);
            Assert.False(player.Playing);
        }

        /// <summary>
        ///     Tests that Resume when not paused does not change state.
        /// </summary>
        [Fact]
        public async Task Resume_WhenNotPaused_StateUnchanged()
        {
            WindowsPlayer player = new WindowsPlayer();
            await player.Resume();
            Assert.False(player.Paused);
            Assert.False(player.Playing);
        }

        /// <summary>
        ///     Tests that Stop when not playing does not change state.
        /// </summary>
        [Fact]
        public async Task Stop_WhenNotPlaying_StateUnchanged()
        {
            WindowsPlayer player = new WindowsPlayer();
            await player.Stop();
            Assert.False(player.Paused);
            Assert.False(player.Playing);
        }

        /// <summary>
        ///     Tests that SetVolume only stores the playback volume and never uses the system volume API.
        /// </summary>
        [Fact]
        public async Task SetVolume_ShouldStoreProcessVolumeOnAnyPlatform()
        {
            WindowsPlayer player = new WindowsPlayer();

            await player.SetVolume(50);

            Assert.Equal(50, player.VolumePercent);
            Assert.Equal(0.5f, player.VolumeScale, 5);
            Assert.Null(typeof(WindowsPlayer).GetMethod("waveOutSetVolume", BindingFlags.Public | BindingFlags.Static));
        }

        /// <summary>
        ///     Tests that Pause after Dispose does not throw.
        /// </summary>
        [Fact]
        public async Task Pause_AfterDispose_DoesNotThrow()
        {
            WindowsPlayer player = new WindowsPlayer();
            player.Dispose();
            await player.Pause();
            Assert.False(player.Paused);
        }

        /// <summary>
        ///     Tests that Resume after Dispose does not throw.
        /// </summary>
        [Fact]
        public async Task Resume_AfterDispose_DoesNotThrow()
        {
            WindowsPlayer player = new WindowsPlayer();
            player.Dispose();
            await player.Resume();
            Assert.False(player.Playing);
        }

        /// <summary>
        ///     Tests that Stop after Dispose does not throw.
        /// </summary>
        [Fact]
        public async Task Stop_AfterDispose_DoesNotThrow()
        {
            WindowsPlayer player = new WindowsPlayer();
            player.Dispose();
            await player.Stop();
            Assert.False(player.Playing);
        }

        /// <summary>
        ///     Tests that PlaybackFinished event can have multiple handlers.
        /// </summary>
        [Fact]
        public void PlaybackFinished_MultipleHandlers()
        {
            WindowsPlayer player = new WindowsPlayer();
            SetupTimer(player);
            int count = 0;
            player.PlaybackFinished += (sender, e) => count++;
            player.PlaybackFinished += (sender, e) => count++;
            player.HandlePlaybackFinished(null, null);
            Assert.Equal(2, count);
        }

        /// <summary>
        ///     Tests that SetVolume maps percentages to the process audio session scale.
        /// </summary>
        [WindowsOnly]
        public async Task SetVolume_ShouldMapPercentToProcessScale()
        {
            WindowsPlayer player = new WindowsPlayer();

            await player.SetVolume(50);
            Assert.Equal(0.5f, player.VolumeScale, 5);

            await player.SetVolume(0);
            Assert.Equal(0f, player.VolumeScale, 5);

            await player.SetVolume(100);
            Assert.Equal(1f, player.VolumeScale, 5);
        }

        /// <summary>
        ///     Tests that SetVolume rejects values above 100 on every platform.
        /// </summary>
        [WindowsOnly]
        public async Task SetVolume_WithInvalidPercent_ShouldThrow()
        {
            WindowsPlayer player = new WindowsPlayer();

            ArgumentOutOfRangeException exception = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => player.SetVolume(byte.MaxValue));

            Assert.Equal("percent", exception.ParamName);
            Assert.Equal(100, player.VolumePercent);
        }

        /// <summary>
        ///     Creates a temporary valid wav file that the Windows MCI device can open.
        /// </summary>
        /// <returns>The file path</returns>
        private static string CreateTempWavFile()
        {
            int sampleRate = 44100;
            short channels = 1;
            short bitsPerSample = 16;
            int dataSize = 88200;
            int blockAlign = channels * bitsPerSample / 8;
            int byteRate = sampleRate * blockAlign;

            string filePath = Path.GetTempFileName() + ".wav";
            using (FileStream stream = File.Create(filePath))
            {
                stream.Write(Encoding.ASCII.GetBytes("RIFF"), 0, 4);
                stream.Write(BitConverter.GetBytes(36 + dataSize), 0, 4);
                stream.Write(Encoding.ASCII.GetBytes("WAVE"), 0, 4);
                stream.Write(Encoding.ASCII.GetBytes("fmt "), 0, 4);
                stream.Write(BitConverter.GetBytes(16), 0, 4);
                stream.Write(BitConverter.GetBytes((short)1), 0, 2);
                stream.Write(BitConverter.GetBytes(channels), 0, 2);
                stream.Write(BitConverter.GetBytes(sampleRate), 0, 4);
                stream.Write(BitConverter.GetBytes(byteRate), 0, 4);
                stream.Write(BitConverter.GetBytes((short)blockAlign), 0, 2);
                stream.Write(BitConverter.GetBytes(bitsPerSample), 0, 2);
                stream.Write(Encoding.ASCII.GetBytes("data"), 0, 4);
                stream.Write(BitConverter.GetBytes(dataSize), 0, 4);
                stream.Write(new byte[dataSize], 0, dataSize);
            }
            return filePath;
        }

        /// <summary>
        ///     Deletes the file with retries to account for the mci device releasing the file asynchronously
        /// </summary>
        /// <param name="path">The path</param>
        private static void DeleteWithRetry(string path)
        {
            for (int attempt = 0; attempt < 20; attempt++)
            {
                try
                {
                    if (File.Exists(path)) File.Delete(path);
                    return;
                }
                catch (IOException)
                {
                    System.Threading.SpinWait.SpinUntil(() => false, 25);
                }
            }
        }

        /// <summary>
        ///     Tests that Play on Windows with existing file starts playback (Windows only).
        /// </summary>
        [WindowsOnly]
        public async Task Play_OnWindows_WithExistingFile_StartsPlayback()
        {
            string tempFile = CreateTempWavFile();
            try
            {
                try
                {
                    using WindowsPlayer player = new WindowsPlayer();

                    if (IsWindows)
                    {
                        await player.Play(tempFile);
                        Assert.True(player.Playing);
                        Assert.False(player.Paused);
                    }
                    else
                    {
                        await Assert.ThrowsAsync<DllNotFoundException>(() => player.Play(tempFile));
                    }
                }
                catch (DllNotFoundException)
                {
                    // Dispose() issues an MCI Stop command that fails on non-Windows hosts.
                }
            }
            finally
            {
                DeleteWithRetry(tempFile);
            }
        }

        /// <summary>
        ///     Tests that PlayLoop on Windows with existing file starts playback (Windows only).
        /// </summary>
        [WindowsOnly]
        public async Task PlayLoop_OnWindows_WithExistingFile_StartsPlayback()
        {
            string tempFile = CreateTempWavFile();
            try
            {
                try
                {
                    using WindowsPlayer player = new WindowsPlayer();

                    if (IsWindows)
                    {
                        await player.PlayLoop(tempFile, false);
                        Assert.True(player.Playing);
                        Assert.False(player.Paused);
                    }
                    else
                    {
                        await Assert.ThrowsAsync<DllNotFoundException>(() => player.PlayLoop(tempFile, false));
                    }
                }
                catch (DllNotFoundException)
                {
                    // Dispose() issues an MCI Stop command that fails on non-Windows hosts.
                }
            }
            finally
            {
                DeleteWithRetry(tempFile);
            }
        }

        /// <summary>
        ///     Tests that every MCI command targets this player's alias instead of the system mixer
        /// </summary>
        [Fact]
        public async Task BuildCommands_ShouldUsePlayerAlias()
        {
            WindowsPlayer player = new WindowsPlayer();
            await player.SetVolume(50);

            Assert.Equal("open \"song.wav\" type waveaudio alias AlisAudioPlayer", WindowsPlayer.BuildOpenCommand("song.wav"));
            Assert.Equal("Status AlisAudioPlayer Length", WindowsPlayer.BuildStatusCommand());
            Assert.Equal("Play AlisAudioPlayer", WindowsPlayer.BuildPlayCommand(false));
            Assert.Equal("Play AlisAudioPlayer Repeat", WindowsPlayer.BuildPlayCommand(true));
            Assert.Equal("Pause AlisAudioPlayer", WindowsPlayer.BuildPauseCommand());
            Assert.Equal("Resume AlisAudioPlayer", WindowsPlayer.BuildResumeCommand());
            Assert.Equal("Stop AlisAudioPlayer", WindowsPlayer.BuildStopCommand());
            Assert.Equal("close AlisAudioPlayer", WindowsPlayer.BuildCloseCommand());
        }
    }
}
