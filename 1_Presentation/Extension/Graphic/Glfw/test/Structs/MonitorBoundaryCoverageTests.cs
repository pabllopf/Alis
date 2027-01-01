using System;
using System.Drawing;
using Alis.Extension.Graphic.Glfw.Structs;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test.Structs
{
    /// <summary>
    ///     Covers boundary values and copy semantics for <see cref="Monitor" />.
    /// </summary>
    public class MonitorBoundaryCoverageTests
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
        ///     Verifies copied monitor values compare equal across all equality surfaces.
        /// </summary>
        [Fact]
        public void ShouldKeepEqualityAndHashCodeForCopiedMonitor()
        {
            if (!TryGetMonitor(out Monitor monitor))
            {
                Monitor noneCopy = Monitor.None;
                Assert.True(monitor.Equals(noneCopy));
                Assert.True(monitor == noneCopy);
                Assert.Equal(monitor.GetHashCode(), noneCopy.GetHashCode());
                return;
            }

            Monitor copy = monitor;
            Assert.True(monitor.Equals(copy));
            Assert.True(monitor.Equals((object) copy));
            Assert.True(monitor == copy);
            Assert.False(monitor != copy);
            Assert.Equal(monitor.GetHashCode(), copy.GetHashCode());
            Assert.Equal(monitor.ToString(), copy.ToString());
        }

        /// <summary>
        ///     Verifies the monitor user pointer round-trips zero and maximum pointer values and restores the original value.
        /// </summary>
        [Fact]
        public void ShouldRoundTripUserPointerBoundaryValues()
        {
            if (!TryGetMonitor(out Monitor monitor))
            {
                return;
            }

            IntPtr original = monitor.UserPointer;
            try
            {
                monitor.UserPointer = IntPtr.Zero;
                Assert.Equal(IntPtr.Zero, monitor.UserPointer);

                IntPtr boundary = new IntPtr(int.MaxValue);
                monitor.UserPointer = boundary;
                Assert.Equal(boundary, monitor.UserPointer);
            }
            finally
            {
                monitor.UserPointer = original;
            }

            Assert.Equal(original, monitor.UserPointer);
        }

        /// <summary>
        ///     Verifies native work-area and content-scale queries return consistent finite values.
        /// </summary>
        [Fact]
        public void ShouldReturnConsistentWorkAreaAndContentScale()
        {
            if (!TryGetMonitor(out Monitor monitor))
            {
                return;
            }

            Rectangle firstArea = monitor.WorkArea;
            Rectangle secondArea = monitor.WorkArea;
            PointF firstScale = monitor.ContentScale;
            PointF secondScale = monitor.ContentScale;

            Assert.Equal(firstArea, secondArea);
            Assert.True(firstArea.Width > 0);
            Assert.True(firstArea.Height > 0);
            Assert.Equal(firstScale, secondScale);
            Assert.True(float.IsFinite(firstScale.X));
            Assert.True(float.IsFinite(firstScale.Y));
            Assert.True(firstScale.X > 0f);
            Assert.True(firstScale.Y > 0f);
        }
    }
}
