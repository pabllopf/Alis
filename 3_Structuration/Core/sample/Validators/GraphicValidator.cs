using System;
using System.Collections.Generic;
using System.IO;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.Ui;
using Alis.Core.Sample.Models;
using Alis.Core.Sample.Validation;

namespace Alis.Core.Sample.Validators
{
    /// <summary>
    ///     Validates image decoding, software rendering, particles, UI batching, fonts, menus,
    ///     render options and graphics backend selection.
    /// </summary>
    internal static class GraphicValidator
    {
        // 2x2 RGBA PNG (red/green top row, blue/white bottom row).
        /// <summary>
        /// The sample png base 64
        /// </summary>
        private const string SamplePngBase64 =
            "iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAEklEQVR4nGP4z8DwHwyBNBgAAEnICff5q7YNAAAAAElFTkSuQmCC";

        // 2x2 baseline JPEG generated from the same color grid.
        /// <summary>
        /// The sample jpeg base 64
        /// </summary>
        private const string SampleJpegBase64 =
            "/9j/4AAQSkZJRgABAQAASABIAAD/4QCARXhpZgAATU0AKgAAAAgABAEaAAUAAAABAAAAPgEbAAUAAAABAAAARgEoAAMAAAABAAIAAIdpAAQAAAABAAAATgAAAAAAAABIAAAAAQAAAEgAAAABAAOgAQADAAAAAQABAACgAgAEAAAAAQAAAAKgAwAEAAAAAQAAAAIAAAAA/+0AOFBob3Rvc2hvcCAzLjAAOEJJTQQEAAAAAAAAOEJJTQQlAAAAAAAQ1B2M2Y8AsgTpgAmY7PhCfv/AABEIAAIAAgMBIgACEQEDEQH/xAAfAAABBQEBAQEBAQAAAAAAAAAAAQIDBAUGBwgJCgv/xAC1EAACAQMDAgQDBQUEBAAAAX0BAgMABBEFEiExQQYTUWEHInEUMoGRoQgjQrHBFVLR8CQzYnKCCQoWFxgZGiUmJygpKjQ1Njc4OTpDREVGR0hJSlNUVVZXWFlaY2RlZmdoaWpzdHV2d3h5eoOEhYaHiImKkpOUlZaXmJmaoqOkpaanqKmqsrO0tba3uLm6wsPExcbHyMnK0tPU1dbX2Nna4eLj5OXm5+jp6vHy8/T19vf4+fr/xAAfAQADAQEBAQEBAQEBAAAAAAAAAQIDBAUGBwgJCgv/xAC1EQACAQIEBAMEBwUEBAABAncAAQIDEQQFITEGEkFRB2FxEyIygQgUQpGhscEJIzNS8BVictEKFiQ04SXxFxgZGiYnKCkqNTY3ODk6Q0RFRkdISUpTVFVWV1hZWmNkZWZnaGlqc3R1dnd4eXqCg4SFhoeIiYqSk5SVlpeYmZqio6Slpqeoqaqys7S1tre4ubrCw8TFxsfIycrS09TV1tfY2dri4+Tl5ufo6ery8/T19vf4+fr/2wBDAAICAgICAgMCAgMFAwMDBQYFBQUFBggGBgYGBggKCAgICAgICgoKCgoKCgoMDAwMDAwODg4ODg8PDw8PDw8PDw//2wBDAQICAgQEBAcEBAcQCwkLEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBD/3QAEAAH/2gAMAwEAAhEDEQA/AP1g/Zv8B+B9S/Z4+F2o6j4d066u7rwtoks00tpC8kkj2MLM7sykszEkkk5J5Ne0f8K2+Hf/AEK2lf8AgDB/8RXBfsxf8m2fCb/sUtB/9IIa9xoA/9k=";

