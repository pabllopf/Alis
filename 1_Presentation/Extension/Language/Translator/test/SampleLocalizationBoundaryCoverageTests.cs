using System;
using Xunit;

namespace Alis.Extension.Language.Translator.Test
{
    /// <summary>
    ///     Covers assembly fallback, phrase-rule filtering and cache branches of
    ///     <see cref="SampleLocalization" />.
    /// </summary>
    [Collection("SampleLocalizationState")]
    public class SampleLocalizationBoundaryCoverageTests
    {
        private static string ReadSuffixRules(string fileName)
        {
            switch (fileName)
            {
                case "strings-en.json":
                    return "{\"ID-\":\"DASH-\",\"ID/\":\"SLASH/\",\"ID$\":\"DOLLAR$\",\"ID+\":\"PLUS+\"," +
                           "\"ID%\":\"PCT%\",\"ID|\":\"PIPE|\",\"ID(\":\"OPEN(\",\"ID)\":\"CLOSE)\"," +
                           "\" ID\":\"LEAD\",\"ID:\":\"COLON:\",\"A\":\"LETTER\",\"1\":\"ONE\",\"!!\":\"BANG\",\"Hello\":\"Hello\"}";
                case "strings-es.json":
                    return "{\"ID-\":\"GUION-\",\"ID/\":\"BARRA/\",\"ID$\":\"DOLAR$\",\"ID+\":\"MAS+\"," +
                           "\"ID%\":\"PORC%\",\"ID|\":\"TUBO|\",\"ID(\":\"ABRE(\",\"ID)\":\"CIERRA)\"," +
                           "\" ID\":\"INICIO\",\"ID:\":\"DOSPUNTOS:\",\"A\":\"LETRA\",\"1\":\"UNO\",\"!!\":\"EXCL\",\"Hello\":\"Hola\"}";
                case "strings-fr.json":
                    return "{\"Hello\":\"Bonjour\"}";
                default:
                    return null;
            }
        }

        private static string ReadSimpleWithoutFrench(string fileName)
        {
            if (fileName == "strings-fr.json")
            {
                throw new InvalidOperationException("missing");
            }

            return fileName == "strings-es.json" ? "{\"Hello\":\"Hola\"}" : "{\"Hello\":\"Hello\"}";
        }

        private static string ReadSimple(string fileName)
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
        ///     Verifies the assembly overload loads empty tables for assemblies without resources and ignores repeated calls.
        /// </summary>
        [Fact]
        public void Initialize_WithAssemblyWithoutResources_LoadsEmptyTablesAndRepeatsNoOp()
        {
            SampleLocalization.Initialize(typeof(SampleLocalizationBoundaryCoverageTests).Assembly);
            SampleLocalization.Initialize(typeof(SampleLocalizationBoundaryCoverageTests).Assembly);

            Assert.Equal("en", SampleLocalization.CurrentLanguage);
            Assert.NotNull(SampleLocalization.Manager);
            Assert.False(SampleLocalization.HasTranslation("en", "MissingKey"));
            Assert.Empty(SampleLocalization.Table("en"));

            SampleLocalization.Initialize(typeof(object).Assembly);

            Assert.False(SampleLocalization.HasTranslation("es", "MissingKey"));
        }

        /// <summary>
        ///     Verifies translation falls back to the original text when the requested table failed to load.
        /// </summary>
        [Fact]
        public void TranslateForLanguage_WhenTableIsMissing_ReturnsOriginalText()
        {
            SampleLocalization.Initialize(ReadSimpleWithoutFrench);

            Assert.Equal("Hello", SampleLocalization.TranslateForLanguage("fr", "Hello"));
            Assert.Null(SampleLocalization.TranslateForLanguage("fr", null));
            Assert.Equal(string.Empty, SampleLocalization.TranslateForLanguage("fr", string.Empty));
        }

        /// <summary>
        ///     Verifies every supported phrase suffix is recognized while short and symbol-only keys stay exact-only.
        /// </summary>
        [Fact]
        public void Translate_AppliesAllPhraseSuffixesAndSkipsShortOrSymbolOnlyKeys()
        {
            SampleLocalization.Initialize(ReadSuffixRules);
            SampleLocalization.SetLanguage("es");

            Assert.Equal("GUION- x", SampleLocalization.Translate("ID- x"));
            Assert.Equal("BARRA/ x", SampleLocalization.Translate("ID/ x"));
            Assert.Equal("DOLAR$ x", SampleLocalization.Translate("ID$ x"));
            Assert.Equal("MAS+ x", SampleLocalization.Translate("ID+ x"));
            Assert.Equal("PORC% x", SampleLocalization.Translate("ID% x"));
            Assert.Equal("TUBO| x", SampleLocalization.Translate("ID| x"));
            Assert.Equal("ABRE( x", SampleLocalization.Translate("ID( x"));
            Assert.Equal("CIERRA) x", SampleLocalization.Translate("ID) x"));
            Assert.Equal("INICIO x", SampleLocalization.Translate(" ID x"));
            Assert.Equal("DOSPUNTOS: x", SampleLocalization.Translate("ID: x"));
            Assert.Equal("A x", SampleLocalization.Translate("A x"));
            Assert.Equal("1 x", SampleLocalization.Translate("1 x"));
            Assert.Equal("!! x", SampleLocalization.Translate("!! x"));
        }

        /// <summary>
        ///     Verifies repeated translations in the same language use the cached result.
        /// </summary>
        [Fact]
        public void Translate_RepeatedLookupUsesCachedValue()
        {
            SampleLocalization.Initialize(ReadSimple);
            SampleLocalization.SetLanguage("es");

            Assert.Equal("Hola", SampleLocalization.Translate("Hello"));
            Assert.Equal("Hola", SampleLocalization.Translate("Hello"));
        }
    }
}
