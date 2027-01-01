using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Core.Graphic.Test.Ui
{
    /// <summary>
    ///     Covers explicit background image tint application in <see cref="UiBatch" />.
    /// </summary>
    public class UiBatchBackgroundImageTintCoverageTests
    {
        /// <summary>
        ///     Verifies a non-null background image keeps the explicit tint and source dimensions.
        /// </summary>
        [Fact]
        public void BackgroundImage_WithExplicitTint_QueuesTintedBackgroundWithFullSource()
        {
            Image image = Image.FromRgba(12, 8, new byte[12 * 8 * 4]);
            UiBatch batch = new UiBatch();
            Color tint = new Color(128, 64, 32, 200);

            batch.BackgroundImage(image, 1f, 2f, 24f, 16f, tint);

            UiImage command = Assert.Single(batch.Images);
            Assert.Same(image, command.Image);
            Assert.True(command.Background);
            Assert.Equal(tint, command.Tint);
            Assert.Equal(12f, command.SourceWidth);
            Assert.Equal(8f, command.SourceHeight);
            Assert.False(command.Smooth);
        }
    }
}
