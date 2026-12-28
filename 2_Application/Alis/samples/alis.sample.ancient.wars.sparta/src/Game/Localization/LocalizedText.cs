//  --------------------------------------------------------------------------
//  File:LocalizedText.cs
//  Alis: Aegean Wars — localized text value (data translations or translation key)
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Localization
{
    /// <summary>
    ///     A text value available in English, Spanish and French. Data files use the JSON shape
    ///     <c>{ "en": "...", "es": "...", "fr": "..." }</c>; code-driven UI text uses
    ///     <see cref="FromKey" /> so every translation lives in the language tables managed by
    ///     the Alis translator extension.
    /// </summary>
    public sealed class LocalizedText
    {
        /// <summary>English text.</summary>
        public string En { get; set; } = string.Empty;

        /// <summary>Spanish text.</summary>
        public string Es { get; set; } = string.Empty;

        /// <summary>French text.</summary>
        public string Fr { get; set; } = string.Empty;

        /// <summary>Optional translation-table key used instead of inline translations.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Optional formatting arguments applied when <see cref="Key" /> is resolved.</summary>
        public object[] Args { get; set; }

        /// <summary>Creates an empty localized text.</summary>
        public LocalizedText()
        {
        }

        /// <summary>Creates a localized text with explicit English and Spanish translations.</summary>
        /// <param name="en">English text.</param>
        /// <param name="es">Spanish text.</param>
        public LocalizedText(string en, string es) : this(en, es, string.Empty)
        {
        }

        /// <summary>Creates a localized text with explicit English, Spanish and French translations.</summary>
        /// <param name="en">English text.</param>
        /// <param name="es">Spanish text.</param>
        /// <param name="fr">French text.</param>
        public LocalizedText(string en, string es, string fr)
        {
            En = en ?? string.Empty;
            Es = es ?? string.Empty;
            Fr = fr ?? string.Empty;
        }

        /// <summary>Creates a localized text backed by a translation-table key.</summary>
        /// <param name="key">Translation key such as <c>mission.thermopylae.name</c>.</param>
        /// <param name="args">Optional format arguments.</param>
        /// <returns>A key-backed localized text.</returns>
        public static LocalizedText FromKey(string key, params object[] args)
        {
            return new LocalizedText { Key = key ?? string.Empty, Args = args };
        }

        /// <summary>Resolves the text in the currently selected language.</summary>
        /// <returns>The text to display.</returns>
        public string Resolve()
        {
            if (!string.IsNullOrEmpty(Key))
            {
                return Loc.T(Key, Args ?? Array.Empty<object>());
            }

            switch (Loc.Current)
            {
                case Language.Spanish:
                    return FirstNonEmpty(Es, En, Fr);
                case Language.French:
                    return FirstNonEmpty(Fr, En, Es);
                default:
                    return FirstNonEmpty(En, Es, Fr);
            }
        }

        /// <summary>Resolves the text in a specific language (used by data validation and diagnostics).</summary>
        /// <param name="language">Target language.</param>
        /// <returns>The text for that language with English fallback.</returns>
        public string Resolve(Language language)
        {
            if (!string.IsNullOrEmpty(Key))
            {
                return Loc.TForLanguage(language, Key, Args ?? Array.Empty<object>());
            }

            switch (language)
            {
                case Language.Spanish:
                    return FirstNonEmpty(Es, En, Fr);
                case Language.French:
                    return FirstNonEmpty(Fr, En, Es);
                default:
                    return FirstNonEmpty(En, Es, Fr);
            }
        }

        /// <summary>Returns true when the text has inline or key-backed content for every language.</summary>
        public bool HasAllTranslations
        {
            get
            {
                if (!string.IsNullOrEmpty(Key))
                {
                    return Loc.HasKey(Key);
                }

                return !string.IsNullOrWhiteSpace(En) && !string.IsNullOrWhiteSpace(Es) && !string.IsNullOrWhiteSpace(Fr);
            }
        }

        /// <summary>
        /// Firsts the non empty using the specified first
        /// </summary>
        /// <param name="first">The first</param>
        /// <param name="second">The second</param>
        /// <param name="third">The third</param>
        /// <returns>The string</returns>
        private static string FirstNonEmpty(string first, string second, string third)
        {
            if (!string.IsNullOrEmpty(first)) return first;
            if (!string.IsNullOrEmpty(second)) return second;
            return third ?? string.Empty;
        }

        /// <summary>Resolves the text using <see cref="Resolve" />.</summary>
        public override string ToString() => Resolve();
    }
}
