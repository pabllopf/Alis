using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises every ImPlotP16 PlotBars overload on platforms where the native cimgui
    ///     library is unavailable so the managed call sites remain covered.
    /// </summary>
    public class ImPlotP16UnavailablePlatformCoverageTests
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

            float xsF = 0;
            float ysF = 0;
            double xsD = 0;
            double ysD = 0;
            sbyte xsSB = 0;
            sbyte ysSB = 0;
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
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new uint[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new uint[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new uint[] { 1 }, 1, 0.0, 0.0, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new uint[] { 1 }, 1, 0.0, 0.0, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new uint[] { 1 }, 1, 0.0, 0.0, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new long[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new long[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new long[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new long[] { 1 }, 1, 0.0, 0.0, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new long[] { 1 }, 1, 0.0, 0.0, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new long[] { 1 }, 1, 0.0, 0.0, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new ulong[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new ulong[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new ulong[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new ulong[] { 1 }, 1, 0.0, 0.0, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new ulong[] { 1 }, 1, 0.0, 0.0, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new ulong[] { 1 }, 1, 0.0, 0.0, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsF, ref ysF, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsF, ref ysF, 1, 0.0, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsF, ref ysF, 1, 0.0, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsF, ref ysF, 1, 0.0, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsD, ref ysD, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsD, ref ysD, 1, 0.0, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsD, ref ysD, 1, 0.0, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsD, ref ysD, 1, 0.0, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsSB, ref ysSB, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsSB, ref ysSB, 1, 0.0, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsSB, ref ysSB, 1, 0.0, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsSB, ref ysSB, 1, 0.0, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsB, ref ysB, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsB, ref ysB, 1, 0.0, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsB, ref ysB, 1, 0.0, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsB, ref ysB, 1, 0.0, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsS, ref ysS, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsS, ref ysS, 1, 0.0, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsS, ref ysS, 1, 0.0, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsS, ref ysS, 1, 0.0, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsUS, ref ysUS, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsUS, ref ysUS, 1, 0.0, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsUS, ref ysUS, 1, 0.0, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsUS, ref ysUS, 1, 0.0, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsI, ref ysI, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsI, ref ysI, 1, 0.0, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsI, ref ysI, 1, 0.0, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsI, ref ysI, 1, 0.0, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsU, ref ysU, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsU, ref ysU, 1, 0.0, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsU, ref ysU, 1, 0.0, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsU, ref ysU, 1, 0.0, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsL, ref ysL, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsL, ref ysL, 1, 0.0, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsL, ref ysL, 1, 0.0, ImPlotBarsFlags.None, 1));
        }
    }
}
