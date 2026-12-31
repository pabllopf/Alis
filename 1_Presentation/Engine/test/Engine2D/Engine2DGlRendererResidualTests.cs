using System;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Residual coverage for GL batch growth, texture fallback, cleanup failure and dispose catch.</summary>
    public class Engine2DGlRendererResidualTests
    {
        /// <summary>
        /// The throw device class
        /// </summary>
        /// <seealso cref="IGraphicsDevice"/>
        private sealed class ThrowDevice : IGraphicsDevice
        {
            /// <summary>
            /// The throw on draw
            /// </summary>
            public bool ThrowOnDraw;
            /// <summary>
            /// The on draw
            /// </summary>
            public Action OnDraw;
            /// <summary>
            /// The throw on bind framebuffer
            /// </summary>
            public bool ThrowOnBindFramebuffer;
            /// <summary>
            /// The throw on delete
            /// </summary>
            public bool ThrowOnDelete;
            /// <summary>
            /// Gets the value of the api name
            /// </summary>
            public string ApiName => "Throw";
            /// <summary>
            /// Gets the value of the renderer name
            /// </summary>
            public string RendererName => "Throw";
            /// <summary>
            /// Creates the shader using the specified stage
            /// </summary>
            /// <param name="stage">The stage</param>
            /// <param name="source">The source</param>
            /// <param name="success">The success</param>
            /// <param name="infoLog">The info log</param>
            /// <returns>The uint</returns>
            public uint CreateShader(GraphicsShaderStage stage, string source, out bool success, out string infoLog)
            { success = true; infoLog = string.Empty; return 1; }
            /// <summary>
            /// Deletes the shader using the specified shader
            /// </summary>
            /// <param name="shader">The shader</param>
            public void DeleteShader(uint shader) { }
            /// <summary>
            /// Creates the program
            /// </summary>
            /// <returns>The uint</returns>
            public uint CreateProgram() => 1;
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
            public bool LinkProgram(uint program, out string infoLog) { infoLog = string.Empty; return true; }
            /// <summary>
            /// Deletes the program using the specified program
            /// </summary>
            /// <param name="program">The program</param>
            /// <exception cref="InvalidOperationException">delete</exception>
            public void DeleteProgram(uint program) { if (ThrowOnDelete) throw new InvalidOperationException("delete"); }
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
            /// <returns>The uint</returns>
            public uint GenTexture() => 20;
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
            /// <exception cref="InvalidOperationException">bind framebuffer failed</exception>
            public void BindFramebuffer(uint framebuffer)
            {
                if (ThrowOnBindFramebuffer)
                {
                    throw new InvalidOperationException("bind framebuffer failed");
                }
            }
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
            /// <exception cref="InvalidOperationException">draw failed</exception>
            public void DrawArrays(GraphicsPrimitiveType mode, int first, int count)
            {
                if (ThrowOnDraw)
                {
                    OnDraw?.Invoke();
                    throw new InvalidOperationException("draw failed");
                }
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
        /// Tests that render batch growth missing texture cleanup and dispose catch branches
        /// </summary>
        [Fact]
        public void Render_BatchGrowthMissingTextureCleanupAndDisposeCatchBranches()
        {
            GraphicsRuntime.Clear();
            SceneGlRenderer.Dispose();
            Assert.Equal(IntPtr.Zero, SceneGlRenderer.OutputTexture);
            ThrowDevice device = new ThrowDevice();
            GraphicsRuntime.SetActive(null, device);
            Assert.True(SceneGlRenderer.Initialize());
            try
            {
                SceneView view = new SceneView
                {
                    Origin = Vector2F.Zero, Size = new Vector2F(100f, 100f),
                    Center = new Vector2F(50f, 50f), Zoom = 1f
                };
                SceneDocument small = new SceneDocument { WorldSize = new Vector2F(100f, 100f), Gravity = 0f };
                small.Objects.Add(new SceneObject
                {
                    Id = 1, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(50f, 50f),
                    Size = new Vector2F(20f, 20f), TexturePath = "missing-texture.png"
                });
                Assert.True(SceneGlRenderer.Render(small, view, 64, 64, null));
                Assert.True(SceneGlRenderer.LastObjects > 0);

                SceneDocument large = new SceneDocument { WorldSize = new Vector2F(100f, 100f), Gravity = 0f };
                for (int i = 0; i < 40; i++)
                {
                    large.Objects.Add(new SceneObject
                    {
                        Id = i + 1, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(20f + i, 50f),
                        Size = new Vector2F(8f, 8f)
                    });
                }

                Assert.True(SceneGlRenderer.Render(large, view, 64, 64, null));
                Assert.NotEqual(IntPtr.Zero, SceneGlRenderer.OutputTexture);
                GraphicsRenderConfiguration.Apply(new GraphicsRenderOptions { FrustumCulling = false });
                Assert.True(SceneGlRenderer.Render(large, view, 64, 64, null));

                device.ThrowOnDraw = true;
                device.ThrowOnBindFramebuffer = true;
                Assert.False(SceneGlRenderer.Render(large, view, 64, 64, null));
                device.ThrowOnDraw = false;
                device.ThrowOnBindFramebuffer = false;
                device.OnDraw = () => GraphicsRuntime.Clear();
                device.ThrowOnDraw = true;
                Assert.False(SceneGlRenderer.Render(large, view, 64, 64, null));
                device.ThrowOnDraw = false;
                device.OnDraw = null;
                GraphicsRuntime.SetActive(null, device);
                Assert.True(SceneGlRenderer.Initialize());

                device.ThrowOnDelete = true;
                SceneGlRenderer.Dispose();
                device.ThrowOnDelete = false;
            }
            finally
            {
                SceneGlRenderer.Dispose();
                TextureLibrary.Clear();
                GraphicsRuntime.Clear();
                GraphicsRenderConfiguration.Reset();
            }
        }
    }
}
