using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises every ImPlotP11 PlotPieChart and PlotScatter overload on platforms where the native cimgui
    ///     library is unavailable so the managed call sites remain covered.
    /// </summary>
    public class ImPlotP11UnavailablePlatformCoverageTests
    {
        private static bool IsImPlotNativeAvailable()
        {
            try
            {
                IntPtr ctx = ImPlot.CreateContext();
                if (ctx == IntPtr.Zero)
                {
                    return false;
                }

                ImPlot.DestroyContext();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        [Fact]
        public void Wrappers_WhenNativeUnavailable_Throw()
        {
            if (IsImPlotNativeAvailable())
            {
                return;
            }


            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new ushort[] { 1 }, 1, 0.0, 0.0, 0.0, "label"));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new ushort[] { 1 }, 1, 0.0, 0.0, 0.0, "label", 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new ushort[] { 1 }, 1, 0.0, 0.0, 0.0, "label", 0.0, ImPlotPieChartFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new int[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new int[] { 1 }, 1, 0.0, 0.0, 0.0, "label"));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new int[] { 1 }, 1, 0.0, 0.0, 0.0, "label", 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new int[] { 1 }, 1, 0.0, 0.0, 0.0, "label", 0.0, ImPlotPieChartFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new uint[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new uint[] { 1 }, 1, 0.0, 0.0, 0.0, "label"));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new uint[] { 1 }, 1, 0.0, 0.0, 0.0, "label", 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new uint[] { 1 }, 1, 0.0, 0.0, 0.0, "label", 0.0, ImPlotPieChartFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new long[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new long[] { 1 }, 1, 0.0, 0.0, 0.0, "label"));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new long[] { 1 }, 1, 0.0, 0.0, 0.0, "label", 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new long[] { 1 }, 1, 0.0, 0.0, 0.0, "label", 0.0, ImPlotPieChartFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new ulong[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new ulong[] { 1 }, 1, 0.0, 0.0, 0.0, "label"));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new ulong[] { 1 }, 1, 0.0, 0.0, 0.0, "label", 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new ulong[] { 1 }, 1, 0.0, 0.0, 0.0, "label", 0.0, ImPlotPieChartFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new float[] { 1f }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new float[] { 1f }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new float[] { 1f }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new float[] { 1f }, 1, 0.0, 0.0, ImPlotScatterFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new float[] { 1f }, 1, 0.0, 0.0, ImPlotScatterFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new float[] { 1f }, 1, 0.0, 0.0, ImPlotScatterFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new double[] { 1.0 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new double[] { 1.0 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new double[] { 1.0 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new double[] { 1.0 }, 1, 0.0, 0.0, ImPlotScatterFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new double[] { 1.0 }, 1, 0.0, 0.0, ImPlotScatterFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new double[] { 1.0 }, 1, 0.0, 0.0, ImPlotScatterFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new sbyte[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new sbyte[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new sbyte[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new sbyte[] { 1 }, 1, 0.0, 0.0, ImPlotScatterFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new sbyte[] { 1 }, 1, 0.0, 0.0, ImPlotScatterFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new sbyte[] { 1 }, 1, 0.0, 0.0, ImPlotScatterFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new byte[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new byte[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new byte[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new byte[] { 1 }, 1, 0.0, 0.0, ImPlotScatterFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", new byte[] { 1 }, 1, 0.0, 0.0, ImPlotScatterFlags.None, 1));
        }
    }
}
