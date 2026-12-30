// --------------------------------------------------------------------------
//  File:SampleLocalization.cs
//  Alis: shared sample localization facade backed by the language translator extension
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using Alis.Extension.Language.Translator.Cache;
using Alis.Extension.Language.Translator.Pluralization;
using Alis.Extension.Language.Translator.Providers;

namespace Alis.Extension.Language.Translator
{
    /// <summary>
    ///     Shared English / Spanish / French localization helper for the Alis samples. It loads
    ///     <c>strings-en.json</c>, <c>strings-es.json</c> and <c>strings-fr.json</c> embedded in the
    ///     sample assembly and resolves UI strings through the Alis language extension.
    /// </summary>
    public static class SampleLocalization
    {
        /// <summary>
        /// The sync
        /// </summary>
        private static readonly object Sync = new object();
        /// <summary>
        /// The ordinal
        /// </summary>
        private static readonly Dictionary<string, string> Cache = new Dictionary<string, string>(StringComparer.Ordinal);
        /// <summary>
        /// The key value pair
        /// </summary>
        private static readonly List<KeyValuePair<string, string>> PhraseRules = new List<KeyValuePair<string, string>>();
        /// <summary>
        /// The provider
        /// </summary>
        private static JsonTranslationProvider _provider;
        /// <summary>
        /// The manager
        /// </summary>
        private static TranslationManager _manager;
        /// <summary>
        /// The assembly
        /// </summary>
        private static Assembly _assembly;
        /// <summary>
        /// The localization reader
        /// </summary>
        private static Func<string, string> _localizationReader;
        /// <summary>
        /// The language
        /// </summary>
        private static string _language = "en";
        /// <summary>
        /// The loaded
        /// </summary>
        private static bool _loaded;

        /// <summary>Gets the active two-letter language code.</summary>
        public static string CurrentLanguage => _language;

        /// <summary>Gets the native display name of the active language.</summary>
        public static string CurrentLanguageName
        {
            get
            {
                switch (_language)
                {
                    case "es": return "Español";
                    case "fr": return "Français";
                    default: return "English";
                }
            }
        }

        /// <summary>Gets a short hint showing the language toggle shortcut and active language.</summary>
        public static string LanguageHint => "F8: " + CurrentLanguageName;

        /// <summary>Gets the underlying translator manager for diagnostics and tests.</summary>
        public static TranslationManager Manager
        {
            get
            {
                EnsureLoaded();
                return _manager;
            }
        }

        /// <summary>
        ///     Loads the sample localization documents from the supplied assembly. Calling this again
        ///     for a different assembly switches the active tables; calling it for the same assembly
        ///     is a no-op.
        /// </summary>
        /// <param name="assembly">Sample assembly containing the localization JSON resources.</param>
        public static void Initialize(Assembly assembly)
        {
            if (assembly == null)
            {
                return;
            }

            lock (Sync)
            {
                if (_loaded && ReferenceEquals(_assembly, assembly))
                {
                    return;
                }

                ApplyLocalization(
                    ReadLocalization(assembly, "strings-en.json"),
                    ReadLocalization(assembly, "strings-es.json"),
                    ReadLocalization(assembly, "strings-fr.json"));
                _assembly = assembly;
                _localizationReader = null;
            }
        }

        /// <summary>
        ///     Loads the sample localization documents through an AOT-safe reader supplied by the
        ///     sample assembly. Samples use the generated <c>ResourceAnchor.ReadText</c> accessor,
        ///     avoiding runtime type and manifest reflection in game code.
        /// </summary>
        /// <param name="localizationReader">Delegate that returns the text of a localization file by name.</param>
        public static void Initialize(Func<string, string> localizationReader)
        {
            if (localizationReader == null)
            {
                return;
            }

            lock (Sync)
            {
                if (_loaded && _localizationReader != null && _localizationReader.Equals(localizationReader))
                {
                    return;
                }

                ApplyLocalization(
                    ReadLocalization(localizationReader, "strings-en.json"),
                    ReadLocalization(localizationReader, "strings-es.json"),
                    ReadLocalization(localizationReader, "strings-fr.json"));
                _assembly = null;
                _localizationReader = localizationReader;
            }
        }

