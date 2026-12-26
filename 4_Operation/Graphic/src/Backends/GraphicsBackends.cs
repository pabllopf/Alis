using System;
using System.Collections.Generic;
using System.Threading;
using Alis.Core.Graphic.Platforms;

namespace Alis.Core.Graphic.Backends
{
    /// <summary>
    ///     Identifies a low-level graphics API family.
    /// </summary>
    public enum GraphicsBackendKind
    {
        OpenGl,
        OpenGlEs,
        Vulkan,
        Direct3D11,
        Direct3D12,
        Metal,
        Software
    }

    /// <summary>Shader stage used by <see cref="IGraphicsDevice" />.</summary>
    public enum GraphicsShaderStage
    {
        Vertex,
        Fragment
    }

    /// <summary>Buffer binding target used by <see cref="IGraphicsDevice" />.</summary>
    public enum GraphicsBufferTarget
    {
        ArrayBuffer,
        ElementArrayBuffer
    }

    /// <summary>Buffer upload usage hint.</summary>
    public enum GraphicsBufferUsage
    {
        StreamDraw,
        StaticDraw,
        DynamicDraw
    }

    /// <summary>Vertex attribute component type.</summary>
    public enum GraphicsAttributeType
    {
        Float,
        UnsignedByte
    }

    /// <summary>Primitive topology.</summary>
    public enum GraphicsPrimitiveType
    {
        Triangles,
        Lines,
        TriangleStrip
    }

    /// <summary>Index component type.</summary>
    public enum GraphicsIndexType
    {
        UnsignedShort,
        UnsignedInt
    }

    /// <summary>Capability toggled by <see cref="IGraphicsDevice.SetCapability" />.</summary>
    public enum GraphicsCapability
    {
        Blend,
        CullFace,
        DepthTest,
        ScissorTest
    }

    /// <summary>Blend equation used by <see cref="IGraphicsDevice.SetBlendFunction" />.</summary>
    public enum GraphicsBlendEquation
    {
        Add,
        Subtract,
        ReverseSubtract
    }

    /// <summary>Blend factor used by <see cref="IGraphicsDevice.SetBlendFunction" />.</summary>
    public enum GraphicsBlendFactor
    {
        Zero,
        One,
        SourceAlpha,
        OneMinusSourceAlpha,
        SourceColor,
        OneMinusSourceColor
    }

    /// <summary>Color/depth clear mask.</summary>
    [Flags]
    public enum GraphicsClearMask
    {
        Color = 1,
        Depth = 2,
        Stencil = 4
    }

    /// <summary>Texture filtering mode.</summary>
    public enum GraphicsTextureFilter
    {
        Nearest,
        Linear
    }

    /// <summary>Texture wrapping mode.</summary>
    public enum GraphicsTextureWrap
    {
        ClampToEdge,
        Repeat
    }

    /// <summary>
    ///     Describes a removable graphics backend module. Implementations live in optional
    ///     extension projects and register themselves in <see cref="GraphicsBackendRegistry" />.
    /// </summary>
    public interface IGraphicsBackend
    {
        /// <summary>Stable module identifier used in settings and configuration.</summary>
        string Id { get; }

        /// <summary>Human-readable API name.</summary>
        string DisplayName { get; }

        /// <summary>Graphics API family.</summary>
        GraphicsBackendKind Kind { get; }

        /// <summary>Short technical description.</summary>
        string Description { get; }

        /// <summary>True when this module can create a working graphics session on this host.</summary>
        bool IsAvailable { get; }

        /// <summary>Human-readable availability or diagnostic message.</summary>
        string StatusMessage { get; }

        /// <summary>Higher priority backends are selected first when no preference is saved.</summary>
        int Priority { get; }

        /// <summary>Creates a new backend session. Call <see cref="IGraphicsSession.Initialize" /> before use.</summary>
        IGraphicsSession CreateSession();
    }

