using Alis.Extension.Graphic.Sdl2.Mapping;
using Xunit;

namespace Alis.Extension.Graphic.Sdl2.Test
{
    /// <summary>
    ///     Verifies printable ASCII mappings and scancode mask behavior of <see cref="KeyCodes" />.
    /// </summary>
    public class KeyCodesMappingCoverageTests
    {
        /// <summary>Verifies punctuation and digit key codes use their ASCII values.</summary>
        [Theory]
        [InlineData(KeyCodes.Space, 32)]
        [InlineData(KeyCodes.Exclaim, 33)]
        [InlineData(KeyCodes.Quote, 39)]
        [InlineData(KeyCodes.Leftparen, 40)]
        [InlineData(KeyCodes.RightParen, 41)]
        [InlineData(KeyCodes.Asterisk, 42)]
        [InlineData(KeyCodes.Plus, 43)]
        [InlineData(KeyCodes.Comma, 44)]
        [InlineData(KeyCodes.Minus, 45)]
        [InlineData(KeyCodes.Period, 46)]
        [InlineData(KeyCodes.Slash, 47)]
        [InlineData(KeyCodes.Colon, 58)]
        [InlineData(KeyCodes.Semicolon, 59)]
        [InlineData(KeyCodes.Less, 60)]
        [InlineData(KeyCodes.Equals, 61)]
        [InlineData(KeyCodes.Greater, 62)]
        [InlineData(KeyCodes.Question, 63)]
        [InlineData(KeyCodes.At, 64)]
        [InlineData(KeyCodes.Leftbracket, 91)]
        [InlineData(KeyCodes.Backslash, 92)]
        [InlineData(KeyCodes.Rightbracket, 93)]
        [InlineData(KeyCodes.Caret, 94)]
        [InlineData(KeyCodes.Underscore, 95)]
        [InlineData(KeyCodes.Backquote, 96)]
        [InlineData(KeyCodes.Num0, 48)]
        [InlineData(KeyCodes.Num9, 57)]
        [InlineData(KeyCodes.A, 97)]
        [InlineData(KeyCodes.Z, 122)]
        public void PrintableKeyCodes_MatchAsciiValues(KeyCodes keyCode, int expectedAscii)
        {
            Assert.Equal(expectedAscii, (int) keyCode);
        }

        /// <summary>Verifies masked navigation, function and multimedia keys retain the scancode mask bit.</summary>
        [Theory]
        [InlineData(KeyCodes.Capslock)]
        [InlineData(KeyCodes.F1)]
        [InlineData(KeyCodes.F12)]
        [InlineData(KeyCodes.F24)]
        [InlineData(KeyCodes.Printscreen)]
        [InlineData(KeyCodes.Scrolllock)]
        [InlineData(KeyCodes.Pause)]
        [InlineData(KeyCodes.Insert)]
        [InlineData(KeyCodes.Home)]
        [InlineData(KeyCodes.Pageup)]
        [InlineData(KeyCodes.End)]
        [InlineData(KeyCodes.Pagedown)]
        [InlineData(KeyCodes.Right)]
        [InlineData(KeyCodes.Left)]
        [InlineData(KeyCodes.Down)]
        [InlineData(KeyCodes.Up)]
        [InlineData(KeyCodes.KpEnter)]
        [InlineData(KeyCodes.Lctrl)]
        [InlineData(KeyCodes.Rctrl)]
        [InlineData(KeyCodes.Lshift)]
        [InlineData(KeyCodes.Rshift)]
        [InlineData(KeyCodes.Lalt)]
        [InlineData(KeyCodes.Ralt)]
        [InlineData(KeyCodes.Audiofastforward)]
        [InlineData(KeyCodes.Eject)]
        [InlineData(KeyCodes.Sleep)]
        public void ScancodeKeys_IncludeScancodeMask(KeyCodes keyCode)
        {
            Assert.Equal(SdlInputConst.KScancodeMask, (int) keyCode & SdlInputConst.KScancodeMask);
            Assert.NotEqual(SdlInputConst.KScancodeMask, (int) keyCode);
        }

        /// <summary>Verifies stable SDL compatibility values for control keys and keypad keys.</summary>
        [Fact]
        public void ControlAndKeypadKeys_HaveStableValues()
        {
            Assert.Equal(0, (int) KeyCodes.Unknown);
            Assert.Equal(8, (int) KeyCodes.Backspace);
            Assert.Equal(9, (int) KeyCodes.Tab);
            Assert.Equal(13, (int) KeyCodes.Return);
            Assert.Equal(27, (int) KeyCodes.Escape);
            Assert.Equal(127, (int) KeyCodes.Delete);
            Assert.Equal((int) SdlScancode.SdlScancodeKp0 | SdlInputConst.KScancodeMask, (int) KeyCodes.Kp0);
            Assert.Equal((int) SdlScancode.SdlScancodeKpEquals | SdlInputConst.KScancodeMask, (int) KeyCodes.KpEquals);
        }
    }
}
