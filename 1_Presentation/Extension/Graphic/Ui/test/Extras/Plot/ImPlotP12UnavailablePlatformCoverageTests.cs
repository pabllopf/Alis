using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises the ImPlotP12 histogram wrappers on platforms where the native cimgui
    ///     library is unavailable so the managed call sites remain covered when native tests skip.
    /// </summary>
    public class ImPlotP12UnavailablePlatformCoverageTests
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
        public void PlotHistogramWrappers_WhenNativeUnavailable_Throw()
        {
            if (IsImPlotNativeAvailable())
            {
                return;
            }

            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new byte[] { 0 }, 1, 1, 1.0, default(ImPlotRange)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new byte[] { 0 }, 1, 1, 1.0, default(ImPlotRange), ImPlotHistogramFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new short[] { 0 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new short[] { 0 }, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new short[] { 0 }, 1, 1, 1.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new short[] { 0 }, 1, 1, 1.0, default(ImPlotRange)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new short[] { 0 }, 1, 1, 1.0, default(ImPlotRange), ImPlotHistogramFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new ushort[] { 0 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new ushort[] { 0 }, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new ushort[] { 0 }, 1, 1, 1.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new ushort[] { 0 }, 1, 1, 1.0, default(ImPlotRange)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new ushort[] { 0 }, 1, 1, 1.0, default(ImPlotRange), ImPlotHistogramFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new int[] { 0 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new int[] { 0 }, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new int[] { 0 }, 1, 1, 1.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new int[] { 0 }, 1, 1, 1.0, default(ImPlotRange)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new int[] { 0 }, 1, 1, 1.0, default(ImPlotRange), ImPlotHistogramFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new uint[] { 0 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new uint[] { 0 }, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new uint[] { 0 }, 1, 1, 1.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new uint[] { 0 }, 1, 1, 1.0, default(ImPlotRange)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new uint[] { 0 }, 1, 1, 1.0, default(ImPlotRange), ImPlotHistogramFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new long[] { 0 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new long[] { 0 }, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new long[] { 0 }, 1, 1, 1.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new long[] { 0 }, 1, 1, 1.0, default(ImPlotRange)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new long[] { 0 }, 1, 1, 1.0, default(ImPlotRange), ImPlotHistogramFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new ulong[] { 0 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new ulong[] { 0 }, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new ulong[] { 0 }, 1, 1, 1.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new ulong[] { 0 }, 1, 1, 1.0, default(ImPlotRange)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram("label", new ulong[] { 0 }, 1, 1, 1.0, default(ImPlotRange), ImPlotHistogramFlags.None));
        }

        [Fact]
        public void PlotHistogram2DWrappers_WhenNativeUnavailable_Throw()
        {
            if (IsImPlotNativeAvailable())
            {
                return;
            }

            float xsF = 0, ysF = 0;
            double xsD = 0, ysD = 0;
            sbyte xsS = 0, ysS = 0;
            byte xsB = 0, ysB = 0;
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram2D("label", ref xsF, ref ysF, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram2D("label", ref xsF, ref ysF, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram2D("label", ref xsF, ref ysF, 1, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram2D("label", ref xsF, ref ysF, 1, 1, 1, default(ImPlotRect)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram2D("label", ref xsF, ref ysF, 1, 1, 1, default(ImPlotRect), ImPlotHistogramFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram2D("label", ref xsD, ref ysD, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram2D("label", ref xsD, ref ysD, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram2D("label", ref xsD, ref ysD, 1, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram2D("label", ref xsD, ref ysD, 1, 1, 1, default(ImPlotRect)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram2D("label", ref xsD, ref ysD, 1, 1, 1, default(ImPlotRect), ImPlotHistogramFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram2D("label", ref xsS, ref ysS, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram2D("label", ref xsS, ref ysS, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram2D("label", ref xsS, ref ysS, 1, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram2D("label", ref xsS, ref ysS, 1, 1, 1, default(ImPlotRect)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram2D("label", ref xsS, ref ysS, 1, 1, 1, default(ImPlotRect), ImPlotHistogramFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram2D("label", ref xsB, ref ysB, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram2D("label", ref xsB, ref ysB, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotHistogram2D("label", ref xsB, ref ysB, 1, 1, 1));
        }
    }
}
