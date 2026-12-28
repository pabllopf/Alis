//  --------------------------------------------------------------------------
//  File:JsonReadTests.cs
//  Alis Sample RTS - direct tests for the AOT-safe JsonElement helpers
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Core.Aspect.Data.Json;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Core
{
    /// <summary>Exercises property lookup, type fallbacks and localized helpers in <see cref="JsonRead" />.</summary>
    public class JsonReadTests
    {
        /// <summary>
        /// Parses the json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The json element</returns>
        private static JsonElement Parse(string json)
        {
            // Documents are intentionally kept alive in a static list because JsonElement points into them.
            JsonDocument document = JsonDocument.Parse(json, JsonRead.DocumentOptions);
            Documents.Add(document);
            return document.RootElement;
        }

        /// <summary>
        /// The json document
        /// </summary>
        private static readonly List<JsonDocument> Documents = new List<JsonDocument>();

        /// <summary>Exact and case-insensitive names resolve, while non-object roots are rejected.</summary>
        [Fact]
        public void ShouldResolveExactAndCaseInsensitivePropertiesAndRejectNonObjects()
        {
            JsonElement root = Parse("{\"Name\":\"primary\",\"name\":\"secondary\",\"MiXeD\":42,\"array\":[1,2],\"text\":\"hello\"}");
            JsonElement array = root.GetProperty("array");

            Assert.True(JsonRead.TryGet(root, "name", out JsonElement exact));
            Assert.Equal("secondary", exact.GetString());
            Assert.True(JsonRead.TryGet(root, "NAME", out JsonElement upper));
            Assert.Equal("primary", upper.GetString());
            Assert.True(JsonRead.TryGet(root, "mixed", out JsonElement mixed));
            Assert.Equal(42, mixed.GetInt32());
            Assert.False(JsonRead.TryGet(root, "missing", out _));
            Assert.False(JsonRead.TryGet(array, "0", out _));
            Assert.False(JsonRead.TryGet(default, "x", out _));
        }

        /// <summary>String values ignore null, numbers, arrays and missing properties.</summary>
        [Fact]
        public void ShouldReadStringWithFallbackForMissingOrWrongTypes()
        {
            JsonElement root = Parse("{\"text\":\"abc\",\"null\":null,\"number\":7,\"array\":[]}");

            Assert.Equal("abc", JsonRead.StringValue(root, "text"));
            Assert.Equal("fallback", JsonRead.StringValue(root, "missing", "fallback"));
            Assert.Equal("fallback", JsonRead.StringValue(root, "null", "fallback"));
            Assert.Equal("fallback", JsonRead.StringValue(root, "number", "fallback"));
            Assert.Equal("fallback", JsonRead.StringValue(root, "array", "fallback"));
            Assert.Equal("fallback", JsonRead.StringValue(default, "text", "fallback"));
        }

        /// <summary>Boolean values accept only JSON true/false tokens.</summary>
        [Fact]
        public void ShouldReadBoolWithFallbackForWrongTypes()
        {
            JsonElement root = Parse("{\"yes\":true,\"no\":false,\"text\":\"true\",\"number\":1}");

            Assert.True(JsonRead.BoolValue(root, "yes"));
            Assert.False(JsonRead.BoolValue(root, "no", true));
            Assert.True(JsonRead.BoolValue(root, "text", true));
            Assert.False(JsonRead.BoolValue(root, "number", false));
            Assert.True(JsonRead.BoolValue(root, "missing", true));
        }

        /// <summary>Integers require a 32-bit numeric value and reject fractional numbers.</summary>
        [Fact]
        public void ShouldReadIntWithFallbackForNonIntegers()
        {
            JsonElement root = Parse("{\"count\":12,\"fraction\":1.5,\"huge\":999999999999,\"text\":\"12\"}");

            Assert.Equal(12, JsonRead.IntValue(root, "count"));
            Assert.Equal(-1, JsonRead.IntValue(root, "fraction", -1));
            Assert.Equal(-1, JsonRead.IntValue(root, "huge", -1));
            Assert.Equal(-1, JsonRead.IntValue(root, "text", -1));
            Assert.Equal(7, JsonRead.IntValue(root, "missing", 7));
        }

        /// <summary>Floating point values read any JSON number and fall back otherwise.</summary>
        [Fact]
        public void ShouldReadFloatWithFallbackForNonNumbers()
        {
            JsonElement root = Parse("{\"value\":1.25,\"integer\":3,\"text\":\"1.5\",\"null\":null}");

            Assert.Equal(1.25f, JsonRead.FloatValue(root, "value"), 4);
            Assert.Equal(3f, JsonRead.FloatValue(root, "integer"), 4);
            Assert.Equal(0.5f, JsonRead.FloatValue(root, "text", 0.5f), 4);
            Assert.Equal(0.5f, JsonRead.FloatValue(root, "null", 0.5f), 4);
        }

        /// <summary>String arrays keep string entries, turn other entries into empty strings and ignore non-arrays.</summary>
        [Fact]
        public void ShouldReadStringListSafely()
        {
            JsonElement root = Parse("{\"items\":[\"one\",2,null,true,\"two\"],\"notArray\":{\"x\":1}}");

            Assert.Equal(new[] { "one", string.Empty, string.Empty, string.Empty, "two" }, JsonRead.StringList(root, "items"));
            Assert.Empty(JsonRead.StringList(root, "notArray"));
            Assert.Empty(JsonRead.StringList(root, "missing"));
        }

        /// <summary>Localized objects parse en/es/fr fields and fall back for malformed objects.</summary>
        [Fact]
        public void ShouldParseLocalizedValues()
        {
            JsonElement root = Parse("{\"name\":{\"en\":\"Sword\",\"es\":\"Espada\",\"fr\":\"Épée\"},\"partial\":{\"en\":\"Only English\"},\"text\":\"Sword\"}");
            LocalizedText full = JsonRead.LocalizedValue(root, "name");
            LocalizedText partial = JsonRead.LocalizedValue(root, "partial");
            LocalizedText missing = JsonRead.LocalizedValue(root, "missing");
            LocalizedText wrongType = JsonRead.LocalizedValue(root, "text");

            Assert.Equal("Sword", full.En);
            Assert.Equal("Espada", full.Es);
            Assert.Equal("Épée", full.Fr);
            Assert.Equal("Only English", partial.En);
            Assert.Equal(string.Empty, partial.Es);
            Assert.Equal(string.Empty, partial.Fr);
            Assert.Equal(string.Empty, missing.En);
            Assert.Equal(string.Empty, missing.Es);
            Assert.Equal(string.Empty, missing.Fr);
            Assert.Equal(string.Empty, wrongType.En);
            Assert.Equal(string.Empty, wrongType.Es);
            Assert.Equal(string.Empty, wrongType.Fr);
        }

        /// <summary>Object lookup requires an actual JSON object value.</summary>
        [Fact]
        public void ShouldFindOnlyObjectProperties()
        {
            JsonElement root = Parse("{\"map\":{\"width\":4},\"array\":[1],\"text\":\"x\"}");

            Assert.True(JsonRead.TryGetObject(root, "map", out JsonElement map));
            Assert.Equal(4, map.GetProperty("width").GetInt32());
            Assert.False(JsonRead.TryGetObject(root, "array", out _));
            Assert.False(JsonRead.TryGetObject(root, "text", out _));
            Assert.False(JsonRead.TryGetObject(root, "missing", out _));
        }

        /// <summary>Document options allow comments and trailing commas used by hand-edited data files.</summary>
        [Fact]
        public void ShouldAllowCommentsAndTrailingCommas()
        {
            JsonElement root = Parse("{ // comment\n \"name\": \"Sword\",\n}");

            Assert.Equal("Sword", JsonRead.StringValue(root, "name"));
        }
    }
}
