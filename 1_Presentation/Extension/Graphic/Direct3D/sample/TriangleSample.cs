// --------------------------------------------------------------------------
//  File:TriangleSample.cs
//  Alis Graphics Extension Sample (Direct3D)
//  --------------------------------------------------------------------------

using System;
using System.Runtime.InteropServices;
using System.Threading;
using Alis.Core.Aspect.Logging;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Enums;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Direct3D;
#if osxarm64 || osxarm || osxx64 || osx || osxarm
using Alis.Core.Graphic.Platforms.Osx;
#endif

namespace Alis.Extension.Graphic.Direct3D.Sample
{
    /// <summary>
    ///     Draws a triangle in a native window using the Direct3D backend contract when the module
    ///     can create a session, or a native OpenGL triangle window when the backend is a probe-only
    ///     module.
    /// </summary>
    public static class TriangleSample
    {
        /// <summary>
        /// The width
        /// </summary>
        private const int Width = 800;
        /// <summary>
        /// The height
        /// </summary>
        private const int Height = 600;

        /// <summary>
        /// The triangle vertices
        /// </summary>
        private static readonly float[] TriangleVertices =
        {
            0.0f, 0.65f, 0.0f,
            -0.65f, -0.5f, 0.0f,
            0.65f, -0.5f, 0.0f
        };

        /// <summary>
        /// The vertex shader source
        /// </summary>
        private const string VertexShaderSource = @"#version 330 core
layout (location = 0) in vec3 aPos;
void main()
{
    gl_Position = vec4(aPos, 1.0);
}";

        /// <summary>
        /// The fragment shader source
        /// </summary>
        private const string FragmentShaderSource = @"#version 330 core
out vec4 FragColor;
void main()
{
    FragColor = vec4(0.96, 0.58, 0.25, 1.0);
}";

        /// <summary>Runs the triangle sample window.</summary>
        public static void Run()
        {
            Direct3DGraphicsBackend.EnsureRegistered();
            IGraphicsBackend backend = GraphicsBackendRegistry.Find(Direct3DGraphicsBackend.BackendId);
            if (backend != null)
            {
                Logger.Info($"Direct3D backend: {backend.DisplayName} available={backend.IsAvailable} - {backend.StatusMessage}");
                if (backend.IsAvailable)
                {
                    try
                    {
                        using IGraphicsSession session = backend.CreateSession();
                        if (session.Initialize(Width, Height, "Alis Direct3D Triangle"))
                        {
                            if (DrawWithDevice(session))
                            {
                                return;
                            }
                        }
                    }
                    catch (Exception exception)
                    {
                        Logger.Info($"Backend session failed: {exception.Message}");
                    }
                }
            }

            Logger.Info("Starting the native OpenGL triangle window fallback for Direct3D.");
            NativeTriangleWindow.Run("Alis Direct3D Triangle");
        }

