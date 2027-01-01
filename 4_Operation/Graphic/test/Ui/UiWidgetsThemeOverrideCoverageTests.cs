using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Core.Graphic.Test.Ui
{
    /// <summary>
    ///     Covers custom theme overrides and selection border resolution in <see cref="UiWidgets" />.
    /// </summary>
    public class UiWidgetsThemeOverrideCoverageTests
    {
        /// <summary>
        ///     Verifies a selected panel forces an opaque custom fill and uses the bright border.
        /// </summary>
        [Fact]
        public void Panel_SelectedCustomTheme_UsesOpaqueFillAndBrightBorder()
        {
            UiWidgetTheme theme = new UiWidgetTheme
            {
                Shape = UiWidgetShape.Beveled,
                PanelFill = new Color(10, 20, 30, 40),
                BorderBright = new Color(200, 150, 50, 90)
            };
            UiBatch batch = new UiBatch();

            UiWidgets.Panel(batch, 5f, 6f, 80f, 30f, theme, selected: true, modal: false);

            UiRect fill = batch.Rects[0];
            Assert.Equal(5f, fill.X);
            Assert.Equal(6f, fill.Y);
            Assert.Equal(80f, fill.Width);
            Assert.Equal(30f, fill.Height);
            Assert.Equal(10, fill.Color.R);
            Assert.Equal(20, fill.Color.G);
            Assert.Equal(30, fill.Color.B);
            Assert.Equal(255, fill.Color.A);
            Assert.Contains(batch.Rects, rect => rect.Width == 80f && rect.Height == 2f &&
                                                  rect.Color.R == 200 && rect.Color.A == 90);
        }
    }
}
