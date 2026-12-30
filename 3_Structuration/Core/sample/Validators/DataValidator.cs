using System;
using System.Collections.Generic;
using System.IO;
using Alis.Core.Aspect.Data.Json;
using Alis.Core.Aspect.Data.Json.Deserialization;
using Alis.Core.Aspect.Data.Json.Exceptions;
using Alis.Core.Aspect.Data.Json.Helpers;
using Alis.Core.Aspect.Data.Json.Parsing;
using Alis.Core.Aspect.Data.Json.Serialization;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Sample.Models;
using Alis.Core.Sample.Validation;

namespace Alis.Core.Sample.Validators
{
    /// <summary>
    ///     Validates generated AOT-safe JSON serialization, parsing, file I/O and localization.
    /// </summary>
    internal static class DataValidator
    {
        /// <summary>Creates the Data validation module.</summary>
        internal static ValidationModule Create()
        {
            return new ValidationModule(
                "data",
                "Alis.Core.Aspect.Data",
                "Generated JSON models, parser/escape handling, file persistence and localization",
                new ValidationCheck(
                    "data.json-roundtrip",
                    "Generated serializers round-trip primitives, enums, arrays, collections, nested models and structs.",
                    ValidateRoundTrip),
                new ValidationCheck(
                    "data.json-parsing-errors",
                    "Parsers, escape handling and exception contracts behave as documented.",
                    ValidateParsingAndErrors),
                new ValidationCheck(
                    "data.files-localization",
                    "JSON file handler and Loc catalogs support persistence, switching, fallback and preferences.",
                    ValidateFilesAndLocalization));
        }

        /// <summary>
        /// Creates the sample config
        /// </summary>
        /// <returns>The validation config</returns>
        private static ValidationConfig CreateSampleConfig()
        {
            Guid id = Guid.Parse("8f5b4c2d-6e75-4a0f-9c3a-2f8b1d4e6a70");
            DateTime timestamp = new DateTime(2026, 12, 28, 10, 30, 15, DateTimeKind.Utc);
            return new ValidationConfig
            {
                Name = "Quote \"Name\"\nLine",
                DisplayName = "Astra Core",
                RuntimeSecret = "hidden-secret",
                Enabled = true,
                Count = 7,
                Scale = 2.5d,
                Tier = ValidationTier.Boss,
                Tags = new[] { "alpha", "beta" },
                Scores = new[] { 10, 20, 30 },
                Grid = new[,] { { 1, 2 }, { 3, 4 } },
                Notes = new List<string> { "first", "second" },
                Labels = new Dictionary<string, string> { ["team"] = "core", ["mode"] = "validation" },
                Endpoint = new ValidationEndpoint
                {
                    Url = new Uri("https://www.pabllopf.dev/core"),
                    Id = id,
                    RegisteredAt = timestamp,
                    Timeout = TimeSpan.FromSeconds(15),
                    Label = "primary"
                },
                CreatedAt = timestamp,
                Id = id
            };
        }

