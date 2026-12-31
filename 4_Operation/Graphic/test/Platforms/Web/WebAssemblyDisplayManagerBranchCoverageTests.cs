using System;
using Alis.Core.Graphic.Platforms.Web;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms.Web
{
    /// <summary>
    ///     Covers the span-based display mode copy overload and the remaining dimension
    ///     comparison branch of <see cref="WebAssemblyDisplayManager" />.
    /// </summary>
    public class WebAssemblyDisplayManagerBranchCoverageTests
    {
        /// <summary>
        ///     Verifies the span overload copies every mode into a large enough destination and
        ///     reports the total supported mode count.
        /// </summary>
        [Fact]
        public void GetSupportedModes_WithFullSpan_CopiesAllModesAndReportsTotalCount()
        {
            WebAssemblyDisplayManager manager = new WebAssemblyDisplayManager(new WebAssemblyPlatform());
            DisplayMode[] expected = manager.GetSupportedModes();
            DisplayMode[] destination = new DisplayMode[expected.Length];

            int copied = manager.GetSupportedModes(destination.AsSpan());

            Assert.Equal(expected.Length, copied);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.NotNull(destination[i]);
                Assert.Equal(expected[i].Width, destination[i].Width);
                Assert.Equal(expected[i].Height, destination[i].Height);
                Assert.Equal(expected[i].RefreshRate, destination[i].RefreshRate);
                Assert.Equal(expected[i].IsFullscreenOnly, destination[i].IsFullscreenOnly);
            }
        }

        /// <summary>
        ///     Verifies the span overload truncates to the destination length while still
        ///     reporting the full supported mode count, including for an empty destination.
        /// </summary>
        [Fact]
        public void GetSupportedModes_WithShortOrEmptySpan_CopiesPrefixAndReportsTotalCount()
        {
            WebAssemblyDisplayManager manager = new WebAssemblyDisplayManager(new WebAssemblyPlatform());
            DisplayMode[] destination = new DisplayMode[2];

            int copied = manager.GetSupportedModes(destination.AsSpan());

            Assert.Equal(9, copied);
            Assert.Equal(640, destination[0].Width);
            Assert.Equal(480, destination[0].Height);
            Assert.Equal(800, destination[1].Width);
            Assert.Equal(600, destination[1].Height);
            Assert.Equal(9, manager.GetSupportedModes(Span<DisplayMode>.Empty));
        }

        /// <summary>
        ///     Verifies a width match with a different height does not satisfy the coordinate
        ///     comparison.
        /// </summary>
        [Fact]
        public void FindDisplayMode_WithMatchingWidthDifferentHeight_ReturnsNull()
        {
            WebAssemblyDisplayManager manager = new WebAssemblyDisplayManager(new WebAssemblyPlatform());

            Assert.Null(manager.FindDisplayMode(640, 600));
        }
    }
}
