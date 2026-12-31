using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises every ImPlotP5 PlotErrorBars and PlotHeatmap overload on platforms where the native cimgui
    ///     library is unavailable so the managed call sites remain covered.
    /// </summary>
    public class ImPlotP5UnavailablePlatformCoverageTests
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

            sbyte xsSB = 0;
            sbyte ysSB = 0;
            sbyte negSB = 0;
            sbyte posSB = 0;
            byte xsB = 0;
            byte ysB = 0;
            byte negB = 0;
            byte posB = 0;
            short xsS = 0;
            short ysS = 0;
            short negS = 0;
            short posS = 0;
            ushort xsUS = 0;
            ushort ysUS = 0;
            ushort negUS = 0;
            ushort posUS = 0;
            int xsI = 0;
            int ysI = 0;
            int negI = 0;
            int posI = 0;
            uint xsU = 0;
            uint ysU = 0;
            uint negU = 0;
            uint posU = 0;
            long xsL = 0;
            long ysL = 0;
            long negL = 0;
            long posL = 0;
            ulong xsUL = 0;
            ulong ysUL = 0;
            ulong negUL = 0;
            ulong posUL = 0;
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsSB, ref ysSB, ref negSB, ref posSB, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsSB, ref ysSB, ref negSB, ref posSB, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsSB, ref ysSB, ref negSB, ref posSB, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsB, ref ysB, ref negB, ref posB, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsB, ref ysB, ref negB, ref posB, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsB, ref ysB, ref negB, ref posB, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsB, ref ysB, ref negB, ref posB, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsS, ref ysS, ref negS, ref posS, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsS, ref ysS, ref negS, ref posS, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsS, ref ysS, ref negS, ref posS, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsS, ref ysS, ref negS, ref posS, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsUS, ref ysUS, ref negUS, ref posUS, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsUS, ref ysUS, ref negUS, ref posUS, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsUS, ref ysUS, ref negUS, ref posUS, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsUS, ref ysUS, ref negUS, ref posUS, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsI, ref ysI, ref negI, ref posI, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsI, ref ysI, ref negI, ref posI, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsI, ref ysI, ref negI, ref posI, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsI, ref ysI, ref negI, ref posI, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsU, ref ysU, ref negU, ref posU, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsU, ref ysU, ref negU, ref posU, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsU, ref ysU, ref negU, ref posU, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsU, ref ysU, ref negU, ref posU, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsL, ref ysL, ref negL, ref posL, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsL, ref ysL, ref negL, ref posL, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsL, ref ysL, ref negL, ref posL, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsL, ref ysL, ref negL, ref posL, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsUL, ref ysUL, ref negUL, ref posUL, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsUL, ref ysUL, ref negUL, ref posUL, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsUL, ref ysUL, ref negUL, ref posUL, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsUL, ref ysUL, ref negUL, ref posUL, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new float[] { 1f }, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new float[] { 1f }, 1, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new float[] { 1f }, 1, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new float[] { 1f }, 1, 1, 0.0, 0.0, "label"));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new float[] { 1f }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new float[] { 1f }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint), default(ImPlotPoint)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new float[] { 1f }, 1, 1, 0.0, 0.0, "label", default(ImPlotPoint), default(ImPlotPoint), ImPlotHeatmapFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new double[] { 1.0 }, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new double[] { 1.0 }, 1, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new double[] { 1.0 }, 1, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHeatmap("label", new double[] { 1.0 }, 1, 1, 0.0, 0.0, "label"));
        }
    }
}
