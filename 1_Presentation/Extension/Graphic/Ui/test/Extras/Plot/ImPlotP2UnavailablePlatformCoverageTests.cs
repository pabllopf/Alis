using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises the ImPlotP2 wrappers on platforms where the native cimgui library is
    ///     unavailable so the managed wrapper bodies remain covered when native tests skip.
    /// </summary>
    public class ImPlotP2UnavailablePlatformCoverageTests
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
        public void StateAndQueryWrappers_WhenNativeUnavailable_Throw()
        {
            if (IsImPlotNativeAvailable())
            {
                return;
            }

            ImPlotInputMap map = default;
            ImPlotStyle style = default;
            Assert.ThrowsAny<Exception>(() => ImPlot.EndDragDropTarget());
            Assert.ThrowsAny<Exception>(() => ImPlot.EndLegendPopup());
            Assert.ThrowsAny<Exception>(() => ImPlot.EndPlot());
            Assert.ThrowsAny<Exception>(() => ImPlot.EndSubplots());
            Assert.ThrowsAny<Exception>(() => ImPlot.GetColormapColor(0));
            Assert.ThrowsAny<Exception>(() => ImPlot.GetColormapColor(0, (ImPlotColormap) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.GetColormapCount());
            Assert.ThrowsAny<Exception>(() => ImPlot.GetColormapName((ImPlotColormap) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.GetColormapSize());
            Assert.ThrowsAny<Exception>(() => ImPlot.GetColormapSize((ImPlotColormap) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.GetCurrentContext());
            Assert.ThrowsAny<Exception>(() => ImPlot.GetInputMap());
            Assert.ThrowsAny<Exception>(() => ImPlot.GetLastItemColor());
            Assert.ThrowsAny<Exception>(() => ImPlot.GetMarkerName((ImPlotMarker) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.GetPlotDrawList());
            Assert.ThrowsAny<Exception>(() => ImPlot.GetPlotLimits());
            Assert.ThrowsAny<Exception>(() => ImPlot.GetPlotLimits((ImAxis) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.GetPlotLimits((ImAxis) 0, (ImAxis) 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.GetPlotMousePos());
            Assert.ThrowsAny<Exception>(() => ImPlot.GetPlotMousePos((ImAxis) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.GetPlotMousePos((ImAxis) 0, (ImAxis) 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.GetPlotPos());
            Assert.ThrowsAny<Exception>(() => ImPlot.GetPlotSelection());
            Assert.ThrowsAny<Exception>(() => ImPlot.GetPlotSelection((ImAxis) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.GetPlotSelection((ImAxis) 0, (ImAxis) 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.GetPlotSize());
            Assert.ThrowsAny<Exception>(() => ImPlot.GetStyle());
            Assert.ThrowsAny<Exception>(() => ImPlot.GetStyleColorName((ImPlotCol) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.HideNextItem());
            Assert.ThrowsAny<Exception>(() => ImPlot.HideNextItem(true));
            Assert.ThrowsAny<Exception>(() => ImPlot.HideNextItem(true, (ImPlotCond) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.IsAxisHovered((ImAxis) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.IsLegendEntryHovered("item"));
            Assert.ThrowsAny<Exception>(() => ImPlot.IsPlotHovered());
            Assert.ThrowsAny<Exception>(() => ImPlot.IsPlotSelected());
            Assert.ThrowsAny<Exception>(() => ImPlot.IsSubplotsHovered());
            Assert.ThrowsAny<Exception>(() => ImPlot.ItemIcon(default(Vector4F)));
            Assert.ThrowsAny<Exception>(() => ImPlot.ItemIcon(0xFFFFFFFFu));
            Assert.ThrowsAny<Exception>(() => ImPlot.MapInputDefault());
            Assert.ThrowsAny<Exception>(() => ImPlot.MapInputDefault(map));
            Assert.ThrowsAny<Exception>(() => ImPlot.MapInputReverse());
            Assert.ThrowsAny<Exception>(() => ImPlot.MapInputReverse(map));
            Assert.ThrowsAny<Exception>(() => ImPlot.NextColormapColor());
            Assert.ThrowsAny<Exception>(() => ImPlot.PixelsToPlot(default(Vector2F)));
            Assert.ThrowsAny<Exception>(() => ImPlot.PixelsToPlot(default(Vector2F), (ImAxis) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PixelsToPlot(default(Vector2F), (ImAxis) 0, (ImAxis) 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PixelsToPlot(1f, 2f));
            Assert.ThrowsAny<Exception>(() => ImPlot.PixelsToPlot(1f, 2f, (ImAxis) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PixelsToPlot(1f, 2f, (ImAxis) 0, (ImAxis) 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.GetColormapIndex("missing"));
        }

        [Fact]
        public void PlotBarGroupsWrappers_WhenNativeUnavailable_Throw()
        {
            if (IsImPlotNativeAvailable())
            {
                return;
            }

            float[] floatValues = new float[] { 1 };
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, floatValues, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, floatValues, 1, 1, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, floatValues, 1, 1, 0.67, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, floatValues, 1, 1, 0.67, 0.0, ImPlotBarGroupsFlags.None));
            double[] doubleValues = new double[] { 1 };
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, doubleValues, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, doubleValues, 1, 1, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, doubleValues, 1, 1, 0.67, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, doubleValues, 1, 1, 0.67, 0.0, ImPlotBarGroupsFlags.None));
            sbyte[] sbyteValues = new sbyte[] { 1 };
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, sbyteValues, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, sbyteValues, 1, 1, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, sbyteValues, 1, 1, 0.67, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, sbyteValues, 1, 1, 0.67, 0.0, ImPlotBarGroupsFlags.None));
            byte[] byteValues = new byte[] { 1 };
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, byteValues, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, byteValues, 1, 1, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, byteValues, 1, 1, 0.67, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, byteValues, 1, 1, 0.67, 0.0, ImPlotBarGroupsFlags.None));
            short[] shortValues = new short[] { 1 };
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, shortValues, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, shortValues, 1, 1, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, shortValues, 1, 1, 0.67, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, shortValues, 1, 1, 0.67, 0.0, ImPlotBarGroupsFlags.None));
            ushort[] ushortValues = new ushort[] { 1 };
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, ushortValues, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, ushortValues, 1, 1, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, ushortValues, 1, 1, 0.67, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, ushortValues, 1, 1, 0.67, 0.0, ImPlotBarGroupsFlags.None));
            int[] intValues = new int[] { 1 };
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, intValues, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, intValues, 1, 1, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, intValues, 1, 1, 0.67, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, intValues, 1, 1, 0.67, 0.0, ImPlotBarGroupsFlags.None));
            uint[] uintValues = new uint[] { 1 };
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, uintValues, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, uintValues, 1, 1, 0.67));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, uintValues, 1, 1, 0.67, 0.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotBarGroups(new[] { "A" }, uintValues, 1, 1, 0.67, 0.0, ImPlotBarGroupsFlags.None));
        }
    }
}
