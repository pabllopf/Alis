// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AudioMixerBranchCoverageTests.cs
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
using Xunit;

namespace Alis.Core.Audio.Test
{
    /// <summary>
    ///     The audio mixer branch coverage tests class
    /// </summary>
    public class AudioMixerBranchCoverageTests
    {
        /// <summary>
        ///     Tests that NaN volume is coerced to zero and negative bus values are rejected.
        /// </summary>
        [Fact]
        public void SetVolume_WithNaN_CoercesToZeroAndRejectsNegativeBus()
        {
            AudioMixer mixer = new AudioMixer();

            mixer.SetVolume(AudioBus.Music, float.NaN);

            Assert.Equal(0f, mixer.GetVolume(AudioBus.Music));
            Assert.Throws<ArgumentOutOfRangeException>(() => mixer.GetVolume((AudioBus) (-1)));
        }
    }
}
