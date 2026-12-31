// --------------------------------------------------------------------------
//  File:JsonParserStringReadingTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Core.Aspect.Data.Json.Exceptions;
using Alis.Core.Aspect.Data.Json.Helpers;
using Alis.Core.Aspect.Data.Json.Parsing;
using Xunit;

namespace Alis.Core.Aspect.Data.Test.Json.Parsing
{
    /// <summary>
    ///     Characterization tests for quoted string reading and handler call preservation.
    /// </summary>
    public class JsonParserStringReadingTests
    {
        /// <summary>
        ///     The parser under test.
        /// </summary>
        private readonly JsonParser _parser = new JsonParser(new EscapeSequenceHandler());

        /// <summary>
        ///     Verifies plain and escaped values are decoded with the same public dictionary shape.
        /// </summary>
        /// <param name="json">The JSON object text.</param>
        /// <param name="expected">The expected decoded value.</param>
        [Theory]
        [InlineData("{\"key\":\"plain\"}", "plain")]
        [InlineData("{\"key\":\"\"}", "")]
        [InlineData("{\"key\":\"with \\\"quote\\\"\"}", "with \"quote\"")]
        [InlineData("{\"key\":\"line\\nbreak\"}", "line\nbreak")]
        [InlineData("{\"key\":\"slash\\\\value\"}", "slash\\value")]
        [InlineData("{\"key\":\"\\u0041\"}", "A")]
        [InlineData("{\"key\":\"text with spaces\"}", "text with spaces")]
        public void ShouldDecodeStringValuesWhenParsingObject(string json, string expected)
        {
            Dictionary<string, string> result = _parser.ParseToDictionary(json);

            Assert.Single(result);
            Assert.Equal(expected, result["key"]);
        }

        /// <summary>
        ///     Verifies string scanning advances past the closing quote and leaves trailing input intact.
        /// </summary>
        [Fact]
        public void ShouldAdvancePastClosingQuoteWhenReadingJsonString()
        {
            const string json = "\"alpha\" tail";
            int position = 0;

            string value = _parser.ReadJsonString(json, ref position);

            Assert.Equal("alpha", value);
            Assert.Equal(7, position);
            Assert.Equal(' ', json[position]);
        }

        /// <summary>
        ///     Verifies unterminated strings retain the existing parsing exception contract.
        /// </summary>
        [Fact]
        public void ShouldThrowJsonParsingExceptionWhenStringIsUnterminated()
        {
            JsonParsingException exception = Assert.Throws<JsonParsingException>(() =>
                _parser.ParseToDictionary("{\"key\":\"unterminated}"));

            Assert.Contains("Unterminated JSON string", exception.Message);
        }

        /// <summary>
        ///     Verifies custom escape handlers still receive unescape calls for plain strings.
        /// </summary>
        [Fact]
        public void ShouldInvokeEscapeHandlerWhenReadingPlainString()
        {
            RecordingEscapeSequenceHandler handler = new RecordingEscapeSequenceHandler();
            JsonParser parser = new JsonParser(handler);
            const string json = "\"plain\"";
            int position = 0;

            string value = parser.ReadJsonString(json, ref position);

            Assert.Equal("plain", value);
            Assert.Equal(json.Length, position);
            Assert.Equal(1, handler.UnescapeCalls);
            Assert.Equal("plain", handler.LastInput);
            Assert.True(handler.IsEscapedCalls > 0);
        }

        /// <summary>
        ///     Records escape handler invocations while delegating to the default handler.
        /// </summary>
        private sealed class RecordingEscapeSequenceHandler : IEscapeSequenceHandler
        {
            /// <summary>
            ///     The wrapped default handler.
            /// </summary>
            private readonly EscapeSequenceHandler _inner = new EscapeSequenceHandler();

            /// <summary>
            ///     Gets the number of unescape calls.
            /// </summary>
            public int UnescapeCalls { get; private set; }

            /// <summary>
            ///     Gets the number of escaped-check calls.
            /// </summary>
            public int IsEscapedCalls { get; private set; }

            /// <summary>
            ///     Gets the last string passed to unescape.
            /// </summary>
            public string LastInput { get; private set; }

            /// <summary>
            ///     Delegates escape detection while counting calls.
            /// </summary>
            /// <param name="text">The source text.</param>
            /// <param name="position">The position to inspect.</param>
            /// <returns>The wrapped result.</returns>
            public bool IsEscaped(string text, int position)
            {
                IsEscapedCalls++;
                return _inner.IsEscaped(text, position);
            }

            /// <summary>
            ///     Delegates unescaping while recording the input.
            /// </summary>
            /// <param name="escapedString">The escaped text.</param>
            /// <returns>The wrapped result.</returns>
            public string Unescape(string escapedString)
            {
                UnescapeCalls++;
                LastInput = escapedString;
                return _inner.Unescape(escapedString);
            }
        }
    }
}
