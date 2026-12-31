using System;
using Alis.Extension.Graphic.Glfw.Enums;
using Alis.Extension.Graphic.Glfw.Test.Attributes;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>
    ///     Covers the managed wrappers on <see cref="GlfwNative" /> that convert native values
    ///     and route string arguments into the native library.
    /// </summary>
    public class GlfwNativeStaticContractCoverageTests
    {
        /// <summary>
        ///     Verifies the public P/Invoke library name matches the configured GLFW binary.
        /// </summary>
        [Fact]
        public void LibraryConstant_IsGlfw()
        {
            Assert.Equal("glfw", GlfwNative.Library);
        }

        /// <summary>
        ///     Verifies the version and timer wrappers return initialized values.
        /// </summary>
        [RequireGlfwFact]
        public void VersionAndTimer_WhenBootstrapReady_ReturnValidValues()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            Version version = GlfwNative.Version;
            Assert.True(version.Major >= 3);
            Assert.False(string.IsNullOrWhiteSpace(GlfwNative.VersionString));
            Assert.True(GlfwNative.TimerFrequency > 0);
            Assert.True(GlfwNative.TimerValue > 0);
            Assert.True(GlfwNative.Time >= 0);
        }

        /// <summary>
        ///     Verifies invalid window hints surface and clear native errors through the error wrapper.
        /// </summary>
        [RequireGlfwFact]
        public void InvalidWindowHint_ThenGetError_ReportsAndClearsNativeError()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            GlfwNative.GetError(out _);
            GlfwNative.WindowHintStringUTF8((Hint) 0xFFFF, "invalid-hint");
            ErrorCode code = GlfwNative.GetError(out string description);
            Assert.NotEqual(ErrorCode.None, code);
            Assert.False(string.IsNullOrWhiteSpace(description));
            Assert.Equal(ErrorCode.None, GlfwNative.GetError(out string clearedDescription));
            Assert.Null(clearedDescription);
        }

        /// <summary>
        ///     Verifies string-based mapping and extension queries handle empty and invalid input without throwing.
        /// </summary>
        [RequireGlfwFact]
        public void StringQueries_WithEmptyAndInvalidValues_DoNotThrow()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            Exception mappingException = Record.Exception(() =>
            {
                GlfwNative.UpdateGamepadMappings(string.Empty);
                GlfwNative.UpdateGamepadMappings("not-a-gamepad-mapping");
            });
            Exception queryException = Record.Exception(() =>
            {
                _ = GlfwNative.GetExtensionSupported(string.Empty);
                _ = GlfwNative.GetExtensionSupported("GL_ARB_multisample");
                _ = GlfwNative.GetProcAddress("glfwGetTime");
            });

            Assert.Null(mappingException);
            Assert.Null(queryException);
        }
    }
}
