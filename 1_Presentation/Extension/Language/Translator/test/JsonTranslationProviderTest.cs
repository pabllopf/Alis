// --------------------------------------------------------------------------
//  File:JsonTranslationProviderTest.cs
//  Alis.Extension.Language.Translator - tests for the generic JSON translation provider
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Alis.Extension.Language.Translator.Cache;
using Alis.Extension.Language.Translator.Pluralization;
using Alis.Extension.Language.Translator.Providers;
using Xunit;

namespace Alis.Extension.Language.Translator.Test
{
    /// <summary>Tests the AOT-safe flat JSON translation provider and its translation manager integration.</summary>
    public class JsonTranslationProviderTest
    {
        /// <summary>The JSON constructor imports string properties and ignores non-string values.</summary>
        [Fact]
        public void JsonConstructor_ShouldImportStringValuesOnly()
        {
            JsonTranslationProvider provider = new JsonTranslationProvider("en", "{\"a\":\"Alpha\",\"b\":\"Beta\",\"n\":12,\"o\":{\"x\":\"y\"},\"arr\":[1]}");

            Assert.Equal("JsonTranslationProvider", provider.Name);
            Assert.Equal(2, provider.GetTranslationCount("en"));
            Assert.Equal("Alpha", provider.GetTranslationAsync("en", "a").Result);
            Assert.Equal("Beta", provider.GetTranslationAsync("en", "b").Result);
            Assert.Null(provider.GetTranslationAsync("en", "n").Result);
        }

        /// <summary>LoadJson reports the imported count, replaces existing keys and rejects invalid input.</summary>
        [Fact]
        public void LoadJson_ShouldReplaceKeysAndValidateArguments()
        {
            JsonTranslationProvider provider = new JsonTranslationProvider();
            Assert.Equal(2, provider.LoadJson("es", "{\"a\":\"Uno\",\"b\":\"Dos\"}"));
            Assert.Equal(1, provider.LoadJson("es", "{\"a\":\"Actualizado\"}"));

            Assert.Equal("Actualizado", provider.GetTranslationAsync("es", "a").Result);
            Assert.Equal("Dos", provider.GetTranslationAsync("es", "b").Result);
            Assert.Equal(0, provider.LoadJson("es", ""));
            Assert.Equal(0, provider.LoadJson("es", "[1,2]"));
            Assert.Throws<ArgumentException>(() => provider.LoadJson(null, "{}"));
            Assert.Throws<ArgumentException>(() => provider.LoadJson(" ", "{}"));
        }

        /// <summary>Translations can be added, updated, removed and queried case-insensitively by language code.</summary>
        [Fact]
        public async Task ProviderCrud_ShouldAddUpdateRemoveAndQuery()
        {
            JsonTranslationProvider provider = new JsonTranslationProvider();

            await provider.SetTranslationAsync("fr", "hello", "Bonjour");
            await provider.SetTranslationAsync("fr", "bye", "Au revoir");
            await provider.SetTranslationAsync("fr", "hello", "Salut");

            Assert.True(provider.HasTranslation("FR", "hello"));
            Assert.False(provider.HasTranslation("fr", "missing"));
            Assert.False(provider.HasTranslation("", "hello"));
            Assert.False(provider.HasTranslation("fr", ""));
            Assert.Equal("Salut", await provider.GetTranslationAsync("FR", "hello"));
            Assert.Null(await provider.GetTranslationAsync("", "hello"));
            Assert.Null(await provider.GetTranslationAsync("fr", ""));
            Assert.Equal(new[] { "bye", "hello" }, (await provider.GetKeysAsync("fr")).ToArray());
            Assert.Empty(await provider.GetKeysAsync("de"));
            Assert.Equal(2, provider.GetTranslationCount("fr"));
            Assert.Equal(0, provider.GetTranslationCount("de"));

            await provider.RemoveTranslationAsync("fr", "bye");
            await provider.RemoveTranslationAsync("fr", "missing");
            await provider.RemoveTranslationAsync("", "hello");
            Assert.Equal(1, provider.GetTranslationCount("fr"));
            Assert.Equal(new[] { "hello" }, (await provider.GetKeysAsync("fr")).ToArray());

            await Assert.ThrowsAsync<ArgumentException>(() => provider.SetTranslationAsync("", "k", "v"));
            await Assert.ThrowsAsync<ArgumentException>(() => provider.SetTranslationAsync("en", "", "v"));
        }

        /// <summary>Loading and saving return detached copies and clear removes everything.</summary>
        [Fact]
        public async Task LoadAndSave_ShouldReturnDetachedCopies()
        {
            JsonTranslationProvider provider = new JsonTranslationProvider("en", "{\"a\":\"Alpha\"}");

            Dictionary<string, Dictionary<string, string>> loaded = await provider.LoadTranslationsAsync();
            loaded["en"]["a"] = "Mutated";
            loaded["en"]["new"] = "Added";
            Assert.Equal("Alpha", await provider.GetTranslationAsync("en", "a"));
            Assert.Null(await provider.GetTranslationAsync("en", "new"));

            await provider.SaveTranslationsAsync(new Dictionary<string, Dictionary<string, string>>
            {
                ["fr"] = new Dictionary<string, string> { ["a"] = "Un" },
                ["empty"] = null
            });
            Assert.Null(await provider.GetTranslationAsync("en", "a"));
            Assert.Equal("Un", await provider.GetTranslationAsync("fr", "a"));
            Assert.Equal(0, provider.GetTranslationCount("empty"));
            await Assert.ThrowsAsync<ArgumentNullException>(() => provider.SaveTranslationsAsync(null));

            provider.Clear();
            Assert.Equal(0, provider.GetTranslationCount("fr"));
        }

        /// <summary>The provider plugs directly into TranslationManager with fallbacks and key enumeration.</summary>
        [Fact]
        public void TranslationManager_ShouldResolveJsonTranslationsAndExposeKeysAndLanguages()
        {
            JsonTranslationProvider provider = new JsonTranslationProvider();
            provider.LoadJson("en", "{\"ui.play\":\"Play\",\"ui.options\":\"Options\"}");
            provider.LoadJson("fr", "{\"ui.play\":\"Jouer\"}");

            LanguageProvider languages = new LanguageProvider();
            languages.AddLanguage(new Lang("en", "English", "English", "en-US", true));
            languages.AddLanguage(new Lang("fr", "French", "Français", "fr-FR", false));
            TranslationManager manager = new TranslationManager(languages, provider, new MemoryTranslationCache(), new PluralizationEngine());
            manager.SetFallbackLanguages("en");

            Assert.True(manager.HasLanguage("en"));
            Assert.True(manager.HasLanguage("fr"));
            Assert.False(manager.HasLanguage("de"));
            Assert.False(manager.HasLanguage(null));
            Assert.Equal(new[] { "ui.options", "ui.play" }, manager.GetKeys("en").ToArray());
            Assert.Empty(manager.GetKeys("de"));
            Assert.Empty(manager.GetKeys(null));

            manager.SetLanguage("fr");
            Assert.Equal("Jouer", manager.Translate("ui.play"));
            Assert.Equal("Options", manager.Translate("ui.options"));
        }
    }
}
