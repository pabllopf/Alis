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
        /// <summary>
        /// The open gl graphics backend kind
        /// </summary>
        OpenGl,
        /// <summary>
        /// The open gl es graphics backend kind
        /// </summary>
        OpenGlEs,
        /// <summary>
        /// The vulkan graphics backend kind
        /// </summary>
        Vulkan,
        /// <summary>
        /// The direct 11 graphics backend kind
        /// </summary>
        Direct3D11,
        /// <summary>
        /// The direct 12 graphics backend kind
        /// </summary>
        Direct3D12,
        /// <summary>
        /// The metal graphics backend kind
        /// </summary>
        Metal,
        /// <summary>
        /// The software graphics backend kind
        /// </summary>
        Software
    }

    /// <summary>Shader stage used by <see cref="IGraphicsDevice" />.</summary>
    public enum GraphicsShaderStage
    {
        /// <summary>
        /// The vertex graphics shader stage
        /// </summary>
        Vertex,
        /// <summary>
        /// The fragment graphics shader stage
        /// </summary>
        Fragment
    }

    /// <summary>Buffer binding target used by <see cref="IGraphicsDevice" />.</summary>
    public enum GraphicsBufferTarget
    {
        /// <summary>
        /// The array buffer graphics buffer target
        /// </summary>
        ArrayBuffer,
        /// <summary>
        /// The element array buffer graphics buffer target
        /// </summary>
        ElementArrayBuffer
    }

    /// <summary>Buffer upload usage hint.</summary>
    public enum GraphicsBufferUsage
    {
        /// <summary>
        /// The stream draw graphics buffer usage
        /// </summary>
        StreamDraw,
        /// <summary>
        /// The static draw graphics buffer usage
        /// </summary>
        StaticDraw,
        /// <summary>
        /// The dynamic draw graphics buffer usage
        /// </summary>
        DynamicDraw
    }

    /// <summary>Vertex attribute component type.</summary>
    public enum GraphicsAttributeType
    {
        /// <summary>
        /// The float graphics attribute type
        /// </summary>
        Float,
        /// <summary>
        /// The unsigned byte graphics attribute type
        /// </summary>
        UnsignedByte
    }

    /// <summary>Primitive topology.</summary>
    public enum GraphicsPrimitiveType
    {
        /// <summary>
        /// The triangles graphics primitive type
        /// </summary>
        Triangles,
        /// <summary>
        /// The lines graphics primitive type
        /// </summary>
        Lines,
        /// <summary>
        /// The triangle strip graphics primitive type
        /// </summary>
        TriangleStrip
    }

    /// <summary>Index component type.</summary>
    public enum GraphicsIndexType
    {
        /// <summary>
        /// The unsigned short graphics index type
        /// </summary>
        UnsignedShort,
        /// <summary>
        /// The unsigned int graphics index type
        /// </summary>
        UnsignedInt
    }

    /// <summary>Capability toggled by <see cref="IGraphicsDevice.SetCapability" />.</summary>
    public enum GraphicsCapability
    {
        /// <summary>
        /// The blend graphics capability
        /// </summary>
        Blend,
        /// <summary>
        /// The cull face graphics capability
        /// </summary>
        CullFace,
        /// <summary>
        /// The depth test graphics capability
        /// </summary>
        DepthTest,
        /// <summary>
        /// The scissor test graphics capability
        /// </summary>
        ScissorTest
    }

    /// <summary>Blend equation used by <see cref="IGraphicsDevice.SetBlendFunction" />.</summary>
    public enum GraphicsBlendEquation
    {
        /// <summary>
        /// The add graphics blend equation
        /// </summary>
        Add,
        /// <summary>
        /// The subtract graphics blend equation
        /// </summary>
        Subtract,
        /// <summary>
        /// The reverse subtract graphics blend equation
        /// </summary>
        ReverseSubtract
    }

    /// <summary>Blend factor used by <see cref="IGraphicsDevice.SetBlendFunction" />.</summary>
    public enum GraphicsBlendFactor
    {
        /// <summary>
        /// The zero graphics blend factor
        /// </summary>
        Zero,
        /// <summary>
        /// The one graphics blend factor
        /// </summary>
        One,
        /// <summary>
        /// The source alpha graphics blend factor
        /// </summary>
        SourceAlpha,
        /// <summary>
        /// The one minus source alpha graphics blend factor
        /// </summary>
        OneMinusSourceAlpha,
        /// <summary>
        /// The source color graphics blend factor
        /// </summary>
        SourceColor,
        /// <summary>
        /// The one minus source color graphics blend factor
        /// </summary>
        OneMinusSourceColor
    }

    /// <summary>Color/depth clear mask.</summary>
    [Flags]
    public enum GraphicsClearMasks
    {
        /// <summary>
        /// The color graphics clear mask
        /// </summary>
        Color = 1,
        /// <summary>
        /// The depth graphics clear mask
        /// </summary>
        Depth = 2,
        /// <summary>
        /// The stencil graphics clear mask
        /// </summary>
        Stencil = 4
    }

    /// <summary>Texture filtering mode.</summary>
    public enum GraphicsTextureFilter
    {
        /// <summary>
        /// The nearest graphics texture filter
        /// </summary>
        Nearest,
        /// <summary>
        /// The linear graphics texture filter
        /// </summary>
        Linear
    }

    /// <summary>Texture wrapping mode.</summary>
    public enum GraphicsTextureWrap
    {
        /// <summary>
        /// The clamp to edge graphics texture wrap
        /// </summary>
        ClampToEdge,
        /// <summary>
        /// The repeat graphics texture wrap
        /// </summary>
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

        /// <summary>
        /// Creates the shader using the specified stage
        /// </summary>
        /// <param name="stage">The stage</param>
        /// <param name="source">The source</param>
        /// <param name="success">The success</param>
        /// <param name="infoLog">The info log</param>
        /// <returns>The uint</returns>
        uint CreateShader(GraphicsShaderStage stage, string source, out bool success, out string infoLog);
        /// <summary>
        /// Deletes the shader using the specified shader
        /// </summary>
        /// <param name="shader">The shader</param>
        void DeleteShader(uint shader);
        /// <summary>
        /// Creates the program
        /// </summary>
        /// <returns>The uint</returns>
        uint CreateProgram();
        /// <summary>
        /// Attaches the shader using the specified program
        /// </summary>
        /// <param name="program">The program</param>
        /// <param name="shader">The shader</param>
        void AttachShader(uint program, uint shader);
        /// <summary>
        /// Links the program using the specified program
        /// </summary>
        /// <param name="program">The program</param>
        /// <param name="infoLog">The info log</param>
        /// <returns>The bool</returns>
        bool LinkProgram(uint program, out string infoLog);
        /// <summary>
        /// Deletes the program using the specified program
        /// </summary>
        /// <param name="program">The program</param>
        void DeleteProgram(uint program);
        /// <summary>
        /// Gets the uniform location using the specified program
        /// </summary>
        /// <param name="program">The program</param>
        /// <param name="name">The name</param>
        /// <returns>The int</returns>
        int GetUniformLocation(uint program, string name);
        /// <summary>
        /// Sets the uniform 1 using the specified program
        /// </summary>
        /// <param name="program">The program</param>
        /// <param name="location">The location</param>
        /// <param name="value">The value</param>
        void SetUniform1(uint program, int location, int value);
        /// <summary>
        /// Sets the uniform 1 using the specified program
        /// </summary>
        /// <param name="program">The program</param>
        /// <param name="location">The location</param>
        /// <param name="value">The value</param>
        void SetUniform1(uint program, int location, float value);
        /// <summary>
        /// Sets the uniform 2 using the specified program
        /// </summary>
        /// <param name="program">The program</param>
        /// <param name="location">The location</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        void SetUniform2(uint program, int location, float x, float y);
        /// <summary>
        /// Sets the uniform matrix 4 using the specified location
        /// </summary>
        /// <param name="location">The location</param>
        /// <param name="matrix">The matrix</param>
        void SetUniformMatrix4(int location, ReadOnlySpan<float> matrix);

        /// <summary>
        /// Gens the vertex array
        /// </summary>
        /// <returns>The uint</returns>
        uint GenVertexArray();
        /// <summary>
        /// Binds the vertex array using the specified vertex array
        /// </summary>
        /// <param name="vertexArray">The vertex array</param>
        void BindVertexArray(uint vertexArray);
        /// <summary>
        /// Deletes the vertex array using the specified vertex array
        /// </summary>
        /// <param name="vertexArray">The vertex array</param>
        void DeleteVertexArray(uint vertexArray);
        /// <summary>
        /// Gens the buffer
        /// </summary>
        /// <returns>The uint</returns>
        uint GenBuffer();
        /// <summary>
        /// Binds the buffer using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        /// <param name="buffer">The buffer</param>
        void BindBuffer(GraphicsBufferTarget target, uint buffer);
        /// <summary>
        /// Uploads the buffer using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        /// <param name="data">The data</param>
        /// <param name="usage">The usage</param>
        void UploadBuffer(GraphicsBufferTarget target, ReadOnlySpan<byte> data, GraphicsBufferUsage usage);
        /// <summary>
        /// Uploads the buffer using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        /// <param name="data">The data</param>
        /// <param name="byteLength">The byte length</param>
        /// <param name="usage">The usage</param>
        void UploadBuffer(GraphicsBufferTarget target, IntPtr data, int byteLength, GraphicsBufferUsage usage);
        /// <summary>
        /// Deletes the buffer using the specified buffer
        /// </summary>
        /// <param name="buffer">The buffer</param>
        void DeleteBuffer(uint buffer);
        /// <summary>
        /// Defines the vertex attribute using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <param name="components">The components</param>
        /// <param name="type">The type</param>
        /// <param name="normalized">The normalized</param>
        /// <param name="stride">The stride</param>
        /// <param name="offset">The offset</param>
        void DefineVertexAttribute(int index, int components, GraphicsAttributeType type, bool normalized, int stride, int offset);
        /// <summary>
        /// Enables the vertex attribute using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        void EnableVertexAttribute(int index);

        /// <summary>
        /// Gens the texture
        /// </summary>
        /// <returns>The uint</returns>
        uint GenTexture();
        /// <summary>
        /// Deletes the texture using the specified texture
        /// </summary>
        /// <param name="texture">The texture</param>
        void DeleteTexture(uint texture);
        /// <summary>
        /// Actives the texture using the specified unit
        /// </summary>
        /// <param name="unit">The unit</param>
        void ActiveTexture(int unit);
        /// <summary>
        /// Binds the texture using the specified texture
        /// </summary>
        /// <param name="texture">The texture</param>
        void BindTexture(uint texture);
        /// <summary>
        /// Uploads the texture 2 d using the specified width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="rgbaPixels">The rgba pixels</param>
        /// <param name="filter">The filter</param>
        /// <param name="wrap">The wrap</param>
        void UploadTexture2D(int width, int height, IntPtr rgbaPixels, GraphicsTextureFilter filter, GraphicsTextureWrap wrap);

        /// <summary>
        /// Gens the framebuffer
        /// </summary>
        /// <returns>The uint</returns>
        uint GenFramebuffer();
        /// <summary>
        /// Binds the framebuffer using the specified framebuffer
        /// </summary>
        /// <param name="framebuffer">The framebuffer</param>
        void BindFramebuffer(uint framebuffer);
        /// <summary>
        /// Attaches the color texture using the specified texture
        /// </summary>
        /// <param name="texture">The texture</param>
        void AttachColorTexture(uint texture);

        /// <summary>
        /// Sets the viewport using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        void SetViewport(int x, int y, int width, int height);
        /// <summary>
        /// Sets the scissor using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        void SetScissor(int x, int y, int width, int height);
        /// <summary>
        /// Sets the capability using the specified capability
        /// </summary>
        /// <param name="capability">The capability</param>
        /// <param name="enabled">The enabled</param>
        void SetCapability(GraphicsCapability capability, bool enabled);
        /// <summary>
        /// Sets the blend equation using the specified equation
        /// </summary>
        /// <param name="equation">The equation</param>
        void SetBlendEquation(GraphicsBlendEquation equation);
        /// <summary>
        /// Sets the blend function using the specified source
        /// </summary>
        /// <param name="source">The source</param>
        /// <param name="destination">The destination</param>
        void SetBlendFunction(GraphicsBlendFactor source, GraphicsBlendFactor destination);
        /// <summary>
        /// Sets the clear color using the specified red
        /// </summary>
        /// <param name="red">The red</param>
        /// <param name="green">The green</param>
        /// <param name="blue">The blue</param>
        /// <param name="alpha">The alpha</param>
        void SetClearColor(float red, float green, float blue, float alpha);
        /// <summary>
        /// Clears the mask
        /// </summary>
        /// <param name="mask">The mask</param>
        void Clear(GraphicsClearMasks mask);
        /// <summary>
        /// Uses the program using the specified program
        /// </summary>
        /// <param name="program">The program</param>
        void UseProgram(uint program);
        /// <summary>
        /// Draws the arrays using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <param name="first">The first</param>
        /// <param name="count">The count</param>
        void DrawArrays(GraphicsPrimitiveType mode, int first, int count);
        /// <summary>
        /// Draws the elements using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <param name="count">The count</param>
        /// <param name="type">The type</param>
        /// <param name="offsetBytes">The offset bytes</param>
        void DrawElements(GraphicsPrimitiveType mode, int count, GraphicsIndexType type, int offsetBytes);
        /// <summary>
        /// Gets the error
        /// </summary>
        /// <returns>The int</returns>
        int GetError();
    }

    /// <summary>
    ///     Dependency-free registry populated by optional graphics extension modules.
    /// </summary>
    public static class GraphicsBackendRegistry
    {
        /// <summary>
        /// The gate
        /// </summary>
        private static readonly object Gate = new object();
        /// <summary>
        /// The graphics backend
        /// </summary>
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
        /// <summary>
        /// The backend
        /// </summary>
        private static IGraphicsBackend _backend;
        /// <summary>
        /// The device
        /// </summary>
        private static IGraphicsDevice _device;
        /// <summary>
        /// The platform
        /// </summary>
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
