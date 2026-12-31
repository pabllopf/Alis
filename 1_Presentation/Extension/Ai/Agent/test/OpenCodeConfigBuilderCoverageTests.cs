using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>
    ///     Covers null/empty/default branches of <see cref="OpenCodeConfigBuilder" /> including
    ///     command normalization, provider variants, remote auth omission and write paths.
    /// </summary>
    public class OpenCodeConfigBuilderCoverageTests
    {
        /// <summary>
        ///     Verifies null settings/root/command defaults and whitespace command filtering.
        /// </summary>
        [Fact]
        public void BuildConfig_NullAndEmptyInputs_UseDefaultsAndOmitEmptyValues()
        {
            Dictionary<string, object> defaults =
                OpenCodeConfigBuilder.BuildConfig(null, null, null, false);
            Dictionary<string, object> servers = AgentJson.GetObject(AgentJson.GetObject(defaults, "mcp"), "servers");
            Dictionary<string, object> alis = AgentJson.GetObject(servers, "alis");
            List<object> command = AgentJson.GetArray(alis, "command");
            Assert.Contains("Alis.App.Engine", command);
            Assert.Equal(string.Empty, AgentJson.GetString(alis, "cwd"));
            Assert.Equal("ollama/qwen3:8b", AgentJson.GetString(defaults, "model"));

            AgentSettings settings = new AgentSettings
            {
                Provider = "openai-compatible",
                BaseUrl = new Uri("http://127.0.0.1:8080/v1"),
                Model = string.Empty
            };
            Dictionary<string, object> custom = OpenCodeConfigBuilder.BuildConfig(settings, "root",
                new[] { "  ", "dotnet", "", "engine.dll" }, false);
            Dictionary<string, object> customProvider = AgentJson.GetObject(
                AgentJson.GetObject(custom, "providers"), "local");
            Assert.Equal("Local OpenAI-compatible", AgentJson.GetString(customProvider, "name"));
            Assert.Null(AgentJson.GetObject(customProvider, "models"));
            Assert.False(custom.ContainsKey("model"));
            List<object> filtered = AgentJson.GetArray(AgentJson.GetObject(
                AgentJson.GetObject(AgentJson.GetObject(custom, "mcp"), "servers"), "alis"), "command");
            Assert.Equal("dotnet", filtered[0]);
            Assert.Equal("engine.dll", filtered[1]);
            Assert.Equal("--mcp-server", filtered[2]);
            Assert.Equal("--project", filtered[3]);
            Assert.Equal("root", filtered[4]);

            Dictionary<string, object> remote = OpenCodeConfigBuilder.BuildConfig(settings, "root",
                new[] { "dotnet" }, true);
            Dictionary<string, object> remoteAlis = AgentJson.GetObject(
                AgentJson.GetObject(AgentJson.GetObject(remote, "mcp"), "servers"), "alis");
            Assert.Equal("remote", AgentJson.GetString(remoteAlis, "type"));
            Assert.Null(AgentJson.GetObject(remoteAlis, "headers"));
        }

        /// <summary>
        ///     Verifies merging into an existing root-level config and error handling when writes
        ///     cannot proceed.
        /// </summary>
        [Fact]
        public void WriteConfig_DirectFileMergeAndFailureBranches_BehaveAsExpected()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-opencode-builder-direct");
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }

            try
            {
                Directory.CreateDirectory(root);
                string directPath = Path.Combine(root, "opencode.json");
                File.WriteAllText(directPath, "{\"theme\":\"dark\"}");
                AgentSettings settings = new AgentSettings
                {
                    Provider = "ollama",
                    BaseUrl = new Uri("http://127.0.0.1:11434/v1"),
                    Model = "qwen3:8b"
                };

                Assert.True(OpenCodeConfigBuilder.WriteConfig(root, settings, new[] { "dotnet" }, false,
                    out string configPath, out string error), error);
                Assert.Equal(directPath, configPath);
                Assert.True(OpenCodeConfigBuilder.MergeJson(File.ReadAllText(directPath),
                    new Dictionary<string, object>(), out string merged, out error), error);
                Assert.Contains("dark", merged);

                File.WriteAllText(directPath, "{broken");
                Assert.False(OpenCodeConfigBuilder.WriteConfig(root, settings, new[] { "dotnet" }, false,
                    out _, out error));
                Assert.NotEmpty(error);

                Assert.False(OpenCodeConfigBuilder.WriteConfig("\0", settings, new[] { "dotnet" }, false,
                    out _, out error));
                Assert.Contains("Could not write", error);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }
    }
}
