using System;
using Alis.Extension.Graphic.Metal;
using Xunit;

namespace Alis.Extension.Graphic.Metal.Test
{
    /// <summary>
    ///     Covers the platform-specific status messages and unsupported-session contract of
    ///     <see cref="MetalGraphicsBackend" />.
    /// </summary>
    public class MetalGraphicsStatusCoverageTests
    {
        /// <summary>
        ///     Verifies status selects the macOS framework probe or the non-macOS message.
        /// </summary>
        [Fact]
        public void StatusMessage_MatchesCurrentPlatform()
        {
            MetalGraphicsBackend backend = MetalGraphicsBackend.EnsureRegistered();
            string status = backend.StatusMessage;

            if (OperatingSystem.IsMacOS())
            {
                Assert.Contains("Metal framework detected", status);
            }
            else
            {
                Assert.Equal("Metal is only available on macOS.", status);
            }

            NotSupportedException exception =
                Assert.Throws<NotSupportedException>(() => backend.CreateSession());
            Assert.Equal(status, exception.Message);
        }
    }
}
