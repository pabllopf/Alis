using System;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Localization
{
    /// <summary>Languages supported by the game.</summary>
    public enum Language
    {
        /// <summary>English (default and fallback language).</summary>
        English,

        /// <summary>Spanish.</summary>
        Spanish,

        /// <summary>French.</summary>
        French
    }

    /// <summary>Helpers for language codes and native names.</summary>
    public static class LanguageCatalog
    {
        /// <summary>Supported language codes in UI cycle order.</summary>
        public static readonly string[] Codes = { "en", "es", "fr" };

        /// <summary>Supported languages in UI cycle order.</summary>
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
