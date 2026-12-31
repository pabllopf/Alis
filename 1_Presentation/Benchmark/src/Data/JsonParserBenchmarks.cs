// --------------------------------------------------------------------------
//  File:JsonParserBenchmarks.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Core.Aspect.Data.Json.Helpers;
using Alis.Core.Aspect.Data.Json.Parsing;
using BenchmarkDotNet.Attributes;

namespace Alis.Benchmark.Data
{
    /// <summary>
    ///     Benchmarks for the AOT-safe JSON parser string reading paths.
    /// </summary>
    public class JsonParserBenchmarks
    {
        /// <summary>
        ///     A JSON object with plain string keys and values.
        /// </summary>
        private const string PlainJson = "{\"name\":\"Alis Engine\",\"version\":\"1.5.6\",\"platform\":\"desktop\",\"renderer\":\"opengl\",\"language\":\"csharp\",\"mode\":\"release\",\"status\":\"ready\"}";

        /// <summary>
        ///     A JSON object with escaped and unicode string values.
        /// </summary>
        private const string EscapedJson = "{\"message\":\"line\\nbreak \\\"quoted\\\" slash\\\\value\",\"unicode\":\"\\u0041\\u0042\\u0043\",\"path\":\"C:\\\\Users\\\\Alis\"}";

        /// <summary>
        ///     The parser under test.
        /// </summary>
        private readonly JsonParser _parser = new JsonParser(new EscapeSequenceHandler());

        /// <summary>
        ///     Parses a JSON object containing plain quoted strings.
        /// </summary>
        /// <returns>The number of parsed properties.</returns>
        [Benchmark(Baseline = true)]
        public int ParseToDictionary_PlainStrings()
        {
            Dictionary<string, string> result = _parser.ParseToDictionary(PlainJson);
            return result.Count;
        }

        /// <summary>
        ///     Parses a JSON object containing escaped and unicode strings.
        /// </summary>
        /// <returns>The number of parsed properties.</returns>
        [Benchmark]
        public int ParseToDictionary_EscapedStrings()
        {
            Dictionary<string, string> result = _parser.ParseToDictionary(EscapedJson);
            return result.Count;
        }

        /// <summary>
        ///     Parses only string properties through the string-dictionary path.
        /// </summary>
        /// <returns>The number of parsed string properties.</returns>
        [Benchmark]
        public int ParseStringDictionary_PlainStrings()
        {
            Dictionary<string, string> result = _parser.ParseStringDictionary(PlainJson);
            return result.Count;
        }
    }
}
