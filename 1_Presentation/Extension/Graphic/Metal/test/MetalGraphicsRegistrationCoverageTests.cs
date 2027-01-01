using System;
using Alis.Core.Graphic.Backends;
using Alis.Extension.Graphic.Metal;
using Xunit;

namespace Alis.Extension.Graphic.Metal.Test
{
    /// <summary>
    ///     Covers repeated registration of <see cref="MetalGraphicsBackend" />.
    /// </summary>
    public class MetalGraphicsRegistrationCoverageTests
    {
        /// <summary>
        ///     Verifies repeated registration returns the same backend instance and keeps the registry entry.
        /// </summary>
        [Fact]
        public void ShouldReturnSameInstanceWhenRegisteredRepeatedly()
        {
            MetalGraphicsBackend first = MetalGraphicsBackend.EnsureRegistered();
            MetalGraphicsBackend second = MetalGraphicsBackend.EnsureRegistered();

            Assert.Same(first, second);
            Assert.Same(first, GraphicsBackendRegistry.Find(MetalGraphicsBackend.BackendId));
        }
    }
}
