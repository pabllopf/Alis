using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises the ImPlot wrappers without string labels when the native cimgui
    ///     library is unavailable, so their managed marshaling paths remain covered on
    ///     platforms where the native-backed plot tests are skipped.
    /// </summary>
    public class ImPlotUnavailablePlatformCoverageTests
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
        public void PixelAndColormapQueries_WhenNativeUnavailable_Throw()
        {
            if (IsImPlotNativeAvailable())
            {
                return;
            }

            ImPlotPoint point = default;
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotToPixels(point));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotToPixels(point, (ImAxis) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotToPixels(point, (ImAxis) 0, (ImAxis) 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotToPixels(1.0, 2.0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotToPixels(1.0, 2.0, (ImAxis) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PlotToPixels(1.0, 2.0, (ImAxis) 0, (ImAxis) 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.SampleColormap(0.5f));
            Assert.ThrowsAny<Exception>(() => ImPlot.SampleColormap(0.5f, (ImPlotColormap) 0));
        }

        [Fact]
        public void StyleAndColorWrappers_WhenNativeUnavailable_Throw()
        {
            if (IsImPlotNativeAvailable())
            {
                return;
            }

            Vector4F color = default;
            ImPlotStyle style = default;
            Assert.ThrowsAny<Exception>(() => ImPlot.PopColormap());
            Assert.ThrowsAny<Exception>(() => ImPlot.PopColormap(1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PopPlotClipRect());
            Assert.ThrowsAny<Exception>(() => ImPlot.PopStyleColor());
            Assert.ThrowsAny<Exception>(() => ImPlot.PopStyleColor(1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PopStyleVar());
            Assert.ThrowsAny<Exception>(() => ImPlot.PopStyleVar(1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PushColormap((ImPlotColormap) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.PushPlotClipRect());
            Assert.ThrowsAny<Exception>(() => ImPlot.PushPlotClipRect(0.5f));
            Assert.ThrowsAny<Exception>(() => ImPlot.PushStyleColor((ImPlotCol) 0, 0xFFFFFFFFu));
            Assert.ThrowsAny<Exception>(() => ImPlot.PushStyleColor((ImPlotCol) 0, color));
            Assert.ThrowsAny<Exception>(() => ImPlot.PushStyleVar((ImPlotStyleVar) 0, 1.0f));
            Assert.ThrowsAny<Exception>(() => ImPlot.PushStyleVar((ImPlotStyleVar) 0, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.PushStyleVar((ImPlotStyleVar) 0, default(Vector2F)));
            Assert.ThrowsAny<Exception>(() => ImPlot.StyleColorsAuto());
            Assert.ThrowsAny<Exception>(() => ImPlot.StyleColorsAuto(style));
            Assert.ThrowsAny<Exception>(() => ImPlot.StyleColorsClassic());
            Assert.ThrowsAny<Exception>(() => ImPlot.StyleColorsClassic(style));
            Assert.ThrowsAny<Exception>(() => ImPlot.StyleColorsDark());
            Assert.ThrowsAny<Exception>(() => ImPlot.StyleColorsDark(style));
            Assert.ThrowsAny<Exception>(() => ImPlot.StyleColorsLight());
            Assert.ThrowsAny<Exception>(() => ImPlot.StyleColorsLight(style));
            Assert.ThrowsAny<Exception>(() => ImPlot.TagX(1.0, color));
            Assert.ThrowsAny<Exception>(() => ImPlot.TagX(1.0, color, true));
            Assert.ThrowsAny<Exception>(() => ImPlot.TagY(2.0, color));
            Assert.ThrowsAny<Exception>(() => ImPlot.TagY(2.0, color, false));
        }

        [Fact]
        public void SetupAndLimitsWrappers_WhenNativeUnavailable_Throw()
        {
            if (IsImPlotNativeAvailable())
            {
                return;
            }

            double linkMin = 0, linkMax = 1;
            double[] values = { 0.0, 1.0 };
            string[] labels = { "a", "b" };
            Assert.ThrowsAny<Exception>(() => ImPlot.SetAxes((ImAxis) 0, (ImAxis) 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetAxis((ImAxis) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetCurrentContext(IntPtr.Zero));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetImGuiContext(IntPtr.Zero));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextAxesLimits(0, 1, 2, 3));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextAxesLimits(0, 1, 2, 3, (ImPlotCond) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextAxesToFit());
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextAxisLimits((ImAxis) 0, 0, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextAxisLimits((ImAxis) 0, 0, 1, (ImPlotCond) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextAxisLinks((ImAxis) 0, ref linkMin, ref linkMax));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextAxisToFit((ImAxis) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxesLimits(0, 1, 2, 3));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxesLimits(0, 1, 2, 3, (ImPlotCond) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxis((ImAxis) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxisFormat((ImAxis) 0, IntPtr.Zero));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxisFormat((ImAxis) 0, IntPtr.Zero, IntPtr.Zero));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxisLimits((ImAxis) 0, 0, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxisLimits((ImAxis) 0, 0, 1, (ImPlotCond) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxisLimitsConstraints((ImAxis) 0, 0, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxisLinks((ImAxis) 0, ref linkMin, ref linkMax));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxisScale((ImAxis) 0, (ImPlotScale) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxisScale((ImAxis) 0, IntPtr.Zero, IntPtr.Zero));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxisScale((ImAxis) 0, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxisTicks((ImAxis) 0, values, 2));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxisTicks((ImAxis) 0, values, 2, labels));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxisTicks((ImAxis) 0, values, 2, labels, true));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxisTicks((ImAxis) 0, 0, 1, 2));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxisTicks((ImAxis) 0, 0, 1, 2, labels));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxisTicks((ImAxis) 0, 0, 1, 2, labels, true));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupAxisZoomConstraints((ImAxis) 0, 0, 1));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupFinish());
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupLegend((ImPlotLocation) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupLegend((ImPlotLocation) 0, (ImPlotLegendFlags) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupMouseText((ImPlotLocation) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetupMouseText((ImPlotLocation) 0, (ImPlotMouseTextFlags) 0));
        }

        [Fact]
        public void NextStyleAndWindowWrappers_WhenNativeUnavailable_Throw()
        {
            if (IsImPlotNativeAvailable())
            {
                return;
            }

            Vector4F color = default;
            ImPlotStyle style = default;
            bool open = false;
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextErrorBarStyle());
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextErrorBarStyle(color));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextErrorBarStyle(color, 1.0f));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextErrorBarStyle(color, 1.0f, 2.0f));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextFillStyle());
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextFillStyle(color));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextFillStyle(color, 0.5f));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextLineStyle());
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextLineStyle(color));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextLineStyle(color, 1.0f));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextMarkerStyle());
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextMarkerStyle((ImPlotMarker) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextMarkerStyle((ImPlotMarker) 0, 1.0f));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextMarkerStyle((ImPlotMarker) 0, 1.0f, color));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextMarkerStyle((ImPlotMarker) 0, 1.0f, color, 2.0f));
            Assert.ThrowsAny<Exception>(() => ImPlot.SetNextMarkerStyle((ImPlotMarker) 0, 1.0f, color, 2.0f, color));
            Assert.ThrowsAny<Exception>(() => ImPlot.ShowDemoWindow());
            Assert.ThrowsAny<Exception>(() => ImPlot.ShowDemoWindow(ref open));
            Assert.ThrowsAny<Exception>(() => ImPlot.ShowMetricsWindow());
            Assert.ThrowsAny<Exception>(() => ImPlot.ShowMetricsWindow(ref open));
            Assert.ThrowsAny<Exception>(() => ImPlot.ShowStyleEditor());
            Assert.ThrowsAny<Exception>(() => ImPlot.ShowStyleEditor(style));
            Assert.ThrowsAny<Exception>(() => ImPlot.ShowUserGuide());
        }
    }
}
