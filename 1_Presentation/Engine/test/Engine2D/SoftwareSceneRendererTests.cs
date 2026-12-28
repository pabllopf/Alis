using System;
using System.IO;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Pixel-level golden tests for the managed software framebuffer and scene reference renderer.</summary>
    public class SoftwareSceneRendererTests
    {
        /// <summary>
        /// Tests that framebuffer clear clip alpha and resize
        /// </summary>
        [Fact]
        public void Framebuffer_ClearClipAlphaAndResize()
        {
            SoftwareFramebuffer buffer = new SoftwareFramebuffer(4, 3);
            buffer.Clear(new Vector4F(0f, 0f, 0f, 1f));
            Assert.Equal(new Rgba32(0, 0, 0, 255), buffer.GetPixel(0, 0));

            buffer.FillRect(-2f, -1f, 4f, 3f, new Vector4F(1f, 0f, 0f, 1f));
            Assert.Equal(new Rgba32(255, 0, 0, 255), buffer.GetPixel(1, 1));
            Assert.Equal(new Rgba32(0, 0, 0, 255), buffer.GetPixel(3, 2));

            buffer.FillRect(0f, 0f, 4f, 3f, new Vector4F(0f, 0f, 1f, 0.5f));
            Rgba32 blended = buffer.GetPixel(0, 0);
            Assert.InRange(blended.R, 126, 129);
            Assert.InRange(blended.B, 126, 129);
            Assert.Equal(255, blended.A);

            buffer.Resize(2, 2);
            Assert.Equal(2, buffer.Width);
            Assert.Equal(new Rgba32(0, 0, 0, 0), buffer.GetPixel(1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => buffer.Resize(0, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoftwareFramebuffer(SoftwareFramebuffer.MaxDimension + 1, 1));
        }

        /// <summary>
        /// Tests that texture sprite flip tint rotation and alpha blend
        /// </summary>
        [Fact]
        public void TextureSprite_FlipTintRotationAndAlphaBlend()
        {
            SoftwareTexture texture = SoftwareTexture.Solid(2, 2, new Vector4F(1f, 1f, 1f, 1f));
            SoftwareFramebuffer buffer = new SoftwareFramebuffer(4, 4);
            buffer.Clear(new Vector4F(0f, 0f, 0f, 1f));
            buffer.DrawSprite(texture, new Vector2F(2f, 2f), new Vector2F(2f, 2f), 0f,
                new Vector4F(1f, 0f, 0f, 1f));
            Assert.Equal(new Rgba32(255, 0, 0, 255), buffer.GetPixel(1, 1));
            Assert.Equal(new Rgba32(255, 0, 0, 255), buffer.GetPixel(2, 2));
            Assert.Equal(new Rgba32(0, 0, 0, 255), buffer.GetPixel(0, 0));

            // 90-degree rotation of a 4x2 sprite must occupy 2x4 pixels around the center.
            SoftwareTexture solid = SoftwareTexture.Solid(4, 2, new Vector4F(0f, 1f, 0f, 1f));
            SoftwareFramebuffer rotated = new SoftwareFramebuffer(8, 8);
            rotated.Clear(new Vector4F(0f, 0f, 0f, 1f));
            rotated.DrawSprite(solid, new Vector2F(4f, 4f), new Vector2F(4f, 2f), 90f,
                new Vector4F(1f, 1f, 1f, 0.5f), flipX: true, flipY: true);
            Rgba32 center = rotated.GetPixel(4, 4);
            Assert.InRange(center.G, 126, 129);
            Assert.Equal(255, center.A);
            Assert.Equal(new Rgba32(0, 0, 0, 255), rotated.GetPixel(2, 4));
            Assert.NotEqual(new Rgba32(0, 0, 0, 255), rotated.GetPixel(4, 2));
        }

        /// <summary>
        /// Tests that software scene renderer sorts layers order alpha culling and camera
        /// </summary>
        [Fact]
        public void SoftwareSceneRenderer_SortsLayersOrderAlphaCullingAndCamera()
        {
            SceneDocument scene = new SceneDocument
            {
                Name = "Software Golden",
                WorldSize = new Vector2F(100f, 100f),
                BackgroundColor = new Vector4F(0.1f, 0.1f, 0.1f, 1f)
            };
            scene.Objects.Add(new SceneObject
            {
                Id = 1, Name = "Red", Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(20f, 20f), Size = new Vector2F(20f, 20f),
                Color = new Vector4F(1f, 0f, 0f, 1f), Layer = 0, Order = 0
            });
            scene.Objects.Add(new SceneObject
            {
                Id = 2, Name = "Blue", Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(20f, 20f), Size = new Vector2F(10f, 10f),
                Color = new Vector4F(0f, 0f, 1f, 0.5f), Layer = 1, Order = 0
            });
            scene.Objects.Add(new SceneObject
            {
                Id = 3, Name = "Hidden", Shape = SceneShapeKind.Rectangle, Visible = false,
                Position = new Vector2F(20f, 20f), Size = new Vector2F(20f, 20f)
            });
            scene.Objects.Add(new SceneObject
            {
                Id = 4, Name = "Offscreen", Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(400f, 400f), Size = new Vector2F(10f, 10f)
            });

            SceneView view = new SceneView
            {
                Origin = new Vector2F(0f, 0f), Size = new Vector2F(100f, 100f),
                Center = new Vector2F(20f, 20f), Zoom = 2f
            };
            SoftwareFramebuffer buffer = SoftwareSceneRenderer.Render(scene, view, 100, 100);
            // World (20,20) maps to screen (50,50). Blue layer 1 blends over red.
            Vector2F screenCenter = view.WorldToScreen(new Vector2F(20f, 20f));
            Rgba32 blended = buffer.GetPixel((int)screenCenter.X, (int)screenCenter.Y);
            Assert.InRange(blended.R, 126, 129);
            Assert.InRange(blended.B, 126, 129);
            Assert.Equal(new Rgba32(255, 0, 0, 255), buffer.GetPixel(34, 34));
            Assert.Equal(new Rgba32(26, 26, 26, 255), buffer.GetPixel(25, 25)); // world background
            Assert.Equal(new Rgba32(14, 15, 18, 255), buffer.GetPixel(5, 5)); // outside world canvas
            Assert.Equal(2, SoftwareSceneRenderer.LastObjectsDrawn);
            Assert.Equal(2, SoftwareSceneRenderer.LastCulledObjects);
            Assert.Equal(0, SoftwareSceneRenderer.LastSpritesDrawn);

            SoftwareFramebuffer reused = new SoftwareFramebuffer(50, 50);
            Assert.Same(reused, SoftwareSceneRenderer.RenderInto(reused, scene, view));
            Assert.Equal(2, SoftwareSceneRenderer.LastObjectsDrawn);
            Assert.Equal(2, SoftwareSceneRenderer.LastCulledObjects);
        }

        /// <summary>
        /// Tests that software scene renderer draws textured sprite from project file and falls back without it
        /// </summary>
        [Fact]
        public void SoftwareSceneRenderer_DrawsTexturedSpriteFromProjectFileAndFallsBackWithoutIt()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis_soft_render_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "Assets"));
            try
            {
                // 2x2 solid red BMP created in code through the same binary format decoder used by TextureImageLoader.
                string bmp = Path.Combine(root, "Assets", "dot.bmp");
                WriteBmp(bmp, 2, 2, 255, 0, 0);
                SceneDocument scene = new SceneDocument
                {
                    WorldSize = new Vector2F(40f, 40f),
                    BackgroundColor = new Vector4F(0f, 0f, 0f, 1f)
                };
                scene.Objects.Add(new SceneObject
                {
                    Id = 1, Name = "Dot", Shape = SceneShapeKind.Rectangle,
                    Position = new Vector2F(20f, 20f), Size = new Vector2F(20f, 20f),
                    TexturePath = "dot.bmp", Color = new Vector4F(1f, 1f, 1f, 1f)
                });
                SceneView view = new SceneView
                {
                    Origin = new Vector2F(0f, 0f), Size = new Vector2F(80f, 80f),
                    Center = new Vector2F(20f, 20f), Zoom = 2f
                };
                SoftwareFramebuffer buffer = SoftwareSceneRenderer.Render(scene, view, 80, 80, root);
                Assert.Equal(1, SoftwareSceneRenderer.LastSpritesDrawn);
                Vector2F center = view.WorldToScreen(new Vector2F(20f, 20f));
                Rgba32 pixel = buffer.GetPixel((int)center.X, (int)center.Y);
                Assert.Equal(new Rgba32(255, 0, 0, 255), pixel);

                // Missing texture falls back to the flat tinted shape rather than failing rendering.
                scene.Objects[0].TexturePath = "missing.png";
                SoftwareFramebuffer fallback = SoftwareSceneRenderer.Render(scene, view, 80, 80, root);
                Assert.Equal(0, SoftwareSceneRenderer.LastSpritesDrawn);
                Rgba32 flat = fallback.GetPixel((int)center.X, (int)center.Y);
                Assert.True(flat.R > 0);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        /// Writes the bmp using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        private static void WriteBmp(string path, int width, int height, byte r, byte g, byte b)
        {
            int rowSize = (width * 3 + 3) & ~3;
            int pixelBytes = rowSize * height;
            using MemoryStream stream = new MemoryStream();
            using BinaryWriter writer = new BinaryWriter(stream);
            writer.Write((byte)'B');
            writer.Write((byte)'M');
            writer.Write(54 + pixelBytes);
            writer.Write(0);
            writer.Write(54);
            writer.Write(40);
            writer.Write(width);
            writer.Write(height);
            writer.Write((short)1);
            writer.Write((short)24);
            writer.Write(0);
            writer.Write(pixelBytes);
            writer.Write(2835);
            writer.Write(2835);
            writer.Write(0);
            writer.Write(0);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    writer.Write(b);
                    writer.Write(g);
                    writer.Write(r);
                }

                for (int pad = width * 3; pad < rowSize; pad++)
                {
                    writer.Write((byte)0);
                }
            }

            File.WriteAllBytes(path, stream.ToArray());
        }
    }
}
