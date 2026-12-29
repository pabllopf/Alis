using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Alis.App.Engine.Agent;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Extensions;
using Alis.App.Engine.Menus;
using Alis.App.Engine.Windows;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Ai.Agent;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test.Agent
{
    /// <summary>Tests for the optional AI agent/MCP extension, tools, transports and OpenCode config.</summary>
    public class AgentTests
    {
        /// <summary>
        /// Creates the temp project
        /// </summary>
        /// <returns>The root</returns>
        private static string CreateTempProject()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-agent-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return root;
        }

        /// <summary>
        /// Deletes the temp project using the specified root
        /// </summary>
        /// <param name="root">The root</param>
        private static void DeleteTempProject(string root)
        {
            try
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
            catch
            {
                // Best-effort cleanup.
            }
        }

        /// <summary>
        /// Creates the ai enabled extensions
        /// </summary>
        /// <returns>The settings</returns>
        private static ProjectExtensionSettings CreateAiEnabledExtensions()
        {
            ProjectExtensionSettings settings = ProjectExtensionSettings.CreateDefault();
            settings.SetEnabled("ai.agent", true);
            return settings;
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
        /// Parses the response using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The obj</returns>
        private static Dictionary<string, object> ParseResponse(string json)
        {
            Assert.True(AgentJson.TryParse(json, out object parsed, out string error), error);
            Dictionary<string, object> obj = AgentJson.AsObject(parsed);
            Assert.NotNull(obj);
            return obj;
        }

        /// <summary>
        /// Calls the tool using the specified registry
        /// </summary>
        /// <param name="registry">The registry</param>
        /// <param name="name">The name</param>
        /// <param name="arguments">The arguments</param>
        /// <returns>The parsed</returns>
        private static Dictionary<string, object> CallTool(McpToolRegistry registry, string name,
            Dictionary<string, object> arguments = null)
        {
            McpToolResult result = registry.Call(name, arguments ?? new Dictionary<string, object>(StringComparer.Ordinal));
            Assert.False(result.IsError, name + ": " + result.Text);
            Dictionary<string, object> parsed = AgentJson.AsObject(AgentJson.ParseOrNull(result.Text));
            Assert.NotNull(parsed);
            return parsed;
        }

        /// <summary>
        /// Jsons the rpc call using the specified server
        /// </summary>
        /// <param name="server">The server</param>
        /// <param name="id">The id</param>
        /// <param name="method">The method</param>
        /// <param name="parameters">The parameters</param>
        /// <returns>The response</returns>
        private static string JsonRpcCall(McpServer server, int id, string method, Dictionary<string, object> parameters)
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
        /// Tests that settings codec round trips and normalizes
        /// </summary>
        [Fact]
        public void SettingsCodec_RoundTripsAndNormalizes()
        {
            AgentSettings settings = new AgentSettings
            {
                Host = " ",
                Port = 0,
                Provider = "lm-studio",
                BaseUrl = null,
                Model = " qwen2.5-coder:14b ",
                MaxFileBytes = 10
            };
            settings.Normalize();
            Assert.Equal("127.0.0.1", settings.Host);
            Assert.Equal(AgentSettings.DefaultPort, settings.Port);
            Assert.Equal("lmstudio", settings.Provider);
            Assert.Equal("http://127.0.0.1:1234/v1", settings.BaseUrl.OriginalString);
            Assert.Equal("qwen2.5-coder:14b", settings.Model);
            Assert.Equal(1024, settings.MaxFileBytes);

            string json = AgentSettingsCodec.Serialize(settings);
            Assert.True(AgentSettingsCodec.TryDeserialize(json, out AgentSettings loaded, out string error), error);
            Assert.Equal(settings.Port, loaded.Port);
            Assert.Equal(settings.Provider, loaded.Provider);
            Assert.Equal(settings.BaseUrl.OriginalString, loaded.BaseUrl.OriginalString);
            Assert.Equal(settings.Model, loaded.Model);
            Assert.Equal("lmstudio/qwen2.5-coder:14b", loaded.GetModelReference());
            Assert.False(AgentSettingsCodec.TryDeserialize("{\"schemaVersion\":99}", out _, out _));
            Assert.False(AgentSettingsCodec.TryDeserialize("not json", out _, out _));
        }

        /// <summary>
        /// Tests that json parses jsonc comments and serializes round trip
        /// </summary>
        [Fact]
        public void Json_ParsesJsoncCommentsAndSerializesRoundTrip()
        {
            string json = "{\n // comment\n \"name\": \"alis\", /* block */ \"items\": [1, true, null, \"x\\n\"],\n}";
            Assert.True(AgentJson.TryParse(json, out object parsed, out string error), error);
            Dictionary<string, object> obj = AgentJson.AsObject(parsed);
            Assert.NotNull(obj);
            Assert.Equal("alis", AgentJson.GetString(obj, "name", string.Empty));
            List<object> items = AgentJson.GetArray(obj, "items");
            Assert.Equal(4, items.Count);
            Assert.Equal(1L, items[0]);
            Assert.Equal(true, items[1]);
            Assert.Null(items[2]);
            Assert.Equal("x\n", items[3]);

            string serialized = AgentJson.Serialize(obj, true);
            Assert.True(AgentJson.TryParse(serialized, out object again, out error), error);
            Assert.Equal("alis", AgentJson.GetString(AgentJson.AsObject(again), "name", string.Empty));
            Assert.False(AgentJson.TryParse("{ broken", out _, out _));
        }

        /// <summary>
        /// Tests that open code config generates local and remote presets and merges existing
        /// </summary>
        [Fact]
        public void OpenCodeConfig_GeneratesLocalAndRemotePresetsAndMergesExisting()
        {
            string root = CreateTempProject();
            try
            {
                AgentSettings settings = new AgentSettings
                {
                    Provider = "ollama",
                    BaseUrl = new Uri("http://127.0.0.1:11434/v1"),
                    Model = "qwen3:8b",
                    AuthToken = "secret-token",
                    Port = 43888
                };
                List<string> command = new List<string> {"dotnet", "/opt/alis/Alis.App.Engine.dll"};
                string localJson = OpenCodeConfigBuilder.BuildJson(settings, root, command, false);
                Dictionary<string, object> local = ParseResponse(localJson);
                Assert.Equal("https://opencode.ai/config.json", AgentJson.GetString(local, "$schema", string.Empty));
                Dictionary<string, object> servers = AgentJson.GetObject(AgentJson.GetObject(local, "mcp"), "servers");
                Dictionary<string, object> alis = AgentJson.GetObject(servers, "alis");
                Assert.Equal("local", AgentJson.GetString(alis, "type", string.Empty));
                Assert.Equal("legacy", AgentJson.GetString(alis, "protocol", string.Empty));
                List<object> args = AgentJson.GetArray(alis, "command");
                Assert.Contains("--mcp-server", args);
                Assert.Contains("--project", args);
                Assert.Contains(root, args);
                Dictionary<string, object> providers = AgentJson.GetObject(local, "providers");
                Dictionary<string, object> ollama = AgentJson.GetObject(providers, "ollama");
                Assert.Equal("http://127.0.0.1:11434/v1",
                    AgentJson.GetString(AgentJson.GetObject(ollama, "settings"), "baseURL", string.Empty));
                Assert.Equal("ollama/qwen3:8b", AgentJson.GetString(local, "model", string.Empty));

                settings.Provider = "openai-compatible";
                settings.BaseUrl = new Uri("http://127.0.0.1:8080/v1");
                settings.Model = "my-coder";
                Dictionary<string, object> custom = ParseResponse(OpenCodeConfigBuilder.BuildJson(settings, root, command, false));
                Dictionary<string, object> customProvider = AgentJson.GetObject(AgentJson.GetObject(custom, "providers"), "local");
                Assert.Equal("@opencode/ai/providers/openai-compatible",
                    AgentJson.GetString(customProvider, "package", string.Empty));
                Assert.NotNull(AgentJson.GetObject(AgentJson.GetObject(customProvider, "models"), "my-coder"));
                Assert.Equal("local/my-coder", AgentJson.GetString(custom, "model", string.Empty));

                string remoteJson = OpenCodeConfigBuilder.BuildJson(settings, root, command, true);
                Dictionary<string, object> remote = ParseResponse(remoteJson);
                Dictionary<string, object> remoteAlis =
                    AgentJson.GetObject(AgentJson.GetObject(AgentJson.GetObject(remote, "mcp"), "servers"), "alis");
                Assert.Equal("remote", AgentJson.GetString(remoteAlis, "type", string.Empty));
                Assert.Equal("http://127.0.0.1:43888/mcp", AgentJson.GetString(remoteAlis, "url", string.Empty));
                Assert.False(AgentJson.GetBool(remoteAlis, "oauth", true));
                Assert.Equal("Bearer secret-token",
                    AgentJson.GetString(AgentJson.GetObject(remoteAlis, "headers"), "Authorization", string.Empty));

                string existing = "{\n  // keep this\n  \"theme\": \"dark\",\n  \"mcp\": {\"servers\": {\"other\": {\"type\": \"local\", \"command\": [\"x\"]}}},\n  \"providers\": {\"anthropic\": {\"settings\": {\"baseURL\": \"https://example.invalid\"}}}\n}";
                Assert.True(OpenCodeConfigBuilder.MergeJson(existing, OpenCodeConfigBuilder.BuildConfig(settings, root, command, false),
                    out string mergedJson, out string mergeError), mergeError);
                Dictionary<string, object> merged = ParseResponse(mergedJson);
                Assert.Equal("dark", AgentJson.GetString(merged, "theme", string.Empty));
                Dictionary<string, object> mergedServers =
                    AgentJson.GetObject(AgentJson.GetObject(merged, "mcp"), "servers");
                Assert.NotNull(AgentJson.GetObject(mergedServers, "other"));
                Assert.NotNull(AgentJson.GetObject(mergedServers, "alis"));
                Assert.NotNull(AgentJson.GetObject(AgentJson.GetObject(merged, "providers"), "anthropic"));
                Assert.NotNull(AgentJson.GetObject(AgentJson.GetObject(merged, "providers"), "local"));

                Assert.False(OpenCodeConfigBuilder.MergeJson("{broken", new Dictionary<string, object>(), out _,
                    out string mergeBroken));
                Assert.False(string.IsNullOrEmpty(mergeBroken));

                Assert.True(OpenCodeConfigBuilder.WriteConfig(root, settings, command, false, out string configPath,
                    out string writeError), writeError);
                Assert.True(File.Exists(configPath));
                Assert.EndsWith(Path.Combine(".opencode", "opencode.json"), configPath);
                Assert.Contains("\"alis\"", File.ReadAllText(configPath));
            }
            finally
            {
                DeleteTempProject(root);
            }
        }

        /// <summary>
        /// Tests that mcp protocol lists tools handles initialize and falls back to legacy
        /// </summary>
        [Fact]
        public void McpProtocol_ListsToolsHandlesInitializeAndFallsBackToLegacy()
        {
            string root = CreateTempProject();
            try
            {
                AlisMcpToolProvider provider = new AlisMcpToolProvider(root, new AgentSettings());
                McpServer server = provider.CreateServer();
                string init = JsonRpcCall(server, 1, "initialize", new Dictionary<string, object>
                {
                    ["protocolVersion"] = "2025-11-25",
                    ["capabilities"] = new Dictionary<string, object>(),
                    ["clientInfo"] = new Dictionary<string, object>
                    {
                        ["name"] = "test",
                        ["version"] = "1"
                    }
                });
                Dictionary<string, object> initResponse = ParseResponse(init);
                Dictionary<string, object> initResult = AgentJson.GetObject(initResponse, "result");
                Assert.Equal("2025-11-25", AgentJson.GetString(initResult, "protocolVersion", string.Empty));
                Assert.Equal("alis-engine",
                    AgentJson.GetString(AgentJson.GetObject(initResult, "serverInfo"), "name", string.Empty));
                Assert.NotNull(AgentJson.GetObject(AgentJson.GetObject(initResult, "capabilities"), "tools"));
                Assert.Contains("Alis Engine", AgentJson.GetString(initResult, "instructions", string.Empty));

                string list = JsonRpcCall(server, 2, "tools/list", null);
                List<object> tools = AgentJson.GetArray(AgentJson.GetObject(ParseResponse(list), "result"), "tools");
                Assert.NotNull(tools);
                List<string> names = new List<string>();
                for (int i = 0; i < tools.Count; i++)
                {
                    names.Add(AgentJson.GetString(AgentJson.AsObject(tools[i]), "name", string.Empty));
                }

                Assert.Contains("get_project_info", names);
                Assert.Contains("list_files", names);
                Assert.Contains("read_file", names);
                Assert.Contains("write_file", names);
                Assert.Contains("delete_file", names);
                Assert.Contains("read_script", names);
                Assert.Contains("write_scene", names);
                Assert.Contains("list_extensions", names);
                Assert.Contains("set_extension", names);

                string discover = JsonRpcCall(server, 3, "server/discover", null);
                Dictionary<string, object> discoverResponse = ParseResponse(discover);
                Assert.Equal(-32601, AgentJson.GetInt(AgentJson.GetObject(discoverResponse, "error"), "code", 0));

                string notification = "{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}";
                Assert.False(server.HandleMessage(notification, out string noResponse));
                Assert.Null(noResponse);
                Assert.True(server.HandleMessage("not json", out string parseError));
                Assert.Equal(-32700, AgentJson.GetInt(AgentJson.GetObject(ParseResponse(parseError), "error"), "code", 0));
            }
            finally
            {
                DeleteTempProject(root);
            }
        }

        /// <summary>
        /// Tests that mcp tools edit files scripts scenes extensions and reject escapes
        /// </summary>
        [Fact]
        public void McpTools_EditFilesScriptsScenesExtensionsAndRejectEscapes()
        {
            string root = CreateTempProject();
            try
            {
                int changes = 0;
                AlisMcpToolProvider provider = new AlisMcpToolProvider(root, new AgentSettings(), () => changes++);
                McpToolRegistry registry = provider.CreateRegistry();

                CallTool(registry, "create_directory", new Dictionary<string, object> {["path"] = "Assets/Custom"});
                CallTool(registry, "write_file", new Dictionary<string, object>
                {
                    ["path"] = "Assets/Custom/data.json",
                    ["content"] = "{\"hello\":\"world\"}"
                });
                Dictionary<string, object> read = CallTool(registry, "read_file",
                    new Dictionary<string, object> {["path"] = "Assets/Custom/data.json"});
                Assert.Equal("{\"hello\":\"world\"}", AgentJson.GetString(read, "content", string.Empty));
                Dictionary<string, object> listed = CallTool(registry, "list_files", new Dictionary<string, object>
                {
                    ["path"] = "Assets",
                    ["recursive"] = true
                });
                List<object> entries = AgentJson.GetArray(listed, "entries");
                Assert.Contains(entries, entry => AgentJson.GetString(AgentJson.AsObject(entry), "path", string.Empty) == "Assets/Custom/data.json");
                CallTool(registry, "write_file", new Dictionary<string, object>
                {
                    ["path"] = "Assets/Custom/blob.bin",
                    ["content"] = Convert.ToBase64String(new byte[] {1, 2, 3, 4}),
                    ["encoding"] = "base64"
                });
                Dictionary<string, object> blob = CallTool(registry, "read_file", new Dictionary<string, object>
                {
                    ["path"] = "Assets/Custom/blob.bin",
                    ["encoding"] = "base64"
                });
                Assert.Equal(Convert.ToBase64String(new byte[] {1, 2, 3, 4}), AgentJson.GetString(blob, "content", string.Empty));

                McpToolResult escape = registry.Call("read_file", new Dictionary<string, object>
                {
                    ["path"] = "../outside.txt"
                });
                Assert.True(escape.IsError);

                Dictionary<string, object> created = CallTool(registry, "create_script", new Dictionary<string, object>
                {
                    ["name"] = "Enemy"
                });
                Assert.Equal("Assets/Scripts/Enemy.cs", AgentJson.GetString(created, "path", string.Empty));
                CallTool(registry, "write_script", new Dictionary<string, object>
                {
                    ["path"] = "Assets/Scripts/Enemy.cs",
                    ["content"] = "public sealed class Enemy { }\n"
                });
                Dictionary<string, object> script = CallTool(registry, "read_script", new Dictionary<string, object>
                {
                    ["path"] = "Assets/Scripts/Enemy.cs"
                });
                Assert.Contains("class Enemy", AgentJson.GetString(script, "content", string.Empty));
                Dictionary<string, object> scripts = CallTool(registry, "list_scripts");
                Assert.Contains(AgentJson.GetArray(scripts, "scripts"), item => item as string == "Assets/Scripts/Enemy.cs");

                SceneDocument scene = new SceneDocument {Name = "Agent Scene", NextId = 2};
                scene.Objects.Add(new SceneObject
                {
                    Id = 1,
                    Name = "Hero",
                    Shape = SceneShapeKind.Circle,
                    Position = new Vector2F(120f, 80f),
                    Size = new Vector2F(32f, 32f),
                    Tag = "Player"
                });
                string sceneJson = SceneDocumentCodec.Serialize(scene);
                CallTool(registry, "write_scene", new Dictionary<string, object>
                {
                    ["name"] = "AgentScene",
                    ["json"] = sceneJson
                });
                Dictionary<string, object> loadedScene = CallTool(registry, "read_scene",
                    new Dictionary<string, object> {["name"] = "AgentScene"});
                Assert.Contains("Agent Scene", AgentJson.GetString(loadedScene, "json", string.Empty));
                Dictionary<string, object> validation = CallTool(registry, "validate_scene",
                    new Dictionary<string, object> {["name"] = "AgentScene"});
                Assert.True(AgentJson.GetBool(validation, "valid", false));
                Dictionary<string, object> summary = CallTool(registry, "scene_summary",
                    new Dictionary<string, object> {["name"] = "AgentScene"});
                Assert.Equal(1, AgentJson.GetInt(summary, "objectCount", 0));
                List<object> objects = AgentJson.GetArray(summary, "objects");
                Assert.Equal("Hero", AgentJson.GetString(AgentJson.AsObject(objects[0]), "name", string.Empty));
                Dictionary<string, object> scenes = CallTool(registry, "list_scenes");
                Assert.Contains(AgentJson.GetArray(scenes, "scenes"), item => item as string == "AgentScene");
                Assert.True(registry.Call("write_scene", new Dictionary<string, object>
                {
                    ["name"] = "Broken",
                    ["json"] = "{\"Name\":\"Broken\",\"WorldWidth\":-1,\"WorldHeight\":10,\"Objects\":[]}"
                }).IsError);

                Dictionary<string, object> extensions = CallTool(registry, "list_extensions");
                List<object> extensionList = AgentJson.GetArray(extensions, "extensions");
                Assert.Contains(extensionList, item => AgentJson.GetString(AgentJson.AsObject(item), "id", string.Empty) == "ai.agent");
                CallTool(registry, "set_extension", new Dictionary<string, object>
                {
                    ["id"] = "network",
                    ["enabled"] = true
                });
                Assert.True(ProjectExtensionStore.Load(root).IsEnabled("network"));
                Assert.True(registry.Call("set_extension", new Dictionary<string, object>
                {
                    ["id"] = "graphics.ui",
                    ["enabled"] = false
                }).IsError);

                Dictionary<string, object> projectInfo = CallTool(registry, "get_project_info");
                Assert.Equal(root, AgentJson.GetString(projectInfo, "projectRoot", string.Empty));
                Assert.True(AgentJson.GetInt(projectInfo, "scripts", 0) >= 1);
                Assert.True(AgentJson.GetInt(projectInfo, "scenes", 0) >= 1);

                CallTool(registry, "delete_scene", new Dictionary<string, object> {["name"] = "AgentScene"});
                CallTool(registry, "delete_script", new Dictionary<string, object> {["path"] = "Assets/Scripts/Enemy.cs"});
                CallTool(registry, "delete_file", new Dictionary<string, object> {["path"] = "Assets/Custom/data.json"});
                Assert.True(changes > 0);
            }
            finally
            {
                DeleteTempProject(root);
            }
        }

        /// <summary>
        /// Tests that mcp tools respect write and delete permissions
        /// </summary>
        [Fact]
        public void McpTools_RespectWriteAndDeletePermissions()
        {
            string root = CreateTempProject();
            try
            {
                AgentSettings settings = new AgentSettings {AllowFileWrites = false, AllowFileDeletes = false};
                AlisMcpToolProvider provider = new AlisMcpToolProvider(root, settings);
                McpToolRegistry registry = provider.CreateRegistry();
                Assert.True(registry.Call("write_file", new Dictionary<string, object>
                {
                    ["path"] = "Assets/blocked.txt",
                    ["content"] = "x"
                }).IsError);
                File.WriteAllText(Path.Combine(root, "Assets.blocked.cs"), "x");
                Assert.True(registry.Call("delete_file", new Dictionary<string, object>
                {
                    ["path"] = "Assets.blocked.cs"
                }).IsError);
                Assert.True(registry.Call("write_scene", new Dictionary<string, object>
                {
                    ["name"] = "Blocked",
                    ["json"] = "{}"
                }).IsError);
            }
            finally
            {
                DeleteTempProject(root);
            }
        }

        /// <summary>
        /// Tests that mcp stdio server reads line delimited requests and writes responses
        /// </summary>
        [Fact]
        public void McpStdioServer_ReadsLineDelimitedRequestsAndWritesResponses()
        {
            string root = CreateTempProject();
            try
            {
                McpServer server = new AlisMcpToolProvider(root, new AgentSettings()).CreateServer();
                StringBuilder input = new StringBuilder();
                input.AppendLine("{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"2025-11-25\",\"capabilities\":{},\"clientInfo\":{\"name\":\"stdio\",\"version\":\"1\"}}}");
                input.AppendLine("{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}");
                input.AppendLine("{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/list\"}");
                input.AppendLine("{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"tools/call\",\"params\":{\"name\":\"get_project_info\",\"arguments\":{}}}");
                StringWriter output = new StringWriter();
                McpStdioServer.Run(server, new StringReader(input.ToString()), output);
                string[] lines = output.ToString().Split(new[] {'\r', '\n'}, StringSplitOptions.RemoveEmptyEntries);
                Assert.Equal(3, lines.Length);
                Assert.Equal(1, AgentJson.GetInt(ParseResponse(lines[0]), "id", 0));
                Assert.Equal(2, AgentJson.GetInt(ParseResponse(lines[1]), "id", 0));
                Dictionary<string, object> toolResponse = ParseResponse(lines[2]);
                Dictionary<string, object> result = AgentJson.GetObject(toolResponse, "result");
                Assert.False(AgentJson.GetBool(result, "isError", true));
                List<object> content = AgentJson.GetArray(result, "content");
                Assert.Contains(root, AgentJson.GetString(AgentJson.AsObject(content[0]), "text", string.Empty));
            }
            finally
            {
                DeleteTempProject(root);
            }
        }

        /// <summary>
        /// Tests that mcp http server serves streamable http with auth and session header
        /// </summary>
        [Fact]
        public void McpHttpServer_ServesStreamableHttpWithAuthAndSessionHeader()
        {
            string root = CreateTempProject();
            int port = GetFreePort();
            McpHttpServer listener = null;
            try
            {
                McpServer protocol = new AlisMcpToolProvider(root, new AgentSettings()).CreateServer();
                listener = new McpHttpServer(protocol, "127.0.0.1", port, "secret");
                Assert.True(listener.Start(out string error), error);
                Assert.True(listener.IsRunning);
                Assert.Equal("http://127.0.0.1:" + port + "/mcp", listener.Url.OriginalString);

                using HttpClient client = new HttpClient();
                StringContent unauthorized = new StringContent(
                    "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"2025-11-25\"}}",
                    Encoding.UTF8, "application/json");
                HttpResponseMessage unauthorizedResponse = client.PostAsync(listener.Url, unauthorized).GetAwaiter().GetResult();
                Assert.Equal(HttpStatusCode.Unauthorized, unauthorizedResponse.StatusCode);

                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "secret");
                StringContent initialize = new StringContent(
                    "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"2025-11-25\",\"capabilities\":{},\"clientInfo\":{\"name\":\"http\",\"version\":\"1\"}}}",
                    Encoding.UTF8, "application/json");
                HttpResponseMessage initializeResponse = client.PostAsync(listener.Url, initialize).GetAwaiter().GetResult();
                Assert.Equal(HttpStatusCode.OK, initializeResponse.StatusCode);
                Assert.True(initializeResponse.Headers.Contains("Mcp-Session-Id"));
                string body = initializeResponse.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                Assert.Equal("alis-engine", AgentJson.GetString(
                    AgentJson.GetObject(AgentJson.GetObject(ParseResponse(body), "result"), "serverInfo"), "name", string.Empty));

                StringContent notification = new StringContent(
                    "{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}", Encoding.UTF8, "application/json");
                HttpResponseMessage notificationResponse = client.PostAsync(listener.Url, notification).GetAwaiter().GetResult();
                Assert.Equal(HttpStatusCode.Accepted, notificationResponse.StatusCode);

                HttpResponseMessage getResponse = client.GetAsync(listener.Url).GetAwaiter().GetResult();
                Assert.Equal(HttpStatusCode.MethodNotAllowed, getResponse.StatusCode);
                HttpResponseMessage deleteResponse = client.DeleteAsync(listener.Url).GetAwaiter().GetResult();
                Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
                Assert.True(listener.RequestsHandled >= 4);
            }
            finally
            {
                listener?.Dispose();
                DeleteTempProject(root);
            }
        }

        /// <summary>
        /// Tests that agent runtime starts stops and follows project extension and settings
        /// </summary>
        [Fact]
        public void AgentRuntime_StartsStopsAndFollowsProjectExtensionAndSettings()
        {
            string root = CreateTempProject();
            int port = GetFreePort();
            SpaceWork spaceWork = null;
            try
            {
                Assert.True(ProjectExtensionStore.Save(root, CreateAiEnabledExtensions(), out string extError), extError);
                AgentSettings settings = new AgentSettings
                {
                    EnableMcpServer = true,
                    AutoStartServer = true,
                    Host = "127.0.0.1",
                    Port = port,
                    Provider = "ollama",
                    BaseUrl = new Uri("http://127.0.0.1:11434/v1"),
                    Model = "qwen3:8b"
                };
                Assert.True(AgentProjectSettingsStore.Save(root, settings, out string saveError), saveError);
                spaceWork = new SpaceWork
                {
                    Project = new Project("Agent Runtime", root, "Local", "now", "1.0.0")
                };
                spaceWork.AgentRuntime.Reload();
                spaceWork.AgentRuntime.SyncWithProject();
                Assert.True(spaceWork.AgentRuntime.IsServerRunning);
                Assert.Equal("http://127.0.0.1:" + port + "/mcp", spaceWork.AgentRuntime.ServerUrl);

                using HttpClient client = new HttpClient();
                StringContent request = new StringContent(
                    "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"tools/call\",\"params\":{\"name\":\"get_project_info\",\"arguments\":{}}}",
                    Encoding.UTF8, "application/json");
                HttpResponseMessage response = client.PostAsync(spaceWork.AgentRuntime.ServerUrl, request).GetAwaiter().GetResult();
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);

                Assert.True(ProjectExtensionStore.SetEnabled(root, "ai.agent", false, out extError), extError);
                spaceWork.AgentRuntime.SyncWithProject();
                Assert.False(spaceWork.AgentRuntime.IsServerRunning);

                Assert.True(AgentProjectSettingsStore.Save(root, settings, out saveError), saveError);
                Assert.True(ProjectExtensionStore.SetEnabled(root, "ai.agent", true, out extError), extError);
                spaceWork.AgentRuntime.SaveSettings(settings, out saveError);
                Assert.True(spaceWork.AgentRuntime.IsServerRunning);

                Assert.True(spaceWork.AgentRuntime.WriteOpenCodeConfig(false, out string configPath, out string configError), configError);
                Assert.True(File.Exists(configPath));
                Assert.Contains("\"alis\"", File.ReadAllText(configPath));
            }
            finally
            {
                spaceWork?.AgentRuntime?.Dispose();
                DeleteTempProject(root);
            }
        }

        /// <summary>
        /// Agentses the window renders configures extension and menu opens window
        /// </summary>
        [NativeImGuiFact]
        public void AgentsWindow_RendersConfiguresExtensionAndMenuOpensWindow()
        {
            string root = CreateTempProject();
            int port = GetFreePort();
            try
            {
                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                spaceWork.Project = new Project("Agents UI", root, "Local", "now", "1.0.0");
                Assert.True(ProjectExtensionStore.Save(root, CreateAiEnabledExtensions(), out string error), error);
                AgentSettings settings = new AgentSettings
                {
                    AutoStartServer = false,
                    EnableMcpServer = true,
                    Port = port,
                    Model = "qwen3:8b"
                };
                Assert.True(AgentProjectSettingsStore.Save(root, settings, out error), error);
                spaceWork.AgentsWindow.Reload();
                ImDrawData drawData = session.RenderWindow(spaceWork.AgentsWindow.Render);
                Assert.True(drawData.Valid != 0);
                Assert.True(drawData.TotalVtxCount > 0);

                Assert.True(spaceWork.AgentsWindow.StartServer());
                Assert.True(spaceWork.AgentRuntime.IsServerRunning);
                spaceWork.AgentsWindow.StopServer();
                Assert.False(spaceWork.AgentRuntime.IsServerRunning);

                Assert.True(spaceWork.AgentsWindow.WriteOpenCodeConfig(false));
                Assert.True(File.Exists(Path.Combine(root, ".opencode", "opencode.json")));
                Assert.Contains("Written", spaceWork.AgentsWindow.Feedback, StringComparison.OrdinalIgnoreCase);

                Assert.True(spaceWork.AgentsWindow.SetExtensionEnabled(false));
                Assert.False(ProjectExtensionStore.Load(root).IsEnabled("ai.agent"));
                ImDrawData disabledDraw = session.RenderWindow(spaceWork.AgentsWindow.Render);
                Assert.True(disabledDraw.Valid != 0);
                Assert.True(spaceWork.AgentsWindow.SetExtensionEnabled(true));
                Assert.True(ProjectExtensionStore.Load(root).IsEnabled("ai.agent"));

                IReadOnlyList<EditorToolWindowId> right = spaceWork.ToolWindows.GetSidebarItems(EditorToolWindowSidebar.Right);
                Assert.Contains(EditorToolWindowId.Agents, right);
                Assert.False(string.IsNullOrEmpty(Engine.GetSidebarIcon(EditorToolWindowId.Agents)));

                TopMenuAction.SetSpaceWork(spaceWork);
                spaceWork.ToolWindows.Hide(EditorToolWindowId.Agents);
                TopMenuAction.ExecuteMenuAction("Agents...");
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Agents));
                List<AppMenuGroup> groups = EditorMenuCatalog.BuildGroups();
                Assert.Contains(groups, group => group.Title == "Tools" &&
                                                 group.Items.Exists(item => item.ActionId == "Agents..."));
                Assert.Contains(groups, group => group.Title == "Window" &&
                                                 group.Items.Exists(item => item.ActionId == "Agents"));
            }
            finally
            {
                TopMenuAction.SetSpaceWork(null);
                DeleteTempProject(root);
            }
        }
    }
}
