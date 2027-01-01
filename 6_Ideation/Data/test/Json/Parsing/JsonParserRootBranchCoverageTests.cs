using Alis.Core.Aspect.Data.Json.Helpers;
using Alis.Core.Aspect.Data.Json.Parsing;
using Xunit;

namespace Alis.Core.Aspect.Data.Test.Json.Parsing
{
    /// <summary>
    ///     Covers root detection branches of <see cref="JsonParser" /> string dictionary parsing.
    /// </summary>
    public class JsonParserRootBranchCoverageTests
    {
        /// <summary>
        ///     Verifies a single non-whitespace non-object character returns an empty dictionary and a
        ///     leading byte order mark is rejected as a non-object root.
        /// </summary>
        [Fact]
        public void ParseStringDictionary_WithNonObjectCharacter_ReturnsEmptyDictionary()
        {
            JsonParser parser = new JsonParser(new EscapeSequenceHandler());

            Assert.Empty(parser.ParseStringDictionary("x"));
            Assert.Empty(parser.ParseStringDictionary("\uFEFF{}"));
        }
    }
}
