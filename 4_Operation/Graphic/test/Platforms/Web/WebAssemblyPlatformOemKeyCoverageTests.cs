using System;
using Alis.Core.Graphic.Platforms.Web;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms.Web
{
    /// <summary>
    ///     Covers OEM punctuation key mappings of <see cref="WebAssemblyPlatform" />.
    /// </summary>
    public class WebAssemblyPlatformOemKeyCoverageTests
    {
        /// <summary>
        ///     Verifies every OEM key code maps to its console key and is queued on press.
        /// </summary>
        [Fact]
        public void ShouldMapAllOemKeyCodes()
        {
            int[] keyCodes =
            {
                61, 173, 186, 187, 188, 189, 190, 191, 192, 219, 220, 221, 222, 223, 226
            };
            ConsoleKey[] expectedKeys =
            {
                ConsoleKey.OemPlus, ConsoleKey.OemMinus, ConsoleKey.Oem1, ConsoleKey.OemPlus, ConsoleKey.OemComma,
                ConsoleKey.OemMinus, ConsoleKey.OemPeriod, ConsoleKey.Oem2, ConsoleKey.Oem3, ConsoleKey.Oem4,
                ConsoleKey.Oem5, ConsoleKey.Oem6, ConsoleKey.Oem7, ConsoleKey.Oem8, ConsoleKey.Oem102
            };

            for (int i = 0; i < keyCodes.Length; i++)
            {
                WebAssemblyPlatform platform = new WebAssemblyPlatform();
                platform.OnKeyDown(keyCodes[i], 0);

                Assert.True(platform.IsKeyDown(expectedKeys[i]));
                Assert.True(platform.TryGetLastKeyPressed(out ConsoleKey key));
                Assert.Equal(expectedKeys[i], key);
            }
        }
    }
}
