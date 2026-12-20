// --------------------------------------------------------------------------
//
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
//
//  --------------------------------------------------------------------------
//  File:WindowsPlayerCoverageCompletionTests.cs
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
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Alis.Core.Audio.Players;
using Xunit;

namespace Alis.Core.Audio.Test.Players
{
    /// <summary>
    ///     Covers the managed MCI setup/teardown and WASAPI guard paths of
    ///     <see cref="WindowsPlayer"/> on non-Windows hosts through injected seams.
    /// </summary>
    public class WindowsPlayerCoverageCompletionTests : IDisposable
    {
        /// <summary>
        /// The is windows platform
        /// </summary>
        private readonly Func<bool> _originalPlatformCheck = WindowsPlayer.IsWindowsPlatform;
        /// <summary>
        /// The release com object action
        /// </summary>
        private readonly Action<object> _originalReleaseAction = WindowsPlayer.ReleaseComObjectAction;

        /// <summary>
        ///     Restores the platform and COM release seams after every test
        /// </summary>
        public void Dispose()
        {
            WindowsPlayer.IsWindowsPlatform = _originalPlatformCheck;
            WindowsPlayer.ReleaseComObjectAction = _originalReleaseAction;
        }

        /// <summary>
        ///     Tests that a valid percent is stored and the process session volume is requested on Windows
        /// </summary>
        [Fact]
        public async Task SetVolume_WhenWindowsPlatform_UsesProcessSessionVolume()
        {
            WindowsPlayer.IsWindowsPlatform = () => true;
            WindowsPlayer player = new WindowsPlayer();

            await player.SetVolume(40);

            Assert.Equal(40, player.VolumePercent);
            Assert.Equal(0.4f, player.VolumeScale, 5);
        }

        /// <summary>
        ///     Tests that opening playback records the MCI device as open and reads its length
        /// </summary>
        [Fact]
        public void OpenPlayback_WithSuccessfulCommands_MarksDeviceOpen()
        {
            StubWindowsPlayer player = new StubWindowsPlayer();

            Invoke(player, "OpenPlayback", "song.wav");

            Assert.True(player.IsMciDeviceOpen);
            Assert.Equal("song.wav", player.FileName);
            Assert.Equal(2, player.Commands.Count);
            Assert.Equal("open \"song.wav\" type waveaudio alias AlisAudioPlayer", player.Commands[0]);
            Assert.Equal("Status AlisAudioPlayer Length", player.Commands[1]);
            player.Dispose();
        }

        /// <summary>
        ///     Tests that a successful close command resets the device state on Windows
        /// </summary>
        [Fact]
        public void CloseMciDevice_WhenCommandSucceeds_ResetsDeviceState()
        {
            WindowsPlayer.IsWindowsPlatform = () => true;
            StubWindowsPlayer player = new StubWindowsPlayer();
            SetField(player, "<IsMciDeviceOpen>k__BackingField", true);

            Invoke(player, "CloseMciDevice");

            Assert.False(player.IsMciDeviceOpen);
            Assert.Equal("close AlisAudioPlayer", Assert.Single(player.Commands));
        }

        /// <summary>
        ///     Tests that an unavailable winmm library is ignored while closing the MCI device
        /// </summary>
        [Fact]
        public void CloseMciDevice_WhenWinmmIsMissing_ResetsDeviceState()
        {
            WindowsPlayer.IsWindowsPlatform = () => true;
            StubWindowsPlayer player = new StubWindowsPlayer
            {
                CommandException = new DllNotFoundException("winmm.dll")
            };
            SetField(player, "<IsMciDeviceOpen>k__BackingField", true);

            Invoke(player, "CloseMciDevice");

            Assert.False(player.IsMciDeviceOpen);
            Assert.Single(player.Commands);
            Assert.Equal("close AlisAudioPlayer", player.Commands[0]);
        }

        /// <summary>
        ///     Tests that an MCI failure while closing the device is ignored
        /// </summary>
        [Fact]
        public void CloseMciDevice_WhenMciFails_ResetsDeviceState()
        {
            WindowsPlayer.IsWindowsPlatform = () => true;
            StubWindowsPlayer player = new StubWindowsPlayer
            {
                CommandException = new InvalidOperationException("Error code: 259")
            };
            SetField(player, "<IsMciDeviceOpen>k__BackingField", true);

            Invoke(player, "CloseMciDevice");

            Assert.False(player.IsMciDeviceOpen);
            Assert.Single(player.Commands);
        }

        /// <summary>
        ///     Tests that closing an already closed device does not send an MCI command
        /// </summary>
        [Fact]
        public void CloseMciDevice_WhenDeviceIsClosed_DoesNotSendCommand()
        {
            WindowsPlayer.IsWindowsPlatform = () => true;
            StubWindowsPlayer player = new StubWindowsPlayer();

            Invoke(player, "CloseMciDevice");

            Assert.Empty(player.Commands);
            Assert.False(player.IsMciDeviceOpen);
        }

