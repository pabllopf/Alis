using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>Additional null-label coverage for ImPlotP15 bar wrappers.</summary>
    public class ImPlotP15AdditionalCoverageTests
    {
        /// <summary>Verifies PlotBars rejects a null label before native plotting.</summary>
        [Fact]
        public void PlotBars_NullLabel_ThrowsArgumentNullException()
        {
            float[] values = null;
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotBars((string) null, ref values, 0));
        }
    }
}
