// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:WindowsPlayer.cs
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
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
#if NET8_0_OR_GREATER
using System.Runtime.InteropServices.Marshalling;
#endif
using System.Text;
using System.Threading.Tasks;
using System.Timers;
using Alis.Core.Aspect.Memory;
using Alis.Core.Aspect.Time;
using Alis.Core.Audio.Interfaces;

namespace Alis.Core.Audio.Players
{
    /// <summary>
    ///     The windows player class
    /// </summary>
    /// <seealso cref="IPlayer" />
    internal partial class WindowsPlayer : IPlayer, IDisposable
    {
        /// <summary>
        ///     The MCI alias used by this player's playback device
        /// </summary>
        internal const string MciAlias = "AlisAudioPlayer";

        /// <summary>
        ///     Platform check used by the managed MCI and WASAPI guards. Tests can replace it
        ///     to exercise the Windows code paths on non-Windows hosts.
        /// </summary>
        internal static Func<bool> IsWindowsPlatform { get; set; } = () => RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
            
        /// <summary>
        ///     COM release operation used by <see cref="ReleaseComObject"/>. Tests can replace it
        ///     because real COM objects are unavailable outside Windows.
        /// </summary>
#pragma warning disable CA1416
        internal static Action<object> ReleaseComObjectAction { get; set; } = comObject => Marshal.ReleaseComObject(comObject);
#pragma warning restore CA1416
        
        /// <summary>
        ///     The file name
        /// </summary>
        internal string FileName;

        /// <summary>
        ///     The playback timer
        /// </summary>
        private Timer _playbackTimer;

        /// <summary>
        ///     The play stopwatch
        /// </summary>
        private Clock _playStopwatch;

        /// <summary>
        ///     The playback volume as a percentage. It is applied to the current process audio session only.
        /// </summary>
        internal byte VolumePercent { get; private set; } = 100;

        /// <summary>
        ///     Gets the playback volume as a 0.0 - 1.0 scale
        /// </summary>
        internal float VolumeScale => VolumePercent / 100f;

        /// <summary>
        ///     Gets a value indicating whether this player has an open MCI device
        /// </summary>
        internal bool IsMciDeviceOpen { get; private set; }

