using System;
using Alis.Core.Graphic.Platforms;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms
{
    /// <summary>
    ///     Covers failure handling for invalid desktop targets passed to <see cref="PlatformLauncher" />.
    /// </summary>
    public class PlatformLauncherFailureContractTests
    {
        /// <summary>
        ///     Verifies an empty URL target is rejected instead of quietly succeeding.
        /// </summary>
        [Fact]
        public void OpenUrl_WhenUrlIsEmpty_ThrowsException()
        {
            Exception exception = Record.Exception(() => PlatformLauncher.OpenUrl(string.Empty));

            Assert.NotNull(exception);
        }
    }
}
