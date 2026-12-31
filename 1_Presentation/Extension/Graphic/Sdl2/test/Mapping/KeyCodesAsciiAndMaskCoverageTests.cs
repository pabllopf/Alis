using Alis.Extension.Graphic.Sdl2.Mapping;
using Xunit;

namespace Alis.Extension.Graphic.Sdl2.Test.Mapping
{
    /// <summary>
    ///     Covers the printable ASCII key-code mappings and scancode-mask round trips of
    ///     <see cref="KeyCodes" />.
    /// </summary>
    public class KeyCodesAsciiAndMaskCoverageTests
    {
        /// <summary>
        ///     Verifies control and editing key codes match the SDL ASCII-compatible values.
        /// </summary>
        [Fact]
        public void ControlKeys_HaveExpectedSdlValues()
        {
            Assert.Equal(0, (int) KeyCodes.Unknown);
            Assert.Equal(8, (int) KeyCodes.Backspace);
            Assert.Equal(9, (int) KeyCodes.Tab);
            Assert.Equal(13, (int) KeyCodes.Return);
            Assert.Equal(27, (int) KeyCodes.Escape);
            Assert.Equal(32, (int) KeyCodes.Space);
            Assert.Equal(33, (int) KeyCodes.Exclaim);
            Assert.Equal(127, (int) KeyCodes.Delete);
        }

        /// <summary>
        ///     Verifies punctuation key codes map to their ASCII character values.
        /// </summary>
        [Fact]
        public void PunctuationKeys_MapToAsciiCharacters()
        {
            Assert.Equal('"', (int) KeyCodes.Quotedbl);
            Assert.Equal('#', (int) KeyCodes.Hash);
            Assert.Equal('%', (int) KeyCodes.Percent);
            Assert.Equal('$', (int) KeyCodes.Dollar);
            Assert.Equal('&', (int) KeyCodes.Ampersand);
            Assert.Equal('\'', (int) KeyCodes.Quote);
            Assert.Equal('(', (int) KeyCodes.Leftparen);
            Assert.Equal(')', (int) KeyCodes.RightParen);
            Assert.Equal('*', (int) KeyCodes.Asterisk);
            Assert.Equal('+', (int) KeyCodes.Plus);
            Assert.Equal(',', (int) KeyCodes.Comma);
            Assert.Equal('-', (int) KeyCodes.Minus);
            Assert.Equal('.', (int) KeyCodes.Period);
            Assert.Equal('/', (int) KeyCodes.Slash);
            Assert.Equal(':', (int) KeyCodes.Colon);
            Assert.Equal(';', (int) KeyCodes.Semicolon);
            Assert.Equal('<', (int) KeyCodes.Less);
            Assert.Equal('=', (int) KeyCodes.Equals);
            Assert.Equal('>', (int) KeyCodes.Greater);
            Assert.Equal('?', (int) KeyCodes.Question);
            Assert.Equal('@', (int) KeyCodes.At);
            Assert.Equal('[', (int) KeyCodes.Leftbracket);
            Assert.Equal('\\', (int) KeyCodes.Backslash);
            Assert.Equal(']', (int) KeyCodes.Rightbracket);
            Assert.Equal('^', (int) KeyCodes.Caret);
            Assert.Equal('_', (int) KeyCodes.Underscore);
            Assert.Equal('`', (int) KeyCodes.Backquote);
        }

        /// <summary>
        ///     Verifies masked function, navigation, modifier and keypad entries preserve their
        ///     scancode bits when converted through the SDL mapping helper.
        /// </summary>
        [Fact]
        public void ScanCodeToKeyCode_PreservesScancodeMaskForAllKeyFamilies()
        {
            Assert.Equal(KeyCodes.F1, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeF1));
            Assert.Equal(KeyCodes.F24, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeF24));
            Assert.Equal(KeyCodes.Up, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeUp));
            Assert.Equal(KeyCodes.Down, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeDown));
            Assert.Equal(KeyCodes.Lctrl, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeLctrl));
            Assert.Equal(KeyCodes.Rshift, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeRshift));
            Assert.Equal(KeyCodes.KpEnter, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeKpEnter));
            Assert.Equal(KeyCodes.Audionext, Sdl.ScanCodeToKeyCode(SdlScancode.SdlScancodeAudionext));
            Assert.Equal(SdlInputConst.KScancodeMask, (int) KeyCodes.F1 & SdlInputConst.KScancodeMask);
            Assert.Equal((int) SdlScancode.SdlScancodeF1, (int) KeyCodes.F1 & ~SdlInputConst.KScancodeMask);
        }
    }
}
