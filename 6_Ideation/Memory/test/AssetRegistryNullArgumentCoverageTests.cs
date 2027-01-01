using System;
using Alis.Core.Aspect.Memory;
using Xunit;

namespace Alis.Core.Aspect.Memory.Test
{
    /// <summary>
    ///     Covers null argument validation boundaries in <see cref="AssetRegistry" />.
    /// </summary>
    [Collection("AssetRegistryCollection")]
    public class AssetRegistryNullArgumentCoverageTests
    {
        /// <summary>
        ///     Verifies registering a null assembly name is rejected by the loader registry.
        /// </summary>
        [Fact]
        public void RegisterAssembly_WithNullName_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                AssetRegistry.RegisterAssembly(null, () => new System.IO.MemoryStream()));
        }

        /// <summary>
        ///     Verifies a null resource name is rejected before active-assembly lookup.
        /// </summary>
        [Fact]
        public void GetResourceLength_WithNullResourceName_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => AssetRegistry.GetResourceLength(null));
        }
    }
}