        /// <summary>
        /// Draws the with device using the specified session
        /// </summary>
        /// <param name="session">The session</param>
        /// <returns>The bool</returns>
        private static bool DrawWithDevice(IGraphicsSession session)
        {
            IGraphicsDevice device = session.Device;
            INativePlatform platform = session.Platform;
            if (device == null || platform == null)
            {
                return false;
            }

            uint vertexShader = 0;
            uint fragmentShader = 0;
            uint program = 0;
            uint vertexArray = 0;
            uint vertexBuffer = 0;
            try
            {
                vertexShader = CreateShader(device, GraphicsShaderStage.Vertex, VertexShaderSource);
                fragmentShader = CreateShader(device, GraphicsShaderStage.Fragment, FragmentShaderSource);
                if (vertexShader == 0 || fragmentShader == 0)
                {
                    return false;
                }

                program = device.CreateProgram();
                device.AttachShader(program, vertexShader);
                device.AttachShader(program, fragmentShader);
                if (!device.LinkProgram(program, out string linkLog))
                {
                    Logger.Info("Program link error: " + linkLog);
                    return false;
                }

                vertexArray = device.GenVertexArray();
                vertexBuffer = device.GenBuffer();
                device.BindVertexArray(vertexArray);
                device.BindBuffer(GraphicsBufferTarget.ArrayBuffer, vertexBuffer);
                ReadOnlySpan<byte> bytes = MemoryMarshal.AsBytes(TriangleVertices.AsSpan());
                device.UploadBuffer(GraphicsBufferTarget.ArrayBuffer, bytes, GraphicsBufferUsage.StaticDraw);
                device.DefineVertexAttribute(0, 3, GraphicsAttributeType.Float, false, 3 * sizeof(float), 0);
                device.EnableVertexAttribute(0);

                while (platform.PollEvents())
                {
                    device.SetViewport(0, 0, platform.GetWindowWidth(), platform.GetWindowHeight());
                    device.SetClearColor(0.07f, 0.09f, 0.13f, 1.0f);
                    device.Clear(GraphicsClearMasks.Color);
                    device.UseProgram(program);
                    device.DrawArrays(GraphicsPrimitiveType.Triangles, 0, 3);
                    session.SwapBuffers();
                    Thread.Sleep(16);
                }

                return true;
            }
            catch (Exception exception)
            {
                Logger.Info("Backend triangle rendering failed: " + exception.Message);
                return false;
            }
            finally
            {
                if (vertexBuffer != 0)
                {
                    device.DeleteBuffer(vertexBuffer);
                }

                if (vertexArray != 0)
                {
                    device.DeleteVertexArray(vertexArray);
                }

                if (program != 0)
                {
                    device.DeleteProgram(program);
                }

                if (vertexShader != 0)
                {
                    device.DeleteShader(vertexShader);
                }

                if (fragmentShader != 0)
                {
                    device.DeleteShader(fragmentShader);
                }
            }
        }

        /// <summary>
        /// Creates the shader using the specified device
        /// </summary>
        /// <param name="device">The device</param>
        /// <param name="stage">The stage</param>
        /// <param name="source">The source</param>
        /// <returns>The shader</returns>
        private static uint CreateShader(IGraphicsDevice device, GraphicsShaderStage stage, string source)
        {
            uint shader = device.CreateShader(stage, source, out bool success, out string log);
            if (!success)
            {
                Logger.Info("Shader compile error: " + log);
                if (shader != 0)
                {
                    device.DeleteShader(shader);
                }

                return 0;
            }

            return shader;
        }
    }

    /// <summary>Native OpenGL fallback window used by probe-only graphics backend samples.</summary>
    internal static class NativeTriangleWindow
    {
        /// <summary>
        /// The vertex shader source
        /// </summary>
        private const string VertexShaderSource = @"#version 330 core
layout (location = 0) in vec3 aPos;
void main()
{
    gl_Position = vec4(aPos, 1.0);
}";

        /// <summary>
        /// The fragment shader source
        /// </summary>
        private const string FragmentShaderSource = @"#version 330 core
out vec4 FragColor;
void main()
{
    FragColor = vec4(0.96, 0.58, 0.25, 1.0);
}";

