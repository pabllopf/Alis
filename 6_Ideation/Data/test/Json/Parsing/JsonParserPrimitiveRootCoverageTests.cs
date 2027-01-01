using Alis.Core.Aspect.Data.Json.Helpers;
using Alis.Core.Aspect.Data.Json.Parsing;
using Xunit;

namespace Alis.Core.Aspect.Data.Test.Json.Parsing
{
    /// <summary>
    ///     Covers primitive root values for <see cref="JsonParser.ParseStringDictionary" />.
    /// </summary>
    public class JsonParserPrimitiveRootCoverageTests
    {
        /// <summary>
        ///     Verifies primitive roots produce an empty dictionary without throwing.
        /// </summary>
        [Fact]
        public void ParseStringDictionary_WithPrimitiveRoots_ReturnsEmptyDictionary()
        {
            JsonParser parser = new JsonParser(new EscapeSequenceHandler());

            Assert.Empty(parser.ParseStringDictionary("\"text\""));
            Assert.Empty(parser.ParseStringDictionary("123"));
            Assert.Empty(parser.ParseStringDictionary("null"));
            Assert.Empty(parser.ParseStringDictionary("true"));
        }
    }
}
