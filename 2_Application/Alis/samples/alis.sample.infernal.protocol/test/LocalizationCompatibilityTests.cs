// --------------------------------------------------------------------------
//  File:LocalizationCompatibilityTests.cs
//  Alis: alis.sample.infernal.protocol - English / Spanish / French localization compatibility tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Linq;
using Alis.Extension.Language.Translator;
using Xunit;

namespace Alis.Sample.InfernalProtocol.Tests
{
    /// <summary>Verifies the sample ships complete English, Spanish and French UI tables.</summary>
    public sealed class LocalizationCompatibilityTests
    {
        /// <summary>
        /// Tests that all supported languages should share keys and provide translations
        /// </summary>
        [Fact]
        public void AllSupportedLanguages_ShouldShareKeysAndProvideTranslations()
        {
            SampleLocalization.Initialize(typeof(InfernalDirector).Assembly);

            System.Collections.Generic.IReadOnlyDictionary<string, string> english = SampleLocalization.Table("en");
            System.Collections.Generic.IReadOnlyDictionary<string, string> spanish = SampleLocalization.Table("es");
            System.Collections.Generic.IReadOnlyDictionary<string, string> french = SampleLocalization.Table("fr");

            Assert.True(english.Count > 5);
            Assert.Equal(english.Keys.OrderBy(key => key, StringComparer.Ordinal),
                spanish.Keys.OrderBy(key => key, StringComparer.Ordinal));
            Assert.Equal(english.Keys.OrderBy(key => key, StringComparer.Ordinal),
                french.Keys.OrderBy(key => key, StringComparer.Ordinal));
            Assert.Contains(english.Keys, key => spanish[key] != english[key]);
            Assert.Contains(english.Keys, key => french[key] != english[key]);
        }

        /// <summary>
        /// Tests that translate for language should return localized text without changing active language
        /// </summary>
        [Fact]
        public void TranslateForLanguage_ShouldReturnLocalizedTextWithoutChangingActiveLanguage()
        {
            SampleLocalization.Initialize(typeof(InfernalDirector).Assembly);
            System.Collections.Generic.IReadOnlyDictionary<string, string> english = SampleLocalization.Table("en");
            System.Collections.Generic.IReadOnlyDictionary<string, string> spanish = SampleLocalization.Table("es");
            System.Collections.Generic.IReadOnlyDictionary<string, string> french = SampleLocalization.Table("fr");
            string key = english.Keys.First(candidate => spanish[candidate] != english[candidate] &&
                                                         french[candidate] != english[candidate]);
            string active = SampleLocalization.CurrentLanguage;

            Assert.Equal(spanish[key], SampleLocalization.TranslateForLanguage("es", key));
            Assert.Equal(french[key], SampleLocalization.TranslateForLanguage("fr", key));
            Assert.Equal(active, SampleLocalization.CurrentLanguage);
        }
    }
}
