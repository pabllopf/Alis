// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AudioClip.cs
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

namespace Alis.Core.Audio
{
    /// <summary>
    ///     Immutable description of one playable audio asset: its bus, looping mode, base gain,
    ///     minimum retrigger interval, concurrency limit and priority when the voice pool is full.
    /// </summary>
    public sealed class AudioClip
    {
        /// <summary>
        ///     Creates a clip description. The resource is a path relative to the asset archive
        ///     root (for example <c>Audio/Music/theme.wav</c>).
        /// </summary>
        /// <param name="id">Unique logical clip identifier.</param>
        /// <param name="resource">Resource file name or relative path.</param>
        /// <param name="bus">Mixer bus used for volume and mute.</param>
        /// <param name="loop">True for looping music or ambience beds.</param>
        /// <param name="baseVolume">Per-clip gain on a 0..1 scale.</param>
        /// <param name="cooldownSeconds">Minimum time between two one-shot triggers.</param>
        /// <param name="maxInstances">Maximum simultaneous voices of this clip.</param>
        /// <param name="priority">Higher values survive when the voice pool is saturated.</param>
        public AudioClip(string id, string resource, AudioBus bus = AudioBus.Effects, bool loop = false,
            float baseVolume = 1f, float cooldownSeconds = 0f, int maxInstances = 4, int priority = 0)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Clip id cannot be empty.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(resource))
            {
                throw new ArgumentException("Clip resource cannot be empty.", nameof(resource));
            }

            Id = id;
            Resource = resource;
            Bus = bus;
            Loop = loop;
            BaseVolume = AudioMixer.Clamp01(float.IsNaN(baseVolume) ? 0f : baseVolume);
            CooldownSeconds = float.IsNaN(cooldownSeconds) || cooldownSeconds < 0f ? 0f : cooldownSeconds;
            MaxInstances = maxInstances < 1 ? 1 : maxInstances;
            Priority = priority;
        }

        /// <summary>Unique logical clip identifier.</summary>
        public string Id { get; }

        /// <summary>Resource file name or relative path inside the asset archive.</summary>
        public string Resource { get; }

        /// <summary>Mixer bus used for volume and mute.</summary>
        public AudioBus Bus { get; }

        /// <summary>True when the clip is intended to loop.</summary>
        public bool Loop { get; }

        /// <summary>Per-clip gain on a 0..1 scale.</summary>
        public float BaseVolume { get; }

        /// <summary>Minimum delay in seconds between two one-shot triggers.</summary>
        public float CooldownSeconds { get; }

        /// <summary>Maximum simultaneous voices allowed for this clip.</summary>
        public int MaxInstances { get; }

        /// <summary>Higher values are kept when the voice pool is full.</summary>
        public int Priority { get; }
    }
}
