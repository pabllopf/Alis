using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Delegates;
using Alis.Core.Graphic.OpenGL.Enums;
using Xunit;

namespace Alis.Core.Graphic.Test.Effects
{
    /// <summary>
    ///     Exercises the OpenGL render passes, buffer growth and shader diagnostic branches of
    ///     <see cref="WorldEffectsRenderer" /> using fake OpenGL function pointers.
    /// </summary>
    public class WorldEffectsRendererOpenGlCoverageTests
    {
        private static readonly CreateShader CreateShaderDelegate = FakeCreateShader;
        private static readonly CreateProgram CreateProgramDelegate = FakeCreateProgram;
        private static readonly GetUniformLocation GetUniformLocationDelegate = FakeGetUniformLocation;
        private static readonly GenVertexArrays GenVertexArraysDelegate = FakeGenVertexArrays;
        private static readonly GenBuffers GenBuffersDelegate = FakeGenBuffers;
        private static readonly ShaderSourceDel ShaderSourceDelegate = FakeShaderSource;
        private static readonly CompileShader CompileShaderDelegate = FakeCompileShader;
        private static readonly GetShaderiv GetShaderivDelegate = FakeGetShaderiv;
        private static readonly GetShaderInfoLogDel GetShaderInfoLogDelegate = FakeGetShaderInfoLog;
        private static readonly DeleteShader DeleteShaderDelegate = FakeDeleteShader;
        private static readonly AttachShader AttachShaderDelegate = FakeAttachShader;
        private static readonly LinkProgram LinkProgramDelegate = FakeLinkProgram;
        private static readonly GetProgramiv GetProgramivDelegate = FakeGetProgramiv;
        private static readonly GetProgramInfoLogDel GetProgramInfoLogDelegate = FakeGetProgramInfoLog;
        private static readonly BindVertexArray BindVertexArrayDelegate = FakeBindVertexArray;
        private static readonly BindBuffer BindBufferDelegate = FakeBindBuffer;
        private static readonly VertexAttribPointerDel VertexAttribPointerDelegate = FakeVertexAttribPointer;
        private static readonly EnableVertexAttribArrayDel EnableVertexAttribArrayDelegate = FakeEnableVertexAttribArray;
        private static readonly Enable EnableDelegate = FakeEnable;
        private static readonly Disable DisableDelegate = FakeDisable;
        private static readonly BlendFunc BlendFuncDelegate = FakeBlendFunc;
        private static readonly UseProgram UseProgramDelegate = FakeUseProgram;
        private static readonly Uniform1F Uniform1FDelegate = FakeUniform1F;
        private static readonly BufferData BufferDataDelegate = FakeBufferData;
        private static readonly DrawArrays DrawArraysDelegate = FakeDrawArrays;

        private static int _compileStatus = 1;
        private static int _linkStatus = 1;
        private static readonly List<int> DrawCounts = new List<int>();
        private static float _lastContrast;

        private static uint FakeCreateShader(ShaderType shaderType) => 1;
        private static uint FakeCreateProgram() => 2;
        private static int FakeGetUniformLocation(uint program, string name) => 5;

        private static void FakeGenVertexArrays(int n, uint[] arrays)
        {
            if (arrays.Length > 0)
            {
                arrays[0] = 9;
            }
        }

        private static void FakeGenBuffers(int n, uint[] buffers)
        {
            if (buffers.Length > 0)
            {
                buffers[0] = 7;
            }
        }

        private static void FakeShaderSource(uint shader, int count, string[] strings, int[] length)
        {
        }

        private static void FakeCompileShader(uint shader)
        {
        }

        private static void FakeGetShaderiv(uint shader, ShaderParameter pname, int[] @params)
        {
            @params[0] = pname == ShaderParameter.CompileStatus ? _compileStatus : 0;
        }

        private static void FakeGetShaderInfoLog(uint shader, int maxLength, int[] length, StringBuilder infoLog)
        {
        }

        private static void FakeDeleteShader(uint shader)
        {
        }

        private static void FakeAttachShader(uint program, uint shader)
        {
        }

        private static void FakeLinkProgram(uint program)
        {
        }

        private static void FakeGetProgramiv(uint program, ProgramParameter pname, int[] @params)
        {
            @params[0] = pname == ProgramParameter.LinkStatus ? _linkStatus : 0;
        }

        private static void FakeGetProgramInfoLog(uint program, int maxLength, int[] length, StringBuilder infoLog)
        {
        }

        private static void FakeBindVertexArray(uint array)
        {
        }

        private static void FakeBindBuffer(BufferTarget target, uint buffer)
        {
        }

