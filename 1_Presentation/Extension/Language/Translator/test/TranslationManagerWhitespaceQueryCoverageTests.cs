using System;
using Alis.Extension.Language.Translator;
using Xunit;

namespace Alis.Extension.Language.Translator.Test
{
    /// <summary>
    ///     Covers blank-input query boundaries in <see cref="TranslationManager" />.
    /// </summary>
    public class TranslationManagerWhitespaceQueryCoverageTests
    {
        /// <summary>
        ///     Verifies blank and unknown codes report no language and no keys.
        /// </summary>
        [Fact]
        public void HasLanguageAndGetKeys_WithBlankOrUnknownCodes_ReturnEmptyResults()
        {
            TranslationManager manager = new TranslationManager();

            Assert.False(manager.HasLanguage(null));
            Assert.False(manager.HasLanguage("   "));
            Assert.False(manager.HasLanguage("missing"));

            Assert.Empty(manager.GetKeys(null));
            Assert.Empty(manager.GetKeys("   "));
            Assert.Empty(manager.GetKeys("missing"));
        }
    }
}
