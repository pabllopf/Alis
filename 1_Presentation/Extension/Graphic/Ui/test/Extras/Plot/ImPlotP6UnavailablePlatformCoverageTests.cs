using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises every ImPlotP6 PlotInfLines and PlotLine overload on platforms where
    ///     the native cimgui library is unavailable so the managed call sites remain covered.
    /// </summary>
    public class ImPlotP6UnavailablePlatformCoverageTests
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
        public void PlotInfLinesAndLineWrappers_WhenNativeUnavailable_Throw()
        {
            if (IsImPlotNativeAvailable())
            {
                return;
            }


            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new byte[] { 1 }, 1, ImPlotInfLinesFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new short[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new short[] { 1 }, 1, ImPlotInfLinesFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new short[] { 1 }, 1, ImPlotInfLinesFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new short[] { 1 }, 1, ImPlotInfLinesFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new ushort[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new ushort[] { 1 }, 1, ImPlotInfLinesFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new ushort[] { 1 }, 1, ImPlotInfLinesFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new ushort[] { 1 }, 1, ImPlotInfLinesFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new int[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new int[] { 1 }, 1, ImPlotInfLinesFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new int[] { 1 }, 1, ImPlotInfLinesFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new int[] { 1 }, 1, ImPlotInfLinesFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new uint[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new uint[] { 1 }, 1, ImPlotInfLinesFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new uint[] { 1 }, 1, ImPlotInfLinesFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new uint[] { 1 }, 1, ImPlotInfLinesFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new long[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new long[] { 1 }, 1, ImPlotInfLinesFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new long[] { 1 }, 1, ImPlotInfLinesFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new long[] { 1 }, 1, ImPlotInfLinesFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new ulong[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new ulong[] { 1 }, 1, ImPlotInfLinesFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new ulong[] { 1 }, 1, ImPlotInfLinesFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotInfLines("label", new ulong[] { 1 }, 1, ImPlotInfLinesFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new float[] { 1f }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new float[] { 1f }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new float[] { 1f }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new float[] { 1f }, 1, 0.0, 0.0, ImPlotLineFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new float[] { 1f }, 1, 0.0, 0.0, ImPlotLineFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new float[] { 1f }, 1, 0.0, 0.0, ImPlotLineFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new double[] { 1.0 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new double[] { 1.0 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new double[] { 1.0 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new double[] { 1.0 }, 1, 0.0, 0.0, ImPlotLineFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new double[] { 1.0 }, 1, 0.0, 0.0, ImPlotLineFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new double[] { 1.0 }, 1, 0.0, 0.0, ImPlotLineFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new sbyte[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new sbyte[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new sbyte[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new sbyte[] { 1 }, 1, 0.0, 0.0, ImPlotLineFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new sbyte[] { 1 }, 1, 0.0, 0.0, ImPlotLineFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new sbyte[] { 1 }, 1, 0.0, 0.0, ImPlotLineFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new byte[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new byte[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new byte[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new byte[] { 1 }, 1, 0.0, 0.0, ImPlotLineFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new byte[] { 1 }, 1, 0.0, 0.0, ImPlotLineFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new byte[] { 1 }, 1, 0.0, 0.0, ImPlotLineFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new short[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new short[] { 1 }, 1, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new short[] { 1 }, 1, 0.0, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new short[] { 1 }, 1, 0.0, 0.0, ImPlotLineFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotLine("label", new short[] { 1 }, 1, 0.0, 0.0, ImPlotLineFlags.None, 1));
        }
    }
}
