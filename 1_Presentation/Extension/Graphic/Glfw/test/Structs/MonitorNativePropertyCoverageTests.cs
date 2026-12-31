using System;
using Alis.Extension.Graphic.Glfw.Structs;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test.Structs
{
    /// <summary>
    ///     Covers the monitor work-area, content-scale and user-pointer native wrapper
    ///     properties without requiring the startup-hook bootstrap, falling back to the
    ///     native loader exception when GLFW is unavailable.
    /// </summary>
    public class MonitorNativePropertyCoverageTests
    {
        private static bool TryGetMonitor(out Monitor monitor)
        {
            try
            {
                monitor = GlfwNative.GetPrimaryMonitor();
                return monitor != Monitor.None;
            }
            catch (DllNotFoundException)
            {
                monitor = Monitor.None;
                return false;
            }
            catch (EntryPointNotFoundException)
            {
                monitor = Monitor.None;
                return false;
            }
        }

        /// <summary>
        ///     Verifies work area and content scale wrappers execute against a monitor or
        ///     surface the native loader failure.
        /// </summary>
        [Fact]
        public void WorkAreaAndContentScale_ExecuteOrReportMissingNative()
        {
            if (!TryGetMonitor(out Monitor monitor))
            {
                Assert.ThrowsAny<Exception>(() => _ = Monitor.None.WorkArea);
                Assert.ThrowsAny<Exception>(() => _ = Monitor.None.ContentScale);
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
        ///     Verifies the user-pointer getter and setter execute against a monitor or
        ///     surface the native loader failure.
        /// </summary>
        [Fact]
        public void UserPointer_GetAndSet_ExecuteOrReportMissingNative()
        {
            if (!TryGetMonitor(out Monitor monitor))
            {
                Monitor none = Monitor.None;
                Assert.ThrowsAny<Exception>(() => none.UserPointer = new IntPtr(1));
                Assert.ThrowsAny<Exception>(() => _ = none.UserPointer);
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
