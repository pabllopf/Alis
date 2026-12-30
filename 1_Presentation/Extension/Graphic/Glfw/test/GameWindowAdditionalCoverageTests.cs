using System;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>
    ///     Additional coverage for GameWindow inherited NativeWindow surface.
    /// </summary>
    public class GameWindowAdditionalCoverageTests
    {
        /// <summary>Verifies bootstrapped game windows are usable as NativeWindow instances.</summary>
        [Fact]
        public void GameWindowInstances_BehaveAsNativeWindows()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            GameWindow defaultWindow = GlfwTestBootstrap.GameWindowInstance;
            GameWindow sizedWindow = GlfwTestBootstrap.GameWindowSizedInstance;
            GameWindow fullWindow = GlfwTestBootstrap.GameWindowFullInstance;
            NativeWindow baseWindow = sizedWindow;
            Assert.IsAssignableFrom<NativeWindow>(fullWindow);
            Assert.Equal(string.Empty, defaultWindow.Title);
            Assert.NotEqual(IntPtr.Zero, defaultWindow.Handle);
            Assert.Equal("alis-sized", sizedWindow.Title);
            Assert.Equal("alis-full", fullWindow.Title);
            Assert.NotEqual(IntPtr.Zero, baseWindow.Handle);
        }

        /// <summary>Verifies implicit pointer conversion of a GameWindow equals its NativeWindow handle.</summary>
        [Fact]
        public void GameWindow_ImplicitIntPtrConversion_MatchesHandle()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            GameWindow window = GlfwTestBootstrap.GameWindowSizedInstance;
            IntPtr pointer = window;
            Assert.NotEqual(IntPtr.Zero, pointer);
            Assert.Equal(window.Handle, pointer);
        }
    }
}
