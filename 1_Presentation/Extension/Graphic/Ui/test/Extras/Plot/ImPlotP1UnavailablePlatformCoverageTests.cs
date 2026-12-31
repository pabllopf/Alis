using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui.Extras.Plot;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Plot
{
    /// <summary>
    ///     Exercises the non-string ImPlotP1 wrappers on platforms where the native cimgui
    ///     library is unavailable so their managed marshaling paths remain covered even when
    ///     the native-backed plot tests are skipped.
    /// </summary>
    public class ImPlotP1UnavailablePlatformCoverageTests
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
        public void AnnotationAndDragDropWrappers_WhenNativeUnavailable_Throw()
        {
            if (IsImPlotNativeAvailable())
            {
                return;
            }

            Vector4F color = default;
            Vector2F offset = default;
            Assert.ThrowsAny<Exception>(() => ImPlot.Annotation(1, 2, color, offset, false));
            Assert.ThrowsAny<Exception>(() => ImPlot.Annotation(1, 2, color, offset, true, false));
            Assert.ThrowsAny<Exception>(() => ImPlot.BeginDragDropSourceAxis((ImAxis) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.BeginDragDropSourceAxis((ImAxis) 0, (Alis.Extension.Graphic.Ui.Extras.Plot.ImGuiDragDropFlags) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.BeginDragDropSourcePlot());
            Assert.ThrowsAny<Exception>(() => ImPlot.BeginDragDropSourcePlot((Alis.Extension.Graphic.Ui.Extras.Plot.ImGuiDragDropFlags) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.BeginDragDropTargetAxis((ImAxis) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.BeginDragDropTargetLegend());
            Assert.ThrowsAny<Exception>(() => ImPlot.BeginDragDropTargetPlot());
            Assert.ThrowsAny<Exception>(() => ImPlot.EndDragDropSource());
        }

        [Fact]
        public void ContextColormapAndSelectionWrappers_WhenNativeUnavailable_Throw()
        {
            if (IsImPlotNativeAvailable())
            {
                return;
            }

            IntPtr context = new IntPtr(1234);
            Assert.ThrowsAny<Exception>(() => ImPlot.CreateContext());
            Assert.ThrowsAny<Exception>(() => ImPlot.DestroyContext());
            Assert.ThrowsAny<Exception>(() => ImPlot.DestroyContext(context));
            Assert.ThrowsAny<Exception>(() => ImPlot.ColormapIcon((ImPlotColormap) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.CancelPlotSelection());
            Assert.ThrowsAny<Exception>(() => ImPlot.EndAlignedPlots());
        }

        [Fact]
        public void DragToolWrappers_WhenNativeUnavailable_Throw()
        {
            if (IsImPlotNativeAvailable())
            {
                return;
            }

            Vector4F color = default;
            double x = 0, y = 0, x2 = 1, y2 = 1;
            Assert.ThrowsAny<Exception>(() => ImPlot.DragLineX(1, ref x, color));
            Assert.ThrowsAny<Exception>(() => ImPlot.DragLineX(1, ref x, color, 1.0f));
            Assert.ThrowsAny<Exception>(() => ImPlot.DragLineX(1, ref x, color, 1.0f, (ImPlotDragToolFlags) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.DragLineY(1, ref y, color));
            Assert.ThrowsAny<Exception>(() => ImPlot.DragLineY(1, ref y, color, 1.0f));
            Assert.ThrowsAny<Exception>(() => ImPlot.DragLineY(1, ref y, color, 1.0f, (ImPlotDragToolFlags) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.DragPoint(1, ref x, ref y, color));
            Assert.ThrowsAny<Exception>(() => ImPlot.DragPoint(1, ref x, ref y, color, 1.0f));
            Assert.ThrowsAny<Exception>(() => ImPlot.DragPoint(1, ref x, ref y, color, 1.0f, (ImPlotDragToolFlags) 0));
            Assert.ThrowsAny<Exception>(() => ImPlot.DragRect(1, ref x, ref y, ref x2, ref y2, color));
            Assert.ThrowsAny<Exception>(() => ImPlot.DragRect(1, ref x, ref y, ref x2, ref y2, color, (ImPlotDragToolFlags) 0));
        }
    }
}
