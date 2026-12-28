//  --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:UiRenderer.cs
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
using System.Collections.Generic;
using Alis.Core.Aspect.Math;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Enums;

namespace Alis.Core.Graphic.Ui
{
    /// <summary>
    ///     Draws the immediate-mode <see cref="UiBatch" /> on top of the scene with a tiny
    ///     OpenGL 3.3 pipeline: solid colored triangles for rectangles and lines, and textured
    ///     triangles for the embedded bitmap font.
    /// </summary>
    public static class UiRenderer
    {
        /// <summary>Floats per vertex for solid geometry: x, y, r, g, b, a.</summary>
        private const int SolidFloatsPerVertex = 6;

        /// <summary>Floats per vertex for textured text geometry: x, y, r, g, b, a, u, v.</summary>
        private const int TextFloatsPerVertex = 8;

        /// <summary>Shader that converts pixel coordinates (top-left origin) to normalized device coordinates.</summary>
        private const string SolidVertexShader = @"
            #version 330 core
            layout (location = 0) in vec2 aPos;
            layout (location = 1) in vec4 aColor;
            out vec4 vColor;
            uniform vec2 uViewport;
            void main()
            {
                vec2 ndc = vec2(aPos.x / uViewport.x * 2.0 - 1.0, 1.0 - aPos.y / uViewport.y * 2.0);
                gl_Position = vec4(ndc, 0.0, 1.0);
                vColor = aColor;
            }";

        /// <summary>Fragment shader for solid colored geometry.</summary>
        private const string SolidFragmentShader = @"
            #version 330 core
            in vec4 vColor;
            out vec4 FragColor;
            void main()
            {
                FragColor = vColor;
            }";

        /// <summary>Vertex shader for textured UI images (portraits, icons and backgrounds).</summary>
        private const string ImageVertexShader = @"
            #version 330 core
            layout (location = 0) in vec2 aPos;
            layout (location = 1) in vec4 aColor;
            layout (location = 2) in vec2 aUv;
            out vec4 vColor;
            out vec2 vUv;
            uniform vec2 uViewport;
            void main()
            {
                vec2 ndc = vec2(aPos.x / uViewport.x * 2.0 - 1.0, 1.0 - aPos.y / uViewport.y * 2.0);
                gl_Position = vec4(ndc, 0.0, 1.0);
                vColor = aColor;
                vUv = aUv;
            }";

        /// <summary>Fragment shader for textured UI images.</summary>
        private const string ImageFragmentShader = @"
            #version 330 core
            in vec4 vColor;
            in vec2 vUv;
            out vec4 FragColor;
            uniform sampler2D uImage;
            void main()
            {
                FragColor = texture(uImage, vUv) * vColor;
            }";

        /// <summary>Shader for bitmap font glyphs.</summary>
        private const string TextVertexShader = @"
            #version 330 core
            layout (location = 0) in vec2 aPos;
            layout (location = 1) in vec4 aColor;
            layout (location = 2) in vec2 aUv;
            out vec4 vColor;
            out vec2 vUv;
            uniform vec2 uViewport;
            void main()
            {
                vec2 ndc = vec2(aPos.x / uViewport.x * 2.0 - 1.0, 1.0 - aPos.y / uViewport.y * 2.0);
                gl_Position = vec4(ndc, 0.0, 1.0);
                vColor = aColor;
                vUv = aUv;
            }";

        /// <summary>Fragment shader for bitmap font glyphs.</summary>
        private const string TextFragmentShader = @"
            #version 330 core
            in vec4 vColor;
            in vec2 vUv;
            out vec4 FragColor;
            uniform sampler2D uFont;
            void main()
            {
                float coverage = texture(uFont, vUv).a;
                FragColor = vec4(vColor.rgb, vColor.a * coverage);
            }";

        /// <summary>Program used for solid rectangles and lines.</summary>
        private static uint _solidProgram;

        /// <summary>Uniform location of the viewport size in the solid program.</summary>
        private static int _solidViewportLocation;

        /// <summary>Vertex array used for solid geometry.</summary>
        private static uint _solidVao;

        /// <summary>Vertex buffer used for solid geometry.</summary>
        private static uint _solidVbo;

        /// <summary>Program used for bitmap text.</summary>
        private static uint _textProgram;

