// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:UnixPlayerBase.cs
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
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Alis.Core.Aspect.Memory;
using Alis.Core.Audio.Interfaces;

namespace Alis.Core.Audio.Players
{
    /// <summary>
    ///     The unix player base class
    /// </summary>
    /// <seealso cref="IPlayer" />
    public abstract class UnixPlayerBase : IPlayer
    {
        /// <summary>
        ///     The pause process command
        /// </summary>
        internal const string PauseProcessCommand = "kill -STOP {0}";

        /// <summary>
        ///     The resume process command
        /// </summary>
        internal const string ResumeProcessCommand = "kill -CONT {0}";

        /// <summary>
        ///     The last extracted file
        /// </summary>
        internal string _lastExtractedFile;

        /// <summary>
        ///     The last played file
        /// </summary>
        internal string _lastPlayedFile;

        /// <summary>
        ///     The process
        /// </summary>
        private Process _process;

        /// <summary>
        ///     The playback volume expressed as a 0.0 - 1.0 scale.
        ///     It is applied to the audio process, not to the operating system output volume.
        /// </summary>
        internal float VolumeScale { get; set; } = 1f;

        /// <summary>
        ///     Gets a value indicating whether the current playback is looping
        /// </summary>
        internal bool IsLooping { get; private set; }

        /// <summary>
        ///     Identifies the loop task that owns the current playback
        /// </summary>
        internal object LoopToken { get; private set; }

        /// <summary>
        ///     Event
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
        /// <exception cref="FileNotFoundException">
        ///     The specified audio file '{fileName}' was not found and could not be extracted
        ///     from resources.
        /// </exception>
        public async Task Play(string fileName)
        {
            await Stop();

            if ((_lastPlayedFile == fileName) && !string.IsNullOrEmpty(_lastExtractedFile) && File.Exists(_lastExtractedFile))
            {
                fileName = _lastExtractedFile;
            }
            else
            {
                if (!File.Exists(fileName))
                {
                    try
                    {
                        fileName = ExtractWavFromResourcesAsync(fileName);
                        _lastExtractedFile = fileName;
                    }
                    catch (Exception ex)
                    {
                        throw new FileNotFoundException($"The specified audio file '{fileName}' was not found and could not be extracted from resources.", ex);
                    }
                }
                else
                {
                    _lastExtractedFile = fileName;
                }

                _lastPlayedFile = fileName;
            }

            IsLooping = false;
            LoopToken = null;
            _process = StartBashProcess(BuildPlayCommand(fileName));
            _process.EnableRaisingEvents = true;
            _process.Exited += HandlePlaybackFinished;
            _process.ErrorDataReceived += HandlePlaybackFinished;
            _process.Disposed += HandlePlaybackFinished;
            Playing = true;
        }

        /// <summary>
        ///     Plays the loop using the specified file name
        /// </summary>
        /// <param name="fileName">The file name</param>
        /// <param name="loop">The loop</param>
        public async Task PlayLoop(string fileName, bool loop)
        {
            await Stop();

            if ((_lastPlayedFile == fileName) && !string.IsNullOrEmpty(_lastExtractedFile) && File.Exists(_lastExtractedFile))
            {
                fileName = _lastExtractedFile;
            }
            else
            {
                if (!File.Exists(fileName))
                {
                    fileName = ExtractWavFromResourcesAsync(fileName);
                    _lastExtractedFile = fileName;
                }
                else
                {
                    _lastExtractedFile = fileName;
                }

                _lastPlayedFile = fileName;
            }

            if (!loop)
            {
                IsLooping = false;
                LoopToken = null;
                _process = StartBashProcess(BuildPlayCommand(fileName));
                _process.EnableRaisingEvents = true;
                _process.Exited += HandlePlaybackFinished;
                Playing = true;
                return;
            }

            IsLooping = true;
            Playing = true;
            double duration = Math.Max(0.1, GetAudioDuration(fileName) - 0.1);
            object loopToken = new object();
            LoopToken = loopToken;

            _process = StartBashProcess(BuildPlayCommand(fileName));
            _process.EnableRaisingEvents = true;

            _ = Task.Run(async () =>
            {
                while (Playing && ReferenceEquals(LoopToken, loopToken))
                {
                    await Task.Delay(TimeSpan.FromSeconds(duration));

                    if (!Playing || !ReferenceEquals(LoopToken, loopToken))
                    {
                        break;
                    }

                    _process = StartBashProcess(BuildPlayCommand(fileName));
                    _process.EnableRaisingEvents = true;
                }
            });
        }

        /// <summary>
        ///     Pauses this instance
        /// </summary>
        public Task Pause()
        {
            if (Playing && !Paused && (_process != null))
            {
                Process tempProcess = StartBashProcess(string.Format(PauseProcessCommand, _process.Id));
                tempProcess.WaitForExit();
                Paused = true;
            }

            return Task.CompletedTask;
        }

        /// <summary>
        ///     Resumes this instance
        /// </summary>
        [ExcludeFromCodeCoverage]
        public Task Resume()
        {
            if (Playing && Paused && (_process != null))
            {
                Process tempProcess = StartBashProcess(string.Format(ResumeProcessCommand, _process.Id));
                tempProcess.WaitForExit();
                Paused = false;
            }

            return Task.CompletedTask;
        }

