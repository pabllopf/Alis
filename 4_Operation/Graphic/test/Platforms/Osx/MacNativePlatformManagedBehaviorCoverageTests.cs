#if osxarm64 || osxarm || osxx64 || osx
using System;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Graphic.Platforms.Osx;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms.Osx
{
    /// <summary>
    ///     Covers managed modifier mapping, fullscreen guards, mouse coordinate clamping, mouse
    ///     transition defaults and key transition queue bounds of <see cref="MacNativePlatform" />.
    /// </summary>
    public class MacNativePlatformManagedBehaviorCoverageTests
    {
        /// <summary>
        ///     Verifies every modifier flag bit and combination maps to the expected key modifiers.
        /// </summary>
        [Fact]
        public void ModifiersFromFlags_MapsAllBitsAndIgnoresUnknownBits()
        {
            Assert.Equal(KeyModifiers.None, MacNativePlatform.ModifiersFromFlags(0UL));
            Assert.Equal(KeyModifiers.None, MacNativePlatform.ModifiersFromFlags(1UL << 10));

            Assert.Equal(KeyModifiers.Shift, MacNativePlatform.ModifiersFromFlags(1UL << 17));
            Assert.Equal(KeyModifiers.Control, MacNativePlatform.ModifiersFromFlags(1UL << 18));
            Assert.Equal(KeyModifiers.Alt, MacNativePlatform.ModifiersFromFlags(1UL << 19));
            Assert.Equal(KeyModifiers.Super, MacNativePlatform.ModifiersFromFlags(1UL << 20));

            ulong all = (1UL << 17) | (1UL << 18) | (1UL << 19) | (1UL << 20);
            KeyModifiers combined = MacNativePlatform.ModifiersFromFlags(all);
            Assert.True(combined.HasFlag(KeyModifiers.Shift));
            Assert.True(combined.HasFlag(KeyModifiers.Control));
            Assert.True(combined.HasFlag(KeyModifiers.Alt));
            Assert.True(combined.HasFlag(KeyModifiers.Super));
        }

        /// <summary>
        ///     Verifies initial modifier and fullscreen state and uninitialized fullscreen request guards.
        /// </summary>
        [Fact]
        public void InitialStateAndFullscreenGuards_AreSafeWithoutWindow()
        {
            MacNativePlatform platform = new MacNativePlatform();

            Assert.Equal(KeyModifiers.None, platform.GetModifiers());
            Assert.False(platform.IsFullscreen);
            Assert.Null(Record.Exception(() => platform.SetFullscreen(true)));
            Assert.Null(Record.Exception(() => platform.SetFullscreen(false)));
            Assert.False(platform.IsFullscreen);
        }

        /// <summary>
        ///     Verifies mouse state defaults, span copy sizing, coordinate clamping and empty
        ///     mouse transition dequeue behavior.
        /// </summary>
        [Fact]
        public void MouseStateClampingAndEmptyMouseTransitions_AreHandled()
        {
            MacNativePlatform platform = new MacNativePlatform();
            platform.mouseX = -20;
            platform.mouseY = 2000;

            platform.GetMouseState(out int x, out int y, out bool[] buttons);
            Assert.Equal(0, x);
            Assert.Equal(0, y);
            Assert.Equal(5, buttons.Length);

            platform.mouseButtons[0] = true;
            platform.mouseButtons[4] = true;
            bool[] small = new bool[2];
            platform.GetMouseState(out _, out _, small.AsSpan());
            Assert.True(small[0]);
            Assert.False(small[1]);

            bool[] large = new bool[10];
            platform.GetMouseState(out _, out _, large.AsSpan());
            Assert.True(large[0]);
            Assert.True(large[4]);
            Assert.False(large[5]);

            Assert.False(platform.TryDequeueMouseButtonTransition(out int button, out bool down));
            Assert.Equal(-1, button);
            Assert.False(down);
        }

        /// <summary>
        ///     Verifies mouse coordinate clamping against the real bootstrapped window bounds.
        /// </summary>
        [Fact]
        public void MouseStateClamping_WithBootstrappedWindow_ClampsToBounds()
        {
            if (!MacNativePlatformBootstrap.Ready)
            {
                return;
            }

            MacNativePlatform platform = MacNativePlatformBootstrap.Platform;
            int previousX = platform.mouseX;
            int previousY = platform.mouseY;
            try
            {
                int width = platform.GetWindowWidth();
                int height = platform.GetWindowHeight();
                platform.mouseX = width + 500;
                platform.mouseY = -500;

                platform.GetMouseState(out int x, out int y, out _);
                Assert.Equal(width, x);
                Assert.Equal(height, y);
            }
            finally
            {
                platform.mouseX = previousX;
                platform.mouseY = previousY;
            }
        }

        /// <summary>
        ///     Verifies the key transition queue stays bounded and evicts older entries.
        /// </summary>
        [Fact]
        public void KeyTransitionQueue_WhenFull_EvictsOldestTransitions()
        {
            MacNativePlatform platform = new MacNativePlatform();
            for (int i = 0; i < 260; i++)
            {
                platform.MapCharacterKey('A', true);
                platform.MapCharacterKey('A', false);
            }

            int count = 0;
            while (platform.TryDequeueKeyTransition(out ConsoleKey key, out bool down))
            {
                Assert.Equal(ConsoleKey.A, key);
                count++;
            }

            Assert.Equal(512, count);
        }

        /// <summary>
        ///     Verifies cursor visibility toggles and cleanup are safe when native CoreGraphics
        ///     is available or absent.
        /// </summary>
        [Fact]
        public void SetCursorVisible_TogglesAndCleanupRestoresPointer()
        {
            MacNativePlatform platform = new MacNativePlatform();
            try
            {
                Assert.Null(Record.Exception(() => platform.SetCursorVisible(false)));
                Assert.Null(Record.Exception(() => platform.SetCursorVisible(false)));
                Assert.Null(Record.Exception(() => platform.SetCursorVisible(true)));
                Assert.Null(Record.Exception(() => platform.SetCursorVisible(true)));
                Assert.Null(Record.Exception(() => platform.Cleanup()));
            }
            finally
            {
                Assert.Null(Record.Exception(() => platform.SetCursorVisible(true)));
            }
        }
    }
}
#endif
