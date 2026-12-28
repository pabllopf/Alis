// --------------------------------------------------------------------------
//  File:Language.cs
//  Alis: Rogue sample - English / Spanish / French language catalog
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.Rogue
{
    /// <summary>
    ///     Languages supported by the Rogue sample.
    /// </summary>
    public enum Language
    {
        /// <summary>English (default and fallback language).</summary>
        English,

        /// <summary>Spanish.</summary>
        Spanish,

        /// <summary>French.</summary>
        French
    }

    /// <summary>
    ///     Helpers for language codes, native names and cycling.
    /// </summary>
    public static class LanguageCatalog
    {
        /// <summary>Supported language codes in cycle order.</summary>
        public static readonly string[] Codes = { "en", "es", "fr" };

        /// <summary>Supported languages in cycle order.</summary>
        public static readonly Language[] All = { Language.English, Language.Spanish, Language.French };

        /// <summary>Resolves a language from a locale code, falling back to English.</summary>
        /// <param name="code">Two-letter or locale code.</param>
        /// <returns>Matching language.</returns>
        public static Language FromCode(string code)
        {
            string value = (code ?? string.Empty).Trim().ToLowerInvariant();
            if (value.StartsWith("es", StringComparison.Ordinal))
            {
                return Language.Spanish;
            }

            if (value.StartsWith("fr", StringComparison.Ordinal))
            {
                return Language.French;
            }

            return Language.English;
        }

        /// <summary>Gets the lowercase two-letter code of a language.</summary>
        /// <param name="language">Language value.</param>
        /// <returns>Language code.</returns>
        public static string ToCode(Language language)
        {
            switch (language)
            {
                case Language.Spanish:
                    return "es";
                case Language.French:
                    return "fr";
                default:
                    return "en";
            }
        }

        /// <summary>Gets the native display name of a language.</summary>
        /// <param name="language">Language value.</param>
        /// <returns>Native name, such as “Español”.</returns>
        public static string NativeName(Language language)
        {
            switch (language)
            {
                case Language.Spanish:
                    return "Español";
                case Language.French:
                    return "Français";
                default:
                    return "English";
            }
        }

        /// <summary>Cycles to the next supported language.</summary>
        /// <param name="current">Current language.</param>
        /// <returns>Next language in the cycle.</returns>
        public static Language Next(Language current)
        {
            switch (current)
            {
                case Language.English:
                    return Language.Spanish;
                case Language.Spanish:
                    return Language.French;
                default:
                    return Language.English;
            }
        }
    }
}