        /// <summary>Creates the Graphic validation module.</summary>
        internal static ValidationModule Create()
        {
            return new ValidationModule(
                "graphic",
                "Alis.Core.Graphic",
                "Images, software framebuffer, particles, UI batch/font/menu/viewport, render options and backends",
                new ValidationCheck(
                    "graphic.images",
                    "BMP, PNG and JPEG decoding plus embedded asset loading produce valid RGBA images.",
                    ValidateImages),
                new ValidationCheck(
                    "graphic.software-framebuffer",
                    "SoftwareFramebuffer clears, blends, clips, fills primitives, draws sprites and color grades.",
                    ValidateSoftwareFramebuffer),
                new ValidationCheck(
                    "graphic.particles-effects",
                    "ParticleSystem integrates deterministically and WorldEffectsBatch/Renderer build vertices.",
                    ValidateParticlesAndEffects),
                new ValidationCheck(
                    "graphic.ui-batch-menu",
                    "UiBatch, UiRenderer geometry, UiViewport, BitmapFont and UiMenu compose correctly.",
                    ValidateUiBatch),
                new ValidationCheck(
                    "graphic.render-options-backends",
                    "GraphicsRenderOptions normalize/preset/clone, configuration broadcasts and backend registry resolve.",
                    ValidateRenderOptionsAndBackends));
        }

        /// <summary>
        /// Validates the images
        /// </summary>
        private static void ValidateImages()
        {
            Image rgba = Image.FromRgba(2, 2, new byte[]
            {
                255, 0, 0, 255, 0, 255, 0, 255,
                0, 0, 255, 255, 255, 255, 255, 255
            });
            AssertEx.Equal(2, rgba.Width, "FromRgba width mismatch.");
            AssertEx.Equal(2, rgba.Height, "FromRgba height mismatch.");
            AssertEx.Equal(16, rgba.DataSpan.Length, "FromRgba data length mismatch.");

            Image tile = Image.LoadImageFromResources("tile000.bmp");
            AssertEx.Equal(16, tile.Width, "Embedded tile width mismatch.");
            AssertEx.Equal(32, tile.Height, "Embedded tile height mismatch.");
            AssertEx.Equal(tile.Width * tile.Height * 4, tile.Data.Length, "Decoded tile data length mismatch.");
            AssertEx.True(Image.LoadImageFromResources("logo.bmp").Width == 512, "Embedded logo width mismatch.");

            Image png = TextureImageLoader.LoadBytes(Convert.FromBase64String(SamplePngBase64));
            AssertEx.Equal(2, png.Width, "PNG width mismatch.");
            AssertEx.Equal(2, png.Height, "PNG height mismatch.");
            AssertEx.Equal((byte) 255, png.Data[0], "PNG top-left red channel mismatch.");
            AssertEx.Equal((byte) 0, png.Data[1], "PNG top-left green channel mismatch.");
            AssertEx.Equal((byte) 255, png.Data[5], "PNG top-right green channel mismatch.");
            AssertEx.Equal((byte) 255, png.Data[10], "PNG bottom-left blue channel mismatch.");

            Image jpeg = TextureImageLoader.LoadBytes(Convert.FromBase64String(SampleJpegBase64));
            AssertEx.Equal(2, jpeg.Width, "JPEG width mismatch.");
            AssertEx.Equal(2, jpeg.Height, "JPEG height mismatch.");
            AssertEx.Equal(jpeg.Width * jpeg.Height * 4, jpeg.Data.Length, "JPEG data length mismatch.");

            Image embedded = TextureImageLoader.LoadEmbedded("tile000.bmp");
            AssertEx.Equal(tile.Width, embedded.Width, "LoadEmbedded width mismatch.");
            AssertEx.Equal(tile.Height, embedded.Height, "LoadEmbedded height mismatch.");

            string extractedPath = Alis.Core.Aspect.Memory.AssetRegistry.GetResourcePathByName("tile000.bmp");
            Image fromFile = TextureImageLoader.LoadFile(extractedPath);
            AssertEx.Equal(tile.Width, fromFile.Width, "LoadFile width mismatch.");
            AssertEx.Equal(tile.Height, fromFile.Height, "LoadFile height mismatch.");

            AssertEx.Throws<InvalidDataException>(() => TextureImageLoader.LoadBytes(new byte[] { 1 }), "Short image bytes must throw.");
            AssertEx.Throws<InvalidDataException>(() => Image.LoadFromStream(new MemoryStream(new byte[] { 1, 2, 3, 4 })), "Invalid BMP header must throw.");
            AssertEx.Throws<InvalidDataException>(() => TextureImageLoader.LoadEmbedded("FontSample.otf"), "Unsupported image payload must throw.");
        }

