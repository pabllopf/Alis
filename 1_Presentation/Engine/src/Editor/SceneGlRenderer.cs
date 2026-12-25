using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Logging;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Enums;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     OpenGL batched 2D renderer that draws the runtime Game View into an offscreen framebuffer.
    /// </summary>
    public static class SceneGlRenderer
    {
        private const int FloatsPerVertex = 8;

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

        private const string FragmentShaderSource = @"
            #version 330 core
            uniform sampler2D uTexture;
            in vec2 vUv;
            in vec4 vColor;
            out vec4 FragColor;
            void main()
            {
                FragColor = texture(uTexture, vUv) * vColor;
            }";

        private sealed class GlBatch
        {
            public IntPtr Texture;
            public List<float> Vertices = new List<float>(256);
        }

        private static uint _program;
        private static int _viewportLocation;
        private static int _samplerLocation;
        private static uint _vao;
        private static uint _vbo;
        private static uint _whiteTexture;
        private static IntPtr _whiteTexturePointer;
        private static uint _framebuffer;
        private static uint _colorTexture;
        private static int _targetWidth;
        private static int _targetHeight;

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
                uint vertexShader = Gl.GlCreateShader(ShaderType.VertexShader);
                Gl.ShaderSource(vertexShader, VertexShaderSource);
                Gl.GlCompileShader(vertexShader);
                if (!Gl.GetShaderCompileStatus(vertexShader))
                {
                    Logger.Info("SceneGlRenderer vertex shader error: " + Gl.GetShaderInfoLog(vertexShader));
                    return false;
                }

                uint fragmentShader = Gl.GlCreateShader(ShaderType.FragmentShader);
                Gl.ShaderSource(fragmentShader, FragmentShaderSource);
                Gl.GlCompileShader(fragmentShader);
                if (!Gl.GetShaderCompileStatus(fragmentShader))
                {
                    Logger.Info("SceneGlRenderer fragment shader error: " + Gl.GetShaderInfoLog(fragmentShader));
                    return false;
                }

                _program = Gl.GlCreateProgram();
                Gl.GlAttachShader(_program, vertexShader);
                Gl.GlAttachShader(_program, fragmentShader);
                Gl.GlLinkProgram(_program);
                if (!Gl.GetProgramLinkStatus(_program))
                {
                    Logger.Info("SceneGlRenderer program link error: " + Gl.GetProgramInfoLog(_program));
                    return false;
                }

                Gl.GlDeleteShader(vertexShader);
                Gl.GlDeleteShader(fragmentShader);
                _viewportLocation = Gl.GlGetUniformLocation(_program, "uViewport");
                _samplerLocation = Gl.GlGetUniformLocation(_program, "uTexture");

                _vao = Gl.GenVertexArray();
                _vbo = Gl.GenBuffer();
                int stride = FloatsPerVertex * sizeof(float);
                Gl.GlBindVertexArray(_vao);
                Gl.GlBindBuffer(BufferTarget.ArrayBuffer, _vbo);
                Gl.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, stride, IntPtr.Zero);
                Gl.EnableVertexAttribArray(0);
                Gl.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, stride, new IntPtr(2 * sizeof(float)));
                Gl.EnableVertexAttribArray(1);
                Gl.VertexAttribPointer(2, 4, VertexAttribPointerType.Float, false, stride, new IntPtr(4 * sizeof(float)));
                Gl.EnableVertexAttribArray(2);
                Gl.GlBindBuffer(BufferTarget.ArrayBuffer, 0);
                Gl.GlBindVertexArray(0);

                _whiteTexture = CreateWhiteTexture();
                _whiteTexturePointer = (IntPtr) _whiteTexture;
                IsAvailable = true;
                return true;
            }
            catch (Exception exception)
            {
                Logger.Info("SceneGlRenderer initialization failed: " + exception.Message);
                IsAvailable = false;
                return false;
            }
        }

        /// <summary>
        ///     Renders the scene into the offscreen color texture.
        /// </summary>
        public static bool Render(SceneDocument scene, SceneView view, int width, int height, string projectRoot)
        {
            if (!IsAvailable || scene == null || width <= 0 || height <= 0)
            {
                return false;
            }

            try
            {
                if (!EnsureTarget(width, height))
                {
                    return false;
                }

                List<GlBatch> batches = new List<GlBatch>();
                LastObjects = 0;

                Vector2F worldMin = view.WorldToScreen(new Vector2F(0f, 0f));
                Vector2F worldMax = view.WorldToScreen(scene.WorldSize);
                Vector2F rectMin = new Vector2F(MathF.Min(worldMin.X, worldMax.X), MathF.Min(worldMin.Y, worldMax.Y));
                Vector2F rectMax = new Vector2F(MathF.Max(worldMin.X, worldMax.X), MathF.Max(worldMin.Y, worldMax.Y));
                AddColoredQuad(
                    batches,
                    _whiteTexturePointer,
                    new Vector2F(rectMin.X, rectMin.Y),
                    new Vector2F(rectMax.X, rectMin.Y),
                    new Vector2F(rectMax.X, rectMax.Y),
                    new Vector2F(rectMin.X, rectMax.Y),
                    scene.BackgroundColor);

                List<SceneObject> ordered = SceneRenderer.SortForRendering(scene);
                Bounds2D cullBounds = view.VisibleWorldBounds.Expand(64f / MathF.Max(0.0001f, view.Zoom));
                for (int i = 0; i < ordered.Count; i++)
                {
                    SceneObject sceneObject = ordered[i];
                    if (!sceneObject.Visible || sceneObject.Shape == SceneShapeKind.Empty || sceneObject.Shape == SceneShapeKind.Text)
                    {
                        continue;
                    }

                    if (!SceneGeometry.GetBounds(sceneObject).Intersects(cullBounds))
                    {
                        continue;
                    }

                    Vector4F color = sceneObject.Color;
                    if (!sceneObject.Active)
                    {
                        color = new Vector4F(color.X, color.Y, color.Z, color.W * 0.35f);
                    }

                    if (!string.IsNullOrWhiteSpace(sceneObject.TexturePath) && sceneObject.Shape != SceneShapeKind.Line)
                    {
                        IntPtr texture = TextureLibrary.GetOrLoad(sceneObject.TexturePath, projectRoot);
                        if (texture != IntPtr.Zero)
                        {
                            AddSprite(batches, sceneObject, view, texture, color);
                            LastObjects++;
                            continue;
                        }
                    }

                    if (sceneObject.Shape == SceneShapeKind.Line)
                    {
                        AddLine(batches, sceneObject, view, color);
                        LastObjects++;
                        continue;
                    }

                    Vector2F[] worldPolygon = SceneGeometry.GetWorldPolygon(sceneObject);
                    if (worldPolygon.Length < 3)
                    {
                        continue;
                    }

                    Vector2F[] screenPolygon = new Vector2F[worldPolygon.Length];
                    for (int p = 0; p < worldPolygon.Length; p++)
                    {
                        screenPolygon[p] = view.WorldToScreen(worldPolygon[p]);
                    }

                    AddConvexPolygon(batches, _whiteTexturePointer, screenPolygon, color);
                    AddPolygonOutline(batches, _whiteTexturePointer, screenPolygon, new Vector4F(0f, 0f, 0f, 0.45f), 1.2f);
                    LastObjects++;
                }

                Gl.GlBindFramebuffer(FramebufferTarget.Framebuffer, _framebuffer);
                Gl.GlViewport(0, 0, width, height);
                Gl.GlDisable(EnableCap.DepthTest);
                Gl.GlDisable(EnableCap.CullFace);
                Gl.GlEnable(EnableCap.Blend);
                Gl.GlBlendFunc(BlendingFactorSrc.SrcAlpha, BlendingFactorDest.OneMinusSrcAlpha);
                Gl.GlClearColor(0.055f, 0.06f, 0.07f, 1f);
                Gl.GlClear(ClearBufferMasks.ColorBufferBit);

                Gl.GlUseProgram(_program);
                Gl.GlUniform2F(_viewportLocation, width, height);
                Gl.GlUniform1I(_samplerLocation, 0);
                Gl.GlActiveTexture(TextureUnit.Texture0);
                Gl.GlBindVertexArray(_vao);
                Gl.GlBindBuffer(BufferTarget.ArrayBuffer, _vbo);

                LastDrawCalls = 0;
                for (int i = 0; i < batches.Count; i++)
                {
                    GlBatch batch = batches[i];
                    if (batch.Vertices.Count < FloatsPerVertex * 3)
                    {
                        continue;
                    }

                    Gl.GlBindTexture(TextureTarget.Texture2D, (uint) batch.Texture.ToInt64());
                    Gl.GlBufferDataSpan(BufferTarget.ArrayBuffer, CollectionsMarshal.AsSpan(batch.Vertices), BufferUsageHint.DynamicDraw);
                    Gl.GlDrawArrays(PrimitiveType.Triangles, 0, batch.Vertices.Count / FloatsPerVertex);
                    LastDrawCalls++;
                }

                Gl.GlBindBuffer(BufferTarget.ArrayBuffer, 0);
                Gl.GlBindVertexArray(0);
                Gl.GlUseProgram(0);
                Gl.GlBindTexture(TextureTarget.Texture2D, 0);
                Gl.GlBindFramebuffer(FramebufferTarget.Framebuffer, 0);
                return true;
            }
            catch (Exception exception)
            {
                Logger.Info("SceneGlRenderer render failed: " + exception.Message);
                try
                {
                    Gl.GlBindFramebuffer(FramebufferTarget.Framebuffer, 0);
                }
                catch
                {
                    // Ignore cleanup failures.
                }

                return false;
            }
        }

        /// <summary>
        ///     Releases GL objects owned by the renderer. Must be called while the context is current.
        /// </summary>
        public static void Dispose()
        {
            IsAvailable = false;
            try
            {
                if (_program != 0)
                {
                    Gl.GlDeleteProgram(_program);
                }

                if (_vao != 0)
                {
                    Gl.DeleteVertexArray(_vao);
                }

                if (_vbo != 0)
                {
                    Gl.DeleteBuffer(_vbo);
                }

                if (_whiteTexture != 0)
                {
                    Gl.DeleteTexture(_whiteTexture);
                }

                if (_colorTexture != 0)
                {
                    Gl.DeleteTexture(_colorTexture);
                }
            }
            catch
            {
                // No active context.
            }

            _program = 0;
            _vao = 0;
            _vbo = 0;
            _whiteTexture = 0;
            _whiteTexturePointer = IntPtr.Zero;
            _framebuffer = 0;
            _colorTexture = 0;
            _targetWidth = 0;
            _targetHeight = 0;
        }

        private static uint CreateWhiteTexture()
        {
            byte[] pixel = {255, 255, 255, 255};
            GCHandle handle = GCHandle.Alloc(pixel, GCHandleType.Pinned);
            uint texture = 0;
            try
            {
                texture = Gl.GenTexture();
                Gl.GlBindTexture(TextureTarget.Texture2D, texture);
                Gl.GlPixelStorei(StoreParameter.UnpackAlignment, 1);
                Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, TextureParameter.ClampToEdge);
                Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, TextureParameter.ClampToEdge);
                Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, TextureParameter.Nearest);
                Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, TextureParameter.Nearest);
                Gl.GlTexImage2D(
                    TextureTarget.Texture2D,
                    0,
                    PixelInternalFormat.Rgba,
                    1,
                    1,
                    0,
                    PixelFormat.Rgba,
                    PixelType.UnsignedByte,
                    handle.AddrOfPinnedObject());
                Gl.GlBindTexture(TextureTarget.Texture2D, 0);
                return texture;
            }
            finally
            {
                handle.Free();
            }
        }

        private static bool EnsureTarget(int width, int height)
        {
            if (_framebuffer == 0)
            {
                _framebuffer = Gl.GenFramebuffer();
            }

            if (_colorTexture == 0)
            {
                _colorTexture = Gl.GenTexture();
            }

            if (_targetWidth == width && _targetHeight == height)
            {
                return true;
            }

            byte[] zeros = new byte[width * height * 4];
            GCHandle handle = GCHandle.Alloc(zeros, GCHandleType.Pinned);
            try
            {
                Gl.GlBindTexture(TextureTarget.Texture2D, _colorTexture);
                Gl.GlPixelStorei(StoreParameter.UnpackAlignment, 1);
                Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, TextureParameter.ClampToEdge);
                Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, TextureParameter.ClampToEdge);
                Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, TextureParameter.Linear);
                Gl.GlTexParameteri(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, TextureParameter.Linear);
                Gl.GlTexImage2D(
                    TextureTarget.Texture2D,
                    0,
                    PixelInternalFormat.Rgba,
                    width,
                    height,
                    0,
                    PixelFormat.Rgba,
                    PixelType.UnsignedByte,
                    handle.AddrOfPinnedObject());
                Gl.GlBindTexture(TextureTarget.Texture2D, 0);
            }
            finally
            {
                handle.Free();
            }

            Gl.GlBindFramebuffer(FramebufferTarget.Framebuffer, _framebuffer);
            Gl.GlFramebufferTexture2D(
                FramebufferTarget.Framebuffer,
                FramebufferAttachment.ColorAttachment0,
                TextureTarget.Texture2D,
                _colorTexture,
                0);
            Gl.GlBindFramebuffer(FramebufferTarget.Framebuffer, 0);
            _targetWidth = width;
            _targetHeight = height;
            return true;
        }

        private static GlBatch GetBatch(List<GlBatch> batches, IntPtr texture)
        {
            if (batches.Count > 0 && batches[batches.Count - 1].Texture == texture)
            {
                return batches[batches.Count - 1];
            }

            GlBatch batch = new GlBatch {Texture = texture};
            batches.Add(batch);
            return batch;
        }

        private static void AddVertex(List<float> vertices, Vector2F position, Vector2F uv, Vector4F color)
        {
            vertices.Add(position.X);
            vertices.Add(position.Y);
            vertices.Add(uv.X);
            vertices.Add(uv.Y);
            vertices.Add(color.X);
            vertices.Add(color.Y);
            vertices.Add(color.Z);
            vertices.Add(color.W);
        }

        private static void AddTriangle(List<GlBatch> batches, IntPtr texture, Vector2F a, Vector2F b, Vector2F c, Vector4F color)
        {
            GlBatch batch = GetBatch(batches, texture);
            AddVertex(batch.Vertices, a, new Vector2F(0f, 0f), color);
            AddVertex(batch.Vertices, b, new Vector2F(0f, 0f), color);
            AddVertex(batch.Vertices, c, new Vector2F(0f, 0f), color);
        }

        private static void AddColoredQuad(List<GlBatch> batches, IntPtr texture, Vector2F p1, Vector2F p2, Vector2F p3, Vector2F p4, Vector4F color)
        {
            GlBatch batch = GetBatch(batches, texture);
            AddVertex(batch.Vertices, p1, new Vector2F(0f, 0f), color);
            AddVertex(batch.Vertices, p2, new Vector2F(0f, 0f), color);
            AddVertex(batch.Vertices, p3, new Vector2F(0f, 0f), color);
            AddVertex(batch.Vertices, p1, new Vector2F(0f, 0f), color);
            AddVertex(batch.Vertices, p3, new Vector2F(0f, 0f), color);
            AddVertex(batch.Vertices, p4, new Vector2F(0f, 0f), color);
        }

        private static void AddConvexPolygon(List<GlBatch> batches, IntPtr texture, Vector2F[] points, Vector4F color)
        {
            if (points.Length < 3)
            {
                return;
            }

            GlBatch batch = GetBatch(batches, texture);
            for (int i = 1; i < points.Length - 1; i++)
            {
                AddVertex(batch.Vertices, points[0], new Vector2F(0f, 0f), color);
                AddVertex(batch.Vertices, points[i], new Vector2F(0f, 0f), color);
                AddVertex(batch.Vertices, points[i + 1], new Vector2F(0f, 0f), color);
            }
        }

        private static void AddPolygonOutline(List<GlBatch> batches, IntPtr texture, Vector2F[] points, Vector4F color, float thickness)
        {
            if (points.Length < 2)
            {
                return;
            }

            for (int i = 0; i < points.Length; i++)
            {
                Vector2F a = points[i];
                Vector2F b = points[(i + 1) % points.Length];
                AddSegmentQuad(batches, texture, a, b, color, thickness);
            }
        }

        private static void AddSegmentQuad(List<GlBatch> batches, IntPtr texture, Vector2F a, Vector2F b, Vector4F color, float thickness)
        {
            float dx = b.X - a.X;
            float dy = b.Y - a.Y;
            float length = MathF.Sqrt(dx * dx + dy * dy);
            if (length < 0.0001f)
            {
                return;
            }

            float half = MathF.Max(0.5f, thickness * 0.5f);
            float nx = -dy / length * half;
            float ny = dx / length * half;
            Vector2F p1 = new Vector2F(a.X + nx, a.Y + ny);
            Vector2F p2 = new Vector2F(b.X + nx, b.Y + ny);
            Vector2F p3 = new Vector2F(b.X - nx, b.Y - ny);
            Vector2F p4 = new Vector2F(a.X - nx, a.Y - ny);
            AddColoredQuad(batches, texture, p1, p2, p3, p4, color);
        }

        private static void AddLine(List<GlBatch> batches, SceneObject sceneObject, SceneView view, Vector4F color)
        {
            SceneGeometry.GetLineEndpoints(sceneObject, out Vector2F worldStart, out Vector2F worldEnd);
            Vector2F start = view.WorldToScreen(worldStart);
            Vector2F end = view.WorldToScreen(worldEnd);
            float scale = MathF.Max(MathF.Abs(sceneObject.Scale.X), MathF.Abs(sceneObject.Scale.Y));
            float thickness = MathF.Max(1f, sceneObject.LineThickness * scale * view.Zoom);
            AddSegmentQuad(batches, _whiteTexturePointer, start, end, color, thickness);
        }

        private static void AddSprite(List<GlBatch> batches, SceneObject sceneObject, SceneView view, IntPtr texture, Vector4F color)
        {
            Vector2F[] corners = SceneGeometry.GetWorldCorners(sceneObject);
            Vector2F p1 = view.WorldToScreen(corners[0]);
            Vector2F p2 = view.WorldToScreen(corners[1]);
            Vector2F p3 = view.WorldToScreen(corners[2]);
            Vector2F p4 = view.WorldToScreen(corners[3]);
            SceneRenderer.GetSpriteUV(sceneObject, out float u0, out float v0, out float u1, out float v1);
            GlBatch batch = GetBatch(batches, texture);
            AddVertex(batch.Vertices, p1, new Vector2F(u0, v0), color);
            AddVertex(batch.Vertices, p2, new Vector2F(u1, v0), color);
            AddVertex(batch.Vertices, p3, new Vector2F(u1, v1), color);
            AddVertex(batch.Vertices, p1, new Vector2F(u0, v0), color);
            AddVertex(batch.Vertices, p3, new Vector2F(u1, v1), color);
            AddVertex(batch.Vertices, p4, new Vector2F(u0, v1), color);
        }
    }
}
