using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.Platforms.Mobile;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms.Mobile
{
    /// <summary>
    ///     Covers mobile platform window bookkeeping, touch pointer and virtual button routing,
    ///     key transition queues, input layout edge cases and no-op platform contracts.
    /// </summary>
    public class MobileNativePlatformCoverageTests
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

        private static void Tap(TestPlatform platform, int id, MobileTouchButton button)
        {
            platform.HandleTouch(id, 0, button.X + button.Width * 0.5f, button.Y + button.Height * 0.5f);
            platform.PollEvents();
        }

        /// <summary>
        ///     Verifies touch layout clamps tiny viewports, maps all keys and bounds checks work.
        /// </summary>
        [Fact]
        public void TouchLayoutAndKeys_HandleTinyViewportAllKeysAndBounds()
        {
            MobileTouchButton[] tiny = MobileTouchControls.CreateLayout(0, -10, _ => false);
            Assert.Equal(7, tiny.Length);
            foreach (MobileTouchButton button in tiny)
            {
                Assert.False(float.IsNaN(button.X));
                Assert.False(float.IsNaN(button.Y));
                Assert.True(button.Width > 0f);
                Assert.True(button.Height > 0f);
                Assert.False(button.Active);
                Assert.True(button.Contains(button.X, button.Y));
                Assert.True(button.Contains(button.X + button.Width, button.Y + button.Height));
                Assert.False(button.Contains(button.X - 1f, button.Y));
                Assert.False(button.Contains(button.X, button.Y - 1f));
            }

            Assert.Equal(new[] { ConsoleKey.A, ConsoleKey.LeftArrow }, MobileTouchControls.KeysFor(MobileTouchButtonId.DpadLeft));
            Assert.Equal(new[] { ConsoleKey.D, ConsoleKey.RightArrow }, MobileTouchControls.KeysFor(MobileTouchButtonId.DpadRight));
            Assert.Equal(new[] { ConsoleKey.W, ConsoleKey.UpArrow }, MobileTouchControls.KeysFor(MobileTouchButtonId.DpadUp));
            Assert.Equal(new[] { ConsoleKey.S, ConsoleKey.DownArrow }, MobileTouchControls.KeysFor(MobileTouchButtonId.DpadDown));
            Assert.Equal(new[] { ConsoleKey.Spacebar, ConsoleKey.Enter }, MobileTouchControls.KeysFor(MobileTouchButtonId.Action));
            Assert.Equal(new[] { ConsoleKey.E, ConsoleKey.F }, MobileTouchControls.KeysFor(MobileTouchButtonId.Interact));
            Assert.Equal(new[] { ConsoleKey.Escape }, MobileTouchControls.KeysFor(MobileTouchButtonId.Pause));
            Assert.Empty(MobileTouchControls.KeysFor((MobileTouchButtonId) 999));
        }

        /// <summary>
        ///     Verifies platform initialization, no-op contracts, metrics and normalized pointer coordinates.
        /// </summary>
        [Fact]
        public void PlatformContracts_ExposeStateAndNoOps()
        {
            TestPlatform platform = new TestPlatform();
            Assert.Equal(1280, platform.GetWindowWidth());
            Assert.Equal(720, platform.GetWindowHeight());
            Assert.False(platform.IsWindowVisible());
            Assert.True(platform.IsFullscreen);
            Assert.Equal(0, platform.GetWindowPositionX());
            Assert.Equal(0, platform.GetWindowPositionY());
            Assert.Equal(KeyModifiers.None, platform.GetModifiers());
            Assert.Equal(0f, platform.GetMouseWheel());

            Assert.True(platform.Initialize(800, 600, "title"));
            Assert.True(Gl.WebGLMode);
            Assert.Equal(800, platform.GetWindowWidth());
            Assert.Equal(600, platform.GetWindowHeight());
            Assert.True(platform.IsWindowVisible());
            Assert.True(platform.Initialize(900, 500, "title", "/icon.png"));
            platform.SetTitle("ignored");
            platform.SetWindowIcon("/icon.png");
            platform.SetCursorVisible(false);
            platform.SetSwapInterval(1);
            platform.MakeContextCurrent();
            platform.SwapBuffers();
            platform.InitializeSize(0, 0);
            platform.SetSize(0, -5);
            Assert.Equal(1, platform.GetWindowWidth());
            Assert.Equal(1, platform.GetWindowHeight());
            Assert.True(platform.IsFullscreen);
            platform.SetFullscreen(false);
            Assert.False(platform.IsFullscreen);
            platform.SetFullscreen(true);
            Assert.True(platform.IsFullscreen);
            platform.HideWindow();
            Assert.False(platform.IsWindowVisible());
            platform.ShowWindow();
            Assert.True(platform.IsWindowVisible());

            platform.GetWindowMetrics(out int winX, out int winY, out int winW, out int winH, out int fbW, out int fbH);
            Assert.Equal(0, winX);
            Assert.Equal(0, winY);
            Assert.Equal(1, winW);
            Assert.Equal(1, winH);
            Assert.Equal(1, fbW);
            Assert.Equal(1, fbH);

            platform.UpdateSize(200, 100);
            platform.HandleTouch(1, 0, 100, 10);
            platform.PollEvents();
            platform.GetMouseState(out int x, out int y, out bool[] buttons);
            Assert.Equal(100, x);
            Assert.Equal(10, y);
            Assert.True(buttons[0]);
            platform.GetMousePositionInView(out float nx, out float ny);
            Assert.Equal(0.5f, nx, 4);
            Assert.Equal(0.1f, ny, 4);

            bool[] small = new bool[1];
            platform.GetMouseState(out _, out _, small.AsSpan());
            Assert.True(small[0]);
            bool[] large = new bool[8];
            platform.GetMouseState(out _, out _, large.AsSpan());
            Assert.True(large[0]);
            Assert.False(large[4]);
            Assert.False(platform.TryGetLastInputCharacters(out string chars));
            Assert.Equal(string.Empty, chars);
            Assert.True(platform.PollEvents());
            platform.Cleanup();
            Assert.False(platform.IsWindowVisible());
            Assert.False(Gl.WebGLMode);
            Assert.Equal(7, platform.GetTouchButtons().Count);
        }

        /// <summary>
        ///     Verifies virtual button presses, moves, cancellations, unknown touches and pointer routing.
        /// </summary>
        [Fact]
        public void TouchEvents_CoverVirtualMovesCancelUnknownAndPointerTouches()
        {
            TestPlatform platform = new TestPlatform();
            platform.Initialize(800, 600, "touch");
            MobileTouchButton action = FindButton(platform.GetTouchButtons(), MobileTouchButtonId.Action);
            MobileTouchButton pause = FindButton(platform.GetTouchButtons(), MobileTouchButtonId.Pause);

            Tap(platform, 1, action);
            Assert.True(platform.IsKeyDown(ConsoleKey.Spacebar));
            Assert.Contains(platform.GetTouchButtons(), b => b.Id == MobileTouchButtonId.Action && b.Active);
            platform.HandleTouch(1, 1, action.X + 1, action.Y + 1);
            platform.PollEvents();
            Assert.True(platform.IsKeyDown(ConsoleKey.Spacebar));

            platform.HandleTouch(99, 1, 10, 10);
            platform.HandleTouch(99, 2, 10, 10);
            platform.HandleTouch(1, 3, action.X, action.Y);
            platform.PollEvents();
            Assert.False(platform.IsKeyDown(ConsoleKey.Spacebar));
            Assert.Contains(platform.GetTouchButtons(), b => b.Id == MobileTouchButtonId.Action && !b.Active);

            Tap(platform, 2, pause);
            Assert.True(platform.IsKeyDown(ConsoleKey.Escape));
            platform.HandleTouch(2, 2, pause.X, pause.Y);
            platform.PollEvents();
            Assert.False(platform.IsKeyDown(ConsoleKey.Escape));

            platform.HandleTouch(5, 0, 400, 300);
            platform.PollEvents();
            Assert.True(platform.TryDequeueMouseButtonTransition(out int button, out bool down));
            Assert.Equal(0, button);
            Assert.True(down);

            platform.HandleTouch(6, 0, 401, 301);
            platform.PollEvents();
            platform.HandleTouch(5, 1, 410, 310);
            platform.PollEvents();
            platform.GetMouseState(out int x, out int y, out bool[] buttons);
            Assert.Equal(410, x);
            Assert.Equal(310, y);
            Assert.True(buttons[0]);

            platform.HandleTouch(5, 2, 410, 310);
            platform.PollEvents();
            platform.GetMouseState(out x, out y, out buttons);
            Assert.False(buttons[0]);
            Assert.True(platform.TryDequeueMouseButtonTransition(out button, out down));
            Assert.Equal(0, button);
            Assert.False(down);
            platform.Cleanup();
        }

        /// <summary>
        ///     Verifies hardware key transitions, queue bounds and dequeue defaults.
        /// </summary>
        [Fact]
        public void HardwareKeyAndTouchQueues_DequeueAndStayBounded()
        {
            TestPlatform platform = new TestPlatform();
            Assert.False(platform.TryGetLastKeyPressed(out ConsoleKey emptyKey));
            Assert.Equal(ConsoleKey.NoName, emptyKey);
            Assert.False(platform.TryDequeueKeyTransition(out _, out _));
            Assert.False(platform.TryDequeueMouseButtonTransition(out int emptyButton, out bool emptyDown));
            Assert.Equal(-1, emptyButton);
            Assert.False(emptyDown);

            platform.HandleKeyDown(ConsoleKey.E);
            platform.HandleKeyDown(ConsoleKey.E);
            Assert.True(platform.TryGetLastKeyPressed(out ConsoleKey pressed));
            Assert.Equal(ConsoleKey.E, pressed);
            Assert.False(platform.TryGetLastKeyPressed(out _));
            platform.HandleKeyUp(ConsoleKey.E);
            Assert.True(platform.TryDequeueKeyTransition(out ConsoleKey key, out bool down));
            Assert.Equal(ConsoleKey.E, key);
            Assert.True(down);
            Assert.True(platform.TryDequeueKeyTransition(out key, out down));
            Assert.Equal(ConsoleKey.E, key);
            Assert.False(down);
            Assert.False(platform.TryDequeueKeyTransition(out _, out _));

            for (int i = 0; i < 260; i++)
            {
                platform.HandleKeyDown(ConsoleKey.E);
                platform.HandleKeyUp(ConsoleKey.E);
            }

            int keyCount = 0;
            while (platform.TryDequeueKeyTransition(out _, out _))
            {
                keyCount++;
            }

            Assert.Equal(512, keyCount);

            platform.Initialize(800, 600, "queues");
            for (int i = 0; i < 260; i++)
            {
                int id = i + 1000;
                platform.HandleTouch(id, 0, 400, 300);
                platform.PollEvents();
                platform.HandleTouch(id, 2, 400, 300);
                platform.PollEvents();
            }

            int mouseCount = 0;
            while (platform.TryDequeueMouseButtonTransition(out _, out _))
            {
                mouseCount++;
            }

            Assert.Equal(512, mouseCount);
            platform.Cleanup();
        }
    }
}
