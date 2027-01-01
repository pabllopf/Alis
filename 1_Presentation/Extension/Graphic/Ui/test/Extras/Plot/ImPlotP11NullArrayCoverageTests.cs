using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Covers null label-array handling of <see cref="ImPlot" /> pie chart overloads.
    /// </summary>
    public class ImPlotP11NullArrayCoverageTests
    {
        /// <summary>
        ///     Verifies every pie chart overload rejects a null label array before invoking native code.
        /// </summary>
        [Fact]
        public void ShouldRejectNullPieLabelArraysBeforeNativeCall()
        {
            ushort[] ushorts = Array.Empty<ushort>();
            int[] ints = Array.Empty<int>();
            uint[] uints = Array.Empty<uint>();
            long[] longs = Array.Empty<long>();
            ulong[] ulongs = Array.Empty<ulong>();

            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, ushorts, 0, 0, 0, 0, "%.1f"));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, ushorts, 0, 0, 0, 0, "%.1f", 90));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, ushorts, 0, 0, 0, 0, "%.1f", 90, ImPlotPieChartFlags.None));

            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, ints, 0, 0, 0, 0));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, ints, 0, 0, 0, 0, "%.1f"));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, ints, 0, 0, 0, 0, "%.1f", 90));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, ints, 0, 0, 0, 0, "%.1f", 90, ImPlotPieChartFlags.None));

            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, uints, 0, 0, 0, 0));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, uints, 0, 0, 0, 0, "%.1f"));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, uints, 0, 0, 0, 0, "%.1f", 90));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, uints, 0, 0, 0, 0, "%.1f", 90, ImPlotPieChartFlags.None));

            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, longs, 0, 0, 0, 0));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, longs, 0, 0, 0, 0, "%.1f"));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, longs, 0, 0, 0, 0, "%.1f", 90));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, longs, 0, 0, 0, 0, "%.1f", 90, ImPlotPieChartFlags.None));

            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, ulongs, 0, 0, 0, 0));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, ulongs, 0, 0, 0, 0, "%.1f"));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, ulongs, 0, 0, 0, 0, "%.1f", 90));
            Assert.Throws<NullReferenceException>(() => ImPlot.PlotPieChart(null, ulongs, 0, 0, 0, 0, "%.1f", 90, ImPlotPieChartFlags.None));
        }
    }
}
