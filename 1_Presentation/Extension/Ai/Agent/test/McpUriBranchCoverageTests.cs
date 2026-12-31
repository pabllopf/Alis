using System;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>
    ///     Covers URI conversion and parsing branches not exercised by the null/malformed tests.
    /// </summary>
    public class McpUriBranchCoverageTests
    {
        /// <summary>
        ///     Verifies converting a non-null URI preserves its original text.
        /// </summary>
        [Fact]
        public void ToText_WhenUriExists_ReturnsOriginalString()
        {
            Uri uri = McpUri.TryParse("  alis://resources/item.txt  ");

            Assert.NotNull(uri);
            Assert.Equal("alis://resources/item.txt", McpUri.ToText(uri));
        }

        /// <summary>
        ///     Verifies relative and empty text branches of TryParse.
        /// </summary>
        [Fact]
        public void TryParse_RelativeAndEmptyText_HandleBothBranches()
        {
            Assert.Null(McpUri.TryParse(string.Empty));

            Uri relative = McpUri.TryParse("resources/item.txt");
            Assert.NotNull(relative);
            Assert.Equal("resources/item.txt", McpUri.ToText(relative));
        }
    }
}
