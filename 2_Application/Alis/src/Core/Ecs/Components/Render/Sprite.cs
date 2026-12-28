// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:Sprite.cs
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
using System.IO;
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Fluent.Components;
using Alis.Core.Aspect.Logging;
using Alis.Core.Aspect.Math;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Systems.Manager.Graphic;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Enums;

namespace Alis.Core.Ecs.Components.Render
{
    /// <summary>
    ///     The sprite
    /// </summary>
    public record struct Sprite(Context Context, string NameFile, int Depth) : ISprite
    {
        /// <summary>
        ///     Gets or sets the value of the shader program
        /// </summary>
        private static uint SharedShaderProgram;

        /// <summary>
        ///     The shared vao
        /// </summary>
        private static uint SharedVao;



        /// <summary>
        ///     The shared initialized
        /// </summary>
        private static bool SharedInitialized = false;

        /// <summary>GL resolver generation for which shared sprite resources were created.</summary>
        private static int SharedGeneration = -1;

        /// <summary>
        ///     The offset location
        /// </summary>
        private static int OffsetLocation = -1;

        /// <summary>
        ///     The scale location
        /// </summary>
        private static int ScaleLocation = -1;

        /// <summary>
        ///     The rotation location
        /// </summary>
        private static int RotationLocation = -1;

        /// <summary>
        ///     The flip location
        /// </summary>
        private static int FlipLocation = -1;

        /// <summary>
        ///     The texture location
        /// </summary>
        private static int TextureLocation = -1;

        /// <summary>
        ///     The uv offset uniform location
        /// </summary>
        private static int UvOffsetLocation = -1;

        /// <summary>
        ///     The uv scale uniform location
        /// </summary>
        private static int UvScaleLocation = -1;

        /// <summary>Location of the multiplicative tint uniform.</summary>
        private static int TintLocation = -1;

        /// <summary>Location of the global contrast uniform.</summary>
        private static int ContrastLocation = -1;

        /// <summary>
        ///     Global sprite contrast multiplier (1 = unchanged). Values above 1 expand the colour
        ///     range around mid-grey and values below 1 flatten it; driven by the sample's Video options.
        /// </summary>
        public static float GlobalContrast { get; set; } = 1f;

        /// <summary>
        ///     The last bound texture
        /// </summary>
        private static uint LastBoundTexture = 0;

        /// <summary>True once the sprite texture has been loaded (prevents per-frame reloads/leaks).</summary>
        private bool TextureLoaded;

        /// <summary>True when the texture handle is owned by <see cref="TextureUploader" />'s shared cache.</summary>
        private bool TextureShared;

        /// <summary>GL resolver generation that produced the cached sprite texture handle.</summary>
        private int TextureGeneration = -1;

        /// <summary>True while <see cref="GraphicManager" /> draws a contiguous sprite pass.</summary>
        private static bool InRenderPass;

        /// <summary>True once the sprite program, VAO and blend state were applied for the current pass.</summary>
        private static bool PassStateReady;

        /// <summary>
        /// Binds the texture using the specified texture
        /// </summary>
        /// <param name="texture">The texture</param>
        private static void BindTexture(uint texture)
        {
            Gl.GlActiveTexture(TextureUnit.Texture0);
            Gl.GlBindTexture(TextureTarget.Texture2D, texture);
            LastBoundTexture = texture;
        }

        /// <summary>
        ///     Gets or sets the value of the depth
        /// </summary>

        public int Depth { get; set; } = Depth;

        /// <summary>
        ///     Gets or sets the value of the path
        /// </summary>

        internal string Path { get; set; } = string.Empty;

        /// <summary>
        ///     Gets or sets the value of the name file
        /// </summary>

        public string NameFile { get; set; } = NameFile;

        /// <summary>
        ///     When false the sprite is skipped by the scene renderer (no GL state, sorting or
        ///     animation work is spent on it). Used by large-map culling without touching
        ///     simulation state.
        /// </summary>
        public bool Visible { get; set; } = true;

