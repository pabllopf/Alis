// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AudioClipCoverageTests.cs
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

using Xunit;

namespace Alis.Core.Audio.Test
{
    /// <summary>
    ///     The audio clip coverage tests class
    /// </summary>
    public class AudioClipCoverageTests
    {
        /// <summary>
        ///     Tests that NaN base volume is normalized to zero
        /// </summary>
        [Fact]
        public void Constructor_WithNaNBaseVolume_SetsBaseVolumeToZero()
        {
            AudioClip clip = new AudioClip("id", "a.wav", baseVolume: float.NaN);

            Assert.Equal(0f, clip.BaseVolume);
        }

        /// <summary>
        ///     Tests that NaN cooldown seconds is normalized to zero
        /// </summary>
        [Fact]
        public void Constructor_WithNaNCooldown_SetsCooldownToZero()
        {
            AudioClip clip = new AudioClip("id", "a.wav", cooldownSeconds: float.NaN);

            Assert.Equal(0f, clip.CooldownSeconds);
        }
    }
}
