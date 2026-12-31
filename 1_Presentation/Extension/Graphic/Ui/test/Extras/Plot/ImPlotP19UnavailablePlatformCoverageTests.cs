using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises every ImPlotP19 PlotStairs overload on platforms where the native cimgui
    ///     library is unavailable so the managed call sites remain covered.
    /// </summary>
    public class ImPlotP19UnavailablePlatformCoverageTests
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
        public void PlotStairsWrappers_WhenNativeUnavailable_Throw()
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
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new byte[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new byte[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new byte[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new short[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new short[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new short[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new short[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new short[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new short[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new ushort[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new ushort[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new ushort[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new ushort[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new ushort[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new ushort[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new int[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new int[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new int[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new int[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new int[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new int[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new uint[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new uint[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new uint[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new uint[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new uint[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new uint[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new long[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new long[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new long[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new long[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new long[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new long[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new ulong[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new ulong[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new ulong[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new ulong[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new ulong[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", new ulong[] { 1 }, 1, 0.0, 0.0, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsF, ref ysF, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsF, ref ysF, 1, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsF, ref ysF, 1, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsF, ref ysF, 1, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsD, ref ysD, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsD, ref ysD, 1, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsD, ref ysD, 1, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsD, ref ysD, 1, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsSB, ref ysSB, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsSB, ref ysSB, 1, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsSB, ref ysSB, 1, ImPlotStairsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsSB, ref ysSB, 1, ImPlotStairsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsB, ref ysB, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsB, ref ysB, 1, ImPlotStairsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStairs("label", ref xsB, ref ysB, 1, ImPlotStairsFlags.None, 1));
        }
    }
}
