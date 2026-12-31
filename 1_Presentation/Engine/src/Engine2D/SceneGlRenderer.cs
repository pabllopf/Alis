using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Logging;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Backends;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     OpenGL batched 2D renderer that draws the runtime Game View into an offscreen framebuffer.
    ///     The renderer reuses vertex buffers, batch objects and sorting scratch storage between frames
    ///     so normal play mode avoids per-frame GC allocations. It honors the active
    ///     <see cref="GraphicsRenderOptions" /> for culling, batching, pixel snapping and color grading.
    /// </summary>
    public static class SceneGlRenderer
    {
        /// <summary>
        /// The floats per vertex
        /// </summary>
        private const int FloatsPerVertex = 8;

        /// <summary>
        /// The vertex shader source
        /// </summary>
        private const string VertexShaderSource = @"
            #version 330 core
            layout (location = 0) in vec2 aPos;
            layout (location = 1) in vec2 aUv;
            layout (location = 2) in vec4 aColor;
            uniform vec2 uViewport;
            out vec2 vUv;
            out vec4 vColor;
            void main()
            {
                vec2 ndc = vec2(aPos.x / uViewport.x * 2.0 - 1.0, 1.0 - aPos.y / uViewport.y * 2.0);
                gl_Position = vec4(ndc, 0.0, 1.0);
                vUv = aUv;
                vColor = aColor;
            }";

        /// <summary>
        /// The fragment shader source
        /// </summary>
        private const string FragmentShaderSource = @"
            #version 330 core
            uniform sampler2D uTexture;
            uniform float uBrightness;
            uniform float uContrast;
            uniform float uSaturation;
            uniform float uGamma;
            uniform float uVignette;
            in vec2 vUv;
            in vec4 vColor;
            out vec4 FragColor;
            void main()
            {
                vec4 color = texture(uTexture, vUv) * vColor;
                vec3 rgb = color.rgb * uBrightness;
                rgb = (rgb - vec3(0.5)) * uContrast + vec3(0.5);
                float luma = dot(rgb, vec3(0.2126, 0.7152, 0.0722));
                rgb = mix(vec3(luma), rgb, uSaturation);
                rgb = pow(clamp(rgb, vec3(0.0), vec3(1.0)), vec3(1.0 / max(uGamma, 0.01)));
                vec2 centered = vUv * 2.0 - vec2(1.0);
                float vignette = clamp(dot(centered, centered) * 0.5, 0.0, 1.0);
                rgb *= 1.0 - uVignette * vignette;
                FragColor = vec4(clamp(rgb, vec3(0.0), vec3(1.0)), color.a);
            }";

        /// <summary>
        /// The gl batch class
        /// </summary>
        private sealed class GlBatch
        {
            /// <summary>
            /// The vertices
            /// </summary>
            private float[] _vertices = new float[256];
            /// <summary>
            /// The count
            /// </summary>
            private int _count;
            /// <summary>
            /// The pinned
            /// </summary>
            private GCHandle _pinned;

            /// <summary>
            /// The texture
            /// </summary>
            public IntPtr Texture;

            /// <summary>
            /// Gets the value of the count
            /// </summary>
            public int Count => _count;

            /// <summary>
            /// Gets the value of the byte length
            /// </summary>
            public int ByteLength => _count * sizeof(float);

            /// <summary>
            /// Resets the texture
            /// </summary>
            /// <param name="texture">The texture</param>
            public void Reset(IntPtr texture)
            {
                Texture = texture;
                _count = 0;
            }

            /// <summary>
            /// Adds the vertex using the specified x
            /// </summary>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            /// <param name="u">The </param>
            /// <param name="v">The </param>
            /// <param name="r">The </param>
            /// <param name="g">The </param>
            /// <param name="b">The </param>
            /// <param name="a">The </param>
            public void AddVertex(float x, float y, float u, float v, float r, float g, float b, float a)
            {
                EnsureCapacity(_count + FloatsPerVertex);
                _vertices[_count++] = x;
                _vertices[_count++] = y;
                _vertices[_count++] = u;
                _vertices[_count++] = v;
                _vertices[_count++] = r;
                _vertices[_count++] = g;
                _vertices[_count++] = b;
                _vertices[_count++] = a;
            }

            /// <summary>
            /// Gets the pointer
            /// </summary>
            /// <returns>The int ptr</returns>
            public IntPtr GetPointer()
            {
                if (!_pinned.IsAllocated)
                {
                    _pinned = GCHandle.Alloc(_vertices, GCHandleType.Pinned);
                }

                return _pinned.AddrOfPinnedObject();
            }

            /// <summary>
            /// Releases this instance
            /// </summary>
            public void Release()
            {
                if (_pinned.IsAllocated)
                {
                    _pinned.Free();
                }
            }

            /// <summary>
            /// Ensures the capacity using the specified required
            /// </summary>
            /// <param name="required">The required</param>
            private void EnsureCapacity(int required)
            {
                if (required <= _vertices.Length)
                {
                    return;
                }

                int capacity = _vertices.Length;
                while (capacity < required)
                {
                    capacity *= 2;
                }

                if (_pinned.IsAllocated)
                {
                    _pinned.Free();
                }

                float[] next = new float[capacity];
                Array.Copy(_vertices, 0, next, 0, _count);
                _vertices = next;
            }
        }

        /// <summary>
        /// The program
        /// </summary>
        private static uint _program;
        /// <summary>
        /// The viewport location
        /// </summary>
        private static int _viewportLocation;
        /// <summary>
        /// The sampler location
        /// </summary>
        private static int _samplerLocation;
        /// <summary>
        /// The brightness location
        /// </summary>
        private static int _brightnessLocation;
        /// <summary>
        /// The contrast location
        /// </summary>
        private static int _contrastLocation;
        /// <summary>
        /// The saturation location
        /// </summary>
        private static int _saturationLocation;
        /// <summary>
        /// The gamma location
        /// </summary>
        private static int _gammaLocation;
        /// <summary>
        /// The vignette location
        /// </summary>
        private static int _vignetteLocation;
        /// <summary>
        /// The vao
        /// </summary>
        private static uint _vao;
        /// <summary>
        /// The vbo
        /// </summary>
        private static uint _vbo;
        /// <summary>
        /// The white texture
        /// </summary>
        private static uint _whiteTexture;
        /// <summary>
        /// The white texture pointer
        /// </summary>
        private static IntPtr _whiteTexturePointer;
        /// <summary>
        /// The framebuffer
        /// </summary>
        private static uint _framebuffer;
        /// <summary>
        /// The color texture
        /// </summary>
        private static uint _colorTexture;
        /// <summary>
        /// The target width
        /// </summary>
        private static int _targetWidth;
        /// <summary>
        /// The target height
        /// </summary>
        private static int _targetHeight;
        /// <summary>
        /// The gl batch
        /// </summary>
        private static readonly List<GlBatch> BatchPool = new List<GlBatch>(16);
        /// <summary>
        /// The batch count
        /// </summary>
        private static int _batchCount;
        /// <summary>
        /// The batch draw calls
        /// </summary>
        private static bool _batchDrawCalls = true;
        /// <summary>
        /// The scene object
        /// </summary>
        private static readonly List<SceneObject> SortedScratch = new List<SceneObject>(64);
        /// <summary>
        /// The vector
        /// </summary>
        private static readonly Vector2F[] CornerScratch = new Vector2F[4];
        /// <summary>
        /// The options scratch
        /// </summary>
        [ThreadStatic]
        private static GraphicsRenderOptions _optionsScratch;

        /// <summary>
        ///     Gets whether the OpenGL renderer has been initialized with a current context.
        /// </summary>
        public static bool IsAvailable { get; private set; }

        /// <summary>
        ///     Gets the offscreen color texture from the last rendered frame.
        /// </summary>
        public static IntPtr OutputTexture => _colorTexture == 0 ? IntPtr.Zero : (IntPtr) _colorTexture;

        /// <summary>
        ///     Gets the number of GL batches issued during the last render.
        /// </summary>
        public static int LastDrawCalls { get; private set; }

        /// <summary>
        ///     Gets the number of objects drawn during the last render.
        /// </summary>
        public static int LastObjects { get; private set; }

        /// <summary>Gets the number of objects culled during the last render.</summary>
        public static int LastCulledObjects { get; private set; }

        /// <summary>Gets the number of vertices submitted during the last render.</summary>
        public static int LastVertices { get; private set; }

        /// <summary>
        ///     Creates the shader, vertex buffer and white texture. Must be called with a current GL context.
        /// </summary>
        public static bool Initialize()
        {
            if (IsAvailable)
            {
                return true;
            }

            try
            {
                IGraphicsDevice device = GraphicsRuntime.Device;
                if (device == null)
                {
                    return false;
                }

                uint vertexShader = device.CreateShader(GraphicsShaderStage.Vertex, VertexShaderSource, out bool vertexOk, out string vertexLog);
                if (!vertexOk)
                {
                    Logger.Info("SceneGlRenderer vertex shader error: " + vertexLog);
                    return false;
                }

                uint fragmentShader = device.CreateShader(GraphicsShaderStage.Fragment, FragmentShaderSource, out bool fragmentOk, out string fragmentLog);
                if (!fragmentOk)
                {
                    Logger.Info("SceneGlRenderer fragment shader error: " + fragmentLog);
                    return false;
                }

                _program = device.CreateProgram();
                device.AttachShader(_program, vertexShader);
                device.AttachShader(_program, fragmentShader);
                if (!device.LinkProgram(_program, out string linkLog))
                {
                    Logger.Info("SceneGlRenderer program link error: " + linkLog);
                    return false;
                }

                device.DeleteShader(vertexShader);
                device.DeleteShader(fragmentShader);
                _viewportLocation = device.GetUniformLocation(_program, "uViewport");
                _samplerLocation = device.GetUniformLocation(_program, "uTexture");
                _brightnessLocation = device.GetUniformLocation(_program, "uBrightness");
                _contrastLocation = device.GetUniformLocation(_program, "uContrast");
                _saturationLocation = device.GetUniformLocation(_program, "uSaturation");
                _gammaLocation = device.GetUniformLocation(_program, "uGamma");
                _vignetteLocation = device.GetUniformLocation(_program, "uVignette");

                _vao = device.GenVertexArray();
                _vbo = device.GenBuffer();
                int stride = FloatsPerVertex * sizeof(float);
                device.BindVertexArray(_vao);
                device.BindBuffer(GraphicsBufferTarget.ArrayBuffer, _vbo);
                device.DefineVertexAttribute(0, 2, GraphicsAttributeType.Float, false, stride, 0);
                device.EnableVertexAttribute(0);
                device.DefineVertexAttribute(1, 2, GraphicsAttributeType.Float, false, stride, 2 * sizeof(float));
                device.EnableVertexAttribute(1);
                device.DefineVertexAttribute(2, 4, GraphicsAttributeType.Float, false, stride, 4 * sizeof(float));
                device.EnableVertexAttribute(2);
                device.BindBuffer(GraphicsBufferTarget.ArrayBuffer, 0);
                device.BindVertexArray(0);

                _whiteTexture = CreateWhiteTexture(device);
                _whiteTexturePointer = (IntPtr) _whiteTexture;
                IsAvailable = true;
                return true;
            }
            catch (Exception exception)
            {
                Logger.Info("SceneGlRenderer initialization failed: " + exception.Message);
                EngineDiagnostics.Error("Graphics", "GL_RENDERER_INIT_FAILED",
                    "Scene OpenGL renderer initialization failed.", exception);
                IsAvailable = false;
                return false;
            }
        }

        /// <summary>
        ///     Renders the scene into the offscreen color texture using the active graphics options.
        /// </summary>
        public static bool Render(SceneDocument scene, SceneView view, int width, int height, string projectRoot)
        {
            if (!IsAvailable || scene == null || width <= 0 || height <= 0)
            {
                return false;
            }

            try
            {
                IGraphicsDevice device = GraphicsRuntime.Device;
                if (device == null || !EnsureTarget(width, height, device))
                {
                    return false;
                }

                GraphicsRenderOptions options = _optionsScratch ?? (_optionsScratch = new GraphicsRenderOptions());
                GraphicsRenderConfiguration.CopyCurrentTo(options);
                BeginFrame(options.BatchDrawCalls);
                LastObjects = 0;
                LastDrawCalls = 0;
                LastCulledObjects = 0;
                LastVertices = 0;

                Vector2F worldMin = view.WorldToScreen(new Vector2F(0f, 0f));
                Vector2F worldMax = view.WorldToScreen(scene.WorldSize);
                Vector2F rectMin = new Vector2F(EngineMathF.Min(worldMin.X, worldMax.X), EngineMathF.Min(worldMin.Y, worldMax.Y));
                Vector2F rectMax = new Vector2F(EngineMathF.Max(worldMin.X, worldMax.X), EngineMathF.Max(worldMin.Y, worldMax.Y));
                AddColoredQuad(
                    _whiteTexturePointer,
                    new Vector2F(rectMin.X, rectMin.Y),
                    new Vector2F(rectMax.X, rectMin.Y),
                    new Vector2F(rectMax.X, rectMax.Y),
                    new Vector2F(rectMin.X, rectMax.Y),
                    scene.BackgroundColor);

                float zoom = EngineMathF.Max(0.0001f, EngineMathF.Abs(view.Zoom));
                Bounds2D cullBounds = view.VisibleWorldBounds.Expand(options.CullMarginPixels / zoom);
                SceneRenderUtility.FillSortedForRendering(scene, SortedScratch);
                List<SceneObject> ordered = SortedScratch;
                for (int i = 0; i < ordered.Count; i++)
                {
                    SceneObject sceneObject = ordered[i];
                    SceneWorldTransform transform = SceneHierarchy.Resolve(scene, sceneObject);
                    if (!transform.Visible || sceneObject.Shape == SceneShapeKind.Empty ||
                        sceneObject.Shape == SceneShapeKind.Text)
                    {
                        continue;
                    }

                    if (options.FrustumCulling && !SceneGeometry.GetBounds(sceneObject, transform).Intersects(cullBounds))
                    {
                        LastCulledObjects++;
                        continue;
                    }

                    Vector4F color = sceneObject.Color;
                    if (!transform.Active)
                    {
                        color = new Vector4F(color.X, color.Y, color.Z, color.W * 0.35f);
                    }

                    SceneMaterial2D material = scene.FindMaterial(sceneObject.MaterialId);
                    string texturePath = sceneObject.TexturePath;
                    if (material != null)
                    {
                        color = material.ApplyToColor(color);
                        if (material.AlphaCutoff > 0f && color.W <= material.AlphaCutoff)
                        {
                            LastCulledObjects++;
                            continue;
                        }

                        if (!string.IsNullOrWhiteSpace(material.TexturePath))
                        {
                            texturePath = material.TexturePath;
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(texturePath) && sceneObject.Shape != SceneShapeKind.Line)
                    {
                        IntPtr texture = TextureLibrary.GetOrLoad(texturePath, projectRoot);
                        if (texture != IntPtr.Zero)
                        {
                            AddSprite(sceneObject, transform, view, texture, color, options.PixelPerfect);
                            LastObjects++;
                            continue;
                        }
                    }

                    if (sceneObject.Shape == SceneShapeKind.Line)
                    {
                        AddLine(sceneObject, transform, view, color, options.PixelPerfect);
                        LastObjects++;
                        continue;
                    }

                    Vector2F[] worldPolygon = SceneGeometry.GetWorldPolygon(sceneObject, transform);
                    Vector2F[] screenPolygon = new Vector2F[worldPolygon.Length];
                    for (int p = 0; p < worldPolygon.Length; p++)
                    {
                        Vector2F screen = view.WorldToScreen(worldPolygon[p]);
                        screenPolygon[p] = options.PixelPerfect ? Snap(screen) : screen;
                    }

                    AddConvexPolygon(_whiteTexturePointer, screenPolygon, color);
                    AddPolygonOutline(_whiteTexturePointer, screenPolygon, new Vector4F(0f, 0f, 0f, 0.45f), 1.2f);
                    LastObjects++;
                }

                device.BindFramebuffer(_framebuffer);
                device.SetViewport(0, 0, width, height);
                device.SetCapability(GraphicsCapability.DepthTest, false);
                device.SetCapability(GraphicsCapability.CullFace, false);
                device.SetCapability(GraphicsCapability.Blend, true);
                device.SetBlendEquation(GraphicsBlendEquation.Add);
                device.SetBlendFunction(GraphicsBlendFactor.SourceAlpha, GraphicsBlendFactor.OneMinusSourceAlpha);
                device.SetClearColor(0.055f, 0.06f, 0.07f, 1f);
                device.Clear(GraphicsClearMasks.Color);

                device.UseProgram(_program);
                device.SetUniform2(_program, _viewportLocation, width, height);
                device.SetUniform1(_program, _samplerLocation, 0);
                device.SetUniform1(_program, _brightnessLocation, options.Brightness);
                device.SetUniform1(_program, _contrastLocation, options.Contrast);
                device.SetUniform1(_program, _saturationLocation, options.Saturation);
                device.SetUniform1(_program, _gammaLocation, options.Gamma);
                device.SetUniform1(_program, _vignetteLocation, options.Vignette);
                device.ActiveTexture(0);
                device.BindVertexArray(_vao);
                device.BindBuffer(GraphicsBufferTarget.ArrayBuffer, _vbo);

                for (int i = 0; i < _batchCount; i++)
                {
                    GlBatch batch = BatchPool[i];
                    device.BindTexture((uint) batch.Texture.ToInt64());
                    device.UploadBuffer(GraphicsBufferTarget.ArrayBuffer, batch.GetPointer(), batch.ByteLength,
                        GraphicsBufferUsage.DynamicDraw);
                    device.DrawArrays(GraphicsPrimitiveType.Triangles, 0, batch.Count / FloatsPerVertex);
                    LastDrawCalls++;
                    LastVertices += batch.Count / FloatsPerVertex;
                }

                device.BindBuffer(GraphicsBufferTarget.ArrayBuffer, 0);
                device.BindVertexArray(0);
                device.UseProgram(0);
                device.BindTexture(0);
                device.BindFramebuffer(0);
                return true;
            }
            catch (Exception exception)
            {
                Logger.Info("SceneGlRenderer render failed: " + exception.Message);
                EngineDiagnostics.Error("Graphics", "GL_RENDER_FAILED",
                    "Scene OpenGL render failed.", exception, "size=" + width + "x" + height);
                try
                {
                    GraphicsRuntime.Device?.BindFramebuffer(0);
                }
                catch
                {
                    // Ignore cleanup failures.
                }

                return false;
            }
        }

        /// <summary>
        ///     Drops GPU handles invalidated by a WebGL context loss without issuing delete calls
        ///     against the restored context. Call <see cref="Initialize" /> afterwards to recreate them.
        /// </summary>
        internal static void ResetForContextRestore()
        {
            ResetState();
        }

        /// <summary>
        ///     Releases GL objects owned by the renderer. Must be called while the context is current.
        /// </summary>
        public static void Dispose()
        {
            IsAvailable = false;
            IGraphicsDevice device = GraphicsRuntime.Device;
            try
            {
                if (device != null)
                {
                    if (_program != 0)
                    {
                        device.DeleteProgram(_program);
                    }

                    if (_vao != 0)
                    {
                        device.DeleteVertexArray(_vao);
                    }

                    if (_vbo != 0)
                    {
                        device.DeleteBuffer(_vbo);
                    }

                    if (_whiteTexture != 0)
                    {
                        device.DeleteTexture(_whiteTexture);
                    }

                    if (_colorTexture != 0)
                    {
                        device.DeleteTexture(_colorTexture);
                    }
                }
            }
            catch
            {
                // No active context.
            }

            ResetState();
        }

        /// <summary>
        /// Resets the state
        /// </summary>
        private static void ResetState()
        {
            IsAvailable = false;
            for (int i = 0; i < BatchPool.Count; i++)
            {
                BatchPool[i].Release();
            }

            BatchPool.Clear();
            _batchCount = 0;
            _program = 0;
            _viewportLocation = 0;
            _samplerLocation = 0;
            _brightnessLocation = 0;
            _contrastLocation = 0;
            _saturationLocation = 0;
            _gammaLocation = 0;
            _vignetteLocation = 0;
            _vao = 0;
            _vbo = 0;
            _whiteTexture = 0;
            _whiteTexturePointer = IntPtr.Zero;
            _framebuffer = 0;
            _colorTexture = 0;
            _targetWidth = 0;
            _targetHeight = 0;
        }

        /// <summary>
        /// Begins the frame using the specified batch draw calls
        /// </summary>
        /// <param name="batchDrawCalls">The batch draw calls</param>
        private static void BeginFrame(bool batchDrawCalls)
        {
            _batchDrawCalls = batchDrawCalls;
            _batchCount = 0;
        }

        /// <summary>
        /// Gets the batch using the specified texture
        /// </summary>
        /// <param name="texture">The texture</param>
        /// <returns>The batch</returns>
        private static GlBatch GetBatch(IntPtr texture)
        {
            if (_batchDrawCalls && _batchCount > 0 && BatchPool[_batchCount - 1].Texture == texture)
            {
                return BatchPool[_batchCount - 1];
            }

            GlBatch batch;
            if (_batchCount < BatchPool.Count)
            {
                batch = BatchPool[_batchCount];
            }
            else
            {
                batch = new GlBatch();
                BatchPool.Add(batch);
            }

            _batchCount++;
            batch.Reset(texture);
            return batch;
        }

        /// <summary>
        /// Creates the white texture using the specified device
        /// </summary>
        /// <param name="device">The device</param>
        /// <returns>The uint</returns>
        private static uint CreateWhiteTexture(IGraphicsDevice device)
        {
            byte[] pixel = {255, 255, 255, 255};
            GCHandle handle = GCHandle.Alloc(pixel, GCHandleType.Pinned);
            uint texture = 0;
            try
            {
                texture = device.GenTexture();
                device.ActiveTexture(0);
                device.BindTexture(texture);
                device.UploadTexture2D(1, 1, handle.AddrOfPinnedObject(), GraphicsTextureFilter.Nearest, GraphicsTextureWrap.ClampToEdge);
                device.BindTexture(0);
                return texture;
            }
            finally
            {
                handle.Free();
            }
        }

        /// <summary>
        /// Ensures the target using the specified width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="device">The device</param>
        /// <returns>The bool</returns>
        private static bool EnsureTarget(int width, int height, IGraphicsDevice device)
        {
            if (_framebuffer == 0)
            {
                _framebuffer = device.GenFramebuffer();
            }

            if (_colorTexture == 0)
            {
                _colorTexture = device.GenTexture();
            }

            if (_targetWidth == width && _targetHeight == height)
            {
                return true;
            }

            byte[] zeros = new byte[width * height * 4];
            GCHandle handle = GCHandle.Alloc(zeros, GCHandleType.Pinned);
            try
            {
                device.BindTexture(_colorTexture);
                device.UploadTexture2D(width, height, handle.AddrOfPinnedObject(), GraphicsTextureFilter.Linear, GraphicsTextureWrap.ClampToEdge);
                device.BindTexture(0);
            }
            finally
            {
                handle.Free();
            }

            device.BindFramebuffer(_framebuffer);
            device.AttachColorTexture(_colorTexture);
            device.BindFramebuffer(0);
            _targetWidth = width;
            _targetHeight = height;
            return true;
        }

        /// <summary>
        /// Adds the vertex using the specified batch
        /// </summary>
        /// <param name="batch">The batch</param>
        /// <param name="position">The position</param>
        /// <param name="uv">The uv</param>
        /// <param name="color">The color</param>
        private static void AddVertex(GlBatch batch, Vector2F position, Vector2F uv, Vector4F color)
        {
            batch.AddVertex(position.X, position.Y, uv.X, uv.Y, color.X, color.Y, color.Z, color.W);
        }

        /// <summary>
        /// Adds the colored quad using the specified texture
        /// </summary>
        /// <param name="texture">The texture</param>
        /// <param name="p1">The </param>
        /// <param name="p2">The </param>
        /// <param name="p3">The </param>
        /// <param name="p4">The </param>
        /// <param name="color">The color</param>
        private static void AddColoredQuad(IntPtr texture, Vector2F p1, Vector2F p2, Vector2F p3, Vector2F p4, Vector4F color)
        {
            GlBatch batch = GetBatch(texture);
            AddVertex(batch, p1, new Vector2F(0f, 0f), color);
            AddVertex(batch, p2, new Vector2F(0f, 0f), color);
            AddVertex(batch, p3, new Vector2F(0f, 0f), color);
            AddVertex(batch, p1, new Vector2F(0f, 0f), color);
            AddVertex(batch, p3, new Vector2F(0f, 0f), color);
            AddVertex(batch, p4, new Vector2F(0f, 0f), color);
        }

        /// <summary>
        /// Adds the convex polygon using the specified texture
        /// </summary>
        /// <param name="texture">The texture</param>
        /// <param name="points">The points</param>
        /// <param name="color">The color</param>
        private static void AddConvexPolygon(IntPtr texture, Vector2F[] points, Vector4F color)
        {
            GlBatch batch = GetBatch(texture);
            for (int i = 1; i < points.Length - 1; i++)
            {
                AddVertex(batch, points[0], new Vector2F(0f, 0f), color);
                AddVertex(batch, points[i], new Vector2F(0f, 0f), color);
                AddVertex(batch, points[i + 1], new Vector2F(0f, 0f), color);
            }
        }

        /// <summary>
        /// Adds the polygon outline using the specified texture
        /// </summary>
        /// <param name="texture">The texture</param>
        /// <param name="points">The points</param>
        /// <param name="color">The color</param>
        /// <param name="thickness">The thickness</param>
        private static void AddPolygonOutline(IntPtr texture, Vector2F[] points, Vector4F color, float thickness)
        {
            for (int i = 0; i < points.Length; i++)
            {
                Vector2F a = points[i];
                Vector2F b = points[(i + 1) % points.Length];
                AddSegmentQuad(texture, a, b, color, thickness);
            }
        }

        /// <summary>
        /// Adds the segment quad using the specified texture
        /// </summary>
        /// <param name="texture">The texture</param>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="color">The color</param>
        /// <param name="thickness">The thickness</param>
        private static void AddSegmentQuad(IntPtr texture, Vector2F a, Vector2F b, Vector4F color, float thickness)
        {
            float dx = b.X - a.X;
            float dy = b.Y - a.Y;
            float length = EngineMathF.Sqrt(dx * dx + dy * dy);
            if (length < 0.0001f)
            {
                return;
            }

            float half = EngineMathF.Max(0.5f, thickness * 0.5f);
            float nx = -dy / length * half;
            float ny = dx / length * half;
            Vector2F p1 = new Vector2F(a.X + nx, a.Y + ny);
            Vector2F p2 = new Vector2F(b.X + nx, b.Y + ny);
            Vector2F p3 = new Vector2F(b.X - nx, b.Y - ny);
            Vector2F p4 = new Vector2F(a.X - nx, a.Y - ny);
            AddColoredQuad(texture, p1, p2, p3, p4, color);
        }

        /// <summary>
        /// Adds the line using the specified scene object
        /// </summary>
        /// <param name="sceneObject">The scene object</param>
        /// <param name="view">The view</param>
        /// <param name="color">The color</param>
        /// <param name="pixelPerfect">The pixel perfect</param>
        private static void AddLine(SceneObject sceneObject, SceneWorldTransform transform, SceneView view,
            Vector4F color, bool pixelPerfect)
        {
            SceneGeometry.GetLineEndpoints(sceneObject, transform, out Vector2F worldStart, out Vector2F worldEnd);
            Vector2F start = view.WorldToScreen(worldStart);
            Vector2F end = view.WorldToScreen(worldEnd);
            if (pixelPerfect)
            {
                start = Snap(start);
                end = Snap(end);
            }

            float scale = EngineMathF.Max(EngineMathF.Abs(transform.Scale.X), EngineMathF.Abs(transform.Scale.Y));
            float thickness = EngineMathF.Max(1f, sceneObject.LineThickness * scale * Math.Abs(view.Zoom));
            AddSegmentQuad(_whiteTexturePointer, start, end, color, thickness);
        }

        /// <summary>
        /// Adds the sprite using the specified scene object
        /// </summary>
        /// <param name="sceneObject">The scene object</param>
        /// <param name="view">The view</param>
        /// <param name="texture">The texture</param>
        /// <param name="color">The color</param>
        /// <param name="pixelPerfect">The pixel perfect</param>
        private static void AddSprite(SceneObject sceneObject, SceneWorldTransform transform, SceneView view,
            IntPtr texture, Vector4F color, bool pixelPerfect)
        {
            SceneGeometry.FillWorldCorners(sceneObject, CornerScratch, transform);
            Vector2F p1 = view.WorldToScreen(CornerScratch[0]);
            Vector2F p2 = view.WorldToScreen(CornerScratch[1]);
            Vector2F p3 = view.WorldToScreen(CornerScratch[2]);
            Vector2F p4 = view.WorldToScreen(CornerScratch[3]);
            if (pixelPerfect)
            {
                p1 = Snap(p1);
                p2 = Snap(p2);
                p3 = Snap(p3);
                p4 = Snap(p4);
            }

            SceneRenderUtility.GetSpriteUV(sceneObject, out float u0, out float v0, out float u1, out float v1);
            GlBatch batch = GetBatch(texture);
            AddVertex(batch, p1, new Vector2F(u0, v0), color);
            AddVertex(batch, p2, new Vector2F(u1, v0), color);
            AddVertex(batch, p3, new Vector2F(u1, v1), color);
            AddVertex(batch, p1, new Vector2F(u0, v0), color);
            AddVertex(batch, p3, new Vector2F(u1, v1), color);
            AddVertex(batch, p4, new Vector2F(u0, v1), color);
        }

        /// <summary>
        /// Snaps the point
        /// </summary>
        /// <param name="point">The point</param>
        /// <returns>The vector</returns>
        private static Vector2F Snap(Vector2F point) =>
            new Vector2F(EngineMathF.Round(point.X), EngineMathF.Round(point.Y));
    }
}
