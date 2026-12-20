//  --------------------------------------------------------------------------
//  File:LocalizedText.cs
//  Alis: Guerras del Egeo — bilingual text value (English / Spanish)
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Localization
{
    /// <summary>
    ///     A text value available in English and Spanish. Data files use the JSON shape
    ///     <c>{ "en": "...", "es": "..." }</c>; the active language is chosen when the text is
    ///     resolved, falling back to the other language when one translation is missing.
    /// </summary>
    public sealed class LocalizedText
    {
        /// <summary>English text.</summary>
        public string En { get; set; } = string.Empty;

        /// <summary>Spanish text.</summary>
        public string Es { get; set; } = string.Empty;

        /// <summary>Creates an empty localized text.</summary>
        public LocalizedText()
        {
        }

        /// <summary>Creates a localized text with explicit translations.</summary>
        /// <param name="en">English text.</param>
        /// <param name="es">Spanish text.</param>
        public LocalizedText(string en, string es)
        {
            En = en ?? string.Empty;
            Es = es ?? string.Empty;
        }

        /// <summary>Resolves the text in the currently selected language.</summary>
        /// <returns>The text to display.</returns>
        public string Resolve()
        {
            if (Loc.Current == Language.Spanish)
            {
                return !string.IsNullOrEmpty(Es) ? Es : En;
            }

            return !string.IsNullOrEmpty(En) ? En : Es;
        }

        /// <summary>Resolves the text using <see cref="Resolve" />.</summary>
        public override string ToString() => Resolve();
    }
}