        /// <summary>
        /// Validates the round trip
        /// </summary>
        private static void ValidateRoundTrip()
        {
            ValidationConfig config = CreateSampleConfig();
            string json = JsonNativeAot.Serialize(config);
            AssertEx.Contains(json, "\"display_name\":\"Astra Core\"", "Custom JSON property name must be emitted.");
            AssertEx.False(json.Contains("RuntimeSecret", StringComparison.Ordinal), "Ignored property must not be serialized.");
            AssertEx.False(json.Contains("hidden-secret", StringComparison.Ordinal), "Ignored property value must not leak.");
            AssertEx.Contains(json, "\"Tier\":\"Boss\"", "Enum serialization mismatch.");
            AssertEx.Contains(json, "\"Endpoint\":{", "Nested serializable object must be embedded as JSON.");
            AssertEx.Equal(json, config.ToJson(), "Generated ToJson extension must match static facade.");

            ValidationConfig restored = JsonNativeAot.Deserialize<ValidationConfig>(json);
            AssertEx.Equal(config.Name, restored.Name, "String roundtrip mismatch.");
            AssertEx.Equal(config.DisplayName, restored.DisplayName, "Custom-name property roundtrip mismatch.");
            AssertEx.True(restored.RuntimeSecret == null, "Ignored property must remain unset after deserialization.");
            AssertEx.Equal(config.Enabled, restored.Enabled, "Bool roundtrip mismatch.");
            AssertEx.Equal(config.Count, restored.Count, "Int roundtrip mismatch.");
            AssertEx.Near((float) config.Scale, (float) restored.Scale, 0.001f, "Double roundtrip mismatch.");
            AssertEx.Equal(config.Tier, restored.Tier, "Enum roundtrip mismatch.");
            AssertEx.Equal(2, restored.Tags.Length, "String array roundtrip length mismatch.");
            AssertEx.Equal("beta", restored.Tags[1], "String array roundtrip value mismatch.");
            AssertEx.Equal(20, restored.Scores[1], "Int array roundtrip value mismatch.");
            AssertEx.Equal(4, restored.Grid[1, 1], "2D array roundtrip value mismatch.");
            AssertEx.Equal(2, restored.Notes.Count, "List roundtrip count mismatch.");
            AssertEx.Equal("second", restored.Notes[1], "List roundtrip value mismatch.");
            AssertEx.Equal("core", restored.Labels["team"], "Dictionary roundtrip value mismatch.");
            AssertEx.Equal(config.Id, restored.Id, "Guid roundtrip mismatch.");
            AssertEx.True(restored.CreatedAt == config.CreatedAt, "DateTime roundtrip mismatch.");
            AssertEx.NotNull(restored.Endpoint, "Nested object roundtrip returned null.");
            AssertEx.Equal("primary", restored.Endpoint.Label, "Nested label roundtrip mismatch.");
            AssertEx.Equal(config.Endpoint.Id, restored.Endpoint.Id, "Nested Guid roundtrip mismatch.");
            AssertEx.Equal(config.Endpoint.Url.ToString(), restored.Endpoint.Url.ToString(), "Nested Uri roundtrip mismatch.");
            AssertEx.Equal(config.Endpoint.Timeout, restored.Endpoint.Timeout, "Nested TimeSpan roundtrip mismatch.");
            AssertEx.True(restored.Endpoint.RegisteredAt == config.Endpoint.RegisteredAt, "Nested DateTime roundtrip mismatch.");
            AssertEx.Equal(restored.Name, ValidationConfig.FromJson(json).Name, "Generated FromJson helper mismatch.");

            ValidationPoint point = new ValidationPoint { X = 5, Y = 9, Tags = new[] { "north", "east" } };
            string pointJson = JsonNativeAot.Serialize(point);
            ValidationPoint restoredPoint = JsonNativeAot.Deserialize<ValidationPoint>(pointJson);
            AssertEx.Equal(5, restoredPoint.X, "Struct int roundtrip mismatch.");
            AssertEx.Equal(9, restoredPoint.Y, "Struct int roundtrip mismatch.");
            AssertEx.Equal(2, restoredPoint.Tags.Length, "Struct array roundtrip mismatch.");
            AssertEx.Equal("east", restoredPoint.Tags[1], "Struct array value mismatch.");

            IJsonSerializable serializable = config;
            AssertEx.True(serializable.GetSerializableProperties() != null, "Generated interface implementation mismatch.");
        }