        /// <summary>
        /// Validates the software framebuffer
        /// </summary>
        private static void ValidateSoftwareFramebuffer()
        {
            SoftwareFramebuffer target = new SoftwareFramebuffer(4, 4);
            target.Clear(new Vector4F(0f, 0f, 0f, 1f));
            AssertEx.Equal((byte) 255, target.GetPixel(3, 3).A, "Clear must fill alpha.");
            AssertEx.Equal((byte) 0, target.SamplePixel(-1, 0).A, "SamplePixel outside bounds must return transparent.");
            float beforeBlend = target.GetPixel(1, 1).R;
            target.BlendPixel(1, 1, new Rgba32(255, 0, 0, 128));
            AssertEx.True(target.GetPixel(1, 1).R > beforeBlend, "BlendPixel must blend source alpha.");
            target.BlendPixel(99, 99, new Rgba32(255, 255, 255, 255));
            target.BlendPixel(0, 0, new Rgba32(255, 0, 0, 0));

            target.FillRect(0, 0, 4, 2, new Vector4F(0f, 1f, 0f, 1f));
            AssertEx.Equal((byte) 255, target.GetPixel(3, 1).G, "FillRect mismatch.");
            target.FillRect(-1f, -1f, 3f, 3f, new Vector4F(1f, 0f, 0f, 1f));
            AssertEx.Equal((byte) 255, target.GetPixel(0, 0).R, "FillRect clipping mismatch.");
            target.FillRect(0f, 0f, 0f, 1f, new Vector4F(1f, 1f, 1f, 1f));

            target.FillCircle(2f, 2f, 1.5f, new Vector4F(0f, 0f, 1f, 1f));
            AssertEx.Equal((byte) 255, target.GetPixel(2, 2).B, "FillCircle mismatch.");
            target.FillRotatedRect(new Vector2F(2f, 2f), new Vector2F(3f, 1f), 45f, new Vector4F(1f, 1f, 0f, 1f));
            target.DrawLine(new Vector2F(0f, 0f), new Vector2F(3f, 3f), 1f, new Vector4F(1f, 0f, 1f, 1f));
            AssertEx.True(target.DrawCalls >= 5, "DrawCalls must count primitives.");
            AssertEx.True(target.PixelsWritten > 0, "PixelsWritten must count written pixels.");

            SoftwareTexture texture = SoftwareTexture.Solid(2, 2, new Vector4F(1f, 0.5f, 0.25f, 1f));
            AssertEx.Equal((byte) 255, texture.GetPixel(1, 1).R, "Solid texture mismatch.");
            SoftwareTexture fromImage = SoftwareTexture.FromImage(Image.FromRgba(1, 1, new byte[] { 10, 20, 30, 255 }));
            AssertEx.Equal((byte) 10, fromImage.GetPixel(0, 0).R, "FromImage mismatch.");
            target.DrawSprite(texture, new Vector2F(2f, 2f), new Vector2F(2f, 2f), 0f,
                new Vector4F(1f, 1f, 1f, 1f), true, false, GraphicsTextureFilter.Linear);
            AssertEx.Throws<ArgumentNullException>(
                () => target.DrawSprite(null, Vector2F.Zero, Vector2F.One, 0f, new Vector4F(1f, 1f, 1f, 1f)),
                "DrawSprite null texture must throw.");

            SoftwareFramebuffer graded = new SoftwareFramebuffer(4, 4);
            graded.Clear(new Vector4F(0.25f, 0.5f, 0.75f, 1f));
            Rgba32 beforeGrade = graded.GetPixel(1, 1);
            graded.ApplyColorGrading(1f, 1f, 1f, 1f, 0f);
            AssertEx.True(graded.GetPixel(1, 1) == beforeGrade, "Identity grading must not alter pixels.");
            graded.ApplyColorGrading(0.5f, 1f, 0f, 1f, 0.25f);
            AssertEx.True(graded.GetPixel(1, 1).G < beforeGrade.G, "Color grading must darken pixels.");
            graded.Resize(8, 6);
            AssertEx.Equal(8, graded.Width, "Resize width mismatch.");
            AssertEx.Equal(6, graded.Height, "Resize height mismatch.");
            AssertEx.Equal(192, graded.Pixels.Length, "Resize buffer length mismatch.");
            AssertEx.Throws<ArgumentOutOfRangeException>(() => new SoftwareFramebuffer(0, 10), "Zero width must throw.");
            AssertEx.Throws<ArgumentOutOfRangeException>(() => new SoftwareFramebuffer(SoftwareFramebuffer.MaxDimension + 1, 10), "Oversized framebuffer must throw.");

            Rgba32 roundtrip = Rgba32.FromVector(new Vector4F(1f, 0f, 0.5f, 1f));
            AssertEx.Equal((byte) 128, roundtrip.B, "Rgba32 vector conversion mismatch.");
            AssertEx.Near(0.5f, roundtrip.ToVector().Z, 0.01f, "Rgba32 ToVector mismatch.");
            AssertEx.True(roundtrip == new Rgba32(255, 0, 128, 255), "Rgba32 equality mismatch.");
        }

