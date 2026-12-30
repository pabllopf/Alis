using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>Additional null-label coverage for ImPlotP12 histogram wrappers.</summary>
    public class ImPlotP12AdditionalCoverageTests
    {
        /// <summary>Verifies PlotHistogram rejects a null label before touching native state.</summary>
        [Fact]
        public void PlotHistogram_NullLabel_ThrowsArgumentNullException()
        {
            byte[] values = Array.Empty<byte>();
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotHistogram(null, values, 0, 0, 0, default(ImPlotRange)));
        }
    }
}
