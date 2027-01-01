using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>
    ///     Covers remaining profile, configuration, JSON, runner, policy and chat client
    ///     branches in the AI agent extension.
    /// </summary>
    public class AgentRemainingCoverageTests
    {
        /// <summary>
        ///     Scripted chat client that records completion requests for assertion.
        /// </summary>
        private sealed class RecordingChatClient : IAgentChatClient
        {
            /// <summary>
            ///     Gets the queued chat responses.
            /// </summary>
            public Queue<AgentChatResponse> Responses { get; } = new Queue<AgentChatResponse>();

            /// <summary>
            ///     Gets the captured completion requests.
            /// </summary>
            public List<AgentChatCompletionRequest> Requests { get; } = new List<AgentChatCompletionRequest>();

            /// <summary>
            ///     Gets the endpoint URL.
            /// </summary>
            public Uri EndpointUrl => new Uri("http://custom.invalid/v1/chat/completions");

            /// <summary>
            ///     Gets the models endpoint URL.
            /// </summary>
            public Uri ModelsEndpointUrl => new Uri("http://custom.invalid/v1/models");

            /// <summary>
            ///     Returns an empty model list.
            /// </summary>
            public bool TryListModels(out List<AgentModelInfo> models, out string error)
            {
                models = new List<AgentModelInfo>();
                error = string.Empty;
                return true;
            }

            /// <summary>
            ///     Returns the next scripted response and records the request.
            /// </summary>
            public AgentChatResponse Chat(AgentChatCompletionRequest request, CancellationToken cancellationToken)
            {
                Requests.Add(request);
                return Responses.Count > 0 ? Responses.Dequeue() : AgentChatResponse.Ok("done", null);
            }

            /// <summary>
            ///     Releases no unmanaged resources.
            /// </summary>
            public void Dispose()
            {
            }
        }

        /// <summary>
        ///     Verifies identifier normalization and catalog lookup fallback behavior.
        /// </summary>
        [Fact]
        public void AgentProfile_NormalizeAndCatalogFallbacks_ReturnDefaults()
        {
            Assert.Equal("assistant", AgentProfile.NormalizeId("!!!"));
            Assert.Equal(AgentProfileCatalog.AssistantId,
                AgentProfileCatalog.Find(new List<AgentProfile>(), "missing").Id);
            Assert.Equal(AgentProfileCatalog.AssistantId,
                AgentProfileCatalog.Find(null, "missing").Id);
        }

        /// <summary>
        ///     Verifies WriteConfig path selection covers hidden-only, both existing and no-file roots.
        /// </summary>
        [Fact]
        public void OpenCodeConfigBuilder_WriteConfig_SelectsExpectedConfigPath()
        {
            AgentSettings settings = new AgentSettings
            {
                Provider = "ollama",
                BaseUrl = new Uri("http://127.0.0.1:11434/v1"),
                Model = "qwen3:8b"
            };
            string[] roots = new string[3];
            try
            {
                for (int i = 0; i < roots.Length; i++)
                {
                    roots[i] = Path.Combine(Path.GetTempPath(), "alis-opencode-paths-" + Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(roots[i]);
                }

                string hiddenOnly = Path.Combine(roots[0], ".opencode", "opencode.json");
                Directory.CreateDirectory(Path.GetDirectoryName(hiddenOnly));
                File.WriteAllText(hiddenOnly, "{\"hidden\":true}");
                Assert.True(OpenCodeConfigBuilder.WriteConfig(roots[0], settings, new[] { "dotnet" }, false,
                    out string hiddenOnlyPath, out string error), error);
                Assert.Equal(hiddenOnly, hiddenOnlyPath);

                string bothHidden = Path.Combine(roots[1], ".opencode", "opencode.json");
                Directory.CreateDirectory(Path.GetDirectoryName(bothHidden));
                File.WriteAllText(bothHidden, "{\"hidden\":true}");
                string bothDirect = Path.Combine(roots[1], "opencode.json");
                File.WriteAllText(bothDirect, "{\"direct\":true}");
                Assert.True(OpenCodeConfigBuilder.WriteConfig(roots[1], settings, new[] { "dotnet" }, false,
                    out string bothPath, out error), error);
                Assert.Equal(bothHidden, bothPath);
                Assert.Contains("direct", File.ReadAllText(bothDirect));

                string expectedAbsentPath = Path.Combine(roots[2], ".opencode", "opencode.json");
                Assert.True(OpenCodeConfigBuilder.WriteConfig(roots[2], settings, new[] { "dotnet" }, false,
                    out string absentPath, out error), error);
                Assert.Equal(expectedAbsentPath, absentPath);
                Assert.True(File.Exists(absentPath));
            }
            finally
            {
                for (int i = 0; i < roots.Length; i++)
                {
                    if (roots[i] != null && Directory.Exists(roots[i]))
                    {
                        Directory.Delete(roots[i], true);
                    }
                }
            }
        }

        /// <summary>
        ///     Verifies JSON parsing handles empty objects, empty arrays and incomplete containers.
        /// </summary>
        [Fact]
        public void AgentJson_ParseEmptyContainers_ExecutesBoundaryBranches()
        {
            Assert.True(AgentJson.TryParse("{}", out object emptyObject, out string error), error);
            Assert.Empty(AgentJson.AsObject(emptyObject));

            Assert.True(AgentJson.TryParse("[]", out object emptyArray, out error), error);
            Assert.Empty(AgentJson.AsArray(emptyArray));

            Assert.False(AgentJson.TryParse("{", out _, out _));
            Assert.False(AgentJson.TryParse("[", out _, out _));
        }

        /// <summary>
        ///     Verifies tool policy default, null definition filtering and runner constructor defaults.
        /// </summary>
        [Fact]
        public void AgentTools_AllowAllDefaultFilterNullDefinitionAndNullSettings_Work()
        {
            AgentToolPolicy policy = new AgentToolPolicy(false);
            Assert.False(policy.AllowAllByDefault);
            policy.AllowAllByDefault = true;
            Assert.True(policy.AllowAllByDefault);

            McpToolRegistry registry = new McpToolRegistry();
            registry.Register("echo", "Echo", "{}", _ => McpToolResult.Success("ok"));
            FieldInfo definitionsField = typeof(McpToolRegistry).GetField("_definitions",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(definitionsField);
            List<McpToolDefinition> definitions = (List<McpToolDefinition>) definitionsField.GetValue(registry);
            definitions.Insert(0, null);

            List<McpToolDefinition> filtered = policy.Filter(registry);
            Assert.Single(filtered);
            Assert.Equal("echo", filtered[0].Name);

            using OpenAiCompatibleAgentRunner runner = new OpenAiCompatibleAgentRunner((AgentSettings) null);
            Assert.NotNull(runner.Settings);
            Assert.Equal("ollama", runner.Settings.Provider);
        }

        /// <summary>
        ///     Verifies runner tool rounds cover non-empty assistant content, invalid argument JSON,
        ///     array arguments and an empty tool call list.
        /// </summary>
        [Fact]
        public void AgentRunner_ToolRounds_CoverContentAndArgumentParsingBranches()
        {
            McpToolRegistry registry = new McpToolRegistry();
            List<string> receivedArguments = new List<string>();
            registry.Register("echo", "Echo", "{}", arguments =>
            {
                receivedArguments.Add(AgentJson.Serialize(arguments, false));
                return McpToolResult.Success("echo-result");
            });
            RecordingChatClient client = new RecordingChatClient();
            client.Responses.Enqueue(AgentChatResponse.Ok("thinking", new List<AgentToolCallRequest>
            {
                new AgentToolCallRequest { Id = string.Empty, Name = "echo", ArgumentsJson = "not json" },
                new AgentToolCallRequest { Id = "second", Name = "echo", ArgumentsJson = "[]" }
            }));
            client.Responses.Enqueue(AgentChatResponse.Ok("done", new List<AgentToolCallRequest>()));
            using OpenAiCompatibleAgentRunner runner = new OpenAiCompatibleAgentRunner(client, new AgentSettings());

            AgentRunResult result = runner.Run("system", null, registry, null, CancellationToken.None);

            Assert.True(result.Success, result.Error);
            Assert.Equal("done", result.Content);
            Assert.Equal(2, result.ToolCalls);
            Assert.Equal(2, receivedArguments.Count);
            Assert.All(receivedArguments, item => Assert.Equal("{}", item));
            Assert.Equal("thinking", client.Requests[1].Messages[1].Content);
            Assert.Equal("not json", client.Requests[1].Messages[1].ToolCalls[0].ArgumentsJson);
        }

        /// <summary>
        ///     Verifies chat client construction works with null settings and no explicit handler.
        /// </summary>
        [Fact]
        public void OpenAiCompatibleChatClient_NullSettingsAndHandler_CreatesDefaultClient()
        {
            OpenAiCompatibleChatClient client = new OpenAiCompatibleChatClient(null);

            Assert.NotNull(client.Settings);
            Assert.Equal("ollama", client.Settings.Provider);
            Assert.EndsWith("/chat/completions", client.EndpointUrl.OriginalString);
            Assert.EndsWith("/models", client.ModelsEndpointUrl.OriginalString);

            client.Dispose();
            client.Dispose();
        }
    }
}
