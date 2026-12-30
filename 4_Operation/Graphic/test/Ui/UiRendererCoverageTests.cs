using System;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Core.Graphic.Test.Ui
{
    /// <summary>
    ///     Coverage tests for UiRenderer geometry staging and empty/invalid batch rendering paths.
    /// </summary>
    public class UiRendererCoverageTests
    {
        /// <summary>Verifies null, empty and invalid-viewport batches avoid touching OpenGL.</summary>
        [Fact]
        public void Render_NullEmptyAndInvalidViewport_HandlesWithoutDrawing()
        {
            UiBatch batch = new UiBatch();
            UiRenderer.Render(null, 640, 360);
            UiRenderer.Render(batch, 640, 360);
            Assert.Equal(0, UiRenderer.LastRectCount);
            Assert.Equal(0, UiRenderer.LastLineCount);
            Assert.Equal(0, UiRenderer.LastTextCount);
            Assert.Equal(0, UiRenderer.LastImageCount);

            batch.Rect(1f, 2f, 30f, 40f, Color.White);
            batch.Line(0f, 0f, 10f, 10f, 2f, Color.Red);
            batch.Text("A", 5f, 6f, Color.Green);
            UiRenderer.Render(batch, 0, 360);
            Assert.Equal(1, UiRenderer.LastRectCount);
            Assert.Equal(1, UiRenderer.LastLineCount);
            Assert.Equal(1, UiRenderer.LastTextCount);
            Assert.Equal(0, batch.Count);
            Assert.Equal(0, batch.Rects.Count);
        }

        /// <summary>Verifies BuildVertexData tolerates a null batch and emits empty arrays.</summary>
        [Fact]
        public void BuildVertexData_NullBatch_ReturnsEmptyGeometry()
        {
            UiRenderer.BuildVertexData(null, out float[] solid, out float[] text);
            Assert.Empty(solid);
            Assert.Empty(text);
            UiRenderer.BuildImageVertexData(null, out float[] images);
            Assert.Empty(images);
        }

        /// <summary>Verifies rectangle and line staging emits normalized colors and skips degenerate lines.</summary>
        [Fact]
        public void BuildVertexData_RectAndLine_EmitsVerticesAndSkipsZeroLengthLine()
        {
            UiBatch batch = new UiBatch();
            batch.Rect(10f, 20f, 30f, 40f, new Color(255, 0, 128, 255));
            batch.Line(0f, 0f, 0f, 0f, 4f, Color.White);
            batch.Line(0f, 0f, 10f, 0f, 2f, Color.White);

            UiRenderer.BuildVertexData(batch, out float[] solid, out float[] text);
            Assert.Empty(text);
            Assert.Equal(72, solid.Length);
            Assert.Equal(10f, solid[0], 3);
            Assert.Equal(20f, solid[1], 3);
            Assert.Equal(1f, solid[2], 3);
            Assert.Equal(0f, solid[3], 3);
            Assert.Equal(128f / 255f, solid[4], 3);
            Assert.Equal(1f, solid[5], 3);
            Assert.Equal(40f, solid[6], 3);
            Assert.Equal(20f, solid[7], 3);
            Assert.Equal(60f, solid[31], 3);
            Assert.Equal(0f, solid[36], 3);
            Assert.Equal(1f, solid[37], 3);
            Assert.Equal(10f, solid[42], 3);
            Assert.Equal(1f, solid[43], 3);
            Assert.Equal(10f, solid[48], 3);
            Assert.Equal(-1f, solid[49], 3);
            Assert.Equal(10f, solid[60], 3);
            Assert.Equal(-1f, solid[61], 3);
            Assert.Equal(0f, solid[66], 3);
            Assert.Equal(-1f, solid[67], 3);
        }

        /// <summary>Verifies text staging handles alignment, multi-line spacing, shadows and scale snapping.</summary>
        [Fact]
        public void BuildVertexData_Text_AppliesAlignmentShadowAndLineBreaks()
        {
            UiBatch leftBatch = new UiBatch();
            leftBatch.Text("A", 100.25f, 50.75f, Color.White, 1f, UiTextAlign.Left, false);
            UiRenderer.BuildVertexData(leftBatch, out _, out float[] left);
            Assert.True(left.Length > 0);
            Assert.Equal(100f, left[0], 3);
            Assert.Equal(51f, left[1], 3);

            UiBatch centeredBatch = new UiBatch();
            centeredBatch.Text("A", 100f, 50f, Color.White, 1f, UiTextAlign.Center, false);
            UiRenderer.BuildVertexData(centeredBatch, out _, out float[] centered);
            Assert.True(centered[0] < 100f);

            UiBatch rightBatch = new UiBatch();
            rightBatch.Text("A", 100f, 50f, Color.White, 1f, UiTextAlign.Right, false);
            UiRenderer.BuildVertexData(rightBatch, out _, out float[] right);
            Assert.True(right[0] < centered[0]);

            UiBatch shadowBatch = new UiBatch();
            shadowBatch.Text("A", 10f, 20f, Color.White, 3f, UiTextAlign.Left, true);
            UiRenderer.BuildVertexData(shadowBatch, out _, out float[] shadow);
            Assert.Equal(left.Length * 2, shadow.Length);
            Assert.Equal(12f, shadow[0], 3);
            Assert.Equal(22f, shadow[1], 3);
            Assert.Equal(0.35f, shadow[5], 3);
            Assert.Equal(10f, shadow[shadow.Length / 2], 3);

            UiBatch multilineBatch = new UiBatch();
            multilineBatch.Text("A\nB", 0f, 0f, Color.White, 1f, UiTextAlign.Left, false);
            UiRenderer.BuildVertexData(multilineBatch, out _, out float[] multiline);
            Assert.True(multiline.Length > left.Length);
            Assert.Contains(multiline, value => Math.Abs(value - BitmapFont.LineHeight) < 0.001f);
        }

        /// <summary>Verifies large batches resize local staging buffers without losing vertices.</summary>
        [Fact]
        public void BuildVertexData_LargeBatch_ResizesStagingBuffers()
        {
            UiBatch batch = new UiBatch();
            for (int i = 0; i < 120; i++)
            {
                batch.Rect(i, i, 1f, 1f, Color.White);
                batch.Line(i, 0f, i + 1f, 1f, 1f, Color.White);
            }

            for (int i = 0; i < 160; i++)
            {
                batch.Text("A", i, i, Color.White, 1f, UiTextAlign.Left, false);
            }

            UiRenderer.BuildVertexData(batch, out float[] solid, out float[] text);
            Assert.Equal(120 * 36 + 120 * 36, solid.Length);
            Assert.Equal(160 * 48, text.Length);
        }

        /// <summary>Verifies rotated image staging maps source rectangles and grows its buffer.</summary>
        [Fact]
        public void BuildImageVertexData_RotatedImageRegion_MapsUvsAndTint()
        {
            byte[] pixels = new byte[16 * 8 * 4];
            Image image = Image.FromRgba(16, 8, pixels);
            UiBatch batch = new UiBatch();
            batch.ImageRegion(image, 10f, 20f, 32f, 16f, 4f, 2f, 8f, 4f, new Color(255, 128, 0, 255), 0f);
            UiRenderer.BuildImageVertexData(batch, out float[] vertices);
            Assert.Equal(48, vertices.Length);
            Assert.Equal(10f, vertices[0], 2);
            Assert.Equal(20f, vertices[1], 2);
            Assert.Equal(0.25f, vertices[6], 3);
            Assert.Equal(0.25f, vertices[7], 3);
            Assert.Equal(0.75f, vertices[6 + 8], 3);
            Assert.Equal(1f, vertices[2], 3);
            Assert.Equal(128f / 255f, vertices[3], 3);
            Assert.Equal(0f, vertices[4], 3);

            UiBatch rotatedBatch = new UiBatch();
            rotatedBatch.ImageRegion(image, 10f, 20f, 32f, 16f, 4f, 2f, 8f, 4f, null, 90f);
            UiRenderer.BuildImageVertexData(rotatedBatch, out float[] rotated);
            Assert.Equal(48, rotated.Length);
            Assert.True(Math.Abs(rotated[0] - vertices[0]) > 0.01f);

            UiBatch largeBatch = new UiBatch();
            for (int i = 0; i < 80; i++)
            {
                largeBatch.Image(image, 0f, 0f, 16f, 8f);
            }

            UiRenderer.BuildImageVertexData(largeBatch, out float[] many);
            Assert.Equal(80 * 48, many.Length);
        }
    }
}
