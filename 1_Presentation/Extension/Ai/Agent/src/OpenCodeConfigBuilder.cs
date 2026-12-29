using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Alis.Extension.Ai.Agent
{
    /// <summary>
    ///     Generates and merges OpenCode configuration with the Alis MCP server and a local model
    ///     provider preset (Ollama, LM Studio, vLLM or custom OpenAI-compatible runtime).
    /// </summary>
    public static class OpenCodeConfigBuilder
    {
        /// <summary>
        /// The schema url
        /// </summary>
        private const string SchemaUrl = "https://opencode.ai/config.json";

        /// <summary>Builds the OpenCode configuration object for the supplied project and settings.</summary>
        public static Dictionary<string, object> BuildConfig(AgentSettings settings, string projectRoot,
            IReadOnlyList<string> engineCommand, bool useRemoteServer)
        {
            AgentSettings normalized = (settings ?? new AgentSettings()).Clone();
            Dictionary<string, object> root = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["$schema"] = SchemaUrl
            };

            Dictionary<string, object> serverEntry = new Dictionary<string, object>(StringComparer.Ordinal);
            if (useRemoteServer)
            {
                serverEntry["type"] = "remote";
                serverEntry["url"] = "http://" + normalized.Host + ":" +
                                     normalized.Port.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/mcp";
                serverEntry["oauth"] = false;
                if (!string.IsNullOrEmpty(normalized.AuthToken))
                {
                    serverEntry["headers"] = new Dictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["Authorization"] = "Bearer " + normalized.AuthToken
                    };
                }
            }
            else
            {
                serverEntry["type"] = "local";
                List<object> command = new List<object>();
                if (engineCommand != null)
                {
                    for (int i = 0; i < engineCommand.Count; i++)
                    {
                        if (!string.IsNullOrWhiteSpace(engineCommand[i]))
                        {
                            command.Add(engineCommand[i]);
                        }
                    }
                }

                if (command.Count == 0)
                {
                    command.Add("Alis.App.Engine");
                }

                command.Add("--mcp-server");
                command.Add("--project");
                command.Add(projectRoot ?? string.Empty);
                serverEntry["command"] = command;
                serverEntry["cwd"] = projectRoot ?? string.Empty;
            }

            serverEntry["protocol"] = "legacy";

            Dictionary<string, object> servers = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["alis"] = serverEntry
            };

            root["mcp"] = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["servers"] = servers
            };

            string providerId = normalized.GetOpenCodeProviderId();
            Dictionary<string, object> provider = new Dictionary<string, object>(StringComparer.Ordinal);
            if (string.Equals(normalized.Provider, "openai-compatible", StringComparison.OrdinalIgnoreCase))
            {
                provider["name"] = "Local OpenAI-compatible";
                provider["package"] = "@opencode/ai/providers/openai-compatible";
                provider["settings"] = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["baseURL"] = normalized.BaseUrl.OriginalString
                };
                if (!string.IsNullOrEmpty(normalized.Model))
                {
                    provider["models"] = new Dictionary<string, object>(StringComparer.Ordinal)
                    {
                        [normalized.Model] = new Dictionary<string, object>(StringComparer.Ordinal)
                    };
                }
            }
            else
            {
                provider["settings"] = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["baseURL"] = normalized.BaseUrl.OriginalString
                };
            }

            root["providers"] = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                [providerId] = provider
            };

            if (!string.IsNullOrEmpty(normalized.Model))
            {
                root["model"] = providerId + "/" + normalized.Model;
            }

            return root;
        }

        /// <summary>Builds formatted OpenCode JSON for the supplied settings.</summary>
        public static string BuildJson(AgentSettings settings, string projectRoot, IReadOnlyList<string> engineCommand,
            bool useRemoteServer)
        {
            return AgentJson.Serialize(BuildConfig(settings, projectRoot, engineCommand, useRemoteServer), true) + "\n";
        }

        /// <summary>Merges Alis configuration into an existing JSON/JSONC config, preserving unrelated settings.</summary>
        public static bool MergeJson(string existingJson, Dictionary<string, object> generated, out string mergedJson,
            out string error)
        {
            error = string.Empty;
            mergedJson = string.Empty;
            Dictionary<string, object> baseObject = null;
            if (!string.IsNullOrWhiteSpace(existingJson))
            {
                if (!AgentJson.TryParse(existingJson, out object parsed, out error))
                {
                    return false;
                }

                baseObject = AgentJson.AsObject(parsed);
                if (baseObject == null)
                {
                    error = "Existing OpenCode configuration must be a JSON object.";
                    return false;
                }
            }

            Dictionary<string, object> merged = AgentJson.MergeObjects(baseObject, generated);
            mergedJson = AgentJson.Serialize(merged, true) + "\n";
            return true;
        }

        /// <summary>
        ///     Writes or updates the project OpenCode config. Existing .opencode/opencode.json (or
        ///     root opencode.json) is merged instead of overwritten when present.
        /// </summary>
        public static bool WriteConfig(string projectRoot, AgentSettings settings,
            IReadOnlyList<string> engineCommand, bool useRemoteServer, out string configPath, out string error)
        {
            configPath = string.Empty;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(projectRoot))
            {
                error = "Project root is required.";
                return false;
            }

            try
            {
                string root = Path.GetFullPath(projectRoot);
                string hiddenPath = Path.Combine(root, ".opencode", "opencode.json");
                string directPath = Path.Combine(root, "opencode.json");
                string targetPath = File.Exists(hiddenPath)
                    ? hiddenPath
                    : File.Exists(directPath)
                        ? directPath
                        : hiddenPath;
                string existing = File.Exists(targetPath) ? File.ReadAllText(targetPath, Encoding.UTF8) : string.Empty;
                Dictionary<string, object> generated = BuildConfig(settings, root, engineCommand, useRemoteServer);
                if (!MergeJson(existing, generated, out string merged, out error))
                {
                    return false;
                }

                string directory = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(targetPath, merged, new UTF8Encoding(false));
                configPath = targetPath;
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not write OpenCode configuration: " + exception.Message;
                return false;
            }
        }
    }
}