        /// <summary>
        ///     Disposes this instance
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        ///     Releases managed and unmanaged resources
        /// </summary>
        /// <param name="disposing">Whether to release managed resources</param>
        [ExcludeFromCodeCoverage]
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                try
                {
                    CloseMciDevice();
                }
                finally
                {
                    _playbackTimer?.Dispose();
                    _playbackTimer = null;
                }
            }
        }

        /// <summary>
        ///     Occurs when playback is finished
        /// </summary>
        public event EventHandler PlaybackFinished;

        /// <summary>
        ///     Gets or sets the value of the playing
        /// </summary>
        public bool Playing { get; private set; }

        /// <summary>
        ///     Gets or sets the value of the paused
        /// </summary>
        public bool Paused { get; private set; }

        /// <summary>
        ///     Plays the file name
        /// </summary>
        /// <param name="fileName">The file name</param>
        [ExcludeFromCodeCoverage]
        public Task Play(string fileName)
        {
            OpenPlayback(ResolveAudioFile(fileName));
            ExecuteMsiCommand(BuildPlayCommand(false));
            Paused = false;
            Playing = true;
            _playbackTimer.Elapsed += HandlePlaybackFinished;
            _playbackTimer.Start();
            _playStopwatch.Start();

            return Task.CompletedTask;
        }


        /// <summary>
        ///     Plays the loop using the specified file name
        /// </summary>
        /// <param name="fileName">The file name</param>
        /// <param name="loop">The loop</param>
        /// <exception cref="FileNotFoundException">File '{fileName}' not found. </exception>
        [ExcludeFromCodeCoverage]
        public Task PlayLoop(string fileName, bool loop)
        {
            OpenPlayback(ResolveAudioFile(fileName));

            if (loop)
            {
                try
                {
                    ExecuteMsiCommand(BuildPlayCommand(true));
                }
                catch (InvalidOperationException ex) when (ex.Message.Contains("Error code: 259"))
                {
                    ExecuteMsiCommand(BuildPlayCommand(false));
                }
            }
            else
            {
                ExecuteMsiCommand(BuildPlayCommand(false));
            }

            Paused = false;
            Playing = true;
            _playbackTimer.Elapsed += HandlePlaybackFinished;
            _playbackTimer.Start();
            _playStopwatch.Start();

            return Task.CompletedTask;
        }

        /// <summary>
        ///     Pauses this instance
        /// </summary>
        [ExcludeFromCodeCoverage]
        public Task Pause()
        {
            if (Playing && !Paused)
            {
                ExecuteMsiCommand(BuildPauseCommand());
                Paused = true;
                _playbackTimer?.Stop();
                _playStopwatch.Stop();
                if (_playbackTimer != null)
                {
                    _playbackTimer.Interval = Math.Max(_playbackTimer.Interval - _playStopwatch.ElapsedMilliseconds, 1);
                }
            }

            return Task.CompletedTask;
        }

        /// <summary>
        ///     Resumes this instance
        /// </summary>
        [ExcludeFromCodeCoverage]
        public Task Resume()
        {
            if (Playing && Paused)
            {
                ExecuteMsiCommand(BuildResumeCommand());
                Paused = false;
                _playbackTimer.Start();
                _playStopwatch.Reset();
                _playStopwatch.Start();
            }

            return Task.CompletedTask;
        }

        /// <summary>
        ///     Stops this instance
        /// </summary>
        [ExcludeFromCodeCoverage]
        public Task Stop()
        {
            if (Playing)
            {
                ExecuteMsiCommand(BuildStopCommand());
                Playing = false;
                Paused = false;
                _playbackTimer?.Stop();
                _playStopwatch.Stop();
            }

            CloseMciDevice();

            return Task.CompletedTask;
        }

        /// <summary>
        ///     Sets the volume of the current process audio session using the specified percent.
        ///     The system output volume is never modified.
        /// </summary>
        /// <param name="percent">The percent</param>
        /// <exception cref="ArgumentOutOfRangeException">Percent can't exceed 100</exception>
        public Task SetVolume(byte percent)
        {
            if (percent > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(percent), "Percent can't exceed 100");
            }

            VolumePercent = percent;

#if !browserwasm
            if (IsWindowsPlatform())
            {
                SetProcessSessionVolume(VolumeScale);
            }
