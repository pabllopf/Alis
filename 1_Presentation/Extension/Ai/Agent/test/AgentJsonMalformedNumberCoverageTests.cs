using Alis.Extension.Ai.Agent;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>
    ///     Covers malformed negative numeric tokens that pass token scanning but fail conversion.
    /// </summary>
    public class AgentJsonMalformedNumberCoverageTests
    {
        /// <summary>
        ///     Verifies malformed negative decimal and exponent tokens are rejected with parse errors.
        /// </summary>
        [Fact]
        public void TryParse_MalformedNegativeNumbers_ReportsErrors()
        {
            string[] inputs = { "-.", "-e1", "-e+" };

            foreach (string input in inputs)
            {
                Assert.False(AgentJson.TryParse(input, out object value, out string error), input);
                Assert.Null(value);
                Assert.False(string.IsNullOrWhiteSpace(error));
            }
        }
    }
}
