using System;
using System.IO;
using Alis.Extension.Graphic.Glfw.Enums;
using Alis.Extension.Graphic.Glfw.Structs;
using Alis.Extension.Graphic.Glfw.Test.Attributes;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>
    ///     Covers span boundary behavior of native array queries exposed by <see cref="GlfwNative" />.
    /// </summary>
    public class GlfwNativeBoundaryCoverageTests
    {
        /// <summary>
        ///     The synthetic joystick id handled by the test native shim.
        /// </summary>
        private const int SyntheticJoystickId = 42;

        /// <summary>
        ///     The marker file created by the test build when the joystick shim is available.
        /// </summary>
        private const string ShimMarkerFileName = "glfw-joystick-shim.enabled";

        /// <summary>
        ///     Determines whether the joystick shim was built for this test run.
        /// </summary>
        private static bool IsShimAvailable =>
            File.Exists(Path.Combine(AppContext.BaseDirectory, ShimMarkerFileName));

        /// <summary>
        ///     Verifies a partial destination span receives the available axes prefix while reporting the total count.
        /// </summary>
        [Fact]
        public void GetJoystickAxes_WithPartialSpan_CopiesPrefixAndReturnsTotalCount()
        {
            if (!GlfwTestBootstrap.Ready || !IsShimAvailable)
            {
                return;
            }

            float[] destination = {9.5f};

            int count = GlfwNative.GetJoystickAxes((Joystick) SyntheticJoystickId, destination);

            Assert.Equal(2, count);
            Assert.Equal(0.25f, destination[0]);
        }

        /// <summary>
        ///     Verifies an empty destination span leaves the reported axis count untouched.
        /// </summary>
        [Fact]
        public void GetJoystickAxes_WithEmptySpan_ReturnsTotalCount()
        {
            if (!GlfwTestBootstrap.Ready || !IsShimAvailable)
            {
                return;
            }

            int count = GlfwNative.GetJoystickAxes((Joystick) SyntheticJoystickId, Span<float>.Empty);

            Assert.Equal(2, count);
        }

        /// <summary>
        ///     Verifies a partial destination span receives the available button states prefix while reporting the total count.
        /// </summary>
        [Fact]
        public void GetJoystickButtons_WithPartialSpan_CopiesPrefixAndReturnsTotalCount()
        {
            if (!GlfwTestBootstrap.Ready || !IsShimAvailable)
            {
                return;
            }

            InputState[] destination = {InputState.Repeat, InputState.Repeat};

            int count = GlfwNative.GetJoystickButtons((Joystick) SyntheticJoystickId, destination);

            Assert.Equal(3, count);
            Assert.Equal(InputState.Press, destination[0]);
            Assert.Equal(InputState.Release, destination[1]);
        }

        /// <summary>
        ///     Verifies a partial destination span receives the first primary monitor video mode while reporting the total count.
        /// </summary>
        [RequireGlfwFact]
        public void GetVideoModes_WithPartialSpan_CopiesFirstModeAndReturnsTotalCount()
        {
            if (!GlfwTestBootstrap.Ready || !GlfwTestBootstrap.HasMonitor)
            {
                return;
            }

            VideoMode[] modes = GlfwNative.GetVideoModes(GlfwTestBootstrap.PrimaryMonitor);
            Assert.NotEmpty(modes);
            VideoMode[] destination = new VideoMode[1];

            int count = GlfwNative.GetVideoModes(GlfwTestBootstrap.PrimaryMonitor, destination);

            Assert.Equal(modes.Length, count);
            Assert.Equal(modes[0].Width, destination[0].Width);
            Assert.Equal(modes[0].Height, destination[0].Height);
            Assert.Equal(modes[0].RefreshRate, destination[0].RefreshRate);
        }

        /// <summary>
        ///     Verifies an empty destination span still reports the total primary monitor video mode count.
        /// </summary>
        [RequireGlfwFact]
        public void GetVideoModes_WithEmptySpan_ReturnsTotalCount()
        {
            if (!GlfwTestBootstrap.Ready || !GlfwTestBootstrap.HasMonitor)
            {
                return;
            }

            VideoMode[] modes = GlfwNative.GetVideoModes(GlfwTestBootstrap.PrimaryMonitor);

            int count = GlfwNative.GetVideoModes(GlfwTestBootstrap.PrimaryMonitor, Span<VideoMode>.Empty);

            Assert.Equal(modes.Length, count);
        }
    }
}
