// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AudioLibrary.cs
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

namespace Alis.Core.Audio
{
    /// <summary>
    ///     Case-insensitive catalog of <see cref="AudioClip" /> definitions. Games register their
    ///     clips once and hand the library to an <see cref="AudioEngine" />.
    /// </summary>
    public sealed class AudioLibrary
    {
        /// <summary>Registered clips keyed by id.</summary>
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Number of registered clips.</summary>
        public int Count => _clips.Count;

        /// <summary>All registered clips.</summary>
        public IEnumerable<AudioClip> Clips => _clips.Values;

        /// <summary>Registers a clip, rejecting duplicate identifiers.</summary>
        /// <param name="clip">Clip definition.</param>
        /// <exception cref="ArgumentNullException">Raised when clip is null.</exception>
        /// <exception cref="InvalidOperationException">Raised when the id already exists.</exception>
        public void Register(AudioClip clip)
        {
            if (clip == null)
            {
                throw new ArgumentNullException(nameof(clip));
            }

            if (_clips.ContainsKey(clip.Id))
            {
                throw new InvalidOperationException("Audio clip '" + clip.Id + "' is already registered.");
            }

            _clips[clip.Id] = clip;
        }

        /// <summary>Registers a clip from inline values.</summary>
        /// <param name="id">Unique clip identifier.</param>
        /// <param name="resource">Resource path inside the asset archive.</param>
        /// <param name="bus">Mixer bus.</param>
        /// <param name="loop">True for loop clips.</param>
        /// <param name="baseVolume">Per-clip gain.</param>
        /// <param name="cooldownSeconds">Retrigger delay for one-shots.</param>
        /// <param name="maxInstances">Concurrent limit.</param>
        /// <param name="priority">Steal priority.</param>
        public void Register(string id, string resource, AudioBus bus = AudioBus.Effects, bool loop = false,
            float baseVolume = 1f, float cooldownSeconds = 0f, int maxInstances = 4, int priority = 0)
        {
            Register(new AudioClip(id, resource, bus, loop, baseVolume, cooldownSeconds, maxInstances, priority));
        }

        /// <summary>Removes a clip by id.</summary>
        /// <param name="id">Clip identifier.</param>
        /// <returns>True when a clip was removed.</returns>
        public bool Remove(string id)
        {
            return !string.IsNullOrWhiteSpace(id) && _clips.Remove(id);
        }

        /// <summary>Looks up a clip by id.</summary>
        /// <param name="id">Clip identifier.</param>
        /// <param name="clip">Resolved clip when found.</param>
        /// <returns>True when found.</returns>
        public bool TryGet(string id, out AudioClip clip)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                clip = null;
                return false;
            }

            return _clips.TryGetValue(id, out clip);
        }
    }
}
