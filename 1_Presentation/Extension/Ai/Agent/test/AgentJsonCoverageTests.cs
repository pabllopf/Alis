using System;
using System.Collections;
using System.Collections.Generic;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>
    ///     Covers parser errors, getters, cloning, merging and serialization branches of
    ///     <see cref="AgentJson" />.
    /// </summary>
    public class AgentJsonCoverageTests
    {
        private sealed class NullToStringValue
        {
            public override string ToString() => null;
        }

        private sealed class CustomToStringValue
        {
            public override string ToString() => "custom";
        }

        /// <summary>
        ///     Verifies malformed documents and boundary parser errors are rejected.
        /// </summary>
        [Fact]
        public void TryParse_MalformedDocuments_ReportErrors()
        {
            Assert.False(AgentJson.TryParse(null, out object value, out string error));
            Assert.Null(value);
            Assert.False(string.IsNullOrWhiteSpace(error));

            Assert.False(AgentJson.TryParse("   ", out _, out _));
            Assert.False(AgentJson.TryParse("{\"a\":1} trailing", out _, out _));
            Assert.False(AgentJson.TryParse("{\"a\":1,", out _, out _));
            Assert.False(AgentJson.TryParse("{\"a\":1", out _, out _));
            Assert.False(AgentJson.TryParse("{\"a\":", out _, out _));
            Assert.False(AgentJson.TryParse("{\"a\" 1}", out _, out _));
            Assert.False(AgentJson.TryParse("{a:1}", out _, out _));
            Assert.False(AgentJson.TryParse("[1,", out _, out _));
            Assert.False(AgentJson.TryParse("[1 2]", out _, out _));
            Assert.False(AgentJson.TryParse("[\"a\"", out _, out _));
            Assert.False(AgentJson.TryParse("@", out _, out _));
            Assert.False(AgentJson.TryParse("tru", out _, out _));
            Assert.False(AgentJson.TryParse("truX", out _, out _));
            Assert.False(AgentJson.TryParse("fals", out _, out _));
            Assert.False(AgentJson.TryParse("nulX", out _, out _));
            Assert.False(AgentJson.TryParse("1e", out _, out _));
            Assert.False(AgentJson.TryParse("1e+", out _, out _));
            Assert.False(AgentJson.TryParse("-", out _, out _));

            // Degenerate comment and string branches.
            Assert.False(AgentJson.TryParse("{\"a\":1}/", out _, out _));
            Assert.False(AgentJson.TryParse("{\"a\":1}/x", out _, out _));
            Assert.False(AgentJson.TryParse("/*", out _, out _));
            Assert.False(AgentJson.TryParse("\"abc", out _, out _));
            Assert.False(AgentJson.TryParse("\"abc\\", out _, out _));
            Assert.False(AgentJson.TryParse("\"\\u12\"", out _, out _));
            Assert.False(AgentJson.TryParse("\"\\uZZZZ\"", out _, out _));
            Assert.False(AgentJson.TryParse("\"\\q\"", out _, out _));
            Assert.False(AgentJson.TryParse("{\"a\":\"unterminated}", out _, out _));
            Assert.Null(AgentJson.ParseOrNull("{ broken"));
        }

        /// <summary>
        ///     Verifies JSONC comments, whitespace, trailing commas, escapes and numbers parse.
        /// </summary>
        [Fact]
        public void TryParse_ValidDocuments_ParseTokensCommentsAndNumbers()
        {
            string json = "\uFEFF{\n // line comment\r\n \"a\": -42, /* block */ \"b\": 1.5,"
                          + " \"c\": 1e3, \"d\": 2E+2, \"e\": 3e-2, \"f\": true,"
                          + " \"g\": false, \"h\": null, \"i\": [], \"j\": {}, } // tail";
            Assert.True(AgentJson.TryParse(json, out object parsed, out string error), error);
            Dictionary<string, object> obj = AgentJson.AsObject(parsed);
            Assert.NotNull(obj);
            Assert.Equal(-42L, obj["a"]);
            Assert.Equal(1.5d, obj["b"]);
            Assert.Equal(1000d, obj["c"]);
            Assert.Equal(200d, obj["d"]);
            Assert.Equal(0.03d, obj["e"]);
            Assert.Equal(true, obj["f"]);
            Assert.Equal(false, obj["g"]);
            Assert.Null(obj["h"]);
            Assert.Empty(AgentJson.AsArray(obj["i"]));
            Assert.Empty(AgentJson.AsObject(obj["j"]));

            string escapeJson = "\"a" + "\\\"" + "\\\\" + "\\/" + "\\b\\f\\n\\r\\t\\u0041" + "\"";
            Assert.True(AgentJson.TryParse(escapeJson, out object escaped, out _));
            Assert.Equal("a\"\\/\b\f\n\r\tA", escaped);

            Assert.True(AgentJson.TryParse("[1, 2,]", out object array, out _));
            Assert.Equal(2, AgentJson.AsArray(array).Count);

            Assert.True(AgentJson.TryParse("999999999999999999999999999999", out object huge, out _));
            Assert.IsType<double>(huge);

            Assert.NotNull(AgentJson.ParseOrNull("{\"ok\":true}"));
        }

        /// <summary>
        ///     Verifies string and boolean getters cover fallback and conversion branches.
        /// </summary>
        [Fact]
        public void GetStringAndGetBool_CoverAllBranches()
        {
            Dictionary<string, object> data = new Dictionary<string, object>
            {
                ["text"] = "value",
                ["true"] = true,
                ["false"] = false,
                ["long"] = 42L,
                ["double"] = 12.5d,
                ["null"] = null,
                ["custom"] = new CustomToStringValue(),
                ["nullString"] = new NullToStringValue(),
                ["boolText"] = "true",
                ["falseText"] = "False",
                ["badBool"] = "not-a-bool",
                ["int"] = 5
            };

            Assert.Equal("fallback", AgentJson.GetString(null, "text", "fallback"));
            Assert.Equal("fallback", AgentJson.GetString(data, "missing", "fallback"));
            Assert.Equal("fallback", AgentJson.GetString(data, "null", "fallback"));
            Assert.Equal("value", AgentJson.GetString(data, "text"));
            Assert.Equal("true", AgentJson.GetString(data, "true"));
            Assert.Equal("false", AgentJson.GetString(data, "false"));
            Assert.Equal("42", AgentJson.GetString(data, "long"));
            Assert.Equal("12.5", AgentJson.GetString(data, "double"));
            Assert.Equal("custom", AgentJson.GetString(data, "custom"));
            Assert.Equal("fallback", AgentJson.GetString(data, "nullString", "fallback"));

            Assert.True(AgentJson.GetBool(data, "missing", true));
            Assert.False(AgentJson.GetBool(null, "x", false));
            Assert.False(AgentJson.GetBool(data, "null", false));
            Assert.True(AgentJson.GetBool(data, "true", false));
            Assert.False(AgentJson.GetBool(data, "false", true));
            Assert.True(AgentJson.GetBool(data, "boolText", false));
            Assert.False(AgentJson.GetBool(data, "falseText", true));
            Assert.True(AgentJson.GetBool(data, "badBool", true));
            Assert.True(AgentJson.GetBool(data, "int", true));
        }

        /// <summary>
        ///     Verifies integer getter clamping, rounding, parsing and fallback branches.
        /// </summary>
        [Fact]
        public void GetInt_CoverAllBranches()
        {
            Dictionary<string, object> data = new Dictionary<string, object>
            {
                ["high"] = (long) int.MaxValue + 1,
                ["low"] = (long) int.MinValue - 1,
                ["long"] = 42L,
                ["int"] = 7,
                ["double"] = 7.6d,
                ["text"] = "-17",
                ["badText"] = "x",
                ["null"] = null,
                ["uint"] = 5u
            };

            Assert.Equal(-1, AgentJson.GetInt(null, "int", -1));
            Assert.Equal(-1, AgentJson.GetInt(data, "missing", -1));
            Assert.Equal(-1, AgentJson.GetInt(data, "null", -1));
            Assert.Equal(int.MaxValue, AgentJson.GetInt(data, "high", 0));
            Assert.Equal(int.MinValue, AgentJson.GetInt(data, "low", 0));
            Assert.Equal(42, AgentJson.GetInt(data, "long", 0));
            Assert.Equal(7, AgentJson.GetInt(data, "int", 0));
            Assert.Equal(8, AgentJson.GetInt(data, "double", 0));
            Assert.Equal(-17, AgentJson.GetInt(data, "text", 0));
            Assert.Equal(9, AgentJson.GetInt(data, "badText", 9));
            Assert.Equal(9, AgentJson.GetInt(data, "uint", 9));
        }

        /// <summary>
        ///     Verifies object/array views, cloning, merging and type predicates.
        /// </summary>
        [Fact]
        public void ObjectArrayCloneAndMerge_CoverAllBranches()
        {
            Dictionary<string, object> nested = new Dictionary<string, object> { ["x"] = 1L };
            List<object> list = new List<object> { "a", new Dictionary<string, object> { ["y"] = 2L } };
            Dictionary<string, object> data = new Dictionary<string, object>
            {
                ["obj"] = nested,
                ["arr"] = list,
                ["scalar"] = 3L
            };

            Assert.Null(AgentJson.AsObject(list));
            Assert.Null(AgentJson.AsArray(nested));
            Assert.Equal(nested, AgentJson.GetObject(data, "obj"));
            Assert.Null(AgentJson.GetObject(data, "missing"));
            Assert.Null(AgentJson.GetObject(data, "scalar"));
            Assert.Null(AgentJson.GetObject(null, "obj"));
            Assert.Equal(list, AgentJson.GetArray(data, "arr"));
            Assert.Null(AgentJson.GetArray(data, "missing"));
            Assert.Null(AgentJson.GetArray(data, "scalar"));
            Assert.Null(AgentJson.GetArray(null, "arr"));
            Assert.False(AgentJson.IsObject(null));
            Assert.False(AgentJson.IsArray(null));
            Assert.True(AgentJson.IsObject(nested));
            Assert.True(AgentJson.IsArray(list));

            Dictionary<string, object> cloned = (Dictionary<string, object>) AgentJson.Clone(data);
            Assert.NotSame(data, cloned);
            Assert.NotSame(nested, cloned["obj"]);
            List<object> clonedList = (List<object>) cloned["arr"];
            Assert.NotSame(list, clonedList);
            Assert.NotSame(list[1], clonedList[1]);
            Assert.Equal(3L, AgentJson.Clone(3L));

            Dictionary<string, object> empty = AgentJson.MergeObjects(null, null);
            Assert.Empty(empty);

            Dictionary<string, object> fromOverlay = AgentJson.MergeObjects(null, data);
            Assert.NotSame(data, fromOverlay);
            Assert.NotSame(nested, fromOverlay["obj"]);
            Assert.NotSame(list, fromOverlay["arr"]);

            Dictionary<string, object> copiedBase = AgentJson.MergeObjects(data, null);
            Assert.Equal(3L, copiedBase["scalar"]);
            Assert.NotSame(data, copiedBase);

            Dictionary<string, object> merged = AgentJson.MergeObjects(
                new Dictionary<string, object>
                {
                    ["nested"] = new Dictionary<string, object> { ["keep"] = 1L },
                    ["replaceScalar"] = 1L,
                    ["unchanged"] = "base"
                },
                new Dictionary<string, object>
                {
                    ["nested"] = new Dictionary<string, object> { ["add"] = 2L },
                    ["replaceScalar"] = new Dictionary<string, object> { ["new"] = true },
                    ["newList"] = new List<object> { 1L, 2L }
                });
            Assert.NotNull(AgentJson.GetObject(merged, "nested"));
            Assert.Equal(1L, AgentJson.GetObject(merged, "nested")["keep"]);
            Assert.Equal(2L, AgentJson.GetObject(merged, "nested")["add"]);
            Assert.True(AgentJson.IsObject(merged["replaceScalar"]));
            Assert.Equal(2, AgentJson.GetArray(merged, "newList").Count);
            Assert.Equal("base", merged["unchanged"]);
        }

        /// <summary>
        ///     Verifies serialization of every value kind, indentation and string escaping.
        /// </summary>
        [Fact]
        public void Serialize_CoversValuesIndentationAndEscapes()
        {
            Assert.Equal("null", AgentJson.Serialize(null));
            Assert.Equal("\"text\"", AgentJson.Serialize("text"));
            Assert.Equal("true", AgentJson.Serialize(true));
            Assert.Equal("false", AgentJson.Serialize(false));
            Assert.Equal("42", AgentJson.Serialize(42L));
            Assert.Equal("7", AgentJson.Serialize(7));
            Assert.Equal("1.5", AgentJson.Serialize(1.5f));
            Assert.Equal("2.25", AgentJson.Serialize(2.25d));
            Assert.Equal("12.5", AgentJson.Serialize(12.5m));
            Assert.Equal("\"custom\"", AgentJson.Serialize(new CustomToStringValue()));
            Assert.Equal("\"\"", AgentJson.Serialize(new NullToStringValue()));
            Assert.Equal("[1,2]", AgentJson.Serialize(new[] { 1, 2 }));

            string original = "\"\\\b\f\n\r\t\u0001A/é";
            string escaped = AgentJson.Serialize(original);
            Assert.Contains("\\u0001", escaped);
            Assert.True(AgentJson.TryParse(escaped, out object roundTripped, out string error), error);
            Assert.Equal(original, roundTripped);

            Assert.Equal("{}", AgentJson.Serialize(new Dictionary<string, object>(), true));
            Assert.Equal("[]", AgentJson.Serialize(new List<object>(), true));

            SortedDictionary<string, object> multi = new SortedDictionary<string, object>
            {
                ["a"] = 1L,
                ["b"] = new List<object> { 1L, 2L }
            };
            Assert.Equal("{\"a\":1,\"b\":[1,2]}", AgentJson.Serialize(multi));
            Assert.Equal("{\n  \"a\": 1,\n  \"b\": [\n    1,\n    2\n  ]\n}", AgentJson.Serialize(multi, true));

            ArrayList nonGeneric = new ArrayList { "x", 2L };
            Assert.Equal("[\"x\",2]", AgentJson.Serialize(nonGeneric));
        }
    }
}
