using System;
using Alis.Core.Graphic.Backends;
using Xunit;

namespace Alis.Extension.Graphic.OpenGL.Test
{
    /// <summary>
    ///     Covers session factory isolation and repeated lifecycle safety for <see cref="OpenGlGraphicsSession" />.
    /// </summary>
    public class OpenGlGraphicsSessionContractTests
    {
        /// <summary>
        ///     Verifies each backend session is independent while sharing the owning backend instance.
        /// </summary>
        [Fact]
        public void ShouldCreateIndependentSessionsSharingBackendMetadata()
        {
            OpenGlGraphicsBackend backend = OpenGlGraphicsBackend.EnsureRegistered();
            using IGraphicsSession first = backend.CreateSession();
            using IGraphicsSession second = backend.CreateSession();

            Assert.NotSame(first, second);
            Assert.Same(backend, first.Backend);
            Assert.Same(backend, second.Backend);
            Assert.Null(first.Platform);
            Assert.Null(first.Device);
            Assert.Null(second.Platform);
            Assert.Null(second.Device);
        }

        /// <summary>
        ///     Verifies repeated dispose cycles leave runtime state null and no-op operations safe.
        /// </summary>
        [Fact]
        public void ShouldKeepOperationsSafeAcrossRepeatedDisposeCycles()
        {
            OpenGlGraphicsBackend backend = OpenGlGraphicsBackend.EnsureRegistered();
            OpenGlGraphicsSession session = new OpenGlGraphicsSession(backend);

            for (int i = 0; i < 3; i++)
            {
                session.Dispose();
                session.MakeCurrent();
                session.SwapBuffers();

                Assert.Same(backend, session.Backend);
                Assert.Null(session.Platform);
                Assert.Null(session.Device);
            }
        }
    }
}
