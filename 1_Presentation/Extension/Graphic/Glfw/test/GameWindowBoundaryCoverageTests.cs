using System;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>
    ///     Covers construction boundaries and instance identity of <see cref="GameWindow" />.
    /// </summary>
    public class GameWindowBoundaryCoverageTests
    {
        /// <summary>
        ///     Verifies a GameWindow constructed with a null title uses an empty title and retains the requested size.
        /// </summary>
        [Fact]
        public void ShouldCreateValidWindowWhenFullConstructorTitleIsNull()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            Assert.True(MainThreadNativeWorker.GameWindowNullTitleValid);
        }

        /// <summary>
        ///     Verifies every bootstrapped constructor instance exposes a distinct valid native handle.
        /// </summary>
        [Fact]
        public void ShouldExposeDistinctHandlesForEveryConstructorInstance()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            GameWindow defaultWindow = GlfwTestBootstrap.GameWindowInstance;
            GameWindow sizedWindow = GlfwTestBootstrap.GameWindowSizedInstance;
            GameWindow fullWindow = GlfwTestBootstrap.GameWindowFullInstance;

            Assert.NotEqual(IntPtr.Zero, defaultWindow.Handle);
            Assert.NotEqual(IntPtr.Zero, sizedWindow.Handle);
            Assert.NotEqual(IntPtr.Zero, fullWindow.Handle);
            Assert.NotEqual(defaultWindow.Handle, sizedWindow.Handle);
            Assert.NotEqual(defaultWindow.Handle, fullWindow.Handle);
            Assert.NotEqual(sizedWindow.Handle, fullWindow.Handle);
        }

        /// <summary>
        ///     Verifies derived instances compare as equal to their own base NativeWindow view only.
        /// </summary>
        [Fact]
        public void ShouldCompareEqualOnlyToItselfThroughBaseReference()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            GameWindow defaultWindow = GlfwTestBootstrap.GameWindowInstance;
            NativeWindow defaultBase = defaultWindow;
            NativeWindow sizedBase = GlfwTestBootstrap.GameWindowSizedInstance;

            Assert.True(defaultWindow.Equals(defaultBase));
            Assert.False(defaultWindow.Equals(sizedBase));
            Assert.Equal(defaultWindow.GetHashCode(), defaultBase.GetHashCode());
        }
    }
}