        /// <summary>
        ///     Stops this instance
        /// </summary>
        public Task Stop()
        {
            if (_process != null)
            {
                DetachPlaybackEvents(_process);

                try
                {
                    _process.Kill();
                }
                catch (Exception)
                {
                    // The playback process may have already exited.
                }

                _process.Dispose();
                _process = null;
            }

            LoopToken = null;
            IsLooping = false;
            Playing = false;
            Paused = false;

            return Task.CompletedTask;
        }

        /// <summary>
        ///     Sets the volume using the specified percent
        /// </summary>
        /// <param name="percent">The percent</param>
        public abstract Task SetVolume(byte percent);

        /// <summary>
        ///     Builds the playback command including the volume of this player
        /// </summary>
        /// <param name="fileName">The file name</param>
        /// <returns>The command used to play the file</returns>
        internal string BuildPlayCommand(string fileName)
        {
            string bashToolName = GetBashCommand(fileName);
            string volumeArguments = GetVolumeArguments();

            return string.IsNullOrEmpty(volumeArguments)
                ? $"{bashToolName} '{fileName}'"
                : $"{bashToolName} {volumeArguments} '{fileName}'";
        }

        /// <summary>
        ///     Gets the tool specific arguments used to apply the playback volume.
        ///     Players whose tool cannot change its own volume keep the default empty value.
        /// </summary>
        /// <returns>The volume arguments</returns>
        internal virtual string GetVolumeArguments() => string.Empty;

        /// <summary>
        ///     Restarts the current playback so the new volume is applied to it
        /// </summary>
        /// <returns>A task that represents the asynchronous restart operation.</returns>
        internal async Task RestartCurrentPlayback()
        {
            if (!Playing)
            {
                return;
            }

            string fileName = File.Exists(_lastExtractedFile) ? _lastExtractedFile : _lastPlayedFile;
            if (string.IsNullOrEmpty(fileName))
            {
                return;
            }

            bool wasPaused = Paused;
            bool wasLooping = IsLooping;

            await Stop();

            if (wasLooping)
            {
                await PlayLoop(fileName, true);
            }
            else
            {
                await Play(fileName);
            }

            if (wasPaused)
            {
                await Pause();
            }
        }

        /// <summary>
        ///     Detaches the playback events before stopping a process
        /// </summary>
        /// <param name="process">The process</param>
        private void DetachPlaybackEvents(Process process)
        {
            process.EnableRaisingEvents = false;
            process.Exited -= HandlePlaybackFinished;
            process.ErrorDataReceived -= HandlePlaybackFinished;
            process.Disposed -= HandlePlaybackFinished;
        }

        /// <summary>
        ///     Extracts the wav from resources using the specified wav file name
        /// </summary>
        /// <param name="wavFileName">The wav file name</param>
        /// <exception cref="FileNotFoundException">Resource '{wavFileName}' not found in 'assets.pack'.</exception>
        /// <exception cref="FileNotFoundException">Resource file 'assets.pack' not found in embedded resources.</exception>
        /// <returns>A task containing the string</returns>
        private static string ExtractWavFromResourcesAsync(string wavFileName) => AssetRegistry.GetResourcePathByName(wavFileName);

        /// <summary>
        ///     Gets the audio duration using the specified file name
        /// </summary>
        /// <param name="fileName">The file name</param>
        /// <exception cref="FileNotFoundException">The file '{fileName}' does not exist.</exception>
        /// <returns>The double</returns>
        [ExcludeFromCodeCoverage]
        internal virtual double GetAudioDuration(string fileName)
        {
            if (!File.Exists(fileName))
            {
                throw new FileNotFoundException($"The file '{fileName}' does not exist.");
            }

            Process process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "/usr/bin/afinfo",
                    Arguments = fileName, // Without single quotes
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };
            process.Start();
            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            string line = output.Split('\n').FirstOrDefault(l => l.Contains("estimated duration"));
            if (line != null)
            {
                string[] parts = line.Split(':');
                if ((parts.Length > 1) && double.TryParse(parts[1].Replace(".", ",").Replace("sec", "").Trim(), out double seconds))
                {
                    return seconds;
                }
            }

            return 1.0;
        }

        /// <summary>
        ///     Gets the bash command using the specified file name
        /// </summary>
        /// <param name="fileName">The file name</param>
        /// <returns>The string</returns>
        internal abstract string GetBashCommand(string fileName);

        /// <summary>
        ///     Starts the bash process using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        /// <returns>The process</returns>
        protected Process StartBashProcess(string command)
        {
            string escapedArgs = command.Replace("\"", "\\\"");

            Process process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "/bin/bash",
                    Arguments = $"-c \"{escapedArgs}\"",
                    RedirectStandardOutput = true,
                    RedirectStandardInput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };
            process.Start();
            return process;
        }

        /// <summary>
        ///     Handles the playback finished using the specified sender
        /// </summary>
        /// <param name="sender">The sender</param>
        /// <param name="e">The event arguments.</param>
        internal void HandlePlaybackFinished(object sender, EventArgs e)
        {
            if (Playing)
            {
                Playing = false;
                PlaybackFinished?.Invoke(this, e);
            }
        }
    }
}