        /// <summary>Uniform location of the viewport size in the text program.</summary>
        private static int _textViewportLocation;

        /// <summary>Cached uniform location of the font atlas sampler.</summary>
        private static int _textSamplerLocation;

        /// <summary>Vertex array used for text geometry.</summary>
        private static uint _textVao;

        /// <summary>Vertex buffer used for text geometry.</summary>
        private static uint _textVbo;

        /// <summary>GPU texture holding the generated font atlas.</summary>
        private static uint _fontTexture;

        /// <summary>Program used for textured UI images.</summary>
        private static uint _imageProgram;

        /// <summary>Uniform location of the viewport size in the image program.</summary>
        private static int _imageViewportLocation;

        /// <summary>Cached uniform location of the image sampler.</summary>
        private static int _imageSamplerLocation;

        /// <summary>Vertex array used for textured images.</summary>
        private static uint _imageVao;

        /// <summary>Vertex buffer used for textured images.</summary>
        private static uint _imageVbo;

        /// <summary>GPU textures uploaded for UI images, keyed by image instance.</summary>
        private static readonly Dictionary<Image, uint> _imageTextures = new Dictionary<Image, uint>();

        /// <summary>Whether GPU resources have been created.</summary>
        private static bool _initialized;

        /// <summary>GL resolver generation for which UI GPU resources were created.</summary>
        private static int _resourceGeneration = -1;

        /// <summary>Reusable vertex staging buffer for solid geometry.</summary>
        private static float[] _solidVertices = new float[SolidFloatsPerVertex * 6 * 64];

        /// <summary>Number of floats currently written into <see cref="_solidVertices" />.</summary>
        private static int _solidCount;

        /// <summary>Reusable vertex staging buffer for text geometry.</summary>
        private static float[] _textVertices = new float[TextFloatsPerVertex * 6 * 128];

        /// <summary>Number of floats currently written into <see cref="_textVertices" />.</summary>
        private static int _textCount;

        /// <summary>Reusable vertex staging buffer for image geometry.</summary>
        private static float[] _imageVertices = new float[TextFloatsPerVertex * 6 * 16];

        /// <summary>Number of floats currently written into <see cref="_imageVertices" />.</summary>
        private static int _imageCount;

        /// <summary>Gets the number of solid quads rendered during the last call. Useful for diagnostics and tests.</summary>
        public static int LastRectCount { get; private set; }

        /// <summary>Gets the number of line segments rendered during the last call.</summary>
        public static int LastLineCount { get; private set; }

        /// <summary>Gets the number of text commands rendered during the last call.</summary>
        public static int LastTextCount { get; private set; }

        /// <summary>Gets the number of image commands rendered during the last call.</summary>
        public static int LastImageCount { get; private set; }

        /// <summary>
        ///     Renders and clears the batch. Does nothing when the batch is empty so the render
        ///     pass is not touched when no UI is queued.
        /// </summary>
        /// <param name="batch">The command batch to render.</param>
        /// <param name="viewportWidth">Logical viewport width in pixels.</param>
        /// <param name="viewportHeight">Logical viewport height in pixels.</param>
        public static void Render(UiBatch batch, int viewportWidth, int viewportHeight)
        {
            if (batch == null)
            {
                return;
            }

            if (batch.Count == 0)
            {
                LastRectCount = 0;
                LastLineCount = 0;
                LastTextCount = 0;
                LastImageCount = 0;
                return;
            }

            LastRectCount = batch.Rects.Count;
            LastLineCount = batch.Lines.Count;
            LastTextCount = batch.Texts.Count;
            LastImageCount = batch.Images.Count;

            if (viewportWidth <= 0 || viewportHeight <= 0)
            {
                batch.Clear();
                return;
            }

            EnsureInitialized();

            _solidCount = 0;
            _textCount = 0;
            _imageCount = 0;

            for (int i = 0; i < batch.Rects.Count; i++)
            {
                UiRect rect = batch.Rects[i];
                AppendSolidQuad(rect.X, rect.Y, rect.X + rect.Width, rect.Y + rect.Height, rect.Color);
            }

            for (int i = 0; i < batch.Lines.Count; i++)
            {
                AppendLine(batch.Lines[i]);
            }

            for (int i = 0; i < batch.Texts.Count; i++)
            {
                AppendText(batch.Texts[i]);
            }

            Gl.GlEnable(EnableCap.Blend);
            Gl.GlBlendFunc(BlendingFactorSrc.SrcAlpha, BlendingFactorDest.OneMinusSrcAlpha);
            Gl.GlDisable(EnableCap.DepthTest);

            DrawImageLayer(batch, background: true, viewportWidth, viewportHeight);

            if (_solidCount > 0)
            {
                DrawSolid(viewportWidth, viewportHeight);
            }

            DrawImageLayer(batch, background: false, viewportWidth, viewportHeight);

            if (_textCount > 0)
            {
                DrawText(viewportWidth, viewportHeight);
            }

            Gl.GlDisable(EnableCap.Blend);
            batch.Clear();
        }

