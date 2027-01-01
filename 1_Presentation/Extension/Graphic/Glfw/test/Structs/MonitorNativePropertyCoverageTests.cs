using System;
using Alis.Extension.Graphic.Glfw.Structs;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test.Structs
{
    /// <summary>
    ///     Covers the monitor work-area, content-scale and user-pointer native wrapper
    ///     properties through the primary monitor captured by the main-thread bootstrap.
    ///     Tests are harmless no-ops when the bootstrap is unavailable (headless CI).
    /// </summary>
    public class MonitorNativePropertyCoverageTests
    {
        private static bool TryGetMonitor(out Monitor monitor)
        {
            if (!GlfwTestBootstrap.Ready || !GlfwTestBootstrap.HasMonitor)
            {
                monitor = Monitor.None;
                return false;
            }

            monitor = GlfwTestBootstrap.PrimaryMonitor;
            return monitor != Monitor.None;
        }

        /// <summary>
        ///     Verifies work area and content scale wrappers execute against the bootstrapped monitor.
        /// </summary>
        [Fact]
        public void WorkAreaAndContentScale_ExecuteOrReportMissingNative()
        {
            if (!TryGetMonitor(out Monitor monitor))
            {
                return;
            }

            System.Drawing.Rectangle area = monitor.WorkArea;
            System.Drawing.PointF scale = monitor.ContentScale;
            Assert.True(area.Width > 0);
            Assert.True(area.Height > 0);
            Assert.True(scale.X > 0f);
            Assert.True(scale.Y > 0f);
        }

        /// <summary>
        ///     Verifies the user-pointer getter and setter execute against the bootstrapped monitor.
        /// </summary>
        [Fact]
        public void UserPointer_GetAndSet_ExecuteOrReportMissingNative()
        {
            if (!TryGetMonitor(out Monitor monitor))
            {
                return;
            }

            IntPtr pointer = new IntPtr(0x5A);
            monitor.UserPointer = pointer;
            IntPtr result = monitor.UserPointer;
            monitor.UserPointer = IntPtr.Zero;
            Assert.Equal(pointer, result);
        }
    }
}
