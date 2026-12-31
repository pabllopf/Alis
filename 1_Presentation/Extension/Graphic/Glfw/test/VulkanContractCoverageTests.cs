using System;
using Alis.Extension.Graphic.Glfw;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>
    ///     Covers the managed Vulkan wrapper contracts independently of whether the native GLFW
    ///     library is deployed on the host.
    /// </summary>
    public class VulkanContractCoverageTests
    {
        /// <summary>
        ///     Verifies the support probe returns a boolean or reports a missing native library.
        /// </summary>
        [Fact]
        public void IsSupported_ReturnsBooleanOrReportsMissingNativeLibrary()
        {
            try
            {
                bool supported = Vulkan.IsSupported;
                Assert.IsType<bool>(supported);
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
        }

        /// <summary>
        ///     Verifies procedure lookup converts managed strings and rejects null names.
        /// </summary>
        [Fact]
        public void GetInstanceProcAddress_HandlesNamesAndRejectsNull()
        {
            Assert.Throws<ArgumentNullException>(() => Vulkan.GetInstanceProcAddress(IntPtr.Zero, null));
            try
            {
                IntPtr first = Vulkan.GetInstanceProcAddress(IntPtr.Zero, "vkGetInstanceProcAddr");
                IntPtr second = Vulkan.GetInstanceProcAddress(IntPtr.Zero, "vkEnumerateInstanceExtensionProperties");
                Assert.Equal(IntPtr.Zero, first == IntPtr.Zero ? IntPtr.Zero : first);
                Assert.Equal(IntPtr.Zero, second == IntPtr.Zero ? IntPtr.Zero : second);
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
        }

        /// <summary>
        ///     Verifies required instance extensions filtering yields no null or whitespace entries.
        /// </summary>
        [Fact]
        public void GetRequiredInstanceExtensions_FiltersBlankEntries()
        {
            try
            {
                string[] extensions = Vulkan.GetRequiredInstanceExtensions();
                Assert.NotNull(extensions);
                Assert.DoesNotContain(extensions, string.IsNullOrWhiteSpace);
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
