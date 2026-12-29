using System;
using System.Collections.Generic;
using System.Threading;
using Alis.Extension.Ai.Agent;

namespace Alis.Extension.Ai.Agent.Sample
{
    /// <summary>
    ///     Demonstrates the AI extension building blocks: project settings and profiles,
    ///     an MCP server with tools/resources/prompts, an in-process MCP client and an
    ///     OpenAI-compatible agent runner with tool calls and policies.
    /// </summary>
    public static class Program
    {
        private sealed class DemoChatClient : IAgentChatClient
        {
            private int _calls;

            public Uri EndpointUrl => new Uri("http://127.0.0.1:11434/v1/chat/completions");

            public Uri ModelsEndpointUrl => new Uri("http://127.0.0.1:11434/v1/models");

            public bool TryListModels(out List<AgentModelInfo> models, out string error)
            {
                error = string.Empty;
                models = new List<AgentModelInfo>
                {
                    new AgentModelInfo
                    {
                        Id = "demo-model",
                        ProviderId = "ollama",
                        SupportsTools = true,
                        ContextLength = 8192
                    }
                };
                return true;
            }

            public AgentChatResponse Chat(AgentChatCompletionRequest request, CancellationToken cancellationToken)
            {
                _calls++;
                if (_calls == 1)
                {
                    return AgentChatResponse.Ok(null, new[]
                    {
                        new AgentToolCallRequest
                        {
                            Id = "call_demo",
                            Name = "echo",
                            ArgumentsJson = "{\"text\":\"hello from MCP\"}"
                        }
                    }, "tool_calls", "demo-model");
                }

                return AgentChatResponse.Ok("Demo task finished after calling the MCP echo tool.",
                    Array.Empty<AgentToolCallRequest>(), "stop", "demo-model");
            }

            public void Dispose()
            {
            }
        }

        /// <summary>Runs the AI extension sample.</summary>
        public static void Main(string[] args)
        {
            Console.WriteLine("=== Alis AI Extension Sample ===");
            DemoSettingsAndProfiles();
            DemoMcpServerAndClient();
            DemoAgentSessionAndRunner();
            Console.WriteLine("=== Sample Completed ===");
        }

        private static void DemoSettingsAndProfiles()
        {
            Console.WriteLine("\n--- Settings, profiles and OpenCode ---");
            AgentSettings settings = new AgentSettings
            {
                Provider = "ollama",
                Model = "qwen3:8b",
                Mode = AgentModes.Build,
                SelectedAgent = AgentProfileCatalog.GameplayProgrammerId
            };
            settings.Normalize();
            string json = AgentSettingsCodec.Serialize(settings);
            AgentSettingsCodec.TryDeserialize(json, out AgentSettings loaded, out _);
            Console.WriteLine("Model reference: " + loaded.GetModelReference());
            foreach (AgentProfile profile in AgentProfileCatalog.CreateDefaults())
            {
                Console.WriteLine("- " + profile.Id + " (" + AgentModes.GetLabel(profile.Mode) + "): " + profile.Name);
            }

            string openCode = OpenCodeConfigBuilder.BuildJson(loaded, "/tmp/alis-sample",
                new[] {"Alis.App.Engine"}, false);
            Console.WriteLine("OpenCode config length: " + openCode.Length + " chars");
        }

        private static void DemoMcpServerAndClient()
        {
            Console.WriteLine("\n--- MCP server and client ---");
            McpToolRegistry registry = new McpToolRegistry();
            registry.Register("echo", "Echoes text back.",
                """{"type":"object","properties":{"text":{"type":"string"}},"required":["text"]}""",
                arguments => McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["echo"] = AgentJson.GetString(arguments, "text", string.Empty)
                }));

