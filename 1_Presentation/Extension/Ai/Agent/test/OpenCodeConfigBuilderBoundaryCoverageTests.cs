using System.Collections.Generic;
using Alis.Extension.Ai.Agent;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>
    ///     Covers blank project-root validation and whitespace merge inputs in <see cref="OpenCodeConfigBuilder" />.
    /// </summary>
    public class OpenCodeConfigBuilderBoundaryCoverageTests
    {
        /// <summary>
        ///     Verifies a blank project root is rejected before touching the filesystem.
        /// </summary>
        [Fact]
        public void WriteConfig_WithBlankProjectRoot_ReturnsFalseWithError()
        {
            bool written = OpenCodeConfigBuilder.WriteConfig("   ", new AgentSettings(), null, false,
                out string configPath, out string error);

            Assert.False(written);
            Assert.Equal(string.Empty, configPath);
            Assert.Equal("Project root is required.", error);
        }

        /// <summary>
        ///     Verifies whitespace existing JSON is treated as empty and the generated object is merged.
        /// </summary>
        [Fact]
        public void MergeJson_WithWhitespaceExistingJson_SerializesGeneratedConfig()
        {
            Dictionary<string, object> generated = new Dictionary<string, object> { ["theme"] = "dark" };

            bool merged = OpenCodeConfigBuilder.MergeJson("   \n\t", generated, out string mergedJson, out string error);

            Assert.True(merged, error);
            Assert.Equal(string.Empty, error);
            Assert.Contains("\"theme\"", mergedJson);
            Assert.Contains("dark", mergedJson);
            Assert.EndsWith("\n", mergedJson);
        }
    }
}
