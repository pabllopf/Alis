using System;
using System.IO;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Headless tests for SceneGlRenderer initialization, batching and error paths using a fake device.</summary>
    public class SceneGlRendererCoverageTests
    {
        /// <summary>
        /// The fake device class
        /// </summary>
        /// <seealso cref="IGraphicsDevice"/>
        private sealed class FakeDevice : IGraphicsDevice
        {
            /// <summary>
            /// The fail vertex
            /// </summary>
            public bool FailVertex;
            /// <summary>
            /// The fail fragment
            /// </summary>
            public bool FailFragment;
            /// <summary>
            /// The fail link
            /// </summary>
            public bool FailLink;
            /// <summary>
            /// The throw on gen texture
            /// </summary>
            public bool ThrowOnGenTexture;
            /// <summary>
            /// The throw on draw
            /// </summary>
            public bool ThrowOnDraw;
            /// <summary>
            /// The draw calls
            /// </summary>
            public int DrawCalls;

            /// <summary>
            /// Gets the value of the api name
            /// </summary>
            public string ApiName => "Fake";
            /// <summary>
            /// Gets the value of the renderer name
            /// </summary>
            public string RendererName => "FakeRenderer";

            /// <summary>
            /// Creates the shader using the specified stage
            /// </summary>
            /// <param name="stage">The stage</param>
            /// <param name="source">The source</param>
            /// <param name="success">The success</param>
            /// <param name="infoLog">The info log</param>
            /// <returns>The uint</returns>
            public uint CreateShader(GraphicsShaderStage stage, string source, out bool success, out string infoLog)
            {
                success = stage == GraphicsShaderStage.Vertex ? !FailVertex : !FailFragment;
                infoLog = success ? string.Empty : "shader error";
                return (uint) (stage == GraphicsShaderStage.Vertex ? 1 : 2);
            }

            /// <summary>
            /// Deletes the shader using the specified shader
            /// </summary>
            /// <param name="shader">The shader</param>
            public void DeleteShader(uint shader) { }
            /// <summary>
            /// Creates the program
            /// </summary>
            /// <returns>The uint</returns>
            public uint CreateProgram() => 3;
            /// <summary>
            /// Attaches the shader using the specified program
            /// </summary>
            /// <param name="program">The program</param>
            /// <param name="shader">The shader</param>
            public void AttachShader(uint program, uint shader) { }

            /// <summary>
            /// Links the program using the specified program
            /// </summary>
            /// <param name="program">The program</param>
            /// <param name="infoLog">The info log</param>
            /// <returns>The bool</returns>
            public bool LinkProgram(uint program, out string infoLog)
            {
                infoLog = FailLink ? "link error" : string.Empty;
                return !FailLink;
            }

            /// <summary>
            /// Deletes the program using the specified program
            /// </summary>
            /// <param name="program">The program</param>
            public void DeleteProgram(uint program) { }
            /// <summary>
            /// Gets the uniform location using the specified program
            /// </summary>
            /// <param name="program">The program</param>
            /// <param name="name">The name</param>
            /// <returns>The int</returns>
            public int GetUniformLocation(uint program, string name) => name.Length;
            /// <summary>
            /// Sets the uniform 1 using the specified program
            /// </summary>
            /// <param name="program">The program</param>
            /// <param name="location">The location</param>
            /// <param name="value">The value</param>
            public void SetUniform1(uint program, int location, int value) { }
            /// <summary>
            /// Sets the uniform 1 using the specified program
            /// </summary>
            /// <param name="program">The program</param>
            /// <param name="location">The location</param>
            /// <param name="value">The value</param>
            public void SetUniform1(uint program, int location, float value) { }
            /// <summary>
            /// Sets the uniform 2 using the specified program
            /// </summary>
            /// <param name="program">The program</param>
            /// <param name="location">The location</param>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            public void SetUniform2(uint program, int location, float x, float y) { }
            /// <summary>
            /// Sets the uniform matrix 4 using the specified location
            /// </summary>
            /// <param name="location">The location</param>
            /// <param name="matrix">The matrix</param>
            public void SetUniformMatrix4(int location, ReadOnlySpan<float> matrix) { }
            /// <summary>
            /// Gens the vertex array
            /// </summary>
            /// <returns>The uint</returns>
            public uint GenVertexArray() => 10;
            /// <summary>
            /// Binds the vertex array using the specified vertex array
            /// </summary>
            /// <param name="vertexArray">The vertex array</param>
            public void BindVertexArray(uint vertexArray) { }
            /// <summary>
            /// Deletes the vertex array using the specified vertex array
            /// </summary>
            /// <param name="vertexArray">The vertex array</param>
            public void DeleteVertexArray(uint vertexArray) { }
            /// <summary>
            /// Gens the buffer
            /// </summary>
            /// <returns>The uint</returns>
            public uint GenBuffer() => 11;
            /// <summary>
            /// Binds the buffer using the specified target
            /// </summary>
            /// <param name="target">The target</param>
            /// <param name="buffer">The buffer</param>
            public void BindBuffer(GraphicsBufferTarget target, uint buffer) { }
            /// <summary>
            /// Uploads the buffer using the specified target
            /// </summary>
            /// <param name="target">The target</param>
            /// <param name="data">The data</param>
            /// <param name="usage">The usage</param>
            public void UploadBuffer(GraphicsBufferTarget target, ReadOnlySpan<byte> data, GraphicsBufferUsage usage) { }
            /// <summary>
            /// Uploads the buffer using the specified target
            /// </summary>
            /// <param name="target">The target</param>
            /// <param name="data">The data</param>
            /// <param name="byteLength">The byte length</param>
            /// <param name="usage">The usage</param>
            public void UploadBuffer(GraphicsBufferTarget target, IntPtr data, int byteLength, GraphicsBufferUsage usage) { }
            /// <summary>
            /// Deletes the buffer using the specified buffer
            /// </summary>
            /// <param name="buffer">The buffer</param>
            public void DeleteBuffer(uint buffer) { }
            /// <summary>
            /// Defines the vertex attribute using the specified index
            /// </summary>
            /// <param name="index">The index</param>
            /// <param name="components">The components</param>
            /// <param name="type">The type</param>
            /// <param name="normalized">The normalized</param>
            /// <param name="stride">The stride</param>
            /// <param name="offset">The offset</param>
            public void DefineVertexAttribute(int index, int components, GraphicsAttributeType type, bool normalized, int stride, int offset) { }
            /// <summary>
            /// Enables the vertex attribute using the specified index
            /// </summary>
            /// <param name="index">The index</param>
            public void EnableVertexAttribute(int index) { }

            /// <summary>
            /// Gens the texture
            /// </summary>
            /// <exception cref="InvalidOperationException">gen texture failure</exception>
            /// <returns>The uint</returns>
            public uint GenTexture()
            {
                if (ThrowOnGenTexture)
                {
                    throw new InvalidOperationException("gen texture failure");
                }

                return 20;
            }

            /// <summary>
            /// Deletes the texture using the specified texture
            /// </summary>
            /// <param name="texture">The texture</param>
            public void DeleteTexture(uint texture) { }
            /// <summary>
            /// Actives the texture using the specified unit
            /// </summary>
            /// <param name="unit">The unit</param>
            public void ActiveTexture(int unit) { }
            /// <summary>
            /// Binds the texture using the specified texture
            /// </summary>
            /// <param name="texture">The texture</param>
            public void BindTexture(uint texture) { }
            /// <summary>
            /// Uploads the texture 2 d using the specified width
            /// </summary>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            /// <param name="rgbaPixels">The rgba pixels</param>
            /// <param name="filter">The filter</param>
            /// <param name="wrap">The wrap</param>
            public void UploadTexture2D(int width, int height, IntPtr rgbaPixels, GraphicsTextureFilter filter, GraphicsTextureWrap wrap) { }
            /// <summary>
            /// Gens the framebuffer
            /// </summary>
            /// <returns>The uint</returns>
            public uint GenFramebuffer() => 30;
            /// <summary>
            /// Binds the framebuffer using the specified framebuffer
            /// </summary>
            /// <param name="framebuffer">The framebuffer</param>
            public void BindFramebuffer(uint framebuffer) { }
            /// <summary>
            /// Attaches the color texture using the specified texture
            /// </summary>
            /// <param name="texture">The texture</param>
            public void AttachColorTexture(uint texture) { }
            /// <summary>
            /// Sets the viewport using the specified x
            /// </summary>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            public void SetViewport(int x, int y, int width, int height) { }
            /// <summary>
            /// Sets the scissor using the specified x
            /// </summary>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            public void SetScissor(int x, int y, int width, int height) { }
            /// <summary>
            /// Sets the capability using the specified capability
            /// </summary>
            /// <param name="capability">The capability</param>
            /// <param name="enabled">The enabled</param>
            public void SetCapability(GraphicsCapability capability, bool enabled) { }
            /// <summary>
            /// Sets the blend equation using the specified equation
            /// </summary>
            /// <param name="equation">The equation</param>
            public void SetBlendEquation(GraphicsBlendEquation equation) { }
            /// <summary>
            /// Sets the blend function using the specified source
            /// </summary>
            /// <param name="source">The source</param>
            /// <param name="destination">The destination</param>
            public void SetBlendFunction(GraphicsBlendFactor source, GraphicsBlendFactor destination) { }
            /// <summary>
            /// Sets the clear color using the specified red
            /// </summary>
            /// <param name="red">The red</param>
            /// <param name="green">The green</param>
            /// <param name="blue">The blue</param>
            /// <param name="alpha">The alpha</param>
            public void SetClearColor(float red, float green, float blue, float alpha) { }
            /// <summary>
            /// Clears the mask
            /// </summary>
            /// <param name="mask">The mask</param>
            public void Clear(GraphicsClearMasks mask) { }
            /// <summary>
            /// Uses the program using the specified program
            /// </summary>
            /// <param name="program">The program</param>
            public void UseProgram(uint program) { }

            /// <summary>
            /// Draws the arrays using the specified mode
            /// </summary>
            /// <param name="mode">The mode</param>
            /// <param name="first">The first</param>
            /// <param name="count">The count</param>
            /// <exception cref="InvalidOperationException">draw failure</exception>
            public void DrawArrays(GraphicsPrimitiveType mode, int first, int count)
            {
                if (ThrowOnDraw)
                {
                    throw new InvalidOperationException("draw failure");
                }

                DrawCalls++;
            }

            /// <summary>
            /// Draws the elements using the specified mode
            /// </summary>
            /// <param name="mode">The mode</param>
            /// <param name="count">The count</param>
            /// <param name="type">The type</param>
            /// <param name="offsetBytes">The offset bytes</param>
            public void DrawElements(GraphicsPrimitiveType mode, int count, GraphicsIndexType type, int offsetBytes) { }
            /// <summary>
            /// Gets the error
            /// </summary>
            /// <returns>The int</returns>
            public int GetError() => 0;
        }

        /// <summary>
        /// Finds the repo root
        /// </summary>
        /// <returns>The dir</returns>
        private static string FindRepoRoot()
        {
            string dir = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(dir) && !File.Exists(Path.Combine(dir, "alis.slnx")))
            {
                dir = Directory.GetParent(dir)?.FullName;
            }

            return dir;
        }

        /// <summary>
        /// Tests that initialize handles missing device shader failures catch and idempotence
        /// </summary>
        [Fact]
        public void Initialize_HandlesMissingDeviceShaderFailuresCatchAndIdempotence()
        {
            GraphicsRuntime.Clear();
            SceneGlRenderer.Dispose();
            Assert.False(SceneGlRenderer.Initialize());
            Assert.False(SceneGlRenderer.Render(new SceneDocument(), new SceneView { Size = new Vector2F(32f, 32f) }, 32, 32, null));

            FakeDevice device = new FakeDevice();
            GraphicsRuntime.SetActive(null, device);
            device.FailVertex = true;
            Assert.False(SceneGlRenderer.Initialize());
            device.FailVertex = false;
            device.FailFragment = true;
            Assert.False(SceneGlRenderer.Initialize());
            device.FailFragment = false;
            device.FailLink = true;
            Assert.False(SceneGlRenderer.Initialize());
            device.FailLink = false;
            device.ThrowOnGenTexture = true;
            Assert.False(SceneGlRenderer.Initialize());
            device.ThrowOnGenTexture = false;
            Assert.True(SceneGlRenderer.Initialize());
            Assert.True(SceneGlRenderer.Initialize());
            SceneGlRenderer.Dispose();
            Assert.False(SceneGlRenderer.IsAvailable);
            GraphicsRuntime.Clear();
            SceneGlRenderer.Dispose();
        }

        /// <summary>
        /// Tests that render draws shapes sprites lines and handles resize and errors
        /// </summary>
        [Fact]
        public void Render_DrawsShapesSpritesLinesAndHandlesResizeAndErrors()
        {
            string repoRoot = FindRepoRoot();
            string tempRoot = Path.Combine(Path.GetTempPath(), "alis-glrender-cov-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(tempRoot, "Assets"));
            File.Copy(Path.Combine(repoRoot, "1_Presentation", "Engine", "src", "Assets", "Sprites", "Engine_platform.bmp"),
                Path.Combine(tempRoot, "Assets", "sprite.bmp"), true);
            FakeDevice device = new FakeDevice();
            GraphicsRuntime.SetActive(null, device);
            Assert.True(SceneGlRenderer.Initialize());
            try
            {
                SceneDocument scene = new SceneDocument { WorldSize = new Vector2F(100f, 100f), Gravity = 0f };
                foreach (SceneShapeKind shape in Enum.GetValues(typeof(SceneShapeKind)))
                {
                    scene.Objects.Add(new SceneObject
                    {
                        Id = scene.Objects.Count + 1, Shape = shape, Position = new Vector2F(50f, 50f),
                        Size = new Vector2F(20f, 20f), CornerRadius = 3f, Rotation = 30f, LineThickness = 3f
                    });
                }

                scene.Objects.Add(new SceneObject { Id = 100, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(50f, 50f), Size = new Vector2F(20f, 20f), TexturePath = "sprite.bmp" });
                scene.Objects.Add(new SceneObject { Id = 101, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(50f, 50f), Size = new Vector2F(20f, 20f), Visible = false });
                scene.Objects.Add(new SceneObject { Id = 102, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(5000f, 5000f), Size = new Vector2F(20f, 20f) });
                scene.Objects.Add(new SceneObject { Id = 103, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(50f, 50f), Size = new Vector2F(20f, 20f), Active = false });
                scene.Objects.Add(new SceneObject { Id = 104, Shape = SceneShapeKind.Empty, Position = new Vector2F(50f, 50f) });

                SceneView view = new SceneView { Origin = Vector2F.Zero, Size = new Vector2F(64f, 64f), Center = new Vector2F(50f, 50f), Zoom = 1f };
                GraphicsRenderOptions options = new GraphicsRenderOptions { PixelPerfect = true, BatchDrawCalls = true, FrustumCulling = true };
                GraphicsRenderConfiguration.Apply(options);
                Assert.True(SceneGlRenderer.Render(scene, view, 64, 64, tempRoot));
                Assert.True(SceneGlRenderer.LastObjects > 0);
                Assert.True(SceneGlRenderer.LastVertices > 0);
                Assert.True(SceneGlRenderer.LastCulledObjects > 0);
                Assert.NotEqual(IntPtr.Zero, SceneGlRenderer.OutputTexture);
                device.DrawCalls = 0;
                options.BatchDrawCalls = false;
                GraphicsRenderConfiguration.Apply(options);
                Assert.True(SceneGlRenderer.Render(scene, view, 32, 32, tempRoot));
                Assert.True(device.DrawCalls > 0);
                device.DrawCalls = 0;
                Assert.True(SceneGlRenderer.Render(scene, view, 32, 32, tempRoot));
                Assert.True(device.DrawCalls > 0);
                Assert.False(SceneGlRenderer.Render(null, view, 32, 32, tempRoot));
                Assert.False(SceneGlRenderer.Render(scene, view, 0, 32, tempRoot));
                Assert.False(SceneGlRenderer.Render(scene, view, 32, 0, tempRoot));

                FakeDevice failing = new FakeDevice();
                GraphicsRuntime.SetActive(null, failing);
                SceneGlRenderer.Dispose();
                Assert.True(SceneGlRenderer.Initialize());
                failing.ThrowOnDraw = true;
                scene.Objects.Clear();
                scene.Objects.Add(new SceneObject { Id = 200, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(50f, 50f), Size = new Vector2F(20f, 20f) });
                Assert.False(SceneGlRenderer.Render(scene, view, 64, 64, tempRoot));
                GraphicsRuntime.Clear();
                Assert.False(SceneGlRenderer.Render(scene, view, 64, 64, tempRoot));
            }
            finally
            {
                SceneGlRenderer.Dispose();
                TextureLibrary.Clear();
                GraphicsRuntime.Clear();
                GraphicsRenderConfiguration.Reset();
                if (Directory.Exists(tempRoot))
                {
                    Directory.Delete(tempRoot, true);
                }
            }
        }
    }
}