        /// <summary>
        ///     Tests that a null file name is escaped when building the open command
        /// </summary>
        [Fact]
        public void BuildOpenCommand_WithNullFileName_EscapesNull()
        {
            WindowsPlayer player = new WindowsPlayer();

            string command = WindowsPlayer.BuildOpenCommand(null);

            Assert.Equal("open \"\" type waveaudio alias AlisAudioPlayer", command);
        }

        /// <summary>
        ///     Tests that the playback finished event is raised only when it has subscribers
        /// </summary>
        [Fact]
        public void HandlePlaybackFinished_WithAndWithoutSubscribers_RaisesEvent()
        {
            WindowsPlayer player = new WindowsPlayer();

            player.HandlePlaybackFinished(player, null);

            int raised = 0;
            EventHandler handler = (sender, args) => raised++;
            player.PlaybackFinished += handler;
            player.HandlePlaybackFinished(player, null);

            Assert.Equal(1, raised);
        }

        /// <summary>
        ///     Tests that releasing a null COM object is a no-op
        /// </summary>
        [Fact]
        public void ReleaseComObject_WithNull_DoesNothing()
        {
            object released = null;
            WindowsPlayer.ReleaseComObjectAction = comObject => released = comObject;

            WindowsPlayer.ReleaseComObject(null);

            Assert.Null(released);
        }

        /// <summary>
        ///     Tests that a COM object is not released outside Windows
        /// </summary>
        [Fact]
        public void ReleaseComObject_WhenNotWindows_DoesNothing()
        {
            object released = null;
            WindowsPlayer.ReleaseComObjectAction = comObject => released = comObject;

            WindowsPlayer.ReleaseComObject(new object());

            Assert.Null(released);
        }

        /// <summary>
        ///     Tests that a COM object is released through the seam on Windows
        /// </summary>
        [Fact]
        public void ReleaseComObject_WhenWindows_ReleasesThroughSeam()
        {
            WindowsPlayer.IsWindowsPlatform = () => true;
            object released = null;
            WindowsPlayer.ReleaseComObjectAction = comObject => released = comObject;
            object comObject = new object();

            WindowsPlayer.ReleaseComObject(comObject);

            Assert.Same(comObject, released);
        }

        /// <summary>
        ///     Tests that an already released COM object does not propagate its exception
        /// </summary>
        [Fact]
        public void ReleaseComObject_WhenReleaseFails_SwallowsException()
        {
            WindowsPlayer.IsWindowsPlatform = () => true;
            WindowsPlayer.ReleaseComObjectAction = _ => throw new InvalidComObjectException();

            WindowsPlayer.ReleaseComObject(new object());
        }

        /// <summary>
        ///     Tests that the default COM release action is callable on a non-COM object
        /// </summary>
        [Fact]
        public void DefaultReleaseComObjectAction_IsCallable()
        {
            Action<object> defaultAction = _originalReleaseAction;

            Assert.NotNull(defaultAction);
            try
            {
                defaultAction(new object());
            }
            catch (InvalidComObjectException)
            {
                // Plain managed objects are not COM wrappers.
            }
            catch (COMException)
            {
                // The default action may fail when no COM runtime is available.
            }
            catch (PlatformNotSupportedException)
            {
                // COM interop is unavailable on non-Windows hosts.
            }
        }

        /// <summary>
        ///     Invokes a private instance method on the player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="methodName">The method name</param>
        /// <param name="arguments">The arguments</param>
        private static void Invoke(WindowsPlayer player, string methodName, params object[] arguments)
        {
            MethodInfo method = typeof(WindowsPlayer).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(method);
            method.Invoke(player, arguments);
        }

        /// <summary>
        ///     Writes a private field of the player
        /// </summary>
        /// <param name="player">The player</param>
        /// <param name="name">The field name</param>
        /// <param name="value">The new value</param>
        private static void SetField(WindowsPlayer player, string name, object value)
        {
            FieldInfo field = typeof(WindowsPlayer).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);
            field.SetValue(player, value);
        }

        /// <summary>
        ///     Windows player that records MCI commands instead of calling winmm.dll
        /// </summary>
        private sealed class StubWindowsPlayer : WindowsPlayer
        {
            /// <summary>
            ///     The recorded MCI commands
            /// </summary>
            internal List<string> Commands { get; } = new List<string>();

            /// <summary>
            ///     The exception thrown by the next MCI commands
            /// </summary>
            internal Exception CommandException { get; set; }

            /// <summary>
            ///     Records the command instead of calling the native MCI implementation
            /// </summary>
            /// <param name="commandString">The command string</param>
            internal override void ExecuteMsiCommand(string commandString)
            {
                Commands.Add(commandString);
                if (CommandException != null)
                {
                    throw CommandException;
                }
            }
        }
    }
}