#endif

            return Task.CompletedTask;
        }

        /// <summary>
        ///     Extracts the wav from resources using the specified wav file name
        /// </summary>
        /// <param name="wavFileName">The wav file name</param>
        /// <exception cref="InvalidOperationException">No entry assembly found.</exception>
        /// <exception cref="FileNotFoundException">Resource '{wavFileName}' not found in 'assets.pack'.</exception>
        /// <exception cref="FileNotFoundException">Resource file 'assets.pack' not found in embedded resources.</exception>
        /// <returns>A task containing the string</returns>
        private static string ExtractWavFromResourcesAsync(string wavFileName) => AssetRegistry.GetResourcePathByName(wavFileName);

        /// <summary>
        ///     Resolves a file name to an existing audio file, extracting it from resources when needed
        /// </summary>
        /// <param name="fileName">The file name</param>
        /// <returns>The resolved file path</returns>
        private static string ResolveAudioFile(string fileName)
        {
            if (File.Exists(fileName))
            {
                return fileName;
            }

            try
            {
                return ExtractWavFromResourcesAsync(fileName);
            }
            catch (Exception ex)
            {
                throw new FileNotFoundException($"File '{fileName}' not found.", ex);
            }
        }

        /// <summary>
        ///     Opens this player's own MCI device and prepares its playback state
        /// </summary>
        /// <param name="fileName">The resolved audio file</param>
        private void OpenPlayback(string fileName)
        {
            CloseMciDevice();

            FileName = fileName;
            _playbackTimer = new Timer
            {
                AutoReset = false
            };
            _playStopwatch = new Clock();

            ExecuteMsiCommand(BuildOpenCommand(fileName));
            IsMciDeviceOpen = true;
            ExecuteMsiCommand(BuildStatusCommand());
        }

        /// <summary>
        ///     Closes this player's MCI device without touching any other playback or system volume
        /// </summary>
        private void CloseMciDevice()
        {
            if (!IsMciDeviceOpen)
            {
                return;
            }

            IsMciDeviceOpen = false;

            if (!IsWindowsPlatform())
            {
                return;
            }

            try
            {
                ExecuteMsiCommand(BuildCloseCommand());
            }
            catch (DllNotFoundException)
            {
                // winmm.dll is unavailable outside Windows.
            }
            catch (InvalidOperationException)
            {
                // The device may already be closed.
            }
        }

        /// <summary>
        ///     Builds the MCI command that opens this player's audio device
        /// </summary>
        /// <param name="fileName">The audio file</param>
        /// <returns>The MCI command</returns>
        internal static string BuildOpenCommand(string fileName) => $"open \"{fileName?.Replace("\"", "\\\"")}\" type waveaudio alias {MciAlias}";

        /// <summary>
        ///     Builds the MCI command that reads this player's audio length
        /// </summary>
        /// <returns>The MCI command</returns>
        internal static string BuildStatusCommand() => $"Status {MciAlias} Length";

        /// <summary>
        ///     Builds the MCI command that starts this player's playback
        /// </summary>
        /// <param name="loop">Whether playback should repeat</param>
        /// <returns>The MCI command</returns>
        internal static string BuildPlayCommand(bool loop) => $"Play {MciAlias}{(loop ? " Repeat" : "")}";

        /// <summary>
        ///     Builds the MCI command that pauses this player's playback
        /// </summary>
        /// <returns>The MCI command</returns>
        internal static string BuildPauseCommand() => $"Pause {MciAlias}";

        /// <summary>
        ///     Builds the MCI command that resumes this player's playback
        /// </summary>
        /// <returns>The MCI command</returns>
        internal static string BuildResumeCommand() => $"Resume {MciAlias}";

        /// <summary>
        ///     Builds the MCI command that stops this player's playback
        /// </summary>
        /// <returns>The MCI command</returns>
        internal static string BuildStopCommand() => $"Stop {MciAlias}";

        /// <summary>
        ///     Builds the MCI command that closes this player's audio device
        /// </summary>
        /// <returns>The MCI command</returns>
        internal static string BuildCloseCommand() => $"close {MciAlias}";

#if !browserwasm
        /// <summary>
        /// Ises the dynamic code supported
        /// </summary>
        /// <returns>The bool</returns>
        private static bool IsDynamicCodeSupported()
        {
#if NET5_0_OR_GREATER
            return RuntimeFeature.IsDynamicCodeSupported;
#else
            return true;
#endif
        }

        /// <summary>
        ///     Sets the volume of the current process audio session through WASAPI.
        ///     This changes only the application mixer level, never the system output volume.
        /// </summary>
        /// <param name="scale">The volume scale between 0.0 and 1.0</param>
        [ExcludeFromCodeCoverage]
        private static void SetProcessSessionVolume(float scale)
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows) || !IsDynamicCodeSupported())
            {
                return;
            }

            object deviceObject = null;
            object managerObject = null;
            ISimpleAudioVolume volume = null;

            try
            {
#pragma warning disable ALIS004, ALIS005, IL2072 // Guarded by RuntimeFeature.IsDynamicCodeSupported; skipped on NativeAOT hosts.
                Type enumeratorType = Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"), true);
                object enumeratorObject = Activator.CreateInstance(enumeratorType);
#pragma warning restore ALIS004, ALIS005, IL2072
                IMMDeviceEnumerator enumerator = (IMMDeviceEnumerator) enumeratorObject;

                try
                {
                    if (enumerator.GetDefaultAudioEndpoint(0, 0, out deviceObject) != 0)
                    {
                        return;
                    }

                    Guid managerId = new Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F");
                    if (((IMMDevice) deviceObject).Activate(ref managerId, 1, IntPtr.Zero, out managerObject) != 0)
                    {
                        return;
                    }

                    Guid sessionId = Guid.Empty;
                    if (((IAudioSessionManager) managerObject).GetSimpleAudioVolume(ref sessionId, 0, out volume) != 0)
                    {
                        return;
                    }

                    volume.SetMasterVolume(scale, ref sessionId);
                }
                finally
                {
                    ReleaseComObject(enumerator);
                }
            }
            catch (COMException)
            {
                // No audio endpoint or no active session; the stored volume is still kept.
            }
            catch (InvalidCastException)
            {
                // The audio endpoint does not expose the expected WASAPI interfaces.
            }
            finally
            {
                ReleaseComObject(volume);
                ReleaseComObject(managerObject);
                ReleaseComObject(deviceObject);
            }
        }
