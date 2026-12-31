using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Alis.Extension.Ai.Agent
{
    /// <summary>
    ///     Project-scoped configuration for the embedded agent integration: MCP transport,
    ///     edit permissions and the OpenCode local-model provider profile.
    /// </summary>
    [SuppressMessage("SonarAnalyzer.CSharp", "S1075", Justification = "Local loopback provider defaults are intentional for offline model runtimes")]
    public sealed class AgentSettings
    {
        /// <summary>Default localhost port used by the in-engine MCP HTTP server.</summary>
        public const int DefaultPort = 43710;

        /// <summary>Provider preset identifier for OpenAI-compatible endpoints.</summary>
        private const string OpenAiCompatibleProvider = "openai-compatible";

        /// <summary>Gets or sets the settings schema version.</summary>
        public int SchemaVersion { get; set; } = 1;

        /// <summary>Gets or sets whether the MCP server is available for this project.</summary>
        public bool EnableMcpServer { get; set; } = true;

        /// <summary>Gets or sets whether the in-engine HTTP MCP server starts automatically.</summary>
        public bool AutoStartServer { get; set; } = true;

        /// <summary>Gets or sets the HTTP bind host.</summary>
        public string Host { get; set; } = "127.0.0.1";

        /// <summary>Gets or sets the HTTP MCP port.</summary>
        public int Port { get; set; } = DefaultPort;

        /// <summary>Gets or sets an optional bearer token required by the HTTP MCP server.</summary>
        public string AuthToken { get; set; } = string.Empty;

        /// <summary>Gets or sets whether agent tools may create and write project files.</summary>
        public bool AllowFileWrites { get; set; } = true;

        /// <summary>Gets or sets whether agent tools may delete project files.</summary>
        public bool AllowFileDeletes { get; set; } = true;

        /// <summary>Gets or sets the per-file read/write size limit in bytes.</summary>
        public int MaxFileBytes { get; set; } = 4 * 1024 * 1024;

        /// <summary>Gets or sets the local model provider preset (ollama, lmstudio, vllm or openai-compatible).</summary>
        public string Provider { get; set; } = "ollama";

        /// <summary>Gets or sets the OpenAI-compatible provider base URL.</summary>
        public Uri BaseUrl { get; set; } = new Uri("http://127.0.0.1:11434/v1");

        /// <summary>Gets or sets the default local model id.</summary>
        public string Model { get; set; } = "qwen3:8b";

        /// <summary>Gets or sets the optional bearer key used by OpenAI-compatible model providers.</summary>
        public string ApiKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the identifier of the agent selected in the assistant panel.</summary>
        public string SelectedAgent { get; set; } = AgentProfileCatalog.AssistantId;

        /// <summary>Gets or sets the default assistant execution mode (ask, plan or build).</summary>
        public string Mode { get; set; } = AgentModes.Build;

        /// <summary>Gets or sets the user-defined custom agents persisted for this project.</summary>
        public List<AgentProfile> Agents { get; set; } = new List<AgentProfile>();

        /// <summary>Normalizes fields to supported values and deterministic defaults.</summary>
        public void Normalize()
        {
            if (SchemaVersion <= 0)
            {
                SchemaVersion = 1;
            }

            Host = string.IsNullOrWhiteSpace(Host) ? "127.0.0.1" : Host.Trim();
            if (Port <= 0 || Port > 65535)
            {
                Port = DefaultPort;
            }

            AuthToken = (AuthToken ?? string.Empty).Trim();
            ApiKey = (ApiKey ?? string.Empty).Trim();
            Provider = NormalizeProvider(Provider);
            BaseUrl = NormalizeBaseUrl(BaseUrl, Provider);

            Model = (Model ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(SelectedAgent))
            {
                SelectedAgent = AgentProfileCatalog.AssistantId;
            }
            else
            {
                SelectedAgent = AgentProfile.NormalizeId(SelectedAgent);
            }

            Mode = AgentModes.Normalize(Mode);
            Agents = AgentProfileCatalog.SanitizeCustom(Agents);
            if (MaxFileBytes < 1024)
            {
                MaxFileBytes = 1024;
            }
            else if (MaxFileBytes > 64 * 1024 * 1024)
            {
                MaxFileBytes = 64 * 1024 * 1024;
            }
        }

        /// <summary>Creates a normalized deep copy.</summary>
        public AgentSettings Clone()
        {
            AgentSettings copy = new AgentSettings
            {
                SchemaVersion = SchemaVersion,
                EnableMcpServer = EnableMcpServer,
                AutoStartServer = AutoStartServer,
                Host = Host,
                Port = Port,
                AuthToken = AuthToken,
                AllowFileWrites = AllowFileWrites,
                AllowFileDeletes = AllowFileDeletes,
                MaxFileBytes = MaxFileBytes,
                Provider = Provider,
                BaseUrl = BaseUrl,
                Model = Model,
                ApiKey = ApiKey,
                SelectedAgent = SelectedAgent,
                Mode = Mode,
                Agents = new List<AgentProfile>()
            };
            if (Agents != null)
            {
                for (int i = 0; i < Agents.Count; i++)
                {
                    if (Agents[i] != null)
                    {
                        copy.Agents.Add(Agents[i].Clone());
                    }
                }
            }

            copy.Normalize();
            return copy;
        }

        /// <summary>Gets the OpenCode provider id used for the configured local runtime.</summary>
        public string GetOpenCodeProviderId() =>
            string.Equals(Provider, OpenAiCompatibleProvider, StringComparison.OrdinalIgnoreCase) ? "local" : Provider;

        /// <summary>Gets the OpenCode model reference for the configured provider and model.</summary>
        public string GetModelReference()
        {
            Normalize();
            return string.IsNullOrEmpty(Model) ? string.Empty : GetOpenCodeProviderId() + "/" + Model;
        }

        /// <summary>Gets the default OpenAI-compatible endpoint for a provider preset.</summary>
        public static Uri GetDefaultBaseUrl(string provider)
        {
            switch (NormalizeProvider(provider))
            {
                case "lmstudio":
                    return new Uri("http://127.0.0.1:1234/v1");
                case "vllm":
                    return new Uri("http://127.0.0.1:8000/v1");
                case OpenAiCompatibleProvider:
                    return new Uri("http://127.0.0.1:8080/v1");
                default:
                    return new Uri("http://127.0.0.1:11434/v1");
            }
        }

        /// <summary>
        ///     Parses a base URL string, returning null for empty or invalid values so
        ///     <see cref="Normalize" /> can apply the provider default.
        /// </summary>
        /// <param name="value">Candidate base URL text.</param>
        /// <returns>The parsed absolute URI, or null when the text is not a valid absolute URL.</returns>
        public static Uri ParseBaseUrl(string value)
        {
            string trimmed = (value ?? string.Empty).Trim();
            if (trimmed.Length == 0)
            {
                return null;
            }

            return Uri.TryCreate(trimmed, UriKind.Absolute, out Uri parsed) ? parsed : null;
        }

        /// <summary>
        /// Normalizes the base url using the specified base url
        /// </summary>
        /// <param name="baseUrl">The base url</param>
        /// <param name="provider">The provider</param>
        /// <returns>The uri</returns>
        private static Uri NormalizeBaseUrl(Uri baseUrl, string provider)
        {
            if (baseUrl == null || string.IsNullOrWhiteSpace(baseUrl.OriginalString))
            {
                return GetDefaultBaseUrl(provider);
            }

            Uri parsed = ParseBaseUrl(baseUrl.OriginalString);
            return parsed ?? GetDefaultBaseUrl(provider);
        }

        /// <summary>Canonicalizes a provider preset identifier.</summary>
        public static string NormalizeProvider(string provider)
        {
            string value = (provider ?? string.Empty).Trim().ToLowerInvariant();
            if (value == "ollama" || value == "lmstudio" || value == "vllm" || value == OpenAiCompatibleProvider)
            {
                return value;
            }

            if (value == "lm-studio" || value == "lm_studio")
            {
                return "lmstudio";
            }

            if (value == "custom" || value == "openai" || value == "local" || value == "openai_compatible")
            {
                return OpenAiCompatibleProvider;
            }

            return "ollama";
        }
    }

    /// <summary>Deterministic JSON codec for <see cref="AgentSettings" />.</summary>
    public static class AgentSettingsCodec
    {
        /// <summary>Serializes settings as readable JSON.</summary>
        public static string Serialize(AgentSettings settings)
        {
            AgentSettings normalized = (settings ?? new AgentSettings()).Clone();
            List<object> agents = new List<object>();
            for (int i = 0; i < normalized.Agents.Count; i++)
            {
                agents.Add(normalized.Agents[i].ToJson());
            }

            Dictionary<string, object> root = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["schemaVersion"] = normalized.SchemaVersion,
                ["enableMcpServer"] = normalized.EnableMcpServer,
                ["autoStartServer"] = normalized.AutoStartServer,
                ["host"] = normalized.Host,
                ["port"] = normalized.Port,
                ["authToken"] = normalized.AuthToken,
                ["allowFileWrites"] = normalized.AllowFileWrites,
                ["allowFileDeletes"] = normalized.AllowFileDeletes,
                ["maxFileBytes"] = normalized.MaxFileBytes,
                ["provider"] = normalized.Provider,
                ["baseUrl"] = normalized.BaseUrl == null ? string.Empty : normalized.BaseUrl.OriginalString,
                ["model"] = normalized.Model,
                ["apiKey"] = normalized.ApiKey,
                ["selectedAgent"] = normalized.SelectedAgent,
                ["mode"] = normalized.Mode,
                ["agents"] = agents
            };
            return AgentJson.Serialize(root, true) + "\n";
        }

        /// <summary>Parses and validates settings JSON.</summary>
        public static bool TryDeserialize(string json, out AgentSettings settings, out string error)
        {
            settings = new AgentSettings();
            error = string.Empty;
            if (!AgentJson.TryParse(json, out object parsed, out error))
            {
                return false;
            }

            Dictionary<string, object> root = AgentJson.AsObject(parsed);
            if (root == null)
            {
                error = "Agent settings JSON must be an object.";
                return false;
            }

            int schemaVersion = AgentJson.GetInt(root, "schemaVersion", 1);
            if (schemaVersion > 1)
            {
                error = "Agent settings schema version " + schemaVersion.ToString(CultureInfo.InvariantCulture) +
                        " is newer than supported 1.";
                return false;
            }

            AgentSettings result = new AgentSettings
            {
                SchemaVersion = schemaVersion,
                EnableMcpServer = AgentJson.GetBool(root, "enableMcpServer", true),
                AutoStartServer = AgentJson.GetBool(root, "autoStartServer", true),
                Host = AgentJson.GetString(root, "host", "127.0.0.1"),
                Port = AgentJson.GetInt(root, "port", AgentSettings.DefaultPort),
                AuthToken = AgentJson.GetString(root, "authToken", string.Empty),
                AllowFileWrites = AgentJson.GetBool(root, "allowFileWrites", true),
                AllowFileDeletes = AgentJson.GetBool(root, "allowFileDeletes", true),
                MaxFileBytes = AgentJson.GetInt(root, "maxFileBytes", 4 * 1024 * 1024),
                Provider = AgentJson.GetString(root, "provider", "ollama"),
                BaseUrl = AgentSettings.ParseBaseUrl(AgentJson.GetString(root, "baseUrl", string.Empty)),
                Model = AgentJson.GetString(root, "model", string.Empty),
                ApiKey = AgentJson.GetString(root, "apiKey", string.Empty),
                SelectedAgent = AgentJson.GetString(root, "selectedAgent", AgentProfileCatalog.AssistantId),
                Mode = AgentJson.GetString(root, "mode", AgentModes.Build)
            };
            List<object> customAgents = AgentJson.GetArray(root, "agents");
            if (customAgents != null)
            {
                for (int i = 0; i < customAgents.Count; i++)
                {
                    Dictionary<string, object> item = AgentJson.AsObject(customAgents[i]);
                    if (item != null)
                    {
                        result.Agents.Add(AgentProfile.FromJson(item));
                    }
                }
            }

            result.Normalize();
            settings = result;
            return true;
        }
    }
}