        /// <summary>Horizontal texture-coordinate offset used by sprite sheets (0 by default).</summary>
        public float UvOffsetX { get; set; } = 0f;

        /// <summary>Vertical texture-coordinate offset used by sprite sheets (0 by default).</summary>
        public float UvOffsetY { get; set; } = 0f;

        /// <summary>Horizontal texture-coordinate scale; a sprite-sheet frame uses 1/columns.</summary>
        public float UvScaleX { get; set; } = 1f;

        /// <summary>Vertical texture-coordinate scale; a sprite-sheet frame uses 1/rows.</summary>
        public float UvScaleY { get; set; } = 1f;

        /// <summary>Red channel of the multiplicative sprite tint (1 = unchanged).</summary>
        public float TintR { get; set; } = 1f;
        /// <summary>Green channel of the multiplicative sprite tint (1 = unchanged).</summary>
        public float TintG { get; set; } = 1f;
        /// <summary>Blue channel of the multiplicative sprite tint (1 = unchanged).</summary>
        public float TintB { get; set; } = 1f;
        /// <summary>Alpha channel of the multiplicative sprite tint (1 = opaque).</summary>
        public float TintA { get; set; } = 1f;

        /// <summary>Sets the multiplicative tint applied by the sprite shader.</summary>
        /// <param name="r">Red multiplier.</param>
        /// <param name="g">Green multiplier.</param>
        /// <param name="b">Blue multiplier.</param>
        /// <param name="a">Alpha multiplier.</param>
        public void SetTint(float r, float g, float b, float a = 1f)
        {
            TintR = r;
            TintG = g;
            TintB = b;
            TintA = a;
        }

        /// <summary>Restores the neutral white tint.</summary>
        public void ResetTint()
        {
            TintR = 1f;
            TintG = 1f;
            TintB = 1f;
            TintA = 1f;
        }

        /// <summary>
        ///     Selects a rectangular region of the texture in normalised top-down coordinates and
        ///     renders only that region with the matching frame pixel size.
        /// </summary>
        /// <param name="offsetX">Left edge in texture coordinates (0..1).</param>
        /// <param name="offsetY">Top edge in top-down texture coordinates (0..1).</param>
        /// <param name="scaleX">Width of the region in texture coordinates.</param>
        /// <param name="scaleY">Height of the region in texture coordinates.</param>
        public void SetUvRect(float offsetX, float offsetY, float scaleX, float scaleY)
        {
            UvOffsetX = offsetX;
            UvOffsetY = offsetY;
            UvScaleX = scaleX == 0f ? 1f : scaleX;
            UvScaleY = scaleY == 0f ? 1f : scaleY;
        }

        /// <summary>Selects one cell of a regular sprite sheet laid out top-to-bottom.</summary>
        /// <param name="column">Zero-based column from the left.</param>
        /// <param name="row">Zero-based row from the top.</param>
        /// <param name="columns">Number of columns in the sheet.</param>
        /// <param name="rows">Number of rows in the sheet.</param>
        public void SetSheetFrame(int column, int row, int columns, int rows)
        {
            if (columns <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(columns), "Columns must be positive.");
            }