#endif

        /// <summary>
        ///     Releases a COM object when present
        /// </summary>
        /// <param name="comObject">The COM object</param>
        internal static void ReleaseComObject(object comObject)
        {
            if (comObject == null)
            {
                return;
            }

            if (!IsWindowsPlatform())
            {
                return;
            }

            try
            {
                ReleaseComObjectAction(comObject);
            }
            catch (InvalidComObjectException)
            {
                // The object was already released.
            }
        }

#if !browserwasm
        /// <summary>
        /// The imm device enumerator interface
        /// </summary>
        [ComImport]
        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            /// <summary>
            /// Enums the audio endpoints using the specified data flow
            /// </summary>
            /// <param name="dataFlow">The data flow</param>
            /// <param name="stateMask">The state mask</param>
            /// <param name="devices">The devices</param>
            /// <returns>The int</returns>
            [PreserveSig]
            int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);

            /// <summary>
            /// Gets the default audio endpoint using the specified data flow
            /// </summary>
            /// <param name="dataFlow">The data flow</param>
            /// <param name="role">The role</param>
            /// <param name="device">The device</param>
            /// <returns>The int</returns>
            [PreserveSig]
            int GetDefaultAudioEndpoint(int dataFlow, int role, out object device);

            /// <summary>
            /// Gets the device using the specified id
            /// </summary>
            /// <param name="id">The id</param>
            /// <param name="device">The device</param>
            /// <returns>The int</returns>
            [PreserveSig]
            int GetDevice(string id, out object device);

            /// <summary>
            /// Registers the endpoint notification callback using the specified client
            /// </summary>
            /// <param name="client">The client</param>
            /// <returns>The int</returns>
            [PreserveSig]
            int RegisterEndpointNotificationCallback(IntPtr client);

            /// <summary>
            /// Unregisters the endpoint notification callback using the specified client
            /// </summary>
            /// <param name="client">The client</param>
            /// <returns>The int</returns>
            [PreserveSig]
            int UnregisterEndpointNotificationCallback(IntPtr client);
        }

        /// <summary>
        /// The imm device interface
        /// </summary>
        [ComImport]
        [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            /// <summary>
            /// Activates the interface id
            /// </summary>
            /// <param name="interfaceId">The interface id</param>
            /// <param name="context">The context</param>
            /// <param name="activationParams">The activation params</param>
            /// <param name="interfaceObject">The interface object</param>
            /// <returns>The int</returns>
            [PreserveSig]
            int Activate(ref Guid interfaceId, int context, IntPtr activationParams, out object interfaceObject);

            /// <summary>
            /// Opens the property store using the specified access
            /// </summary>
            /// <param name="access">The access</param>
            /// <param name="properties">The properties</param>
            /// <returns>The int</returns>
            [PreserveSig]
            int OpenPropertyStore(int access, out IntPtr properties);

            /// <summary>
            /// Gets the id using the specified id
            /// </summary>
            /// <param name="id">The id</param>
            /// <returns>The int</returns>
            [PreserveSig]
            int GetId(out IntPtr id);

            /// <summary>
            /// Gets the state using the specified state
            /// </summary>
            /// <param name="state">The state</param>
            /// <returns>The int</returns>
            [PreserveSig]
            int GetState(out int state);
        }

#if NET8_0_OR_GREATER
        [GeneratedComInterface]
#else
        /// <summary>
        /// The audio session manager interface
        /// </summary>
        [ComImport]
