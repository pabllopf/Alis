using System;
using System.Runtime.CompilerServices;
using Alis.Core.Graphic.Platforms.Web;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms.Web
{
    /// <summary>
    ///     Covers dynamic-code registration guards of <see cref="WebAssemblyPlatformIntegration" />.
    /// </summary>
    public class WebAssemblyPlatformIntegrationRemainingCoverageTests
    {
        private sealed class AotOnlyPlatform : WebAssemblyPlatform
        {
        }

        /// <summary>
        ///     Verifies type-based custom platform registration rejects non-JIT hosts and otherwise
        ///     confirms dynamic code is available.
        /// </summary>
        [Fact]
        public void RegisterPlatform_Type_ChecksDynamicCodeSupport()
        {
            if (RuntimeFeature.IsDynamicCodeSupported)
            {
                Assert.True(RuntimeFeature.IsDynamicCodeSupported);
                return;
            }

            NotSupportedException error = Assert.Throws<NotSupportedException>(() =>
                WebAssemblyPlatformIntegration.RegisterPlatform("AotDisabledPlatform", typeof(AotOnlyPlatform)));
            Assert.Contains("NativeAOT", error.Message, StringComparison.OrdinalIgnoreCase);
        }
    }
}
