//  --------------------------------------------------------------------------
//  File:WorldEffectsRenderer.cs
//  Alis.Core.Graphic - OpenGL renderer for soft shadows and procedural particles
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Enums;

namespace Alis.Core.Graphic.Effects
{
    /// <summary>
    ///     Draws <see cref="WorldEffectsBatch" /> content in world space using two small GPU
    ///     programs: soft elliptical ground shadows and procedural particle sprites (soft discs,
    ///     sparks, smoke puffs, hard debris and rings). No textures or reflection are required.
    /// </summary>
    public static class WorldEffectsRenderer
    {
        /// <summary>Floats per shadow vertex: pos(2), local(2), color(4), softness(1).</summary>
        public const int ShadowFloatsPerVertex = 9;

        /// <summary>Floats per particle vertex: pos(2), local(2), color(4), shape(1), seed(1).</summary>
        public const int ParticleFloatsPerVertex = 10;

        /// <summary>
        /// The shadow vertex shader
        /// </summary>
        private const string ShadowVertexShader = @"
            #version 330 core
            layout (location = 0) in vec2 aPos;
            layout (location = 1) in vec2 aLocal;
            layout (location = 2) in vec4 aColor;
            layout (location = 3) in float aSoftness;
            out vec2 vLocal;
            out vec4 vColor;
            out float vSoftness;
            void main()
            {
                gl_Position = vec4(aPos, 0.0, 1.0);
                vLocal = aLocal;
                vColor = aColor;
                vSoftness = aSoftness;
            }";

        /// <summary>
        /// The shadow fragment shader
        /// </summary>
        private const string ShadowFragmentShader = @"
            #version 330 core
            in vec2 vLocal;
            in vec4 vColor;
            in float vSoftness;
            out vec4 FragColor;
            uniform float contrast;
            void main()
            {
                float r = length(vLocal);
                if (r >= 1.0) discard;
                float soft = clamp(vSoftness, 0.02, 1.0);
                float alpha = 1.0 - smoothstep(1.0 - soft, 1.0, r);
                alpha *= alpha;
                if (alpha <= 0.001) discard;
                vec3 graded = clamp((vColor.rgb - 0.5) * contrast + 0.5, 0.0, 1.0);
                FragColor = vec4(graded, vColor.a * alpha);
            }";

        /// <summary>
        /// The particle vertex shader
        /// </summary>
        private const string ParticleVertexShader = @"
            #version 330 core
            layout (location = 0) in vec2 aPos;
            layout (location = 1) in vec2 aLocal;
            layout (location = 2) in vec4 aColor;
            layout (location = 3) in float aShape;
            layout (location = 4) in float aSeed;
            out vec2 vLocal;
            out vec4 vColor;
            flat out float vShape;
            flat out float vSeed;
            void main()
            {
                gl_Position = vec4(aPos, 0.0, 1.0);
                vLocal = aLocal;
                vColor = aColor;
                vShape = aShape;
                vSeed = aSeed;
            }";

