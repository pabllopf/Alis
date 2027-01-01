using Alis.Extension.Ai.Agent;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>
    ///     Covers name fallback normalization for <see cref="AgentProfile" />.
    /// </summary>
    public class AgentProfileNormalizeNameFallbackCoverageTests
    {
        /// <summary>
        ///     Verifies a blank name falls back to the already normalized identifier.
        /// </summary>
        [Fact]
        public void Normalize_WithBlankName_UsesNormalizedIdentifierAsName()
        {
            AgentProfile profile = new AgentProfile
            {
                Id = "Game Master.Pro",
                Name = "   "
            };

            profile.Normalize();

            Assert.Equal("game-master-pro", profile.Id);
            Assert.Equal("game-master-pro", profile.Name);
        }
    }
}
