using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>Tests for MCP server, transports, client and tool/resource/prompt registries.</summary>
    public class McpTests
    {
        /// <summary>
        /// The scripted transport class
        /// </summary>
        /// <seealso cref="IMcpClientTransport"/>
        private sealed class ScriptedTransport : IMcpClientTransport
        {
            /// <summary>
            /// Gets or sets the value of the responses
            /// </summary>
            public Queue<string> Responses { get; set; } = new Queue<string>();

            /// <summary>
            /// Gets or sets the value of the error
            /// </summary>
            public string Error { get; set; } = "offline";

            /// <summary>
            /// Gets or sets the value of the succeed
            /// </summary>
            public bool Succeed { get; set; } = true;

            /// <summary>
            /// Gets or sets the value of the fail on send
            /// </summary>
            public int FailOnSend { get; set; }

            /// <summary>
            /// Gets or sets the value of the sent
            /// </summary>
            public int Sent { get; private set; }

            /// <summary>
            /// Gets or sets the value of the disposed
            /// </summary>
            public bool Disposed { get; private set; }

            /// <summary>
            /// Sends the message json
            /// </summary>
            /// <param name="messageJson">The message json</param>
            /// <param name="expectsResponse">The expects response</param>
            /// <param name="responseJson">The response json</param>
            /// <param name="error">The error</param>
            /// <returns>The bool</returns>
            public bool Send(string messageJson, bool expectsResponse, out string responseJson, out string error)
            {
                Sent++;
                if (!Succeed || (FailOnSend > 0 && Sent == FailOnSend))
                {
                    responseJson = null;
                    error = Error;
                    return false;
                }

                responseJson = Responses.Count > 0 ? Responses.Dequeue() : null;
                error = string.Empty;
                return true;
            }

            /// <summary>
            /// Disposes this instance
            /// </summary>
            public void Dispose()
            {
                Disposed = true;
            }
        }

        /// <summary>
        /// Gets the free port
        /// </summary>
        /// <returns>The port</returns>
        private static int GetFreePort()
        {
            TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint) listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        /// <summary>
        /// Parses the json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The obj</returns>
        private static Dictionary<string, object> Parse(string json)
        {
            Assert.True(AgentJson.TryParse(json, out object parsed, out string error), error);
            Dictionary<string, object> obj = AgentJson.AsObject(parsed);
            Assert.NotNull(obj);
            return obj;
        }

        /// <summary>
        /// Rpcs the call using the specified server
        /// </summary>
        /// <param name="server">The server</param>
        /// <param name="id">The id</param>
        /// <param name="method">The method</param>
        /// <param name="parameters">The parameters</param>
        /// <returns>The response</returns>
        private static string RpcCall(McpServer server, int id, string method, Dictionary<string, object> parameters)
        {
            Dictionary<string, object> request = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["jsonrpc"] = "2.0",
                ["id"] = id,
                ["method"] = method
            };
            if (parameters != null)
            {
                request["params"] = parameters;
            }

            Assert.True(server.HandleMessage(AgentJson.Serialize(request, false), out string response));
            return response;
        }

        /// <summary>
        /// Creates the registry
        /// </summary>
        /// <exception cref="InvalidOperationException">boom</exception>
        /// <returns>The registry</returns>
        private static McpToolRegistry CreateRegistry()
        {
            McpToolRegistry registry = new McpToolRegistry();
            registry.Register("echo", "Echoes text.",
                """{"type":"object","properties":{"text":{"type":"string"}},"required":["text"]}""",
                arguments => McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["echo"] = AgentJson.GetString(arguments, "text", string.Empty)
                }));
            registry.Register("fail", "Returns an error.", """{"type":"object","properties":{}}""",
                _ => McpToolResult.Error("tool failed"));
            registry.Register("throw", "Throws.", """{"type":"object","properties":{}}""",
                _ => throw new InvalidOperationException("boom"));
            return registry;
        }

        /// <summary>
        /// Creates the server
        /// </summary>
        /// <returns>The server</returns>
        private static McpServer CreateServer()
        {
            McpServer server = new McpServer(CreateRegistry(), "Alis test instructions");
            server.Name = "alis-test";
            server.Version = "1.0.0";
            return server;
        }

        /// <summary>
        /// Tests that registry validates and replaces definitions
        /// </summary>
        [Fact]
        public void Registry_ValidatesAndReplacesDefinitions()
        {
            McpToolRegistry registry = new McpToolRegistry();
            Assert.Equal(0, registry.Count);
            Assert.Throws<ArgumentException>(() => registry.Register(" ", "d", "{}", _ => McpToolResult.Success("x")));
            Assert.Throws<ArgumentNullException>(() => registry.Register("x", "d", "{}", null));
            registry.Register("tool", "first", "not json", _ => McpToolResult.Success("one"));
            Assert.Equal(1, registry.Count);
            Assert.Equal("object", AgentJson.GetString(registry.Definitions[0].InputSchema, "type"));
            Assert.NotNull(AgentJson.GetObject(registry.Definitions[0].InputSchema, "properties"));
            registry.Register("tool", "second", """{"type":"object","properties":{"x":{"type":"string"}}}""",
                _ => McpToolResult.Success("two", new Dictionary<string, object> {["value"] = 2}));
            Assert.Equal(1, registry.Count);
            Assert.Equal("second", registry.Definitions[0].Description);
            McpToolResult result = registry.Call("tool", null);
            Assert.False(result.IsError);
            Assert.Equal("two", result.Text);
            Assert.NotNull(result.StructuredContent);
            Assert.True(registry.Call("missing", null).IsError);
            Assert.True(registry.Call("", null).IsError);
        }

        /// <summary>
        /// Tests that server initialize negotiates version and capabilities
        /// </summary>
        [Fact]
        public void Server_InitializeNegotiatesVersionAndCapabilities()
        {
            McpServer server = CreateServer();
            Assert.Equal(0, server.ResourceCount);
            Assert.Equal(0, server.PromptCount);
            string response = RpcCall(server, 1, "initialize", new Dictionary<string, object>
            {
                ["protocolVersion"] = "2025-11-25",
                ["capabilities"] = new Dictionary<string, object>(),
                ["clientInfo"] = new Dictionary<string, object> {["name"] = "test", ["version"] = "1"}
            });
            Dictionary<string, object> result = AgentJson.GetObject(Parse(response), "result");
            Assert.Equal("2025-11-25", AgentJson.GetString(result, "protocolVersion"));
            Assert.Equal("alis-test", AgentJson.GetString(AgentJson.GetObject(result, "serverInfo"), "name"));
            Assert.Equal("1.0.0", AgentJson.GetString(AgentJson.GetObject(result, "serverInfo"), "version"));
            Assert.Equal("Alis test instructions", AgentJson.GetString(result, "instructions"));
            Dictionary<string, object> capabilities = AgentJson.GetObject(result, "capabilities");
            Assert.NotNull(AgentJson.GetObject(capabilities, "tools"));
            Assert.Null(AgentJson.GetObject(capabilities, "resources"));
            Assert.Null(AgentJson.GetObject(capabilities, "prompts"));

            string fallback = RpcCall(server, 2, "initialize", new Dictionary<string, object>
            {
                ["protocolVersion"] = "1999-01-01"
            });
            Assert.Equal("2025-11-25",
                AgentJson.GetString(AgentJson.GetObject(Parse(fallback), "result"), "protocolVersion"));
            string old = RpcCall(server, 3, "initialize", new Dictionary<string, object>
            {
                ["protocolVersion"] = "2024-11-05"
            });
            Assert.Equal("2024-11-05",
                AgentJson.GetString(AgentJson.GetObject(Parse(old), "result"), "protocolVersion"));

            server.RegisterResource(new McpResourceDefinition("alis://test", "Test", "", "text/plain",
                () => McpResourceContent.FromText("x")));
            server.RegisterPrompt(new McpPromptDefinition("prompt", "Prompt", new List<McpPromptArgument>(),
                _ => new McpPromptResult()));
            string withCapabilities = RpcCall(server, 4, "initialize", new Dictionary<string, object>
            {
                ["protocolVersion"] = "2025-11-25"
            });
            Dictionary<string, object> caps = AgentJson.GetObject(
                AgentJson.GetObject(Parse(withCapabilities), "result"), "capabilities");
            Assert.NotNull(AgentJson.GetObject(caps, "resources"));
            Assert.NotNull(AgentJson.GetObject(caps, "prompts"));
        }

        /// <summary>
        /// Tests that server handles protocol errors notifications and tools
        /// </summary>
        [Fact]
        public void Server_HandlesProtocolErrorsNotificationsAndTools()
        {
            McpServer server = CreateServer();
            string list = RpcCall(server, 1, "tools/list", null);
            List<object> tools = AgentJson.GetArray(AgentJson.GetObject(Parse(list), "result"), "tools");
            Assert.Equal(3, tools.Count);
            Dictionary<string, object> first = AgentJson.AsObject(tools[0]);
            Assert.Equal("echo", AgentJson.GetString(first, "name"));
            Assert.NotNull(AgentJson.GetObject(first, "inputSchema"));

            string call = RpcCall(server, 2, "tools/call", new Dictionary<string, object>
            {
                ["name"] = "echo",
                ["arguments"] = new Dictionary<string, object> {["text"] = "hello"}
            });
            Dictionary<string, object> callResult = AgentJson.GetObject(Parse(call), "result");
            Assert.False(AgentJson.GetBool(callResult, "isError", true));
            List<object> content = AgentJson.GetArray(callResult, "content");
            Assert.Contains("hello", AgentJson.GetString(AgentJson.AsObject(content[0]), "text"));
            Assert.NotNull(callResult["structuredContent"]);

            string failed = RpcCall(server, 3, "tools/call", new Dictionary<string, object> {["name"] = "fail"});
            Dictionary<string, object> failedResult = AgentJson.GetObject(Parse(failed), "result");
            Assert.True(AgentJson.GetBool(failedResult, "isError", false));
            Assert.Equal("tool failed",
                AgentJson.GetString(AgentJson.AsObject(AgentJson.GetArray(failedResult, "content")[0]), "text"));
            string thrown = RpcCall(server, 4, "tools/call", new Dictionary<string, object> {["name"] = "throw"});
            Dictionary<string, object> thrownResult = AgentJson.GetObject(Parse(thrown), "result");
            Assert.True(AgentJson.GetBool(thrownResult, "isError", false));
            Assert.Equal("boom",
                AgentJson.GetString(AgentJson.AsObject(AgentJson.GetArray(thrownResult, "content")[0]), "text"));
            string unknown = RpcCall(server, 5, "tools/call", new Dictionary<string, object> {["name"] = "missing"});
            Assert.True(AgentJson.GetBool(AgentJson.GetObject(Parse(unknown), "result"), "isError", false));

            string ping = RpcCall(server, 6, "ping", null);
            Assert.NotNull(AgentJson.GetObject(Parse(ping), "result"));
            string templates = RpcCall(server, 7, "resources/templates/list", null);
            Assert.NotNull(AgentJson.GetArray(AgentJson.GetObject(Parse(templates), "result"), "resourceTemplates"));
            string logging = RpcCall(server, 8, "logging/setLevel", new Dictionary<string, object> {["level"] = "debug"});
            Assert.NotNull(AgentJson.GetObject(Parse(logging), "result"));
            string notFound = RpcCall(server, 9, "server/discover", null);
            Assert.Equal(-32601, AgentJson.GetInt(AgentJson.GetObject(Parse(notFound), "error"), "code", 0));

            Assert.False(server.HandleMessage("{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}",
                out string noResponse));
            Assert.Null(noResponse);
            Assert.False(server.HandleMessage("{\"jsonrpc\":\"2.0\",\"something\":\"else\"}", out noResponse));
            Assert.True(server.HandleMessage("not json", out string parseError));
            Assert.Equal(-32700, AgentJson.GetInt(AgentJson.GetObject(Parse(parseError), "error"), "code", 0));
            Assert.True(server.HandleMessage("[]", out string invalid));
            Assert.Equal(-32600, AgentJson.GetInt(AgentJson.GetObject(Parse(invalid), "error"), "code", 0));
            Assert.True(server.HandleMessage("{\"jsonrpc\":\"2.0\",\"id\":1}", out string missingMethod));
            Assert.Equal(-32600, AgentJson.GetInt(AgentJson.GetObject(Parse(missingMethod), "error"), "code", 0));
        }

        /// <summary>
        /// Tests that server exposes resources and prompts
        /// </summary>
        /// <exception cref="InvalidOperationException">prompt boom</exception>
        /// <exception cref="InvalidOperationException">read boom</exception>
        [Fact]
        public void Server_ExposesResourcesAndPrompts()
        {
            McpServer server = CreateServer();
            Assert.Throws<ArgumentNullException>(() => server.RegisterResource(null));
            Assert.Throws<ArgumentException>(() =>
                server.RegisterResource(new McpResourceDefinition("", "x", "", "text/plain", () => null)));
            Assert.Throws<ArgumentNullException>(() => server.RegisterPrompt(null));
            Assert.Throws<ArgumentException>(() =>
                server.RegisterPrompt(new McpPromptDefinition("", "x", null, _ => null)));
            Assert.Throws<ArgumentNullException>(() =>
                new McpResourceDefinition("alis://x", "x", "", "text/plain", null));
            Assert.Throws<ArgumentNullException>(() =>
                new McpPromptDefinition("x", "x", null, null));

            server.RegisterResource(new McpResourceDefinition("alis://project/readme", "readme", "Project readme",
                "text/plain", () => McpResourceContent.FromText("Hello resource")));
            server.RegisterResource(new McpResourceDefinition("alis://project/bytes", "bytes", "Binary data",
                "application/octet-stream", () => McpResourceContent.FromBase64("AQID")));
            server.RegisterResource(new McpResourceDefinition("alis://project/throw", "throw", "", "text/plain",
                () => throw new InvalidOperationException("read boom")));
            Assert.Equal(3, server.ResourceCount);
            server.RegisterResource(new McpResourceDefinition("alis://project/readme", "readme2", "Replaced",
                "text/plain", () => McpResourceContent.FromText("Replaced")));
            Assert.Equal(3, server.ResourceCount);

            string list = RpcCall(server, 1, "resources/list", null);
            List<object> resources = AgentJson.GetArray(AgentJson.GetObject(Parse(list), "result"), "resources");
            Assert.Equal(3, resources.Count);
            Assert.Contains(resources, item => AgentJson.GetString(AgentJson.AsObject(item), "uri") ==
                                               "alis://project/readme" &&
                                               AgentJson.GetString(AgentJson.AsObject(item), "mimeType") == "text/plain");

            string read = RpcCall(server, 2, "resources/read", new Dictionary<string, object>
            {
                ["uri"] = "alis://project/readme"
            });
            Dictionary<string, object> contents = AgentJson.GetObject(Parse(read), "result");
            Dictionary<string, object> content = AgentJson.AsObject(AgentJson.GetArray(contents, "contents")[0]);
            Assert.Equal("Replaced", AgentJson.GetString(content, "text"));
            Assert.Equal("text/plain", AgentJson.GetString(content, "mimeType"));

            string binary = RpcCall(server, 3, "resources/read", new Dictionary<string, object>
            {
                ["uri"] = "alis://project/bytes"
            });
            Dictionary<string, object> binaryContent = AgentJson.AsObject(
                AgentJson.GetArray(AgentJson.GetObject(Parse(binary), "result"), "contents")[0]);
            Assert.Equal("AQID", AgentJson.GetString(binaryContent, "blob"));
            Assert.Equal("application/octet-stream", AgentJson.GetString(binaryContent, "mimeType"));
            string missing = RpcCall(server, 4, "resources/read", new Dictionary<string, object> {["uri"] = "alis://missing"});
            Assert.Equal(-32602, AgentJson.GetInt(AgentJson.GetObject(Parse(missing), "error"), "code", 0));
            string failed = RpcCall(server, 5, "resources/read", new Dictionary<string, object>
            {
                ["uri"] = "alis://project/throw"
            });
            Dictionary<string, object> failedError = AgentJson.GetObject(Parse(failed), "error");
            Assert.Equal(-32603, AgentJson.GetInt(failedError, "code", 0));
            Assert.Contains("read boom", AgentJson.GetString(failedError, "message"));

            server.RegisterPrompt(new McpPromptDefinition("greet", "Greets someone",
                new List<McpPromptArgument>
                {
                    new McpPromptArgument("name", "Person to greet", true)
                },
                arguments => new McpPromptResult
                {
                    Description = "Greeting",
                    Messages = new List<McpPromptMessage>
                    {
                        new McpPromptMessage("user",
                            "Hello " + (arguments.ContainsKey("name") ? arguments["name"] : "world"))
                    }
                }));
            server.RegisterPrompt(new McpPromptDefinition("throw", "Throws", null,
                _ => throw new InvalidOperationException("prompt boom")));
            Assert.Equal(2, server.PromptCount);
            server.RegisterPrompt(new McpPromptDefinition("greet", "Greets someone again", null,
                _ => new McpPromptResult {Messages = new List<McpPromptMessage> {new McpPromptMessage("system", "Hi")}}));
            Assert.Equal(2, server.PromptCount);

            string prompts = RpcCall(server, 6, "prompts/list", null);
            List<object> promptList = AgentJson.GetArray(AgentJson.GetObject(Parse(prompts), "result"), "prompts");
            Assert.Equal(2, promptList.Count);
            string expanded = RpcCall(server, 7, "prompts/get", new Dictionary<string, object>
            {
                ["name"] = "greet",
                ["arguments"] = new Dictionary<string, object> {["name"] = "Alis"}
            });
            Dictionary<string, object> promptResult = AgentJson.GetObject(Parse(expanded), "result");
            Assert.Equal("Greets someone again", AgentJson.GetString(promptResult, "description"));
            Dictionary<string, object> promptMessage = AgentJson.AsObject(
                AgentJson.GetArray(promptResult, "messages")[0]);
            Assert.Equal("system", AgentJson.GetString(promptMessage, "role"));
            Assert.Equal("Hi", AgentJson.GetString(AgentJson.GetObject(promptMessage, "content"), "text"));

            server.RegisterPrompt(new McpPromptDefinition("echo", "Echo prompt",
                new List<McpPromptArgument> {new McpPromptArgument("value", "Value", false)},
                arguments => new McpPromptResult
                {
                    Messages = new List<McpPromptMessage>
                    {
                        new McpPromptMessage("user", "Echo " + (arguments.ContainsKey("value") ? arguments["value"] : ""))
                    }
                }));
            string echoed = RpcCall(server, 8, "prompts/get", new Dictionary<string, object>
            {
                ["name"] = "echo",
                ["arguments"] = new Dictionary<string, object> {["value"] = "42"}
            });
            Dictionary<string, object> echoedMessage = AgentJson.AsObject(
                AgentJson.GetArray(AgentJson.GetObject(Parse(echoed), "result"), "messages")[0]);
            Assert.Equal("Echo 42", AgentJson.GetString(AgentJson.GetObject(echoedMessage, "content"), "text"));
            string missingPrompt = RpcCall(server, 9, "prompts/get", new Dictionary<string, object> {["name"] = "missing"});
            Assert.Equal(-32602, AgentJson.GetInt(AgentJson.GetObject(Parse(missingPrompt), "error"), "code", 0));
            string thrownPrompt = RpcCall(server, 10, "prompts/get", new Dictionary<string, object> {["name"] = "throw"});
            Assert.Equal(-32603, AgentJson.GetInt(AgentJson.GetObject(Parse(thrownPrompt), "error"), "code", 0));
        }

        /// <summary>
        /// Tests that stdio server reads line delimited requests
        /// </summary>
        [Fact]
        public void StdioServer_ReadsLineDelimitedRequests()
        {
            McpServer server = CreateServer();
            StringBuilder input = new StringBuilder();
            input.AppendLine("{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"2025-11-25\",\"capabilities\":{},\"clientInfo\":{\"name\":\"stdio\",\"version\":\"1\"}}}");
            input.AppendLine();
            input.AppendLine("{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}");
            input.AppendLine("{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/list\"}");
            input.AppendLine("{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"tools/call\",\"params\":{\"name\":\"echo\",\"arguments\":{\"text\":\"stdio\"}}}");
            StringWriter output = new StringWriter();
            McpStdioServer.Run(server, new StringReader(input.ToString()), output);
            string[] lines = output.ToString().Split(new[] {'\r', '\n'}, StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal(3, lines.Length);
            Assert.Equal(1, AgentJson.GetInt(Parse(lines[0]), "id", 0));
            Assert.Equal(2, AgentJson.GetInt(Parse(lines[1]), "id", 0));
            Dictionary<string, object> result = AgentJson.GetObject(Parse(lines[2]), "result");
            Assert.False(AgentJson.GetBool(result, "isError", true));
            Assert.Contains("stdio", AgentJson.GetString(
                AgentJson.AsObject(AgentJson.GetArray(result, "content")[0]), "text"));
            Assert.Throws<ArgumentNullException>(() => McpStdioServer.Run(null, TextReader.Null, TextWriter.Null));
            StringWriter defaults = new StringWriter();
            McpStdioServer.Run(server, new StringReader(""), defaults);
            Assert.Equal(string.Empty, defaults.ToString());
        }

        /// <summary>
        /// Tests that client initializes lists calls imports and reads resources and prompts
        /// </summary>
        [Fact]
        public void Client_InitializesListsCallsImportsAndReadsResourcesAndPrompts()
        {
            McpServer server = CreateServer();
            server.RegisterResource(new McpResourceDefinition("alis://readme", "readme", "Readme", "text/plain",
                () => McpResourceContent.FromText("resource text")));
            server.RegisterPrompt(new McpPromptDefinition("greet", "Greets",
                new List<McpPromptArgument> {new McpPromptArgument("name", "Name", true)},
                arguments => new McpPromptResult
                {
                    Description = "Greeting prompt",
                    Messages = new List<McpPromptMessage>
                    {
                        new McpPromptMessage("user", "Hi " + arguments["name"])
                    }
                }));

            McpClient client = new McpClient(server, "test-client", "2.0.0");
            Assert.False(client.IsInitialized);
            Assert.False(client.Ping(out string pingError));
            Assert.Contains("not initialized", pingError, StringComparison.OrdinalIgnoreCase);
            Assert.True(client.Initialize(out string error), error);
            Assert.True(client.IsInitialized);
            Assert.True(client.Initialize(out error), error);
            Assert.Equal("alis-test", client.ServerName);
            Assert.Equal("1.0.0", client.ServerVersion);
            Assert.Equal("2025-11-25", client.ProtocolVersion);
            Assert.Equal("Alis test instructions", client.Instructions);
            Assert.True(client.Ping(out error), error);

            Assert.True(client.ListTools(out List<McpToolDefinition> tools, out error), error);
            Assert.Equal(3, tools.Count);
            Assert.Equal("echo", tools[0].Name);
            McpToolResult call = client.CallTool("echo", new Dictionary<string, object> {["text"] = "remote"});
            Assert.False(call.IsError);
            Assert.Contains("remote", call.Text);
            Assert.NotNull(call.StructuredContent);
            McpToolResult remoteFail = client.CallTool("fail", null);
            Assert.True(remoteFail.IsError);
            Assert.Equal("tool failed", remoteFail.Text);
            McpToolResult missing = client.CallTool("missing", null);
            Assert.True(missing.IsError);
            Assert.Contains("Unknown tool", missing.Text);

            McpToolRegistry imported = new McpToolRegistry();
            Assert.True(client.ImportTools(imported, "remote_"), error);
            Assert.Equal(3, imported.Count);
            McpToolResult proxied = imported.Call("remote_echo", new Dictionary<string, object> {["text"] = "proxy"});
            Assert.False(proxied.IsError);
            Assert.Contains("proxy", proxied.Text);
            Assert.Throws<ArgumentNullException>(() => client.ImportTools(null));

            Assert.True(client.ListResources(out List<McpResourceInfo> resources, out error), error);
            McpResourceInfo resource = Assert.Single(resources);
            Assert.Equal("alis://readme", resource.Uri.OriginalString);
            Assert.Equal("text/plain", resource.MimeType);
            Assert.True(client.ReadResource("alis://readme", out List<McpResourceContent> contents, out error), error);
            Assert.Equal("resource text", Assert.Single(contents).Text);
            Assert.False(client.ReadResource("alis://missing", out _, out error));
            Assert.Contains("Unknown resource", error);

            Assert.True(client.ListPrompts(out List<McpPromptInfo> prompts, out error), error);
            McpPromptInfo prompt = Assert.Single(prompts);
            Assert.Equal("greet", prompt.Name);
            Assert.True(prompt.Arguments[0].Required);
            Assert.True(client.GetPrompt("greet", new Dictionary<string, string> {["name"] = "Alis"},
                out McpPromptResult expanded, out error), error);
            Assert.Equal("Greeting prompt", expanded.Description);
            Assert.Equal("Hi Alis", Assert.Single(expanded.Messages).Content);
            Assert.False(client.GetPrompt("missing", null, out _, out error));
            Assert.Contains("Unknown prompt", error);

            client.Dispose();
            Assert.False(client.IsInitialized);
            Assert.False(client.Ping(out error));
            Assert.Contains("disposed", error, StringComparison.OrdinalIgnoreCase);
            client.Dispose();
            Assert.Throws<ArgumentNullException>(() => new McpClient((McpServer) null));
            Assert.Throws<ArgumentNullException>(() => new McpClient((IMcpClientTransport) null));
        }

        /// <summary>
        /// Tests that client reports transport and protocol failures
        /// </summary>
        [Fact]
        public void Client_ReportsTransportAndProtocolFailures()
        {
            ScriptedTransport offline = new ScriptedTransport {Succeed = false, Error = "offline"};
            using (McpClient client = new McpClient(offline))
            {
                Assert.False(client.Initialize(out string error));
                Assert.Contains("offline", error);
            }

            Assert.True(offline.Disposed);

            AssertInitializeFailure(null, "empty");
            AssertInitializeFailure("not json", "not valid JSON");
            AssertInitializeFailure("[]", "JSON object");
            AssertInitializeFailure("{\"jsonrpc\":\"2.0\",\"id\":1,\"error\":{\"code\":-32001,\"message\":\"denied\"}}",
                "denied");
            AssertInitializeFailure("{\"jsonrpc\":\"2.0\",\"id\":99,\"result\":{}}", "mismatch");
            AssertInitializeFailure("{\"jsonrpc\":\"2.0\",\"id\":1}", "no result");

            ScriptedTransport notificationFail = new ScriptedTransport
            {
                FailOnSend = 2,
                Error = "notification rejected",
                Responses = new Queue<string>(new[]
                {
                    "{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{\"protocolVersion\":\"2025-11-25\",\"serverInfo\":{\"name\":\"fake\",\"version\":\"1\"}}}"
                })
            };
            using (McpClient client = new McpClient(notificationFail))
            {
                Assert.False(client.Initialize(out string error));
                Assert.Contains("notification rejected", error);
                Assert.False(client.IsInitialized);
            }

            ScriptedTransport initialized = new ScriptedTransport();
            initialized.Responses.Enqueue(
                "{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{\"protocolVersion\":\"2025-11-25\",\"serverInfo\":{\"name\":\"fake\",\"version\":\"1\"}}}");
            using (McpClient client = new McpClient(initialized))
            {
                Assert.True(client.Initialize(out string error), error);
                initialized.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":2,\"result\":{\"tools\":\"not-array\"}}");
                Assert.False(client.ListTools(out _, out error));
                Assert.Contains("tools array", error);
                initialized.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":3,\"result\":{\"resources\":\"bad\"}}");
                Assert.False(client.ListResources(out _, out error));
                Assert.Contains("resources array", error);
                initialized.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":4,\"result\":{\"prompts\":\"bad\"}}");
                Assert.False(client.ListPrompts(out _, out error));
                Assert.Contains("prompts array", error);
                initialized.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":5,\"result\":{\"contents\":\"bad\"}}");
                Assert.False(client.ReadResource("x", out _, out error));
                Assert.Contains("contents array", error);
                initialized.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":6,\"result\":[]}");
                Assert.False(client.GetPrompt("x", null, out _, out error));
                Assert.Contains("JSON object", error);
                initialized.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":7,\"result\":\"bad\"}");
                Assert.True(client.CallTool("x", null).IsError);
            }
        }

        /// <summary>
        /// Asserts the initialize failure using the specified response
        /// </summary>
        /// <param name="response">The response</param>
        /// <param name="expectedError">The expected error</param>
        private static void AssertInitializeFailure(string response, string expectedError)
        {
            ScriptedTransport transport = new ScriptedTransport();
            if (response != null)
            {
                transport.Responses.Enqueue(response);
            }

            using (McpClient client = new McpClient(transport))
            {
                Assert.False(client.Initialize(out string error));
                Assert.Contains(expectedError, error, StringComparison.OrdinalIgnoreCase);
            }
        }