    /// <summary>
    ///     A graphics backend session owns the native window/platform integration and the
    ///     API-specific device used for rendering.
    /// </summary>
    public interface IGraphicsSession : IDisposable
    {
        /// <summary>Backend that created this session.</summary>
        IGraphicsBackend Backend { get; }

        /// <summary>Active window/input platform created by the backend.</summary>
        INativePlatform Platform { get; }

        /// <summary>Low-level rendering device.</summary>
        IGraphicsDevice Device { get; }

        /// <summary>Initializes the platform, window and API context.</summary>
        bool Initialize(int width, int height, string title);

        /// <summary>Makes the API context current on the calling thread.</summary>
        void MakeCurrent();

        /// <summary>Presents the back buffer and swaps buffers.</summary>
        void SwapBuffers();
    }

    /// <summary>
    ///     Low-level rendering commands consumed by the editor, ImGui host and scene renderer.
    ///     Keeping this contract API-neutral allows the engine to compile and run without any
    ///     particular graphics extension present.
    /// </summary>
    public interface IGraphicsDevice
    {
        /// <summary>Active API name reported by the device.</summary>
        string ApiName { get; }

        /// <summary>Optional renderer string reported by the driver.</summary>
        string RendererName { get; }

        uint CreateShader(GraphicsShaderStage stage, string source, out bool success, out string infoLog);
        void DeleteShader(uint shader);
        uint CreateProgram();
        void AttachShader(uint program, uint shader);
        bool LinkProgram(uint program, out string infoLog);
        void DeleteProgram(uint program);
        int GetUniformLocation(uint program, string name);
        void SetUniform1(uint program, int location, int value);
        void SetUniform1(uint program, int location, float value);
        void SetUniform2(uint program, int location, float x, float y);
        void SetUniformMatrix4(int location, ReadOnlySpan<float> matrix);

        uint GenVertexArray();
        void BindVertexArray(uint vertexArray);
        void DeleteVertexArray(uint vertexArray);
        uint GenBuffer();
        void BindBuffer(GraphicsBufferTarget target, uint buffer);
        void UploadBuffer(GraphicsBufferTarget target, ReadOnlySpan<byte> data, GraphicsBufferUsage usage);
        void UploadBuffer(GraphicsBufferTarget target, IntPtr data, int byteLength, GraphicsBufferUsage usage);
        void DeleteBuffer(uint buffer);
        void DefineVertexAttribute(int index, int components, GraphicsAttributeType type, bool normalized, int stride, int offset);
        void EnableVertexAttribute(int index);

        uint GenTexture();
        void DeleteTexture(uint texture);
        void ActiveTexture(int unit);
        void BindTexture(uint texture);
        void UploadTexture2D(int width, int height, IntPtr rgbaPixels, GraphicsTextureFilter filter, GraphicsTextureWrap wrap);

        uint GenFramebuffer();
        void BindFramebuffer(uint framebuffer);
        void AttachColorTexture(uint texture);

        void SetViewport(int x, int y, int width, int height);
        void SetScissor(int x, int y, int width, int height);
        void SetCapability(GraphicsCapability capability, bool enabled);
        void SetBlendEquation(GraphicsBlendEquation equation);
        void SetBlendFunction(GraphicsBlendFactor source, GraphicsBlendFactor destination);
        void SetClearColor(float red, float green, float blue, float alpha);
        void Clear(GraphicsClearMask mask);
        void UseProgram(uint program);
        void DrawArrays(GraphicsPrimitiveType mode, int first, int count);
        void DrawElements(GraphicsPrimitiveType mode, int count, GraphicsIndexType type, int offsetBytes);
        int GetError();
    }

    /// <summary>
    ///     Dependency-free registry populated by optional graphics extension modules.
    /// </summary>
    public static class GraphicsBackendRegistry
    {
        private static readonly object Gate = new object();
        private static readonly List<IGraphicsBackend> Registered = new List<IGraphicsBackend>();

        /// <summary>Raised whenever a backend module is registered or replaced.</summary>
        public static event Action Changed;

