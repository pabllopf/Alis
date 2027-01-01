using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Covers null label-array handling of <see cref="ImPlot" /> pie chart overloads.
    /// </summary>
    public class ImPlotP9NullArrayCoverageTests
    {
        /// <summary>
        ///     Verifies every pie chart overload rejects a null label array before invoking native code.
        /// </summary>
        [Fact]
        public void ShouldRejectNullPieLabelArraysBeforeNativeCall()
        {
            float[] floats = Array.Empty<float>();
            double[] doubles = Array.Empty<double>();
            sbyte[] signedBytes = Array.Empty<sbyte>();
            byte[] bytes = Array.Empty<byte>();
            short[] shorts = Array.Empty<short>();
            ushort[] ushorts = Array.Empty<ushort>();

            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, floats, 0, 0, 0, 0));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, floats, 0, 0, 0, 0, "%.1f"));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, floats, 0, 0, 0, 0, "%.1f", 90));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, floats, 0, 0, 0, 0, "%.1f", 90, ImPlotPieChartFlags.None));

            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, doubles, 0, 0, 0, 0));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, doubles, 0, 0, 0, 0, "%.1f"));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, doubles, 0, 0, 0, 0, "%.1f", 90));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, doubles, 0, 0, 0, 0, "%.1f", 90, ImPlotPieChartFlags.None));

            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, signedBytes, 0, 0, 0, 0));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, signedBytes, 0, 0, 0, 0, "%.1f"));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, signedBytes, 0, 0, 0, 0, "%.1f", 90));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, signedBytes, 0, 0, 0, 0, "%.1f", 90, ImPlotPieChartFlags.None));

            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, bytes, 0, 0, 0, 0));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, bytes, 0, 0, 0, 0, "%.1f"));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, bytes, 0, 0, 0, 0, "%.1f", 90));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, bytes, 0, 0, 0, 0, "%.1f", 90, ImPlotPieChartFlags.None));

            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, shorts, 0, 0, 0, 0));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, shorts, 0, 0, 0, 0, "%.1f"));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, shorts, 0, 0, 0, 0, "%.1f", 90));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, shorts, 0, 0, 0, 0, "%.1f", 90, ImPlotPieChartFlags.None));

            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, ushorts, 0, 0, 0, 0));
        }
    }
}
