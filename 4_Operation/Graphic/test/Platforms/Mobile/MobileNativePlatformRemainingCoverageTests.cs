using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Alis.Core.Graphic.Platforms.Mobile;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms.Mobile
{
    /// <summary>
    ///     Covers input buffering, normalized pointer fallback, pointer tracking and touch layout
    ///     refresh branches of <see cref="MobileNativePlatformBase" />.
    /// </summary>
    public class MobileNativePlatformRemainingCoverageTests
    {
        private sealed class TestPlatform : MobileNativePlatformBase
        {
            public override IntPtr GetProcAddress(string procName) => IntPtr.Zero;
        }

        private static FieldInfo Field(string name)
        {
            FieldInfo field = typeof(MobileNativePlatformBase).GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);
            return field;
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
        ///     Verifies wheel fallback, buffered text retrieval and zero-size pointer normalization.
        /// </summary>
        [Fact]
        public void InputBuffersAndZeroViewport_HandlePopulatedAndEmptyState()
        {
            TestPlatform platform = new TestPlatform();
            StringBuilder characters = (StringBuilder) Field("_inputCharacters").GetValue(platform);
            characters.Append("AB");
            Assert.True(platform.TryGetLastInputCharacters(out string text));
            Assert.Equal("AB", text);
            Assert.False(platform.TryGetLastInputCharacters(out string empty));
            Assert.Equal(string.Empty, empty);

            Field("_mouseWheel").SetValue(platform, 2.5f);
            platform.PollEvents();
            Assert.Equal(2.5f, platform.GetMouseWheel());
            Field("_polledMouseWheel").SetValue(platform, 0f);
            Field("_mouseWheel").SetValue(platform, 1.25f);
            Assert.Equal(1.25f, platform.GetMouseWheel());

            Field("_width").SetValue(platform, 0);
            Field("_height").SetValue(platform, 0);
            platform.GetMousePositionInView(out float x, out float y);
            Assert.Equal(0f, x);
            Assert.Equal(0f, y);
            platform.Cleanup();
        }

        /// <summary>
        ///     Verifies refreshing key states skips pointer assignments and releasing a pointer with no
        ///     pressed mouse button skips the transition queue.
        /// </summary>
        [Fact]
        public void TouchAssignmentRefreshAndPointerRelease_SkipPointerEntriesAndReleasedButton()
        {
            TestPlatform platform = new TestPlatform();
            platform.Initialize(800, 600, "touch");
            MobileTouchButton action = FindButton(platform.GetTouchButtons(), MobileTouchButtonId.Action);
            Assert.Equal("A", action.Label);

            platform.HandleTouch(1, 0, 400, 300);
            platform.PollEvents();
            Assert.True(platform.TryDequeueMouseButtonTransition(out int button, out bool down));
            Assert.Equal(0, button);
            Assert.True(down);

            platform.HandleTouch(2, 0, action.X + action.Width * 0.5f, action.Y + action.Height * 0.5f);
            platform.PollEvents();
            Assert.True(platform.IsKeyDown(ConsoleKey.Spacebar));
            Assert.True(platform.IsKeyDown(ConsoleKey.Enter));

            bool[] mouseButtons = (bool[]) Field("_mouseButtons").GetValue(platform);
            mouseButtons[0] = false;
            platform.HandleTouch(1, 2, 400, 300);
            platform.PollEvents();
            Assert.False(platform.TryDequeueMouseButtonTransition(out int releasedButton, out bool releasedDown));
            Assert.Equal(-1, releasedButton);
            Assert.False(releasedDown);

            platform.HandleTouch(2, 2, action.X, action.Y);
            platform.PollEvents();
            Assert.False(platform.IsKeyDown(ConsoleKey.Spacebar));
            platform.Cleanup();
        }
    }
}