        /// <summary>
        /// Validates the particles and effects
        /// </summary>
        private static void ValidateParticlesAndEffects()
        {
            ParticleSystem first = new ParticleSystem(3, 1234u);
            ParticleSystem second = new ParticleSystem(3, 1234u);
            ParticleEmitter emitter = new ParticleEmitter
            {
                Count = 2,
                Position = new Vector2F(10f, 20f),
                DirectionDegrees = 0f,
                SpreadDegrees = 0f,
                SpeedMin = 2f,
                SpeedMax = 2f,
                Acceleration = new Vector2F(0f, 4f),
                Drag = 0f,
                SizeStartMin = 1f,
                SizeStartMax = 1f,
                SizeEndMin = 2f,
                SizeEndMax = 2f,
                LifeMin = 2f,
                LifeMax = 2f,
                RotationMin = 45f,
                RotationMax = 45f,
                AngularVelocityMin = 90f,
                AngularVelocityMax = 90f,
                StartColor = new Color(100, 150, 200, 255),
                EndColor = new Color(200, 50, 100, 0)
            };

            AssertEx.True(first.Emit(emitter), "ParticleSystem.Emit must succeed.");
            AssertEx.True(first.Emit(emitter), "ParticleSystem overflow emit must succeed partially.");
            AssertEx.True(second.Emit(emitter), "Second particle system first emit must succeed.");
            AssertEx.True(second.Emit(emitter), "Second particle system overflow emit must succeed partially.");
            AssertEx.Equal(3, first.Count, "Capacity must cap emitted particles.");
            AssertEx.Equal(1, first.DroppedCount, "Dropped particle count mismatch.");
            AssertEx.Equal(3, first.EmittedCount, "Emitted particle count mismatch.");
            AssertEx.Equal(3, second.Count, "Second particle system capacity mismatch.");
            for (int i = 0; i < first.Count; i++)
            {
                AssertEx.Near(first.Particles[i].Position.X, second.Particles[i].Position.X, 0.001f, "Particle determinism X mismatch.");
                AssertEx.Near(first.Particles[i].Seed, second.Particles[i].Seed, 0.001f, "Particle determinism seed mismatch.");
            }

            first.Update(1f);
            Particle particle = first.Particles[0];
            AssertEx.Near(12f, particle.Position.X, 0.01f, "Particle velocity integration mismatch.");
            AssertEx.Near(24f, particle.Position.Y, 0.01f, "Particle acceleration integration mismatch.");
            AssertEx.Near(135f, particle.Rotation, 0.1f, "Particle angular velocity mismatch.");
            AssertEx.Near(1.5f, particle.CurrentSize, 0.01f, "Particle size interpolation mismatch.");
            AssertEx.Equal((byte) 150, particle.CurrentColor.R, "Particle color interpolation mismatch.");
            first.Update(2f);
            AssertEx.Equal(0, first.Count, "Expired particles must be removed.");
            first.Clear();
            AssertEx.Equal(0, first.EmittedCount, "Clear must reset emitted count.");
            AssertEx.Throws<ArgumentNullException>(() => first.Emit(null), "Null emitter must throw.");
            AssertEx.Throws<ArgumentOutOfRangeException>(() => new ParticleSystem(0), "Zero capacity must throw.");
            AssertEx.False(first.Emit(new ParticleEmitter { Count = 0 }), "Zero-count emit must return false.");

            ParticleSystem system = new ParticleSystem(8, 99u);
            system.Emit(emitter);
            WorldEffectsBatch batch = new WorldEffectsBatch();
            batch.Shadow(new Vector2F(3f, 4f), 2f, 1f, 15f, 0.5f, 0.8f, new Color(10, 20, 30, 255), 7);
            batch.Shadow(Vector2F.Zero, 0f, 1f);
            AssertEx.Equal(1, batch.Shadows.Count, "Invalid shadows must be filtered.");
            AssertEx.Equal(7, batch.Shadows[0].Depth, "Shadow depth mismatch.");
            AssertEx.Equal(2, batch.AddParticles(system), "AddParticles must snapshot live particles.");
            AssertEx.Equal(3, batch.Count, "Effects batch total count mismatch.");
            Vector2F camera = new Vector2F(10f, 20f);
            Vector2F resolution = new Vector2F(640f, 360f);
            float[] shadowVertices = WorldEffectsRenderer.BuildShadowVertexData(batch.Shadows, camera, resolution, 32f);
            float[] particleVertices = WorldEffectsRenderer.BuildParticleVertexData(batch.Particles, camera, resolution, 32f);
            AssertEx.True(shadowVertices.Length == 6 * 9, "Shadow vertex stride/count mismatch.");
            AssertEx.True(particleVertices.Length == 2 * 6 * 10, "Particle vertex stride/count mismatch.");
            AssertEx.Equal(0, WorldEffectsRenderer.BuildShadowVertexData(batch.Shadows, camera, Vector2F.Zero, 32f).Length,
                "Invalid camera must produce empty shadow vertices.");
            AssertEx.Equal(0, WorldEffectsRenderer.BuildParticleVertexData(batch.Particles, camera, resolution, 0f).Length,
                "Invalid pixels-per-meter must produce empty particle vertices.");
            batch.Clear();
            AssertEx.Equal(0, batch.Count, "Effects batch Clear must remove commands.");
        }

