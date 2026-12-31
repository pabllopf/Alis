using System;
using System.Drawing;
using Alis.Extension.Graphic.Glfw.Enums;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>
    ///     Covers managed event dispatch and payload handling in <see cref="NativeWindow" />.
    /// </summary>
    public class NativeWindowManagedEventCoverageTests
    {
        /// <summary>
        ///     Verifies maximize and content scale callbacks forward their payloads to subscribers.
        /// </summary>
        [Fact]
        public void FireOnMaximizeAndContentScale_WithSubscribers_RaisesPayloads()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            TestableNativeWindow window = (TestableNativeWindow) GlfwTestBootstrap.Window;
            bool? maximized = null;
            float? scaleX = null;
            float? scaleY = null;
            EventHandler<MaximizeEventArgs> maximizeHandler = (_, args) => maximized = args.IsMaximized;
            EventHandler<ContentScaleEventArgs> scaleHandler = (_, args) =>
            {
                scaleX = args.XScale;
                scaleY = args.YScale;
            };

            window.MaximizeChanged += maximizeHandler;
            window.ContentScaleChanged += scaleHandler;
            try
            {
                window.FireOnMaximizeChanged(true);
                window.FireOnContentScaleChanged(2.5f, 1.25f);
            }
            finally
            {
                window.MaximizeChanged -= maximizeHandler;
                window.ContentScaleChanged -= scaleHandler;
            }

            Assert.True(maximized);
            Assert.Equal(2.5f, scaleX);
            Assert.Equal(1.25f, scaleY);
        }

        /// <summary>
        ///     Verifies character, mouse and focus callbacks forward their payloads to subscribers.
        /// </summary>
        [Fact]
        public void FireOnCharacterMouseAndFocus_WithSubscribers_RaisesPayloads()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            TestableNativeWindow window = (TestableNativeWindow) GlfwTestBootstrap.Window;
            uint codePoint = 0;
            ModifierKeys charModifiers = ModifierKeys.None;
            MouseButton mouseButton = MouseButton.Left;
            InputState mouseAction = InputState.Release;
            ModifierKeys mouseModifiers = ModifierKeys.None;
            double moveX = 0;
            double moveY = 0;
            bool focusRaised = false;
            EventHandler<CharEventArgs> charHandler = (_, args) =>
            {
                codePoint = args.CodePoint;
                charModifiers = args.ModifierKeys;
            };
            EventHandler<MouseButtonEventArgs> buttonHandler = (_, args) =>
            {
                mouseButton = args.Button;
                mouseAction = args.Action;
                mouseModifiers = args.Modifiers;
            };
            EventHandler<MouseMoveEventArgs> moveHandler = (_, args) =>
            {
                moveX = args.X;
                moveY = args.Y;
            };
            EventHandler focusHandler = (_, _) => focusRaised = true;

            window.CharacterInput += charHandler;
            window.MouseButton += buttonHandler;
            window.MouseMoved += moveHandler;
            window.FocusChanged += focusHandler;
            try
            {
                window.FireOnCharacterInput('A', ModifierKeys.Shift);
                window.FireOnMouseButton(MouseButton.Right, InputState.Press, ModifierKeys.Control);
                window.FireOnMouseMove(12.5, 34.25);
                window.FireOnFocusChanged(true);
            }
            finally
            {
                window.CharacterInput -= charHandler;
                window.MouseButton -= buttonHandler;
                window.MouseMoved -= moveHandler;
                window.FocusChanged -= focusHandler;
            }

            Assert.Equal((uint) 'A', codePoint);
            Assert.Equal(ModifierKeys.Shift, charModifiers);
            Assert.Equal(MouseButton.Right, mouseButton);
            Assert.Equal(InputState.Press, mouseAction);
            Assert.Equal(ModifierKeys.Control, mouseModifiers);
            Assert.Equal(12.5, moveX);
            Assert.Equal(34.25, moveY);
            Assert.True(focusRaised);
        }

        /// <summary>
        ///     Verifies mouse enter/leave and scroll callbacks raise the matching events.
        /// </summary>
        [Fact]
        public void FireOnMouseEnterLeaveAndScroll_WithSubscribers_RaisesEvents()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            TestableNativeWindow window = (TestableNativeWindow) GlfwTestBootstrap.Window;
            int enterCount = 0;
            int leaveCount = 0;
            double scrollX = 0;
            double scrollY = 0;
            EventHandler enterHandler = (_, _) => enterCount++;
            EventHandler leaveHandler = (_, _) => leaveCount++;
            EventHandler<MouseMoveEventArgs> scrollHandler = (_, args) =>
            {
                scrollX = args.X;
                scrollY = args.Y;
            };

            window.MouseEnter += enterHandler;
            window.MouseLeave += leaveHandler;
            window.MouseScroll += scrollHandler;
            try
            {
                window.FireOnMouseEnter(true);
                window.FireOnMouseEnter(false);
                window.FireOnMouseScroll(-1.0, 3.5);
            }
            finally
            {
                window.MouseEnter -= enterHandler;
                window.MouseLeave -= leaveHandler;
                window.MouseScroll -= scrollHandler;
            }

            Assert.Equal(1, enterCount);
            Assert.Equal(1, leaveCount);
            Assert.Equal(-1.0, scrollX);
            Assert.Equal(3.5, scrollY);
        }

        /// <summary>
        ///     Verifies key press, release and repeat callbacks route to the matching events and fire KeyAction.
        /// </summary>
        [Fact]
        public void FireOnKey_WithSubscribers_RoutesPressReleaseRepeatAndAction()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            TestableNativeWindow window = (TestableNativeWindow) GlfwTestBootstrap.Window;
            int pressCount = 0;
            int releaseCount = 0;
            int repeatCount = 0;
            int actionCount = 0;
            Keys lastKey = Keys.Unknown;
            EventHandler<KeyEventArgs> pressHandler = (_, args) =>
            {
                pressCount++;
                lastKey = args.Key;
            };
            EventHandler<KeyEventArgs> releaseHandler = (_, _) => releaseCount++;
            EventHandler<KeyEventArgs> repeatHandler = (_, _) => repeatCount++;
            EventHandler<KeyEventArgs> actionHandler = (_, _) => actionCount++;

            window.KeyPress += pressHandler;
            window.KeyRelease += releaseHandler;
            window.KeyRepeat += repeatHandler;
            window.KeyAction += actionHandler;
            try
            {
                window.FireOnKey(Keys.A, 10, InputState.Press, ModifierKeys.None);
                window.FireOnKey(Keys.A, 10, InputState.Release, ModifierKeys.None);
                window.FireOnKey(Keys.A, 10, InputState.Repeat, ModifierKeys.None);
            }
            finally
            {
                window.KeyPress -= pressHandler;
                window.KeyRelease -= releaseHandler;
                window.KeyRepeat -= repeatHandler;
                window.KeyAction -= actionHandler;
            }

            Assert.Equal(1, pressCount);
            Assert.Equal(1, releaseCount);
            Assert.Equal(1, repeatCount);
            Assert.Equal(3, actionCount);
            Assert.Equal(Keys.A, lastKey);
        }

        /// <summary>
        ///     Verifies window state callbacks and file-drop forwarding preserve their event arguments.
        /// </summary>
        [Fact]
        public void FireOnWindowStateAndFileDrop_WithSubscribers_RaisesPayloads()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            TestableNativeWindow window = (TestableNativeWindow) GlfwTestBootstrap.Window;
            Size resized = default;
            Size framebuffer = default;
            string[] dropped = null;
            bool positionChanged = false;
            bool closed = false;
            EventHandler<SizeChangeEventArgs> sizeHandler = (_, args) => resized = args.Size;
            EventHandler<SizeChangeEventArgs> framebufferHandler = (_, args) => framebuffer = args.Size;
            EventHandler<FileDropEventArgs> dropHandler = (_, args) => dropped = args.Filenames;
            EventHandler positionHandler = (_, _) => positionChanged = true;
            EventHandler closedHandler = (_, _) => closed = true;

            window.SizeChanged += sizeHandler;
            window.FramebufferSizeChanged += framebufferHandler;
            window.FileDrop += dropHandler;
            window.PositionChanged += positionHandler;
            window.Closed += closedHandler;
            try
            {
                window.FireOnSizeChanged(640, 480);
                window.FireOnFramebufferSizeChanged(1280, 960);
                window.FireOnFileDrop(new[] { "one.txt", "two.txt" });
                window.FireOnPositionChanged(15, 25);
                window.FireOnClosed();
            }
            finally
            {
                window.SizeChanged -= sizeHandler;
                window.FramebufferSizeChanged -= framebufferHandler;
                window.FileDrop -= dropHandler;
                window.PositionChanged -= positionHandler;
                window.Closed -= closedHandler;
            }

            Assert.Equal(new Size(640, 480), resized);
            Assert.Equal(new Size(1280, 960), framebuffer);
            Assert.Equal(new[] { "one.txt", "two.txt" }, dropped);
            Assert.True(positionChanged);
            Assert.True(closed);
        }
    }
}
