using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Core.Graphic.Test.Ui
{
    /// <summary>
    ///     Covers image diagnostics and null-batch early return boundaries in <see cref="UiRenderer" />.
    /// </summary>
    public class UiRendererDiagnosticBoundaryCoverageTests
    {
        /// <summary>
        ///     Verifies an invalid viewport records all command counts, clears the batch and a null
        ///     render does not reset the recorded diagnostics.
        /// </summary>
        [Fact]
        public void Render_InvalidViewportWithImage_RecordsCountsThenNullBatchPreservesThem()
        {
            UiBatch batch = new UiBatch();
            batch.Rect(0f, 0f, 10f, 10f, Color.White);
            batch.Image(Image.FromRgba(1, 1, new byte[4]), 0f, 0f, 10f, 10f, Color.White);

            UiRenderer.Render(batch, 320, -1);

            Assert.Equal(1, UiRenderer.LastRectCount);
            Assert.Equal(1, UiRenderer.LastImageCount);
            Assert.Equal(0, batch.Count);

            UiRenderer.Render(null, 320, 240);

            Assert.Equal(1, UiRenderer.LastRectCount);
            Assert.Equal(1, UiRenderer.LastImageCount);
        }
    }
}