#endif
        [Guid("BFA971F1-4D5E-40BB-935E-967039BFBEE4")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal partial interface IAudioSessionManager
        {
            /// <summary>
            /// Gets the audio session control using the specified session id
            /// </summary>
            /// <param name="sessionId">The session id</param>
            /// <param name="flags">The flags</param>
            /// <param name="control">The control</param>
            /// <returns>The int</returns>
            [PreserveSig]
            int GetAudioSessionControl(ref Guid sessionId, int flags, out IntPtr control);

            /// <summary>
            /// Gets the simple audio volume using the specified session id
            /// </summary>
            /// <param name="sessionId">The session id</param>
            /// <param name="flags">The flags</param>
            /// <param name="volume">The volume</param>
            /// <returns>The int</returns>
            [PreserveSig]
            int GetSimpleAudioVolume(ref Guid sessionId, int flags, out ISimpleAudioVolume volume);
        }

#if NET8_0_OR_GREATER
        [GeneratedComInterface]
#else
        /// <summary>
        /// The simple audio volume interface
        /// </summary>
        [ComImport]
#endif
        [Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal partial interface ISimpleAudioVolume
        {
            /// <summary>
            /// Sets the master volume using the specified level
            /// </summary>
            /// <param name="level">The level</param>
            /// <param name="eventContext">The event context</param>
            /// <returns>The int</returns>
            [PreserveSig]
            int SetMasterVolume(float level, ref Guid eventContext);

            /// <summary>
            /// Gets the master volume using the specified level
            /// </summary>
            /// <param name="level">The level</param>
            /// <returns>The int</returns>
            [PreserveSig]
            int GetMasterVolume(out float level);

            /// <summary>
            /// Sets the mute using the specified mute
            /// </summary>
            /// <param name="mute">The mute</param>
            /// <param name="eventContext">The event context</param>
            /// <returns>The int</returns>
            [PreserveSig]
            int SetMute(int mute, ref Guid eventContext);

            /// <summary>
            /// Gets the mute using the specified mute
            /// </summary>
            /// <param name="mute">The mute</param>
            /// <returns>The int</returns>
            [PreserveSig]
            int GetMute(out int mute);
        }
#endif

        /// <summary>
        ///     Mcis the send string using the specified command
        /// </summary>
        /// <param name="command">The MCI command string to send.</param>
        /// <param name="stringReturn">The string builder to receive return information.</param>
        /// <param name="returnLength">The size of the return buffer.</param>
        /// <param name="hwndCallback">The callback window handle, or IntPtr.Zero if not used.</param>
        /// <returns>Zero if successful, or an error code otherwise.</returns>
        [ExcludeFromCodeCoverage]
        [DllImport("winmm.dll")]
        private static extern int mciSendString(string command, StringBuilder stringReturn, int returnLength, IntPtr hwndCallback);

        /// <summary>
        ///     Mcis the get error string using the specified error code
        /// </summary>
        /// <param name="errorCode">The MCI error code returned by mciSendString.</param>
        /// <param name="errorText">The string builder to receive the error description.</param>
        /// <param name="errorTextSize">The size of the error text buffer.</param>
        /// <returns>Zero if successful, or an error code otherwise.</returns>
        [ExcludeFromCodeCoverage]
        [DllImport("winmm.dll")]
        private static extern int mciGetErrorString(int errorCode, StringBuilder errorText, int errorTextSize);

        /// <summary>
        ///     Handles the playback finished using the specified sender
        /// </summary>
        /// <param name="sender">The sender</param>
        /// <param name="e">The elapsed event arguments.</param>
        internal void HandlePlaybackFinished(object sender, ElapsedEventArgs e)
        {
            Playing = false;
            PlaybackFinished?.Invoke(this, e);
            _playbackTimer?.Dispose();
            _playbackTimer = null;
            CloseMciDevice();
        }

        /// <summary>
        ///     Executes the msi command using the specified command string
        /// </summary>
        /// <param name="commandString">The command string</param>
        /// <exception cref="Exception"></exception>
        [ExcludeFromCodeCoverage]
        internal virtual void ExecuteMsiCommand(string commandString)
        {
            StringBuilder sb = new StringBuilder();

            int result = mciSendString(commandString, sb, 1024 * 1024, IntPtr.Zero);

            if (result != 0)
            {
                StringBuilder errorSb = new StringBuilder($"Error executing MCI command '{commandString}'. Error code: {result}.");
                StringBuilder sb2 = new StringBuilder(128);

                mciGetErrorString(result, sb2, 128);
                errorSb.Append($" Message: {sb2}");

                throw new InvalidOperationException(errorSb.ToString());
            }

            if (commandString.StartsWith("status", StringComparison.OrdinalIgnoreCase) && int.TryParse(sb.ToString(), out int length))
            {
                _playbackTimer.Interval = Math.Max(length, 1);
            }
        }
    }
}
