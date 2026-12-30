using System;
using System.Collections.Generic;
using Alis.Core.Graphic.Platforms;
using Alis.Core.Graphic.Platforms.Mobile;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms.Mobile
{
    /// <summary>Host-side tests for the shared Android/iOS input and touch-control layout.</summary>
    public class MobilePlatformTests
    {
        /// <summary>
        /// The test mobile platform class
        /// </summary>
        /// <seealso cref="MobileNativePlatformBase"/>
        private sealed class TestMobilePlatform : MobileNativePlatformBase
        {
            /// <summary>
            /// Gets the proc address using the specified proc name
            /// </summary>
            /// <param name="procName">The proc name</param>
            /// <returns>The int ptr</returns>
            public override IntPtr GetProcAddress(string procName) => IntPtr.Zero;
        }

        /// <summary>
        /// Tests that the touch layout keeps every virtual button inside the viewport
        /// </summary>
        [Fact]
        public void TouchLayout_StaysInsideViewportAndMapsExpectedKeys()
        {
            MobileTouchButton[] buttons = MobileTouchControls.CreateLayout(1920, 1080, id => id == MobileTouchButtonId.Action);
            Assert.Equal(7, buttons.Length);
            HashSet<MobileTouchButtonId> ids = new HashSet<MobileTouchButtonId>();
            for (int i = 0; i < buttons.Length; i++)
            {
                MobileTouchButton button = buttons[i];
                Assert.True(ids.Add(button.Id));
                Assert.True(button.X >= 0 && button.Y >= 0, button.Id.ToString());
                Assert.True(button.X + button.Width <= 1920.1f, button.Id.ToString());
                Assert.True(button.Y + button.Height <= 1080.1f, button.Id.ToString());
                Assert.Equal(button.Id == MobileTouchButtonId.Action, button.Active);
            }

            Assert.Contains(ConsoleKey.A, MobileTouchControls.KeysFor(MobileTouchButtonId.DpadLeft));
            Assert.Contains(ConsoleKey.LeftArrow, MobileTouchControls.KeysFor(MobileTouchButtonId.DpadLeft));
            Assert.Contains(ConsoleKey.D, MobileTouchControls.KeysFor(MobileTouchButtonId.DpadRight));
            Assert.Contains(ConsoleKey.W, MobileTouchControls.KeysFor(MobileTouchButtonId.DpadUp));
            Assert.Contains(ConsoleKey.S, MobileTouchControls.KeysFor(MobileTouchButtonId.DpadDown));
            Assert.Contains(ConsoleKey.Spacebar, MobileTouchControls.KeysFor(MobileTouchButtonId.Action));
            Assert.Contains(ConsoleKey.Enter, MobileTouchControls.KeysFor(MobileTouchButtonId.Action));
            Assert.Contains(ConsoleKey.E, MobileTouchControls.KeysFor(MobileTouchButtonId.Interact));
            Assert.Contains(ConsoleKey.F, MobileTouchControls.KeysFor(MobileTouchButtonId.Interact));
            Assert.Contains(ConsoleKey.Escape, MobileTouchControls.KeysFor(MobileTouchButtonId.Pause));
        }

        /// <summary>
        /// Tests that virtual buttons emit keyboard state and support simultaneous touches
        /// </summary>
        [Fact]
        public void TouchButtons_EmitKeysAndTrackActiveState()
        {
            TestMobilePlatform platform = new TestMobilePlatform();
            platform.InitializeSize(1920, 1080);
            try
            {
                MobileTouchButton action = FindButton(platform, MobileTouchButtonId.Action);
                float centerX = action.X + action.Width * 0.5f;
                float centerY = action.Y + action.Height * 0.5f;

                platform.HandleTouch(1, 0, centerX, centerY);
                Assert.True(platform.PollEvents());
                Assert.True(platform.IsKeyDown(ConsoleKey.Spacebar));
                Assert.True(platform.IsKeyDown(ConsoleKey.Enter));
                Assert.Contains(platform.GetTouchButtons(), button => button.Id == MobileTouchButtonId.Action && button.Active);

                MobileTouchButton pause = FindButton(platform, MobileTouchButtonId.Pause);
                platform.HandleTouch(2, 0, pause.X + pause.Width * 0.5f, pause.Y + pause.Height * 0.5f);
                Assert.True(platform.PollEvents());
                Assert.True(platform.IsKeyDown(ConsoleKey.Escape));
                Assert.True(platform.IsKeyDown(ConsoleKey.Spacebar));

                platform.HandleTouch(1, 2, centerX, centerY);
                Assert.True(platform.PollEvents());
                Assert.False(platform.IsKeyDown(ConsoleKey.Spacebar));
                Assert.False(platform.IsKeyDown(ConsoleKey.Enter));
                Assert.True(platform.IsKeyDown(ConsoleKey.Escape));

                platform.HandleTouch(2, 3, 0, 0);
                Assert.True(platform.PollEvents());
                Assert.False(platform.IsKeyDown(ConsoleKey.Escape));
            }
            finally
            {
                platform.Cleanup();
            }
        }

        /// <summary>
        /// Tests that touches outside the virtual controls act as the mouse pointer
        /// </summary>
        [Fact]
        public void TouchOutsideButtons_MapsToPointerAndMouseButton()
        {
            TestMobilePlatform platform = new TestMobilePlatform();
            platform.InitializeSize(1920, 1080);
            try
            {
                platform.HandleTouch(5, 0, 960, 540);
                Assert.True(platform.PollEvents());
                platform.GetMouseState(out int x, out int y, out bool[] buttons);
                Assert.Equal(960, x);
                Assert.Equal(540, y);
                Assert.True(buttons[0]);
                Assert.True(platform.TryDequeueMouseButtonTransition(out int button, out bool down));
                Assert.Equal(0, button);
                Assert.True(down);

                platform.HandleTouch(5, 1, 1000, 600);
                Assert.True(platform.PollEvents());
                platform.GetMouseState(out x, out y, out buttons);
                Assert.Equal(1000, x);
                Assert.Equal(600, y);
                Assert.True(buttons[0]);

                platform.HandleTouch(5, 2, 1000, 600);
                Assert.True(platform.PollEvents());
                platform.GetMouseState(out x, out y, out buttons);
                Assert.False(buttons[0]);
                Assert.True(platform.TryDequeueMouseButtonTransition(out button, out down));
                Assert.Equal(0, button);
                Assert.False(down);
            }
            finally
            {
                platform.Cleanup();
            }
        }

        /// <summary>
        /// Tests that hardware key helpers feed key state and close requests stop polling
        /// </summary>
        [Fact]
        public void HardwareKeysAndCloseRequest_UpdatePlatformState()
        {
            TestMobilePlatform platform = new TestMobilePlatform();
            platform.InitializeSize(800, 600);
            try
            {
                platform.HandleKeyDown(ConsoleKey.E);
                Assert.True(platform.IsKeyDown(ConsoleKey.E));
                Assert.True(platform.TryGetLastKeyPressed(out ConsoleKey pressed));
                Assert.Equal(ConsoleKey.E, pressed);
                platform.HandleKeyUp(ConsoleKey.E);
                Assert.False(platform.IsKeyDown(ConsoleKey.E));
                Assert.True(platform.PollEvents());

                platform.RequestClose();
                Assert.False(platform.PollEvents());
            }
            finally
            {
                platform.Cleanup();
            }
        }

        /// <summary>
        /// Finds the button using the specified platform
        /// </summary>
        /// <param name="platform">The platform</param>
        /// <param name="id">The id</param>
        /// <exception cref="InvalidOperationException"></exception>
        /// <returns>The mobile touch button</returns>
        private static MobileTouchButton FindButton(TestMobilePlatform platform, MobileTouchButtonId id)
        {
            IReadOnlyList<MobileTouchButton> buttons = platform.GetTouchButtons();
            for (int i = 0; i < buttons.Count; i++)
            {
                if (buttons[i].Id == id)
                {
                    return buttons[i];
                }
            }

            throw new InvalidOperationException("Missing touch button: " + id);
        }
    }
}
