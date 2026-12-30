// --------------------------------------------------------------------------
//  File:TowerSettings.cs
//  Alis: Tower Defense - Last Bastion - configurable audio settings
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.TowerDefense
{
    /// <summary>Persistent-for-session audio settings with independent master, music and SFX volume.</summary>
    public sealed class TowerSettings
    {
        /// <summary>Gets master volume in [0, 1].</summary>
        public float MasterVolume { get; private set; } = 0.85f;

        /// <summary>Gets music volume in [0, 1].</summary>
        public float MusicVolume { get; private set; } = 0.65f;

        /// <summary>Gets SFX volume in [0, 1].</summary>
        public float SfxVolume { get; private set; } = 0.85f;

        /// <summary>Sets master volume clamped to [0, 1].</summary>
        /// <param name="value">Requested volume.</param>
        public void SetMasterVolume(float value)
        {
            MasterVolume = Clamp01(value);
        }

        /// <summary>Sets music volume clamped to [0, 1].</summary>
        /// <param name="value">Requested volume.</param>
        public void SetMusicVolume(float value)
        {
            MusicVolume = Clamp01(value);
        }

        /// <summary>Sets SFX volume clamped to [0, 1].</summary>
        /// <param name="value">Requested volume.</param>
        public void SetSfxVolume(float value)
        {
            SfxVolume = Clamp01(value);
        }

        /// <summary>Gets a volume by option row (0 master, 1 music, 2 sfx).</summary>
        /// <param name="row">Option row.</param>
        /// <returns>Volume in [0, 1].</returns>
        public float GetVolume(int row)
        {
            switch (row)
            {
                case 0:
                    return MasterVolume;
                case 1:
                    return MusicVolume;
                case 2:
                    return SfxVolume;
                default:
                    return 0f;
            }
        }

        /// <summary>Adjusts a volume row by a signed delta, clamped to [0, 1].</summary>
        /// <param name="row">Option row (0..2).</param>
        /// <param name="delta">Signed change.</param>
        public void AdjustVolume(int row, float delta)
        {
            float value = GetVolume(row) + delta;
            switch (row)
            {
                case 0:
                    SetMasterVolume(value);
                    break;
                case 1:
                    SetMusicVolume(value);
                    break;
                case 2:
                    SetSfxVolume(value);
                    break;
            }
        }

        /// <summary>
        /// Clamps the 01 using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        private static float Clamp01(float value)
        {
            if (float.IsNaN(value))
            {
                return 0f;
            }

            return Math.Max(0f, Math.Min(1f, value));
        }
    }
}
