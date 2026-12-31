using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises every ImPlotP17 PlotBars and PlotBarsG and PlotDigital and PlotDigitalG and PlotDummy and PlotErrorBars overload on platforms where the native cimgui
    ///     library is unavailable so the managed call sites remain covered.
    /// </summary>
    public class ImPlotP17UnavailablePlatformCoverageTests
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

            long xsL = 0;
            long ysL = 0;
            ulong xsUL = 0;
            ulong ysUL = 0;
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
            float errF = 0;
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsL, ref ysL, 1, 0.0, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsUL, ref ysUL, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsUL, ref ysUL, 1, 0.0, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsUL, ref ysUL, 1, 0.0, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref xsUL, ref ysUL, 1, 0.0, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarsG("label", IntPtr.Zero, IntPtr.Zero, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarsG("label", IntPtr.Zero, IntPtr.Zero, 1, 0.0, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsF, ref ysF, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsF, ref ysF, 1, ImPlotDigitalFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsF, ref ysF, 1, ImPlotDigitalFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsF, ref ysF, 1, ImPlotDigitalFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsD, ref ysD, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsD, ref ysD, 1, ImPlotDigitalFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsD, ref ysD, 1, ImPlotDigitalFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsD, ref ysD, 1, ImPlotDigitalFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsSB, ref ysSB, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsSB, ref ysSB, 1, ImPlotDigitalFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsSB, ref ysSB, 1, ImPlotDigitalFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsSB, ref ysSB, 1, ImPlotDigitalFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsB, ref ysB, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsB, ref ysB, 1, ImPlotDigitalFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsB, ref ysB, 1, ImPlotDigitalFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsB, ref ysB, 1, ImPlotDigitalFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsS, ref ysS, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsS, ref ysS, 1, ImPlotDigitalFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsS, ref ysS, 1, ImPlotDigitalFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsS, ref ysS, 1, ImPlotDigitalFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsUS, ref ysUS, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsUS, ref ysUS, 1, ImPlotDigitalFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsUS, ref ysUS, 1, ImPlotDigitalFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsUS, ref ysUS, 1, ImPlotDigitalFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsI, ref ysI, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsI, ref ysI, 1, ImPlotDigitalFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsI, ref ysI, 1, ImPlotDigitalFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsI, ref ysI, 1, ImPlotDigitalFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsU, ref ysU, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsU, ref ysU, 1, ImPlotDigitalFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsU, ref ysU, 1, ImPlotDigitalFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsU, ref ysU, 1, ImPlotDigitalFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsL, ref ysL, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsL, ref ysL, 1, ImPlotDigitalFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsL, ref ysL, 1, ImPlotDigitalFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsL, ref ysL, 1, ImPlotDigitalFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsUL, ref ysUL, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsUL, ref ysUL, 1, ImPlotDigitalFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsUL, ref ysUL, 1, ImPlotDigitalFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigital("label", ref xsUL, ref ysUL, 1, ImPlotDigitalFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigitalG("label", IntPtr.Zero, IntPtr.Zero, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDigitalG("label", IntPtr.Zero, IntPtr.Zero, 1, ImPlotDigitalFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDummy("label"));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotDummy("label", ImPlotDummyFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsF, ref ysF, ref errF, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotErrorBars("label", ref xsF, ref ysF, ref errF, 1, ImPlotErrorBarsFlags.None));
        }
    }
}