            McpServer server = new McpServer(registry, "Alis AI extension sample server.");
            server.RegisterResource(new McpResourceDefinition("alis://sample/readme", "readme",
                "Sample text resource", "text/plain",
                () => McpResourceContent.FromText("This resource is served over MCP.")));
            server.RegisterPrompt(new McpPromptDefinition("game-brief", "Builds a short game brief.",
                new List<McpPromptArgument> {new McpPromptArgument("genre", "Game genre", true)},
                arguments => new McpPromptResult
                {
                    Description = "Game brief prompt",
                    Messages = new List<McpPromptMessage>
                    {
                        new McpPromptMessage("user",
                            "Design a small " + (arguments.ContainsKey("genre") ? arguments["genre"] : "arcade") +
                            " game for Alis Engine.")
                    }
                }));

            using McpClient client = new McpClient(server, "sample-client", "1.0.0");
            if (!client.Initialize(out string error))
            {
                Console.WriteLine("Initialize failed: " + error);
                return;
            }

            Console.WriteLine("Connected to " + client.ServerName + " " + client.ServerVersion +
                              " (protocol " + client.ProtocolVersion + ")");
            client.ListTools(out List<McpToolDefinition> tools, out _);
            Console.WriteLine("Tools: " + tools.Count);
            McpToolResult call = client.CallTool("echo",
                new Dictionary<string, object> {["text"] = "hello from MCP"});
            Console.WriteLine("Tool result: " + call.Text);
            client.ReadResource("alis://sample/readme", out List<McpResourceContent> contents, out _);
            Console.WriteLine("Resource: " + (contents.Count > 0 ? contents[0].Text : "(empty)"));
            client.GetPrompt("game-brief", new Dictionary<string, string> {["genre"] = "platformer"},
                out McpPromptResult prompt, out _);
            Console.WriteLine("Prompt: " + (prompt.Messages.Count > 0 ? prompt.Messages[0].Content : "(empty)"));

            McpToolRegistry imported = new McpToolRegistry();
            client.ImportTools(imported, "remote_");
            Console.WriteLine("Imported proxy tools: " + imported.Count);
        }

        private static void DemoAgentSessionAndRunner()
        {
            Console.WriteLine("\n--- Agent session and chat runner ---");
            AgentSession session = new AgentSession();
            session.Configure(null, AgentProfileCatalog.AssistantId, AgentModes.Build);
            session.BeginTask("Say hello through the MCP echo tool.", null);
            string systemPrompt = session.BuildSystemPrompt("/tmp/alis-sample");
            Console.WriteLine("Transcript messages before run: " + session.GetMessages().Count);

            McpToolRegistry registry = new McpToolRegistry();
            registry.Register("echo", "Echoes text back.",
                """{"type":"object","properties":{"text":{"type":"string"}},"required":["text"]}""",
                arguments => McpToolResult.Success(AgentJson.GetString(arguments, "text", string.Empty)));

            using DemoChatClient chatClient = new DemoChatClient();
            using OpenAiCompatibleAgentRunner runner = new OpenAiCompatibleAgentRunner(chatClient, new AgentSettings());
            runner.ToolPolicy = AgentToolPolicy.ForMode(session.Mode);
            runner.TryListModels(out List<AgentModelInfo> models, out _);
            Console.WriteLine("Available demo models: " +
                              (models.Count > 0 ? models[0].Id : "(none)"));

            AgentRunResult result = runner.Run(systemPrompt, session.GetMessages(), registry,
                invocation => Console.WriteLine("  tool " + invocation.ToolName + ": " + invocation.ResultText),
                CancellationToken.None);
            if (result.Success)
            {
                session.AppendAssistantMessage(result.Content);
                session.RecordToolCall("echo", "hello from MCP", false);
                session.CompleteTask("Completed with " + result.ToolCalls + " tool call(s).");
            }
            else
            {
                session.FailTask(result.Error);
            }

            foreach (AgentChatMessage message in session.GetMessages())
            {
                Console.WriteLine(message.Kind + " [" + message.AgentId + "]: " + message.Content);
            }

            Console.WriteLine("Exported transcript JSON length: " + session.ExportTranscript().Length);
        }
    }
}
