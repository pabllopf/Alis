using System;
using Alis.Extension.Graphic.Glfw.Enums;
using Alis.Extension.Graphic.Glfw.Test.Attributes;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>
    ///     Covers boundary branches of <see cref="NativeWindow" /> dimension guards and managed callback dispatch.
    /// </summary>
    public class NativeWindowBoundaryCoverageTests
    {
        /// <summary>
        ///     Verifies non-positive client width values are rejected before any native call.
        /// </summary>
        /// <param name="value">The invalid client width value.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(int.MinValue)]
        public void ShouldThrowArgumentOutOfRangeExceptionWhenClientWidthIsNotPositive(int value)
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            NativeWindow window = GlfwTestBootstrap.Window;

            Assert.Throws<ArgumentOutOfRangeException>(() => window.ClientWidth = value);
        }

        /// <summary>
        ///     Verifies non-positive client height values are rejected before any native call.
        /// </summary>
        /// <param name="value">The invalid client height value.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(int.MinValue)]
        public void ShouldThrowArgumentOutOfRangeExceptionWhenClientHeightIsNotPositive(int value)
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            NativeWindow window = GlfwTestBootstrap.Window;

            Assert.Throws<ArgumentOutOfRangeException>(() => window.ClientHeight = value);
        }

        /// <summary>
        ///     Verifies a key state carrying the press flag routes only to press and action handlers.
        /// </summary>
        [RequireGlfwFact]
        public void ShouldRouteCombinedPressStateToPressAndActionOnly()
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
            EventHandler<KeyEventArgs> pressHandler = (_, _) => pressCount++;
            EventHandler<KeyEventArgs> releaseHandler = (_, _) => releaseCount++;
            EventHandler<KeyEventArgs> repeatHandler = (_, _) => repeatCount++;
            EventHandler<KeyEventArgs> actionHandler = (_, _) => actionCount++;

            window.KeyPress += pressHandler;
            window.KeyRelease += releaseHandler;
            window.KeyRepeat += repeatHandler;
            window.KeyAction += actionHandler;
            try
            {
                window.FireOnKey(Keys.A, 1, InputState.Press | InputState.Repeat, ModifierKeys.None);
            }
            finally
            {
                window.KeyPress -= pressHandler;
                window.KeyRelease -= releaseHandler;
                window.KeyRepeat -= repeatHandler;
                window.KeyAction -= actionHandler;
            }

            Assert.Equal(1, pressCount);
            Assert.Equal(0, releaseCount);
            Assert.Equal(0, repeatCount);
            Assert.Equal(1, actionCount);
        }

        /// <summary>
        ///     Verifies a zero-count file drop raises the event with an empty path array.
        /// </summary>
        [Fact]
        public void ShouldRaiseEmptyFileDropWhenCountIsZero()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            TestableNativeWindow window = (TestableNativeWindow) GlfwTestBootstrap.Window;
            string[] received = null;
            EventHandler<FileDropEventArgs> handler = (_, args) => received = args.Filenames;

            window.FileDrop += handler;
            try
            {
                window.FireOnFileDrop(0, IntPtr.Zero);
            }
            finally
            {
                window.FileDrop -= handler;
            }

            Assert.NotNull(received);
            Assert.Empty(received);
        }
    }
}
