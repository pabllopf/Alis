using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Manager.Graphic
{
    /// <summary>
    ///     Covers remaining splash rendering branches of <see cref="AlisBanner" />.
    /// </summary>
    public class AlisBannerRemediationTests
    {
        /// <summary>
        ///     Verifies a fully transparent foreground skips logo and wordmark drawing.
        /// </summary>
        [Fact]
        public void Render_WithTransparentForeground_QueuesOnlyBackground()
        {
            UiBatch ui = new UiBatch();
            Color background = new Color(10, 20, 30, 255);
            Color foreground = new Color(255, 255, 255, 0);

            AlisBanner.Render(ui, 1280, 720, 1f, 3f, background, foreground);

            UiRect rect = Assert.Single(ui.Rects);
            Assert.Equal(background, rect.Color);
            Assert.Empty(ui.Images);
        }

        /// <summary>
        ///     Verifies a narrow viewport shrinks the logo and wordmark to fit the width limit.
        /// </summary>
        [Fact]
        public void Render_WithNarrowViewport_ScalesMarkToFitWidth()
        {
            UiBatch ui = new UiBatch();

            AlisBanner.Render(ui, 100, 600, 1f, 3f, Color.Black, Color.White);

            Assert.Equal(2, ui.Images.Count);
            Assert.True(ui.Images[0].Width < 64f);
            Assert.True(ui.Images[0].Width + ui.Images[1].Width <= 100f);
        }

        /// <summary>
        ///     Verifies a short viewport clamps the logo to its minimum and then scales it to fit height.
        /// </summary>
        [Fact]
        public void Render_WithShortViewport_ClampsMinimumAndScalesHeight()
        {
            UiBatch ui = new UiBatch();

            AlisBanner.Render(ui, 1200, 50, 1f, 3f, Color.Black, Color.White);

            Assert.Equal(2, ui.Images.Count);
            Assert.True(ui.Images[0].Height > 0f);
            Assert.True(ui.Images[0].Height < 64f);
        }

        /// <summary>
        ///     Verifies a tall viewport clamps the logo to its maximum size.
        /// </summary>
        [Fact]
        public void Render_WithTallViewport_ClampsLogoToMaximum()
        {
            UiBatch ui = new UiBatch();

            AlisBanner.Render(ui, 2400, 2000, 1f, 3f, Color.Black, Color.White);

            Assert.Equal(2, ui.Images.Count);
            Assert.Equal(360f, ui.Images[0].Height);
            Assert.Equal(360f, ui.Images[0].Width);
        }
    }
}
