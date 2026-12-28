//  --------------------------------------------------------------------------
//  File:GlWebGLModeTests.cs
//  Tests for desktop-to-WebGL2 shader source adaptation used by browser builds
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Core.Graphic.OpenGL;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Verifies that <see cref="Gl.AdaptShaderForWebGL" /> rewrites desktop GLSL
    ///     shaders into GLSL ES 3.00 accepted by WebGL2.
    /// </summary>
    public class GlWebGLModeTests
    {
        /// <summary>Leading newlines before #version are removed and precision is injected.</summary>
        [Fact]
        public void AdaptShaderForWebGL_MovesVersionToFirstLineAndAddsPrecision()
        {
            string source = @"
            #version 330 core
            layout (location = 0) in vec2 aPos;
            out vec4 vColor;
            void main() { gl_Position = vec4(aPos, 0.0, 1.0); }";

            string adapted = Gl.AdaptShaderForWebGL(source);

            Assert.StartsWith("#version 300 es\nprecision highp float;\nprecision highp int;\n", adapted);
            Assert.DoesNotContain("#version 330", adapted);
            Assert.Contains("layout (location = 0) in vec2 aPos;", adapted);
        }

        /// <summary>Shaders that already declare a precision qualifier keep their declaration.</summary>
        [Fact]
        public void AdaptShaderForWebGL_KeepsExistingPrecisionDeclaration()
        {
            string source = "#version 330 core\nprecision mediump float;\nin vec2 vUv;\nout vec4 o;\nvoid main() { o = texture(uImage, vUv); }";

            string adapted = Gl.AdaptShaderForWebGL(source);

            Assert.StartsWith("#version 300 es\nprecision mediump float;\n", adapted);
            Assert.Equal(1, CountOccurrences(adapted, "precision mediump float"));
            Assert.DoesNotContain("precision highp float", adapted);
        }

        /// <summary>GLSL 150 shaders are upgraded to ES 3.00 as well.</summary>
        [Fact]
        public void AdaptShaderForWebGL_ConvertsGlsl150Version()
        {
            string adapted = Gl.AdaptShaderForWebGL("#version 150 core\nvoid main() { }");

            Assert.StartsWith("#version 300 es\n", adapted);
            Assert.Contains("precision highp float;", adapted);
        }

        /// <summary>Shaders without a version directive still receive precision qualifiers.</summary>
        [Fact]
        public void AdaptShaderForWebGL_SourceWithoutVersionGetsPrecision()
        {
            string adapted = Gl.AdaptShaderForWebGL("in vec2 aPos;\nvoid main() { }");

            Assert.StartsWith("precision highp float;\nprecision highp int;\n", adapted);
            Assert.Contains("in vec2 aPos;", adapted);
        }

        /// <summary>Null/empty input is returned unchanged.</summary>
        [Fact]
        public void AdaptShaderForWebGL_NullOrEmptyReturnsInput()
        {
            Assert.Null(Gl.AdaptShaderForWebGL(null));
            Assert.Equal(string.Empty, Gl.AdaptShaderForWebGL(string.Empty));
        }

        /// <summary>
        /// Counts the occurrences using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="value">The value</param>
        /// <returns>The count</returns>
        private static int CountOccurrences(string text, string value)
        {
            int count = 0;
            int index = 0;
            while ((index = text.IndexOf(value, index, System.StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += value.Length;
            }

            return count;
        }
    }
}
