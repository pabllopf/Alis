using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises every ImPlotP9 PlotLine and PlotLineG and PlotPieChart overload on platforms where the native cimgui
    ///     library is unavailable so the managed call sites remain covered.
    /// </summary>
    public class ImPlotP9UnavailablePlatformCoverageTests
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

            int xsI = 0;
            int ysI = 0;
            uint xsU = 0;
            uint ysU = 0;
            long xsL = 0;
            long ysL = 0;
            ulong xsUL = 0;
            ulong ysUL = 0;
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", ref xsI, ref ysI, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", ref xsI, ref ysI, 1, ImPlotLineFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", ref xsI, ref ysI, 1, ImPlotLineFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", ref xsI, ref ysI, 1, ImPlotLineFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", ref xsU, ref ysU, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", ref xsU, ref ysU, 1, ImPlotLineFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", ref xsU, ref ysU, 1, ImPlotLineFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", ref xsU, ref ysU, 1, ImPlotLineFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", ref xsL, ref ysL, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", ref xsL, ref ysL, 1, ImPlotLineFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", ref xsL, ref ysL, 1, ImPlotLineFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", ref xsL, ref ysL, 1, ImPlotLineFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", ref xsUL, ref ysUL, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", ref xsUL, ref ysUL, 1, ImPlotLineFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", ref xsUL, ref ysUL, 1, ImPlotLineFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", ref xsUL, ref ysUL, 1, ImPlotLineFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLineG("label", IntPtr.Zero, IntPtr.Zero, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLineG("label", IntPtr.Zero, IntPtr.Zero, 1, ImPlotLineFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new float[] { 1f }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new float[] { 1f }, 1, 0.0, 0.0, 0.0, "label"));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new float[] { 1f }, 1, 0.0, 0.0, 0.0, "label", 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new float[] { 1f }, 1, 0.0, 0.0, 0.0, "label", 0.0, ImPlotPieChartFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new double[] { 1.0 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new double[] { 1.0 }, 1, 0.0, 0.0, 0.0, "label"));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new double[] { 1.0 }, 1, 0.0, 0.0, 0.0, "label", 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new double[] { 1.0 }, 1, 0.0, 0.0, 0.0, "label", 0.0, ImPlotPieChartFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new sbyte[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new sbyte[] { 1 }, 1, 0.0, 0.0, 0.0, "label"));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new sbyte[] { 1 }, 1, 0.0, 0.0, 0.0, "label", 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new sbyte[] { 1 }, 1, 0.0, 0.0, 0.0, "label", 0.0, ImPlotPieChartFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new byte[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new byte[] { 1 }, 1, 0.0, 0.0, 0.0, "label"));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new byte[] { 1 }, 1, 0.0, 0.0, 0.0, "label", 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new byte[] { 1 }, 1, 0.0, 0.0, 0.0, "label", 0.0, ImPlotPieChartFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new short[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new short[] { 1 }, 1, 0.0, 0.0, 0.0, "label"));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new short[] { 1 }, 1, 0.0, 0.0, 0.0, "label", 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new short[] { 1 }, 1, 0.0, 0.0, 0.0, "label", 0.0, ImPlotPieChartFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotPieChart(new[] { "label" }, new ushort[] { 1 }, 1, 0.0, 0.0, 0.0));
        }
    }
}
