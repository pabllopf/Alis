using System;
using System.Collections.Generic;
using Alis.Core.Graphic.Platforms.Mobile;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms.Mobile
{
    /// <summary>
    ///     Covers concurrent pointer and virtual-button touch assignments in <see cref="MobileNativePlatformBase" />.
    /// </summary>
    public class MobileNativePlatformMultiTouchCoverageTests
    {
        private sealed class TestPlatform : MobileNativePlatformBase
        {
            public override IntPtr GetProcAddress(string procName) => IntPtr.Zero;
        }

        private static MobileTouchButton FindButton(IReadOnlyList<MobileTouchButton> buttons, MobileTouchButtonId id)
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                if (buttons[i].Id == id)
                {
                    return buttons[i];
                }
            }

            throw new InvalidOperationException("Missing button " + id);
        }

        /// <summary>
        ///     Verifies a direct pointer, a virtual button and rejected extra pointer touches remain independent.
        /// </summary>
        [Fact]
        public void TouchEvents_ConcurrentPointerAndVirtualButton_KeepIndependentState()
        {
            TestPlatform platform = new TestPlatform();
            platform.Initialize(800, 600, "multi-touch");
            MobileTouchButton action = FindButton(platform.GetTouchButtons(), MobileTouchButtonId.Action);

            platform.HandleTouch(1, 0, 400, 300);
            platform.PollEvents();
            Assert.True(platform.TryDequeueMouseButtonTransition(out int button, out bool down));
            Assert.Equal(0, button);
            Assert.True(down);

            platform.HandleTouch(2, 0, action.X + action.Width * 0.5f, action.Y + action.Height * 0.5f);
            platform.HandleTouch(3, 0, 100, 300);
            platform.PollEvents();
            platform.HandleTouch(3, 1, 150, 350);
            platform.HandleTouch(3, 2, 150, 350);
            platform.PollEvents();

            platform.GetMouseState(out int x, out int y, out bool[] buttons);
            Assert.Equal(400, x);
            Assert.Equal(300, y);
            Assert.True(buttons[0]);
            Assert.True(platform.IsKeyDown(ConsoleKey.Spacebar));

            platform.HandleTouch(1, 2, 400, 300);
            platform.PollEvents();
            platform.GetMouseState(out x, out y, out buttons);
            Assert.False(buttons[0]);
            Assert.True(platform.IsKeyDown(ConsoleKey.Spacebar));
            Assert.True(platform.TryDequeueMouseButtonTransition(out button, out down));
            Assert.Equal(0, button);
            Assert.False(down);

            platform.HandleTouch(2, 2, action.X, action.Y);
            platform.PollEvents();
            Assert.False(platform.IsKeyDown(ConsoleKey.Spacebar));
            Assert.False(platform.TryDequeueMouseButtonTransition(out _, out _));
            platform.Cleanup();
        }
    }
}
