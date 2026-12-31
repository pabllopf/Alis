using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Data.Json;

namespace Alis.Core.Aspect.Data.Localization
{
    /// <summary>
    ///     Metadata for a supported application language.
    /// </summary>
    public sealed class LanguageInfo
    {
        /// <summary>Gets the normalized language code such as en, es or fr.</summary>
        public string Code { get; internal set; } = "en";

        /// <summary>Gets the language name written in the language itself.</summary>
        public string NativeName { get; internal set; } = "English";

        /// <summary>Gets the English name of the language.</summary>
        public string EnglishName { get; internal set; } = "English";
    }

    /// <summary>
    ///     Lightweight AOT-safe localization service. Translations are simple UTF-8 JSON
    ///     dictionaries (source text =&gt; translated text) registered at startup and can be
    ///     overridden from external files for easy updates. Missing entries fall back to the
    ///     fallback language and finally to the source text itself.
    /// </summary>
    public static class Loc
    {
        /// <summary>
        /// The sync
        /// </summary>
        private static readonly object Sync = new object();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private static readonly Dictionary<string, LanguageInfo> LanguageMap = new Dictionary<string, LanguageInfo>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The language info
        /// </summary>
        private static readonly List<LanguageInfo> LanguageList = new List<LanguageInfo>();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private static readonly Dictionary<string, Dictionary<string, string>> Catalogs = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The current language
        /// </summary>
        private static string _currentLanguage = "en";
        /// <summary>
        /// The fallback language
        /// </summary>
        private static string _fallbackLanguage = "en";
        /// <summary>
        /// The invariant culture
        /// </summary>
        private static CultureInfo _culture = CultureInfo.InvariantCulture;

        /// <summary>Raised after the active language changes.</summary>
        public static event Action<string> LanguageChanged;

        /// <summary>Optional platform callback used to load the persisted language code.</summary>
        public static Func<string> PreferenceLoader { get; set; }

        /// <summary>Optional platform callback used to persist the chosen language code.</summary>
        public static Action<string> PreferenceSaver { get; set; }

        /// <summary>Gets the active language code.</summary>
        public static string CurrentLanguage
        {
            get
            {
                lock (Sync)
                {
                    return _currentLanguage;
                }
            }
        }

        /// <summary>Gets the fallback language code.</summary>
        public static string FallbackLanguage
        {
            get
            {
                lock (Sync)
                {
                    return _fallbackLanguage;
                }
            }
        }

        /// <summary>Gets the registered languages in registration order.</summary>
        public static IReadOnlyList<LanguageInfo> Languages
        {
            get
            {
                lock (Sync)
                {
                    return LanguageList.ToArray();
                }
            }
        }

        /// <summary>Clears all registered languages, catalogs and callbacks. Intended for tests.</summary>
        public static void Reset()
        {
            lock (Sync)
            {
                LanguageMap.Clear();
                LanguageList.Clear();
                Catalogs.Clear();
                _currentLanguage = "en";
                _fallbackLanguage = "en";
                _culture = CultureInfo.InvariantCulture;
                PreferenceLoader = null;
                PreferenceSaver = null;
            }
        }

        /// <summary>
        ///     Registers a language and its JSON catalog. A language can be registered again
        ///     (for example with an updated external file) without duplicating its entry.
        /// </summary>
        public static void RegisterLanguage(string code, string nativeName, string englishName, string json)
        {
            Dictionary<string, string> entries = string.IsNullOrWhiteSpace(json)
                ? new Dictionary<string, string>()
                : JsonNativeAot.ParseStringDictionary(json);
            RegisterLanguage(code, nativeName, englishName, entries);
        }

        /// <summary>Registers a language from a ready dictionary of source-to-translation entries.</summary>
        public static void RegisterLanguage(string code, string nativeName, string englishName,
            IReadOnlyDictionary<string, string> entries)
        {
            string normalized = NormalizeLanguage(code);
            if (normalized.Length == 0)
            {
                return;
            }

            lock (Sync)
            {
                GetOrCreateLanguageLocked(normalized, nativeName, englishName);
                Catalogs[normalized] = CreateCatalog(entries);
            }
        }

