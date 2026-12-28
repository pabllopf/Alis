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
        public float MasterVolume { get; private set; } = 0.85f;
        public float MusicVolume { get; private set; } = 0.62f;
        public float SfxVolume { get; private set; } = 0.85f;
        public static int OptionRowCount => 4;

        public void SetMaster(float value) => MasterVolume = Clamp01(value);
        public void SetMusic(float value) => MusicVolume = Clamp01(value);
        public void SetSfx(float value) => SfxVolume = Clamp01(value);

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

        public void Adjust(int row, float delta)
        {
            switch (row)
            {
                case 0: SetMaster(MasterVolume + delta); break;
                case 1: SetMusic(MusicVolume + delta); break;
                case 2: SetSfx(SfxVolume + delta); break;
            }
        }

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