            if (rows <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rows), "Rows must be positive.");
            }

            int col = column;
            if (col < 0)
            {
                col = 0;
            }
            else if (col >= columns)
            {
                col = columns - 1;
            }

            int visualRow = row;
            if (visualRow < 0)
            {
                visualRow = 0;
            }
            else if (visualRow >= rows)
            {
                visualRow = rows - 1;
            }
            UvOffsetX = col / (float) columns;
            // Decoded image rows are stored top-down, so the first visual row starts at v=0.
            UvOffsetY = visualRow / (float) rows;
            UvScaleX = 1f / columns;
            UvScaleY = 1f / rows;
        }

        /// <summary>Restores the full texture region (no sprite-sheet cropping).</summary>
        public void ResetUvRect()
        {
            UvOffsetX = 0f;
            UvOffsetY = 0f;
            UvScaleX = 1f;
            UvScaleY = 1f;
        }

        /// <summary>
        ///     Gets or sets the value of the size
        /// </summary>

        private Vector2F Size { get; set; }

        /// <summary>
        ///     Gets or sets the value of the texture
        /// </summary>
        private uint Texture { get; set; }

        /// <summary>
        ///     Gets or sets the value of the flip
        /// </summary>

        private bool Flip { get; set; } = false;

        /// <summary>
        ///     Inits the self
        /// </summary>
        /// <param name="self">The self</param>
        public void OnUpdate(IGameObject self)
        {
        }

        /// <summary>
        ///     Updates the self
        /// </summary>
        /// <param name="self">The self</param>
        public void OnStart(IGameObject self)
        {
        }

        /// <summary>
        ///     Begins a contiguous sprite render pass. Visible sprites then share the program,
        ///     VAO, blend state and consecutive texture bindings instead of resetting GL state for
        ///     every draw call.
        /// </summary>
        public static void BeginRenderPass()
        {
            InRenderPass = true;
            PassStateReady = false;
        }

        /// <summary>Ends the sprite render pass and restores the OpenGL state touched by it.</summary>
        public static void EndRenderPass()
        {
            if (InRenderPass && PassStateReady)
            {
                Gl.GlBindVertexArray(0);
                Gl.GlUseProgram(0);
                Gl.GlDisable(EnableCap.Blend);
            }

            InRenderPass = false;
            PassStateReady = false;
        }

        /// <summary>
        ///     Ons the exit using the specified self
        /// </summary>
        /// <param name="self">The self</param>
        public void OnExit(IGameObject self)
        {
            try
            {
                if (Texture != 0)
                {
                    if (!TextureShared && (TextureGeneration < 0 || TextureGeneration == Gl.ResolverGeneration))
                    {
                        Gl.DeleteTexture(Texture);
                    }

                    Texture = 0;
                }
            }
            catch (Exception ex)
            {
                Logger.Warning($"Error releasing sprite texture: {ex.Message}");
            }

            Path = string.Empty;
            TextureLoaded = false;
            TextureShared = false;
            TextureGeneration = -1;
            Logger.Info("Sprite instance resources have been released.");
        }

        /// <summary>
        ///     Initializes the shared shaders and quad buffers (run once)
        /// </summary>
        private static void InitializeSharedResources(Context context)
        {
            int generation = Gl.ResolverGeneration;
            if (SharedInitialized && SharedGeneration == generation)
            {
                return;
            }

            if (SharedGeneration != generation)
            {
                SharedInitialized = false;
                SharedGeneration = generation;
                LastBoundTexture = 0;
                PassStateReady = false;
            }

            bool esShaders = context.Setting.Graphic.PreviewMode || Gl.WebGLMode;
            string version = esShaders ? "#version 300 es\n" : "#version 330 core\n";
            string precision = esShaders ? "precision mediump float;\n" : string.Empty;

            string vertexShaderSource = version +
                                        "layout (location = 0) in vec3 aPos;\nlayout (location = 1) in vec2 aTexCoord;\nout vec2 TexCoord;\n" +
                                        "uniform vec2 offset;\n" +
                                        "uniform vec2 scale;\n" +
                                        "uniform vec2 uvOffset;\n" +
                                        "uniform vec2 uvScale;\n" +
                                        "uniform float rotation;\n" +
                                        "uniform int flip;\n" +
                                        "void main() {\n" +
                                        "    float radians_ = radians(rotation);\n" +
                                        "    float cosTheta = cos(radians_);\n" +
                                        "    float sinTheta = sin(radians_);\n" +
                                        "    mat2 rotationMatrix = mat2(cosTheta, -sinTheta, sinTheta, cosTheta);\n" +
                                        "    vec2 scaledPos = aPos.xy * scale;\n" +
                                        "    vec2 rotatedPos = rotationMatrix * scaledPos;\n" +
                                        "    gl_Position = vec4(rotatedPos + offset, aPos.z, 1.0);\n" +
                                        "    vec2 uv = vec2(aTexCoord.x * uvScale.x + uvOffset.x, aTexCoord.y * uvScale.y + uvOffset.y);\n" +
                                        "    if (flip == 1) { uv.x = uvOffset.x + uvScale.x - aTexCoord.x * uvScale.x; }\n" +
                                        "    TexCoord = uv;\n" +
                                        "}\n";

            string fragmentShaderSource = version + precision +
                                          "in vec2 TexCoord;\nout vec4 FragColor;\n" +
                                          "uniform sampler2D texture1;\n" +
                                          "uniform vec4 tint;\n" +
                                          "uniform float contrast;\n" +
                                          "void main() {\n" +
                                          "    vec4 sampled = texture(texture1, TexCoord);\n" +
                                          "    sampled.rgb = clamp((sampled.rgb - 0.5) * contrast + 0.5, 0.0, 1.0);\n" +
                                          "    FragColor = sampled * tint;\n" +
                                          "}\n";

            uint vertexShader = Gl.GlCreateShader(ShaderType.VertexShader);
            Gl.ShaderSource(vertexShader, vertexShaderSource);
            Gl.GlCompileShader(vertexShader);
            if (!Gl.GetShaderCompileStatus(vertexShader))
            {
                string log = Gl.GetShaderInfoLog(vertexShader);
                Logger.Error($"Vertex shader compilation failed: {log}");
                throw new InvalidOperationException($"Vertex shader compilation failed: {log}");
            }

            uint fragmentShader = Gl.GlCreateShader(ShaderType.FragmentShader);
            Gl.ShaderSource(fragmentShader, fragmentShaderSource);
            Gl.GlCompileShader(fragmentShader);
            if (!Gl.GetShaderCompileStatus(fragmentShader))
            {
                string log = Gl.GetShaderInfoLog(fragmentShader);
                Logger.Error($"Fragment shader compilation failed: {log}");
                throw new InvalidOperationException($"Fragment shader compilation failed: {log}");
            }

            SharedShaderProgram = Gl.GlCreateProgram();
            Gl.GlAttachShader(SharedShaderProgram, vertexShader);
            Gl.GlAttachShader(SharedShaderProgram, fragmentShader);
            Gl.GlLinkProgram(SharedShaderProgram);

            int[] linkStatus = new int[1];
            Gl.GlGetProgramiv(SharedShaderProgram, ProgramParameter.LinkStatus, linkStatus);
            if (linkStatus[0] == 0)
            {
                string log = Gl.GetProgramInfoLog(SharedShaderProgram);
                Logger.Error($"Shader program link failed: {log}");
                throw new InvalidOperationException($"Shader program link failed: {log}");
            }

            Gl.GlDeleteShader(vertexShader);
            Gl.GlDeleteShader(fragmentShader);

            OffsetLocation = Gl.GlGetUniformLocation(SharedShaderProgram, "offset");
            ScaleLocation = Gl.GlGetUniformLocation(SharedShaderProgram, "scale");
            RotationLocation = Gl.GlGetUniformLocation(SharedShaderProgram, "rotation");
            FlipLocation = Gl.GlGetUniformLocation(SharedShaderProgram, "flip");
            TextureLocation = Gl.GlGetUniformLocation(SharedShaderProgram, "texture1");
            UvOffsetLocation = Gl.GlGetUniformLocation(SharedShaderProgram, "uvOffset");
            UvScaleLocation = Gl.GlGetUniformLocation(SharedShaderProgram, "uvScale");
            TintLocation = Gl.GlGetUniformLocation(SharedShaderProgram, "tint");
            ContrastLocation = Gl.GlGetUniformLocation(SharedShaderProgram, "contrast");
            Gl.GlUseProgram(SharedShaderProgram);
            Gl.GlUniform1I(TextureLocation, 0);
            Gl.GlUseProgram(0);

            float[] vertices =
            {
                // Decoded images are uploaded top-down: the top edge of the quad samples v=0
                // and the bottom edge samples v=1 so world sprites render upright.
                1.0f, -1.0f, 0.0f, 1.0f, 1.0f,
                1.0f, 1.0f, 0.0f, 1.0f, 0.0f,
                -1.0f, 1.0f, 0.0f, 0.0f, 0.0f,
                -1.0f, -1.0f, 0.0f, 0.0f, 1.0f
            };

            uint[] indices = {0, 1, 3, 1, 2, 3};

            SharedVao = Gl.GenVertexArray();
            uint sharedVbo = Gl.GenBuffer();
            uint sharedEbo = Gl.GenBuffer();

            Gl.GlBindVertexArray(SharedVao);

            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, sharedVbo);
            GCHandle vHandle = GCHandle.Alloc(vertices, GCHandleType.Pinned);
            Gl.GlBufferData(BufferTarget.ArrayBuffer, new IntPtr(vertices.Length * sizeof(float)), vHandle.AddrOfPinnedObject(), BufferUsageHint.StaticDraw);
            vHandle.Free();

            Gl.GlBindBuffer(BufferTarget.ElementArrayBuffer, sharedEbo);
            GCHandle iHandle = GCHandle.Alloc(indices, GCHandleType.Pinned);
            Gl.GlBufferData(BufferTarget.ElementArrayBuffer, new IntPtr(indices.Length * sizeof(uint)), iHandle.AddrOfPinnedObject(), BufferUsageHint.StaticDraw);
            iHandle.Free();

            Gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 5 * sizeof(float), IntPtr.Zero);
            Gl.EnableVertexAttribArray(0);

            Gl.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, 5 * sizeof(float), new IntPtr(3 * sizeof(float)));
            Gl.EnableVertexAttribArray(1);

            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, 0);
            Gl.GlBindVertexArray(0);

            SharedInitialized = true;
            SharedGeneration = generation;
        }

        /// <summary>
        ///     Loads the texture using the specified image path
        /// </summary>
        /// <param name="imagePath">The image path</param>
        /// <exception cref="FileNotFoundException">Texture file not found </exception>
        public void LoadTexture(string imagePath)
        {
            bool fromFile = File.Exists(imagePath);
            string nameToLoadFile = imagePath;
            if (!fromFile)
            {
                nameToLoadFile = imagePath == string.Empty ? NameFile : imagePath;
                if ((NameFile != string.Empty) && (imagePath != string.Empty) && (NameFile != imagePath))
                {
                    nameToLoadFile = imagePath;
                    NameFile = imagePath;
                }
            }

            string resourceName = imagePath;
            if (!fromFile && string.IsNullOrEmpty(imagePath))
            {
                resourceName = NameFile;
            }
            int width;
            int height;
            Texture = TextureUploader.GetOrCreateSpriteTexture(resourceName, () =>
            {
                if (fromFile)
                {
                    return Image.Load(imagePath);
                }

                return Image.LoadImageFromResources(nameToLoadFile);
            }, out width, out height);
            Size = new Vector2F(width, height);
            bool hasTexture = Texture != 0;
            bool hasResource = !string.IsNullOrEmpty(resourceName);
            TextureShared = hasTexture && hasResource;
            TextureGeneration = Gl.ResolverGeneration;
        }

        /// <summary>
        ///     Releases the current GPU texture so the next render reloads it at the current texture
        ///     quality scale. Used when the Video options change terrain/object/actor detail.
        /// </summary>
        public void InvalidateTexture()
        {
            if (Texture != 0)
            {
                if (!TextureShared && (TextureGeneration < 0 || TextureGeneration == Gl.ResolverGeneration))
                {
                    try
                    {
                        Gl.DeleteTexture(Texture);
                    }
                    catch (Exception)
                    {
                        // Ignore when no GL context is active (headless tests).
                    }
                }

                Texture = 0;
            }

            TextureLoaded = false;
            TextureShared = false;
            TextureGeneration = -1;
            Path = string.Empty;
        }


        /// <summary>
        ///     Renders the gameobject
        /// </summary>
        /// <param name="gameobject">The gameobject</param>
        /// <param name="cameraPosition">The camera position</param>
        /// <param name="cameraResolution">The camera resolution</param>
        /// <param name="pixelsPerMeter">The pixels per meter</param>
        public void Render(GameObject gameobject, Vector2F cameraPosition, Vector2F cameraResolution, float pixelsPerMeter)
        {
            if (!Visible)
            {
                return;
            }

            bool textureLoadedNow = EnsureTextureLoaded();

            Vector2F position = gameobject.Get<Transform>().Position;
            float spriteRotation = gameobject.Get<Transform>().Rotation;
            Vector2F transformScale = gameobject.Get<Transform>().Scale;

            float uvW = UvScaleX == 0f ? 1f : Math.Abs(UvScaleX);
            float uvH = UvScaleY == 0f ? 1f : Math.Abs(UvScaleY);
            Vector2F framePixels = new Vector2F(Size.X * uvW, Size.Y * uvH);
            if (!IsSpriteVisible(position, framePixels, transformScale, spriteRotation, cameraPosition, cameraResolution, pixelsPerMeter))
            {
                return;
            }

            float worldWidth = framePixels.X / pixelsPerMeter * transformScale.X;
            float worldHeight = framePixels.Y / pixelsPerMeter * transformScale.Y;

            Vector2F ndcOffset = new Vector2F(
                (position.X - cameraPosition.X) / (cameraResolution.X / pixelsPerMeter) * 2.0f,
                (position.Y - cameraPosition.Y) / (cameraResolution.Y / pixelsPerMeter) * 2.0f
            );

            Vector2F ndcScale = new Vector2F(
                worldWidth / (cameraResolution.X / pixelsPerMeter),
                worldHeight / (cameraResolution.Y / pixelsPerMeter)
            );

            textureLoadedNow = ConfigurePassState(textureLoadedNow);

            Gl.GlUniform2F(OffsetLocation, ndcOffset.X, ndcOffset.Y);
            Gl.GlUniform2F(ScaleLocation, ndcScale.X, ndcScale.Y);
            Gl.GlUniform1F(RotationLocation, spriteRotation);
            Gl.GlUniform1I(FlipLocation, Flip ? 1 : 0);
            Gl.GlUniform2F(UvOffsetLocation, UvOffsetX, UvOffsetY);
            Gl.GlUniform2F(UvScaleLocation, UvScaleX == 0f ? 1f : UvScaleX, UvScaleY == 0f ? 1f : UvScaleY);
            Gl.GlUniform4F(TintLocation, TintR, TintG, TintB, TintA);
            Gl.GlUniform1F(ContrastLocation, GlobalContrast);
            Gl.GlUniform1I(TextureLocation, 0); // textura en unidad 0

            ResetLastBoundTexture(textureLoadedNow);
            DrawBoundTexture();
        }

        /// <summary>
        /// Ensures the texture loaded
        /// </summary>
        /// <returns>The bool</returns>
        private bool EnsureTextureLoaded()
        {
            int generation = Gl.ResolverGeneration;
            if (TextureGeneration >= 0 && TextureGeneration != generation)
            {
                Texture = 0;
                TextureLoaded = false;
                TextureShared = false;
                TextureGeneration = generation;
            }

            if (string.IsNullOrEmpty(NameFile) || TextureLoaded)
            {
                return false;
            }

            InitializeSharedResources(Context);
            LoadTexture(NameFile);
            Path = NameFile;
            TextureLoaded = true;
            TextureGeneration = generation;
            return true;
        }

        /// <summary>
        /// Resets the last bound texture using the specified texture loaded now
        /// </summary>
        /// <param name="textureLoadedNow">The texture loaded now</param>
        private static void ResetLastBoundTexture(bool textureLoadedNow)
        {
            if (textureLoadedNow)
            {
                LastBoundTexture = 0;
            }
        }

        /// <summary>
        /// Configures the pass state using the specified texture loaded now
        /// </summary>
        /// <param name="textureLoadedNow">The texture loaded now</param>
        /// <returns>The texture loaded now</returns>
        private static bool ConfigurePassState(bool textureLoadedNow)
        {
            if (!InRenderPass)
            {
                Gl.GlUseProgram(SharedShaderProgram);
                Gl.GlBindVertexArray(SharedVao);
                return textureLoadedNow;
            }

            if (!PassStateReady)
            {
                Gl.GlUseProgram(SharedShaderProgram);
                Gl.GlBindVertexArray(SharedVao);
                Gl.GlEnable(EnableCap.Blend);
                Gl.GlBlendFunc(BlendingFactorSrc.SrcAlpha, BlendingFactorDest.OneMinusSrcAlpha);
                PassStateReady = true;
                return true;
            }

            return textureLoadedNow;
        }

        /// <summary>
        /// Draws the bound texture
        /// </summary>
        private void DrawBoundTexture()
        {
            if (InRenderPass)
            {
                if (Texture != LastBoundTexture)
                {
                    BindTexture(Texture);
                }

                Gl.GlDrawElements(PrimitiveType.Triangles, 6, DrawElementsType.UnsignedInt, IntPtr.Zero);
                return;
            }

            BindTexture(Texture);
            Gl.GlEnable(EnableCap.Blend);
            Gl.GlBlendFunc(BlendingFactorSrc.SrcAlpha, BlendingFactorDest.OneMinusSrcAlpha);
            Gl.GlDrawElements(PrimitiveType.Triangles, 6, DrawElementsType.UnsignedInt, IntPtr.Zero);
            Gl.GlDisable(EnableCap.Blend);
            Gl.GlBindVertexArray(0);
            Gl.GlUseProgram(0);
        }


        /// <summary>
        ///     Ises the sprite visible using the specified sprite world position
        /// </summary>
        /// <param name="spriteWorldPosition">The sprite world position</param>
        /// <param name="spriteSizePixels">The sprite size pixels</param>
        /// <param name="spriteScale">The sprite scale</param>
        /// <param name="rotationDegrees">The rotation degrees</param>
        /// <param name="cameraPosition">The camera position</param>
        /// <param name="cameraResolution">The camera resolution</param>
        /// <param name="pixelsPerMeter">The pixels per meter</param>
        /// <returns>The bool</returns>
        internal static bool IsSpriteVisible(Vector2F spriteWorldPosition, Vector2F spriteSizePixels, Vector2F spriteScale, float rotationDegrees, Vector2F cameraPosition, Vector2F cameraResolution, float pixelsPerMeter)
        {
            float px = (spriteWorldPosition.X - cameraPosition.X) * pixelsPerMeter;
            float py = (spriteWorldPosition.Y - cameraPosition.Y) * pixelsPerMeter;

            float halfW = spriteSizePixels.X * spriteScale.X * 0.5f;
            float halfH = spriteSizePixels.Y * spriteScale.Y * 0.5f;

            if (CustomMathF.Abs(rotationDegrees) > 0.0001f)
            {
                float rad = rotationDegrees * (CustomMathF.Pi / 180f);
                float c = CustomMathF.Abs(CustomMathF.Cos(rad));
                float s = CustomMathF.Abs(CustomMathF.Sin(rad));
                float rotHalfW = c * halfW + s * halfH;
                float rotHalfH = s * halfW + c * halfH;
                halfW = rotHalfW;
                halfH = rotHalfH;
            }

            // NDC = pixel offset / camera resolution, so the visible half-extent in pixels equals the
            // camera resolution itself (not half of it).
            float camHalfW = cameraResolution.X;
            float camHalfH = cameraResolution.Y;

            return !(CustomMathF.Abs(px) > camHalfW + halfW || CustomMathF.Abs(py) > camHalfH + halfH);
        }
    }
}