using System;
using Alis.Extension.Graphic.OpenGL;
using Xunit;

namespace Alis.Extension.Graphic.OpenGL.Test
{
    /// <summary>
    ///     Covers the device identity and zero-handle no-op delete contracts that do not require
    ///     an active OpenGL context.
    /// </summary>
    public class OpenGlGraphicsDeviceNoOpContractTests
    {
        /// <summary>
        ///     Verifies the neutral graphics device reports the OpenGL API identifier.
        /// </summary>
        [Fact]
        public void ApiName_ReturnsOpenGl()
        {
            OpenGlGraphicsDevice device = new OpenGlGraphicsDevice();

            Assert.Equal("OpenGL", device.ApiName);
        }

        /// <summary>
        ///     Verifies deleting zero shader or program handles is a safe no-op.
        /// </summary>
        [Fact]
        public void DeleteShaderAndProgram_WithZeroHandles_DoNotThrow()
        {
            OpenGlGraphicsDevice device = new OpenGlGraphicsDevice();

            Exception shaderException = Record.Exception(() => device.DeleteShader(0));
            Exception programException = Record.Exception(() => device.DeleteProgram(0));

            Assert.Null(shaderException);
            Assert.Null(programException);
        }

        /// <summary>
        ///     Verifies deleting zero vertex array or buffer handles is a safe no-op.
        /// </summary>
        [Fact]
        public void DeleteVertexArrayAndBuffer_WithZeroHandles_DoNotThrow()
        {
            OpenGlGraphicsDevice device = new OpenGlGraphicsDevice();

            Exception vertexArrayException = Record.Exception(() => device.DeleteVertexArray(0));
            Exception bufferException = Record.Exception(() => device.DeleteBuffer(0));

            Assert.Null(vertexArrayException);
            Assert.Null(bufferException);
        }

        /// <summary>
        ///     Verifies deleting a zero texture handle is a safe no-op.
        /// </summary>
        [Fact]
        public void DeleteTexture_WithZeroHandle_DoesNotThrow()
        {
            OpenGlGraphicsDevice device = new OpenGlGraphicsDevice();

            Exception exception = Record.Exception(() => device.DeleteTexture(0));

            Assert.Null(exception);
        }
    }
}
