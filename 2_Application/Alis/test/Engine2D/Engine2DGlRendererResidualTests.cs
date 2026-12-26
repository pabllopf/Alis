using System;
using System.IO;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Engine2D;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Backends;
using Xunit;

namespace Alis.Test.Engine2D
{
    /// <summary>Residual coverage for GL batch growth, texture fallback, cleanup failure and dispose catch.</summary>
    public class Engine2DGlRendererResidualTests
    {
        private sealed class ThrowDevice : IGraphicsDevice
        {
            public bool ThrowOnDraw;
            public Action OnDraw;
            public bool ThrowOnBindFramebuffer;
            public bool ThrowOnDelete;
            public string ApiName => "Throw";
            public string RendererName => "Throw";
            public uint CreateShader(GraphicsShaderStage stage, string source, out bool success, out string infoLog)
            { success = true; infoLog = string.Empty; return 1; }
            public void DeleteShader(uint shader) { }
            public uint CreateProgram() => 1;
            public void AttachShader(uint program, uint shader) { }
            public bool LinkProgram(uint program, out string infoLog) { infoLog = string.Empty; return true; }
            public void DeleteProgram(uint program) { if (ThrowOnDelete) throw new InvalidOperationException("delete"); }
            public int GetUniformLocation(uint program, string name) => name.Length;
            public void SetUniform1(uint program, int location, int value) { }
            public void SetUniform1(uint program, int location, float value) { }
            public void SetUniform2(uint program, int location, float x, float y) { }
            public void SetUniformMatrix4(int location, ReadOnlySpan<float> matrix) { }
            public uint GenVertexArray() => 10;
            public void BindVertexArray(uint vertexArray) { }
            public void DeleteVertexArray(uint vertexArray) { }
            public uint GenBuffer() => 11;
            public void BindBuffer(GraphicsBufferTarget target, uint buffer) { }
            public void UploadBuffer(GraphicsBufferTarget target, ReadOnlySpan<byte> data, GraphicsBufferUsage usage) { }
            public void UploadBuffer(GraphicsBufferTarget target, IntPtr data, int byteLength, GraphicsBufferUsage usage) { }
            public void DeleteBuffer(uint buffer) { }
            public void DefineVertexAttribute(int index, int components, GraphicsAttributeType type, bool normalized, int stride, int offset) { }
            public void EnableVertexAttribute(int index) { }
            public uint GenTexture() => 20;
            public void DeleteTexture(uint texture) { }
            public void ActiveTexture(int unit) { }
            public void BindTexture(uint texture) { }
            public void UploadTexture2D(int width, int height, IntPtr rgbaPixels, GraphicsTextureFilter filter, GraphicsTextureWrap wrap) { }
            public uint GenFramebuffer() => 30;
            public void BindFramebuffer(uint framebuffer)
            {
                if (ThrowOnBindFramebuffer)
                {
                    throw new InvalidOperationException("bind framebuffer failed");
                }
            }
            public void AttachColorTexture(uint texture) { }
            public void SetViewport(int x, int y, int width, int height) { }
            public void SetScissor(int x, int y, int width, int height) { }
            public void SetCapability(GraphicsCapability capability, bool enabled) { }
            public void SetBlendEquation(GraphicsBlendEquation equation) { }
            public void SetBlendFunction(GraphicsBlendFactor source, GraphicsBlendFactor destination) { }
            public void SetClearColor(float red, float green, float blue, float alpha) { }
            public void Clear(GraphicsClearMask mask) { }
            public void UseProgram(uint program) { }
            public void DrawArrays(GraphicsPrimitiveType mode, int first, int count)
            {
                if (ThrowOnDraw)
                {
                    OnDraw?.Invoke();
                    throw new InvalidOperationException("draw failed");
                }
            }
            public void DrawElements(GraphicsPrimitiveType mode, int count, GraphicsIndexType type, int offsetBytes) { }
            public int GetError() => 0;
        }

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
