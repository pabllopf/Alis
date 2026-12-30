// --------------------------------------------------------------------------
//  File:RogueLoc.cs
//  Alis: Rogue sample - runtime localization (English / Spanish / French)
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Alis.Core.Aspect.Memory;
using Alis.Extension.Language.Translator;
using Alis.Extension.Language.Translator.Cache;
using Alis.Extension.Language.Translator.Pluralization;
using Alis.Extension.Language.Translator.Providers;

namespace Alis.Sample.Rogue
{
    /// <summary>
    ///     Localization facade backed by the Alis translator extension. Flat key/value tables
    ///     (<c>strings-en.json</c>, <c>strings-es.json</c>, <c>strings-fr.json</c>) live inside
    ///     the embedded asset pack and are loaded once through <see cref="JsonTranslationProvider" />.
    /// </summary>
    public static class RogueLoc
    {
        /// <summary>
        /// The sync
        /// </summary>
        private static readonly object Sync = new object();
        /// <summary>
        /// The provider
        /// </summary>
        private static JsonTranslationProvider _provider;
        /// <summary>
        /// The manager
        /// </summary>
        private static TranslationManager _manager;
        /// <summary>
        /// The english
        /// </summary>
        private static Language _current = Language.English;
        /// <summary>
        /// The loaded
        /// </summary>
        private static bool _loaded;

        /// <summary>Gets the active language.</summary>
        public static Language Current
        {
            get
            {
                EnsureLoaded();
                return _current;
            }
        }

        /// <summary>Gets the two-letter code of the active language (“en”, “es” or “fr”).</summary>
        public static string CurrentCode => LanguageCatalog.ToCode(Current);

        /// <summary>Gets the number of keys in the active language table.</summary>
        public static int KeyCount => _provider != null ? _provider.GetTranslationCount(CurrentCode) : 0;

        /// <summary>Exposes the underlying Alis translator manager for diagnostics and tests.</summary>
        public static TranslationManager Manager
        {
            get
            {
                EnsureLoaded();
                return _manager;
            }
        }

        /// <summary>Selects the language from a code or locale (“en”, “es”, “fr”, “fr-FR”...). Unknown codes fall back to English.</summary>
        /// <param name="code">Language code.</param>
        public static void SetLanguage(string code)
        {
            SetLanguage(LanguageCatalog.FromCode(code));
        }

        /// <summary>Selects the active language.</summary>
        /// <param name="language">Language to activate.</param>
        public static void SetLanguage(Language language)
        {
            EnsureLoaded();
            _current = language;
            _manager.SetLanguage(LanguageCatalog.ToCode(language));
        }

        /// <summary>Cycles English -> Spanish -> French and returns the new language.</summary>
        /// <returns>The language now active.</returns>
        public static Language Toggle()
        {
            EnsureLoaded();
            SetLanguage(LanguageCatalog.Next(_current));
            return _current;
        }

        /// <summary>
        ///     Resolves a key in the active language and formats it with <paramref name="args" />.
        ///     Missing keys return <c>!key</c> so they are easy to spot.
        /// </summary>
        /// <param name="key">Message key, e.g. <c>hud.floor</c>.</param>
        /// <param name="args">Format arguments.</param>
        /// <returns>The formatted message.</returns>
        public static string T(string key, params object[] args)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            EnsureLoaded();
            string template;
            try
            {
                template = _manager.Translate(key);
            }
            catch (TranslationNotFoundException)
            {
                return "!" + key;
            }

            if (string.IsNullOrEmpty(template))
            {
                return "!" + key;
            }

            return Format(template, args);
        }

        /// <summary>Resolves a key using a specific language without changing the active language.</summary>
        /// <param name="language">Target language.</param>
        /// <param name="key">Message key.</param>
        /// <param name="args">Format arguments.</param>
        /// <returns>The formatted message, or <c>!key</c> when absent.</returns>
        public static string TForLanguage(Language language, string key, params object[] args)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            EnsureLoaded();
            string value = Raw(LanguageCatalog.ToCode(language), key);
            if (value == null)
            {
                value = Raw("en", key);
            }

