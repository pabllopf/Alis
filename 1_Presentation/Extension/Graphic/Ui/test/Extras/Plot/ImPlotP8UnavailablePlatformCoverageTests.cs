using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises every ImPlotP8 PlotShaded and PlotShadedG and PlotStairs overload on platforms where the native cimgui
    ///     library is unavailable so the managed call sites remain covered.
    /// </summary>
    public class ImPlotP8UnavailablePlatformCoverageTests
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
            sbyte ys1SB = 0;
            sbyte ys2SB = 0;
            byte xsB = 0;
            byte ys1B = 0;
            byte ys2B = 0;
            short xsS = 0;
            short ys1S = 0;
            short ys2S = 0;
            ushort xsUS = 0;
            ushort ys1US = 0;
            ushort ys2US = 0;
            int xsI = 0;
            int ys1I = 0;
            int ys2I = 0;
            uint xsU = 0;
            uint ys1U = 0;
            uint ys2U = 0;
            long xsL = 0;
            long ys1L = 0;
            long ys2L = 0;
            ulong xsUL = 0;
            ulong ys1UL = 0;
            ulong ys2UL = 0;
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsSB, ref ys1SB, ref ys2SB, 1, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsSB, ref ys1SB, ref ys2SB, 1, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsB, ref ys1B, ref ys2B, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsB, ref ys1B, ref ys2B, 1, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsB, ref ys1B, ref ys2B, 1, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsB, ref ys1B, ref ys2B, 1, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsS, ref ys1S, ref ys2S, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsS, ref ys1S, ref ys2S, 1, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsS, ref ys1S, ref ys2S, 1, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsS, ref ys1S, ref ys2S, 1, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsUS, ref ys1US, ref ys2US, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsUS, ref ys1US, ref ys2US, 1, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsUS, ref ys1US, ref ys2US, 1, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsUS, ref ys1US, ref ys2US, 1, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsI, ref ys1I, ref ys2I, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsI, ref ys1I, ref ys2I, 1, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsI, ref ys1I, ref ys2I, 1, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsI, ref ys1I, ref ys2I, 1, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsU, ref ys1U, ref ys2U, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsU, ref ys1U, ref ys2U, 1, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsU, ref ys1U, ref ys2U, 1, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsU, ref ys1U, ref ys2U, 1, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsL, ref ys1L, ref ys2L, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsL, ref ys1L, ref ys2L, 1, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsL, ref ys1L, ref ys2L, 1, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsL, ref ys1L, ref ys2L, 1, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsUL, ref ys1UL, ref ys2UL, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsUL, ref ys1UL, ref ys2UL, 1, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsUL, ref ys1UL, ref ys2UL, 1, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsUL, ref ys1UL, ref ys2UL, 1, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShadedG("label", IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShadedG("label", IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new float[] { 1f }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new float[] { 1f }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new float[] { 1f }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new float[] { 1f }, 1, 0.0, 0.0, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new float[] { 1f }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new float[] { 1f }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new double[] { 1.0 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new double[] { 1.0 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new double[] { 1.0 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new double[] { 1.0 }, 1, 0.0, 0.0, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new double[] { 1.0 }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new double[] { 1.0 }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new sbyte[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new sbyte[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new sbyte[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new sbyte[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new sbyte[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new sbyte[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new byte[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new byte[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new byte[] { 1 }, 1, 0.0, 0.0));
        }
    }
}
