// --------------------------------------------------------------------------
//  File:JsonTranslationProviderBranchCoverageTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Threading.Tasks;
using Alis.Extension.Language.Translator.Providers;
using Xunit;

namespace Alis.Extension.Language.Translator.Test
{
    /// <summary>
    ///     The json translation provider branch coverage tests class
    /// </summary>
    public class JsonTranslationProviderBranchCoverageTests
    {
        /// <summary>
        ///     Tests that null translation values are stored and loaded as empty strings.
        /// </summary>
        [Fact]
        public async Task NullValues_AreNormalizedToEmptyStrings()
        {
            JsonTranslationProvider provider = new JsonTranslationProvider();
            await provider.SetTranslationAsync("en", "key", null);
            Assert.Equal(string.Empty, await provider.GetTranslationAsync("en", "key"));

            await provider.SaveTranslationsAsync(new Dictionary<string, Dictionary<string, string>>
            {
                ["fr"] = new Dictionary<string, string> { ["hello"] = null },
                ["de"] = null
            });

            Assert.Equal(0, provider.GetTranslationCount("de"));
            Assert.Null(await provider.GetTranslationAsync("fr", "hello"));
        }
    }
}