        /// <summary>
        /// The particle fragment shader
        /// </summary>
        private const string ParticleFragmentShader = @"
            #version 330 core
            in vec2 vLocal;
            in vec4 vColor;
            flat in float vShape;
            flat in float vSeed;
            out vec4 FragColor;
            uniform float contrast;
            void main()
            {
                float r = length(vLocal);
                float alpha;
                float shade = 1.0;
                if (vShape < 0.5)
                {
                    alpha = 1.0 - smoothstep(0.2, 1.0, r);
                    alpha *= alpha;
                }
                else if (vShape < 1.5)
                {
                    float glow = pow(max(0.0, 1.0 - r), 2.2);
                    float core = 1.0 - smoothstep(0.0, 0.42, r);
                    alpha = clamp(glow * 0.85 + core, 0.0, 1.0);
                }
                else if (vShape < 2.5)
                {
                    float angle = atan(vLocal.y, vLocal.x);
                    float wobble = 0.10 * sin(angle * 3.0 + vSeed * 6.2831) + 0.05 * sin(angle * 5.0 - vSeed * 11.0);
                    float rr = r + wobble * r;
                    alpha = 1.0 - smoothstep(0.15, 1.0, rr);
                    alpha *= alpha;
                }
                else if (vShape < 3.5)
                {
                    vec2 a = abs(vLocal);
                    float m = max(a.x, a.y);
                    alpha = 1.0 - smoothstep(0.76, 1.0, m);
                    shade = 0.74 + 0.26 * clamp((vLocal.x + vLocal.y) * 0.5 + 0.5, 0.0, 1.0);
                }
                else
                {
                    float ring = abs(r - 0.72);
                    alpha = 1.0 - smoothstep(0.06, 0.28, ring);
                }

                if (alpha <= 0.001) discard;
                vec3 rgb = clamp((vColor.rgb * shade - 0.5) * contrast + 0.5, 0.0, 1.0);
                FragColor = vec4(rgb, vColor.a * alpha);
            }";

        /// <summary>
        /// The shadow program
        /// </summary>
        private static uint shadowProgram;
        /// <summary>
        /// The shadow vao
        /// </summary>
        private static uint shadowVao;
        /// <summary>
        /// The shadow vbo
        /// </summary>
        private static uint shadowVbo;
        /// <summary>
        /// The particle program
        /// </summary>
        private static uint particleProgram;
        /// <summary>
        /// The particle vao
        /// </summary>
        private static uint particleVao;
        /// <summary>
        /// The particle vbo
        /// </summary>
        private static uint particleVbo;
        /// <summary>
        /// The initialized
        /// </summary>
        private static bool initialized;
        /// <summary>
        /// The resource generation
        /// </summary>
        private static int resourceGeneration = -1;
        /// <summary>
        /// The shadow floats per vertex
        /// </summary>
        private static float[] shadowVertexBuffer = new float[ShadowFloatsPerVertex * 6 * 64];
        /// <summary>
        /// The particle floats per vertex
        /// </summary>
        private static float[] particleVertexBuffer = new float[ParticleFloatsPerVertex * 6 * 256];
        /// <summary>
        /// The shadow contrast location
        /// </summary>
        private static int shadowContrastLocation = -1;
        /// <summary>
        /// The particle contrast location
        /// </summary>
        private static int particleContrastLocation = -1;

        /// <summary>Global contrast multiplier applied to procedural shadow and particle colours (1 = unchanged).</summary>
        public static float GlobalContrast { get; set; } = 1f;

        /// <summary>
        ///     Builds interleaved NDC vertex data for shadows (6 vertices per shadow, 9 floats each)
        ///     without touching OpenGL, for diagnostics and tests.
        /// </summary>
        /// <param name="shadows">Queued shadows.</param>
        /// <param name="cameraPosition">Camera position in world coordinates.</param>
        /// <param name="cameraResolution">Camera view size used by the engine sprite shader.</param>
        /// <param name="pixelsPerMeter">Pixels per world unit at zoom 1.</param>
        /// <returns>Vertex floats or an empty array when inputs are invalid.</returns>
        public static float[] BuildShadowVertexData(IReadOnlyList<ShadowEffect> shadows, Vector2F cameraPosition,
            Vector2F cameraResolution, float pixelsPerMeter)
        {
            if (shadows == null || shadows.Count == 0 || !IsValidCamera(cameraResolution, pixelsPerMeter))
            {
                return Array.Empty<float>();
            }

            float[] data = new float[shadows.Count * 6 * ShadowFloatsPerVertex];
            WriteShadowVertexData(shadows, cameraPosition, cameraResolution, pixelsPerMeter, data, 0);
            return data;
        }

