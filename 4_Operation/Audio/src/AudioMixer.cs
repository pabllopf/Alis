// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AudioMixer.cs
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
    ///     Logical audio categories. Each bus has an independent volume and mute switch;
    ///     the master bus scales every category.
    /// </summary>
    public enum AudioBus
    {
        /// <summary>Final output bus that scales every other category.</summary>
        Master = 0,

        /// <summary>Adaptive soundtrack and musical stingers.</summary>
        Music = 1,

        /// <summary>Looping environmental beds (wind, sea, river, crowd).</summary>
        Ambience = 2,

        /// <summary>Gameplay sound effects and interface clicks.</summary>
        Effects = 3,

        /// <summary>Unit acknowledgements and narrative voice cues.</summary>
        Voices = 4
    }

    /// <summary>
    ///     Reusable volume mixer with a master bus and per-category volume and mute controls.
    ///     Games persist the numeric values in their own profile and apply them here.
    /// </summary>
    public sealed class AudioMixer
    {
        /// <summary>Number of buses supported by the mixer.</summary>
        private const int BusCount = 5;

        /// <summary>Current category volumes on a 0..1 scale.</summary>
        private readonly float[] _volumes = { 1f, 0.8f, 0.8f, 0.8f, 0.8f };

        /// <summary>Current category mute flags.</summary>
        private readonly bool[] _muted = new bool[BusCount];

        /// <summary>
        ///     Raised after a bus volume or mute flag changes. The argument is the affected bus.
        /// </summary>
        public event EventHandler<AudioBus> Changed;

        /// <summary>Returns the configured volume of a bus on a 0..1 scale.</summary>
        /// <param name="bus">Bus to query.</param>
        /// <returns>Volume between 0 and 1.</returns>
        public float GetVolume(AudioBus bus)
        {
            return _volumes[ValidateBus(bus)];
        }

        /// <summary>Sets the volume of a bus, clamped to 0..1.</summary>
        /// <param name="bus">Bus to change.</param>
        /// <param name="volume">Requested volume.</param>
        public void SetVolume(AudioBus bus, float volume)
        {
            int index = ValidateBus(bus);
            float clamped = float.IsNaN(volume) ? 0f : Clamp01(volume);
            if (Math.Abs(_volumes[index] - clamped) < 0.0001f)
            {
                return;
            }

            _volumes[index] = clamped;
            Changed?.Invoke(this, bus);
        }

        /// <summary>Returns true when a bus (or the master bus) is muted.</summary>
        /// <param name="bus">Bus to query.</param>
        /// <returns>True when muted.</returns>
        public bool IsMuted(AudioBus bus)
        {
            return _muted[ValidateBus(bus)];
        }

        /// <summary>Mutes or unmutes a bus.</summary>
        /// <param name="bus">Bus to change.</param>
        /// <param name="muted">True to silence the bus.</param>
        public void SetMuted(AudioBus bus, bool muted)
        {
            int index = ValidateBus(bus);
            if (_muted[index] == muted)
            {
                return;
            }

            _muted[index] = muted;
            Changed?.Invoke(this, bus);
        }

        /// <summary>
        ///     Computes the final linear gain of a bus taking into account its own volume,
        ///     its mute flag, the master volume and the master mute flag.
        /// </summary>
        /// <param name="bus">Bus to evaluate.</param>
        /// <returns>Effective linear gain between 0 and 1.</returns>
        public float GetEffectiveVolume(AudioBus bus)
        {
            int index = ValidateBus(bus);
            if (_muted[(int) AudioBus.Master] || _muted[index])
            {
                return 0f;
            }

            float master = _volumes[(int) AudioBus.Master];
            return index == (int) AudioBus.Master ? master : master * _volumes[index];
        }

        /// <summary>Applies a complete set of volumes and mute flags in one call.</summary>
        /// <param name="master">Master volume.</param>
        /// <param name="music">Music volume.</param>
        /// <param name="ambience">Ambience volume.</param>
        /// <param name="effects">Effects volume.</param>
        /// <param name="voices">Voices volume.</param>
        /// <param name="masterMuted">Master mute flag.</param>
        /// <param name="musicMuted">Music mute flag.</param>
        /// <param name="ambienceMuted">Ambience mute flag.</param>
        /// <param name="effectsMuted">Effects mute flag.</param>
        /// <param name="voicesMuted">Voices mute flag.</param>
        public void Configure(float master, float music, float ambience, float effects, float voices,
            bool masterMuted, bool musicMuted, bool ambienceMuted, bool effectsMuted, bool voicesMuted)
        {
            SetVolume(AudioBus.Master, master);
            SetVolume(AudioBus.Music, music);
            SetVolume(AudioBus.Ambience, ambience);
            SetVolume(AudioBus.Effects, effects);
            SetVolume(AudioBus.Voices, voices);
            SetMuted(AudioBus.Master, masterMuted);
            SetMuted(AudioBus.Music, musicMuted);
            SetMuted(AudioBus.Ambience, ambienceMuted);
            SetMuted(AudioBus.Effects, effectsMuted);
            SetMuted(AudioBus.Voices, voicesMuted);
        }

        /// <summary>Resets every bus to defaults: master 1, categories 0.8 and unmuted.</summary>
        public void Reset()
        {
            Configure(1f, 0.8f, 0.8f, 0.8f, 0.8f, false, false, false, false, false);
        }

        /// <summary>Clamps a value to the 0..1 range.</summary>
        /// <param name="value">Value to clamp.</param>
        /// <returns>Clamped value.</returns>
        internal static float Clamp01(float value)
        {
            if (value < 0f)
            {
                return 0f;
            }

            return value > 1f ? 1f : value;
        }

        /// <summary>Validates an enum value and returns its array index.</summary>
        /// <param name="bus">Bus to validate.</param>
        /// <exception cref="ArgumentOutOfRangeException">Raised for unknown bus values.</exception>
        /// <returns>The zero-based bus index.</returns>
        private static int ValidateBus(AudioBus bus)
        {
            int index = (int) bus;
            if (index < 0 || index >= BusCount)
            {
                throw new ArgumentOutOfRangeException(nameof(bus), "Unknown audio bus.");
            }

            return index;
        }
    }
}
