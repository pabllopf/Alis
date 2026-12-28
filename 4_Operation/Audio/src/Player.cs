// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:Player.cs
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
using System.Threading.Tasks;
using Alis.Core.Audio.Interfaces;
using Alis.Core.Audio.Players;

namespace Alis.Core.Audio
{
    /// <summary>
    ///     The player class
    /// </summary>
    /// <seealso cref="IPlayer" />
    public class Player : IPlayer
    {
        /// <summary>
        ///     The internal player
        /// </summary>
        internal readonly IPlayer _internalPlayer;

        /// <summary>
        ///     Initializes a new instance of the <see cref="Player" /> class
        /// </summary>
        /// <exception cref="Exception">No implementation exist for the current OS</exception>
        public Player()
        {
            _internalPlayer = CheckOs();
            _internalPlayer.PlaybackFinished += OnPlaybackFinished;
        }

        /// <summary>
        ///     Internally, sets Playing flag to false. Additional handlers can be attached to it to handle any custom logic.
        /// </summary>
        public event EventHandler PlaybackFinished;

        /// <summary>
        ///     Indicates that the audio is currently playing.
        /// </summary>
        public bool Playing => _internalPlayer.Playing;

        /// <summary>
        ///     Indicates that the audio playback is currently paused.
        /// </summary>
        public bool Paused => _internalPlayer.Paused;

        /// <summary>
        ///     Will stop any current playback and will start playing the specified audio file. The fileName parameter can be an
        ///     absolute path or a path relative to the directory where the library is located. Sets Playing flag to true. Sets
        ///     Paused flag to false.
        /// </summary>
        /// <param name="fileName">The path to the audio file to play.</param>
        /// <returns>A task that represents the asynchronous playback operation.</returns>
        public async Task Play(string fileName)
        {
            await _internalPlayer.Play(fileName);
        }

        /// <summary>
        ///     Plays the loop using the specified file name
        /// </summary>
        /// <param name="fileName">The file name</param>
        /// <param name="loop">The loop</param>
        public async Task PlayLoop(string fileName, bool loop)
        {
            await _internalPlayer.PlayLoop(fileName, loop);
        }

        /// <summary>
        ///     Pauses any playback. Sets Paused flag to true. Doesn't modify Playing flag.
        /// </summary>
        /// <returns>A task that represents the asynchronous pause operation.</returns>
        public async Task Pause()
        {
            await _internalPlayer.Pause();
        }

        /// <summary>
        ///     Resumes any paused playback. Sets Paused flag to false. Doesn't modify Playing flag.
        /// </summary>
        /// <returns>A task that represents the asynchronous resume operation.</returns>
        public async Task Resume()
        {
            await _internalPlayer.Resume();
        }

        /// <summary>
        ///     Stops any current playback and clears the buffer. Sets Playing and Paused flags to false.
        /// </summary>
        /// <returns>A task that represents the asynchronous stop operation.</returns>
        public async Task Stop()
        {
            await _internalPlayer.Stop();
        }

        /// <summary>
        ///     Sets the playing volume as percent
        /// </summary>
        /// <returns>A task that represents the asynchronous volume-setting operation.</returns>
        public async Task SetVolume(byte percent)
        {
            await _internalPlayer.SetVolume(percent);
        }

        /// <summary>
        ///     Checks the os
        /// </summary>
        /// <exception cref="PlatformNotSupportedException">No implementation exist for the current OS</exception>
        /// <returns>The player instance for the current operating system.</returns>
        internal static IPlayer CheckOs()
        {
#if osxarm64 || osxarm || osxx64 || osx || osxarm || osxx64 || osx
            return new MacPlayer();
#elif winx64 || winx86 || winarm64 || winarm || win
            return new WindowsPlayer();
#elif linuxx64 || linuxx86 || linuxarm64 || linuxarm || linux
            return new LinuxPlayer();
#elif browserwasm || webassembly || browser
            return new BrowserPlayer();
#elif ANDROID
            return new AndroidPlayer();
#elif IOS
            return new IosPlayer();
#else
            return null;
#endif
        }

        /// <summary>
        ///     Ons the playback finished using the specified sender
        /// </summary>
        /// <param name="sender">The sender</param>
        /// <param name="e">The event arguments associated with the playback finished event.</param>
        internal void OnPlaybackFinished(object sender, EventArgs e)
        {
            PlaybackFinished?.Invoke(this, e);
        }
    }
}