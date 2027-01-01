using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>
    ///     Covers model defaults, registry fallbacks, resource/prompt error paths, stdio
    ///     console defaults and non-network HTTP server validation branches of MCP types.
    /// </summary>
    public class McpServerAdditionalCoverageTests
    {
        private static Dictionary<string, object> Rpc(McpServer server, int id, string method,
            Dictionary<string, object> parameters = null)
        {
            Dictionary<string, object> message = new Dictionary<string, object>
            {
                ["jsonrpc"] = "2.0",
                ["id"] = id,
                ["method"] = method
            };
            if (parameters != null)
            {
                message["params"] = parameters;
            }

            Assert.True(server.HandleMessage(AgentJson.Serialize(message), out string response));
            return AgentJson.AsObject(AgentJson.ParseOrNull(response));
        }

        /// <summary>
        ///     Verifies model null inputs, registry schema fallbacks and null handler results.
        /// </summary>
        [Fact]
        public void ModelsAndRegistry_EdgeInputs_UseDefaultsAndErrorResults()
        {
            McpToolDefinition definition = new McpToolDefinition(null, null, null, null);
            Assert.Equal(string.Empty, definition.Name);
            Assert.Equal(string.Empty, definition.Description);
            Assert.NotNull(definition.InputSchema);
            Assert.Null(definition.Handler);

            McpToolResult success = McpToolResult.Success(null);
            Assert.False(success.IsError);
            Assert.Equal(string.Empty, success.Text);
            Assert.Null(success.StructuredContent);
            McpToolResult error = McpToolResult.Error(null);
            Assert.True(error.IsError);
            Assert.Equal("Tool failed.", error.Text);
            McpToolResult json = McpToolResult.Json(new Dictionary<string, object> { ["a"] = 1 });
            Assert.False(json.IsError);
            Assert.Equal("{\"a\":1}", json.Text);

            McpResourceContent text = McpResourceContent.FromText(null, null);
            Assert.Equal(string.Empty, text.Text);
            Assert.Equal(string.Empty, text.MimeType);
            Assert.False(text.IsBinary);
            McpResourceContent binary = McpResourceContent.FromBase64(null, null);
            Assert.Equal(string.Empty, binary.Blob);
            Assert.Equal(string.Empty, binary.MimeType);
            Assert.True(binary.IsBinary);

            McpResourceDefinition resource = new McpResourceDefinition(null, null, null, null, () => null);
            Assert.Null(resource.Uri);
            Assert.Equal(string.Empty, resource.Name);
            Assert.Equal(string.Empty, resource.Description);
            Assert.Equal(string.Empty, resource.MimeType);

            McpPromptArgument argument = new McpPromptArgument(null, null);
            Assert.Equal(string.Empty, argument.Name);
            Assert.Equal(string.Empty, argument.Description);
            Assert.False(argument.Required);
            McpPromptMessage defaultMessage = new McpPromptMessage("   ", null);
            Assert.Equal("user", defaultMessage.Role);
            Assert.Equal(string.Empty, defaultMessage.Content);
            McpPromptMessage trimmedMessage = new McpPromptMessage(" assistant ", "hi");
            Assert.Equal("assistant", trimmedMessage.Role);
            McpPromptDefinition prompt = new McpPromptDefinition(null, null, null, _ => null);
            Assert.Empty(prompt.Arguments);

            McpToolRegistry registry = new McpToolRegistry();
            registry.Register("null-result", null, "[]", _ => null);
            Assert.Equal("object", AgentJson.GetString(registry.Definitions[0].InputSchema, "type"));
            McpToolResult nullResult = registry.Call("null-result", null);
            Assert.True(nullResult.IsError);
            Assert.Equal("Tool returned no result.", nullResult.Text);
            Assert.True(registry.Call(null, null).IsError);
            Assert.True(registry.Call("   ", null).IsError);
            Assert.Throws<ArgumentException>(() => registry.Register(null, "d", "{}", _ => McpToolResult.Success("x")));
        }

        /// <summary>
        ///     Verifies server initialization, notification handling, resource/prompt fallback
        ///     content and prompt argument/message edge cases.
        /// </summary>
        [Fact]
        public void ServerEdgeBranches_HandleFallbackResourcesPromptsAndNotifications()
        {
            Assert.Throws<ArgumentNullException>(() => new McpServer(null));
            McpServer server = new McpServer(new McpToolRegistry());
            Assert.Equal(string.Empty, server.Instructions);

            Dictionary<string, object> init = Rpc(server, 1, "initialize");
            Dictionary<string, object> initResult = AgentJson.GetObject(init, "result");
            Assert.Equal("2025-11-25", AgentJson.GetString(initResult, "protocolVersion"));
            Assert.False(initResult.ContainsKey("instructions"));

            Assert.False(server.HandleMessage(
                "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"notifications/progress\"}", out string notification));
            Assert.Null(notification);

            server.RegisterResource(new McpResourceDefinition("alis://null-content", "null", "", "",
                () => null));
            server.RegisterResource(new McpResourceDefinition("alis://null-text", "text", "", "",
                () => new McpResourceContent { Text = null, MimeType = "" }));
            server.RegisterResource(new McpResourceDefinition("alis://null-blob", "blob", "", "",
                () => new McpResourceContent { IsBinary = true, Blob = null, MimeType = "" }));
            server.RegisterResource(new McpResourceDefinition("alis://fallback-mime", "mime", "", "text/custom",
                () => new McpResourceContent { Text = "value", MimeType = "" }));

            Dictionary<string, object> list = Rpc(server, 2, "resources/list");
            List<object> resources = AgentJson.GetArray(AgentJson.GetObject(list, "result"), "resources");
            Assert.Equal(4, resources.Count);
            Assert.False(AgentJson.AsObject(resources[0]).ContainsKey("mimeType"));

            Dictionary<string, object> blankUri = Rpc(server, 3, "resources/read",
                new Dictionary<string, object> { ["uri"] = "  " });
            Assert.Equal(-32602, AgentJson.GetInt(AgentJson.GetObject(blankUri, "error"), "code", 0));

            Dictionary<string, object> nullContent = Rpc(server, 4, "resources/read",
                new Dictionary<string, object> { ["uri"] = "alis://null-content" });
            Dictionary<string, object> nullItem = AgentJson.AsObject(AgentJson.GetArray(
                AgentJson.GetObject(nullContent, "result"), "contents")[0]);
            Assert.Equal(string.Empty, AgentJson.GetString(nullItem, "text"));
            Assert.False(nullItem.ContainsKey("mimeType"));

            Dictionary<string, object> nullBlob = Rpc(server, 5, "resources/read",
                new Dictionary<string, object> { ["uri"] = "alis://null-blob" });
            Dictionary<string, object> blobItem = AgentJson.AsObject(AgentJson.GetArray(
                AgentJson.GetObject(nullBlob, "result"), "contents")[0]);
            Assert.Equal(string.Empty, AgentJson.GetString(blobItem, "blob"));

            Dictionary<string, object> mime = Rpc(server, 6, "resources/read",
                new Dictionary<string, object> { ["uri"] = "alis://fallback-mime" });
            Dictionary<string, object> mimeItem = AgentJson.AsObject(AgentJson.GetArray(
                AgentJson.GetObject(mime, "result"), "contents")[0]);
            Assert.Equal("text/custom", AgentJson.GetString(mimeItem, "mimeType"));

            server.RegisterPrompt(new McpPromptDefinition("null-result", "Fallback description", null,
                _ => null));
            server.RegisterPrompt(new McpPromptDefinition("empty-args", "Empty arguments", null, arguments =>
                new McpPromptResult
                {
                    Description = "",
                    Messages = new List<McpPromptMessage>
                    {
                        null,
                        new McpPromptMessage("user", null)
                    }
                }));

            Dictionary<string, object> nullPrompt = Rpc(server, 7, "prompts/get",
                new Dictionary<string, object> { ["name"] = "null-result" });
            Dictionary<string, object> nullPromptResult = AgentJson.GetObject(nullPrompt, "result");
            Assert.Equal("Fallback description", AgentJson.GetString(nullPromptResult, "description"));
            Assert.Empty(AgentJson.GetArray(nullPromptResult, "messages"));

            Dictionary<string, object> emptyArgs = Rpc(server, 8, "prompts/get",
                new Dictionary<string, object> { ["name"] = "empty-args" });
            Dictionary<string, object> emptyResult = AgentJson.GetObject(emptyArgs, "result");
            Assert.Equal("Empty arguments", AgentJson.GetString(emptyResult, "description"));
            List<object> messages = AgentJson.GetArray(emptyResult, "messages");
            Assert.Single(messages);
            Dictionary<string, object> message = AgentJson.AsObject(messages[0]);
            Assert.Equal("user", AgentJson.GetString(message, "role"));
            Assert.Equal(string.Empty,
                AgentJson.GetString(AgentJson.GetObject(message, "content"), "text"));

            Dictionary<string, object> blankName = Rpc(server, 9, "prompts/get",
                new Dictionary<string, object> { ["name"] = " " });
            Assert.Equal(-32602, AgentJson.GetInt(AgentJson.GetObject(blankName, "error"), "code", 0));
        }

        /// <summary>
        ///     Verifies stdio server uses console defaults when input and output are omitted.
        /// </summary>
        [Fact]
        public void StdioServer_NullStreams_UseConsoleDefaults()
        {
            McpServer server = new McpServer(new McpToolRegistry());
            TextReader originalIn = Console.In;
            TextWriter originalOut = Console.Out;
            StringWriter captured = new StringWriter();
            try
            {
                Console.SetIn(new StringReader("{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"ping\"}\n"));
                Console.SetOut(captured);

                McpStdioServer.Run(server, null, null);

                string output = captured.ToString();
                Assert.Contains("\"id\":1", output);
                Assert.Contains("\"result\":{}", output);
            }
            finally
            {
                Console.SetIn(originalIn);
                Console.SetOut(originalOut);
            }
        }

#if !NETSTANDARD2_0
        /// <summary>
        ///     Verifies HTTP server constructor defaults, invalid ports and stop-before-start safety.
        /// </summary>
        [Fact]
        public void HttpServer_NonNetworkValidationAndDefaults_AreSafe()
        {
            McpServer server = new McpServer(new McpToolRegistry());
            McpHttpServer http = new McpHttpServer(server, "   ", 12345, null);
            Assert.Equal("127.0.0.1", http.Host);
            Assert.Equal(12345, http.Port);
            Assert.Equal("http://127.0.0.1:12345/mcp", http.Url.OriginalString);
            Assert.False(http.IsRunning);
            Assert.Equal(0, http.RequestsHandled);
            Assert.Equal(string.Empty, http.LastError);

            http.Stop();
            http.Dispose();
            http.Dispose();

            McpHttpServer tooSmall = new McpHttpServer(server, "127.0.0.1", 0);
            Assert.False(tooSmall.Start(out string smallError));
            Assert.Contains("between 1 and 65535", smallError);
            Assert.False(tooSmall.IsRunning);

            McpHttpServer tooLarge = new McpHttpServer(server, "127.0.0.1", 65536);
            Assert.False(tooLarge.Start(out string largeError));
            Assert.Contains("between 1 and 65535", largeError);
            Assert.False(tooLarge.IsRunning);
        }
#endif
    }
}
