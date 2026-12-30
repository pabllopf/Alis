using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Additional guard coverage for ImPlotP1 label and formatting wrappers.
    /// </summary>
    public class ImPlotP1AdditionalCoverageTests
    {
        /// <summary>Verifies null strings are rejected by ImPlotP1 wrappers.</summary>
        [Fact]
        public void NullStrings_ThrowArgumentNullException()
        {
            float slider = 0f;
            Vector4F colors = default;
            Assert.Throws<ArgumentNullException>(() => ImPlot.AddColormap(null, ref colors, 1));
            Assert.Throws<ArgumentNullException>(() => ImPlot.Annotation(0, 0, colors, default, false, (string) null));
            Assert.Throws<ArgumentNullException>(() => ImPlot.BeginAlignedPlots(null));
            Assert.Throws<ArgumentNullException>(() => ImPlot.BeginDragDropSourceItem(null));
            Assert.Throws<ArgumentNullException>(() => ImPlot.BeginLegendPopup(null));
            Assert.Throws<ArgumentNullException>(() => ImPlot.BeginPlot(null));
            Assert.Throws<ArgumentNullException>(() => ImPlot.BeginSubplots(null, 1, 1, default));
            Assert.Throws<ArgumentNullException>(() => ImPlot.BustColorCache(null));
            Assert.Throws<ArgumentNullException>(() => ImPlot.ColormapButton(null));
            Assert.Throws<ArgumentNullException>(() => ImPlot.ColormapScale(null, 0, 1));
            Assert.Throws<ArgumentNullException>(() => ImPlot.ColormapSlider(null, ref slider));
        }
    }
}
