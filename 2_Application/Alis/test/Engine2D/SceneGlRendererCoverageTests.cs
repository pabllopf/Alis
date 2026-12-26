using System;
using System.IO;
using Alis.Core.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Backends;
using Xunit;

namespace Alis.Test.Engine2D
{
    /// <summary>Headless tests for SceneGlRenderer initialization, batching and error paths using a fake device.</summary>
    public class SceneGlRendererCoverageTests
    {
        private sealed class FakeDevice : IGraphicsDevice
        {
            public bool FailVertex;
            public bool FailFragment;
            public bool FailLink;
            public bool ThrowOnGenTexture;
            public bool ThrowOnDraw;
            public int DrawCalls;

            public string ApiName => "Fake";
            public string RendererName => "FakeRenderer";

            public uint CreateShader(GraphicsShaderStage stage, string source, out bool success, out string infoLog)
            {
                success = stage == GraphicsShaderStage.Vertex ? !FailVertex : !FailFragment;
                infoLog = success ? string.Empty : "shader error";
                return (uint) (stage == GraphicsShaderStage.Vertex ? 1 : 2);
            }

            public void DeleteShader(uint shader) { }
            public uint CreateProgram() => 3;
            public void AttachShader(uint program, uint shader) { }

            public bool LinkProgram(uint program, out string infoLog)
            {
                infoLog = FailLink ? "link error" : string.Empty;
                return !FailLink;
            }

            public void DeleteProgram(uint program) { }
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

            public uint GenTexture()
            {
                if (ThrowOnGenTexture)
                {
                    throw new InvalidOperationException("gen texture failure");
                }

                return 20;
            }

            public void DeleteTexture(uint texture) { }
            public void ActiveTexture(int unit) { }
            public void BindTexture(uint texture) { }
            public void UploadTexture2D(int width, int height, IntPtr rgbaPixels, GraphicsTextureFilter filter, GraphicsTextureWrap wrap) { }
            public uint GenFramebuffer() => 30;
            public void BindFramebuffer(uint framebuffer) { }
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
                    throw new InvalidOperationException("draw failure");
                }

                DrawCalls++;
            }

            public void DrawElements(GraphicsPrimitiveType mode, int count, GraphicsIndexType type, int offsetBytes) { }
            public int GetError() => 0;
        }

        private static string FindRepoRoot()
        {
            string dir = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(dir) && !File.Exists(Path.Combine(dir, "alis.slnx")))
            {
                dir = Directory.GetParent(dir)?.FullName;
            }

            return dir;
        }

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
