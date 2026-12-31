using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises every ImPlotP14 PlotStems overload on platforms where the native cimgui
    ///     library is unavailable so the managed call sites remain covered.
    /// </summary>
    public class ImPlotP14UnavailablePlatformCoverageTests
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
        public void PlotStemsWrappers_WhenNativeUnavailable_Throw()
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
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new byte[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new byte[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new short[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new short[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new short[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new short[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new short[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new short[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new short[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new ushort[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new ushort[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new ushort[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new ushort[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new ushort[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new ushort[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new ushort[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new int[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new int[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new int[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new int[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new int[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new int[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new int[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new uint[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new uint[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new uint[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new uint[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new uint[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new uint[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new uint[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new long[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new long[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new long[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new long[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new long[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new long[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new long[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new ulong[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new ulong[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new ulong[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new ulong[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new ulong[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new ulong[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", new ulong[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotStemsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsF, ref ysF, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsF, ref ysF, 1, 0.0, ImPlotStemsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsF, ref ysF, 1, 0.0, ImPlotStemsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsF, ref ysF, 1, 0.0, ImPlotStemsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsD, ref ysD, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsD, ref ysD, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsD, ref ysD, 1, 0.0, ImPlotStemsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsD, ref ysD, 1, 0.0, ImPlotStemsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsD, ref ysD, 1, 0.0, ImPlotStemsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsSB, ref ysSB, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsSB, ref ysSB, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsSB, ref ysSB, 1, 0.0, ImPlotStemsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsSB, ref ysSB, 1, 0.0, ImPlotStemsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsSB, ref ysSB, 1, 0.0, ImPlotStemsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsB, ref ysB, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsB, ref ysB, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsB, ref ysB, 1, 0.0, ImPlotStemsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsB, ref ysB, 1, 0.0, ImPlotStemsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsB, ref ysB, 1, 0.0, ImPlotStemsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsS, ref ysS, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsS, ref ysS, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsS, ref ysS, 1, 0.0, ImPlotStemsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsS, ref ysS, 1, 0.0, ImPlotStemsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsS, ref ysS, 1, 0.0, ImPlotStemsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsUS, ref ysUS, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotStems("label", ref xsUS, ref ysUS, 1, 0.0));
        }
    }
}
