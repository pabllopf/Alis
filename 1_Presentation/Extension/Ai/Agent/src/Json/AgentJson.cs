using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace Alis.Extension.Ai.Agent
{
    /// <summary>
    ///     Dependency-free JSON parser and writer used by the MCP server, project agent settings
    ///     and generated OpenCode configuration files. Supports JSONC comments when reading.
    /// </summary>
    public static class AgentJson
    {
        /// <summary>Parses JSON text into dictionaries, lists, strings, numbers, booleans and null.</summary>
        public static bool TryParse(string json, out object value, out string error)
        {
            value = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "JSON text is empty.";
                return false;
            }

            try
            {
                int index = 0;
                value = ParseValue(json, ref index);
                SkipWhitespace(json, ref index);
                if (index != json.Length)
                {
                    error = "Unexpected trailing JSON content at position " +
                            index.ToString(CultureInfo.InvariantCulture) + ".";
                    value = null;
                    return false;
                }

                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                value = null;
                return false;
            }
        }

        /// <summary>Serializes a JSON value tree. Set <paramref name="indented" /> for readable files.</summary>
        public static string Serialize(object value, bool indented = false)
        {
            StringBuilder builder = new StringBuilder(256);
            WriteValue(builder, value, indented, 0);
            return builder.ToString();
        }

        /// <summary>Parses a JSON value or returns null when invalid.</summary>
        public static object ParseOrNull(string json)
        {
            return TryParse(json, out object value, out _) ? value : null;
        }

        /// <summary>Returns a dictionary view for an object value or null.</summary>
        public static Dictionary<string, object> AsObject(object value)
        {
            return value as Dictionary<string, object>;
        }

        /// <summary>Returns a list view for an array value or null.</summary>
        public static List<object> AsArray(object value)
        {
            return value as List<object>;
        }

        /// <summary>Reads a string value from a JSON object with a fallback.</summary>
        public static string GetString(Dictionary<string, object> data, string key, string fallback = "")
        {
            if (data == null || !data.TryGetValue(key, out object value) || value == null)
            {
                return fallback;
            }

            if (value is string text)
            {
                return text;
            }

            if (value is bool boolean)
            {
                return boolean ? "true" : "false";
            }

            if (value is IFormattable formattable)
            {
                return formattable.ToString(null, CultureInfo.InvariantCulture);
            }

            return value.ToString() ?? fallback;
        }

        /// <summary>Reads a boolean value from a JSON object with a fallback.</summary>
        public static bool GetBool(Dictionary<string, object> data, string key, bool fallback)
        {
            if (data == null || !data.TryGetValue(key, out object value) || value == null)
            {
                return fallback;
            }

            if (value is bool boolean)
            {
                return boolean;
            }

            if (value is string text && bool.TryParse(text, out bool parsed))
            {
                return parsed;
            }

            return fallback;
        }

        /// <summary>Reads an integer value from a JSON object with a fallback.</summary>
        public static int GetInt(Dictionary<string, object> data, string key, int fallback)
        {
            if (data == null || !data.TryGetValue(key, out object value) || value == null)
            {
                return fallback;
            }

            if (value is long longValue)
            {
                if (longValue > int.MaxValue)
                {
                    return int.MaxValue;
                }

                if (longValue < int.MinValue)
                {
                    return int.MinValue;
                }

                return (int) longValue;
            }

            if (value is int intValue)
            {
                return intValue;
            }

            if (value is double doubleValue)
            {
                return (int) Math.Round(doubleValue);
            }

            if (value is string text && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                return parsed;
            }

            return fallback;
        }

        /// <summary>Reads a nested object value or returns null when absent or mistyped.</summary>
        [SuppressMessage("SonarAnalyzer.CSharp", "S1168", Justification = "Null indicates a missing or mistyped property and is part of the public contract")]
        public static Dictionary<string, object> GetObject(Dictionary<string, object> data, string key)
        {
            if (data != null && data.TryGetValue(key, out object value))
            {
                return value as Dictionary<string, object>;
            }

            return null;
        }

        /// <summary>Reads an array value or returns null when absent or mistyped.</summary>
        [SuppressMessage("SonarAnalyzer.CSharp", "S1168", Justification = "Null indicates a missing or mistyped property and is part of the public contract")]
        public static List<object> GetArray(Dictionary<string, object> data, string key)
        {
            if (data != null && data.TryGetValue(key, out object value))
            {
                return value as List<object>;
            }

            return null;
        }

        /// <summary>Creates a deep copy of a JSON value tree.</summary>
        public static object Clone(object value)
        {
            if (value is Dictionary<string, object> source)
            {
                Dictionary<string, object> copy = new Dictionary<string, object>(StringComparer.Ordinal);
                foreach (KeyValuePair<string, object> pair in source)
                {
                    copy[pair.Key] = Clone(pair.Value);
                }

                return copy;
            }

            if (value is List<object> list)
            {
                List<object> copy = new List<object>(list.Count);
                for (int i = 0; i < list.Count; i++)
                {
                    copy.Add(Clone(list[i]));
                }

                return copy;
            }

            return value;
        }

        /// <summary>Recursively merges <paramref name="overlay" /> into a copy of <paramref name="baseObject" />.</summary>
        public static Dictionary<string, object> MergeObjects(Dictionary<string, object> baseObject,
            Dictionary<string, object> overlay)
        {
            Dictionary<string, object> result = baseObject != null
                ? (Dictionary<string, object>) Clone(baseObject)
                : new Dictionary<string, object>(StringComparer.Ordinal);
            if (overlay == null)
            {
                return result;
            }

            foreach (KeyValuePair<string, object> pair in overlay)
            {
                if (pair.Value is Dictionary<string, object> overlayObject &&
                    result.TryGetValue(pair.Key, out object existing) &&
                    existing is Dictionary<string, object> existingObject)
                {
                    result[pair.Key] = MergeObjects(existingObject, overlayObject);
                }
                else
                {
                    result[pair.Key] = Clone(pair.Value);
                }
            }

            return result;
        }

        /// <summary>Gets whether a value is a non-empty JSON object.</summary>
        public static bool IsObject(object value) => value is Dictionary<string, object>;

        /// <summary>Gets whether a value is a JSON array.</summary>
        public static bool IsArray(object value) => value is List<object>;

        /// <summary>
        /// Parses the value using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="index">The index</param>
        /// <exception cref="FormatException"></exception>
        /// <exception cref="FormatException">Unexpected end of JSON.</exception>
        /// <returns>The object</returns>
        private static object ParseValue(string json, ref int index)
        {
            SkipWhitespace(json, ref index);
            if (index >= json.Length)
            {
                throw new FormatException("Unexpected end of JSON.");
            }

            char c = json[index];
            switch (c)
            {
                case '{':
                    return ParseObject(json, ref index);
                case '[':
                    return ParseArray(json, ref index);
                case '"':
                    return ParseString(json, ref index);
                case 't':
                    ExpectLiteral(json, ref index, "true");
                    return true;
                case 'f':
                    ExpectLiteral(json, ref index, "false");
                    return false;
                case 'n':
                    ExpectLiteral(json, ref index, "null");
                    return null;
                default:
                    if (c == '-' || char.IsDigit(c))
                    {
                        return ParseNumber(json, ref index);
                    }

                    throw new FormatException("Unexpected JSON token '" + c + "' at position " +
                                              index.ToString(CultureInfo.InvariantCulture) + ".");
            }
        }

        /// <summary>
        /// Parses the object using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="index">The index</param>
        /// <exception cref="FormatException">Unterminated JSON object.</exception>
        /// <returns>A dictionary of string and object</returns>
        private static Dictionary<string, object> ParseObject(string json, ref int index)
        {
            Dictionary<string, object> result = new Dictionary<string, object>(StringComparer.Ordinal);
            index++;
            SkipWhitespace(json, ref index);
            if (index < json.Length && json[index] == '}')
            {
                index++;
                return result;
            }

            while (index < json.Length)
            {
                SkipWhitespace(json, ref index);
                string key = ParseString(json, ref index);
                SkipWhitespace(json, ref index);
                ExpectCharacter(json, ref index, ':');
                result[key] = ParseValue(json, ref index);
                SkipWhitespace(json, ref index);
                if (index < json.Length && json[index] == ',')
                {
                    index++;
                    SkipWhitespace(json, ref index);
                    if (index < json.Length && json[index] == '}')
                    {
                        index++;
                        return result;
                    }

                    continue;
                }

                ExpectCharacter(json, ref index, '}');
                return result;
            }

            throw new FormatException("Unterminated JSON object.");
        }

        /// <summary>
        /// Parses the array using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="index">The index</param>
        /// <exception cref="FormatException">Unterminated JSON array.</exception>
        /// <returns>A list of object</returns>
        private static List<object> ParseArray(string json, ref int index)
        {
            List<object> result = new List<object>();
            index++;
            SkipWhitespace(json, ref index);
            if (index < json.Length && json[index] == ']')
            {
                index++;
                return result;
            }

            while (index < json.Length)
            {
                result.Add(ParseValue(json, ref index));
                SkipWhitespace(json, ref index);
                if (index < json.Length && json[index] == ',')
                {
                    index++;
                    SkipWhitespace(json, ref index);
                    if (index < json.Length && json[index] == ']')
                    {
                        index++;
                        return result;
                    }

                    continue;
                }

                ExpectCharacter(json, ref index, ']');
                return result;
            }

            throw new FormatException("Unterminated JSON array.");
        }

        /// <summary>
        /// Parses the string using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="index">The index</param>
        /// <exception cref="FormatException"></exception>
        /// <exception cref="FormatException">Incomplete unicode escape sequence.</exception>
        /// <exception cref="FormatException">Invalid unicode escape sequence.</exception>
        /// <exception cref="FormatException">Unterminated JSON escape sequence.</exception>
        /// <exception cref="FormatException">Unterminated JSON string.</exception>
        /// <returns>The string</returns>
        private static string ParseString(string json, ref int index)
        {
            ExpectCharacter(json, ref index, '"');
            StringBuilder builder = new StringBuilder();
            while (index < json.Length)
            {
                char c = json[index++];
                if (c == '"')
                {
                    return builder.ToString();
                }

                if (c != '\\')
                {
                    builder.Append(c);
                    continue;
                }

                if (index >= json.Length)
                {
                    throw new FormatException("Unterminated JSON escape sequence.");
                }

                char escaped = json[index++];
                switch (escaped)
                {
                    case '"':
                        builder.Append('"');
                        break;
                    case '\\':
                        builder.Append('\\');
                        break;
                    case '/':
                        builder.Append('/');
                        break;
                    case 'b':
                        builder.Append('\b');
                        break;
                    case 'f':
                        builder.Append('\f');
                        break;
                    case 'n':
                        builder.Append('\n');
                        break;
                    case 'r':
                        builder.Append('\r');
                        break;
                    case 't':
                        builder.Append('\t');
                        break;
                    case 'u':
                        if (index + 4 > json.Length)
                        {
                            throw new FormatException("Incomplete unicode escape sequence.");
                        }

                        string hex = json.Substring(index, 4);
                        if (!ushort.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ushort code))
                        {
                            throw new FormatException("Invalid unicode escape sequence.");
                        }

                        builder.Append((char) code);
                        index += 4;
                        break;
                    default:
                        throw new FormatException("Unsupported JSON escape sequence: \\" + escaped);
                }
            }

            throw new FormatException("Unterminated JSON string.");
        }

        /// <summary>
        /// Parses the number using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="index">The index</param>
        /// <exception cref="FormatException"></exception>
        /// <exception cref="FormatException">Invalid JSON number.</exception>
        /// <returns>The object</returns>
        private static object ParseNumber(string json, ref int index)
        {
            int start = index;
            if (json[index] == '-')
            {
                index++;
            }

            SkipDigits(json, ref index);
            bool floating = false;
            if (index < json.Length && json[index] == '.')
            {
                floating = true;
                index++;
                SkipDigits(json, ref index);
            }

            if (index < json.Length && (json[index] == 'e' || json[index] == 'E'))
            {
                floating = true;
                ReadExponent(json, ref index);
            }

            return ConvertNumber(json.Substring(start, index - start), floating);
        }

        /// <summary>Advances the index over consecutive decimal digits.</summary>
        private static void SkipDigits(string json, ref int index)
        {
            while (index < json.Length && char.IsDigit(json[index]))
            {
                index++;
            }
        }

        /// <summary>Reads a numeric exponent suffix including its optional sign.</summary>
        private static void ReadExponent(string json, ref int index)
        {
            index++;
            if (index < json.Length && (json[index] == '+' || json[index] == '-'))
            {
                index++;
            }

            SkipDigits(json, ref index);
        }

        /// <summary>Converts a validated numeric token into its long or double representation.</summary>
        private static object ConvertNumber(string raw, bool floating)
        {
            if (raw.Length == 0 || raw == "-")
            {
                throw new FormatException("Invalid JSON number.");
            }

            if (!floating && long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out long integer))
            {
                return integer;
            }

            if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double real))
            {
                return real;
            }

            throw new FormatException("Invalid JSON number: " + raw);
        }

        /// <summary>
        /// Expects the literal using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="index">The index</param>
        /// <param name="literal">The literal</param>
        /// <exception cref="FormatException"></exception>
        private static void ExpectLiteral(string json, ref int index, string literal)
        {
            if (index + literal.Length > json.Length ||
                string.CompareOrdinal(json, index, literal, 0, literal.Length) != 0)
            {
                throw new FormatException("Expected JSON literal '" + literal + "'.");
            }

            index += literal.Length;
        }

        /// <summary>
        /// Expects the character using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="index">The index</param>
        /// <param name="expected">The expected</param>
        /// <exception cref="FormatException"></exception>
        private static void ExpectCharacter(string json, ref int index, char expected)
        {
            if (index >= json.Length || json[index] != expected)
            {
                throw new FormatException("Expected '" + expected + "' at position " +
                                          index.ToString(CultureInfo.InvariantCulture) + ".");
            }

            index++;
        }

        /// <summary>
        /// Skips the whitespace using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="index">The index</param>
        private static void SkipWhitespace(string json, ref int index)
        {
            while (index < json.Length)
            {
                char c = json[index];
                if (char.IsWhiteSpace(c) || c == '\uFEFF')
                {
                    index++;
                    continue;
                }

                if (TrySkipLineComment(json, ref index) || TrySkipBlockComment(json, ref index))
                {
                    continue;
                }

                break;
            }
        }

        /// <summary>Skips a line comment when one starts at the current index.</summary>
        private static bool TrySkipLineComment(string json, ref int index)
        {
            if (json[index] != '/' || index + 1 >= json.Length || json[index + 1] != '/')
            {
                return false;
            }

            index += 2;
            while (index < json.Length && json[index] != '\n' && json[index] != '\r')
            {
                index++;
            }

            return true;
        }

        /// <summary>Skips a block comment when one starts at the current index.</summary>
        private static bool TrySkipBlockComment(string json, ref int index)
        {
            if (json[index] != '/' || index + 1 >= json.Length || json[index + 1] != '*')
            {
                return false;
            }

            index += 2;
            while (index + 1 < json.Length && !(json[index] == '*' && json[index + 1] == '/'))
            {
                index++;
            }

            index += 2;
            return true;
        }

        /// <summary>
        /// Writes the value using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="value">The value</param>
        /// <param name="indented">The indented</param>
        /// <param name="depth">The depth</param>
        private static void WriteValue(StringBuilder builder, object value, bool indented, int depth)
        {
            if (value == null)
            {
                builder.Append("null");
                return;
            }

            if (value is string text)
            {
                WriteString(builder, text);
                return;
            }

            if (value is bool boolean)
            {
                builder.Append(boolean ? "true" : "false");
                return;
            }

            if (value is long longValue)
            {
                builder.Append(longValue.ToString(CultureInfo.InvariantCulture));
                return;
            }

            if (value is int intValue)
            {
                builder.Append(intValue.ToString(CultureInfo.InvariantCulture));
                return;
            }

            if (value is float floatValue)
            {
                builder.Append(floatValue.ToString("R", CultureInfo.InvariantCulture));
                return;
            }

            if (value is double doubleValue)
            {
                builder.Append(doubleValue.ToString("R", CultureInfo.InvariantCulture));
                return;
            }

            if (value is IFormattable formattable)
            {
                builder.Append(formattable.ToString(null, CultureInfo.InvariantCulture));
                return;
            }

            if (value is IDictionary<string, object> dictionary)
            {
                WriteObject(builder, dictionary, indented, depth);
                return;
            }

            if (value is IEnumerable enumerable && !(value is string))
            {
                WriteArray(builder, enumerable, indented, depth);
                return;
            }

            WriteString(builder, value.ToString() ?? string.Empty);
        }

        /// <summary>
        /// Writes the object using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="dictionary">The dictionary</param>
        /// <param name="indented">The indented</param>
        /// <param name="depth">The depth</param>
        private static void WriteObject(StringBuilder builder, IDictionary<string, object> dictionary, bool indented, int depth)
        {
            builder.Append('{');
            bool first = true;
            foreach (KeyValuePair<string, object> pair in dictionary)
            {
                if (!first)
                {
                    builder.Append(',');
                }

                if (indented)
                {
                    builder.Append('\n');
                    AppendIndent(builder, depth + 1);
                }

                first = false;
                WriteString(builder, pair.Key);
                builder.Append(indented ? ": " : ":");
                WriteValue(builder, pair.Value, indented, depth + 1);
            }

            if (indented && !first)
            {
                builder.Append('\n');
                AppendIndent(builder, depth);
            }

            builder.Append('}');
        }

        /// <summary>
        /// Writes the array using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="enumerable">The enumerable</param>
        /// <param name="indented">The indented</param>
        /// <param name="depth">The depth</param>
        private static void WriteArray(StringBuilder builder, IEnumerable enumerable, bool indented, int depth)
        {
            builder.Append('[');
            bool first = true;
            foreach (object item in enumerable)
            {
                if (!first)
                {
                    builder.Append(',');
                }

                if (indented)
                {
                    builder.Append('\n');
                    AppendIndent(builder, depth + 1);
                }

                first = false;
                WriteValue(builder, item, indented, depth + 1);
            }

            if (indented && !first)
            {
                builder.Append('\n');
                AppendIndent(builder, depth);
            }

            builder.Append(']');
        }

        /// <summary>
        /// Writes the string using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="text">The text</param>
        private static void WriteString(StringBuilder builder, string text)
        {
            builder.Append('"');
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                switch (c)
                {
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '\b':
                        builder.Append("\\b");
                        break;
                    case '\f':
                        builder.Append("\\f");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    default:
                        if (c < 0x20)
                        {
                            builder.Append("\\u").Append(((int) c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(c);
                        }

                        break;
                }
            }

            builder.Append('"');
        }

        /// <summary>
        /// Appends the indent using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="depth">The depth</param>
        private static void AppendIndent(StringBuilder builder, int depth)
        {
            for (int i = 0; i < depth; i++)
            {
                builder.Append("  ");
            }
        }
    }
}
