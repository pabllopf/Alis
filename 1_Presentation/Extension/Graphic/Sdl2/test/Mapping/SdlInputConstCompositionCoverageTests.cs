// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SdlInputConstCompositionCoverageTests.cs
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

using Alis.Extension.Graphic.Sdl2.Mapping;
using Xunit;

namespace Alis.Extension.Graphic.Sdl2.Test.Mapping
{
    /// <summary>
    ///     Verifies composition masks built from the <see cref="SdlInputConst" /> bit flags.
    /// </summary>
    public class SdlInputConstCompositionCoverageTests
    {
        /// <summary>
        ///     Verifies every haptic effect flag composes into a single bitmask without overlapping bits.
        /// </summary>
        [Fact]
        public void ShouldComposeAllHapticEffectFlagsIntoExpectedMask()
        {
            ushort composed = (ushort) (SdlInputConst.HapticConstant |
                                        SdlInputConst.HapticSine |
                                        SdlInputConst.HapticLeftRight |
                                        SdlInputConst.HapticTriangle |
                                        SdlInputConst.HapticSawToothUp |
                                        SdlInputConst.HapticSawToothDown |
                                        SdlInputConst.HapticSpring |
                                        SdlInputConst.HapticDamper |
                                        SdlInputConst.HapticInertia |
                                        SdlInputConst.HapticFriction |
                                        SdlInputConst.HapticCustom |
                                        SdlInputConst.HapticGain |
                                        SdlInputConst.HapticAutoCenter |
                                        SdlInputConst.HapticStatus |
                                        SdlInputConst.HapticPauseVar);

            Assert.Equal(unchecked((ushort) ~(1 << 6)), composed);
        }

        /// <summary>
        ///     Verifies diagonal hat constants combine their matching cardinal direction bits.
        /// </summary>
        [Fact]
        public void ShouldComposeDiagonalHatConstantsFromCardinalBits()
        {
            Assert.Equal(0x03, SdlInputConst.HatRightUp);
            Assert.Equal(0x06, SdlInputConst.HatRightDown);
            Assert.Equal(0x09, SdlInputConst.HatLeftUp);
            Assert.Equal(0x0C, SdlInputConst.HatLeftDown);
            Assert.Equal(0, SdlInputConst.HatCentered);
        }
    }
}