        /// <summary>Gets or registers language metadata while holding the sync lock.</summary>
        private static LanguageInfo GetOrCreateLanguageLocked(string normalized, string nativeName, string englishName)
        {
            if (!LanguageMap.TryGetValue(normalized, out LanguageInfo info))
            {
                info = new LanguageInfo
                {
                    Code = normalized,
                    NativeName = string.IsNullOrWhiteSpace(nativeName) ? normalized : nativeName,
                    EnglishName = string.IsNullOrWhiteSpace(englishName) ? normalized : englishName
                };
                LanguageMap[normalized] = info;
                LanguageList.Add(info);
                return info;
            }

            if (!string.IsNullOrWhiteSpace(nativeName))
            {
                info.NativeName = nativeName;
            }

            if (!string.IsNullOrWhiteSpace(englishName))
            {
                info.EnglishName = englishName;
            }

            return info;
        }

        /// <summary>Copies non-null translation entries into an ordinal-keyed catalog.</summary>
        private static Dictionary<string, string> CreateCatalog(IReadOnlyDictionary<string, string> entries)
        {
            Dictionary<string, string> catalog = new Dictionary<string, string>(StringComparer.Ordinal);
            if (entries == null)
            {
                return catalog;
            }

            foreach (KeyValuePair<string, string> pair in entries)
            {
                if (pair.Key != null)
                {
                    catalog[pair.Key] = pair.Value ?? string.Empty;
                }
            }

            return catalog;
        }

        /// <summary>Merges additional/updated entries into an existing language catalog.</summary>
        public static void RegisterEntries(string code, string json)
        {
            string normalized = NormalizeLanguage(code);
            if (normalized.Length == 0 || string.IsNullOrWhiteSpace(json))
            {
                return;
            }

            Dictionary<string, string> entries = JsonNativeAot.ParseStringDictionary(json);
            lock (Sync)
            {
                if (!Catalogs.TryGetValue(normalized, out Dictionary<string, string> catalog))
                {
                    catalog = new Dictionary<string, string>(StringComparer.Ordinal);
                    Catalogs[normalized] = catalog;
                }

                foreach (KeyValuePair<string, string> pair in entries)
                {
                    catalog[pair.Key] = pair.Value ?? string.Empty;
                }
            }
        }

        /// <summary>
        ///     Resolves the startup language from ALIS_LANGUAGE, persisted preference, the OS UI
        ///     culture and finally the fallback language.
        /// </summary>
        public static void Initialize(string fallbackLanguage = "en")
        {
            string fallback = NormalizeLanguage(fallbackLanguage);
            if (fallback.Length == 0)
            {
                fallback = "en";
            }

            lock (Sync)
            {
                _fallbackLanguage = fallback;
                if (!Catalogs.ContainsKey(fallback))
                {
                    Catalogs[fallback] = new Dictionary<string, string>(StringComparer.Ordinal);
                }
            }

            string candidate = Environment.GetEnvironmentVariable("ALIS_LANGUAGE");
            if (!TryResolveInstalledLanguage(candidate, out _))
            {
                try
                {
                    candidate = PreferenceLoader?.Invoke();
                }
                catch
                {
                    candidate = null;
                }
            }

            if (!TryResolveInstalledLanguage(candidate, out string resolved))
            {
                candidate = CultureInfo.CurrentUICulture?.TwoLetterISOLanguageName;
                if (!TryResolveInstalledLanguage(candidate, out resolved))
                {
                    resolved = fallback;
                }
            }

            ApplyLanguage(resolved, false);
        }

        /// <summary>
        ///     Changes the active language, persists the choice and raises LanguageChanged.
        ///     Returns false when the language is not installed.
        /// </summary>
        public static bool SetLanguage(string code)
        {
            if (!TryResolveInstalledLanguage(code, out string normalized))
            {
                return false;
            }

            ApplyLanguage(normalized, true);
            return true;
        }

        /// <summary>Gets whether a catalog contains the supplied source text key.</summary>
        public static bool HasTranslation(string sourceText, string code = null)
        {
            if (string.IsNullOrEmpty(sourceText))
            {
                return false;
            }

            string language = code == null ? CurrentLanguage : NormalizeLanguage(code);
            lock (Sync)
            {
                return Catalogs.TryGetValue(language, out Dictionary<string, string> catalog) &&
                       catalog.ContainsKey(sourceText);
            }
        }