        /// <summary>
        /// Validates the ui batch
        /// </summary>
        private static void ValidateUiBatch()
        {
            BitmapFont font = BitmapFont.Default;
            AssertEx.True(font.TryGetGlyph('A', out BitmapFont.AtlasRect rectA), "Default font must contain ASCII glyphs.");
            AssertEx.True(rectA.U1 > rectA.U0 && rectA.V1 > rectA.V0, "Glyph atlas rectangle must be non-empty.");
            AssertEx.True(font.TryGetGlyph('ñ', out _), "Default font must contain extended glyphs.");
            AssertEx.True(font.TryGetGlyph('\u2603', out var fallback) && fallback.U1 > fallback.U0,
                "Unsupported glyphs must fall back to '?'.");
            AssertEx.Near(BitmapFont.Advance * 5f, BitmapFont.MeasureWidth("Hello"), 0.001f, "MeasureWidth mismatch.");
            AssertEx.Near(BitmapFont.Advance * 5f, BitmapFont.MeasureWidth("Hello\nWorld"), 0.001f, "Multiline MeasureWidth mismatch.");
            AssertEx.True(BitmapFont.MeasureHeight("Hello\nWorld", 2f) > BitmapFont.LineHeight, "MeasureHeight must grow with lines/scale.");
            AssertEx.Equal(0f, BitmapFont.MeasureWidth(null), "Null MeasureWidth must return 0.");
            AssertEx.Equal(0f, BitmapFont.MeasureHeight(string.Empty), "Empty MeasureHeight must return 0.");
            AssertEx.True(font.AtlasImage.Width > 0 && font.AtlasImage.Height > 0, "Font atlas image must be initialized.");

            UiBatch batch = new UiBatch();
            Image tile = Image.LoadImageFromResources("tile000.bmp");
            batch.Rect(10f, 20f, 30f, 40f, Color.White);
            batch.Panel(0f, 0f, 100f, 50f, Color.Black, Color.White);
            batch.Outline(0f, 0f, 100f, 50f, 2f, Color.Red);
            batch.Line(0f, 0f, 100f, 50f, 1f, Color.Green);
            batch.Text("Alis", 10f, 10f, Color.White, 1f, UiTextAlign.Center, true);
            batch.BackgroundImage(tile, 0f, 0f, 16f, 32f);
            batch.Image(tile, 20f, 20f, 16f, 32f, Color.White, 15f);
            batch.ImageRegion(tile, 0f, 0f, 8f, 16f, 0f, 0f, 8f, 16f, Color.White);
            AssertEx.Equal(10, batch.Rects.Count, "UiBatch rect count mismatch.");
            AssertEx.Equal(1, batch.Lines.Count, "UiBatch line count mismatch.");
            AssertEx.Equal(1, batch.Texts.Count, "UiBatch text count mismatch.");
            AssertEx.Equal(3, batch.Images.Count, "UiBatch image count mismatch.");
            AssertEx.True(batch.Count == 15, "UiBatch total count mismatch.");

            UiRenderer.BuildVertexData(batch, out float[] solidVertices, out float[] textVertices);
            UiRenderer.BuildImageVertexData(batch, out float[] imageVertices);
            AssertEx.True(solidVertices.Length > 0, "Solid vertex data must not be empty.");
            AssertEx.True(textVertices.Length > 0, "Text vertex data must not be empty.");
            AssertEx.True(imageVertices.Length > 0, "Image vertex data must not be empty.");

            UiBatch transformBatch = new UiBatch();
            transformBatch.Rect(10f, 20f, 30f, 40f, Color.White);
            transformBatch.Scale(2f);
            UiRect scaled = transformBatch.Rects[0];
            AssertEx.Near(20f, scaled.X, 0.01f, "UiBatch scale X mismatch.");
            AssertEx.Near(40f, scaled.Y, 0.01f, "UiBatch scale Y mismatch.");
            AssertEx.Near(60f, scaled.Width, 0.01f, "UiBatch scale width mismatch.");
            transformBatch.Transform(0.5f, 5f, 7f);
            UiRect transformed = transformBatch.Rects[0];
            AssertEx.Near(15f, transformed.X, 0.01f, "UiBatch transform X mismatch.");
            AssertEx.Near(27f, transformed.Y, 0.01f, "UiBatch transform Y mismatch.");
            AssertEx.Near(30f, transformed.Width, 0.01f, "UiBatch transform width mismatch.");
            batch.Clear();
            AssertEx.Equal(0, batch.Count, "UiBatch.Clear must empty commands.");

            UiViewport viewport = UiViewport.Fit(1280, 720);
            AssertEx.Near(1f, viewport.Scale, 0.001f, "Viewport fit scale mismatch.");
            AssertEx.False(viewport.Letterboxed, "Exact fit viewport must not letterbox.");
            UiViewport letterbox = UiViewport.Fit(1000, 1000);
            AssertEx.Near(0.78125f, letterbox.Scale, 0.001f, "Letterbox scale mismatch.");
            AssertEx.True(letterbox.Letterboxed, "Square viewport must letterbox a 16:9 canvas.");
            Vector2F logical = letterbox.ToLogical(letterbox.ToViewport(320f, 180f).X, letterbox.ToViewport(320f, 180f).Y);
            AssertEx.Near(320f, logical.X, 0.01f, "Viewport roundtrip X mismatch.");
            AssertEx.Near(180f, logical.Y, 0.01f, "Viewport roundtrip Y mismatch.");
            UiBatch viewportBatch = new UiBatch();
            viewportBatch.Rect(0f, 0f, 10f, 10f, Color.White);
            viewport.Apply(viewportBatch);
            AssertEx.Near(10f, viewportBatch.Rects[0].Width, 0.01f, "Viewport Apply scale mismatch.");

            UiMenu menu = new UiMenu(new[] { "Start", "Options", "Exit" });
            AssertEx.Equal(3, menu.Count, "UiMenu count mismatch.");
            AssertEx.Equal("Start", menu.SelectedItem, "UiMenu default selection mismatch.");
            menu.MoveSelection(1);
            AssertEx.Equal("Options", menu.SelectedItem, "UiMenu move selection mismatch.");
            menu.MoveSelection(5);
            AssertEx.Equal("Start", menu.SelectedItem, "UiMenu selection wrapping mismatch.");
            menu.Select(-1);
            AssertEx.Equal("Exit", menu.SelectedItem, "UiMenu negative select wrap mismatch.");
            float panelHeight = menu.GetPanelHeight();
            AssertEx.Near(UiMenu.DefaultTitleHeight + 3 * UiMenu.DefaultItemHeight + 2 * UiMenu.DefaultSpacing + UiMenu.DefaultPadding,
                panelHeight, 0.01f, "UiMenu panel height mismatch.");
            UiRect itemRect = UiMenu.GetItemRect(1, 640f, 100f);
            int hit = menu.HitTest(itemRect.X + itemRect.Width * 0.5f, itemRect.Y + itemRect.Height * 0.5f, 640f, 100f);
            AssertEx.Equal(1, hit, "UiMenu HitTest mismatch.");
            AssertEx.Equal(-1, menu.HitTest(0f, 0f, 640f, 100f), "UiMenu HitTest outside items must return -1.");
            UiBatch menuBatch = new UiBatch();
            menu.Draw(menuBatch, 640f, 100f, "CORE");
            AssertEx.True(menuBatch.Count >= 8, "UiMenu Draw must emit panels and labels.");
            menu.Clear();
            AssertEx.Equal(0, menu.Count, "UiMenu.Clear must remove items.");
            AssertEx.Equal(-1, menu.SelectedIndex, "UiMenu.Clear must reset selection.");
        }