        /// <summary>
        ///     Builds the solid vertex data of a single call without touching OpenGL. Used by tests
        ///     to validate the geometry generated for rectangles, lines and text.
        /// </summary>
        /// <param name="batch">Batch to convert.</param>
        /// <param name="solidVertices">Receives the interleaved solid vertex data (x, y, r, g, b, a).</param>
        /// <param name="textVertices">Receives the interleaved text vertex data (x, y, r, g, b, a, u, v).</param>
        public static void BuildVertexData(UiBatch batch, out float[] solidVertices, out float[] textVertices)
        {
            _solidCount = 0;
            _textCount = 0;

            if (batch != null)
            {
                for (int i = 0; i < batch.Rects.Count; i++)
                {
                    UiRect rect = batch.Rects[i];
                    AppendSolidQuad(rect.X, rect.Y, rect.X + rect.Width, rect.Y + rect.Height, rect.Color);
                }

                for (int i = 0; i < batch.Lines.Count; i++)
                {
                    AppendLine(batch.Lines[i]);
                }

                for (int i = 0; i < batch.Texts.Count; i++)
                {
                    AppendText(batch.Texts[i]);
                }
            }

#if NET8_0_OR_GREATER
            solidVertices = GC.AllocateUninitializedArray<float>(_solidCount);
            textVertices = GC.AllocateUninitializedArray<float>(_textCount);
#else
            solidVertices = new float[_solidCount];
            textVertices = new float[_textCount];
#endif
            Array.Copy(_solidVertices, solidVertices, _solidCount);
            Array.Copy(_textVertices, textVertices, _textCount);
        }

        /// <summary>
        ///     Builds interleaved textured image vertex data without touching OpenGL. Used by tests
        ///     to verify image orientation and atlas UV mapping.
        /// </summary>
        /// <param name="batch">Batch to convert.</param>
        /// <param name="imageVertices">Receives vertices in (x, y, r, g, b, a, u, v) layout.</param>
        public static void BuildImageVertexData(UiBatch batch, out float[] imageVertices)
        {
            _imageCount = 0;
            if (batch != null)
            {
                for (int i = 0; i < batch.Images.Count; i++)
                {
                    AppendImage(batch.Images[i]);
                }
            }

#if NET8_0_OR_GREATER
            imageVertices = GC.AllocateUninitializedArray<float>(_imageCount);
#else
            imageVertices = new float[_imageCount];
#endif
            Array.Copy(_imageVertices, imageVertices, _imageCount);
        }

        /// <summary>Creates shader programs, vertex buffers and the font texture once.</summary>
        private static void EnsureInitialized()
        {
            int generation = Gl.ResolverGeneration;
            if (_initialized && _resourceGeneration == generation)
            {
                return;
            }

            _initialized = false;
            _imageTextures.Clear();
            _solidProgram = CreateProgram(SolidVertexShader, SolidFragmentShader);
            _solidViewportLocation = Gl.GlGetUniformLocation(_solidProgram, "uViewport");
            _solidVao = Gl.GenVertexArray();
            _solidVbo = Gl.GenBuffer();
            ConfigureVertexLayout(_solidVao, _solidVbo, SolidFloatsPerVertex, textured: false);

            _textProgram = CreateProgram(TextVertexShader, TextFragmentShader);
            _textViewportLocation = Gl.GlGetUniformLocation(_textProgram, "uViewport");
            _textSamplerLocation = Gl.GlGetUniformLocation(_textProgram, "uFont");
            _textVao = Gl.GenVertexArray();
            _textVbo = Gl.GenBuffer();
            ConfigureVertexLayout(_textVao, _textVbo, TextFloatsPerVertex, textured: true);

            _imageProgram = CreateProgram(ImageVertexShader, ImageFragmentShader);
            _imageViewportLocation = Gl.GlGetUniformLocation(_imageProgram, "uViewport");
            _imageSamplerLocation = Gl.GlGetUniformLocation(_imageProgram, "uImage");
            _imageVao = Gl.GenVertexArray();
            _imageVbo = Gl.GenBuffer();
            ConfigureVertexLayout(_imageVao, _imageVbo, TextFloatsPerVertex, textured: true);

            _fontTexture = TextureUploader.CreateTexture(BitmapFont.Default.AtlasImage);
            _initialized = true;
            _resourceGeneration = generation;
        }

