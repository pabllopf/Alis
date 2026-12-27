using System;
using System.Collections.Generic;
using System.Globalization;

namespace Alis.Extension.Ai.Agent
{
    /// <summary>
    ///     Project-scoped configuration for the embedded agent integration: MCP transport,
    ///     edit permissions and the OpenCode local-model provider profile.
    /// </summary>
    public sealed class AgentSettings
    {
        /// <summary>Default localhost port used by the in-engine MCP HTTP server.</summary>
        public const int DefaultPort = 43710;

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
        public string BaseUrl { get; set; } = "http://127.0.0.1:11434/v1";

        /// <summary>Gets or sets the default local model id.</summary>
        public string Model { get; set; } = "qwen3:8b";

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
            Provider = NormalizeProvider(Provider);
            if (string.IsNullOrWhiteSpace(BaseUrl))
            {
                BaseUrl = GetDefaultBaseUrl(Provider);
            }
            else
            {
                BaseUrl = BaseUrl.Trim();
            }

            Model = (Model ?? string.Empty).Trim();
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
                Model = Model
            };
            copy.Normalize();
            return copy;
        }

        /// <summary>Gets the OpenCode provider id used for the configured local runtime.</summary>
        public string GetOpenCodeProviderId() =>
            string.Equals(Provider, "openai-compatible", StringComparison.OrdinalIgnoreCase) ? "local" : Provider;

        /// <summary>Gets the OpenCode model reference for the configured provider and model.</summary>
        public string GetModelReference()
        {
            Normalize();
            return string.IsNullOrEmpty(Model) ? string.Empty : GetOpenCodeProviderId() + "/" + Model;
        }

        /// <summary>Gets the default OpenAI-compatible endpoint for a provider preset.</summary>
        public static string GetDefaultBaseUrl(string provider)
        {
            switch (NormalizeProvider(provider))
            {
                case "lmstudio":
                    return "http://127.0.0.1:1234/v1";
                case "vllm":
                    return "http://127.0.0.1:8000/v1";
                case "openai-compatible":
                    return "http://127.0.0.1:8080/v1";
                default:
                    return "http://127.0.0.1:11434/v1";
            }
        }

        /// <summary>Canonicalizes a provider preset identifier.</summary>
        public static string NormalizeProvider(string provider)
        {
            string value = (provider ?? string.Empty).Trim().ToLowerInvariant();
            if (value == "ollama" || value == "lmstudio" || value == "vllm" || value == "openai-compatible")
            {
                return value;
            }

            if (value == "lm-studio" || value == "lm_studio")
            {
                return "lmstudio";
            }

            if (value == "custom" || value == "openai" || value == "local" || value == "openai_compatible")
            {
                return "openai-compatible";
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
                ["baseUrl"] = normalized.BaseUrl,
                ["model"] = normalized.Model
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
                BaseUrl = AgentJson.GetString(root, "baseUrl", string.Empty),
                Model = AgentJson.GetString(root, "model", string.Empty)
            };
            result.Normalize();
            settings = result;
            return true;
        }
    }
}
