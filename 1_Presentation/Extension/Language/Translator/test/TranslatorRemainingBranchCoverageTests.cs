using System.Collections.Generic;
using System.Threading.Tasks;
using Alis.Extension.Language.Translator.Abstractions;
using Alis.Extension.Language.Translator.Cache;
using Alis.Extension.Language.Translator.Pluralization;
using Alis.Extension.Language.Translator.Providers;
using Moq;
using Xunit;

namespace Alis.Extension.Language.Translator.Test
{
    /// <summary>
    ///     Covers remaining translation provider and manager branches.
    /// </summary>
    public class TranslatorRemainingBranchCoverageTests
    {
        /// <summary>
        ///     Verifies JSON import and key lookup handle empty values, whitespace and unknown
        ///     language codes.
        /// </summary>
        [Fact]
        public async Task JsonTranslationProvider_ImportedEmptyValue_AndUnknownKeyLookup()
        {
            JsonTranslationProvider provider = new JsonTranslationProvider("en", "{\"empty\":\"\"}");

            int imported = provider.LoadJson("en", "{\"value\":\"ok\"}");

            Assert.Equal(1, imported);
            Assert.Equal(string.Empty, await provider.GetTranslationAsync("en", "empty"));
            Assert.Empty(await provider.GetKeysAsync(" "));
            Assert.Empty(await provider.GetKeysAsync("missing"));
        }

        /// <summary>
        ///     Verifies the translation manager handles a provider that returns a null key sequence.
        /// </summary>
        [Fact]
        public void TranslationManager_GetKeys_WithNullProviderResult_ReturnsEmpty()
        {
            Mock<ITranslationProvider> provider = new Mock<ITranslationProvider>();
            provider.Setup(p => p.GetKeysAsync(It.IsAny<string>()))
                .Returns(Task.FromResult<IEnumerable<string>>(null));
            TranslationManager manager = new TranslationManager(
                new LanguageProvider(),
                provider.Object,
                new MemoryTranslationCache(),
                new PluralizationEngine());
            manager.AddLanguage("English", "en");

            IReadOnlyList<string> keys = manager.GetKeys("en");

            Assert.Empty(keys);
        }
    }
}
