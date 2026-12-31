using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Delegates;
using Alis.Core.Graphic.OpenGL.Enums;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Core.Graphic.Test.Ui
{
    /// <summary>
    ///     Exercises the OpenGL render pipeline, image batching and shader error branches of
    ///     <see cref="UiRenderer" /> using fake OpenGL function pointers.
    /// </summary>
    public class UiRendererOpenGlCoverageTests
    {
        private static readonly CreateShader CreateShaderDelegate = FakeCreateShader;
        private static readonly CreateProgram CreateProgramDelegate = FakeCreateProgram;
        private static readonly GetUniformLocation GetUniformLocationDelegate = FakeGetUniformLocation;
        private static readonly GenTextures GenTexturesDelegate = FakeGenTextures;
        private static readonly GenBuffers GenBuffersDelegate = FakeGenBuffers;
        private static readonly GenVertexArrays GenVertexArraysDelegate = FakeGenVertexArrays;
        private static readonly ShaderSourceDel ShaderSourceDelegate = FakeShaderSource;
        private static readonly VertexAttribPointerDel VertexAttribPointerDelegate = FakeVertexAttribPointer;
        private static readonly EnableVertexAttribArrayDel EnableVertexAttribArrayDelegate = FakeEnableVertexAttribArray;
        private static readonly BufferData BufferDataDelegate = FakeBufferData;
        private static readonly TexImage2D TexImage2DDelegate = FakeTexImage2D;
        private static readonly TexParameteri TexParameteriDelegate = FakeTexParameteri;
        private static readonly BindTexture BindTextureDelegate = FakeBindTexture;
        private static readonly BindBuffer BindBufferDelegate = FakeBindBuffer;
        private static readonly BindVertexArray BindVertexArrayDelegate = FakeBindVertexArray;
        private static readonly UseProgram UseProgramDelegate = FakeUseProgram;
        private static readonly Uniform2F Uniform2FDelegate = FakeUniform2F;
        private static readonly Uniform1I Uniform1IDelegate = FakeUniform1I;
        private static readonly Enable EnableDelegate = FakeEnable;
        private static readonly Disable DisableDelegate = FakeDisable;
        private static readonly BlendFunc BlendFuncDelegate = FakeBlendFunc;
        private static readonly Gl.ActiveTexture ActiveTextureDelegate = FakeActiveTexture;
        private static readonly DrawArrays DrawArraysDelegate = FakeDrawArrays;
        private static readonly CompileShader CompileShaderDelegate = FakeCompileShader;
        private static readonly AttachShader AttachShaderDelegate = FakeAttachShader;
        private static readonly LinkProgram LinkProgramDelegate = FakeLinkProgram;
        private static readonly DeleteShader DeleteShaderDelegate = FakeDeleteShader;
        private static readonly GetShaderiv GetShaderivDelegate = FakeGetShaderiv;
        private static readonly GetProgramiv GetProgramivDelegate = FakeGetProgramiv;
        private static readonly GetShaderInfoLogDel GetShaderInfoLogDelegate = FakeGetShaderInfoLog;
        private static readonly GetProgramInfoLogDel GetProgramInfoLogDelegate = FakeGetProgramInfoLog;

        private static int _compileStatus = 1;
        private static int _linkStatus = 1;
        private static int _nextTextureId = 20;

        private static uint FakeCreateShader(ShaderType shaderType) => 1;
        private static uint FakeCreateProgram() => 2;
        private static int FakeGetUniformLocation(uint program, string name) => 5;

        private static void FakeGenTextures(int n, uint[] textures)
        {
            if (textures.Length > 0)
            {
                textures[0] = (uint) _nextTextureId++;
            }
        }

        private static void FakeGenBuffers(int n, uint[] buffers)
        {
            if (buffers.Length > 0)
            {
                buffers[0] = 7;
            }
        }

        private static void FakeGenVertexArrays(int n, uint[] arrays)
        {
            if (arrays.Length > 0)
            {
                arrays[0] = 9;
            }
        }

        private static void FakeShaderSource(uint shader, int count, string[] strings, int[] length)
        {
        }

        private static void FakeVertexAttribPointer(uint index, int size, VertexAttribPointerType type,
            bool normalized, int stride, IntPtr pointer)
        {
        }

        private static void FakeEnableVertexAttribArray(uint index)
        {
        }

        private static void FakeBufferData(BufferTarget target, IntPtr size, IntPtr data, BufferUsageHint usage)
        {
        }

        private static void FakeTexImage2D(TextureTarget target, int level, PixelInternalFormat internalFormat,
            int width, int height, int border, PixelFormat format, PixelType type, IntPtr data)
        {
        }

        private static void FakeTexParameteri(TextureTarget target, TextureParameterName pname, TextureParameter param)
        {
        }

        private static void FakeBindTexture(TextureTarget target, uint texture)
        {
        }

        private static void FakeBindBuffer(BufferTarget target, uint buffer)
        {
        }

        private static void FakeBindVertexArray(uint array)
        {
        }

        private static void FakeUseProgram(uint program)
        {
        }

        private static void FakeUniform2F(int location, float v0, float v1)
        {
        }

        private static void FakeUniform1I(int location, int v0)
        {
        }

        private static void FakeEnable(EnableCap cap)
        {
        }

        private static void FakeDisable(EnableCap cap)
        {
        }

        private static void FakeBlendFunc(BlendingFactorSrc sfactor, BlendingFactorDest dfactor)
        {
        }

        private static void FakeActiveTexture(TextureUnit texture)
        {
        }

        private static void FakeDrawArrays(PrimitiveType mode, int first, int count)
        {
        }

        private static void FakeCompileShader(uint shader)
        {
        }

        private static void FakeAttachShader(uint program, uint shader)
        {
        }

        private static void FakeLinkProgram(uint program)
        {
        }

        private static void FakeDeleteShader(uint shader)
        {
        }

        private static void FakeGetShaderiv(uint shader, ShaderParameter pname, int[] @params)
        {
            @params[0] = pname == ShaderParameter.CompileStatus ? _compileStatus : 0;
        }

        private static void FakeGetProgramiv(uint program, ProgramParameter pname, int[] @params)
        {
            @params[0] = pname == ProgramParameter.LinkStatus ? _linkStatus : 0;
        }

        private static void FakeGetShaderInfoLog(uint shader, int maxLength, int[] length, StringBuilder infoLog)
        {
        }

        private static void FakeGetProgramInfoLog(uint program, int maxLength, int[] length, StringBuilder infoLog)
        {
        }

        private static IntPtr FakeProcAddress(string name)
        {
            switch (name)
            {
                case "glCreateShader": return Marshal.GetFunctionPointerForDelegate(CreateShaderDelegate);
                case "glCreateProgram": return Marshal.GetFunctionPointerForDelegate(CreateProgramDelegate);
                case "glGetUniformLocation": return Marshal.GetFunctionPointerForDelegate(GetUniformLocationDelegate);
                case "glGenTextures": return Marshal.GetFunctionPointerForDelegate(GenTexturesDelegate);
                case "glGenBuffers": return Marshal.GetFunctionPointerForDelegate(GenBuffersDelegate);
                case "glGenVertexArrays": return Marshal.GetFunctionPointerForDelegate(GenVertexArraysDelegate);
                case "glShaderSource": return Marshal.GetFunctionPointerForDelegate(ShaderSourceDelegate);
                case "glVertexAttribPointer": return Marshal.GetFunctionPointerForDelegate(VertexAttribPointerDelegate);
                case "glEnableVertexAttribArray": return Marshal.GetFunctionPointerForDelegate(EnableVertexAttribArrayDelegate);
                case "glBufferData": return Marshal.GetFunctionPointerForDelegate(BufferDataDelegate);
                case "glTexImage2D": return Marshal.GetFunctionPointerForDelegate(TexImage2DDelegate);
                case "glTexParameteri": return Marshal.GetFunctionPointerForDelegate(TexParameteriDelegate);
                case "glBindTexture": return Marshal.GetFunctionPointerForDelegate(BindTextureDelegate);
                case "glBindBuffer": return Marshal.GetFunctionPointerForDelegate(BindBufferDelegate);
                case "glBindVertexArray": return Marshal.GetFunctionPointerForDelegate(BindVertexArrayDelegate);
                case "glUseProgram": return Marshal.GetFunctionPointerForDelegate(UseProgramDelegate);
                case "glUniform2f": return Marshal.GetFunctionPointerForDelegate(Uniform2FDelegate);
                case "glUniform1i": return Marshal.GetFunctionPointerForDelegate(Uniform1IDelegate);
                case "glEnable": return Marshal.GetFunctionPointerForDelegate(EnableDelegate);
                case "glDisable": return Marshal.GetFunctionPointerForDelegate(DisableDelegate);
                case "glBlendFunc": return Marshal.GetFunctionPointerForDelegate(BlendFuncDelegate);
                case "glActiveTexture": return Marshal.GetFunctionPointerForDelegate(ActiveTextureDelegate);
                case "glDrawArrays": return Marshal.GetFunctionPointerForDelegate(DrawArraysDelegate);
                case "glCompileShader": return Marshal.GetFunctionPointerForDelegate(CompileShaderDelegate);
                case "glAttachShader": return Marshal.GetFunctionPointerForDelegate(AttachShaderDelegate);
                case "glLinkProgram": return Marshal.GetFunctionPointerForDelegate(LinkProgramDelegate);
                case "glDeleteShader": return Marshal.GetFunctionPointerForDelegate(DeleteShaderDelegate);
                case "glGetShaderiv": return Marshal.GetFunctionPointerForDelegate(GetShaderivDelegate);
                case "glGetProgramiv": return Marshal.GetFunctionPointerForDelegate(GetProgramivDelegate);
                case "glGetShaderInfoLog": return Marshal.GetFunctionPointerForDelegate(GetShaderInfoLogDelegate);
                case "glGetProgramInfoLog": return Marshal.GetFunctionPointerForDelegate(GetProgramInfoLogDelegate);
                default: return IntPtr.Zero;
            }
        }

        private static Image CreateImage(int width, int height) =>
            Image.FromRgba(width, height, new byte[width * height * 4]);

        /// <summary>
        ///     Verifies rendering executes initialization, solid, image layer and text GL calls
        ///     and covers empty-layer and cached-texture combinations.
        /// </summary>
        [Fact]
        public void Render_WithAllCommandTypes_ExecutesOpenGlPipelineAndImageGrouping()
        {
            _compileStatus = 1;
            _linkStatus = 1;
            Gl.Initialize(FakeProcAddress);
            try
            {
                Image first = CreateImage(4, 4);
                Image second = CreateImage(2, 2);
                UiBatch batch = new UiBatch();
                batch.BackgroundImage(first, 0f, 0f, 100f, 100f);
                batch.BackgroundImage(first, 10f, 10f, 100f, 100f);
                batch.BackgroundImage(second, 20f, 20f, 100f, 100f);
                batch.Rect(1f, 2f, 30f, 40f, Color.White);
                batch.Line(0f, 0f, 10f, 10f, 2f, Color.Red);
                batch.Image(first, 0f, 0f, 16f, 16f);
                batch.Image(second, 5f, 5f, 16f, 16f);
                batch.Text("A \u0001", 5f, 6f, Color.Green, 1f, UiTextAlign.Left, true);

                UiRenderer.Render(batch, 640, 360);

                Assert.Equal(1, UiRenderer.LastRectCount);
                Assert.Equal(1, UiRenderer.LastLineCount);
                Assert.Equal(1, UiRenderer.LastTextCount);
                Assert.Equal(5, UiRenderer.LastImageCount);
                Assert.Equal(0, batch.Count);

                UiBatch imagesOnly = new UiBatch();
                imagesOnly.Image(first, 0f, 0f, 16f, 16f);
                UiRenderer.Render(imagesOnly, 640, 360);
                Assert.Equal(0, UiRenderer.LastRectCount);
                Assert.Equal(0, UiRenderer.LastLineCount);
                Assert.Equal(0, UiRenderer.LastTextCount);
                Assert.Equal(1, UiRenderer.LastImageCount);
                Assert.Equal(0, imagesOnly.Count);

                UiBatch textOnly = new UiBatch();
                textOnly.Text("B", 1f, 2f, Color.White, 1f, UiTextAlign.Left, false);
                UiRenderer.Render(textOnly, 640, 360);
                Assert.Equal(0, UiRenderer.LastRectCount);
                Assert.Equal(0, UiRenderer.LastLineCount);
                Assert.Equal(1, UiRenderer.LastTextCount);
                Assert.Equal(0, UiRenderer.LastImageCount);
                Assert.Equal(0, textOnly.Count);
            }
            finally
            {
                Gl.Initialize(null);
            }
        }

        /// <summary>
        ///     Verifies shader compile and program link failures take the diagnostic logging branches.
        /// </summary>
        [Fact]
        public void Render_WhenShaderCompileAndProgramLinkFail_LogsErrorsAndClearsBatch()
        {
            _compileStatus = 0;
            _linkStatus = 0;
            Gl.Initialize(FakeProcAddress);
            try
            {
                UiBatch batch = new UiBatch();
                batch.Rect(0f, 0f, 10f, 10f, Color.White);

                Exception exception = Record.Exception(() => UiRenderer.Render(batch, 320, 200));

                Assert.Null(exception);
                Assert.Equal(0, batch.Count);
                Assert.Equal(1, UiRenderer.LastRectCount);
            }
            finally
            {
                _compileStatus = 1;
                _linkStatus = 1;
                Gl.Initialize(null);
            }
        }

        /// <summary>
        ///     Verifies a non-positive viewport height records command counts and clears the batch.
        /// </summary>
        [Fact]
        public void Render_WithInvalidViewportHeight_ClearsBatchAndRecordsCounts()
        {
            UiBatch batch = new UiBatch();
            batch.Rect(0f, 0f, 10f, 10f, Color.White);
            batch.Line(0f, 0f, 10f, 0f, 1f, Color.White);
            batch.Text("A", 0f, 0f, Color.White);

            UiRenderer.Render(batch, 640, 0);

            Assert.Equal(1, UiRenderer.LastRectCount);
            Assert.Equal(1, UiRenderer.LastLineCount);
            Assert.Equal(1, UiRenderer.LastTextCount);
            Assert.Equal(0, UiRenderer.LastImageCount);
            Assert.Equal(0, batch.Count);
        }

        /// <summary>
        ///     Verifies spaces emit no glyph geometry.
        /// </summary>
        [Fact]
        public void BuildVertexData_Spaces_EmitsNoTextVertices()
        {
            UiBatch batch = new UiBatch();
            batch.Text("   ", 0f, 0f, Color.White, 1f, UiTextAlign.Left, false);

            UiRenderer.BuildVertexData(batch, out float[] solid, out float[] text);

            Assert.Empty(solid);
            Assert.Empty(text);
        }
    }
}
