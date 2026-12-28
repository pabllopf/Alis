// --------------------------------------------------------------------------
//  File:RopeSettings.cs
//  Alis: ROPEBOUND - Physics Adventure - audio and presentation options
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Session settings with master/music/SFX volumes and screen shake toggle.</summary>
    public sealed class RopeSettings
    {
        /// <summary>Gets master volume in [0, 1].</summary>
        public float MasterVolume { get; private set; } = 0.85f;

        /// <summary>Gets music volume in [0, 1].</summary>
        public float MusicVolume { get; private set; } = 0.62f;

        /// <summary>Gets SFX volume in [0, 1].</summary>
        public float SfxVolume { get; private set; } = 0.85f;

        /// <summary>Gets or sets whether camera shake is enabled.</summary>
        public bool ScreenShake { get; set; } = true;

        /// <summary>Gets number of options rows (Master, Music, SFX, Screen Shake, Back).</summary>
        public static int OptionRowCount => 5;

        /// <summary>Sets master volume.</summary>
        public void SetMaster(float value)
        {
            MasterVolume = Clamp01(value);
        }

        /// <summary>Sets music volume.</summary>
        public void SetMusic(float value)
        {
            MusicVolume = Clamp01(value);
        }

        /// <summary>Sets SFX volume.</summary>
        public void SetSfx(float value)
        {
            SfxVolume = Clamp01(value);
        }

        /// <summary>Gets volume by row (0 master, 1 music, 2 sfx).</summary>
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

        /// <summary>Adjusts a volume row by delta or toggles screen shake on row 3.</summary>
        public void Adjust(int row, float delta)
        {
            switch (row)
            {
                case 0: SetMaster(MasterVolume + delta); break;
                case 1: SetMusic(MusicVolume + delta); break;
                case 2: SetSfx(SfxVolume + delta); break;
                case 3:
                    if (delta != 0f)
                    {
                        ScreenShake = !ScreenShake;
                    }

                    break;
            }
        }

        /// <summary>Clamps volume value safely.</summary>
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