        /// <summary>Compiles and links a shader program, logging failures.</summary>
        /// <param name="vertexSource">Vertex shader source.</param>
        /// <param name="fragmentSource">Fragment shader source.</param>
        /// <returns>The linked program handle.</returns>
        private static uint CreateProgram(string vertexSource, string fragmentSource)
        {
            uint vertexShader = Gl.GlCreateShader(ShaderType.VertexShader);
            Gl.ShaderSource(vertexShader, vertexSource);
            Gl.GlCompileShader(vertexShader);
            if (!Gl.GetShaderCompileStatus(vertexShader))
            {
                Console.WriteLine("[UiRenderer] Vertex shader error: " + Gl.GetShaderInfoLog(vertexShader));
            }

            uint fragmentShader = Gl.GlCreateShader(ShaderType.FragmentShader);
            Gl.ShaderSource(fragmentShader, fragmentSource);
            Gl.GlCompileShader(fragmentShader);
            if (!Gl.GetShaderCompileStatus(fragmentShader))
            {
                Console.WriteLine("[UiRenderer] Fragment shader error: " + Gl.GetShaderInfoLog(fragmentShader));
            }

            uint program = Gl.GlCreateProgram();
            Gl.GlAttachShader(program, vertexShader);
            Gl.GlAttachShader(program, fragmentShader);
            Gl.GlLinkProgram(program);
            if (!Gl.GetProgramLinkStatus(program))
            {
                Console.WriteLine("[UiRenderer] Program link error: " + Gl.GetProgramInfoLog(program));
            }

            Gl.GlDeleteShader(vertexShader);
            Gl.GlDeleteShader(fragmentShader);
            return program;
        }

