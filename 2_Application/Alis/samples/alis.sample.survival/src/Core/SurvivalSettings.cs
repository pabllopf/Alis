// --------------------------------------------------------------------------
//  File:SurvivalSettings.cs
//  Alis: WILDERNESS - The Last Survivor - audio settings
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.Survival
{
    /// <summary>Session audio settings with independent master, music and SFX volumes.</summary>
    public sealed class SurvivalSettings
    {
        /// <summary>Gets master volume in [0, 1].</summary>
        public float MasterVolume { get; private set; } = 0.85f;

        /// <summary>Gets music volume in [0, 1].</summary>
        public float MusicVolume { get; private set; } = 0.65f;

        /// <summary>Gets SFX volume in [0, 1].</summary>
        public float SfxVolume { get; private set; } = 0.85f;

        /// <summary>Sets master volume clamped to [0, 1].</summary>
        /// <param name="value">Value.</param>
        public void SetMaster(float value)
        {
            MasterVolume = Clamp01(value);
        }

        /// <summary>Sets music volume clamped to [0, 1].</summary>
        /// <param name="value">Value.</param>
        public void SetMusic(float value)
        {
            MusicVolume = Clamp01(value);
        }

        /// <summary>Sets SFX volume clamped to [0, 1].</summary>
        /// <param name="value">Value.</param>
        public void SetSfx(float value)
        {
            SfxVolume = Clamp01(value);
        }

        /// <summary>Gets a volume by row (0 master, 1 music, 2 sfx).</summary>
        /// <param name="row">Row.</param>
        /// <returns>Volume.</returns>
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

        /// <summary>Adjusts a volume row by delta.</summary>
        /// <param name="row">Row 0..2.</param>
        /// <param name="delta">Signed delta.</param>
        public void Adjust(int row, float delta)
        {
            float value = GetVolume(row) + delta;
            switch (row)
            {
                case 0:
                    SetMaster(value);
                    break;
                case 1:
                    SetMusic(value);
                    break;
                case 2:
                    SetSfx(value);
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
