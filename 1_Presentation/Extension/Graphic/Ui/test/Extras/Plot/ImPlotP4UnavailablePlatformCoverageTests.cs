using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises every ImPlotP4 PlotHeatmap overload on platforms where the native cimgui
    ///     library is unavailable so the managed call sites remain covered.
    /// </summary>
    public class ImPlotP4UnavailablePlatformCoverageTests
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


            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new double[] { 1.0 }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new double[] { 1.0 }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint), default(ImPlotPoint)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new double[] { 1.0 }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint), default(ImPlotPoint), ImPlotHeatmapFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new sbyte[] { 1 }, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new sbyte[] { 1 }, 1, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new sbyte[] { 1 }, 1, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new sbyte[] { 1 }, 1, 1, 0.0, 0.0, "label"));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new sbyte[] { 1 }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new sbyte[] { 1 }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint), default(ImPlotPoint)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new sbyte[] { 1 }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint), default(ImPlotPoint), ImPlotHeatmapFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new byte[] { 1 }, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new byte[] { 1 }, 1, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new byte[] { 1 }, 1, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new byte[] { 1 }, 1, 1, 0.0, 0.0, "label"));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new byte[] { 1 }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new byte[] { 1 }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint), default(ImPlotPoint)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new byte[] { 1 }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint), default(ImPlotPoint), ImPlotHeatmapFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new short[] { 1 }, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new short[] { 1 }, 1, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new short[] { 1 }, 1, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new short[] { 1 }, 1, 1, 0.0, 0.0, "label"));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new short[] { 1 }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new short[] { 1 }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint), default(ImPlotPoint)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new short[] { 1 }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint), default(ImPlotPoint), ImPlotHeatmapFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new ushort[] { 1 }, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new ushort[] { 1 }, 1, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new ushort[] { 1 }, 1, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new ushort[] { 1 }, 1, 1, 0.0, 0.0, "label"));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new ushort[] { 1 }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new ushort[] { 1 }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint), default(ImPlotPoint)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new ushort[] { 1 }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint), default(ImPlotPoint), ImPlotHeatmapFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new int[] { 1 }, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new int[] { 1 }, 1, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new int[] { 1 }, 1, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new int[] { 1 }, 1, 1, 0.0, 0.0, "label"));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new int[] { 1 }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint)));
        }
    }
}