        /// <summary>
        /// Applies the localization using the specified english
        /// </summary>
        /// <param name="english">The english</param>
        /// <param name="spanish">The spanish</param>
        /// <param name="french">The french</param>
        private static void ApplyLocalization(string english, string spanish, string french)
        {
            JsonTranslationProvider provider = new JsonTranslationProvider();
            if (english != null) provider.LoadJson("en", english);
            if (spanish != null) provider.LoadJson("es", spanish);
            if (french != null) provider.LoadJson("fr", french);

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
            _language = "en";
            _loaded = true;
            RebuildRules();
        }

        /// <summary>
        /// Reads the localization using the specified localization reader
        /// </summary>
        /// <param name="localizationReader">The localization reader</param>
        /// <param name="fileName">The file name</param>
        /// <returns>The string</returns>
        private static string ReadLocalization(Func<string, string> localizationReader, string fileName)
        {
            try
            {
                return localizationReader(fileName);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Cycles English -> Spanish -> French and returns the new two-letter code.</summary>
        public static string Toggle()
        {
            switch (_language)
            {
                case "en": SetLanguage("es"); break;
                case "es": SetLanguage("fr"); break;
                default: SetLanguage("en"); break;
            }

            return _language;
        }

        /// <summary>Selects the active language from a two-letter code or locale.</summary>
        /// <param name="code">Language code such as en, es, fr, es-ES or fr-FR.</param>
        public static void SetLanguage(string code)
        {
            EnsureLoaded();
            string normalized = NormalizeCode(code);
            if (string.Equals(_language, normalized, StringComparison.Ordinal))
            {
                return;
            }

            _language = normalized;
            if (_manager == null)
            {
                return;
            }

            _manager.SetLanguage(_language);
            lock (Sync)
            {
                Cache.Clear();
                RebuildRules();
            }
        }

        /// <summary>
        ///     Translates a UI text in the active language. Exact entries win; otherwise known
        ///     prefix/suffix phrases (for example <c>"SCORE "</c> or <c>"Wave "</c>) are replaced so
        ///     dynamic HUD strings keep their numbers while translating their labels.
        /// </summary>
        /// <param name="text">Text to translate.</param>
        /// <returns>Translated text, or the original text when no entry exists.</returns>
        public static string Translate(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }

            EnsureLoaded();
            if (_provider == null)
            {
                return text;
            }

            string cacheKey = _language + "\u0001" + text;
            lock (Sync)
            {
                if (Cache.TryGetValue(cacheKey, out string cached))
                {
                    return cached;
                }
            }

            string translated = TranslateCore(_language, text);
            lock (Sync)
            {
                Cache[cacheKey] = translated;
            }

            return translated;
        }

        /// <summary>Translates a UI text into a specific language without changing the active one.</summary>
        /// <param name="languageCode">Target language code.</param>
        /// <param name="text">Text to translate.</param>
        /// <returns>Translated text.</returns>
        public static string TranslateForLanguage(string languageCode, string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }

            EnsureLoaded();
            if (_provider == null)
            {
                return text;
            }

            return TranslateCore(NormalizeCode(languageCode), text);
        }

        /// <summary>Returns true when the language table contains the exact key.</summary>
        /// <param name="languageCode">Language code.</param>
        /// <param name="key">Exact key to check.</param>
        public static bool HasTranslation(string languageCode, string key)
        {
            EnsureLoaded();
            if (_provider == null)
            {
                return false;
            }

            string code = NormalizeCode(languageCode);
            return _provider.HasTranslation(code, key);
        }

        /// <summary>Returns a copy of one language table for diagnostics and tests.</summary>
        /// <param name="languageCode">Language code.</param>
        public static IReadOnlyDictionary<string, string> Table(string languageCode)
        {
            EnsureLoaded();
            if (_provider == null)
            {
                return new Dictionary<string, string>(StringComparer.Ordinal);
            }

            string code = NormalizeCode(languageCode);
            return _provider.translations.TryGetValue(code, out Dictionary<string, string> table)
                ? new Dictionary<string, string>(table, StringComparer.Ordinal)
                : new Dictionary<string, string>(StringComparer.Ordinal);
        }

        /// <summary>
        /// Ensures the loaded
        /// </summary>
        private static void EnsureLoaded()
        {
        }

