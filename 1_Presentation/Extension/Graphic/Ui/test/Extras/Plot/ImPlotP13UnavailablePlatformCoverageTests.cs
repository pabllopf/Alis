using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises every ImPlotP13 PlotStairs and PlotStairsG and PlotStems overload on platforms where the native cimgui
    ///     library is unavailable so the managed call sites remain covered.
    /// </summary>
    public class ImPlotP13UnavailablePlatformCoverageTests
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
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsB, ref ysB, 1, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsS, ref ysS, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsS, ref ysS, 1, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsS, ref ysS, 1, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsS, ref ysS, 1, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsUS, ref ysUS, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsUS, ref ysUS, 1, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsUS, ref ysUS, 1, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsUS, ref ysUS, 1, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsI, ref ysI, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsI, ref ysI, 1, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsI, ref ysI, 1, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsI, ref ysI, 1, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsU, ref ysU, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsU, ref ysU, 1, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsU, ref ysU, 1, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsU, ref ysU, 1, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsL, ref ysL, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsL, ref ysL, 1, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsL, ref ysL, 1, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsL, ref ysL, 1, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsUL, ref ysUL, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsUL, ref ysUL, 1, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsUL, ref ysUL, 1, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsUL, ref ysUL, 1, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairsG("label", IntPtr.Zero, IntPtr.Zero, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairsG("label", IntPtr.Zero, IntPtr.Zero, 1, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new float[] { 1f }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new float[] { 1f }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new float[] { 1f }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new float[] { 1f }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new float[] { 1f }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new float[] { 1f }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new float[] { 1f }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new double[] { 1.0 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new double[] { 1.0 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new double[] { 1.0 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new double[] { 1.0 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new double[] { 1.0 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new double[] { 1.0 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new double[] { 1.0 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new sbyte[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new sbyte[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new sbyte[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new sbyte[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new sbyte[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new sbyte[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new sbyte[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new byte[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new byte[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new byte[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new byte[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new byte[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None));
        }
    }
}
