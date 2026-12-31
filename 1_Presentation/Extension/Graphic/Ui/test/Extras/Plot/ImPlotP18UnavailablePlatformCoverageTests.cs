using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises every ImPlotP18 PlotHistogram2D, PlotImage and PlotInfLines overload on
    ///     platforms where the native cimgui library is unavailable so the managed call sites
    ///     remain covered.
    /// </summary>
    public class ImPlotP18UnavailablePlatformCoverageTests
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

            byte xsB = 0;
            byte ysB = 0;
            short xsS = 0;
            short ysS = 0;
            ushort xsUS = 0;
            ushort ysUS = 0;
            int xsI = 0;
            int ysI = 0;
            uint xsU = 0;
            uint ysU = 0;
            long xsL = 0;
            long ysL = 0;
            ulong xsUL = 0;
            ulong ysUL = 0;
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsB, ref ysB, 1, 1, 1, default(ImPlotRect)); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsB, ref ysB, 1, 1, 1, default(ImPlotRect), ImPlotHistogramFlags.None); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsS, ref ysS, 1); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsS, ref ysS, 1, 1); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsS, ref ysS, 1, 1, 1); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsS, ref ysS, 1, 1, 1, default(ImPlotRect)); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsS, ref ysS, 1, 1, 1, default(ImPlotRect), ImPlotHistogramFlags.None); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsUS, ref ysUS, 1); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsUS, ref ysUS, 1, 1); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsUS, ref ysUS, 1, 1, 1); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsUS, ref ysUS, 1, 1, 1, default(ImPlotRect)); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsUS, ref ysUS, 1, 1, 1, default(ImPlotRect), ImPlotHistogramFlags.None); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsI, ref ysI, 1); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsI, ref ysI, 1, 1); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsI, ref ysI, 1, 1, 1); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsI, ref ysI, 1, 1, 1, default(ImPlotRect)); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsI, ref ysI, 1, 1, 1, default(ImPlotRect), ImPlotHistogramFlags.None); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsU, ref ysU, 1); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsU, ref ysU, 1, 1); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsU, ref ysU, 1, 1, 1); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsU, ref ysU, 1, 1, 1, default(ImPlotRect)); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsU, ref ysU, 1, 1, 1, default(ImPlotRect), ImPlotHistogramFlags.None); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsL, ref ysL, 1); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsL, ref ysL, 1, 1); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsL, ref ysL, 1, 1, 1); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsL, ref ysL, 1, 1, 1, default(ImPlotRect)); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsL, ref ysL, 1, 1, 1, default(ImPlotRect), ImPlotHistogramFlags.None); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsUL, ref ysUL, 1); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsUL, ref ysUL, 1, 1); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsUL, ref ysUL, 1, 1, 1); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsUL, ref ysUL, 1, 1, 1, default(ImPlotRect)); });
            Assert.ThrowsAny<Exception>(() => { _ = ImPlot.PlotHistogram2D("label", ref xsUL, ref ysUL, 1, 1, 1, default(ImPlotRect), ImPlotHistogramFlags.None); });
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotImage("label", IntPtr.Zero, default(ImPlotPoint), default(ImPlotPoint)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotImage("label", IntPtr.Zero, default(ImPlotPoint), default(ImPlotPoint), new Vector2F(0, 0)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotImage("label", IntPtr.Zero, default(ImPlotPoint), default(ImPlotPoint), new Vector2F(0, 0), new Vector2F(0, 0)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotImage("label", IntPtr.Zero, default(ImPlotPoint), default(ImPlotPoint), new Vector2F(0, 0), new Vector2F(0, 0), new Vector4F(1, 1, 1, 1)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotImage("label", IntPtr.Zero, default(ImPlotPoint), default(ImPlotPoint), new Vector2F(0, 0), new Vector2F(0, 0), new Vector4F(1, 1, 1, 1), ImPlotImageFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new float[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new float[] { 1 }, 1, ImPlotInfLinesFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new float[] { 1 }, 1, ImPlotInfLinesFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new float[] { 1 }, 1, ImPlotInfLinesFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new double[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new double[] { 1 }, 1, ImPlotInfLinesFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new double[] { 1 }, 1, ImPlotInfLinesFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new double[] { 1 }, 1, ImPlotInfLinesFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new sbyte[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new sbyte[] { 1 }, 1, ImPlotInfLinesFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new sbyte[] { 1 }, 1, ImPlotInfLinesFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new sbyte[] { 1 }, 1, ImPlotInfLinesFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new byte[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new byte[] { 1 }, 1, ImPlotInfLinesFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new byte[] { 1 }, 1, ImPlotInfLinesFlags.None, 1));
        }
    }
}
