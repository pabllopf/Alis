using System;
using Alis.Extension.Graphic.Vulkan;
using Xunit;

namespace Alis.Extension.Graphic.Vulkan.Test
{
    /// <summary>
    ///     Covers the Vulkan loader-detected status branch using the test-only loader shim.
    /// </summary>
    public class VulkanGraphicsLoaderProbeCoverageTests
    {
        /// <summary>
        ///     Verifies status reports a detected loader when the native probe candidate loads.
        /// </summary>
        [Fact]
        public void StatusMessage_WithLoaderShim_ReportsDetectedLoader()
        {
            string status = VulkanGraphicsBackend.EnsureRegistered().StatusMessage;

            Assert.Contains("loader detected", status);
            Assert.Contains("not included", status);
        }
    }
}
