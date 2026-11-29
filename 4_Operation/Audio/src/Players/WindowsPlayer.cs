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
using System.Runtime.InteropServices;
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
    internal class WindowsPlayer : IPlayer, IDisposable
    {
        /// <summary>
        ///     The file name
        /// </summary>
        internal string _fileName;

        /// <summary>
        ///     The playback timer
        /// </summary>
        private Timer _playbackTimer;

        /// <summary>
        ///     The play stopwatch
        /// </summary>
        private Clock _playStopwatch;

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
                    if (_fileName != null)
                    {
                        ExecuteMsiCommand($"Stop {_fileName}");
                    }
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
            if (!File.Exists(fileName))
            {
                try
                {
                    fileName = ExtractWavFromResourcesAsync(fileName);
                }
                catch (Exception ex)
                {
                    throw new FileNotFoundException($"File '{fileName}' not found.", ex);
                }
            }

            _fileName = fileName;
            _playbackTimer = new Timer
            {
                AutoReset = false
            };
            _playStopwatch = new Clock();
            ExecuteMsiCommand($"Status {_fileName} Length");
            ExecuteMsiCommand($"Play {_fileName}");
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
            if (!File.Exists(fileName))
            {
                try
                {
                    fileName = ExtractWavFromResourcesAsync(fileName);
                }
                catch (Exception ex)
                {
                    throw new FileNotFoundException($"File '{fileName}' not found.", ex);
                }
            }

            _fileName = fileName;
            _playbackTimer = new Timer {AutoReset = false};
            _playStopwatch = new Clock();

            ExecuteMsiCommand($"Status {_fileName} Length");
            if (loop)
            {
                try
                {
                    ExecuteMsiCommand($"Play {_fileName} Repeat");
                }
                catch (InvalidOperationException ex) when (ex.Message.Contains("Error code: 259"))
                {
                    ExecuteMsiCommand($"Play {_fileName}");
                }
            }
            else
            {
                ExecuteMsiCommand($"Play {_fileName}");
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
                ExecuteMsiCommand($"Pause {_fileName}");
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
                ExecuteMsiCommand($"Resume {_fileName}");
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
                ExecuteMsiCommand($"Stop {_fileName}");
                Playing = false;
                Paused = false;
                _playbackTimer?.Stop();
                _playStopwatch.Stop();
            }

            return Task.CompletedTask;
        }

        /// <summary>
        ///     Sets the volume using the specified percent
        /// </summary>
        /// <param name="percent">The percent</param>
        [ExcludeFromCodeCoverage]
        public Task SetVolume(byte percent)
        {
            // Calculate the volume that's being set
            int newVolume = ushort.MaxValue / 100 * percent;
            // Set the same volume for both the left and the right channels
            uint newVolumeAllChannels = ((uint) newVolume & 0x0000ffff) | ((uint) newVolume << 16);
            // Set the volume
            waveOutSetVolume(IntPtr.Zero, newVolumeAllChannels);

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
        ///     Waves the out set volume using the specified hwo
        /// </summary>
        /// <param name="hwo">The handle to the waveform-audio output device.</param>
        /// <param name="dwVolume">The new volume setting (low word = left channel, high word = right channel).</param>
        /// <returns>MMSYSERR_NOERROR (0) if successful, or an error code otherwise.</returns>
        [ExcludeFromCodeCoverage]
        [DllImport("winmm.dll")]
        public static extern int waveOutSetVolume(IntPtr hwo, uint dwVolume);

        /// <summary>
        ///     Handles the playback finished using the specified sender
        /// </summary>
        /// <param name="sender">The sender</param>
        /// <param name="e">The elapsed event arguments.</param>
        internal void HandlePlaybackFinished(object sender, ElapsedEventArgs e)
        {
            Playing = false;
            PlaybackFinished?.Invoke(this, e);
            _playbackTimer.Dispose();
            _playbackTimer = null;
        }

        /// <summary>
        ///     Executes the msi command using the specified command string
        /// </summary>
        /// <param name="commandString">The command string</param>
        /// <exception cref="Exception"></exception>
        [ExcludeFromCodeCoverage]
        internal void ExecuteMsiCommand(string commandString)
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

            if (commandString.ToLower().StartsWith("status") && int.TryParse(sb.ToString(), out int length))
            {
                _playbackTimer.Interval = Math.Max(length, 1);
            }
        }
    }
}