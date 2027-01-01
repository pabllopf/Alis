using System;
using Alis.Extension.Graphic.Glfw.Structs;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test.Structs
{
    /// <summary>
    ///     Covers the <see cref="Window.Opacity" /> getter, setter and clamping through the
    ///     test-only GLFW shim without requiring a live display or bootstrap window.
    /// </summary>
    public class WindowOpacityShimCoverageTests
    {
        /// <summary>
        ///     Verifies opacity round-trips and clamps values outside the 0..1 range.
        /// </summary>
        [Fact]
        public void Opacity_WithShim_GetSetAndClampValues()
        {
            if (!OperatingSystem.IsMacOS() || !GlfwTestBootstrap.Ready)
            {
                return;
            }

            Window window = new Window(new IntPtr(123));

            window.Opacity = 0.25f;
            Assert.Equal(0.25f, window.Opacity, 3);

            window.Opacity = -5f;
            Assert.Equal(0f, window.Opacity, 3);

            window.Opacity = 5f;
            Assert.Equal(1f, window.Opacity, 3);
        }
    }
}
