using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises every ImPlotP3 PlotErrorBars overload on platforms where the native cimgui
    ///     library is unavailable so the managed call sites remain covered.
    /// </summary>
    public class ImPlotP3UnavailablePlatformCoverageTests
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
            float errF = 0;
            double xsD = 0;
            double ysD = 0;
            double errD = 0;
            sbyte xsSB = 0;
            sbyte ysSB = 0;
            sbyte errSB = 0;
            byte xsB = 0;
            byte ysB = 0;
            byte errB = 0;
            short xsS = 0;
            short ysS = 0;
            short errS = 0;
            ushort xsUS = 0;
            ushort ysUS = 0;
            ushort errUS = 0;
            int xsI = 0;
            int ysI = 0;
            int errI = 0;
            uint xsU = 0;
            uint ysU = 0;
            uint errU = 0;
            long xsL = 0;
            long ysL = 0;
            long errL = 0;
            ulong xsUL = 0;
            ulong ysUL = 0;
            ulong errUL = 0;
            float negF = 0;
            float posF = 0;
            double negD = 0;
            double posD = 0;
            sbyte negSB = 0;
            sbyte posSB = 0;
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsF, ref ysF, ref errF, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsF, ref ysF, ref errF, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsD, ref ysD, ref errD, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsD, ref ysD, ref errD, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsD, ref ysD, ref errD, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsD, ref ysD, ref errD, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsSB, ref ysSB, ref errSB, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsSB, ref ysSB, ref errSB, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsSB, ref ysSB, ref errSB, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsSB, ref ysSB, ref errSB, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsB, ref ysB, ref errB, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsB, ref ysB, ref errB, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsB, ref ysB, ref errB, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsB, ref ysB, ref errB, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsS, ref ysS, ref errS, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsS, ref ysS, ref errS, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsS, ref ysS, ref errS, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsS, ref ysS, ref errS, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsUS, ref ysUS, ref errUS, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsUS, ref ysUS, ref errUS, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsUS, ref ysUS, ref errUS, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsUS, ref ysUS, ref errUS, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsI, ref ysI, ref errI, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsI, ref ysI, ref errI, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsI, ref ysI, ref errI, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsI, ref ysI, ref errI, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsU, ref ysU, ref errU, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsU, ref ysU, ref errU, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsU, ref ysU, ref errU, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsU, ref ysU, ref errU, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsL, ref ysL, ref errL, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsL, ref ysL, ref errL, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsL, ref ysL, ref errL, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsL, ref ysL, ref errL, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsUL, ref ysUL, ref errUL, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsUL, ref ysUL, ref errUL, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsUL, ref ysUL, ref errUL, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsUL, ref ysUL, ref errUL, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsF, ref ysF, ref negF, ref posF, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsF, ref ysF, ref negF, ref posF, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsF, ref ysF, ref negF, ref posF, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsF, ref ysF, ref negF, ref posF, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsD, ref ysD, ref negD, ref posD, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsD, ref ysD, ref negD, ref posD, 1, ImPlotErrorBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsD, ref ysD, ref negD, ref posD, 1, ImPlotErrorBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsD, ref ysD, ref negD, ref posD, 1, ImPlotErrorBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsSB, ref ysSB, ref negSB, ref posSB, 1));
        }
    }
}