        /// <summary>
        /// Translates the core using the specified code
        /// </summary>
        /// <param name="code">The code</param>
        /// <param name="text">The text</param>
        /// <returns>The string</returns>
        private static string TranslateCore(string code, string text)
        {
            if (!_provider.translations.TryGetValue(code, out Dictionary<string, string> table))
            {
                return text;
            }

            if (table.TryGetValue(text, out string exact))
            {
                return exact;
            }

            List<KeyValuePair<string, string>> rules = code == _language ? PhraseRules : BuildRules(code);
            if (rules.Count == 0)
            {
                return text;
            }

            string result = text;
            bool changed = false;
            for (int i = 0; i < rules.Count; i++)
            {
                KeyValuePair<string, string> rule = rules[i];
                if (rule.Key.Length == 0 || result.IndexOf(rule.Key, StringComparison.Ordinal) < 0)
                {
                    continue;
                }

                result = result.Replace(rule.Key, rule.Value);
                changed = true;
            }

            return changed ? result : text;
        }

        /// <summary>
        /// Rebuilds the rules
        /// </summary>
        private static void RebuildRules()
        {
            PhraseRules.Clear();
            PhraseRules.AddRange(BuildRules(_language));
        }

        /// <summary>
        /// Builds the rules using the specified code
        /// </summary>
        /// <param name="code">The code</param>
        /// <returns>The rules</returns>
        private static List<KeyValuePair<string, string>> BuildRules(string code)
        {
            List<KeyValuePair<string, string>> rules = new List<KeyValuePair<string, string>>();
            if (_provider == null || !_provider.translations.TryGetValue(code, out Dictionary<string, string> table))
            {
                return rules;
            }

            foreach (KeyValuePair<string, string> pair in table)
            {
                string key = pair.Key;
                if (!ShouldBePhraseRule(key))
                {
                    continue;
                }

                rules.Add(pair);
            }

            rules.Sort((a, b) => b.Key.Length.CompareTo(a.Key.Length));
            return rules;
        }

        /// <summary>
        /// Shoulds the be phrase rule using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>The bool</returns>
        private static bool ShouldBePhraseRule(string key)
        {
            if (string.IsNullOrEmpty(key) || key.Length < 2)
            {
                return false;
            }

            int letters = 0;
            for (int i = 0; i < key.Length; i++)
            {
                if (char.IsLetter(key[i]))
                {
                    letters++;
                }
            }

            if (letters < 2)
            {
                return false;
            }

            char first = key[0];
            char last = key[key.Length - 1];
            return char.IsWhiteSpace(first) || last == ' ' || last == ':' || last == '-' || last == '/' ||
                   last == '$' || last == '+' || last == '%' || last == '|' || last == '(' || last == ')';
        }

        /// <summary>
        /// Normalizes the code using the specified code
        /// </summary>
        /// <param name="code">The code</param>
        /// <returns>The string</returns>
        private static string NormalizeCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return "en";
            }

            string lower = code.Trim().ToLowerInvariant();
            if (lower.StartsWith("es", StringComparison.Ordinal)) return "es";
            if (lower.StartsWith("fr", StringComparison.Ordinal)) return "fr";
            return "en";
        }

        /// <summary>
        /// Reads the localization using the specified assembly
        /// </summary>
        /// <param name="assembly">The assembly</param>
        /// <param name="fileName">The file name</param>
        /// <returns>The string</returns>
        private static string ReadLocalization(Assembly assembly, string fileName)
        {
            string resourceName = assembly.GetManifestResourceNames()
                .FirstOrDefault(name => name.EndsWith(fileName, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrEmpty(resourceName))
            {
                using Stream resource = assembly.GetManifestResourceStream(resourceName);
                if (resource != null)
                {
                    using StreamReader reader = new StreamReader(resource);
                    return reader.ReadToEnd();
                }
            }

            using Stream archiveStream = assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            if (archiveStream == null)
            {
                return null;
            }

            using ZipArchive archive = new ZipArchive(archiveStream, ZipArchiveMode.Read);
            ZipArchiveEntry entry = archive.Entries.FirstOrDefault(candidate =>
                string.Equals(candidate.Name, fileName, StringComparison.OrdinalIgnoreCase));
            if (entry == null)
            {
                return null;
            }

            using Stream entryStream = entry.Open();
            using StreamReader fallbackReader = new StreamReader(entryStream);
            return fallbackReader.ReadToEnd();
        }
    }
}
