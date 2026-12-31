using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Data.Json.Exceptions;
using Alis.Core.Aspect.Data.Json.Helpers;
using Alis.Core.Aspect.Data.Json.Parsing;
using Xunit;

namespace Alis.Core.Aspect.Data.Test.Json.Parsing
{
    /// <summary>
    ///     Covers ParseStringDictionary validation, root checks, error wrapping and permissive
    ///     end-of-input parsing branches of <see cref="JsonParser" />.
    /// </summary>
    public class JsonParserStringDictionaryCoverageTests
    {
        private sealed class ThrowingEscapeHandler : IEscapeSequenceHandler
        {
            public bool IsEscaped(string text, int position)
                => throw new InvalidOperationException("escape failure");

            public string Unescape(string escapedString) => escapedString;
        }

        /// <summary>
        ///     Verifies null, empty and whitespace inputs follow the documented validation and
        ///     empty-dictionary behavior.
        /// </summary>
        [Fact]
        public void ParseStringDictionary_WithNullEmptyAndWhitespace_ValidatesAndReturnsEmpty()
        {
            JsonParser parser = new JsonParser(new EscapeSequenceHandler());

            Assert.Throws<ArgumentNullException>(() => parser.ParseStringDictionary(null));
            Assert.Empty(parser.ParseStringDictionary(string.Empty));
            Assert.Empty(parser.ParseStringDictionary("   "));
        }

        /// <summary>
        ///     Verifies non-object root values return an empty dictionary without throwing.
        /// </summary>
        [Fact]
        public void ParseStringDictionary_WithNonObjectRoot_ReturnsEmptyDictionary()
        {
            JsonParser parser = new JsonParser(new EscapeSequenceHandler());

            Assert.Empty(parser.ParseStringDictionary("[]"));
            Assert.Empty(parser.ParseStringDictionary("123"));
            Assert.Empty(parser.ParseStringDictionary("\"text\""));
        }

        /// <summary>
        ///     Verifies missing colons after object keys throw JsonParsingException at both a
        ///     wrong delimiter and end-of-input.
        /// </summary>
        [Fact]
        public void ParseStringDictionary_WithMissingColon_ThrowsJsonParsingException()
        {
            JsonParser parser = new JsonParser(new EscapeSequenceHandler());

            JsonParsingException atDelimiter = Assert.Throws<JsonParsingException>(
                () => parser.ParseStringDictionary("{\"a\"}"));
            JsonParsingException atEnd = Assert.Throws<JsonParsingException>(
                () => parser.ParseStringDictionary("{\"a\""));

            Assert.Contains("Expected ':'", atDelimiter.Message);
            Assert.Contains("Expected ':'", atEnd.Message);
        }

        /// <summary>
        ///     Verifies unexpected handler exceptions are wrapped in JsonParsingException while
        ///     parser-level JsonParsingException is rethrown unchanged.
        /// </summary>
        [Fact]
        public void ParseStringDictionary_WithUnexpectedHandlerFailure_WrapsException()
        {
            JsonParser parser = new JsonParser(new ThrowingEscapeHandler());

            JsonParsingException exception = Assert.Throws<JsonParsingException>(
                () => parser.ParseStringDictionary("{\"a\":\"b\"}"));

            Assert.Contains("Failed to parse JSON", exception.Message);
            Assert.IsType<InvalidOperationException>(exception.InnerException);

            JsonParser normalParser = new JsonParser(new EscapeSequenceHandler());
            JsonParsingException parseException = Assert.Throws<JsonParsingException>(
                () => normalParser.ParseStringDictionary("{\"a\"}"));
            Assert.IsType<JsonParsingException>(parseException);
        }

        /// <summary>
        ///     Verifies permissive parsing handles trailing whitespace, trailing commas and a
        ///     missing value at end-of-input without throwing.
        /// </summary>
        [Fact]
        public void ParseStringDictionary_WithTrailingWhitespaceCommaAndMissingValue_ReturnsAvailableStrings()
        {
            JsonParser parser = new JsonParser(new EscapeSequenceHandler());

            Dictionary<string, string> trailingWhitespace =
                parser.ParseStringDictionary("{\"a\":\"b\"   ");
            Assert.Single(trailingWhitespace);
            Assert.Equal("b", trailingWhitespace["a"]);

            Dictionary<string, string> trailingComma =
                parser.ParseStringDictionary("{\"a\":\"b\",   ");
            Assert.Single(trailingComma);
            Assert.Equal("b", trailingComma["a"]);

            Assert.Empty(parser.ParseStringDictionary("{\"a\":"));
            Assert.Empty(parser.ParseStringDictionary("{\"a\":1}"));
        }
    }
}
