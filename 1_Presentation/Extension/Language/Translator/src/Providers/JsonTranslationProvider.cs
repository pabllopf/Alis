//  --------------------------------------------------------------------------
//  File:JsonTranslationProvider.cs
//  Alis.Extension.Language.Translator — generic JSON-backed translation provider
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Alis.Extension.Language.Translator.Abstractions;

namespace Alis.Extension.Language.Translator.Providers
{
    /// <summary>
    ///     Translation provider able to import flat <c>{ "key": "value" }</c> JSON documents per
    ///     language. It is AOT-safe (uses <see cref="JsonDocument" />) and keeps the imported
    ///     translations in memory alongside any entries added through the regular provider API.
    /// </summary>
    public class JsonTranslationProvider : ITranslationProvider
    {
        /// <summary>Comparison used for language codes.</summary>
        private static readonly StringComparison CodeComparison = StringComparison.OrdinalIgnoreCase;

        /// <summary>Stored translations by language code and key.</summary>
        internal readonly Dictionary<string, Dictionary<string, string>> translations =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Creates an empty provider.</summary>
        public JsonTranslationProvider()
        {
        }

        /// <summary>Creates a provider and imports one flat JSON document for a language.</summary>
        /// <param name="languageCode">Language code such as <c>en</c> or <c>fr</c>.</param>
        /// <param name="json">Flat JSON object whose string properties are translations.</param>
        public JsonTranslationProvider(string languageCode, string json)
        {
            LoadJson(languageCode, json);
        }

        /// <summary>Gets the provider name.</summary>
        public string Name => "JsonTranslationProvider";

        /// <summary>
        ///     Imports a flat JSON object of string translations for a language. Non-string values
        ///     are ignored and existing keys of that language are replaced.
        /// </summary>
        /// <param name="languageCode">Language code.</param>
        /// <param name="json">Flat JSON object text.</param>
        /// <returns>The number of imported translations.</returns>
        public int LoadJson(string languageCode, string json)
        {
            if (string.IsNullOrWhiteSpace(languageCode))
            {
                throw new ArgumentException("Language code cannot be null or empty.", nameof(languageCode));
            }

            if (string.IsNullOrWhiteSpace(json))
            {
                return 0;
            }

            int imported = 0;
            using JsonDocument document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return 0;
            }

            if (!translations.TryGetValue(languageCode, out Dictionary<string, string> table))
            {
                table = new Dictionary<string, string>(StringComparer.Ordinal);
                translations[languageCode] = table;
            }

            foreach (JsonProperty property in document.RootElement.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.String)
                {
                    table[property.Name] = property.Value.GetString() ?? string.Empty;
                    imported++;
                }
            }

            return imported;
        }

        /// <summary>Loads all translations into a detached copy.</summary>
        /// <returns>Dictionary of language code to key/value table.</returns>
        public Task<Dictionary<string, Dictionary<string, string>>> LoadTranslationsAsync()
        {
            Dictionary<string, Dictionary<string, string>> copy =
                new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, Dictionary<string, string>> pair in translations)
            {
                copy[pair.Key] = new Dictionary<string, string>(pair.Value, StringComparer.Ordinal);
            }

            return Task.FromResult(copy);
        }

        /// <summary>Replaces every translation with the supplied tables.</summary>
        /// <param name="newTranslations">New translation tables.</param>
        /// <returns>Completed task.</returns>
        public Task SaveTranslationsAsync(Dictionary<string, Dictionary<string, string>> newTranslations)
        {
            if (newTranslations == null)
            {
                throw new ArgumentNullException(nameof(newTranslations));
            }

            translations.Clear();
            foreach (KeyValuePair<string, Dictionary<string, string>> pair in newTranslations)
            {
                if (pair.Value != null)
                {
                    translations[pair.Key] = new Dictionary<string, string>(pair.Value, StringComparer.Ordinal);
                }
            }

            return Task.CompletedTask;
        }

        /// <summary>Gets one translation.</summary>
        /// <param name="languageCode">Language code.</param>
        /// <param name="key">Translation key.</param>
        /// <returns>The value or null when missing.</returns>
        public Task<string> GetTranslationAsync(string languageCode, string key)
        {
            if (string.IsNullOrWhiteSpace(languageCode) || string.IsNullOrWhiteSpace(key))
            {
                return Task.FromResult<string>(null);
            }

            if (translations.TryGetValue(languageCode, out Dictionary<string, string> table) &&
                table.TryGetValue(key, out string value))
            {
                return Task.FromResult(value);
            }

            return Task.FromResult<string>(null);
        }

        /// <summary>Adds or updates one translation.</summary>
        /// <param name="languageCode">Language code.</param>
        /// <param name="key">Translation key.</param>
        /// <param name="value">Translated value.</param>
        /// <returns>Completed task.</returns>
        public Task SetTranslationAsync(string languageCode, string key, string value)
        {
            if (string.IsNullOrWhiteSpace(languageCode))
            {
                throw new ArgumentException("Language code cannot be null or empty.", nameof(languageCode));
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("Translation key cannot be null or empty.", nameof(key));
            }

            if (!translations.TryGetValue(languageCode, out Dictionary<string, string> table))
            {
                table = new Dictionary<string, string>(StringComparer.Ordinal);
                translations[languageCode] = table;
            }

            table[key] = value ?? string.Empty;
            return Task.CompletedTask;
        }

        /// <summary>Removes one translation if it exists.</summary>
        /// <param name="languageCode">Language code.</param>
        /// <param name="key">Translation key.</param>
        /// <returns>Completed task.</returns>
        public Task RemoveTranslationAsync(string languageCode, string key)
        {
            if (!string.IsNullOrWhiteSpace(languageCode) && !string.IsNullOrWhiteSpace(key) &&
                translations.TryGetValue(languageCode, out Dictionary<string, string> table))
            {
                table.Remove(key);
            }

            return Task.CompletedTask;
        }

        /// <summary>Gets the keys registered for a language.</summary>
        /// <param name="languageCode">Language code.</param>
        /// <returns>Sorted list of keys, or an empty list.</returns>
        public Task<IEnumerable<string>> GetKeysAsync(string languageCode)
        {
            if (string.IsNullOrWhiteSpace(languageCode) || !translations.TryGetValue(languageCode, out Dictionary<string, string> table))
            {
                return Task.FromResult(Enumerable.Empty<string>());
            }

            return Task.FromResult<IEnumerable<string>>(table.Keys.OrderBy(key => key, StringComparer.Ordinal).ToList());
        }

        /// <summary>Gets the number of imported translations for a language.</summary>
        /// <param name="languageCode">Language code.</param>
        /// <returns>Number of entries.</returns>
        public int GetTranslationCount(string languageCode)
        {
            return !string.IsNullOrWhiteSpace(languageCode) && translations.TryGetValue(languageCode, out Dictionary<string, string> table)
                ? table.Count
                : 0;
        }

        /// <summary>Returns true when the provider has a translation for the language and key.</summary>
        /// <param name="languageCode">Language code.</param>
        /// <param name="key">Translation key.</param>
        /// <returns>True when present.</returns>
        public bool HasTranslation(string languageCode, string key)
        {
            return !string.IsNullOrWhiteSpace(languageCode) && !string.IsNullOrWhiteSpace(key) &&
                   translations.TryGetValue(languageCode, out Dictionary<string, string> table) && table.ContainsKey(key);
        }

        /// <summary>Removes all translations.</summary>
        public void Clear()
        {
            translations.Clear();
        }
    }
}
