using System;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises the ImPlotP15 bar-group and bar wrappers on platforms where the native
    ///     cimgui library is unavailable so the managed call sites remain covered.
    /// </summary>
    public class ImPlotP15UnavailablePlatformCoverageTests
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
        public void PlotBarGroupsAndBarsWrappers_WhenNativeUnavailable_Throw()
        {
            if (IsImPlotNativeAvailable())
            {
                return;
            }

            float[] fValues = new float[] { 1f };
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, new uint[] { 1 }, 1, 1, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, new uint[] { 1 }, 1, 1, 0.67, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, new uint[] { 1 }, 1, 1, 0.67, 0.67, ImPlotBarGroupsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, new long[] { 1 }, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, new long[] { 1 }, 1, 1, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, new long[] { 1 }, 1, 1, 0.67, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, new long[] { 1 }, 1, 1, 0.67, 0.67, ImPlotBarGroupsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, new ulong[] { 1 }, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, new ulong[] { 1 }, 1, 1, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, new ulong[] { 1 }, 1, 1, 0.67, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, new ulong[] { 1 }, 1, 1, 0.67, 0.67, ImPlotBarGroupsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref fValues, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref fValues, 1, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref fValues, 1, 0.67, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new float[] { 1f }, 1, 0.67, 0.67, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref fValues, 1, 0.67, 0.67, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", ref fValues, 1, 0.67, 0.67, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new double[] { 1.0 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new double[] { 1.0 }, 1, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new double[] { 1.0 }, 1, 0.67, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new double[] { 1.0 }, 1, 0.67, 0.67, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new double[] { 1.0 }, 1, 0.67, 0.67, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new double[] { 1.0 }, 1, 0.67, 0.67, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new sbyte[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new sbyte[] { 1 }, 1, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new sbyte[] { 1 }, 1, 0.67, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new sbyte[] { 1 }, 1, 0.67, 0.67, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new sbyte[] { 1 }, 1, 0.67, 0.67, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new sbyte[] { 1 }, 1, 0.67, 0.67, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new byte[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new byte[] { 1 }, 1, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new byte[] { 1 }, 1, 0.67, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new byte[] { 1 }, 1, 0.67, 0.67, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new byte[] { 1 }, 1, 0.67, 0.67, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new byte[] { 1 }, 1, 0.67, 0.67, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new short[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new short[] { 1 }, 1, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new short[] { 1 }, 1, 0.67, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new short[] { 1 }, 1, 0.67, 0.67, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new short[] { 1 }, 1, 0.67, 0.67, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new short[] { 1 }, 1, 0.67, 0.67, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new ushort[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new ushort[] { 1 }, 1, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new ushort[] { 1 }, 1, 0.67, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new ushort[] { 1 }, 1, 0.67, 0.67, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new ushort[] { 1 }, 1, 0.67, 0.67, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new ushort[] { 1 }, 1, 0.67, 0.67, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new int[] { 1 }, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new int[] { 1 }, 1, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new int[] { 1 }, 1, 0.67, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new int[] { 1 }, 1, 0.67, 0.67, ImPlotBarsFlags.None));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new int[] { 1 }, 1, 0.67, 0.67, ImPlotBarsFlags.None, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new int[] { 1 }, 1, 0.67, 0.67, ImPlotBarsFlags.None, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBars("label", new uint[] { 1 }, 1));
        }
    }
}