        /// <summary>
        /// Validates the render options and backends
        /// </summary>
        private static void ValidateRenderOptionsAndBackends()
        {
            GraphicsRenderOptions low = GraphicsRenderOptions.FromPreset(GraphicsQualityPreset.Low);
            AssertEx.Equal(GraphicsQualityPreset.Low, low.Quality, "Low preset quality mismatch.");
            AssertEx.Near(0.75f, low.RenderScale, 0.001f, "Low preset scale mismatch.");
            AssertEx.Equal(GraphicsTextureFilter.Nearest, low.TextureFilter, "Low preset filter mismatch.");
            GraphicsRenderOptions ultra = GraphicsRenderOptions.FromPreset(GraphicsQualityPreset.Ultra);
            AssertEx.Equal(GraphicsAntiAliasing.Ssaa2x, ultra.AntiAliasing, "Ultra preset AA mismatch.");
            AssertEx.Equal(2, ultra.AntiAliasingFactor, "Ultra AA factor mismatch.");
            ultra.ResolveRenderSize(640, 360, out int renderWidth, out int renderHeight);
            AssertEx.Equal(1280, renderWidth, "Resolved render width mismatch.");
            AssertEx.Equal(720, renderHeight, "Resolved render height mismatch.");

            GraphicsRenderOptions options = new GraphicsRenderOptions
            {
                RenderScale = 9f,
                TargetFps = -5,
                ResolutionWidth = 1,
                ResolutionHeight = 1,
                Brightness = 0f,
                Contrast = 99f,
                Saturation = -2f,
                Gamma = 0f,
                Vignette = 5f,
                CullMarginPixels = -10
            };
            AssertEx.True(options.Normalize(), "Invalid render options must report normalization.");
            AssertEx.Near(GraphicsRenderOptions.MaxRenderScale, options.RenderScale, 0.001f, "RenderScale clamp mismatch.");
            AssertEx.Equal(0, options.TargetFps, "TargetFps clamp mismatch.");
            AssertEx.Equal(GraphicsRenderOptions.MinResolutionWidth, options.ResolutionWidth, "Resolution width clamp mismatch.");
            AssertEx.Equal(GraphicsRenderOptions.MinResolutionHeight, options.ResolutionHeight, "Resolution height clamp mismatch.");
            AssertEx.Near(0.25f, options.Brightness, 0.001f, "Brightness clamp mismatch.");
            AssertEx.Near(2f, options.Contrast, 0.001f, "Contrast clamp mismatch.");
            AssertEx.Near(0f, options.Saturation, 0.001f, "Saturation clamp mismatch.");
            AssertEx.Near(0.25f, options.Gamma, 0.001f, "Gamma clamp mismatch.");
            AssertEx.Near(1f, options.Vignette, 0.001f, "Vignette clamp mismatch.");
            AssertEx.Equal(0, options.CullMarginPixels, "Cull margin clamp mismatch.");
            AssertEx.True(options.HasPostProcessing, "Non-neutral grading must report post-processing.");
            GraphicsRenderOptions clone = options.Clone();
            clone.Brightness = 1f;
            AssertEx.Near(0.25f, options.Brightness, 0.001f, "Render options Clone must be independent.");
            GraphicsRenderOptions copied = new GraphicsRenderOptions();
            copied.CopyFrom(null);
            copied.CopyFrom(options);
            AssertEx.Equal(options.Quality, copied.Quality, "CopyFrom quality mismatch.");
            AssertEx.Contains(options.Describe(), "post=on", "Describe output mismatch.");
            bool configurationChanged = false;
            GraphicsRenderConfiguration.Changed += _ => configurationChanged = true;
            GraphicsRenderConfiguration.Apply(options);
            AssertEx.True(configurationChanged, "GraphicsRenderConfiguration.Apply must raise Changed.");
            AssertEx.Near(options.Brightness, GraphicsRenderConfiguration.Current.Brightness, 0.001f,
                "GraphicsRenderConfiguration.Current mismatch.");
            GraphicsRenderConfiguration.Reset();
            AssertEx.Near(1f, GraphicsRenderConfiguration.Current.Brightness, 0.001f,
                "GraphicsRenderConfiguration.Reset mismatch.");

            bool registryChanged = false;
            GraphicsBackendRegistry.Changed += () => registryChanged = true;
            FakeGraphicsBackend unavailable = new FakeGraphicsBackend("validation.off", false, 100);
            FakeGraphicsBackend available = new FakeGraphicsBackend("validation.fake", true, 10);
            GraphicsBackendRegistry.Register(unavailable);
            GraphicsBackendRegistry.Register(available);
            AssertEx.True(registryChanged, "Backend registry must raise Changed.");
            AssertEx.True(ReferenceEquals(available, GraphicsBackendRegistry.Find("VALIDATION.FAKE")),
                "Backend lookup must be case-insensitive.");
            IGraphicsBackend resolved = GraphicsBackendRegistry.Resolve("validation.fake", out string reason);
            AssertEx.True(ReferenceEquals(available, resolved), "Resolve must honor available preferred backend.");
            AssertEx.Contains(reason, "validation.fake", "Resolve reason must describe selected backend.");
            IGraphicsBackend fallback = GraphicsBackendRegistry.Resolve("validation.missing", out string fallbackReason);
            AssertEx.NotNull(fallback, "Resolve must fall back to an available backend.");
            AssertEx.Contains(fallbackReason, "not installed", "Fallback reason must mention missing preference.");
            AssertEx.True(GraphicsBackendRegistry.Resolve("validation.off", out string unavailableReason) != null,
                "Resolve must skip unavailable preferred backends.");
            AssertEx.Contains(unavailableReason, "unavailable", "Unavailable reason mismatch.");
            IGraphicsBackend noBackends = null;
            List<IGraphicsBackend> saved = new List<IGraphicsBackend>(GraphicsBackendRegistry.GetBackends());
            try
            {
                GraphicsBackendRegistry.Clear();
                noBackends = GraphicsBackendRegistry.Resolve(null, out _);
                AssertEx.True(noBackends == null, "Empty registry must resolve to null.");
            }
            finally
            {
                for (int i = 0; i < saved.Count; i++)
                {
                    GraphicsBackendRegistry.Register(saved[i]);
                }
            }

            string previousBackendOverride = Environment.GetEnvironmentVariable(GraphicsBackendSelector.EnvironmentVariable);
            string originalPreference = GraphicsBackendSelector.GetPreferredBackendId();
            try
            {
                Environment.SetEnvironmentVariable(GraphicsBackendSelector.EnvironmentVariable, null);
                GraphicsBackendSelector.SetPreferredBackendId("validation.fake");
                AssertEx.Equal("validation.fake", GraphicsBackendSelector.GetPreferredBackendId(),
                    "Backend preference persistence mismatch.");
                GraphicsBackendSelector.SetPreferredBackendId(string.Empty);
                AssertEx.Equal(string.Empty, GraphicsBackendSelector.GetPreferredBackendId(),
                    "Clearing backend preference mismatch.");
            }
            finally
            {
                Environment.SetEnvironmentVariable(GraphicsBackendSelector.EnvironmentVariable, previousBackendOverride);
                GraphicsBackendSelector.SetPreferredBackendId(originalPreference ?? string.Empty);
            }

            GraphicsBackendRegistry.Register(available);
            GraphicsRuntime.SetActive(available, null);
            AssertEx.True(ReferenceEquals(available, GraphicsRuntime.Backend), "GraphicsRuntime.SetActive mismatch.");
            GraphicsRuntime.Clear();
            AssertEx.True(GraphicsRuntime.Backend == null && GraphicsRuntime.Device == null,
                "GraphicsRuntime.Clear must reset active graphics handles.");
        }
    }
}
