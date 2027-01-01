using Alis.Extension.Graphic.Sdl2.Mapping;
using Xunit;

namespace Alis.Extension.Graphic.Sdl2.Test.Mapping
{
    /// <summary>
    ///     Verifies boundary and system-key contracts of the <see cref="KeyCodes" /> mapping.
    /// </summary>
    public class KeyCodesBoundaryCoverageTests
    {
        /// <summary>
        ///     Verifies letter and digit key codes preserve their ASCII spacing.
        /// </summary>
        [Fact]
        public void ShouldKeepAsciiRangesContiguous()
        {
            Assert.Equal('a', (int) KeyCodes.A);
            Assert.Equal('z', (int) KeyCodes.Z);
            Assert.Equal(25, (int) KeyCodes.Z - (int) KeyCodes.A);
            Assert.Equal('0', (int) KeyCodes.Num0);
            Assert.Equal('9', (int) KeyCodes.Num9);
            Assert.Equal(9, (int) KeyCodes.Num9 - (int) KeyCodes.Num0);
        }

        /// <summary>
        ///     Verifies ASCII and control key codes never include the scancode mask.
        /// </summary>
        /// <param name="keyCode">The unmasked key code.</param>
        [Theory]
        [InlineData(KeyCodes.Unknown)]
        [InlineData(KeyCodes.Backspace)]
        [InlineData(KeyCodes.Tab)]
        [InlineData(KeyCodes.Return)]
        [InlineData(KeyCodes.Escape)]
        [InlineData(KeyCodes.Space)]
        [InlineData(KeyCodes.Delete)]
        [InlineData(KeyCodes.A)]
        [InlineData(KeyCodes.Num0)]
        public void ShouldNotSetScancodeMaskForControlAndAsciiKeys(KeyCodes keyCode)
        {
            Assert.Equal(0, (int) keyCode & SdlInputConst.KScancodeMask);
        }

        /// <summary>
        ///     Verifies system and multimedia scancodes map to their masked key codes.
        /// </summary>
        /// <param name="scancode">The source scancode.</param>
        /// <param name="expected">The expected key code.</param>
        [Theory]
        [InlineData(SdlScancode.SdlScancodeMail, KeyCodes.Mail)]
        [InlineData(SdlScancode.SdlScancodeCalculator, KeyCodes.Calculator)]
        [InlineData(SdlScancode.SdlScancodeComputer, KeyCodes.Computer)]
        [InlineData(SdlScancode.SdlScancodeAcSearch, KeyCodes.AcSearch)]
        [InlineData(SdlScancode.SdlScancodeAcHome, KeyCodes.AcHome)]
        [InlineData(SdlScancode.SdlScancodeAcBack, KeyCodes.AcBack)]
        [InlineData(SdlScancode.SdlScancodeAcForward, KeyCodes.AcForward)]
        [InlineData(SdlScancode.SdlScancodeAcStop, KeyCodes.AcStop)]
        [InlineData(SdlScancode.SdlScancodeAcRefresh, KeyCodes.AcRefresh)]
        [InlineData(SdlScancode.SdlScancodeAcBookmarks, KeyCodes.AcBookmarks)]
        [InlineData(SdlScancode.SdlScancodeBrightnessdown, KeyCodes.Brightnessdown)]
        [InlineData(SdlScancode.SdlScancodeBrightnessup, KeyCodes.Brightnessup)]
        [InlineData(SdlScancode.SdlScancodeDisplayswitch, KeyCodes.Displayswitch)]
        [InlineData(SdlScancode.SdlScancodeKbdillumtoggle, KeyCodes.Kbdillumtoggle)]
        [InlineData(SdlScancode.SdlScancodeKbdillumdown, KeyCodes.Kbdillumdown)]
        [InlineData(SdlScancode.SdlScancodeKbdillumup, KeyCodes.Kbdillumup)]
        [InlineData(SdlScancode.SdlScancodeApp2, KeyCodes.App2)]
        [InlineData(SdlScancode.SdlScancodeAudiorewind, KeyCodes.Audiorewind)]
        public void ShouldMapSystemScancodeToMaskedKeyCode(SdlScancode scancode, KeyCodes expected)
        {
            KeyCodes mapped = Sdl.ScanCodeToKeyCode(scancode);

            Assert.Equal(expected, mapped);
            Assert.Equal(SdlInputConst.KScancodeMask, (int) mapped & SdlInputConst.KScancodeMask);
            Assert.Equal((int) scancode, (int) mapped & ~SdlInputConst.KScancodeMask);
        }
    }
}