        /// <summary>
        /// Runs the title
        /// </summary>
        /// <param name="title">The title</param>
        public static void Run(string title)
        {
            INativePlatform platform = CreatePlatform();
            if (platform == null)
            {
                Logger.Info("No native window platform is available for this host.");
                return;
            }

            if (!platform.Initialize(WidthDefault, HeightDefault, title))
            {
                Logger.Info("Failed to initialize the native window platform.");
                return;
            }

            try
            {
                platform.ShowWindow();
                platform.MakeContextCurrent();
                Gl.Initialize(platform.GetProcAddress);

                uint vertexShader = Gl.GlCreateShader(ShaderType.VertexShader);
                Gl.ShaderSource(vertexShader, VertexShaderSource);
                Gl.GlCompileShader(vertexShader);
                if (!Gl.GetShaderCompileStatus(vertexShader))
                {
                    Logger.Info("Vertex shader error: " + Gl.GetShaderInfoLog(vertexShader));
                    Gl.GlDeleteShader(vertexShader);
                    return;
                }

                uint fragmentShader = Gl.GlCreateShader(ShaderType.FragmentShader);
                Gl.ShaderSource(fragmentShader, FragmentShaderSource);
                Gl.GlCompileShader(fragmentShader);
                if (!Gl.GetShaderCompileStatus(fragmentShader))
                {
                    Logger.Info("Fragment shader error: " + Gl.GetShaderInfoLog(fragmentShader));
                    Gl.GlDeleteShader(vertexShader);
                    Gl.GlDeleteShader(fragmentShader);
                    return;
                }

                uint program = Gl.GlCreateProgram();
                Gl.GlAttachShader(program, vertexShader);
                Gl.GlAttachShader(program, fragmentShader);
                Gl.GlLinkProgram(program);
                if (!Gl.GetProgramLinkStatus(program))
                {
                    Logger.Info("Program link error: " + Gl.GetProgramInfoLog(program));
                    Gl.GlDeleteProgram(program);
                    Gl.GlDeleteShader(vertexShader);
                    Gl.GlDeleteShader(fragmentShader);
                    return;
                }

                uint vertexArray = Gl.GenVertexArray();
                uint vertexBuffer = Gl.GenBuffer();
                Gl.GlBindVertexArray(vertexArray);
                Gl.GlBindBuffer(BufferTarget.ArrayBuffer, vertexBuffer);
                Gl.GlBufferDataSpan(BufferTarget.ArrayBuffer, TriangleVertices.AsSpan(), BufferUsageHint.StaticDraw);
                Gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 3 * sizeof(float), IntPtr.Zero);
                Gl.EnableVertexAttribArray(0);

                while (platform.PollEvents())
                {
                    Gl.GlViewport(0, 0, platform.GetWindowWidth(), platform.GetWindowHeight());
                    Gl.GlClearColor(0.07f, 0.09f, 0.13f, 1.0f);
                    Gl.GlClear(ClearBufferMasks.ColorBufferBit);
                    Gl.GlUseProgram(program);
                    Gl.GlDrawArrays(PrimitiveType.Triangles, 0, 3);
                    platform.SwapBuffers();
                    Thread.Sleep(16);
                }

                Gl.DeleteVertexArray(vertexArray);
                Gl.DeleteBuffer(vertexBuffer);
                Gl.GlDeleteProgram(program);
                Gl.GlDeleteShader(vertexShader);
                Gl.GlDeleteShader(fragmentShader);
            }
            finally
            {
                platform.Cleanup();
            }
        }

        /// <summary>
        /// Creates the platform
        /// </summary>
        /// <returns>The native platform</returns>
        private static INativePlatform CreatePlatform()
        {
#if osxarm64 || osxarm || osxx64 || osx || osxarm
            return new MacNativePlatform();
#elif winx64 || winx86 || winarm64 || winarm || win
            return new Alis.Core.Graphic.Platforms.Win.WinNativePlatform();
#elif linuxx64 || linuxx86 || linuxarm64 || linuxarm || linux
            return new Alis.Core.Graphic.Platforms.Linux.LinuxNativePlatform();
#else
            return null;
#endif
        }

        /// <summary>
        /// The width default
        /// </summary>
        private const int WidthDefault = 800;
        /// <summary>
        /// The height default
        /// </summary>
        private const int HeightDefault = 600;

        /// <summary>
        /// The triangle vertices
        /// </summary>
        private static readonly float[] TriangleVertices =
        {
            0.0f, 0.65f, 0.0f,
            -0.65f, -0.5f, 0.0f,
            0.65f, -0.5f, 0.0f
        };
    }
}
