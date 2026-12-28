//  --------------------------------------------------------------------------
//  File:AlisJson.cs
//  Alis Sample RTS - lightweight AOT JSON tree/writer over Alis.Core.Aspect.Data.Json
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Alis.Core.Aspect.Data.Json;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Core
{
    /// <summary>JSON value kind used by the sample's lightweight tree.</summary>
    internal enum JsonValueKind
    {
        /// <summary>Missing or default element.</summary>
        Undefined,
        /// <summary>JSON object.</summary>
        Object,
        /// <summary>JSON array.</summary>
        Array,
        /// <summary>JSON string.</summary>
        String,
        /// <summary>JSON number.</summary>
        Number,
        /// <summary>JSON true token.</summary>
        True,
        /// <summary>JSON false token.</summary>
        False,
        /// <summary>JSON null token.</summary>
        Null
    }

    /// <summary>One named property of a parsed JSON object.</summary>
    internal readonly struct JsonProperty
    {
        /// <summary>Creates a property pair.</summary>
        /// <param name="name">Property name.</param>
        /// <param name="value">Property value.</param>
        internal JsonProperty(string name, JsonElement value)
        {
            Name = name;
            Value = value;
        }

        /// <summary>Property name.</summary>
        public string Name { get; }

        /// <summary>Property value.</summary>
        public JsonElement Value { get; }
    }

    /// <summary>Exception thrown for invalid JSON documents.</summary>
    internal sealed class JsonException : Exception
    {
        /// <summary>Creates a JSON exception.</summary>
        /// <param name="message">Error description.</param>
        public JsonException(string message) : base(message)
        {
        }
    }

    /// <summary>Options placeholder kept for source compatibility with JSON document creation.</summary>
    internal struct JsonDocumentOptions
    {
    }

    /// <summary>Options for <see cref="JsonWriter" />.</summary>
    internal struct JsonWriterOptions
    {
        /// <summary>True to pretty-print with two-space indentation.</summary>
        public bool Indented { get; set; }
    }

    /// <summary>Parsed JSON document backed by the Alis AOT-friendly parser.</summary>
    internal sealed class JsonDocument : IDisposable
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="JsonDocument"/> class
        /// </summary>
        /// <param name="root">The root</param>
        private JsonDocument(JsonElement root)
        {
            RootElement = root;
        }

        /// <summary>Root value of the document.</summary>
        public JsonElement RootElement { get; }

        /// <summary>Parses a JSON document using the Alis JSON parser.</summary>
        /// <param name="json">JSON text.</param>
        /// <param name="options">Optional options (comments and trailing commas are always accepted).</param>
        /// <returns>The parsed document.</returns>
        public static JsonDocument Parse(string json, JsonDocumentOptions options = default)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            return new JsonDocument(AlisJsonParser.Parse(json));
        }

        /// <inheritdoc />
        public void Dispose()
        {
        }
    }

    /// <summary>Immutable JSON value parsed from an <see cref="AlisJsonNode" />.</summary>
    internal readonly struct JsonElement
    {
        /// <summary>
        /// The node
        /// </summary>
        private readonly AlisJsonNode _node;

        /// <summary>
        /// Initializes a new instance of the <see cref="JsonElement"/> class
        /// </summary>
        /// <param name="node">The node</param>
        internal JsonElement(AlisJsonNode node)
        {
            _node = node;
        }

        /// <summary>Kind of this JSON value.</summary>
        public JsonValueKind ValueKind => _node?.Kind ?? JsonValueKind.Undefined;

        /// <summary>Finds a property by exact name.</summary>
        /// <param name="name">Property name.</param>
        /// <param name="value">Matching value.</param>
        /// <returns>True when found.</returns>
        public bool TryGetProperty(string name, out JsonElement value)
        {
            if (_node?.Properties != null && name != null)
            {
                for (int i = 0; i < _node.Properties.Count; i++)
                {
                    if (string.Equals(_node.Properties[i].Name, name, StringComparison.Ordinal))
                    {
                        value = _node.Properties[i].Value;
                        return true;
                    }
                }
            }

            value = default;
            return false;
        }

        /// <summary>Returns a property by exact name or throws when missing.</summary>
        /// <param name="name">Property name.</param>
        /// <returns>Matching value.</returns>
        public JsonElement GetProperty(string name)
        {
            if (TryGetProperty(name, out JsonElement value))
            {
                return value;
            }

            throw new JsonException("Missing JSON property '" + name + "'.");
        }

        /// <summary>Enumerates properties in document order.</summary>
        /// <returns>Properties of an object, or an empty sequence.</returns>
        public IEnumerable<JsonProperty> EnumerateObject()
        {
            if (_node?.Properties != null)
            {
                for (int i = 0; i < _node.Properties.Count; i++)
                {
                    yield return _node.Properties[i];
                }
            }
        }

        /// <summary>Enumerates array items in document order.</summary>
        /// <returns>Items of an array, or an empty sequence.</returns>
        public IEnumerable<JsonElement> EnumerateArray()
        {
            if (_node?.Items != null)
            {
                for (int i = 0; i < _node.Items.Count; i++)
                {
                    yield return _node.Items[i];
                }
            }
        }

        /// <summary>Returns the string value, or null when this is not a string.</summary>
        /// <returns>Unescaped string value.</returns>
        public string GetString()
        {
            return ValueKind == JsonValueKind.String ? _node.Text : null;
        }

        /// <summary>Returns the boolean value.</summary>
        /// <returns>True for true, false for false.</returns>
        public bool GetBoolean()
        {
            if (ValueKind == JsonValueKind.True) return true;
            if (ValueKind == JsonValueKind.False) return false;
            throw new JsonException("JSON value is not a boolean.");
        }

        /// <summary>Reads a JSON number as a 32-bit integer.</summary>
        /// <returns>Parsed integer.</returns>
        public int GetInt32()
        {
            if (TryGetInt32(out int value))
            {
                return value;
            }

            throw new JsonException("JSON value is not a 32-bit integer.");
        }

        /// <summary>Reads a JSON number as a double.</summary>
        /// <returns>Parsed double.</returns>
        public double GetDouble()
        {
            if (TryGetDouble(out double value))
            {
                return value;
            }

            throw new JsonException("JSON value is not a number.");
        }

        /// <summary>Attempts to read a JSON number as a 32-bit integer.</summary>
        /// <param name="value">Parsed integer.</param>
        /// <returns>True on success.</returns>
        public bool TryGetInt32(out int value)
        {
            value = 0;
            if (ValueKind != JsonValueKind.Number || !IsIntegerToken(_node.Text))
            {
                return false;
            }

            return int.TryParse(_node.Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>Attempts to read a JSON number as an unsigned 64-bit integer.</summary>
        /// <param name="value">Parsed value.</param>
        /// <returns>True on success.</returns>
        public bool TryGetUInt64(out ulong value)
        {
            value = 0;
            if (ValueKind != JsonValueKind.Number || !IsIntegerToken(_node.Text) || _node.Text.StartsWith("-", StringComparison.Ordinal))
            {
                return false;
            }

            return ulong.TryParse(_node.Text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>Attempts to read a JSON number as a single-precision float.</summary>
        /// <param name="value">Parsed value.</param>
        /// <returns>True on success.</returns>
        public bool TryGetSingle(out float value)
        {
            value = 0f;
            if (ValueKind != JsonValueKind.Number)
            {
                return false;
            }

            return float.TryParse(_node.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>Attempts to read a JSON number as a double.</summary>
        /// <param name="value">Parsed value.</param>
        /// <returns>True on success.</returns>
        public bool TryGetDouble(out double value)
        {
            value = 0d;
            if (ValueKind != JsonValueKind.Number)
            {
                return false;
            }

            return double.TryParse(_node.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>
        /// Ises the integer token using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The bool</returns>
        private static bool IsIntegerToken(string text)
        {
            return !string.IsNullOrEmpty(text) && text.IndexOfAny(new[] { '.', 'e', 'E' }) < 0;
        }
    }

    /// <summary>Internal tree node backing <see cref="JsonElement" />.</summary>
    internal sealed class AlisJsonNode
    {
        /// <summary>
        /// The undefined
        /// </summary>
        public JsonValueKind Kind = JsonValueKind.Undefined;
        /// <summary>
        /// The empty
        /// </summary>
        public string Text = string.Empty;
        /// <summary>
        /// The properties
        /// </summary>
        public List<JsonProperty> Properties;
        /// <summary>
        /// The items
        /// </summary>
        public List<JsonElement> Items;
    }

    /// <summary>Parses JSON through the Alis AOT-friendly parser and builds a small typed tree.</summary>
    internal static class AlisJsonParser
    {
        /// <summary>
        /// Parses the json
        /// </summary>
        /// <param name="json">The json</param>
        /// <exception cref="JsonException">The JSON root must be an object or an array.</exception>
        /// <returns>The json element</returns>
        internal static JsonElement Parse(string json)
        {
            string clean = StripCommentsAndTrailingCommas(json.TrimStart('\uFEFF')).Trim();
            if (clean.Length == 0 || (clean[0] != '{' && clean[0] != '['))
            {
                throw new JsonException("The JSON root must be an object or an array.");
            }

            string root = ExtractRootToken(clean);
            return ParseRaw(root);
        }

        /// <summary>
        /// Parses the raw using the specified raw
        /// </summary>
        /// <param name="raw">The raw</param>
        /// <exception cref="JsonException"></exception>
        /// <exception cref="JsonException">Unexpected empty JSON value.</exception>
        /// <returns>The json element</returns>
        private static JsonElement ParseRaw(string raw)
        {
            string token = raw.Trim();
            if (token.Length == 0)
            {
                throw new JsonException("Unexpected empty JSON value.");
            }

            char first = token[0];
            if (first == '{')
            {
                return ParseObject(token);
            }

            if (first == '[')
            {
                return ParseArray(token);
            }

            if (first == '"')
            {
                Dictionary<string, string> wrapper = JsonNativeAot.ParseStringDictionary("{\"v\":" + token + "}");
                return Node(JsonValueKind.String, wrapper.TryGetValue("v", out string value) ? value : string.Empty);
            }

            if (token == "true")
            {
                return Node(JsonValueKind.True);
            }

            if (token == "false")
            {
                return Node(JsonValueKind.False);
            }

            if (token == "null")
            {
                return Node(JsonValueKind.Null);
            }

            if (first == '-' || (first >= '0' && first <= '9'))
            {
                return Node(JsonValueKind.Number, token);
            }

            throw new JsonException("Unexpected JSON token '" + token + "'.");
        }

        /// <summary>
        /// Parses the object using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <exception cref="JsonException"></exception>
        /// <returns>The json element</returns>
        private static JsonElement ParseObject(string json)
        {
            Dictionary<string, string> all;
            Dictionary<string, string> strings;
            try
            {
                all = JsonNativeAot.ParseJsonToDictionary(json);
                strings = JsonNativeAot.ParseStringDictionary(json);
            }
            catch (Exception exception) when (!(exception is JsonException))
            {
                throw new JsonException("Invalid JSON object: " + exception.Message);
            }

            AlisJsonNode node = new AlisJsonNode
            {
                Kind = JsonValueKind.Object,
                Properties = new List<JsonProperty>(all.Count)
            };
            foreach (KeyValuePair<string, string> pair in all)
            {
                JsonElement value;
                if (strings.TryGetValue(pair.Key, out string text))
                {
                    value = Node(JsonValueKind.String, text);
                }
                else
                {
                    value = ParseRaw(pair.Value);
                }

                node.Properties.Add(new JsonProperty(pair.Key, value));
            }

            return new JsonElement(node);
        }

        /// <summary>
        /// Parses the array using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <exception cref="JsonException">Unexpected content after JSON array.</exception>
        /// <exception cref="JsonException">Unterminated JSON array.</exception>
        /// <returns>The json element</returns>
        private static JsonElement ParseArray(string json)
        {
            AlisJsonNode node = new AlisJsonNode
            {
                Kind = JsonValueKind.Array,
                Items = new List<JsonElement>()
            };
            int index = 1;
            int start = index;
            int depth = 0;
            bool inString = false;
            bool escaped = false;
            int length = json.Length;
            while (index < length)
            {
                char current = json[index];
                if (inString)
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (current == '\\')
                    {
                        escaped = true;
                    }
                    else if (current == '"')
                    {
                        inString = false;
                    }

                    index++;
                    continue;
                }

                if (current == '"')
                {
                    inString = true;
                }
                else if (current == '{' || current == '[')
                {
                    depth++;
                }
                else if (current == '}' || current == ']')
                {
                    if (current == ']' && depth == 0)
                    {
                        AddArrayItem(node, json, start, index);
                        index++;
                        if (json.Substring(index).Trim().Length > 0)
                        {
                            throw new JsonException("Unexpected content after JSON array.");
                        }

                        return new JsonElement(node);
                    }

                    depth--;
                }
                else if (current == ',' && depth == 0)
                {
                    AddArrayItem(node, json, start, index);
                    start = index + 1;
                }

                index++;
            }

            throw new JsonException("Unterminated JSON array.");
        }

        /// <summary>
        /// Adds the array item using the specified node
        /// </summary>
        /// <param name="node">The node</param>
        /// <param name="json">The json</param>
        /// <param name="start">The start</param>
        /// <param name="end">The end</param>
        private static void AddArrayItem(AlisJsonNode node, string json, int start, int end)
        {
            if (end <= start)
            {
                return;
            }

            string item = json.Substring(start, end - start).Trim();
            if (item.Length > 0)
            {
                node.Items.Add(ParseRaw(item));
            }
        }

        /// <summary>
        /// Nodes the kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="text">The text</param>
        /// <returns>The json element</returns>
        private static JsonElement Node(JsonValueKind kind, string text = "")
        {
            return new JsonElement(new AlisJsonNode { Kind = kind, Text = text ?? string.Empty });
        }

        /// <summary>
        /// Extracts the root token using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <exception cref="JsonException">Unexpected closing JSON delimiter.</exception>
        /// <exception cref="JsonException">Unexpected content after the JSON root value.</exception>
        /// <exception cref="JsonException">Unterminated JSON document.</exception>
        /// <returns>The string</returns>
        private static string ExtractRootToken(string json)
        {
            int index = 0;
            int depth = 0;
            bool inString = false;
            bool escaped = false;
            while (index < json.Length)
            {
                char current = json[index];
                if (inString)
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (current == '\\')
                    {
                        escaped = true;
                    }
                    else if (current == '"')
                    {
                        inString = false;
                    }
                }
                else
                {
                    if (current == '"')
                    {
                        inString = true;
                    }
                    else if (current == '{' || current == '[')
                    {
                        depth++;
                    }
                    else if (current == '}' || current == ']')
                    {
                        depth--;
                        if (depth == 0)
                        {
                            if (json.Substring(index + 1).Trim().Length > 0)
                            {
                                throw new JsonException("Unexpected content after the JSON root value.");
                            }

                            return json.Substring(0, index + 1);
                        }

                        if (depth < 0)
                        {
                            throw new JsonException("Unexpected closing JSON delimiter.");
                        }
                    }
                }

                index++;
            }

            throw new JsonException("Unterminated JSON document.");
        }

        /// <summary>
        /// Strips the comments and trailing commas using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <exception cref="JsonException">Unterminated JSON comment.</exception>
        /// <returns>The string</returns>
        private static string StripCommentsAndTrailingCommas(string json)
        {
            StringBuilder withoutComments = new StringBuilder(json.Length);
            bool inString = false;
            bool escaped = false;
            for (int i = 0; i < json.Length; i++)
            {
                char current = json[i];
                if (inString)
                {
                    withoutComments.Append(current);
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (current == '\\')
                    {
                        escaped = true;
                    }
                    else if (current == '"')
                    {
                        inString = false;
                    }

                    continue;
                }

                if (current == '"')
                {
                    inString = true;
                    withoutComments.Append(current);
                    continue;
                }

                if (current == '/' && i + 1 < json.Length && json[i + 1] == '/')
                {
                    i += 2;
                    while (i < json.Length && json[i] != '\n' && json[i] != '\r')
                    {
                        i++;
                    }

                    if (i < json.Length)
                    {
                        withoutComments.Append(json[i]);
                    }

                    continue;
                }

                if (current == '/' && i + 1 < json.Length && json[i + 1] == '*')
                {
                    i += 2;
                    while (i + 1 < json.Length && !(json[i] == '*' && json[i + 1] == '/'))
                    {
                        i++;
                    }

                    if (i + 1 >= json.Length)
                    {
                        throw new JsonException("Unterminated JSON comment.");
                    }

                    i++;
                    continue;
                }

                withoutComments.Append(current);
            }

            string source = withoutComments.ToString();
            StringBuilder clean = new StringBuilder(source.Length);
            inString = false;
            escaped = false;
            for (int i = 0; i < source.Length; i++)
            {
                char current = source[i];
                if (inString)
                {
                    clean.Append(current);
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (current == '\\')
                    {
                        escaped = true;
                    }
                    else if (current == '"')
                    {
                        inString = false;
                    }

                    continue;
                }

                if (current == '"')
                {
                    inString = true;
                    clean.Append(current);
                    continue;
                }

                if (current == ',')
                {
                    int next = i + 1;
                    while (next < source.Length && char.IsWhiteSpace(source[next]))
                    {
                        next++;
                    }

                    if (next < source.Length && (source[next] == '}' || source[next] == ']'))
                    {
                        continue;
                    }
                }

                clean.Append(current);
            }

            return clean.ToString();
        }
    }

    /// <summary>Compact/indented JSON writer used instead of System.Text.Json writers.</summary>
    internal sealed class JsonWriter : IDisposable
    {
        /// <summary>
        /// The scope class
        /// </summary>
        private sealed class Scope
        {
            /// <summary>
            /// The is array
            /// </summary>
            public bool IsArray;
            /// <summary>
            /// The has items
            /// </summary>
            public bool HasItems;
        }

        /// <summary>
        /// The stream
        /// </summary>
        private readonly Stream _stream;
        /// <summary>
        /// The indented
        /// </summary>
        private readonly bool _indented;
        /// <summary>
        /// The string builder
        /// </summary>
        private readonly StringBuilder _builder = new StringBuilder();
        /// <summary>
        /// The scope
        /// </summary>
        private readonly Stack<Scope> _scopes = new Stack<Scope>();
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;

        /// <summary>Creates a writer over a stream.</summary>
        /// <param name="stream">Destination stream.</param>
        /// <param name="options">Formatting options.</param>
        public JsonWriter(Stream stream, JsonWriterOptions options = default)
        {
            _stream = stream ?? throw new ArgumentNullException(nameof(stream));
            _indented = options.Indented;
        }

        /// <summary>Starts an object value.</summary>
        /// <param name="name">Optional property name.</param>
        public void WriteStartObject(string name = null)
        {
            BeforeValue(name);
            _builder.Append('{');
            _scopes.Push(new Scope { IsArray = false });
        }

        /// <summary>Ends the current object.</summary>
        public void WriteEndObject()
        {
            EndScope('}');
        }

        /// <summary>Starts an array value.</summary>
        /// <param name="name">Optional property name.</param>
        public void WriteStartArray(string name = null)
        {
            BeforeValue(name);
            _builder.Append('[');
            _scopes.Push(new Scope { IsArray = true });
        }

        /// <summary>Ends the current array.</summary>
        public void WriteEndArray()
        {
            EndScope(']');
        }

        /// <summary>Writes a named string property.</summary>
        /// <param name="name">Property name.</param>
        /// <param name="value">String value.</param>
        public void WriteString(string name, string value)
        {
            BeforeValue(name);
            AppendQuoted(value ?? string.Empty);
        }

        /// <summary>Writes a string array/property value.</summary>
        /// <param name="value">String value.</param>
        public void WriteStringValue(string value)
        {
            BeforeValue(null);
            AppendQuoted(value ?? string.Empty);
        }

        /// <summary>Writes a named integer property.</summary>
        /// <param name="name">Property name.</param>
        /// <param name="value">Integer value.</param>
        public void WriteNumber(string name, int value)
        {
            BeforeValue(name);
            _builder.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Writes a named unsigned integer property.</summary>
        /// <param name="name">Property name.</param>
        /// <param name="value">Integer value.</param>
        public void WriteNumber(string name, uint value)
        {
            BeforeValue(name);
            _builder.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Writes a named 64-bit integer property.</summary>
        /// <param name="name">Property name.</param>
        /// <param name="value">Integer value.</param>
        public void WriteNumber(string name, long value)
        {
            BeforeValue(name);
            _builder.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Writes a named unsigned 64-bit integer property.</summary>
        /// <param name="name">Property name.</param>
        /// <param name="value">Integer value.</param>
        public void WriteNumber(string name, ulong value)
        {
            BeforeValue(name);
            _builder.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Writes a named float property.</summary>
        /// <param name="name">Property name.</param>
        /// <param name="value">Numeric value.</param>
        public void WriteNumber(string name, float value)
        {
            BeforeValue(name);
            _builder.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        /// <summary>Writes a named double property.</summary>
        /// <param name="name">Property name.</param>
        /// <param name="value">Numeric value.</param>
        public void WriteNumber(string name, double value)
        {
            BeforeValue(name);
            _builder.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        /// <summary>Writes an integer array value.</summary>
        /// <param name="value">Integer value.</param>
        public void WriteNumberValue(int value)
        {
            BeforeValue(null);
            _builder.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Writes a float array value.</summary>
        /// <param name="value">Numeric value.</param>
        public void WriteNumberValue(float value)
        {
            BeforeValue(null);
            _builder.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        /// <summary>Writes a named boolean property.</summary>
        /// <param name="name">Property name.</param>
        /// <param name="value">Boolean value.</param>
        public void WriteBoolean(string name, bool value)
        {
            BeforeValue(name);
            _builder.Append(value ? "true" : "false");
        }

        /// <summary>Writes a boolean array value.</summary>
        /// <param name="value">Boolean value.</param>
        public void WriteBooleanValue(bool value)
        {
            BeforeValue(null);
            _builder.Append(value ? "true" : "false");
        }

        /// <summary>Flushes the generated JSON text to the destination stream.</summary>
        public void Flush()
        {
            if (_stream == null || _builder.Length == 0)
            {
                return;
            }

            byte[] bytes = Encoding.UTF8.GetBytes(_builder.ToString());
            _stream.Write(bytes, 0, bytes.Length);
            _builder.Clear();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            Flush();
            _disposed = true;
        }

        /// <summary>
        /// Befores the value using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        private void BeforeValue(string name)
        {
            if (_scopes.Count > 0)
            {
                Scope scope = _scopes.Peek();
                if (scope.HasItems)
                {
                    _builder.Append(',');
                }

                if (_indented)
                {
                    _builder.Append('\n');
                    _builder.Append(' ', _scopes.Count * 2);
                }

                scope.HasItems = true;
            }

            if (name != null)
            {
                AppendQuoted(name);
                _builder.Append(_indented ? ": " : ":");
            }
        }

        /// <summary>
        /// Ends the scope using the specified closing
        /// </summary>
        /// <param name="closing">The closing</param>
        /// <exception cref="JsonException">No open JSON container to close.</exception>
        private void EndScope(char closing)
        {
            if (_scopes.Count == 0)
            {
                throw new JsonException("No open JSON container to close.");
            }

            Scope scope = _scopes.Pop();
            if (_indented && scope.HasItems)
            {
                _builder.Append('\n');
                _builder.Append(' ', _scopes.Count * 2);
            }

            _builder.Append(closing);
        }

        /// <summary>
        /// Appends the quoted using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        private void AppendQuoted(string value)
        {
            _builder.Append('"');
            for (int i = 0; i < value.Length; i++)
            {
                char current = value[i];
                switch (current)
                {
                    case '"': _builder.Append("\\\""); break;
                    case '\\': _builder.Append("\\\\"); break;
                    case '\b': _builder.Append("\\b"); break;
                    case '\f': _builder.Append("\\f"); break;
                    case '\n': _builder.Append("\\n"); break;
                    case '\r': _builder.Append("\\r"); break;
                    case '\t': _builder.Append("\\t"); break;
                    default:
                        if (current < 0x20)
                        {
                            _builder.Append("\\u");
                            _builder.Append(((int) current).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            _builder.Append(current);
                        }

                        break;
                }
            }

            _builder.Append('"');
        }
    }
}