        /// <summary>
        ///     Builds interleaved NDC vertex data for particles (6 vertices per particle, 10 floats
        ///     each) without touching OpenGL, for diagnostics and tests.
        /// </summary>
        /// <param name="particles">Queued particles.</param>
        /// <param name="cameraPosition">Camera position in world coordinates.</param>
        /// <param name="cameraResolution">Camera view size used by the engine sprite shader.</param>
        /// <param name="pixelsPerMeter">Pixels per world unit at zoom 1.</param>
        /// <returns>Vertex floats or an empty array when inputs are invalid.</returns>
        public static float[] BuildParticleVertexData(IReadOnlyList<ParticleEffect> particles, Vector2F cameraPosition,
            Vector2F cameraResolution, float pixelsPerMeter)
        {
            if (particles == null || particles.Count == 0 || !IsValidCamera(cameraResolution, pixelsPerMeter))
            {
                return Array.Empty<float>();
            }

            float[] data = new float[particles.Count * 6 * ParticleFloatsPerVertex];
            WriteParticleVertexData(particles, cameraPosition, cameraResolution, pixelsPerMeter, data, 0);
            return data;
        }

        /// <summary>Draws every shadow in the batch as a batched procedural soft ellipse pass.</summary>
        /// <param name="batch">Effects batch to read.</param>
        /// <param name="cameraPosition">Camera position in world coordinates.</param>
        /// <param name="cameraResolution">Camera view size used by the engine sprite shader.</param>
        /// <param name="pixelsPerMeter">Pixels per world unit at zoom 1.</param>
        public static void RenderShadows(WorldEffectsBatch batch, Vector2F cameraPosition, Vector2F cameraResolution, float pixelsPerMeter)
        {
            if (batch == null || batch.Shadows.Count == 0 || !IsValidCamera(cameraResolution, pixelsPerMeter))
            {
                return;
            }

            int required = batch.Shadows.Count * 6 * ShadowFloatsPerVertex;
            if (shadowVertexBuffer.Length < required)
            {
                shadowVertexBuffer = new float[Math.Max(required, shadowVertexBuffer.Length * 2)];
            }

            WriteShadowVertexData(batch.Shadows, cameraPosition, cameraResolution, pixelsPerMeter, shadowVertexBuffer, 0);
            EnsureInitialized();
            Gl.GlEnable(EnableCap.Blend);
            Gl.GlBlendFunc(BlendingFactorSrc.SrcAlpha, BlendingFactorDest.OneMinusSrcAlpha);
            Gl.GlDisable(EnableCap.DepthTest);
            Gl.GlUseProgram(shadowProgram);
            Gl.GlUniform1F(shadowContrastLocation, GlobalContrast);
            Gl.GlBindVertexArray(shadowVao);
            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, shadowVbo);
            Gl.GlBufferDataSpan(BufferTarget.ArrayBuffer, new Span<float>(shadowVertexBuffer, 0, required), BufferUsageHint.DynamicDraw);
            Gl.GlDrawArrays(PrimitiveType.Triangles, 0, required / ShadowFloatsPerVertex);
            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, 0);
            Gl.GlBindVertexArray(0);
            Gl.GlUseProgram(0);
            Gl.GlDisable(EnableCap.Blend);
        }

        /// <summary>Draws every particle in the batch in one batched procedural shader pass.</summary>
        /// <param name="batch">Effects batch to read.</param>
        /// <param name="cameraPosition">Camera position in world coordinates.</param>
        /// <param name="cameraResolution">Camera view size used by the engine sprite shader.</param>
        /// <param name="pixelsPerMeter">Pixels per world unit at zoom 1.</param>
        public static void RenderParticles(WorldEffectsBatch batch, Vector2F cameraPosition, Vector2F cameraResolution, float pixelsPerMeter)
        {
            if (batch == null || batch.Particles.Count == 0 || !IsValidCamera(cameraResolution, pixelsPerMeter))
            {
                return;
            }

            int required = batch.Particles.Count * 6 * ParticleFloatsPerVertex;
            if (particleVertexBuffer.Length < required)
            {
                particleVertexBuffer = new float[Math.Max(required, particleVertexBuffer.Length * 2)];
            }

            WriteParticleVertexData(batch.Particles, cameraPosition, cameraResolution, pixelsPerMeter, particleVertexBuffer, 0);
            EnsureInitialized();
            Gl.GlEnable(EnableCap.Blend);
            Gl.GlBlendFunc(BlendingFactorSrc.SrcAlpha, BlendingFactorDest.OneMinusSrcAlpha);
            Gl.GlDisable(EnableCap.DepthTest);
            Gl.GlUseProgram(particleProgram);
            Gl.GlUniform1F(particleContrastLocation, GlobalContrast);
            Gl.GlBindVertexArray(particleVao);
            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, particleVbo);
            Gl.GlBufferDataSpan(BufferTarget.ArrayBuffer, new Span<float>(particleVertexBuffer, 0, required), BufferUsageHint.DynamicDraw);
            Gl.GlDrawArrays(PrimitiveType.Triangles, 0, required / ParticleFloatsPerVertex);
            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, 0);
            Gl.GlBindVertexArray(0);
            Gl.GlUseProgram(0);
            Gl.GlDisable(EnableCap.Blend);
        }

        /// <summary>
        /// Ises the valid camera using the specified camera resolution
        /// </summary>
        /// <param name="cameraResolution">The camera resolution</param>
        /// <param name="pixelsPerMeter">The pixels per meter</param>
        /// <returns>The bool</returns>
        private static bool IsValidCamera(Vector2F cameraResolution, float pixelsPerMeter)
        {
            return pixelsPerMeter > 0f && cameraResolution.X > 0f && cameraResolution.Y > 0f &&
                   IsFinite(pixelsPerMeter) && IsFinite(cameraResolution.X) && IsFinite(cameraResolution.Y);
        }

        /// <summary>
        /// Ises the finite using the specified pixels per meter
        /// </summary>
        /// <param name="pixelsPerMeter">The pixels per meter</param>
        /// <returns>The bool</returns>
        private static bool IsFinite(float pixelsPerMeter)
        {
            return !float.IsNaN(pixelsPerMeter) && !float.IsInfinity(pixelsPerMeter);
        }

        /// <summary>
        /// Writes the shadow vertex data using the specified shadows
        /// </summary>
        /// <param name="shadows">The shadows</param>
        /// <param name="cameraPosition">The camera position</param>
        /// <param name="cameraResolution">The camera resolution</param>
        /// <param name="pixelsPerMeter">The pixels per meter</param>
        /// <param name="destination">The destination</param>
        /// <param name="offset">The offset</param>
        private static void WriteShadowVertexData(IReadOnlyList<ShadowEffect> shadows, Vector2F cameraPosition,
            Vector2F cameraResolution, float pixelsPerMeter, float[] destination, int offset)
        {
            float ndcScaleX = 2f * pixelsPerMeter / cameraResolution.X;
            float ndcScaleY = 2f * pixelsPerMeter / cameraResolution.Y;
            int write = offset;
            for (int i = 0; i < shadows.Count; i++)
            {
                ShadowEffect shadow = shadows[i];
                float cx = (shadow.Position.X - cameraPosition.X) * ndcScaleX;
                float cy = (shadow.Position.Y - cameraPosition.Y) * ndcScaleY;
                float radians = shadow.Rotation * (CustomMathF.Pi / 180f);
                float cos = CustomMathF.Cos(radians);
                float sin = CustomMathF.Sin(radians);
                float halfW = shadow.Width * 0.5f;
                float halfH = shadow.Height * 0.5f;
                float r = shadow.Color.R / 255f;
                float g = shadow.Color.G / 255f;
                float b = shadow.Color.B / 255f;
                float a = shadow.Opacity * (shadow.Color.A / 255f);
                float softness = CustomMathF.Clamp(shadow.Softness, 0f, 1f);

                WriteShadowVertex(destination, ref write, Corner(cx, cy, cos, sin, halfW, halfH, -1f, -1f, ndcScaleX, ndcScaleY), -1f, -1f, r, g, b, a, softness);
                WriteShadowVertex(destination, ref write, Corner(cx, cy, cos, sin, halfW, halfH, 1f, -1f, ndcScaleX, ndcScaleY), 1f, -1f, r, g, b, a, softness);
                WriteShadowVertex(destination, ref write, Corner(cx, cy, cos, sin, halfW, halfH, 1f, 1f, ndcScaleX, ndcScaleY), 1f, 1f, r, g, b, a, softness);
                WriteShadowVertex(destination, ref write, Corner(cx, cy, cos, sin, halfW, halfH, -1f, -1f, ndcScaleX, ndcScaleY), -1f, -1f, r, g, b, a, softness);
                WriteShadowVertex(destination, ref write, Corner(cx, cy, cos, sin, halfW, halfH, 1f, 1f, ndcScaleX, ndcScaleY), 1f, 1f, r, g, b, a, softness);
                WriteShadowVertex(destination, ref write, Corner(cx, cy, cos, sin, halfW, halfH, -1f, 1f, ndcScaleX, ndcScaleY), -1f, 1f, r, g, b, a, softness);
            }
        }

        /// <summary>
        /// Writes the particle vertex data using the specified particles
        /// </summary>
        /// <param name="particles">The particles</param>
        /// <param name="cameraPosition">The camera position</param>
        /// <param name="cameraResolution">The camera resolution</param>
        /// <param name="pixelsPerMeter">The pixels per meter</param>
        /// <param name="destination">The destination</param>
        /// <param name="offset">The offset</param>
        private static void WriteParticleVertexData(IReadOnlyList<ParticleEffect> particles, Vector2F cameraPosition,
            Vector2F cameraResolution, float pixelsPerMeter, float[] destination, int offset)
        {
            float ndcScaleX = 2f * pixelsPerMeter / cameraResolution.X;
            float ndcScaleY = 2f * pixelsPerMeter / cameraResolution.Y;
            int write = offset;
            for (int i = 0; i < particles.Count; i++)
            {
                ParticleEffect particle = particles[i];
                float cx = (particle.Position.X - cameraPosition.X) * ndcScaleX;
                float cy = (particle.Position.Y - cameraPosition.Y) * ndcScaleY;
                float radians = particle.Rotation * (CustomMathF.Pi / 180f);
                float cos = CustomMathF.Cos(radians);
                float sin = CustomMathF.Sin(radians);
                float halfW = particle.Size * particle.Stretch * 0.5f;
                float halfH = particle.Size * 0.5f;
                float r = particle.Color.R / 255f;
                float g = particle.Color.G / 255f;
                float b = particle.Color.B / 255f;
                float a = particle.Color.A / 255f;
                float shape = (float) (int) particle.Shape;
                float seed = CustomMathF.Clamp(particle.Seed, 0f, 1f);

                WriteParticleVertex(destination, ref write, Corner(cx, cy, cos, sin, halfW, halfH, -1f, -1f, ndcScaleX, ndcScaleY), -1f, -1f, r, g, b, a, shape, seed);
                WriteParticleVertex(destination, ref write, Corner(cx, cy, cos, sin, halfW, halfH, 1f, -1f, ndcScaleX, ndcScaleY), 1f, -1f, r, g, b, a, shape, seed);
                WriteParticleVertex(destination, ref write, Corner(cx, cy, cos, sin, halfW, halfH, 1f, 1f, ndcScaleX, ndcScaleY), 1f, 1f, r, g, b, a, shape, seed);
                WriteParticleVertex(destination, ref write, Corner(cx, cy, cos, sin, halfW, halfH, -1f, -1f, ndcScaleX, ndcScaleY), -1f, -1f, r, g, b, a, shape, seed);
                WriteParticleVertex(destination, ref write, Corner(cx, cy, cos, sin, halfW, halfH, 1f, 1f, ndcScaleX, ndcScaleY), 1f, 1f, r, g, b, a, shape, seed);
                WriteParticleVertex(destination, ref write, Corner(cx, cy, cos, sin, halfW, halfH, -1f, 1f, ndcScaleX, ndcScaleY), -1f, 1f, r, g, b, a, shape, seed);
            }
        }

        /// <summary>
        /// Corners the center x
        /// </summary>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="cos">The cos</param>
        /// <param name="sin">The sin</param>
        /// <param name="halfW">The half</param>
        /// <param name="halfH">The half</param>
        /// <param name="u">The </param>
        /// <param name="v">The </param>
        /// <param name="ndcScaleX">The ndc scale</param>
        /// <param name="ndcScaleY">The ndc scale</param>
        /// <returns>The vector</returns>
        private static Vector2F Corner(float centerX, float centerY, float cos, float sin, float halfW, float halfH,
            float u, float v, float ndcScaleX, float ndcScaleY)
        {
            float lx = u * halfW;
            float ly = v * halfH;
            float rx = cos * lx - sin * ly;
            float ry = sin * lx + cos * ly;
            return new Vector2F(centerX + rx * ndcScaleX, centerY + ry * ndcScaleY);
        }

        /// <summary>
        /// Writes the shadow vertex using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="write">The write</param>
        /// <param name="position">The position</param>
        /// <param name="u">The </param>
        /// <param name="v">The </param>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        /// <param name="a">The </param>
        /// <param name="softness">The softness</param>
        private static void WriteShadowVertex(float[] data, ref int write, Vector2F position, float u, float v,
            float r, float g, float b, float a, float softness)
        {
            data[write++] = position.X;
            data[write++] = position.Y;
            data[write++] = u;
            data[write++] = v;
            data[write++] = r;
            data[write++] = g;
            data[write++] = b;
            data[write++] = a;
            data[write++] = softness;
        }

        /// <summary>
        /// Writes the particle vertex using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="write">The write</param>
        /// <param name="position">The position</param>
        /// <param name="u">The </param>
        /// <param name="v">The </param>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        /// <param name="a">The </param>
        /// <param name="shape">The shape</param>
        /// <param name="seed">The seed</param>
        private static void WriteParticleVertex(float[] data, ref int write, Vector2F position, float u, float v,
            float r, float g, float b, float a, float shape, float seed)
        {
            data[write++] = position.X;
            data[write++] = position.Y;
            data[write++] = u;
            data[write++] = v;
            data[write++] = r;
            data[write++] = g;
            data[write++] = b;
            data[write++] = a;
            data[write++] = shape;
            data[write++] = seed;
        }

        /// <summary>
        /// Ensures the initialized
        /// </summary>
        private static void EnsureInitialized()
        {
            int generation = Gl.ResolverGeneration;
            if (initialized && resourceGeneration == generation)
            {
                return;
            }

            initialized = false;
            shadowProgram = CreateProgram(ShadowVertexShader, ShadowFragmentShader);
            shadowContrastLocation = Gl.GlGetUniformLocation(shadowProgram, "contrast");
            shadowVao = Gl.GenVertexArray();
            shadowVbo = Gl.GenBuffer();
            ConfigureShadowLayout();
            particleProgram = CreateProgram(ParticleVertexShader, ParticleFragmentShader);
            particleContrastLocation = Gl.GlGetUniformLocation(particleProgram, "contrast");
            particleVao = Gl.GenVertexArray();
            particleVbo = Gl.GenBuffer();
            ConfigureParticleLayout();
            initialized = true;
            resourceGeneration = generation;
        }

        /// <summary>
        /// Configures the shadow layout
        /// </summary>
        private static void ConfigureShadowLayout()
        {
            const int stride = ShadowFloatsPerVertex * sizeof(float);
            Gl.GlBindVertexArray(shadowVao);
            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, shadowVbo);
            Gl.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, stride, IntPtr.Zero);
            Gl.EnableVertexAttribArray(0);
            Gl.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, stride, new IntPtr(2 * sizeof(float)));
            Gl.EnableVertexAttribArray(1);
            Gl.VertexAttribPointer(2, 4, VertexAttribPointerType.Float, false, stride, new IntPtr(4 * sizeof(float)));
            Gl.EnableVertexAttribArray(2);
            Gl.VertexAttribPointer(3, 1, VertexAttribPointerType.Float, false, stride, new IntPtr(8 * sizeof(float)));
            Gl.EnableVertexAttribArray(3);
            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, 0);
            Gl.GlBindVertexArray(0);
        }

        /// <summary>
        /// Configures the particle layout
        /// </summary>
        private static void ConfigureParticleLayout()
        {
            const int stride = ParticleFloatsPerVertex * sizeof(float);
            Gl.GlBindVertexArray(particleVao);
            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, particleVbo);
            Gl.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, stride, IntPtr.Zero);
            Gl.EnableVertexAttribArray(0);
            Gl.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, stride, new IntPtr(2 * sizeof(float)));
            Gl.EnableVertexAttribArray(1);
            Gl.VertexAttribPointer(2, 4, VertexAttribPointerType.Float, false, stride, new IntPtr(4 * sizeof(float)));
            Gl.EnableVertexAttribArray(2);
            Gl.VertexAttribPointer(3, 1, VertexAttribPointerType.Float, false, stride, new IntPtr(8 * sizeof(float)));
            Gl.EnableVertexAttribArray(3);
            Gl.VertexAttribPointer(4, 1, VertexAttribPointerType.Float, false, stride, new IntPtr(9 * sizeof(float)));
            Gl.EnableVertexAttribArray(4);
            Gl.GlBindBuffer(BufferTarget.ArrayBuffer, 0);
            Gl.GlBindVertexArray(0);
        }

        /// <summary>
        /// Creates the program using the specified vertex source
        /// </summary>
        /// <param name="vertexSource">The vertex source</param>
        /// <param name="fragmentSource">The fragment source</param>
        /// <returns>The program</returns>
        private static uint CreateProgram(string vertexSource, string fragmentSource)
        {
            uint vertexShader = Gl.GlCreateShader(ShaderType.VertexShader);
            Gl.ShaderSource(vertexShader, vertexSource);
            Gl.GlCompileShader(vertexShader);
            if (!Gl.GetShaderCompileStatus(vertexShader))
            {
                Console.WriteLine("[WorldEffectsRenderer] Vertex shader error: " + Gl.GetShaderInfoLog(vertexShader));
            }

            uint fragmentShader = Gl.GlCreateShader(ShaderType.FragmentShader);
            Gl.ShaderSource(fragmentShader, fragmentSource);
            Gl.GlCompileShader(fragmentShader);
            if (!Gl.GetShaderCompileStatus(fragmentShader))
            {
                Console.WriteLine("[WorldEffectsRenderer] Fragment shader error: " + Gl.GetShaderInfoLog(fragmentShader));
            }

            uint program = Gl.GlCreateProgram();
            Gl.GlAttachShader(program, vertexShader);
            Gl.GlAttachShader(program, fragmentShader);
            Gl.GlLinkProgram(program);
            if (!Gl.GetProgramLinkStatus(program))
            {
                Console.WriteLine("[WorldEffectsRenderer] Program link error: " + Gl.GetProgramInfoLog(program));
            }

            Gl.GlDeleteShader(vertexShader);
            Gl.GlDeleteShader(fragmentShader);
            return program;
        }
    }
}