        /// <summary>Creates a VAO/VBO pair with the interleaved layout used by the UI shaders.</summary>
        /// <param name="vao">Vertex array handle.</param>
        /// <param name="vbo">Vertex buffer handle.</param>
        /// <param name="floatsPerVertex">Floats per vertex (6 solid, 8 text).</param>
        /// <param name="textured">Whether the layout includes a UV attribute.</param>
        private static void ConfigureVertexLayout(uint vao, uint vbo, int floatsPerVertex, bool textured)
        {
            int stride = floatsPerVertex * sizeof(float);
            Gl.GlBindVertexArray(vao);
            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, vbo);
            Gl.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, stride, IntPtr.Zero);
            Gl.EnableVertexAttribArray(0);
            Gl.VertexAttribPointer(1, 4, VertexAttribPointerType.Float, false, stride, new IntPtr(2 * sizeof(float)));
            Gl.EnableVertexAttribArray(1);
            if (textured)
            {
                Gl.VertexAttribPointer(2, 2, VertexAttribPointerType.Float, false, stride, new IntPtr(6 * sizeof(float)));
                Gl.EnableVertexAttribArray(2);
            }

            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, 0);
            Gl.GlBindVertexArray(0);
        }

        /// <summary>Draws the staged solid geometry.</summary>
        /// <param name="viewportWidth">Logical viewport width.</param>
        /// <param name="viewportHeight">Logical viewport height.</param>
        private static void DrawSolid(int viewportWidth, int viewportHeight)
        {
            Gl.GlUseProgram(_solidProgram);
            Gl.GlUniform2F(_solidViewportLocation, viewportWidth, viewportHeight);
            Gl.GlBindVertexArray(_solidVao);
            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, _solidVbo);
            Gl.GlBufferDataSpan(BufferTarget.ArrayBuffer, new Span<float>(_solidVertices, 0, _solidCount), BufferUsageHint.DynamicDraw);
            Gl.GlDrawArrays(PrimitiveType.Triangles, 0, _solidCount / SolidFloatsPerVertex);
            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, 0);
            Gl.GlBindVertexArray(0);
            Gl.GlUseProgram(0);
        }

        /// <summary>Draws the staged text geometry with the bitmap font atlas.</summary>
        /// <param name="viewportWidth">Logical viewport width.</param>
        /// <param name="viewportHeight">Logical viewport height.</param>
        private static void DrawText(int viewportWidth, int viewportHeight)
        {
            Gl.GlUseProgram(_textProgram);
            Gl.GlUniform2F(_textViewportLocation, viewportWidth, viewportHeight);
            Gl.GlActiveTexture(TextureUnit.Texture0);
            Gl.GlBindTexture(TextureTarget.Texture2D, _fontTexture);
            Gl.GlUniform1I(_textSamplerLocation, 0);
            Gl.GlBindVertexArray(_textVao);
            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, _textVbo);
            Gl.GlBufferDataSpan(BufferTarget.ArrayBuffer, new Span<float>(_textVertices, 0, _textCount), BufferUsageHint.DynamicDraw);
            Gl.GlDrawArrays(PrimitiveType.Triangles, 0, _textCount / TextFloatsPerVertex);
            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, 0);
            Gl.GlBindVertexArray(0);
            Gl.GlUseProgram(0);
        }

        /// <summary>Draws all queued images of one layer, grouping consecutive commands per texture.</summary>
        /// <param name="batch">Command batch.</param>
        /// <param name="background">True for the background layer, false for the foreground layer.</param>
        /// <param name="viewportWidth">Logical viewport width.</param>
        /// <param name="viewportHeight">Logical viewport height.</param>
        private static void DrawImageLayer(UiBatch batch, bool background, int viewportWidth, int viewportHeight)
        {
            _imageCount = 0;
            Image currentImage = null;
            for (int i = 0; i < batch.Images.Count; i++)
            {
                UiImage command = batch.Images[i];
                if (command.Background != background)
                {
                    continue;
                }

                if (currentImage != null && !ReferenceEquals(currentImage, command.Image) && _imageCount > 0)
                {
                    DrawImages(currentImage, viewportWidth, viewportHeight);
                    _imageCount = 0;
                }

                currentImage = command.Image;
                AppendImage(command);
            }

            if (currentImage != null && _imageCount > 0)
            {
                DrawImages(currentImage, viewportWidth, viewportHeight);
            }

            _imageCount = 0;
        }

        /// <summary>Draws the staged image vertices with the texture uploaded for the image.</summary>
        /// <param name="image">Image owning the texture.</param>
        /// <param name="viewportWidth">Logical viewport width.</param>
        /// <param name="viewportHeight">Logical viewport height.</param>
        private static void DrawImages(Image image, int viewportWidth, int viewportHeight)
        {
            if (!_imageTextures.TryGetValue(image, out uint texture))
            {
                texture = TextureUploader.CreateTexture(image);
                _imageTextures[image] = texture;
            }

            Gl.GlUseProgram(_imageProgram);
            Gl.GlUniform2F(_imageViewportLocation, viewportWidth, viewportHeight);
            Gl.GlActiveTexture(TextureUnit.Texture0);
            Gl.GlBindTexture(TextureTarget.Texture2D, texture);
            Gl.GlUniform1I(_imageSamplerLocation, 0);
            Gl.GlBindVertexArray(_imageVao);
            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, _imageVbo);
            Gl.GlBufferDataSpan(BufferTarget.ArrayBuffer, new Span<float>(_imageVertices, 0, _imageCount), BufferUsageHint.DynamicDraw);
            Gl.GlDrawArrays(PrimitiveType.Triangles, 0, _imageCount / TextFloatsPerVertex);
            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, 0);
            Gl.GlBindVertexArray(0);
            Gl.GlUseProgram(0);
        }

        /// <summary>Appends one textured image quad to the image staging buffer.</summary>
        /// <param name="command">Image command.</param>
        private static void AppendImage(UiImage command)
        {
            float textureWidth = command.Image != null && command.Image.Width > 0 ? command.Image.Width : 1f;
            float textureHeight = command.Image != null && command.Image.Height > 0 ? command.Image.Height : 1f;
            float u0 = command.SourceX / textureWidth;
            float u1 = (command.SourceX + command.SourceWidth) / textureWidth;
            // Decoded image rows are normalized to top-down order. OpenGL uploads the first row
            // at texture coordinate 0, so the top edge of the source rectangle maps to v=0.
            float vTop = command.SourceY / textureHeight;
            float vBottom = (command.SourceY + command.SourceHeight) / textureHeight;

            float halfWidth = command.Width * 0.5f;
            float halfHeight = command.Height * 0.5f;
            float centerX = command.X + halfWidth;
            float centerY = command.Y + halfHeight;
            float radians = command.RotationDegrees * (float) Math.PI / 180f;
            float cos = CustomMathF.Cos(radians);
            float sin = CustomMathF.Sin(radians);

            float x0 = centerX + (-halfWidth * cos) - (-halfHeight * sin);
            float y0 = centerY + (-halfWidth * sin) + (-halfHeight * cos);
            float x1 = centerX + (halfWidth * cos) - (-halfHeight * sin);
            float y1 = centerY + (halfWidth * sin) + (-halfHeight * cos);
            float x2 = centerX + (halfWidth * cos) - (halfHeight * sin);
            float y2 = centerY + (halfWidth * sin) + (halfHeight * cos);
            float x3 = centerX + (-halfWidth * cos) - (halfHeight * sin);
            float y3 = centerY + (-halfWidth * sin) + (halfHeight * cos);

            float r = command.Tint.R / 255f;
            float g = command.Tint.G / 255f;
            float b = command.Tint.B / 255f;
            float a = command.Tint.A / 255f;
            EnsureImageCapacity(TextFloatsPerVertex * 6);
            AddImageVertex(x0, y0, r, g, b, a, u0, vTop);
            AddImageVertex(x1, y1, r, g, b, a, u1, vTop);
            AddImageVertex(x2, y2, r, g, b, a, u1, vBottom);
            AddImageVertex(x0, y0, r, g, b, a, u0, vTop);
            AddImageVertex(x2, y2, r, g, b, a, u1, vBottom);
            AddImageVertex(x3, y3, r, g, b, a, u0, vBottom);
        }

        /// <summary>Ensures the image staging buffer can hold the requested number of extra floats.</summary>
        /// <param name="extra">Floats to append.</param>
        private static void EnsureImageCapacity(int extra)
        {
            if (_imageCount + extra > _imageVertices.Length)
            {
                Array.Resize(ref _imageVertices, Math.Max(_imageVertices.Length * 2, _imageCount + extra));
            }
        }

        /// <summary>Writes one image vertex into the staging buffer.</summary>
        private static void AddImageVertex(float x, float y, float r, float g, float b, float a, float u, float v)
        {
            _imageVertices[_imageCount++] = x;
            _imageVertices[_imageCount++] = y;
            _imageVertices[_imageCount++] = r;
            _imageVertices[_imageCount++] = g;
            _imageVertices[_imageCount++] = b;
            _imageVertices[_imageCount++] = a;
            _imageVertices[_imageCount++] = u;
            _imageVertices[_imageCount++] = v;
        }

        /// <summary>Appends two triangles covering the given pixel rectangle.</summary>
        /// <param name="x0">Left pixel coordinate.</param>
        /// <param name="y0">Top pixel coordinate.</param>
        /// <param name="x1">Right pixel coordinate.</param>
        /// <param name="y1">Bottom pixel coordinate.</param>
        /// <param name="color">Fill color.</param>
        private static void AppendSolidQuad(float x0, float y0, float x1, float y1, Color color)
        {
            float r = color.R / 255f;
            float g = color.G / 255f;
            float b = color.B / 255f;
            float a = color.A / 255f;

            EnsureSolidCapacity(SolidFloatsPerVertex * 6);
            AddSolidVertex(x0, y0, r, g, b, a);
            AddSolidVertex(x1, y0, r, g, b, a);
            AddSolidVertex(x1, y1, r, g, b, a);
            AddSolidVertex(x0, y0, r, g, b, a);
            AddSolidVertex(x1, y1, r, g, b, a);
            AddSolidVertex(x0, y1, r, g, b, a);
        }

        /// <summary>Appends a line segment as a quad of the requested thickness.</summary>
        /// <param name="line">The line command.</param>
        private static void AppendLine(UiLine line)
        {
            float dx = line.X2 - line.X1;
            float dy = line.Y2 - line.Y1;
            float length = CustomMathF.Sqrt(dx * dx + dy * dy);
            if (length < 0.0001f)
            {
                return;
            }

            float half = line.Thickness * 0.5f;
            float nx = -dy / length * half;
            float ny = dx / length * half;

            float ax = line.X1 + nx;
            float ay = line.Y1 + ny;
            float bx = line.X2 + nx;
            float by = line.Y2 + ny;
            float cx = line.X2 - nx;
            float cy = line.Y2 - ny;
            float ex = line.X1 - nx;
            float ey = line.Y1 - ny;

            float r = line.Color.R / 255f;
            float g = line.Color.G / 255f;
            float b = line.Color.B / 255f;
            float a = line.Color.A / 255f;

            EnsureSolidCapacity(SolidFloatsPerVertex * 6);
            AddSolidVertex(ax, ay, r, g, b, a);
            AddSolidVertex(bx, by, r, g, b, a);
            AddSolidVertex(cx, cy, r, g, b, a);
            AddSolidVertex(ax, ay, r, g, b, a);
            AddSolidVertex(cx, cy, r, g, b, a);
            AddSolidVertex(ex, ey, r, g, b, a);
        }

        /// <summary>Appends the glyph quads of a text command, including its drop shadow.</summary>
        /// <param name="text">The text command.</param>
        private static void AppendText(UiText text)
        {
            float shadowOffset = text.Scale >= 2.5f ? 2f : 1f;
            string content = text.Text;
            float anchorX = text.X;
            if (text.Align != UiTextAlign.Left)
            {
                float width = BitmapFont.MeasureWidth(content, text.Scale);
                if (text.Align == UiTextAlign.Center)
                {
                    anchorX -= width * 0.5f;
                }
                else
                {
                    anchorX -= width;
                }
            }

            // Snap glyph origins to whole pixels so the nearest-filtered bitmap font stays crisp
            // instead of alternating pixel widths between fractional glyph positions.
            anchorX = (float) Math.Round(anchorX);
            float textY = (float) Math.Round(text.Y);
            int glyphCapacity = content.Length * TextFloatsPerVertex * 6;
            if (text.Shadow)
            {
                EnsureTextCapacity(glyphCapacity);
                AppendTextGlyphs(content, anchorX + shadowOffset, textY + shadowOffset, text.Scale, 0, 0, 0, 0.35f);
            }

            EnsureTextCapacity(glyphCapacity);
            AppendTextGlyphs(content, anchorX, textY, text.Scale, text.Color.R / 255f, text.Color.G / 255f, text.Color.B / 255f, text.Color.A / 255f);
        }

        /// <summary>Emits glyph quads for every visible character in the text.</summary>
        /// <param name="text">Text to draw.</param>
        /// <param name="x">Left edge of the text block in pixels.</param>
        /// <param name="y">Top edge of the text block in pixels.</param>
        /// <param name="scale">Pixel scale.</param>
        /// <param name="r">Red component in [0, 1].</param>
        /// <param name="g">Green component in [0, 1].</param>
        /// <param name="b">Blue component in [0, 1].</param>
        /// <param name="a">Alpha component in [0, 1].</param>
        private static void AppendTextGlyphs(string text, float x, float y, float scale, float r, float g, float b, float a)
        {
            float glyphW = BitmapFont.CellWidth * scale;
            float glyphH = BitmapFont.CellHeight * scale;
            float advance = BitmapFont.Advance * scale;
            float lineHeight = BitmapFont.LineHeight * scale;
            float cursorX = x;
            float cursorY = y;
            BitmapFont font = BitmapFont.Default;
            float[] vertices = _textVertices;
            int write = _textCount;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\n')
                {
                    cursorX = x;
                    cursorY += lineHeight;
                    continue;
                }

                if (c != ' ' && font.TryGetGlyph(c, out BitmapFont.AtlasRect rect))
                {
                    float x1 = cursorX + glyphW;
                    float y1 = cursorY + glyphH;
                    float u0 = rect.U0;
                    float v0 = rect.V0;
                    float u1 = rect.U1;
                    float v1 = rect.V1;

                    vertices[write++] = cursorX;
                    vertices[write++] = cursorY;
                    vertices[write++] = r;
                    vertices[write++] = g;
                    vertices[write++] = b;
                    vertices[write++] = a;
                    vertices[write++] = u0;
                    vertices[write++] = v0;

                    vertices[write++] = x1;
                    vertices[write++] = cursorY;
                    vertices[write++] = r;
                    vertices[write++] = g;
                    vertices[write++] = b;
                    vertices[write++] = a;
                    vertices[write++] = u1;
                    vertices[write++] = v0;

                    vertices[write++] = x1;
                    vertices[write++] = y1;
                    vertices[write++] = r;
                    vertices[write++] = g;
                    vertices[write++] = b;
                    vertices[write++] = a;
                    vertices[write++] = u1;
                    vertices[write++] = v1;

                    vertices[write++] = cursorX;
                    vertices[write++] = cursorY;
                    vertices[write++] = r;
                    vertices[write++] = g;
                    vertices[write++] = b;
                    vertices[write++] = a;
                    vertices[write++] = u0;
                    vertices[write++] = v0;

                    vertices[write++] = x1;
                    vertices[write++] = y1;
                    vertices[write++] = r;
                    vertices[write++] = g;
                    vertices[write++] = b;
                    vertices[write++] = a;
                    vertices[write++] = u1;
                    vertices[write++] = v1;

                    vertices[write++] = cursorX;
                    vertices[write++] = y1;
                    vertices[write++] = r;
                    vertices[write++] = g;
                    vertices[write++] = b;
                    vertices[write++] = a;
                    vertices[write++] = u0;
                    vertices[write++] = v1;
                }

                cursorX += advance;
            }

            _textCount = write;
        }

        /// <summary>Ensures the solid staging buffer can hold the requested number of extra floats.</summary>
        /// <param name="extra">Floats to append.</param>
        private static void EnsureSolidCapacity(int extra)
        {
            if (_solidCount + extra > _solidVertices.Length)
            {
                Array.Resize(ref _solidVertices, Math.Max(_solidVertices.Length * 2, _solidCount + extra));
            }
        }

        /// <summary>Ensures the text staging buffer can hold the requested number of extra floats.</summary>
        /// <param name="extra">Floats to append.</param>
        private static void EnsureTextCapacity(int extra)
        {
            if (_textCount + extra > _textVertices.Length)
            {
                Array.Resize(ref _textVertices, Math.Max(_textVertices.Length * 2, _textCount + extra));
            }
        }

        /// <summary>Writes one solid vertex into the staging buffer.</summary>
        /// <param name="x">Pixel X coordinate.</param>
        /// <param name="y">Pixel Y coordinate.</param>
        /// <param name="r">Red component in [0, 1].</param>
        /// <param name="g">Green component in [0, 1].</param>
        /// <param name="b">Blue component in [0, 1].</param>
        /// <param name="a">Alpha component in [0, 1].</param>
        private static void AddSolidVertex(float x, float y, float r, float g, float b, float a)
        {
            _solidVertices[_solidCount++] = x;
            _solidVertices[_solidCount++] = y;
            _solidVertices[_solidCount++] = r;
            _solidVertices[_solidCount++] = g;
            _solidVertices[_solidCount++] = b;
            _solidVertices[_solidCount++] = a;
        }

        /// <summary>Writes one textured vertex into the staging buffer.</summary>
        /// <param name="x">Pixel X coordinate.</param>
        /// <param name="y">Pixel Y coordinate.</param>
        /// <param name="r">Red component in [0, 1].</param>
        /// <param name="g">Green component in [0, 1].</param>
        /// <param name="b">Blue component in [0, 1].</param>
        /// <param name="a">Alpha component in [0, 1].</param>
        /// <param name="u">Horizontal texture coordinate.</param>
        /// <param name="v">Vertical texture coordinate.</param>
        private static void AddTextVertex(float x, float y, float r, float g, float b, float a, float u, float v)
        {
            _textVertices[_textCount++] = x;
            _textVertices[_textCount++] = y;
            _textVertices[_textCount++] = r;
            _textVertices[_textCount++] = g;
            _textVertices[_textCount++] = b;
            _textVertices[_textCount++] = a;
            _textVertices[_textCount++] = u;
            _textVertices[_textCount++] = v;
        }
    }
}
