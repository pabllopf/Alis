// --------------------------------------------------------------------------
//  File: CitySettings.cs
//  Alis: METROPOLIS - CITY ARCHITECT - audio and presentation settings
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Session settings for master/music/SFX volumes.</summary>
    public sealed class CitySettings
    {
        /// <summary>
        /// Gets or sets the value of the master volume
        /// </summary>
        public float MasterVolume { get; private set; } = 0.85f;
        /// <summary>
        /// Gets or sets the value of the music volume
        /// </summary>
        public float MusicVolume { get; private set; } = 0.62f;
        /// <summary>
        /// Gets or sets the value of the sfx volume
        /// </summary>
        public float SfxVolume { get; private set; } = 0.85f;
        /// <summary>
        /// Gets the value of the option row count
        /// </summary>
        public static int OptionRowCount => 4;

        /// <summary>
        /// Sets the master using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetMaster(float value) => MasterVolume = Clamp01(value);
        /// <summary>
        /// Sets the music using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetMusic(float value) => MusicVolume = Clamp01(value);
        /// <summary>
        /// Sets the sfx using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        public void SetSfx(float value) => SfxVolume = Clamp01(value);

        /// <summary>
        /// Gets the volume using the specified row
        /// </summary>
        /// <param name="row">The row</param>
        /// <returns>The float</returns>
        public float GetVolume(int row)
        {
            switch (row)
            {
                case 0: return MasterVolume;
                case 1: return MusicVolume;
                case 2: return SfxVolume;
                default: return 0f;
            }
        }

        /// <summary>
        /// Adjusts the row
        /// </summary>
        /// <param name="row">The row</param>
        /// <param name="delta">The delta</param>
        public void Adjust(int row, float delta)
        {
            switch (row)
            {
                case 0: SetMaster(MasterVolume + delta); break;
                case 1: SetMusic(MusicVolume + delta); break;
                case 2: SetSfx(SfxVolume + delta); break;
            }
        }

        /// <summary>
        /// Clamps the 01 using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        private static float Clamp01(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return 0f;
            }

            return Math.Max(0f, Math.Min(1f, value));
        }
    }
}
