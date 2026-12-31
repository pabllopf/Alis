using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Alis.App.Engine.Agent;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Extensions;
using Alis.Extension.Ai.Agent;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test.Agent
{
    /// <summary>
    ///     Tests for the Rider-style assistant session, agent manager, OpenAI-compatible runner,
    ///     editor automation tools and prompt-to-game scaffolding.
    /// </summary>
    public class AgentAssistantTests
    {
        /// <summary>
        /// Creates the temp project
        /// </summary>
        /// <returns>The root</returns>
        private static string CreateTempProject()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-assistant-test-" + Guid.NewGuid().ToString("N"));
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
        /// The stub http handler class
        /// </summary>
        /// <seealso cref="HttpMessageHandler"/>
        private sealed class StubHttpHandler : HttpMessageHandler
        {
            /// <summary>
            /// The http response message
            /// </summary>
            private readonly Queue<Func<HttpRequestMessage, HttpResponseMessage>> _responses =
                new Queue<Func<HttpRequestMessage, HttpResponseMessage>>();

            /// <summary>
            /// Gets the value of the request bodies
            /// </summary>
            public List<string> RequestBodies { get; } = new List<string>();

            /// <summary>
            /// Thens the response
            /// </summary>
            /// <param name="response">The response</param>
            /// <returns>The stub http handler</returns>
            public StubHttpHandler Then(Func<HttpRequestMessage, HttpResponseMessage> response)
            {
                _responses.Enqueue(response);
                return this;
            }

            /// <summary>
            /// Jsons the body
            /// </summary>
            /// <param name="body">The body</param>
            /// <param name="status">The status</param>
            /// <returns>The http response message</returns>
            public static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK)
            {
                return new HttpResponseMessage(status)
                {
                    Content = new StringContent(body, Encoding.UTF8, "application/json")
                };
            }

            /// <summary>
            /// Sends the request
            /// </summary>
            /// <param name="request">The request</param>
            /// <param name="cancellationToken">The cancellation token</param>
            /// <returns>The http response message</returns>
            protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                return Build(request);
            }

            /// <summary>
            /// Sends the request
            /// </summary>
            /// <param name="request">The request</param>
            /// <param name="cancellationToken">The cancellation token</param>
            /// <returns>A task containing the http response message</returns>
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                return Task.FromResult(Build(request));
            }

            /// <summary>
            /// Builds the request
            /// </summary>
            /// <param name="request">The request</param>
            /// <returns>The http response message</returns>
            private HttpResponseMessage Build(HttpRequestMessage request)
            {
                string body = request.Content != null
                    ? request.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                    : string.Empty;
                RequestBodies.Add(body);
                return _responses.Count > 0
                    ? _responses.Dequeue().Invoke(request)
                    : Json("{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\"ok\"}}]}");
            }
        }

        /// <summary>
        /// Tests that agent settings codec round trips assistant preferences and custom agents
        /// </summary>
        [Fact]
        public void AgentSettingsCodec_RoundTripsAssistantPreferencesAndCustomAgents()
        {
            AgentSettings settings = new AgentSettings
            {
                ApiKey = "secret-key",
                SelectedAgent = "Pixel Artist",
                Mode = "Plan",
                Agents = new List<AgentProfile>
                {
                    new AgentProfile
                    {
                        Id = "Pixel Artist",
                        Name = "Pixel Artist",
                        Description = "Generates sprites and palette guidance.",
                        SystemPrompt = "Use consistent palettes.",
                        Mode = "build"
                    }
                }
            };
            string json = AgentSettingsCodec.Serialize(settings);
            Assert.True(AgentSettingsCodec.TryDeserialize(json, out AgentSettings loaded, out string error), error);
            Assert.Equal("secret-key", loaded.ApiKey);
            Assert.Equal("pixel-artist", loaded.SelectedAgent);
            Assert.Equal(AgentModes.Plan, loaded.Mode);
            Assert.Single(loaded.Agents);
            Assert.Equal("Pixel Artist", loaded.Agents[0].Name);
            Assert.False(loaded.Agents[0].BuiltIn);
            Assert.Contains("\"agents\"", json);
        }

        /// <summary>
        /// Tests that agent profiles merge defaults and manage custom agents
        /// </summary>
        [Fact]
        public void AgentProfiles_MergeDefaultsAndManageCustomAgents()
        {
            List<AgentProfile> defaults = AgentProfileCatalog.CreateDefaults();
            Assert.Contains(defaults, profile => profile.Id == AgentProfileCatalog.AssistantId);
            Assert.Contains(defaults, profile => profile.Id == AgentProfileCatalog.GameDesignerId);
            Assert.Contains(defaults, profile => profile.Id == AgentProfileCatalog.GameplayProgrammerId);
            Assert.Contains(defaults, profile => profile.Id == AgentProfileCatalog.WorldBuilderId);
            Assert.Contains(defaults, profile => profile.Id == AgentProfileCatalog.QaPlaytesterId);
            Assert.All(defaults, profile => Assert.True(profile.BuiltIn));
            List<AgentProfile> merged = AgentProfileCatalog.Merge(new[]
            {
                new AgentProfile {Id = "assistant", Name = "Hijack"},
                new AgentProfile {Id = "extra", Name = "Extra"}
            });
            Assert.Equal("Assistant", merged[0].Name);
            Assert.Contains(merged, profile => profile.Id == "extra");

            AgentSession session = new AgentSession();
            session.Configure(null, AgentProfileCatalog.GameDesignerId, AgentModes.Plan);
            Assert.Equal(AgentProfileCatalog.GameDesignerId, session.ActiveAgentId);
            Assert.Equal(AgentModes.Plan, session.Mode);

            AgentProfile custom = new AgentProfile
            {
                Id = "Level Critic",
                Name = "Level Critic",
                Description = "Reviews level readability.",
                SystemPrompt = "Review levels clearly.",
                Mode = "ask"
            };
            Assert.True(session.AddOrUpdateAgent(custom, out string error), error);
            Assert.Equal("level-critic", session.ActiveAgentId);
            Assert.Equal("level-critic", session.GetActiveAgent().Id);
            Assert.Single(session.GetCustomAgents());

            Assert.False(session.AddOrUpdateAgent(new AgentProfile {Id = "assistant", Name = "Override"}, out error));
            Assert.Contains("Built-in", error, StringComparison.OrdinalIgnoreCase);
            Assert.False(session.RemoveAgent("assistant", out error));
            Assert.True(session.RemoveAgent("level-critic", out error), error);
            Assert.Equal(AgentProfileCatalog.AssistantId, session.ActiveAgentId);
            Assert.Equal(6, AgentPromptLibrary.CreateQuickPrompts().Count);
        }

        /// <summary>
        /// Tests that agent session tracks task lifecycle and builds system prompt
        /// </summary>
        [Fact]
        public void AgentSession_TracksTaskLifecycleAndBuildsSystemPrompt()
        {
            AgentSession session = new AgentSession();
            session.Configure(null, AgentProfileCatalog.GameplayProgrammerId, AgentModes.Build);
            Assert.False(session.BeginTask("   ", null));
            Assert.True(session.BeginTask("Create a platformer", null));
            Assert.True(session.IsRunning);
            Assert.False(session.BeginTask("Second task", null));
            Assert.Equal(AgentTaskState.Running, session.State);
            Assert.Equal(1, session.GetMessages().Count);
            Assert.Equal(AgentMessageKind.User, session.GetMessages()[0].Kind);

            session.RecordToolCall("create_game_from_prompt", "{\"success\":true}", false);
            session.AppendAssistantMessage("Created the platformer.");
            session.CompleteTask("Task completed.");
            Assert.False(session.IsRunning);
            Assert.Equal(AgentTaskState.Completed, session.State);
            Assert.Equal(3, session.GetMessages().Count);
            Assert.Equal(AgentMessageKind.Tool, session.GetMessages()[1].Kind);
            Assert.Equal("create_game_from_prompt", session.GetMessages()[1].ToolName);

            string prompt = session.BuildSystemPrompt("/tmp/game-project", "http://127.0.0.1:43710/mcp");
            Assert.Contains("Gameplay Programmer", prompt);
            Assert.Contains("Mode: Build", prompt);
            Assert.Contains("/tmp/game-project", prompt);
            Assert.Contains("create_game_from_prompt", prompt);
            Assert.Contains("move_window", prompt);
            Assert.Contains("http://127.0.0.1:43710/mcp", prompt);

            Assert.True(session.ClearMessages());
            Assert.Empty(session.GetMessages());
            Assert.True(session.BeginTask("Ask a question", null));
            session.FailTask("Provider error");
            Assert.Equal(AgentTaskState.Failed, session.State);
            Assert.Contains("Provider error", session.LastError);
            Assert.Equal(AgentMessageKind.Error, session.GetMessages()[1].Kind);
            session.CancelTask("No longer needed");
            Assert.Equal(AgentTaskState.Failed, session.State);
            Assert.True(session.BeginTask("Cancel me", null));
            session.CancelTask("Cancelled");
            Assert.Equal(AgentTaskState.Cancelled, session.State);
        }

        /// <summary>
        /// Tests that open ai runner executes tool calls and returns final response
        /// </summary>
        [Fact]
        public void OpenAiRunner_ExecutesToolCallsAndReturnsFinalResponse()
        {
            StubHttpHandler handler = new StubHttpHandler();
            handler.Then(_ => StubHttpHandler.Json(
                "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":null,\"tool_calls\":[" +
                "{\"id\":\"call_1\",\"type\":\"function\",\"function\":{\"name\":\"alis_echo\",\"arguments\":\"{\\\"text\\\":\\\"hello\\\"}\"}}]}}]}"));
            handler.Then(_ => StubHttpHandler.Json(
                "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\"Finished after echo.\"}}]}"));

            McpToolRegistry registry = new McpToolRegistry();
            registry.Register("echo", "Echoes text.",
                """{"type":"object","properties":{"text":{"type":"string"}},"required":["text"]}""",
                arguments => McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["echo"] = AgentJson.GetString(arguments, "text", string.Empty)
                }));
            List<AgentToolInvocation> invocations = new List<AgentToolInvocation>();
            List<AgentChatMessage> history = new List<AgentChatMessage>
            {
                AgentChatMessage.Create(AgentMessageKind.User, "Say hello", "assistant")
            };
            AgentSettings settings = new AgentSettings
            {
                Provider = "openai-compatible",
                BaseUrl = new Uri("http://127.0.0.1:8080/v1"),
                Model = "test-model",
                ApiKey = "token-123"
            };
            using OpenAiCompatibleAgentRunner runner = new OpenAiCompatibleAgentRunner(settings, handler);
            Assert.Equal("http://127.0.0.1:8080/v1/chat/completions", runner.EndpointUrl.OriginalString);
            AgentRunResult result = runner.Run("System prompt", history, registry, invocations.Add, CancellationToken.None);
            Assert.True(result.Success, result.Error);
            Assert.Equal("Finished after echo.", result.Content);
            Assert.Equal(1, result.ToolCalls);
            Assert.Single(invocations);
            Assert.Equal("echo", invocations[0].ToolName);
            Assert.False(invocations[0].IsError);
            Assert.Contains("hello", invocations[0].ResultText);
            Assert.Equal(2, handler.RequestBodies.Count);

            Dictionary<string, object> firstRequest = AgentJson.AsObject(AgentJson.ParseOrNull(handler.RequestBodies[0]));
            Assert.Equal("test-model", AgentJson.GetString(firstRequest, "model", string.Empty));
            List<object> tools = AgentJson.GetArray(firstRequest, "tools");
            Assert.Single(tools);
            Dictionary<string, object> function = AgentJson.GetObject(AgentJson.AsObject(tools[0]), "function");
            Assert.Equal("echo", AgentJson.GetString(function, "name", string.Empty));
            Dictionary<string, object> secondRequest = AgentJson.AsObject(AgentJson.ParseOrNull(handler.RequestBodies[1]));
            List<object> messages = AgentJson.GetArray(secondRequest, "messages");
            Assert.Contains(messages, item =>
                string.Equals(AgentJson.GetString(AgentJson.AsObject(item), "role", string.Empty), "tool", StringComparison.Ordinal));
        }

        /// <summary>
        /// Tests that open ai runner reports provider errors
        /// </summary>
        [Fact]
        public void OpenAiRunner_ReportsProviderErrors()
        {
            StubHttpHandler handler = new StubHttpHandler();
            handler.Then(_ => StubHttpHandler.Json("{\"error\":\"invalid model\"}", HttpStatusCode.BadRequest));
            using OpenAiCompatibleAgentRunner runner = new OpenAiCompatibleAgentRunner(new AgentSettings(), handler);
            AgentRunResult result = runner.Run("System", new List<AgentChatMessage>(), new McpToolRegistry(), null,
                CancellationToken.None);
            Assert.False(result.Success);
            Assert.Contains("400", result.Error);
            Assert.Contains("invalid model", result.Error);
        }

        /// <summary>
        /// Tests that editor automation controls windows layout menu and play state
        /// </summary>
        [Fact]
        public void EditorAutomation_ControlsWindowsLayoutMenuAndPlayState()
        {
            string root = CreateTempProject();
            SpaceWork spaceWork = null;
            try
            {
                spaceWork = new SpaceWork
                {
                    Project = new Project("Automation", root, "Local", "now", "1.0.0")
                };
                TestEditorScenes.LoadSampleScene(spaceWork.Editor);
                EditorAutomationController automation = new EditorAutomationController(spaceWork);
                Dictionary<string, object> windows = automation.ListWindows();
                List<object> list = AgentJson.GetArray(windows, "windows");
                Assert.Equal(20, list.Count);
                Assert.Contains(AgentJson.GetArray(windows, "leftSidebar"),
                    item => item as string == "Console");
                Assert.Contains(AgentJson.GetArray(windows, "rightSidebar"),
                    item => item as string == "Agents");

                Assert.True(automation.HideWindow("console", out string error), error);
                Assert.False(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Console));
                Assert.True(automation.ToggleWindow("console", out string state), state);
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Console));
                Assert.True(automation.ShowWindow("scene", out error), error);
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Scene));

                Assert.True(automation.MoveWindow("Agents", "left", "bottom", -1, "Console", true, false, out error), error);
                Assert.Equal(EditorToolWindowSidebar.Left, spaceWork.ToolWindows.GetSidebar(EditorToolWindowId.Agents));
                Assert.Equal(EditorToolWindowSection.Bottom,
                    spaceWork.ToolWindows.GetSidebarSection(EditorToolWindowId.Agents));
                Assert.True(automation.MoveWindow("Settings", "right", "top", 0, string.Empty, false, false, out error), error);
                Assert.Equal(EditorToolWindowId.Settings,
                    spaceWork.ToolWindows.GetSidebarItems(EditorToolWindowSidebar.Right)[0]);
                Assert.True(automation.MoveWindow("Extensions", "left", "top", -1, string.Empty, false, true, out error), error);
                Assert.Equal(EditorToolWindowId.Extensions,
                    spaceWork.ToolWindows.GetSidebarItems(EditorToolWindowSidebar.Left)[0]);

                Assert.False(automation.MoveWindow("missing-window", "left", "", -1, string.Empty, false, false, out string moveError));
                Assert.Contains("Unknown window", moveError);
                Assert.False(automation.MoveWindow("Console", "middle", "", -1, string.Empty, false, false, out string sideError));
                Assert.Contains("Sidebar", sideError);

                Assert.True(automation.ExecuteMenuAction("Console", out error), error);
                Assert.False(automation.ExecuteMenuAction("Not A Real Action", out string actionError));
                Assert.Contains("Unknown menu action", actionError);
                Assert.False(automation.ExecuteMenuAction("Quit Alis", out string quitError));
                Assert.Contains("quit", quitError, StringComparison.OrdinalIgnoreCase);

                Assert.True(automation.SetPlayState("play", out error), error);
                Assert.True(spaceWork.Editor.IsPlaying);
                Assert.True(automation.SetPlayState("pause", out error), error);
                Assert.True(spaceWork.Editor.IsPaused);
                Assert.True(automation.SetPlayState("stop", out error), error);
                Assert.False(spaceWork.Editor.IsPlaying);

                automation.HideWindow("Preview", out _);
                automation.HideWindow("VideoPlayer", out _);
                automation.ShowAllWindows();
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Preview));
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.VideoPlayer));
                automation.ResetLayout();
                Assert.True(spaceWork.ToolWindows.ConsumeResetLayoutRequest());
                Assert.Equal(EditorToolWindowId.Export,
                    spaceWork.ToolWindows.GetSidebarItems(EditorToolWindowSidebar.Left)[^1]);
                Assert.True(automation.ApplyLayoutPreset("game-dev", out error), error);
                Assert.Equal(EditorToolWindowId.Scene,
                    spaceWork.ToolWindows.GetSidebarItems(EditorToolWindowSidebar.Right, EditorToolWindowSection.Top)[0]);
                Assert.Equal(EditorToolWindowId.Console,
                    spaceWork.ToolWindows.GetSidebarItems(EditorToolWindowSidebar.Left, EditorToolWindowSection.Bottom)[0]);
                Assert.Equal(EditorToolWindowId.Agents,
                    spaceWork.ToolWindows.GetSidebarItems(EditorToolWindowSidebar.Right, EditorToolWindowSection.Top)[3]);
                Assert.False(automation.ApplyLayoutPreset("unknown", out string presetError));
                Assert.Contains("preset", presetError, StringComparison.OrdinalIgnoreCase);

                Dictionary<string, object> editorState = automation.GetEditorState();
                Assert.Equal(root, AgentJson.GetString(editorState, "projectPath", string.Empty));
                Assert.True(AgentJson.GetInt(editorState, "objectCount", 0) > 0);
                automation.Dispose();
            }
            finally
            {
                spaceWork?.AgentRuntime?.Dispose();
                DeleteTempProject(root);
            }
        }

        /// <summary>
        /// Tests that game prompt scaffolder detects genres and creates playable projects
        /// </summary>
        [Fact]
        public void GamePromptScaffolder_DetectsGenresAndCreatesPlayableProjects()
        {
            Assert.Equal(GamePromptGenre.Platformer,
                GamePromptScaffolder.DetectGenre("Create a mario style platformer with jumping"));
            Assert.Equal(GamePromptGenre.Runner,
                GamePromptScaffolder.DetectGenre("Create an endless runner with dino obstacles"));
            Assert.Equal(GamePromptGenre.ArenaShooter,
                GamePromptScaffolder.DetectGenre("Create a top-down arena shooter with waves"));
            Assert.Equal(GamePromptGenre.Pong,
                GamePromptScaffolder.DetectGenre("Create a paddle and ball pong game"));
            Assert.Equal(GamePromptGenre.TopDown,
                GamePromptScaffolder.DetectGenre("Create a puzzle game about collecting stars"));

            foreach (GamePromptGenre genre in Enum.GetValues(typeof(GamePromptGenre)))
            {
                SceneDocument scene = GamePromptScaffolder.BuildScene("Test " + genre, "prompt", genre);
                SceneValidationResult validation = SceneValidator.Validate(scene);
                Assert.True(validation.IsValid);
                SceneObject player = scene.Objects.Find(item => item.Name == "Player");
                Assert.NotNull(player);
                Assert.Contains(player.Behaviors, behavior => behavior.Kind == SceneBehaviorKind.PlayerController);
                Assert.NotNull(scene.Objects.Find(item => item.Name == "Goal"));
                Assert.NotNull(scene.Objects.Find(item => item.Name == "Title"));
                Assert.NotNull(scene.Objects.Find(item => item.Name == "How To Play"));
                Assert.NotNull(scene.Camera);
                Assert.Equal(player.Id, scene.Camera.FollowObjectId);
            }

            string root = CreateTempProject();
            try
            {
                GameScaffoldResult result = GamePromptScaffolder.Create(root,
                    "Create a complete 2D platformer with coins, enemies and a goal", "Coin Quest");
                Assert.True(result.Success, result.Error);
                Assert.Equal("Coin Quest", result.SceneName);
                Assert.Equal("platformer", result.Genre);
                Assert.Equal("Assets/Scenes/Coin Quest.scene.json", result.ScenePath);
                Assert.Equal("Assets/Scripts/CoinQuestGame.cs", result.ScriptPath);
                Assert.True(File.Exists(Path.Combine(root, "Assets", "Scenes", "Coin Quest.scene.json")));
                Assert.True(File.Exists(Path.Combine(root, "Assets", "Scripts", "CoinQuestGame.cs")));
                Assert.True(result.ObjectCount >= 12);
                string script = File.ReadAllText(Path.Combine(root, "Assets", "Scripts", "CoinQuestGame.cs"));
                Assert.Contains("class CoinQuestGame", script);
                Assert.Contains("Genre = \"platformer\"", script);
                Assert.Contains("TargetScore = 5", script);
                Assert.False(GamePromptScaffolder.Create(root, "   ").Success);
            }
            finally
            {
                DeleteTempProject(root);
            }
        }

        /// <summary>
        /// Tests that mcp provider exposes and executes editor and game tools
        /// </summary>
        [Fact]
        public void McpProvider_ExposesAndExecutesEditorAndGameTools()
        {
            string root = CreateTempProject();
            SpaceWork spaceWork = null;
            try
            {
                spaceWork = new SpaceWork
                {
                    Project = new Project("MCP Automation", root, "Local", "now", "1.0.0")
                };
                EditorAutomationController automation = new EditorAutomationController(spaceWork);
                AlisMcpToolProvider provider = new AlisMcpToolProvider(root, new AgentSettings(), null, automation);
                McpToolRegistry registry = provider.CreateRegistry();

                Dictionary<string, object> windows = CallTool(registry, "list_windows");
                Assert.Equal(20, AgentJson.GetArray(windows, "windows").Count);
                CallTool(registry, "hide_window", new Dictionary<string, object> {["id"] = "preview"});
                Assert.False(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Preview));
                CallTool(registry, "show_window", new Dictionary<string, object> {["id"] = "preview"});
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Preview));
                CallTool(registry, "focus_window", new Dictionary<string, object> {["id"] = "console"});
                Dictionary<string, object> moved = CallTool(registry, "move_window", new Dictionary<string, object>
                {
                    ["id"] = "console",
                    ["side"] = "right",
                    ["section"] = "bottom"
                });
                Assert.Equal("Right", AgentJson.GetString(moved, "sidebar", string.Empty));
                Assert.Equal("Bottom", AgentJson.GetString(moved, "section", string.Empty));
                Dictionary<string, object> hidden = CallTool(registry, "set_window_visibility",
                    new Dictionary<string, object> {["id"] = "console", ["visible"] = false});
                Assert.False(AgentJson.GetBool(hidden, "visible", true));
                CallTool(registry, "show_all_windows");
                Dictionary<string, object> toggled = CallTool(registry, "toggle_window",
                    new Dictionary<string, object> {["id"] = "metrics"});
                Assert.Equal("Right", AgentJson.GetString(toggled, "sidebar", string.Empty));
                CallTool(registry, "reset_layout");
                Assert.True(spaceWork.ToolWindows.ConsumeResetLayoutRequest());
                Dictionary<string, object> preset = CallTool(registry, "apply_layout_preset",
                    new Dictionary<string, object> {["preset"] = "game-dev"});
                Assert.Equal("game-dev", AgentJson.GetString(preset, "preset", string.Empty));
                Assert.Equal(EditorToolWindowId.Scene,
                    spaceWork.ToolWindows.GetSidebarItems(EditorToolWindowSidebar.Right, EditorToolWindowSection.Top)[0]);

                Dictionary<string, object> menu = CallTool(registry, "execute_menu_action",
                    new Dictionary<string, object> {["action"] = "Console"});
                Assert.Equal("Console", AgentJson.GetString(menu, "executed", string.Empty));
                Dictionary<string, object> play = CallTool(registry, "set_play_state",
                    new Dictionary<string, object> {["state"] = "play"});
                Assert.True(AgentJson.GetBool(AgentJson.GetObject(play, "editor"), "isPlaying", false));
                CallTool(registry, "set_play_state", new Dictionary<string, object> {["state"] = "stop"});

                Dictionary<string, object> game = CallTool(registry, "create_game_from_prompt",
                    new Dictionary<string, object>
                    {
                        ["prompt"] = "Create a complete top-down arena shooter with waves and stars",
                        ["name"] = "Agent Arena"
                    });
                Assert.True(AgentJson.GetBool(game, "success", false));
                Assert.Equal("arena-shooter", AgentJson.GetString(game, "genre", string.Empty));
                Assert.True(AgentJson.GetBool(game, "openedInEditor", false));
                Assert.Equal("Agent Arena", spaceWork.Editor.Scene.Name);
                Assert.Contains("Scene", spaceWork.Editor.StatusMessage.Replace("Loaded", string.Empty));
                string sceneJson = File.ReadAllText(Path.Combine(root, "Assets", "Scenes", "Agent Arena.scene.json"));
                Assert.Contains("Agent Arena", sceneJson);
                Assert.True(File.Exists(Path.Combine(root, "Assets", "Scripts", "AgentArenaGame.cs")));

                Dictionary<string, object> state = CallTool(registry, "get_editor_state");
                Assert.Equal("Agent Arena", AgentJson.GetString(state, "sceneName", string.Empty));
                CallTool(registry, "save_scene");
                Dictionary<string, object> opened = CallTool(registry, "open_scene",
                    new Dictionary<string, object> {["name"] = "Agent Arena"});
                Assert.Equal("Agent Arena", AgentJson.GetString(opened, "opened", string.Empty));

                AgentSettings readOnly = new AgentSettings {AllowFileWrites = false};
                AlisMcpToolProvider blockedProvider = new AlisMcpToolProvider(root, readOnly, null, automation);
                McpToolRegistry blockedRegistry = blockedProvider.CreateRegistry();
                Assert.True(blockedRegistry.Call("create_game_from_prompt", new Dictionary<string, object>
                {
                    ["prompt"] = "Create a platformer"
                }).IsError);

                AlisMcpToolProvider headless = new AlisMcpToolProvider(root, new AgentSettings());
                Assert.True(headless.CreateRegistry().Call("list_windows", new Dictionary<string, object>()).IsError);
                Dictionary<string, object> headlessGame = CallTool(headless.CreateRegistry(), "create_game_from_prompt",
                    new Dictionary<string, object>
                    {
                        ["prompt"] = "Create a pong game",
                        ["name"] = "Headless Pong"
                    });
                Assert.False(AgentJson.GetBool(headlessGame, "openedInEditor", true));
                Assert.True(File.Exists(Path.Combine(root, "Assets", "Scenes", "Headless Pong.scene.json")));
                automation.Dispose();
            }
            finally
            {
                spaceWork?.AgentRuntime?.Dispose();
                DeleteTempProject(root);
            }
        }

        /// <summary>
        /// Tests that agent runtime run task drives editor through mcp tools
        /// </summary>
        [Fact]
        public void AgentRuntime_RunTaskDrivesEditorThroughMcpTools()
        {
            string root = CreateTempProject();
            SpaceWork spaceWork = null;
            try
            {
                Assert.True(ProjectExtensionStore.Save(root, CreateAiEnabledExtensions(), out string extError), extError);
                AgentSettings settings = new AgentSettings
                {
                    AutoStartServer = false,
                    EnableMcpServer = false,
                    Provider = "openai-compatible",
                    BaseUrl = new Uri("http://127.0.0.1:9999/v1"),
                    Model = "local-coder"
                };
                Assert.True(AgentProjectSettingsStore.Save(root, settings, out string saveError), saveError);
                spaceWork = new SpaceWork
                {
                    Project = new Project("Assistant Runtime", root, "Local", "now", "1.0.0")
                };
                spaceWork.AgentRuntime.Reload();
                StubHttpHandler handler = new StubHttpHandler();
                handler.Then(_ => StubHttpHandler.Json(
                    "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":null,\"tool_calls\":[" +
                    "{\"id\":\"call_move\",\"type\":\"function\",\"function\":{\"name\":\"move_window\",\"arguments\":\"{\\\"id\\\":\\\"Console\\\",\\\"side\\\":\\\"right\\\",\\\"section\\\":\\\"bottom\\\"}\"}}," +
                    "{\"id\":\"call_show\",\"type\":\"function\",\"function\":{\"name\":\"show_window\",\"arguments\":\"{\\\"id\\\":\\\"Game\\\"}\"}}]}}]}"));
                handler.Then(_ => StubHttpHandler.Json(
                    "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\"Moved the Console window and opened Game.\"}}]}"));
                spaceWork.AgentRuntime.RunnerFactory = snapshot => new OpenAiCompatibleAgentRunner(snapshot, handler);

                Assert.True(spaceWork.AgentRuntime.RunTask("Arrange the editor and show the game view", out string error), error);
                DateTime deadline = DateTime.UtcNow.AddSeconds(5);
                while (spaceWork.AgentRuntime.IsTaskRunning && DateTime.UtcNow < deadline)
                {
                    Thread.Sleep(10);
                }

                Assert.False(spaceWork.AgentRuntime.IsTaskRunning);
                AgentSession session = spaceWork.AgentRuntime.Session;
                Assert.Equal(AgentTaskState.Completed, session.State);
                Assert.Equal(EditorToolWindowSidebar.Right, spaceWork.ToolWindows.GetSidebar(EditorToolWindowId.Console));
                Assert.Equal(EditorToolWindowSection.Bottom,
                    spaceWork.ToolWindows.GetSidebarSection(EditorToolWindowId.Console));
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Game));
                List<AgentChatMessage> messages = session.GetMessages();
                Assert.Contains(messages, message => message.Kind == AgentMessageKind.User);
                Assert.Contains(messages, message => message.Kind == AgentMessageKind.Tool && message.ToolName == "move_window");
                Assert.Contains(messages, message => message.Kind == AgentMessageKind.Tool && message.ToolName == "show_window");
                Assert.Contains(messages, message => message.Kind == AgentMessageKind.Assistant &&
                                                      message.Content.Contains("Moved the Console", StringComparison.Ordinal));
                Assert.Contains("2 tool call", session.StatusMessage);
                Assert.Equal(2, handler.RequestBodies.Count);

                Assert.True(spaceWork.AgentRuntime.ScaffoldGameFromPrompt("Pong", out string scaffoldError), scaffoldError);
                Assert.True(File.Exists(Path.Combine(root, "Assets", "Scenes", "Pong.scene.json")));
                Assert.True(File.Exists(Path.Combine(root, "Assets", "Scripts", "PongGame.cs")));
                Assert.Contains(session.GetMessages(), message => message.Kind == AgentMessageKind.System &&
                                                                message.Content.Contains("Pong", StringComparison.Ordinal));
            }
            finally
            {
                spaceWork?.AgentRuntime?.Dispose();
                DeleteTempProject(root);
            }
        }

        /// <summary>
        /// Agentses the window assistant panel renders and handles prompt errors
        /// </summary>
        [NativeImGuiFact]
        public void AgentsWindow_AssistantPanelRendersAndHandlesPromptErrors()
        {
            string root = CreateTempProject();
            try
            {
                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                spaceWork.Project = new Project("Assistant UI", root, "Local", "now", "1.0.0");
                Assert.True(ProjectExtensionStore.Save(root, CreateAiEnabledExtensions(), out string error), error);
                AgentSettings settings = new AgentSettings {AutoStartServer = false, EnableMcpServer = false};
                Assert.True(AgentProjectSettingsStore.Save(root, settings, out error), error);
                spaceWork.AgentsWindow.Reload();
                ImDrawData drawData = session.RenderWindow(spaceWork.AgentsWindow.Render);
                Assert.True(drawData.Valid != 0);
                Assert.True(drawData.TotalVtxCount > 0);
                Assert.False(spaceWork.AgentsWindow.SubmitPrompt());
                Assert.True(spaceWork.AgentsWindow.AgentHasError);
                Assert.Contains("prompt", spaceWork.AgentsWindow.AgentFeedback, StringComparison.OrdinalIgnoreCase);
                Assert.True(spaceWork.AgentRuntime.SaveCustomAgent(new AgentProfile
                {
                    Id = "ui-tester",
                    Name = "UI Tester",
                    Mode = "ask",
                    SystemPrompt = "Test interfaces."
                }, out error), error);
                ImDrawData rerender = session.RenderWindow(spaceWork.AgentsWindow.Render);
                Assert.True(rerender.Valid != 0);
                Assert.Contains(spaceWork.AgentRuntime.Session.GetAgents(), agent => agent.Id == "ui-tester");
                spaceWork.AgentRuntime.Dispose();
            }
            finally
            {
                DeleteTempProject(root);
            }
        }
    }
}
