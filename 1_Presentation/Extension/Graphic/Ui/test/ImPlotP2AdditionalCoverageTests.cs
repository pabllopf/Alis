using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>Additional null-label guard coverage for ImPlotP2 wrappers.</summary>
    public class ImPlotP2AdditionalCoverageTests
    {
        /// <summary>Verifies string lookups reject null labels.</summary>
        [Fact]
        public void NullLabels_ThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => ImPlot.GetColormapIndex((string) null));
            Assert.Throws<ArgumentNullException>(() => ImPlot.IsLegendEntryHovered((string) null));
        }
    }
}
