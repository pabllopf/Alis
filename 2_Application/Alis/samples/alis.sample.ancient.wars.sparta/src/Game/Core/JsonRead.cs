//  --------------------------------------------------------------------------
//  File:JsonRead.cs
//  Alis: Guerras del Egeo — AOT-safe JSON helpers built on JsonDocument
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Text.Json;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Core
{
    /// <summary>
    ///     Small case-insensitive helpers over <see cref="JsonDocument" />. They replace reflection-based
    ///     <c>System.Text.Json.JsonSerializer</c> so the game keeps working with AOT and reflection
    ///     disabled, while preserving the permissive parsing rules used by the data files.
    /// </summary>
    internal static class JsonRead
    {
        /// <summary>Options shared by every JSON document parsed by the game.</summary>
        internal static readonly JsonDocumentOptions DocumentOptions = new JsonDocumentOptions
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        /// <summary>Finds a property by exact or case-insensitive name.</summary>
        /// <param name="element">Object element to inspect.</param>
        /// <param name="name">Property name.</param>
        /// <param name="value">Matching property value.</param>
        /// <returns>True when the property exists.</returns>
        internal static bool TryGet(JsonElement element, string name, out JsonElement value)
        {
            value = default;
            if (element.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (element.TryGetProperty(name, out value))
            {
                return true;
            }

            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }

            return false;
        }

        /// <summary>Reads a string property, falling back when missing, null or not a string.</summary>
        /// <param name="element">Object element to inspect.</param>
        /// <param name="name">Property name.</param>
        /// <param name="fallback">Value returned when the property is absent or invalid.</param>
        /// <returns>The parsed string.</returns>
        internal static string StringValue(JsonElement element, string name, string fallback = "")
        {
            if (TryGet(element, name, out JsonElement value) && value.ValueKind == JsonValueKind.String)
            {
                return value.GetString() ?? fallback;
            }

            return fallback;
        }

        /// <summary>Reads a boolean property, falling back when missing or not a boolean.</summary>
        /// <param name="element">Object element to inspect.</param>
        /// <param name="name">Property name.</param>
        /// <param name="fallback">Value returned when the property is absent or invalid.</param>
        /// <returns>The parsed boolean.</returns>
        internal static bool BoolValue(JsonElement element, string name, bool fallback = false)
        {
            if (TryGet(element, name, out JsonElement value) &&
                (value.ValueKind == JsonValueKind.True || value.ValueKind == JsonValueKind.False))
            {
                return value.GetBoolean();
            }

            return fallback;
        }

        /// <summary>Reads an integer property, falling back when missing or not a number.</summary>
        /// <param name="element">Object element to inspect.</param>
        /// <param name="name">Property name.</param>
        /// <param name="fallback">Value returned when the property is absent or invalid.</param>
        /// <returns>The parsed integer.</returns>
        internal static int IntValue(JsonElement element, string name, int fallback = 0)
        {
            if (TryGet(element, name, out JsonElement value) && value.ValueKind == JsonValueKind.Number &&
                value.TryGetInt32(out int parsed))
            {
                return parsed;
            }

            return fallback;
        }

        /// <summary>Reads a floating point property, falling back when missing or not a number.</summary>
        /// <param name="element">Object element to inspect.</param>
        /// <param name="name">Property name.</param>
        /// <param name="fallback">Value returned when the property is absent or invalid.</param>
        /// <returns>The parsed float.</returns>
        internal static float FloatValue(JsonElement element, string name, float fallback = 0f)
        {
            if (TryGet(element, name, out JsonElement value) && value.ValueKind == JsonValueKind.Number)
            {
                return (float) value.GetDouble();
            }

            return fallback;
        }

        /// <summary>Reads an array of strings; missing or null properties become an empty list.</summary>
        /// <param name="element">Object element to inspect.</param>
        /// <param name="name">Property name.</param>
        /// <returns>The string list.</returns>
        internal static List<string> StringList(JsonElement element, string name)
        {
            List<string> result = new List<string>();
            if (!TryGet(element, name, out JsonElement value) || value.ValueKind != JsonValueKind.Array)
            {
                return result;
            }

            foreach (JsonElement item in value.EnumerateArray())
            {
                result.Add(item.ValueKind == JsonValueKind.String ? item.GetString() ?? string.Empty : string.Empty);
            }

            return result;
        }

        /// <summary>Reads a localized <c>{ en, es, fr }</c> object.</summary>
        /// <param name="element">Object element to inspect.</param>
        /// <param name="name">Property name.</param>
        /// <returns>The parsed localized text (empty when absent).</returns>
        internal static LocalizedText LocalizedValue(JsonElement element, string name)
        {
            if (!TryGet(element, name, out JsonElement value) || value.ValueKind != JsonValueKind.Object)
            {
                return new LocalizedText();
            }

            return new LocalizedText(StringValue(value, "en"), StringValue(value, "es"), StringValue(value, "fr"));
        }

        /// <summary>Returns an object property when present and non-null.</summary>
        /// <param name="element">Object element to inspect.</param>
        /// <param name="name">Property name.</param>
        /// <param name="value">Matching object element.</param>
        /// <returns>True when the property is an object.</returns>
        internal static bool TryGetObject(JsonElement element, string name, out JsonElement value)
        {
            return TryGet(element, name, out value) && value.ValueKind == JsonValueKind.Object;
        }
    }
}
