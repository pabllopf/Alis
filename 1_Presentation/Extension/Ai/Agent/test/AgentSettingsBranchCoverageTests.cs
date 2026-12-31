using System;
using System.Collections.Generic;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>
    ///     Covers normalization defaults, URL parsing fallbacks, provider aliases and null
    ///     serialization inputs of <see cref="AgentSettings" /> and <see cref="AgentSettingsCodec" />.
    /// </summary>
    public class AgentSettingsBranchCoverageTests
    {
        /// <summary>
        ///     Verifies invalid schema, null fields, blank selection and low limits normalize to
        ///     deterministic defaults.
        /// </summary>
        [Fact]
        public void Normalize_WithInvalidSchemaNullFieldsAndBlankSelection_AppliesDefaults()
        {
            AgentSettings settings = new AgentSettings
            {
                SchemaVersion = 0,
                Host = " ",
                Port = 0,
                AuthToken = null,
                ApiKey = null,
                Provider = null,
                BaseUrl = null,
                Model = null,
                SelectedAgent = " ",
                Mode = null,
                Agents = null,
                MaxFileBytes = 1
            };

            settings.Normalize();

            Assert.Equal(1, settings.SchemaVersion);
            Assert.Equal("127.0.0.1", settings.Host);
            Assert.Equal(AgentSettings.DefaultPort, settings.Port);
            Assert.Equal(string.Empty, settings.AuthToken);
            Assert.Equal(string.Empty, settings.ApiKey);
            Assert.Equal("ollama", settings.Provider);
            Assert.Equal("http://127.0.0.1:11434/v1", settings.BaseUrl.OriginalString);
            Assert.Equal(string.Empty, settings.Model);
            Assert.Equal(AgentProfileCatalog.AssistantId, settings.SelectedAgent);
            Assert.Equal(AgentModes.Build, settings.Mode);
            Assert.Empty(settings.Agents);
            Assert.Equal(1024, settings.MaxFileBytes);
        }

        /// <summary>
        ///     Verifies a relative base URL object falls back to the provider default endpoint.
        /// </summary>
        [Fact]
        public void Normalize_WithRelativeBaseUrl_UsesProviderDefault()
        {
            AgentSettings settings = new AgentSettings
            {
                Provider = "vllm",
                BaseUrl = new Uri("relative/path", UriKind.Relative)
            };

            settings.Normalize();

            Assert.Equal("vllm", settings.Provider);
            Assert.Equal("http://127.0.0.1:8000/v1", settings.BaseUrl.OriginalString);
        }

        /// <summary>
        ///     Verifies base URL parsing rejects null, blank, empty and invalid relative values
        ///     and trims successful absolute URLs.
        /// </summary>
        [Fact]
        public void ParseBaseUrl_WithInvalidAndValidValues_ReturnsNullOrParsedUri()
        {
            Assert.Null(AgentSettings.ParseBaseUrl(null));
            Assert.Null(AgentSettings.ParseBaseUrl(string.Empty));
            Assert.Null(AgentSettings.ParseBaseUrl("   "));
            Assert.Null(AgentSettings.ParseBaseUrl("relative/path"));

            Uri parsed = AgentSettings.ParseBaseUrl("  http://127.0.0.1:8080/v1  ");

            Assert.NotNull(parsed);
            Assert.Equal("http://127.0.0.1:8080/v1", parsed.OriginalString);
        }

        /// <summary>
        ///     Verifies provider aliases normalize consistently and an empty model produces an
        ///     empty model reference.
        /// </summary>
        [Fact]
        public void NormalizeProvider_AndEmptyModel_HandleAliasesAndEmptyReference()
        {
            Assert.Equal("lmstudio", AgentSettings.NormalizeProvider("lm_studio"));
            Assert.Equal("lmstudio", AgentSettings.NormalizeProvider("lm-studio"));
            Assert.Equal("openai-compatible", AgentSettings.NormalizeProvider("openai_compatible"));
            Assert.Equal("openai-compatible", AgentSettings.NormalizeProvider("openai"));
            Assert.Equal("vllm", AgentSettings.NormalizeProvider(" vllm "));
            Assert.Equal("ollama", AgentSettings.NormalizeProvider(null));

            AgentSettings settings = new AgentSettings {Model = " "};
            Assert.Equal(string.Empty, settings.GetModelReference());
        }

        /// <summary>
        ///     Verifies serializing null settings uses normalized defaults and ignores null custom
        ///     agent entries when cloning.
        /// </summary>
        [Fact]
        public void Serialize_WithNullSettingsAndClone_ProducesNormalizedDefaults()
        {
            string json = AgentSettingsCodec.Serialize(null);

            Assert.Contains("\"provider\": \"ollama\"", json);
            Assert.Contains("\"baseUrl\": \"http://127.0.0.1:11434/v1\"", json);
            Assert.Contains("\"agents\": []", json);

            AgentSettings settings = new AgentSettings
            {
                Agents = new List<AgentProfile>
                {
                    null,
                    new AgentProfile {Id = "custom", Name = "Custom", Mode = AgentModes.Plan}
                }
            };
            AgentSettings clone = settings.Clone();

            Assert.Single(clone.Agents);
            Assert.Equal("custom", clone.Agents[0].Id);
            Assert.NotSame(settings.Agents[1], clone.Agents[0]);
        }
    }
}
