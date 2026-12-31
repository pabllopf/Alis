using System;
using Alis.Core.Graphic.Backends;
using Alis.Extension.Graphic.Direct3D;
using Xunit;

namespace Alis.Extension.Graphic.Direct3D.Test
{
    /// <summary>
    ///     Additional contract coverage for <see cref="Direct3DGraphicsBackend" /> metadata,
    ///     registration idempotency and session failure behavior.
    /// </summary>
    public class Direct3DGraphicsBackendContractCoverageTests
    {
        /// <summary>
        ///     Verifies repeated registration returns the same singleton and registry entry.
        /// </summary>
        [Fact]
        public void EnsureRegistered_IsIdempotentAndRegistersSameInstance()
        {
            Direct3DGraphicsBackend first = Direct3DGraphicsBackend.EnsureRegistered();
            Direct3DGraphicsBackend second = Direct3DGraphicsBackend.EnsureRegistered();

            Assert.Same(first, second);
            Assert.Same(first, GraphicsBackendRegistry.Find(Direct3DGraphicsBackend.BackendId));
            Assert.Equal("direct3d11", Direct3DGraphicsBackend.BackendId);
        }

        /// <summary>
        ///     Verifies descriptor metadata, availability and unsupported session error message.
        /// </summary>
        [Fact]
        public void MetadataAndCreateSession_DescribeUnsupportedWindowsBackend()
        {
            Direct3DGraphicsBackend backend = Direct3DGraphicsBackend.EnsureRegistered();

            Assert.Equal("Direct3D 11", backend.DisplayName);
            Assert.Equal(GraphicsBackendKind.Direct3D11, backend.Kind);
            Assert.Equal("Optional Direct3D 11 backend module (Windows native runtime probe).", backend.Description);
            Assert.False(backend.IsAvailable);
            Assert.Equal(30, backend.Priority);
            Assert.False(string.IsNullOrWhiteSpace(backend.StatusMessage));
            NotSupportedException exception = Assert.Throws<NotSupportedException>(() => backend.CreateSession());
            Assert.Equal(backend.StatusMessage, exception.Message);
        }
    }
}
