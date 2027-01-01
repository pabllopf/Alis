// --------------------------------------------------------------------------
//  File:SampleLocalizationReloadCoverageTests.cs
//  Alis: tests for sample localization reload and normalization branches
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Xunit;

namespace Alis.Extension.Language.Translator.Test
{
    /// <summary>
    ///     Covers repeated reader initialization and language code normalization edge branches of
    ///     <see cref="SampleLocalization" />.
    /// </summary>
    [Collection("SampleLocalizationState")]
    public class SampleLocalizationReloadCoverageTests
    {
        /// <summary>
        ///     Reads the minimal sample tables for the reload tests.
        /// </summary>
        /// <param name="fileName">Localization file name.</param>
        /// <returns>The localization JSON or null.</returns>
        private static string ReadSample(string fileName)
        {
            switch (fileName)
            {
                case "strings-en.json": return "{\"Hello\":\"Hello\"}";
                case "strings-es.json": return "{\"Hello\":\"Hola\"}";
                case "strings-fr.json": return "{\"Hello\":\"Bonjour\"}";
                default: return null;
            }
        }

        /// <summary>
        ///     Verifies initializing twice with the same reader delegate is a no-op that keeps the manager.
        /// </summary>
        [Fact]
        public void Initialize_WithSameReaderTwice_KeepsExistingManagerAndTables()
        {
            Func<string, string> reader = ReadSample;
            SampleLocalization.Initialize(reader);
            TranslationManager manager = SampleLocalization.Manager;

            SampleLocalization.Initialize(reader);

            Assert.Same(manager, SampleLocalization.Manager);
            Assert.Equal("Hola", SampleLocalization.TranslateForLanguage("es", "Hello"));
        }

        /// <summary>
        ///     Verifies upper-case, trimmed and unsupported language codes normalize to supported codes.
        /// </summary>
        [Fact]
        public void SetLanguage_WithMixedCaseAndWhitespace_NormalizesToSupportedCodes()
        {
            SampleLocalization.Initialize(ReadSample);

            SampleLocalization.SetLanguage("  ES-es  ");
            Assert.Equal("es", SampleLocalization.CurrentLanguage);

            SampleLocalization.SetLanguage("FR-fr");
            Assert.Equal("fr", SampleLocalization.CurrentLanguage);

            SampleLocalization.SetLanguage("DE");
            Assert.Equal("en", SampleLocalization.CurrentLanguage);
        }
    }
}
