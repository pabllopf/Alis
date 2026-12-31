using System;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.OpenGL;
using Xunit;

namespace Alis.Extension.Graphic.OpenGL.Test
{
    /// <summary>
    ///     Covers the session lifecycle and property contract of <see cref="OpenGlGraphicsSession" />.
    /// </summary>
    public class OpenGlGraphicsSessionCoverageTests
    {
        /// <summary>
        ///     Verifies null backend is rejected.
        /// </summary>
        [Fact]
        public void Constructor_WithNullBackend_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new OpenGlGraphicsSession(null));
        }

        /// <summary>
        ///     Verifies initial state, no-op calls before initialization and dispose reset.
        /// </summary>
        [Fact]
        public void BeforeInitialize_PropertiesAreNullAndOperationsAreNoOps()
        {
            OpenGlGraphicsBackend backend = OpenGlGraphicsBackend.EnsureRegistered();
            OpenGlGraphicsSession session = new OpenGlGraphicsSession(backend);

            Assert.Same(backend, session.Backend);
            Assert.Null(session.Platform);
            Assert.Null(session.Device);

            Exception makeCurrent = Record.Exception(() => session.MakeCurrent());
            Exception swapBuffers = Record.Exception(() => session.SwapBuffers());
            Assert.Null(makeCurrent);
            Assert.Null(swapBuffers);

            session.Dispose();
            session.Dispose();
            Assert.Null(session.Platform);
            Assert.Null(session.Device);
        }

        /// <summary>
        ///     Verifies dispose leaves the session reusable for state queries and repeated disposal.
        /// </summary>
        [Fact]
        public void Dispose_WhenNotInitialized_RemainsSafeForRepeatedCalls()
        {
            OpenGlGraphicsBackend backend = OpenGlGraphicsBackend.EnsureRegistered();
            OpenGlGraphicsSession session = new OpenGlGraphicsSession(backend);

            session.Dispose();
            Assert.Same(backend, session.Backend);
            Assert.Null(session.Platform);
            Assert.Null(session.Device);
            Assert.Null(Record.Exception(() => session.MakeCurrent()));
            Assert.Null(Record.Exception(() => session.SwapBuffers()));
        }
    }
}
