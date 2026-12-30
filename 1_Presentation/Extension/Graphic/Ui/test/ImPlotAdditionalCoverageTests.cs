using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Additional guard coverage for ImPlot string-label wrappers.
    /// </summary>
    public class ImPlotAdditionalCoverageTests
    {
        /// <summary>Verifies null labels are rejected before native calls.</summary>
        [Fact]
        public void NullLabels_ThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotStems(null, ref UnsafeInt.X, ref UnsafeInt.Y, 1));
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotText(null, 1.0, 2.0));
            Assert.Throws<ArgumentNullException>(() => ImPlot.PlotText(null, 1.0, 2.0, new Vector2F(1f, 2f)));
            Assert.Throws<ArgumentNullException>(() => ImPlot.PushColormap((string) null));
            Assert.Throws<ArgumentNullException>(() => ImPlot.SetupAxes(null, "Y"));
            Assert.Throws<ArgumentNullException>(() => ImPlot.SetupAxis(ImAxis.X1, (string) null));
        }

        private static class UnsafeInt
        {
            public static int X;
            public static int Y;
        }
    }
}
