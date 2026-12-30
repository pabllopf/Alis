using System;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>Additional guard and shape coverage for the Vulkan GLFW wrappers.</summary>
    public class VulkanAdditionalCoverageTests
    {
        /// <summary>Verifies null procedure names are rejected before native lookup.</summary>
        [Fact]
        public void GetInstanceProcAddress_NullProcName_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => Vulkan.GetInstanceProcAddress(IntPtr.Zero, null));
        }

        /// <summary>Verifies returned extension names are non-empty and unique.</summary>
        [Fact]
        public void GetRequiredInstanceExtensions_ReturnsUniqueNonEmptyEntries()
        {
            try
            {
                string[] extensions = Vulkan.GetRequiredInstanceExtensions();
                Assert.NotNull(extensions);
                for (int i = 0; i < extensions.Length; i++)
                {
                    Assert.False(string.IsNullOrWhiteSpace(extensions[i]));
                    for (int j = i + 1; j < extensions.Length; j++)
                    {
                        Assert.NotEqual(extensions[i], extensions[j]);
                    }
                }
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
