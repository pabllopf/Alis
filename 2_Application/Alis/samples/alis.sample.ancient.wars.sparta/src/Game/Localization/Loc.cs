//  --------------------------------------------------------------------------
//  File:Loc.cs
//  Alis: Guerras del Egeo — runtime localization (English / Spanish)
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Localization
{
    /// <summary>Languages supported by the game.</summary>
    public enum Language
    {
        /// <summary>English (default and fallback language).</summary>
        English,

        /// <summary>Spanish.</summary>
        Spanish
    }

    /// <summary>
    ///     Central localization table for UI strings and gameplay messages. Texts live in the
    ///     embedded resources <c>strings-en.json</c> and <c>strings-es.json</c> as flat
    ///     key/value dictionaries. The simulation only stores message keys in its events; the
    ///     actual text is resolved when the presentation reads it, so switching language takes
    ///     effect immediately.
    /// </summary>
    public static class Loc
    {
        private static readonly object Sync = new object();
        private static readonly Dictionary<string, string> English = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> Spanish = new Dictionary<string, string>();
        private static bool _loaded;

        /// <summary>Gets the active language.</summary>
        public static Language Current { get; private set; } = Language.English;

        /// <summary>Gets the two-letter code of the active language (“en” or “es”).</summary>
        public static string CurrentCode => Current == Language.Spanish ? "es" : "en";

        /// <summary>Gets the number of keys in the active language table.</summary>
        public static int KeyCount
        {
            get
            {
                EnsureLoaded();
                return Current == Language.Spanish ? Spanish.Count : English.Count;
            }
        }

        /// <summary>Selects the language from a two-letter code (“en” or “es”). Unknown codes fall back to English.</summary>
        /// <param name="code">Language code.</param>
        public static void SetLanguage(string code)
        {
            SetLanguage(string.Equals(code, "es", StringComparison.OrdinalIgnoreCase) || string.Equals(code, "es-ES", StringComparison.OrdinalIgnoreCase)
                ? Language.Spanish
                : Language.English);
        }

        /// <summary>Selects the active language.</summary>
        /// <param name="language">Language to activate.</param>
        public static void SetLanguage(Language language)
        {
            EnsureLoaded();
            Current = language;
        }

        /// <summary>Switches between English and Spanish and returns the new language.</summary>
        /// <returns>The language now active.</returns>
        public static Language Toggle()
        {
            EnsureLoaded();
            Current = Current == Language.English ? Language.Spanish : Language.English;
            return Current;
        }

        /// <summary>
        ///     Resolves a localized data value (unit, building, technology, mission text…) in the
        ///     active language.
        /// </summary>
        /// <param name="text">Localized text, or null.</param>
        /// <returns>The resolved string (empty when null).</returns>
        public static string T(LocalizedText text)
        {
            return text == null ? string.Empty : text.Resolve();
        }

        /// <summary>
        ///     Resolves a key in the active language and formats it with <paramref name="args" />.
        ///     Missing keys return <c>!key</c> so they are easy to spot; missing translations fall
        ///     back to English and then to the key itself.
        /// </summary>
        /// <param name="key">Message key, e.g. <c>hud.pause</c>.</param>
        /// <param name="args">Format arguments. <see cref="LocalizedText" /> values are resolved first.</param>
        /// <returns>The formatted message.</returns>
        public static string T(string key, params object[] args)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            EnsureLoaded();
            string template = null;
            if (Current == Language.Spanish && Spanish.TryGetValue(key, out string es) && !string.IsNullOrEmpty(es))
            {
                template = es;
            }
            else if (English.TryGetValue(key, out string en) && !string.IsNullOrEmpty(en))
            {
                template = en;
            }
            else if (Spanish.TryGetValue(key, out es) && !string.IsNullOrEmpty(es))
            {
                template = es;
            }

            if (template == null)
            {
                return "!" + key;
            }

            if (args == null || args.Length == 0)
            {
                return template;
            }

            object[] resolved = new object[args.Length];
            for (int i = 0; i < args.Length; i++)
            {
                resolved[i] = args[i] is LocalizedText localized ? localized.Resolve() : args[i];
            }

            return string.Format(CultureInfo.InvariantCulture, template, resolved);
        }

        /// <summary>Returns true when the key exists in both language tables.</summary>
        /// <param name="key">Message key.</param>
        public static bool HasKey(string key)
        {
            EnsureLoaded();
            return English.ContainsKey(key) && Spanish.ContainsKey(key);
        }

        /// <summary>Returns the keys present in one language table (for diagnostics and tests).</summary>
        /// <param name="language">Language table to inspect.</param>
        public static IReadOnlyDictionary<string, string> Table(Language language)
        {
            EnsureLoaded();
            return language == Language.Spanish ? Spanish : English;
        }

        /// <summary>Loads the embedded string tables once.</summary>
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

                LoadTable("strings-en.json", English);
                LoadTable("strings-es.json", Spanish);
                _loaded = true;
            }
        }

        private static void LoadTable(string resourceSuffix, Dictionary<string, string> destination)
        {
            string json = GameDatabase.ReadEmbeddedResource(resourceSuffix);
            Dictionary<string, string> parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            if (parsed == null)
            {
                return;
            }

            foreach (KeyValuePair<string, string> pair in parsed)
            {
                destination[pair.Key] = pair.Value;
            }
        }
    }
}
