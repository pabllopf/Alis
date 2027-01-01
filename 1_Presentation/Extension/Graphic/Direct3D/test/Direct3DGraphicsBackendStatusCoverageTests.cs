using System;
using Alis.Core.Graphic.Backends;
using Alis.Extension.Graphic.Direct3D;
using Xunit;

namespace Alis.Extension.Graphic.Direct3D.Test
{
    /// <summary>
    ///     Covers platform-specific status messaging and stable registry state for
    ///     <see cref="Direct3DGraphicsBackend" />.
    /// </summary>
    public class Direct3DGraphicsBackendStatusCoverageTests
    {
        /// <summary>
        ///     Verifies the status message matches the non-Windows contract or the Windows runtime probe outcomes.
        /// </summary>
        [Fact]
        public void StatusMessage_MatchesPlatformAndRuntimeProbeContract()
        {
            Direct3DGraphicsBackend backend = Direct3DGraphicsBackend.EnsureRegistered();
            string status = backend.StatusMessage;

            if (!OperatingSystem.IsWindows())
            {
                Assert.Equal("Direct3D is only available on Windows.", status);
                return;
            }

            Assert.True(
                status == "Direct3D runtime detected, but the Direct3D renderer is not included in this module yet." ||
                status == "d3d11.dll / d3d12.dll was not found.",
                status);
        }

        /// <summary>
        ///     Verifies session creation always reports not supported with the current status message.
        /// </summary>
        [Fact]
        public void CreateSession_ReportsNotSupportedWithCurrentStatusMessage()
        {
            Direct3DGraphicsBackend backend = Direct3DGraphicsBackend.EnsureRegistered();
            string expectedMessage = backend.StatusMessage;

            NotSupportedException exception = Assert.Throws<NotSupportedException>(() => backend.CreateSession());

            Assert.Equal(expectedMessage, exception.Message);
            Assert.NotNull(GraphicsBackendRegistry.Find(Direct3DGraphicsBackend.BackendId));
        }
    }
}
