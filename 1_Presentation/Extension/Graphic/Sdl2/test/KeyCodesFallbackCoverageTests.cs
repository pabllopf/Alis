// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:KeyCodesFallbackCoverageTests.cs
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

namespace Alis.Extension.Graphic.Sdl2.Test
{
    /// <summary>
    ///     Verifies the KeyCodes mapping contract without requiring the native SDL_image library.
    /// </summary>
    public class KeyCodesFallbackCoverageTests
    {
        /// <summary>
        ///     Tests that the complete KeyCodes table matches the SDL key and scancode values.
        /// </summary>
        [Fact]
        public void AllKeyCodesMembers_HaveExpectedValues_WithoutNativeDependency()
        {
            new KeyCodesAllMembersTest().AllKeyCodesMembers_HaveExpectedValues();
        }

        /// <summary>
        ///     Tests that the masked scancode entries preserve their scancode bits.
        /// </summary>
        [Fact]
        public void MaskedScancodeKeys_KeepScancodeMask()
        {
            Assert.Equal(1 << 30, SdlInputConst.KScancodeMask);
            Assert.Equal((int) SdlScancode.SdlScancodeF1 | SdlInputConst.KScancodeMask, (int) KeyCodes.F1);
            Assert.Equal((int) SdlScancode.SdlScancodeRight | SdlInputConst.KScancodeMask, (int) KeyCodes.Right);
            Assert.Equal((int) SdlScancode.SdlScancodeLctrl | SdlInputConst.KScancodeMask, (int) KeyCodes.Lctrl);
            Assert.Equal((int) SdlScancode.SdlScancodeAudiofastforward | SdlInputConst.KScancodeMask, (int) KeyCodes.Audiofastforward);
        }
    }
}