#if !NETSTANDARD2_0
        /// <summary>
        /// Tests that http server and client exchange authenticated mcp messages
        /// </summary>
        [Fact]
        public void HttpServerAndClient_ExchangeAuthenticatedMcpMessages()
        {
            int port = GetFreePort();
            McpHttpServer listener = null;
            try
            {
                McpServer server = CreateServer();
                listener = new McpHttpServer(server, "127.0.0.1", port, "secret");
                Assert.True(listener.Start(out string startError), startError);
                Assert.True(listener.IsRunning);
                Assert.Equal("http://127.0.0.1:" + port + "/mcp", listener.Url.OriginalString);

                using (McpClient unauthorized = new McpClient(listener.Url.OriginalString, "wrong"))
                {
                    Assert.False(unauthorized.Initialize(out string unauthorizedError));
                    Assert.Contains("401", unauthorizedError);
                }

                using (McpClient client = new McpClient(listener.Url.OriginalString, "secret"))
                {
                    Assert.True(client.Initialize(out string error), error);
                    Assert.Equal("alis-test", client.ServerName);
                    Assert.True(client.ListTools(out List<McpToolDefinition> tools, out error), error);
                    Assert.Equal(3, tools.Count);
                    McpToolResult result = client.CallTool("echo", new Dictionary<string, object> {["text"] = "http"});
                    Assert.False(result.IsError);
                    Assert.Contains("http", result.Text);
                    Assert.True(listener.RequestsHandled >= 4);
                }

                McpHttpClientTransport transport = new McpHttpClientTransport(listener.Url.OriginalString, "secret");
                Assert.Equal(listener.Url.OriginalString, transport.EndpointUrl.OriginalString);
                Assert.True(transport.Send("{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"ping\"}", true,
                    out string response, out string transportError), transportError);
                Assert.Contains("result", response);
                Assert.False(string.IsNullOrEmpty(transport.SessionId));
                Assert.True(transport.Send("{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}", false,
                    out _, out transportError), transportError);
                transport.Dispose();
                Assert.False(transport.Send("{}", true, out _, out transportError));
                Assert.Contains("disposed", transportError, StringComparison.OrdinalIgnoreCase);
                Assert.Throws<ArgumentNullException>(() =>
                    new McpHttpServer(null, "127.0.0.1", GetFreePort()));
            }
            finally
            {
                listener?.Dispose();
            }
        }
#endif

        /// <summary>
        /// Tests that stdio client transport reports startup errors and disposes
        /// </summary>
        [Fact]
        public void StdioClientTransport_ReportsStartupErrorsAndDisposes()
        {
            McpStdioClientTransport empty = new McpStdioClientTransport(" ");
            Assert.False(empty.Send("{}", true, out _, out string error));
            Assert.Contains("required", error, StringComparison.OrdinalIgnoreCase);
            empty.Dispose();
            Assert.False(empty.Send("{}", true, out _, out error));
            Assert.Contains("disposed", error, StringComparison.OrdinalIgnoreCase);
            empty.Dispose();

            McpStdioClientTransport missing = new McpStdioClientTransport(
                "/definitely/missing/alis-mcp-server-binary", "--project /tmp", "/tmp",
                new Dictionary<string, string> {["ALIS_TEST"] = "1"});
            Assert.False(missing.Send("{}", true, out _, out error));
            Assert.Contains("Could not start", error, StringComparison.OrdinalIgnoreCase);
            missing.Dispose();
        }
    }
}
