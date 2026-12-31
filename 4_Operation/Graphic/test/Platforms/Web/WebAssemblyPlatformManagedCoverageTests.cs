using System;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Graphic.Platforms.Web;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms.Web
{
    /// <summary>
    ///     Covers managed input transition queues, wheel consumption, modifiers, cursor toggle,
    ///     and connected-gamepad span copy behavior of <see cref="WebAssemblyPlatform" />.
    /// </summary>
    public class WebAssemblyPlatformManagedCoverageTests
    {
        /// <summary>
        ///     Verifies key press and release transitions dequeue in order and then report empty.
        /// </summary>
        [Fact]
        public void KeyTransitions_DequeuePressReleaseAndThenReportEmpty()
        {
            WebAssemblyPlatform platform = new WebAssemblyPlatform();
            platform.OnKeyDown(65, 0);
            Assert.True(platform.TryDequeueKeyTransition(out ConsoleKey downKey, out bool down));
            Assert.Equal(ConsoleKey.A, downKey);
            Assert.True(down);

            platform.OnKeyUp(65, 0);
            Assert.True(platform.TryDequeueKeyTransition(out ConsoleKey upKey, out bool up));
            Assert.Equal(ConsoleKey.A, upKey);
            Assert.False(up);
            Assert.False(platform.TryDequeueKeyTransition(out _, out _));
        }

        /// <summary>
        ///     Verifies mouse press and release transitions dequeue in order and empty reports defaults.
        /// </summary>
        [Fact]
        public void MouseTransitions_DequeuePressReleaseAndThenReportDefaults()
        {
            WebAssemblyPlatform platform = new WebAssemblyPlatform();
            platform.OnMouseDown(0, 1, 2, 3, 4);
            Assert.True(platform.TryDequeueMouseButtonTransition(out int downButton, out bool down));
            Assert.Equal(0, downButton);
            Assert.True(down);

            platform.OnMouseUp(0, 1, 2, 3, 4);
            Assert.True(platform.TryDequeueMouseButtonTransition(out int upButton, out bool up));
            Assert.Equal(0, upButton);
            Assert.False(up);
            Assert.False(platform.TryDequeueMouseButtonTransition(out int emptyButton, out bool emptyDown));
            Assert.Equal(-1, emptyButton);
            Assert.False(emptyDown);
        }

        /// <summary>
        ///     Verifies the key and mouse transition queues stay bounded when events are repeated.
        /// </summary>
        [Fact]
        public void InputTransitionQueues_StayBoundedWhenFull()
        {
            WebAssemblyPlatform platform = new WebAssemblyPlatform();
            for (int i = 0; i < 260; i++)
            {
                platform.OnKeyDown(65, 0);
                platform.OnKeyUp(65, 0);
                platform.OnMouseDown(0, 0, 0, 0, 0);
                platform.OnMouseUp(0, 0, 0, 0, 0);
            }

            int keyCount = 0;
            while (platform.TryDequeueKeyTransition(out _, out _))
            {
                keyCount++;
            }

            int mouseCount = 0;
            while (platform.TryDequeueMouseButtonTransition(out _, out _))
            {
                mouseCount++;
            }

            Assert.Equal(512, keyCount);
            Assert.Equal(512, mouseCount);
        }

        /// <summary>
        ///     Verifies connected gamepad span copying respects capacity and returns total count.
        /// </summary>
        [Fact]
        public void ConnectedGamepadIndicesSpan_CopiesUpToCapacityAndReturnsTotal()
        {
            WebAssemblyPlatform platform = new WebAssemblyPlatform();
            platform.OnGamepadConnect(1);
            platform.OnGamepadConnect(1);
            platform.OnGamepadConnect(2);
            platform.OnGamepadConnect(3);
            platform.OnGamepadDisconnect(99);
            platform.OnGamepadDisconnect(2);

            int[] small = new int[1];
            int smallTotal = platform.GetConnectedGamepadIndices(small.AsSpan());
            Assert.Equal(2, smallTotal);
            Assert.Equal(1, small[0]);

            int[] large = new int[5];
            int largeTotal = platform.GetConnectedGamepadIndices(large.AsSpan());
            Assert.Equal(2, largeTotal);
            Assert.Equal(1, large[0]);
            Assert.Equal(3, large[1]);

            Assert.True(platform.TryGetGamepadState(1, out GamepadState connected));
            Assert.True(connected.Connected);
            Assert.True(platform.TryGetGamepadState(2, out GamepadState disconnected));
            Assert.False(disconnected.Connected);
            Assert.False(platform.TryGetGamepadState(99, out _));
            int[] arrayIndices = platform.GetConnectedGamepadIndices();
            Assert.Equal(new[] { 1, 3 }, arrayIndices);
        }

        /// <summary>
        ///     Verifies wheel consumption resets the pending delta and safe desktop fallbacks.
        /// </summary>
        [Fact]
        public void ConsumeMouseWheelAndDesktopFallbacks_AreSafe()
        {
            WebAssemblyPlatform platform = new WebAssemblyPlatform();
            platform.OnMouseWheel(0, 4);
            Assert.Equal(4f, platform.ConsumeMouseWheel());
            Assert.Equal(0f, platform.ConsumeMouseWheel());
            Assert.Equal(KeyModifiers.None, platform.GetModifiers());

            Exception cursorException = Record.Exception(() => platform.SetCursorVisible(false));
            Assert.True(cursorException == null || cursorException is DllNotFoundException || cursorException is EntryPointNotFoundException);
        }
    }
}