        /// <summary>
        /// Validates the parsing and errors
        /// </summary>
        private static void ValidateParsingAndErrors()
        {
            const string json = "{\"name\":\"Alis\",\"count\":42,\"flag\":true,\"nested\":{\"x\":1},\"items\":[1,2],\"escaped\":\"a\\n\\\"b\\\"\"}";
            Dictionary<string, string> all = JsonNativeAot.ParseJsonToDictionary(json);
            AssertEx.Equal("Alis", all["name"], "Parser string value mismatch.");
            AssertEx.Equal("42", all["count"], "Parser number value mismatch.");
            AssertEx.Equal("true", all["flag"], "Parser bool value mismatch.");
            AssertEx.Contains(all["nested"], "x", "Parser nested object must stay raw JSON.");
            AssertEx.Contains(all["items"], "[", "Parser array must stay raw JSON.");
            AssertEx.Equal("a\n\"b\"", all["escaped"], "Parser must unescape string content.");

            Dictionary<string, string> strings = JsonNativeAot.ParseStringDictionary(json);
            AssertEx.Equal(2, strings.Count, "String dictionary must keep only string properties.");
            AssertEx.Equal("Alis", strings["name"], "String dictionary name mismatch.");
            AssertEx.Equal("a\n\"b\"", strings["escaped"], "String dictionary escaped value mismatch.");
            AssertEx.False(strings.ContainsKey("count"), "String dictionary must ignore numbers.");

            EscapeSequenceHandler handler = new EscapeSequenceHandler();
            AssertEx.True(handler.IsEscaped("a\\\"b", 2), "Odd backslash run must mark a character as escaped.");
            AssertEx.False(handler.IsEscaped("a\\\\\"b", 3), "Even backslash run must mark a character as unescaped.");
            AssertEx.False(handler.IsEscaped("abc", -1), "Out-of-range escape index must return false.");
            AssertEx.Equal("line1\nline2\t\"quoted\" \\ / A", handler.Unescape("line1\\nline2\\t\\\"quoted\\\" \\\\ \\/ \\u0041"),
                "EscapeSequenceHandler.Unescape mismatch.");

            JsonParser parser = new JsonParser(handler);
            JsonSerializer serializer = new JsonSerializer();
            JsonDeserializer deserializer = new JsonDeserializer(parser);
            ValidationConfig config = CreateSampleConfig();
            string jsonText = serializer.Serialize(config);
            AssertEx.Equal(config.Name, deserializer.Deserialize<ValidationConfig>(jsonText).Name, "Direct pipeline mismatch.");

            AssertEx.Throws<ArgumentNullException>(() => new JsonParser(null), "JsonParser must reject null handler.");
            AssertEx.Throws<ArgumentNullException>(() => new JsonDeserializer(null), "JsonDeserializer must reject null parser.");
            AssertEx.Throws<ArgumentNullException>(() => JsonNativeAot.ParseJsonToDictionary(null), "Parser null input must throw.");
            AssertEx.Throws<JsonParsingException>(() => JsonNativeAot.ParseJsonToDictionary("{\"a\" 1}"), "Malformed JSON must throw JsonParsingException.");
            AssertEx.Throws<JsonDeserializationException>(() => JsonNativeAot.Deserialize<ValidationConfig>("{\"a\" 1}"),
                "Malformed JSON deserialization must wrap the error.");
            AssertEx.Throws<ArgumentNullException>(() => JsonNativeAot.Deserialize<ValidationConfig>(null),
                "Null JSON deserialization must throw.");
            AssertEx.Throws<ArgumentNullException>(() => JsonNativeAot.Serialize<ValidationConfig>(null),
                "Null instance serialization must throw.");
            JsonSerializationException serializationFailure = AssertEx.Throws<JsonSerializationException>(
                () => serializer.Serialize(new ThrowingSerializable()),
                "Serializer failures must be wrapped in JsonSerializationException.");
            AssertEx.Contains(serializationFailure.Message, "broken-properties", "Serialization exception must preserve the cause.");
        }

