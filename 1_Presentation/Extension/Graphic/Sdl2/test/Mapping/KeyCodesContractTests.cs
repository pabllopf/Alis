// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:KeyCodesContractTests.cs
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
    ///     Verifies the integration contract between <see cref="KeyCodes" /> and
    ///     <see cref="Sdl.ScanCodeToKeyCode" />.
    /// </summary>
    public class KeyCodesContractTests
    {
        /// <summary>
        ///     Verifies an uninitialized <see cref="KeyCodes" /> value is the unknown key code.
        /// </summary>
        [Fact]
        public void Default_WhenUninitialized_IsUnknown()
        {
            KeyCodes value = default;

            Assert.Equal(KeyCodes.Unknown, value);
            Assert.Equal(0, (int)value);
        }

        /// <summary>
        ///     Verifies function scancodes map to the matching masked key codes.
        /// </summary>
        [Fact]
        public void ScanCodeToKeyCode_WhenScancodeIsFunctionKey_ReturnsMatchingKeyCode()
        {
            Assert.Equal(KeyCodes.F1, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeF1));
            Assert.Equal(KeyCodes.F12, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeF12));
            Assert.Equal(KeyCodes.F13, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeF13));
            Assert.Equal(KeyCodes.F24, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeF24));
        }

        /// <summary>
        ///     Verifies navigation scancodes map to the matching masked key codes.
        /// </summary>
        [Fact]
        public void ScanCodeToKeyCode_WhenScancodeIsNavigationKey_ReturnsMatchingKeyCode()
        {
            Assert.Equal(KeyCodes.Right, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeRight));
            Assert.Equal(KeyCodes.Left, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeLeft));
            Assert.Equal(KeyCodes.Down, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeDown));
            Assert.Equal(KeyCodes.Up, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeUp));
            Assert.Equal(KeyCodes.Home, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeHome));
            Assert.Equal(KeyCodes.End, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeEnd));
            Assert.Equal(KeyCodes.Pageup, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodePageup));
            Assert.Equal(KeyCodes.Pagedown, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodePagedown));
        }

        /// <summary>
        ///     Verifies modifier scancodes map to the matching masked key codes.
        /// </summary>
        [Fact]
        public void ScanCodeToKeyCode_WhenScancodeIsModifierKey_ReturnsMatchingKeyCode()
        {
            Assert.Equal(KeyCodes.Lctrl, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeLctrl));
            Assert.Equal(KeyCodes.Rctrl, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeRctrl));
            Assert.Equal(KeyCodes.Lshift, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeLshift));
            Assert.Equal(KeyCodes.Rshift, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeRshift));
            Assert.Equal(KeyCodes.Lalt, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeLalt));
            Assert.Equal(KeyCodes.Ralt, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeRalt));
            Assert.Equal(KeyCodes.Lgui, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeLgui));
            Assert.Equal(KeyCodes.Rgui, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeRgui));
        }

        /// <summary>
        ///     Verifies keypad scancodes map to the matching masked key codes.
        /// </summary>
        [Fact]
        public void ScanCodeToKeyCode_WhenScancodeIsKeypadKey_ReturnsMatchingKeyCode()
        {
            Assert.Equal(KeyCodes.Kp0, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeKp0));
            Assert.Equal(KeyCodes.KpEnter, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeKpEnter));
            Assert.Equal(KeyCodes.KpPlus, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeKpPlus));
            Assert.Equal(KeyCodes.KpExclam, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeKpExclam));
        }

        /// <summary>
        ///     Verifies multimedia and system scancodes map to the matching masked key codes.
        /// </summary>
        [Fact]
        public void ScanCodeToKeyCode_WhenScancodeIsMediaOrSystemKey_ReturnsMatchingKeyCode()
        {
            Assert.Equal(KeyCodes.Audionext, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeAudionext));
            Assert.Equal(KeyCodes.Mediaselect, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeMediaselect));
            Assert.Equal(KeyCodes.Www, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeWww));
            Assert.Equal(KeyCodes.Eject, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeEject));
            Assert.Equal(KeyCodes.Sleep, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeSleep));
            Assert.Equal(KeyCodes.App1, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeApp1));
            Assert.Equal(KeyCodes.Audiofastforward, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeAudiofastforward));
        }
    }
}
