using System;
using System.Collections.Generic;
using System.Reflection;
using Xunit;

namespace Alis.Extension.Language.Translator.Test
{
    /// <summary>
    ///     Covers the sample localization facade: loading tables, exact and phrase translation,
    ///     language cycling, normalization and per-language queries.
    /// </summary>
    [Collection("SampleLocalizationState")]
    public class SampleLocalizationCoverageTests
    {
        private const string EnglishJson = "{\"Hello\":\"Hello\",\"SCORE \":\"SCORE \",\"SCORE\":\"SCORE\",\"Wave 10 \":\"Wave 10 \",\"Wave \":\"Wave \",\"Menu: \":\"Menu: \"}";
        private const string SpanishJson = "{\"Hello\":\"Hola\",\"SCORE \":\"PUNTOS \",\"SCORE\":\"PUNTUACIÓN\",\"Wave 10 \":\"Oleada 10 \",\"Wave \":\"Oleada \",\"Menu: \":\"Menú: \"}";
        private const string FrenchJson = "{\"Hello\":\"Bonjour\",\"SCORE \":\"SCORE \",\"SCORE\":\"SCORE\",\"Wave 10 \":\"Vague 10 \",\"Wave \":\"Vague \",\"Menu: \":\"Menu : \"}";

        private static string ReadSample(string fileName)
        {
            switch (fileName)
            {
                case "strings-en.json": return EnglishJson;
                case "strings-es.json": return SpanishJson;
                case "strings-fr.json": return FrenchJson;
                default: return null;
            }
        }

        private static string ReadSampleWithThrowingFrench(string fileName)
        {
            if (fileName == "strings-fr.json")
            {
                throw new InvalidOperationException("missing");
            }

            return ReadSample(fileName);
        }

        [Fact]
        public void Initialize_WithReader_LoadsAllLanguagesAndTables()
        {
            SampleLocalization.Initialize(ReadSample);

            Assert.Equal("en", SampleLocalization.CurrentLanguage);
            Assert.Equal("English", SampleLocalization.CurrentLanguageName);
            Assert.Equal("F8: English", SampleLocalization.LanguageHint);
            Assert.NotNull(SampleLocalization.Manager);
            Assert.True(SampleLocalization.HasTranslation("en", "Hello"));
            Assert.True(SampleLocalization.HasTranslation("es-ES", "Hello"));
            Assert.True(SampleLocalization.HasTranslation("fr-FR", "Hello"));
            Assert.False(SampleLocalization.HasTranslation("es", "Missing"));

            IReadOnlyDictionary<string, string> table = SampleLocalization.Table("es");
            Assert.Equal("Hola", table["Hello"]);
            Assert.Equal("Hello", SampleLocalization.Table("de")["Hello"]);
        }

        [Fact]
        public void Initialize_WithNullArgumentsAndReaderFailure_UsesFallbackTables()
        {
            SampleLocalization.Initialize(ReadSample);
            SampleLocalization.Initialize((Assembly) null);
            SampleLocalization.Initialize((Func<string, string>) null);

            SampleLocalization.Initialize(ReadSampleWithThrowingFrench);

            Assert.Equal("Hello", SampleLocalization.Translate("Hello"));
            Assert.False(SampleLocalization.HasTranslation("fr", "Hello"));
            Assert.Empty(SampleLocalization.Table("fr"));
        }

        [Fact]
        public void Translate_UsesExactEntriesBeforePhraseRulesAndKeepsNumbers()
        {
            SampleLocalization.Initialize(ReadSample);
            SampleLocalization.SetLanguage("es");

            Assert.Equal("PUNTUACIÓN", SampleLocalization.Translate("SCORE"));
            Assert.Equal("PUNTOS 123", SampleLocalization.Translate("SCORE 123"));
            Assert.Equal("Oleada 10 7", SampleLocalization.Translate("Wave 10 7"));
            Assert.Equal("Oleada 3", SampleLocalization.Translate("Wave 3"));
            Assert.Equal("Menú: ", SampleLocalization.Translate("Menu: "));
            Assert.Equal("Unknown", SampleLocalization.Translate("Unknown"));
            Assert.Null(SampleLocalization.Translate(null));
            Assert.Equal(string.Empty, SampleLocalization.Translate(string.Empty));
        }

        [Fact]
        public void TranslateForLanguage_DoesNotChangeActiveLanguage()
        {
            SampleLocalization.Initialize(ReadSample);

            Assert.Equal("Hola", SampleLocalization.TranslateForLanguage("es-ES", "Hello"));
            Assert.Equal("Bonjour", SampleLocalization.TranslateForLanguage("fr", "Hello"));
            Assert.Equal("Hello", SampleLocalization.TranslateForLanguage("de", "Hello"));
            Assert.Equal(string.Empty, SampleLocalization.TranslateForLanguage("es", string.Empty));
            Assert.Equal("en", SampleLocalization.CurrentLanguage);
        }

        [Fact]
        public void Toggle_CyclesLanguagesAndUpdatesDisplayNames()
        {
            SampleLocalization.Initialize(ReadSample);

            Assert.Equal("es", SampleLocalization.Toggle());
            Assert.Equal("Español", SampleLocalization.CurrentLanguageName);
            Assert.Equal("Hola", SampleLocalization.Translate("Hello"));
            Assert.Equal("fr", SampleLocalization.Toggle());
            Assert.Equal("Français", SampleLocalization.CurrentLanguageName);
            Assert.Equal("Bonjour", SampleLocalization.Translate("Hello"));
            Assert.Equal("en", SampleLocalization.Toggle());
            Assert.Equal("English", SampleLocalization.CurrentLanguageName);
        }

        [Fact]
        public void SetLanguage_NormalizesLocalesAndHandlesInvalidOrRepeatedCodes()
        {
            SampleLocalization.Initialize(ReadSample);

            SampleLocalization.SetLanguage("es-ES");
            Assert.Equal("es", SampleLocalization.CurrentLanguage);
            SampleLocalization.SetLanguage("es");
            Assert.Equal("es", SampleLocalization.CurrentLanguage);
            SampleLocalization.SetLanguage("fr-FR");
            Assert.Equal("fr", SampleLocalization.CurrentLanguage);
            SampleLocalization.SetLanguage("de-DE");
            Assert.Equal("en", SampleLocalization.CurrentLanguage);
            SampleLocalization.SetLanguage(null);
            Assert.Equal("en", SampleLocalization.CurrentLanguage);
            SampleLocalization.SetLanguage("  ");
            Assert.Equal("en", SampleLocalization.CurrentLanguage);
        }

        [Fact]
        public void Table_ReturnsDetachedCopyOfRequestedLanguage()
        {
            SampleLocalization.Initialize(ReadSample);
            Dictionary<string, string> copy = (Dictionary<string, string>) SampleLocalization.Table("es");
            copy["Hello"] = "Changed";

            Assert.Equal("Hola", SampleLocalization.Table("es")["Hello"]);
        }
    }
}