            return value == null ? "!" + key : Format(value, args);
        }

        /// <summary>Formats a message template with invariant culture.</summary>
        /// <param name="template">Format template.</param>
        /// <param name="args">Arguments.</param>
        /// <returns>Formatted string.</returns>
        public static string Format(string template, params object[] args)
        {
            if (args == null || args.Length == 0)
            {
                return template;
            }

            return string.Format(CultureInfo.InvariantCulture, template, args);
        }

        /// <summary>Returns true when the key exists in every supported language table.</summary>
        /// <param name="key">Message key.</param>
        public static bool HasKey(string key)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }

            for (int i = 0; i < LanguageCatalog.Codes.Length; i++)
            {
                if (!_provider.HasTranslation(LanguageCatalog.Codes[i], key))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Returns a copy of one language table for diagnostics and tests.</summary>
        /// <param name="language">Language table to inspect.</param>
        /// <returns>Copy of the key/value table.</returns>
        public static IReadOnlyDictionary<string, string> Table(Language language)
        {
            EnsureLoaded();
            string code = LanguageCatalog.ToCode(language);
            Dictionary<string, string> copy = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string key in _manager.GetKeys(code))
            {
                copy[key] = _provider.GetTranslationAsync(code, key).Result;
            }

            return copy;
        }

        /// <summary>Returns the raw translation of a key in a language, or null when missing.</summary>
        /// <param name="code">Language code.</param>
        /// <param name="key">Message key.</param>
        public static string Raw(string code, string key)
        {
            EnsureLoaded();
            string normalized = LanguageCatalog.ToCode(LanguageCatalog.FromCode(code));
            return _provider.HasTranslation(normalized, key)
                ? _provider.GetTranslationAsync(normalized, key).Result
                : null;
        }

        /// <summary>Loads the embedded string tables once into the Alis translator manager.</summary>
        public static void EnsureLoaded()
        {
            if (_loaded)
            {
                return;
            }

            lock (Sync)
            {
                if (_loaded)
                {
                    return;
                }

                JsonTranslationProvider provider = new JsonTranslationProvider();
                provider.LoadJson("en", ReadText("strings-en.json"));
                provider.LoadJson("es", ReadText("strings-es.json"));
                provider.LoadJson("fr", ReadText("strings-fr.json"));

                LanguageProvider languages = new LanguageProvider();
                languages.AddLanguage(new Lang("en", "English", "English", "en-US", true));
                languages.AddLanguage(new Lang("es", "Spanish", "Español", "es-ES", false));
                languages.AddLanguage(new Lang("fr", "French", "Français", "fr-FR", false));

                TranslationManager manager = new TranslationManager(languages, provider,
                    new MemoryTranslationCache(), new PluralizationEngine());
                manager.SetFallbackLanguages("en");
                manager.SetLanguage("en");
                _provider = provider;
                _manager = manager;
                _current = Language.English;
                _loaded = true;
            }
        }

        /// <summary>
        /// Reads the text using the specified file name
        /// </summary>
        /// <param name="fileName">The file name</param>
        /// <exception cref="FileNotFoundException">Embedded localization file '{fileName}' was not found.</exception>
        /// <exception cref="FileNotFoundException">Embedded localization file '{fileName}' was not found.</exception>
        /// <returns>The string</returns>
        private static string ReadText(string fileName)
        {
            try
            {
                using Stream stream = AssetRegistry.GetResourceMemoryStreamByName(fileName);
                using StreamReader reader = new StreamReader(stream);
                return reader.ReadToEnd();
            }
            catch (Exception)
            {
                // Tests and mobile hosts may load the sample assembly directly without the active
                // asset registry pointing at it; use the AOT-safe generated resource accessor.
                using Stream archiveStream = Alis.Core.Aspect.Memory.Generator.ResourceAnchor.LoadAsset();
                if (archiveStream == null)
                {
                    throw new FileNotFoundException($"Embedded localization file '{fileName}' was not found.");
                }

                using ZipArchive archive = new ZipArchive(archiveStream, ZipArchiveMode.Read);
                ZipArchiveEntry entry = archive.Entries.FirstOrDefault(candidate =>
                    string.Equals(candidate.Name, fileName, StringComparison.OrdinalIgnoreCase));
                if (entry == null)
                {
                    throw new FileNotFoundException($"Embedded localization file '{fileName}' was not found.");
                }

                using Stream entryStream = entry.Open();
                using StreamReader reader = new StreamReader(entryStream);
                return reader.ReadToEnd();
            }
        }
    }
}