        /// <summary>Translates source text using the active language with fallback to English.</summary>
        public static string T(string sourceText)
        {
            if (string.IsNullOrEmpty(sourceText))
            {
                return sourceText ?? string.Empty;
            }

            lock (Sync)
            {
                if (Catalogs.TryGetValue(_currentLanguage, out Dictionary<string, string> current) &&
                    current.TryGetValue(sourceText, out string translated) && translated.Length > 0)
                {
                    return translated;
                }

                if (!string.Equals(_currentLanguage, _fallbackLanguage, StringComparison.OrdinalIgnoreCase) &&
                    Catalogs.TryGetValue(_fallbackLanguage, out Dictionary<string, string> fallback) &&
                    fallback.TryGetValue(sourceText, out string fallbackText) && fallbackText.Length > 0)
                {
                    return fallbackText;
                }
            }

            return sourceText;
        }

        /// <summary>Translates a composite format string and applies the supplied arguments.</summary>
        public static string F(string format, params object[] args)
        {
            string template = T(format);
            if (args == null || args.Length == 0 || template.Length == 0)
            {
                return template;
            }

            CultureInfo culture;
            lock (Sync)
            {
                culture = _culture ?? CultureInfo.InvariantCulture;
            }

            try
            {
                return string.Format(culture, template, args);
            }
            catch (FormatException)
            {
                return template;
            }
        }

        /// <summary>Returns the list of source keys missing from a language catalog.</summary>
        public static IReadOnlyList<string> GetMissingKeys(string code)
        {
            string language = NormalizeLanguage(code);
            List<string> missing = new List<string>();
            lock (Sync)
            {
                if (!Catalogs.TryGetValue(_fallbackLanguage, out Dictionary<string, string> fallback))
                {
                    return missing;
                }

                Catalogs.TryGetValue(language, out Dictionary<string, string> target);
                foreach (string key in fallback.Keys)
                {
                    if (target == null || !target.ContainsKey(key))
                    {
                        missing.Add(key);
                    }
                }
            }

            return missing;
        }

        /// <summary>Normalizes codes such as es-ES, es_ES or ES to the base code es.</summary>
        public static string NormalizeLanguage(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return string.Empty;
            }

            string normalized = code.Trim().Replace('_', '-');
            int separator = normalized.IndexOf('-');
            if (separator > 0)
            {
                normalized = normalized.Substring(0, separator);
            }

            return normalized.ToLowerInvariant();
        }

        /// <summary>
        /// Tries the resolve installed language using the specified code
        /// </summary>
        /// <param name="code">The code</param>
        /// <param name="resolved">The resolved</param>
        /// <returns>The bool</returns>
        private static bool TryResolveInstalledLanguage(string code, out string resolved)
        {
            string normalized = NormalizeLanguage(code);
            if (normalized.Length == 0)
            {
                resolved = string.Empty;
                return false;
            }

            lock (Sync)
            {
                if (Catalogs.ContainsKey(normalized) || LanguageMap.ContainsKey(normalized))
                {
                    resolved = normalized;
                    return true;
                }
            }

            resolved = string.Empty;
            return false;
        }

        /// <summary>
        /// Applies the language using the specified language
        /// </summary>
        /// <param name="language">The language</param>
        /// <param name="persist">The persist</param>
        private static void ApplyLanguage(string language, bool persist)
        {
            string normalized = NormalizeLanguage(language);
            lock (Sync)
            {
                if (Catalogs.ContainsKey(normalized))
                {
                    _currentLanguage = normalized;
                }
                else
                {
                    _currentLanguage = _fallbackLanguage;
                }

                try
                {
                    _culture = CultureInfo.GetCultureInfo(_currentLanguage);
                }
                catch
                {
                    _culture = CultureInfo.InvariantCulture;
                }
            }

            if (persist)
            {
                try
                {
                    PreferenceSaver?.Invoke(_currentLanguage);
                }
                catch
                {
                    // Persistence is best-effort.
                }
            }

            LanguageChanged?.Invoke(_currentLanguage);
        }
    }
}
