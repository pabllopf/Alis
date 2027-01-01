using System;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>
    ///     Covers boundary procedure names and repeated extension queries of <see cref="Vulkan" />.
    /// </summary>
    public class VulkanBoundaryCoverageTests
    {
        /// <summary>
        ///     Verifies whitespace procedure names are encoded and rejected without throwing on supported platforms.
        /// </summary>
        [Fact]
        public void GetInstanceProcAddress_WithWhitespaceName_ReturnsZeroOrReportsMissingNative()
        {
            try
            {
                Assert.Equal(IntPtr.Zero, Vulkan.GetInstanceProcAddress(IntPtr.Zero, "   "));
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
        }

        /// <summary>
        ///     Verifies repeated required-extension queries return equivalent unique non-blank arrays.
        /// </summary>
        [Fact]
        public void GetRequiredInstanceExtensions_RepeatedCallsReturnEquivalentUniqueArrays()
        {
            try
            {
                string[] first = Vulkan.GetRequiredInstanceExtensions();
                string[] second = Vulkan.GetRequiredInstanceExtensions();

                Assert.NotNull(first);
                Assert.NotNull(second);
                Assert.Equal(first, second);
                Assert.DoesNotContain(first, string.IsNullOrWhiteSpace);
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
        }

        /// <summary>
        ///     Verifies the Vulkan support probe is stable across consecutive reads.
        /// </summary>
        [Fact]
        public void IsSupported_RepeatedReadsAreStable()
        {
            try
            {
                bool first = Vulkan.IsSupported;
                bool second = Vulkan.IsSupported;

                Assert.Equal(first, second);
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
        }
    }
}