        private static void FakeVertexAttribPointer(uint index, int size, VertexAttribPointerType type,
            bool normalized, int stride, IntPtr pointer)
        {
        }

        private static void FakeEnableVertexAttribArray(uint index)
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

        private static void FakeUseProgram(uint program)
        {
        }

        private static void FakeUniform1F(int location, float v0)
        {
            _lastContrast = v0;
        }

        private static void FakeBufferData(BufferTarget target, IntPtr size, IntPtr data, BufferUsageHint usage)
        {
        }

        private static void FakeDrawArrays(PrimitiveType mode, int first, int count)
        {
            DrawCounts.Add(count);
        }

        private static IntPtr FakeProcAddress(string name)
        {
            switch (name)
            {
                case "glCreateShader": return Marshal.GetFunctionPointerForDelegate(CreateShaderDelegate);
                case "glCreateProgram": return Marshal.GetFunctionPointerForDelegate(CreateProgramDelegate);
                case "glGetUniformLocation": return Marshal.GetFunctionPointerForDelegate(GetUniformLocationDelegate);
                case "glGenVertexArrays": return Marshal.GetFunctionPointerForDelegate(GenVertexArraysDelegate);
                case "glGenBuffers": return Marshal.GetFunctionPointerForDelegate(GenBuffersDelegate);
                case "glShaderSource": return Marshal.GetFunctionPointerForDelegate(ShaderSourceDelegate);
                case "glCompileShader": return Marshal.GetFunctionPointerForDelegate(CompileShaderDelegate);
                case "glGetShaderiv": return Marshal.GetFunctionPointerForDelegate(GetShaderivDelegate);
                case "glGetShaderInfoLog": return Marshal.GetFunctionPointerForDelegate(GetShaderInfoLogDelegate);
                case "glDeleteShader": return Marshal.GetFunctionPointerForDelegate(DeleteShaderDelegate);
                case "glAttachShader": return Marshal.GetFunctionPointerForDelegate(AttachShaderDelegate);
                case "glLinkProgram": return Marshal.GetFunctionPointerForDelegate(LinkProgramDelegate);
                case "glGetProgramiv": return Marshal.GetFunctionPointerForDelegate(GetProgramivDelegate);
                case "glGetProgramInfoLog": return Marshal.GetFunctionPointerForDelegate(GetProgramInfoLogDelegate);
                case "glBindVertexArray": return Marshal.GetFunctionPointerForDelegate(BindVertexArrayDelegate);
                case "glBindBuffer": return Marshal.GetFunctionPointerForDelegate(BindBufferDelegate);
                case "glVertexAttribPointer": return Marshal.GetFunctionPointerForDelegate(VertexAttribPointerDelegate);
                case "glEnableVertexAttribArray": return Marshal.GetFunctionPointerForDelegate(EnableVertexAttribArrayDelegate);
                case "glEnable": return Marshal.GetFunctionPointerForDelegate(EnableDelegate);
                case "glDisable": return Marshal.GetFunctionPointerForDelegate(DisableDelegate);
                case "glBlendFunc": return Marshal.GetFunctionPointerForDelegate(BlendFuncDelegate);
                case "glUseProgram": return Marshal.GetFunctionPointerForDelegate(UseProgramDelegate);
                case "glUniform1f": return Marshal.GetFunctionPointerForDelegate(Uniform1FDelegate);
                case "glBufferData": return Marshal.GetFunctionPointerForDelegate(BufferDataDelegate);
                case "glDrawArrays": return Marshal.GetFunctionPointerForDelegate(DrawArraysDelegate);
                default: return IntPtr.Zero;
            }
        }

        private static WorldEffectsBatch CreateLargeBatch()
        {
            WorldEffectsBatch batch = new WorldEffectsBatch();
            for (int i = 0; i < 70; i++)
            {
                batch.Shadow(new Vector2F(i, i), 1f, 1f);
            }

            for (int i = 0; i < 260; i++)
            {
                batch.Particle(new ParticleEffect
                {
                    Position = new Vector2F(i, i),
                    Size = 1f,
                    Stretch = 1f,
                    Color = new Color(255, 255, 255, 255),
                    Shape = ParticleShape.Soft,
                    Seed = 0.5f
                });
            }

            return batch;
        }

