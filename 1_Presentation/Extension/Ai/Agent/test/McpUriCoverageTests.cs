using System;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>Coverage tests for MCP resource URI helpers.</summary>
    public class McpUriCoverageTests
    {
        /// <summary>Verifies that a null input produces no URI.</summary>
        [Fact]
        public void TryParse_WhenValueIsNull_ReturnsNull()
        {
            // Act
            Uri result = McpUri.TryParse(null);

            // Assert
            Assert.Null(result);
        }

        /// <summary>Verifies that whitespace-only input is treated as empty.</summary>
        [Fact]
        public void TryParse_WhenValueIsWhitespace_ReturnsNull()
        {
            // Act
            Uri result = McpUri.TryParse("   \t  ");

            // Assert
            Assert.Null(result);
        }

        /// <summary>Verifies that malformed URI text is rejected.</summary>
        [Fact]
        public void TryParse_WhenValueIsMalformed_ReturnsNull()
        {
            // Act
            Uri result = McpUri.TryParse("http://[::1");

            // Assert
            Assert.Null(result);
        }

        /// <summary>Verifies that surrounding whitespace is removed before parsing.</summary>
        [Fact]
        public void TryParse_WhenValueHasSurroundingWhitespace_ReturnsTrimmedUri()
        {
            // Act
            Uri result = McpUri.TryParse("  alis://resources/asset.txt  ");

            // Assert
            Assert.NotNull(result);
            Assert.Equal("alis://resources/asset.txt", result.OriginalString);
        }

        /// <summary>Verifies that converting a missing URI returns an empty string.</summary>
        [Fact]
        public void ToText_WhenUriIsNull_ReturnsEmptyString()
        {
            // Act
            string result = McpUri.ToText(null);

            // Assert
            Assert.Equal(string.Empty, result);
        }
    }
}
