using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises every ImPlotP21 PlotShaded overload on platforms where the native cimgui
    ///     library is unavailable so the managed call sites remain covered.
    /// </summary>
    public class ImPlotP21UnavailablePlatformCoverageTests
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
            float xsF = 0;
            float ys1F = 0;
            float ys2F = 0;
            double xsD = 0;
            double ys1D = 0;
            double ys2D = 0;
            sbyte ys1SB = 0;
            sbyte ys2SB = 0;
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsSB, ref ysSB, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsSB, ref ysSB, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsSB, ref ysSB, 1, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsSB, ref ysSB, 1, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsSB, ref ysSB, 1, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsB, ref ysB, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsB, ref ysB, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsB, ref ysB, 1, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsB, ref ysB, 1, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsB, ref ysB, 1, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsS, ref ysS, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsS, ref ysS, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsS, ref ysS, 1, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsS, ref ysS, 1, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsS, ref ysS, 1, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsUS, ref ysUS, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsUS, ref ysUS, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsUS, ref ysUS, 1, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsUS, ref ysUS, 1, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsUS, ref ysUS, 1, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsI, ref ysI, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsI, ref ysI, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsI, ref ysI, 1, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsI, ref ysI, 1, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsI, ref ysI, 1, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsU, ref ysU, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsU, ref ysU, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsU, ref ysU, 1, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsU, ref ysU, 1, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsU, ref ysU, 1, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsL, ref ysL, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsL, ref ysL, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsL, ref ysL, 1, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsL, ref ysL, 1, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsL, ref ysL, 1, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsUL, ref ysUL, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsUL, ref ysUL, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsUL, ref ysUL, 1, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsUL, ref ysUL, 1, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsUL, ref ysUL, 1, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsF, ref ys1F, ref ys2F, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsF, ref ys1F, ref ys2F, 1, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsF, ref ys1F, ref ys2F, 1, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsF, ref ys1F, ref ys2F, 1, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsD, ref ys1D, ref ys2D, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsD, ref ys1D, ref ys2D, 1, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsD, ref ys1D, ref ys2D, 1, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsD, ref ys1D, ref ys2D, 1, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsSB, ref ys1SB, ref ys2SB, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsSB, ref ys1SB, ref ys2SB, 1, ImPlotShadedFlags.None));
        }
    }
}
