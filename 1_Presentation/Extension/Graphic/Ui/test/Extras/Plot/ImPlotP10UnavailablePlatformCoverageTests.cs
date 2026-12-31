using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises every ImPlotP10 scatter and shaded wrapper on platforms where the native
    ///     cimgui library is unavailable so the managed call sites remain covered.
    /// </summary>
    public class ImPlotP10UnavailablePlatformCoverageTests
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
        public void PlotScatterAndShadedWrappers_WhenNativeUnavailable_Throw()
        {
            if (IsImPlotNativeAvailable())
            {
                return;
            }

            short xsS = 0;
            short ysS = 0;
            ushort xsUS = 0;
            ushort ysUS = 0;
            uint xsU = 0;
            uint ysU = 0;
            long xsL = 0;
            long ysL = 0;
            ulong xsUL = 0;
            ulong ysUL = 0;
            int xsI = 0, ysI = 0;
            float xsF = 0;
            double xsD = 0, ysD = 0;
            float ysF = 0;
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsS, ref ysS, 1, ImPlotScatterFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsS, ref ysS, 1, ImPlotScatterFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsS, ref ysS, 1, ImPlotScatterFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsUS, ref ysUS, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsUS, ref ysUS, 1, ImPlotScatterFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsUS, ref ysUS, 1, ImPlotScatterFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsUS, ref ysUS, 1, ImPlotScatterFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsI, ref ysI, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsI, ref ysI, 1, ImPlotScatterFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsI, ref ysI, 1, ImPlotScatterFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsI, ref ysI, 1, ImPlotScatterFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsU, ref ysU, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsU, ref ysU, 1, ImPlotScatterFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsU, ref ysU, 1, ImPlotScatterFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsU, ref ysU, 1, ImPlotScatterFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsL, ref ysL, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsL, ref ysL, 1, ImPlotScatterFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsL, ref ysL, 1, ImPlotScatterFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsL, ref ysL, 1, ImPlotScatterFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsUL, ref ysUL, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsUL, ref ysUL, 1, ImPlotScatterFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsUL, ref ysUL, 1, ImPlotScatterFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatter("label", ref xsUL, ref ysUL, 1, ImPlotScatterFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatterG("label", IntPtr.Zero, IntPtr.Zero, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotScatterG("label", IntPtr.Zero, IntPtr.Zero, 1, ImPlotScatterFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new float[] { 1f }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new float[] { 1f }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new float[] { 1f }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new float[] { 1f }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new float[] { 1f }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new float[] { 1f }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new float[] { 1f }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new double[] { 1.0 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new double[] { 1.0 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new double[] { 1.0 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new double[] { 1.0 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new double[] { 1.0 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new double[] { 1.0 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new double[] { 1.0 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new sbyte[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new sbyte[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new sbyte[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new sbyte[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new sbyte[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new sbyte[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new sbyte[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new byte[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new byte[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new byte[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new byte[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new byte[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new byte[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new byte[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new short[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new short[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new short[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new short[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new short[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new short[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new short[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new ushort[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new ushort[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new ushort[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new ushort[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new ushort[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new ushort[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new ushort[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new int[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new int[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new int[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new int[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new int[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new int[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new int[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new uint[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new uint[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new uint[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new uint[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new uint[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new uint[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new uint[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new long[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new long[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new long[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new long[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new long[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new long[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new long[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new ulong[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new ulong[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new ulong[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new ulong[] { 1 }, 1, 0.0, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new ulong[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new ulong[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", new ulong[] { 1 }, 1, 0.0, 0.0, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsF, ref ysF, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsF, ref ysF, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsF, ref ysF, 1, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsF, ref ysF, 1, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsF, ref ysF, 1, 0.0, ImPlotShadedFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsD, ref ysD, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsD, ref ysD, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsD, ref ysD, 1, 0.0, ImPlotShadedFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsD, ref ysD, 1, 0.0, ImPlotShadedFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotShaded("label", ref xsD, ref ysD, 1, 0.0, ImPlotShadedFlags.None, 1, 1));
        }
    }
}