        /// <summary>
        /// Validates the files and localization
        /// </summary>
        private static void ValidateFilesAndLocalization()
        {
            ValidationConfig config = CreateSampleConfig();
            string tempDirectory = Path.Combine(Path.GetTempPath(), "alis-core-sample-data-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDirectory);
            try
            {
                string relativePath = Path.GetRelativePath(Environment.CurrentDirectory, tempDirectory);
                JsonNativeAot.SerializeToFile(config, "validation", relativePath);
                string filePath = Path.Combine(tempDirectory, "validation.json");
                AssertEx.True(File.Exists(filePath), "SerializeToFile must create <name>.json.");
                AssertEx.Contains(File.ReadAllText(filePath), "\"display_name\"", "Serialized file content mismatch.");

                ValidationConfig loaded = JsonNativeAot.DeserializeFromFile<ValidationConfig>("validation", relativePath);
                AssertEx.Equal(config.Name, loaded.Name, "Deserialized file name mismatch.");
                AssertEx.Equal("primary", loaded.Endpoint.Label, "Deserialized nested file value mismatch.");
                AssertEx.Throws<FileNotFoundException>(
                    () => JsonNativeAot.DeserializeFromFile<ValidationConfig>("missing", relativePath),
                    "Missing JSON file must throw FileNotFoundException.");
                AssertEx.Throws<ArgumentNullException>(
                    () => JsonNativeAot.SerializeToFile(config, null, relativePath),
                    "Null file name must throw ArgumentNullException.");
            }
            finally
            {
                if (Directory.Exists(tempDirectory))
                {
                    Directory.Delete(tempDirectory, true);
                }
            }

            string previousLanguage = Environment.GetEnvironmentVariable("ALIS_LANGUAGE");
            try
            {
                Environment.SetEnvironmentVariable("ALIS_LANGUAGE", null);
                Loc.Reset();
                List<string> changed = new List<string>();
                Loc.LanguageChanged += language => changed.Add(language);
                Loc.RegisterLanguage("en", "English", "English",
                    new Dictionary<string, string> { ["Hello"] = "Hello", ["OnlyEnglish"] = "English only", ["Score"] = "Score: {0}" });
                Loc.RegisterLanguage("es", "Español", "Spanish",
                    new Dictionary<string, string> { ["Hello"] = "Hola", ["Score"] = "Puntuación: {0}" });
                Loc.RegisterLanguage("fr", "Français", "French",
                    "{\"Hello\":\"Bonjour\"}");

                AssertEx.Equal(3, Loc.Languages.Count, "Three languages must be registered.");
                AssertEx.Equal("es", Loc.NormalizeLanguage("ES-es"), "Language code normalization mismatch.");
                AssertEx.Equal(string.Empty, Loc.NormalizeLanguage(null), "Null language normalization must be empty.");

                string savedPreference = null;
                Loc.PreferenceSaver = code => savedPreference = code;
                Loc.PreferenceLoader = () => "fr";
                Loc.Initialize("en");
                AssertEx.Equal("fr", Loc.CurrentLanguage, "Initialize must honor the preference loader.");
                AssertEx.Equal("Bonjour", Loc.T("Hello"), "French translation mismatch.");
                AssertEx.Equal("English only", Loc.T("OnlyEnglish"), "Missing translation must fall back to fallback language.");
                AssertEx.Equal("Unknown key", Loc.T("Unknown key"), "Missing key must fall back to source text.");

                Loc.PreferenceLoader = null;
                AssertEx.True(Loc.SetLanguage("es"), "SetLanguage must accept registered languages.");
                AssertEx.Equal("es", Loc.CurrentLanguage, "SetLanguage must update current language.");
                AssertEx.Equal("es", savedPreference, "SetLanguage must persist the chosen language.");
                AssertEx.Equal("Hola", Loc.T("Hello"), "Spanish translation mismatch.");
                AssertEx.Equal("Puntuación: 42", Loc.F("Score", 42), "Format translation mismatch.");
                AssertEx.True(Loc.HasTranslation("Hello", "es"), "HasTranslation must find registered keys.");
                AssertEx.False(Loc.HasTranslation("Missing", "es"), "HasTranslation must reject missing keys.");
                AssertEx.Equal(1, Loc.GetMissingKeys("es").Count, "GetMissingKeys must compute fallback differences.");
                AssertEx.Equal("OnlyEnglish", Loc.GetMissingKeys("es")[0], "GetMissingKeys returned wrong key.");
                Loc.RegisterEntries("es", "{\"Extra\":\"Extra ES\"}");
                AssertEx.Equal("Extra ES", Loc.T("Extra"), "RegisterEntries must merge additional translations.");
                AssertEx.False(Loc.SetLanguage("de"), "Unknown language must be rejected.");
                AssertEx.True(changed.Contains("fr") && changed.Contains("es"), "LanguageChanged must raise for applied languages.");
            }
            finally
            {
                Loc.Reset();
                Environment.SetEnvironmentVariable("ALIS_LANGUAGE", previousLanguage);
            }
        }

        /// <summary>
        ///     Serializable probe whose property enumeration fails to validate serializer error wrapping.
        /// </summary>
        private sealed class ThrowingSerializable : IJsonSerializable
        {
            /// <inheritdoc />
            public IEnumerable<(string PropertyName, string Value)> GetSerializableProperties()
            {
                throw new InvalidOperationException("broken-properties");
            }
        }
    }
}
