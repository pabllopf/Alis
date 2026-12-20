// --------------------------------------------------------------------------
//
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
//
//  --------------------------------------------------------------------------
//  File:UnixPlayerBaseCoverageCompletionTests.cs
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
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Alis.Core.Audio.Players;
using Xunit;

namespace Alis.Core.Audio.Test.Players
{
    /// <summary>
    ///     Covers the volume-restart, loop-exit and process-cleanup paths of
    ///     <see cref="UnixPlayerBase"/> that are not reachable through a normal playback session.
    /// </summary>
    public class UnixPlayerBaseCoverageCompletionTests
    {
        /// <summary>
        ///     Tests that restarting playback while stopped is a no-op
        /// </summary>
        [Fact]
        public async Task RestartCurrentPlayback_WhenNotPlaying_DoesNotStartPlayback()
        {
            StubUnixPlayer player = new StubUnixPlayer();

            await player.RestartCurrentPlayback();

            Assert.False(player.Playing);
            Assert.Null(GetField(player, "_process"));
        }

        /// <summary>
        ///     Tests that restarting playback without a resolvable file is a no-op
        /// </summary>
        [Fact]
        public async Task RestartCurrentPlayback_WithoutResolvableFile_DoesNotStartPlayback()
        {
            StubUnixPlayer player = new StubUnixPlayer();
            SetField(player, "<Playing>k__BackingField", true);
            SetField(player, "_lastExtractedFile", Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".wav"));
            SetField(player, "_lastPlayedFile", string.Empty);

            await player.RestartCurrentPlayback();

            Assert.True(player.Playing);
            Assert.Null(GetField(player, "_process"));
        }

        /// <summary>
        ///     Tests that restarting a plain playback uses the last extracted file
        /// </summary>
        [Fact]
        public async Task RestartCurrentPlayback_WithExtractedFile_ReplaysIt()
        {
            StubUnixPlayer player = new StubUnixPlayer();
            string audioFile = Path.GetTempFileName();
            SetField(player, "<Playing>k__BackingField", true);
            SetField(player, "_lastExtractedFile", audioFile);
            SetField(player, "_lastPlayedFile", "ignored.wav");

            try
            {
                await player.RestartCurrentPlayback();

                Assert.True(player.Playing);
                Assert.False(player.IsLooping);
                Assert.NotNull(GetField(player, "_process"));
                Assert.Equal(audioFile, player._lastPlayedFile);
            }
            finally
            {
                await player.Stop();
                File.Delete(audioFile);
            }
        }

        /// <summary>
        ///     Tests that restarting a paused loop restores looping and paused state
        /// </summary>
        [Fact]
        public async Task RestartCurrentPlayback_WhenLoopingAndPaused_RestoresBothFlags()
        {
            StubUnixPlayer player = new StubUnixPlayer();
            string audioFile = Path.GetTempFileName();
            SetField(player, "<Playing>k__BackingField", true);
            SetField(player, "<Paused>k__BackingField", true);
            SetField(player, "<IsLooping>k__BackingField", true);
            SetField(player, "_lastExtractedFile", Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".wav"));
            SetField(player, "_lastPlayedFile", audioFile);

            try
            {
                await player.RestartCurrentPlayback();

                Assert.True(player.Playing);
                Assert.True(player.IsLooping);
                Assert.True(player.Paused);
                Assert.NotNull(player.LoopToken);
            }
            finally
            {
                await player.Stop();
                File.Delete(audioFile);
            }
        }

        /// <summary>
        ///     Tests that a process which cannot be killed is still disposed and cleared on stop
        /// </summary>
        [Fact]
        public async Task Stop_WhenKillThrows_StillClearsPlaybackState()
        {
            StubUnixPlayer player = new StubUnixPlayer();
            SetField(player, "_process", new Process());
            SetField(player, "<Playing>k__BackingField", true);
            SetField(player, "<Paused>k__BackingField", true);

            await player.Stop();

            Assert.False(player.Playing);
            Assert.False(player.Paused);
            Assert.Null(GetField(player, "_process"));
        }

        /// <summary>
        ///     Tests that the background loop exits when playback finishes before the token changes
        /// </summary>
        [Fact]
        public async Task PlayLoop_WhenPlaybackFinishes_ExitsTheLoop()
        {
            StubUnixPlayer player = new StubUnixPlayer();
            string audioFile = Path.GetTempFileName();

            try
            {
                await player.PlayLoop(audioFile, true);
                Assert.True(player.IsLooping);
                Assert.NotNull(player.LoopToken);

                object loopToken = player.LoopToken;
                player.HandlePlaybackFinished(player, EventArgs.Empty);

                await TestTiming.WaitAsync(250);

                Assert.False(player.Playing);
                Assert.Same(loopToken, player.LoopToken);
            }
            finally
            {
                await player.Stop();
                File.Delete(audioFile);
            }
        }

        /// <summary>
        ///     Reads a private or internal field of the base player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="name">The field name</param>
        /// <returns>The field value</returns>
        private static object GetField(UnixPlayerBase player, string name)
        {
            FieldInfo field = typeof(UnixPlayerBase).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);
            return field.GetValue(player);
        }

        /// <summary>
        ///     Writes a private or internal field of the base player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="name">The field name</param>
        /// <param name="value">The new value</param>
        private static void SetField(UnixPlayerBase player, string name, object value)
        {
            FieldInfo field = typeof(UnixPlayerBase).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);
            field.SetValue(player, value);
        }

        /// <summary>
        ///     Minimal unix player that uses harmless shell commands and a short loop duration
        /// </summary>
        private sealed class StubUnixPlayer : UnixPlayerBase
        {
            /// <summary>
            ///     Sets the volume using the specified percent
            /// </summary>
            /// <param name="percent">The percent</param>
            public override Task SetVolume(byte percent) => Task.CompletedTask;

            /// <summary>
            ///     Gets the playback command
            /// </summary>
            /// <param name="fileName">The file name</param>
            /// <returns>The command</returns>
            internal override string GetBashCommand(string fileName) => "sleep 30 #";

            /// <summary>
            ///     Gets a short duration so the background loop wakes up quickly
            /// </summary>
            /// <param name="fileName">The file name</param>
            /// <returns>The duration</returns>
            internal override double GetAudioDuration(string fileName) => 0.1;
        }
    }
}
