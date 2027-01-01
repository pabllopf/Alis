// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GlSpanExecutionCoverageTests.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Runtime.InteropServices;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Delegates;
using Alis.Core.Graphic.OpenGL.Enums;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     The gl span execution coverage tests class
    /// </summary>
    public class GlSpanExecutionCoverageTests
    {
        /// <summary>
        ///     The fake get integerv delegate
        /// </summary>
        private static readonly Gl.GetIntegerv FakeGetIntegervDelegate = FakeGetIntegerv;

        /// <summary>
        ///     The fake buffer data delegate
        /// </summary>
        private static readonly BufferData FakeBufferDataDelegate = FakeBufferData;

        /// <summary>
        ///     The fake uniform matrix 4fv delegate
        /// </summary>
        private static readonly UniformMatrix4FvDel FakeUniformMatrix4FvDelegate = FakeUniformMatrix4Fv;

        /// <summary>
        ///     The fake uniform matrix 3fv delegate
        /// </summary>
        private static readonly UniformMatrix3FvDel FakeUniformMatrix3FvDelegate = FakeUniformMatrix3Fv;

        /// <summary>
        ///     The fake shader source delegate
        /// </summary>
        private static readonly ShaderSourceDel FakeShaderSourceDelegate = FakeShaderSource;

        /// <summary>
        ///     The captured buffer size
        /// </summary>
        private static long _bufferSize;

        /// <summary>
        ///     The captured matrix 4 values
        /// </summary>
        private static float[] _matrix4;

        /// <summary>
        ///     The captured matrix 3 values
        /// </summary>
        private static float[] _matrix3;

        /// <summary>
        ///     The captured shader source
        /// </summary>
        private static string _shaderSource;

        /// <summary>
        ///     Fills the queried values
        /// </summary>
        /// <param name="pname">The parameter name</param>
        /// <param name="data">The destination array</param>
        private static void FakeGetIntegerv(int pname, int[] data)
        {
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = pname + i;
            }
        }

        /// <summary>
        ///     Captures the uploaded buffer size
        /// </summary>
        /// <param name="target">The buffer target</param>
        /// <param name="size">The byte size</param>
        /// <param name="data">The data pointer</param>
        /// <param name="usage">The usage hint</param>
        private static void FakeBufferData(BufferTarget target, IntPtr size, IntPtr data, BufferUsageHint usage)
        {
            _bufferSize = size.ToInt64();
        }

        /// <summary>
        ///     Captures the uploaded 4x4 matrix values
        /// </summary>
        /// <param name="location">The uniform location</param>
        /// <param name="count">The matrix count</param>
        /// <param name="transpose">Whether to transpose</param>
        /// <param name="value">The matrix values</param>
        private static void FakeUniformMatrix4Fv(int location, int count, bool transpose, float[] value)
        {
            _matrix4 = (float[]) value.Clone();
        }

        /// <summary>
        ///     Captures the uploaded 3x3 matrix values
        /// </summary>
        /// <param name="location">The uniform location</param>
        /// <param name="count">The matrix count</param>
        /// <param name="transpose">Whether to transpose</param>
        /// <param name="value">The matrix values</param>
        private static void FakeUniformMatrix3Fv(int location, int count, bool transpose, float[] value)
        {
            _matrix3 = (float[]) value.Clone();
        }

        /// <summary>
        ///     Captures the uploaded shader source
        /// </summary>
        /// <param name="shader">The shader handle</param>
        /// <param name="count">The source count</param>
        /// <param name="strings">The source strings</param>
        /// <param name="length">The source lengths</param>
        private static void FakeShaderSource(uint shader, int count, string[] strings, int[] length)
        {
            _shaderSource = strings[0];
        }

        /// <summary>
        ///     Resolves fake command pointers
        /// </summary>
        /// <param name="name">The command name</param>
        /// <returns>The function pointer</returns>
        private static IntPtr FakeProcAddress(string name)
        {
            switch (name)
            {
                case "glGetIntegerv": return Marshal.GetFunctionPointerForDelegate(FakeGetIntegervDelegate);
                case "glBufferData": return Marshal.GetFunctionPointerForDelegate(FakeBufferDataDelegate);
                case "glUniformMatrix4fv": return Marshal.GetFunctionPointerForDelegate(FakeUniformMatrix4FvDelegate);
                case "glUniformMatrix3fv": return Marshal.GetFunctionPointerForDelegate(FakeUniformMatrix3FvDelegate);
                case "glShaderSource": return Marshal.GetFunctionPointerForDelegate(FakeShaderSourceDelegate);
                default: return IntPtr.Zero;
            }
        }

        /// <summary>
        ///     Tests that get integerv span copies the queried values
        /// </summary>
        [Fact]
        public void GlGetIntegerv_Span_CopiesQueriedValues()
        {
            Gl.Initialize(FakeProcAddress);
            try
            {
                int[] values = new int[3];
                Gl.GlGetIntegerv(10, values.AsSpan());

                Assert.Equal(new[] { 10, 11, 12 }, values);
            }
            finally
            {
                Gl.Initialize(null);
            }
        }

        /// <summary>
        ///     Tests that buffer data span uploads the byte length
        /// </summary>
        [Fact]
        public void GlBufferDataSpan_UploadsByteLength()
        {
            _bufferSize = 0;
            Gl.Initialize(FakeProcAddress);
            try
            {
                Gl.GlBufferDataSpan(BufferTarget.ArrayBuffer, new float[4], BufferUsageHint.StaticDraw);

                Assert.Equal(16, _bufferSize);
            }
            finally
            {
                Gl.Initialize(null);
            }
        }

        /// <summary>
        ///     Tests that uniform matrix 4 fv span uploads the copied values
        /// </summary>
        [Fact]
        public void GlUniformMatrix4FvSpan_UploadsValues()
        {
            float[] values = new float[16];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = i;
            }

            Gl.Initialize(FakeProcAddress);
            try
            {
                Gl.GlUniformMatrix4FvSpan(5, 1, false, values.AsSpan());

                Assert.Equal(values, _matrix4);
            }
            finally
            {
                Gl.Initialize(null);
            }
        }

        /// <summary>
        ///     Tests that uniform matrix 3 fv span uploads the copied values
        /// </summary>
        [Fact]
        public void GlUniformMatrix3FvSpan_UploadsValues()
        {
            float[] values = new float[9];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = i;
            }

            Gl.Initialize(FakeProcAddress);
            try
            {
                Gl.GlUniformMatrix3FvSpan(6, 1, false, values.AsSpan());

                Assert.Equal(values, _matrix3.AsSpan(0, values.Length).ToArray());
            }
            finally
            {
                Gl.Initialize(null);
            }
        }

        /// <summary>
        ///     Tests that shader source adapts to WebGL mode when enabled
        /// </summary>
        [Fact]
        public void ShaderSource_WithWebGLMode_AdaptsSource()
        {
            bool previous = Gl.WebGLMode;
            Gl.WebGLMode = true;
            Gl.Initialize(FakeProcAddress);
            try
            {
                Gl.ShaderSource(1, "#version 330 core\nvoid main() { }");

                Assert.StartsWith("#version 300 es\nprecision highp float;", _shaderSource);
            }
            finally
            {
                Gl.Initialize(null);
                Gl.WebGLMode = previous;
            }
        }
    }
}
