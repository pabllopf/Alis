using System;
using Alis.Extension.Graphic.Glfw.Structs;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test.Structs
{
    /// <summary>Additional identity and hash-code coverage for Monitor structs.</summary>
    public class MonitorIdentityCoverageTests
    {
        /// <summary>Verifies a real primary monitor differs from Monitor.None in equality and hash code.</summary>
        [Fact]
        public void PrimaryMonitor_DiffersFromNone()
        {
            if (!GlfwTestBootstrap.Ready || !GlfwTestBootstrap.HasMonitor)
            {
                return;
            }

            Monitor primary = GlfwTestBootstrap.PrimaryMonitor;
            Monitor none = Monitor.None;
            Assert.False(primary.Equals(none));
            Assert.False(primary.Equals((object) none));
            Assert.True(primary != none);
            Assert.True(none != primary);
            Assert.NotEqual(none.GetHashCode(), primary.GetHashCode());
            Assert.Equal(primary.GetHashCode(), primary.GetHashCode());
        }
    }
}