        /// <summary>Registers or replaces a backend module by its stable id.</summary>
        public static void Register(IGraphicsBackend backend)
        {
            if (backend == null || string.IsNullOrWhiteSpace(backend.Id))
            {
                return;
            }

            lock (Gate)
            {
                for (int i = 0; i < Registered.Count; i++)
                {
                    if (string.Equals(Registered[i].Id, backend.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        Registered[i] = backend;
                        Changed?.Invoke();
                        return;
                    }
                }

                Registered.Add(backend);
            }

            Changed?.Invoke();
        }

        /// <summary>Returns a snapshot of all registered backend modules.</summary>
        public static IReadOnlyList<IGraphicsBackend> GetBackends()
        {
            lock (Gate)
            {
                return Registered.ToArray();
            }
        }

        /// <summary>Finds a registered backend by id.</summary>
        public static IGraphicsBackend Find(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            lock (Gate)
            {
                for (int i = 0; i < Registered.Count; i++)
                {
                    if (string.Equals(Registered[i].Id, id.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        return Registered[i];
                    }
                }
            }

            return null;
        }

        /// <summary>
        ///     Picks the preferred available backend, falling back to the highest-priority available module.
        /// </summary>
        public static IGraphicsBackend Resolve(string preferredId, out string reason)
        {
            IReadOnlyList<IGraphicsBackend> backends = GetBackends();
            if (!string.IsNullOrWhiteSpace(preferredId))
            {
                IGraphicsBackend preferred = Find(preferredId);
                if (preferred != null && preferred.IsAvailable)
                {
                    reason = "Selected " + preferred.DisplayName + " (" + preferred.Id + ")";
                    return preferred;
                }

                if (preferred != null)
                {
                    reason = "Preferred backend '" + preferred.Id + "' is unavailable (" + preferred.StatusMessage + "); using fallback.";
                }
                else
                {
                    reason = "Preferred backend '" + preferredId + "' is not installed; using fallback.";
                }
            }
            else
            {
                reason = "Using highest-priority available graphics backend.";
            }

            IGraphicsBackend best = null;
            for (int i = 0; i < backends.Count; i++)
            {
                IGraphicsBackend candidate = backends[i];
                if (!candidate.IsAvailable)
                {
                    continue;
                }

                if (best == null || candidate.Priority > best.Priority)
                {
                    best = candidate;
                }
            }

            return best;
        }

        /// <summary>Removes all registrations. Intended for tests and host reconfiguration.</summary>
        public static void Clear()
        {
            lock (Gate)
            {
                Registered.Clear();
            }

            Changed?.Invoke();
        }
    }

    /// <summary>
    ///     Holds the currently active graphics device for engine subsystems that do not receive it explicitly.
    /// </summary>
    public static class GraphicsRuntime
    {
        private static IGraphicsBackend _backend;
        private static IGraphicsDevice _device;
        private static INativePlatform _platform;

        /// <summary>Gets the active backend, or null when no graphics session is initialized.</summary>
        public static IGraphicsBackend Backend => _backend;

        /// <summary>Gets the active device, or null when no graphics session is initialized.</summary>
        public static IGraphicsDevice Device => _device;

        /// <summary>Gets the active native platform, or null when no graphics session is initialized.</summary>
        public static INativePlatform Platform => _platform;

        /// <summary>Sets the active graphics backend/device pair.</summary>
        public static void SetActive(IGraphicsBackend backend, IGraphicsDevice device)
        {
            SetActive(backend, device, null);
        }

        /// <summary>Sets the active graphics backend/device pair and optional native platform.</summary>
        public static void SetActive(IGraphicsBackend backend, IGraphicsDevice device, INativePlatform platform)
        {
            _backend = backend;
            _device = device;
            _platform = platform;
        }

        /// <summary>Clears the active graphics device.</summary>
        public static void Clear()
        {
            _backend = null;
            _device = null;
            _platform = null;
        }
    }
}