        /// <summary>
        ///     Verifies both render passes execute their OpenGL pipeline and grow staging buffers.
        /// </summary>
        [Fact]
        public void RenderShadowsAndParticles_WithFakeOpenGl_ExecutePipelineAndResize()
        {
            _compileStatus = 1;
            _linkStatus = 1;
            DrawCounts.Clear();
            _lastContrast = 0f;
            float previousContrast = WorldEffectsRenderer.GlobalContrast;
            WorldEffectsRenderer.GlobalContrast = 1.4f;
            Gl.Initialize(FakeProcAddress);
            try
            {
                WorldEffectsBatch batch = CreateLargeBatch();
                Vector2F camera = new Vector2F(1f, 2f);
                Vector2F resolution = new Vector2F(640f, 360f);

                WorldEffectsRenderer.RenderShadows(batch, camera, resolution, 32f);
                WorldEffectsRenderer.RenderParticles(batch, camera, resolution, 32f);

                Assert.Equal(new[] { 70 * 6, 260 * 6 }, DrawCounts);
                Assert.Equal(1.4f, _lastContrast, 4);
            }
            finally
            {
                WorldEffectsRenderer.GlobalContrast = previousContrast;
                Gl.Initialize(null);
            }
        }

        /// <summary>
        ///     Verifies shader compile and program link failures take the diagnostic logging branches.
        /// </summary>
        [Fact]
        public void Render_WhenShaderCompileAndLinkFail_LogsErrorsWithoutThrowing()
        {
            _compileStatus = 0;
            _linkStatus = 0;
            DrawCounts.Clear();
            Gl.Initialize(FakeProcAddress);
            try
            {
                WorldEffectsBatch batch = new WorldEffectsBatch();
                batch.Shadow(new Vector2F(0f, 0f), 2f, 2f);
                batch.Particle(new ParticleEffect
                {
                    Position = new Vector2F(0f, 0f),
                    Size = 1f,
                    Stretch = 1f,
                    Color = new Color(255, 255, 255, 255)
                });

                Exception exception = Record.Exception(() =>
                {
                    WorldEffectsRenderer.RenderShadows(batch, default, new Vector2F(640f, 360f), 32f);
                    WorldEffectsRenderer.RenderParticles(batch, default, new Vector2F(640f, 360f), 32f);
                });

                Assert.Null(exception);
                Assert.Equal(new[] { 6, 6 }, DrawCounts);
            }
            finally
            {
                _compileStatus = 1;
                _linkStatus = 1;
                Gl.Initialize(null);
            }
        }

        /// <summary>
        ///     Verifies non-finite camera values reject both geometry building and rendering.
        /// </summary>
        [Fact]
        public void RenderAndBuild_WithNonFiniteCameraInputs_ReturnEmptyAndSkipDrawing()
        {
            WorldEffectsBatch batch = new WorldEffectsBatch();
            batch.Shadow(new Vector2F(0f, 0f), 1f, 1f);
            batch.Particle(new ParticleEffect
            {
                Position = new Vector2F(0f, 0f),
                Size = 1f,
                Stretch = 1f,
                Color = new Color(255, 255, 255, 255)
            });

            Assert.Empty(WorldEffectsRenderer.BuildShadowVertexData(batch.Shadows, default,
                new Vector2F(640f, float.PositiveInfinity), 32f));
            Assert.Empty(WorldEffectsRenderer.BuildParticleVertexData(batch.Particles, default,
                new Vector2F(640f, float.NaN), 32f));
            Assert.Empty(WorldEffectsRenderer.BuildShadowVertexData(batch.Shadows, default,
                new Vector2F(640f, 360f), float.PositiveInfinity));

            DrawCounts.Clear();
            WorldEffectsRenderer.RenderShadows(batch, default, new Vector2F(640f, float.NaN), 32f);
            WorldEffectsRenderer.RenderParticles(batch, default, new Vector2F(640f, 360f), float.PositiveInfinity);
            Assert.Empty(DrawCounts);
        }

        /// <summary>
        ///     Verifies repeated rendering after initialization reuses programs without recompiling.
        /// </summary>
        [Fact]
        public void RenderTwice_AfterInitializationReusesProgramsWithoutReinitializing()
        {
            _compileStatus = 1;
            _linkStatus = 1;
            DrawCounts.Clear();
            Gl.Initialize(FakeProcAddress);
            try
            {
                WorldEffectsBatch batch = new WorldEffectsBatch();
                batch.Shadow(new Vector2F(0f, 0f), 1f, 1f);
                Vector2F resolution = new Vector2F(640f, 360f);

                WorldEffectsRenderer.RenderShadows(batch, default, resolution, 32f);
                WorldEffectsRenderer.RenderShadows(batch, default, resolution, 32f);
                WorldEffectsRenderer.RenderShadows(batch, default, resolution, 32f);

                Assert.Equal(new[] { 6, 6, 6 }, DrawCounts);
            }
            finally
            {
                Gl.Initialize(null);
            }
        }
    }
}
