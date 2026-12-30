using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>Tests for JSON, settings, profiles, sessions, transcripts and OpenCode config.</summary>
    public class AgentCoreTests
    {
        /// <summary>
        /// Creates the temp directory
        /// </summary>
        /// <returns>The root</returns>
        private static string CreateTempDirectory()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-ai-ext-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return root;
        }

        /// <summary>
        /// Deletes the directory using the specified root
        /// </summary>
        /// <param name="root">The root</param>
        private static void DeleteDirectory(string root)
        {
            try
            {
                if (!string.IsNullOrEmpty(root) && Directory.Exists(root))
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
        /// Tests that json parses jsonc and round trips values
        /// </summary>
        [Fact]
        public void Json_ParsesJsoncAndRoundTripsValues()
        {
            string json = "{\n // comment\n \"name\": \"alis\", /* block */ \"items\": [1, -2.5, true, null, \"line\\n\"],\n}";
            Assert.True(AgentJson.TryParse(json, out object parsed, out string error), error);
            Dictionary<string, object> obj = AgentJson.AsObject(parsed);
            Assert.NotNull(obj);
            Assert.Equal("alis", AgentJson.GetString(obj, "name", string.Empty));
            List<object> items = AgentJson.GetArray(obj, "items");
            Assert.Equal(5, items.Count);
            Assert.Equal(1L, items[0]);
            Assert.Equal(-2.5d, items[1]);
            Assert.Equal(true, items[2]);
            Assert.Null(items[3]);
            Assert.Equal("line\n", items[4]);

            string serialized = AgentJson.Serialize(obj, true);
            Assert.True(AgentJson.TryParse(serialized, out object again, out error), error);
            Assert.Equal("alis", AgentJson.GetString(AgentJson.AsObject(again), "name", string.Empty));

            Dictionary<string, object> merged = AgentJson.MergeObjects(
                new Dictionary<string, object> {["a"] = 1, ["nested"] = new Dictionary<string, object> {["x"] = 1, ["y"] = 2}},
                new Dictionary<string, object> {["nested"] = new Dictionary<string, object> {["y"] = 3, ["z"] = 4}, ["b"] = 5});
            Assert.Equal(1, merged["a"]);
            Assert.Equal(5, merged["b"]);
            Dictionary<string, object> nested = AgentJson.GetObject(merged, "nested");
            Assert.Equal(1, nested["x"]);
            Assert.Equal(3, nested["y"]);
            Assert.Equal(4, nested["z"]);
            Assert.True(AgentJson.IsObject(merged));
            Assert.False(AgentJson.IsArray(merged));
            Assert.Null(AgentJson.ParseOrNull("{ broken"));
            Assert.False(AgentJson.TryParse("", out _, out _));
            Assert.False(AgentJson.TryParse("{\"a\":1} trailing", out _, out _));
            Assert.False(AgentJson.TryParse("{broken\"", out _, out _));
            Assert.False(AgentJson.TryParse("{\"a\": \"unterminated}", out _, out _));
            Assert.True(AgentJson.TryParse("{\"a\": [true, false, {\"b\": null}]}", out object complex, out _));
            Dictionary<string, object> complexObj = AgentJson.AsObject(complex);
            Assert.True(AgentJson.GetBool(complexObj, "missing", true));
            Assert.Equal(42, AgentJson.GetInt(new Dictionary<string, object> {["a"] = "42"}, "a", 0));
            Assert.Equal(7, AgentJson.GetInt(new Dictionary<string, object> {["a"] = 7.2d}, "a", 0));
            Assert.Equal(1, AgentJson.GetInt(new Dictionary<string, object> {["a"] = 1L}, "a", 0));
            Assert.Equal("true", AgentJson.GetString(new Dictionary<string, object> {["a"] = true}, "a"));
            Assert.Equal("12.5", AgentJson.GetString(new Dictionary<string, object> {["a"] = 12.5d}, "a"));
            object cloned = AgentJson.Clone(new List<object> {new Dictionary<string, object> {["x"] = 1}});
            Assert.NotSame(complex, cloned);
            Assert.Null(AgentJson.GetObject(null, "x"));
            Assert.Null(AgentJson.GetArray(null, "x"));
        }

        /// <summary>
        /// Tests that settings normalize and round trip
        /// </summary>
        [Fact]
        public void Settings_NormalizeAndRoundTrip()
        {
            AgentSettings settings = new AgentSettings
            {
                Host = " ",
                Port = 0,
                Provider = "lm-studio",
                BaseUrl = null,
                Model = " qwen2.5-coder:14b ",
                MaxFileBytes = 10,
                SelectedAgent = "Pixel Artist",
                Mode = "Plan",
                Agents = new List<AgentProfile>
                {
                    new AgentProfile {Id = "Pixel Artist", Name = "Pixel Artist", Mode = "ask"}
                }
            };
            settings.Normalize();
            Assert.Equal(1, settings.SchemaVersion);
            Assert.Equal("127.0.0.1", settings.Host);
            Assert.Equal(AgentSettings.DefaultPort, settings.Port);
            Assert.Equal("lmstudio", settings.Provider);
            Assert.Equal("http://127.0.0.1:1234/v1", settings.BaseUrl.OriginalString);
            Assert.Equal("qwen2.5-coder:14b", settings.Model);
            Assert.Equal(1024, settings.MaxFileBytes);
            Assert.Equal("pixel-artist", settings.SelectedAgent);
            Assert.Equal(AgentModes.Plan, settings.Mode);
            Assert.Equal("lmstudio/qwen2.5-coder:14b", settings.GetModelReference());
            Assert.Equal("lmstudio", settings.GetOpenCodeProviderId());
            Assert.Single(settings.Agents);
            Assert.False(settings.Agents[0].BuiltIn);

            string json = AgentSettingsCodec.Serialize(settings);
            Assert.True(AgentSettingsCodec.TryDeserialize(json, out AgentSettings loaded, out string error), error);
            Assert.Equal(settings.Port, loaded.Port);
            Assert.Equal(settings.Provider, loaded.Provider);
            Assert.Equal(settings.BaseUrl.OriginalString, loaded.BaseUrl.OriginalString);
            Assert.Equal(settings.Model, loaded.Model);
            Assert.Equal("pixel-artist", loaded.SelectedAgent);
            Assert.False(AgentSettingsCodec.TryDeserialize("{\"schemaVersion\":99}", out _, out _));
            Assert.False(AgentSettingsCodec.TryDeserialize("not json", out _, out _));
            Assert.False(AgentSettingsCodec.TryDeserialize("[]", out _, out _));

            settings.Provider = "custom";
            settings.BaseUrl = null;
            settings.Port = 70000;
            settings.MaxFileBytes = 100000000;
            settings.Normalize();
            Assert.Equal("openai-compatible", settings.Provider);
            Assert.Equal("http://127.0.0.1:8080/v1", settings.BaseUrl.OriginalString);
            Assert.Equal(AgentSettings.DefaultPort, settings.Port);
            Assert.Equal(64 * 1024 * 1024, settings.MaxFileBytes);
            Assert.Equal("openai-compatible", AgentSettings.NormalizeProvider("local"));
            Assert.Equal("ollama", AgentSettings.NormalizeProvider("unknown"));
            Assert.Equal("http://127.0.0.1:8000/v1", AgentSettings.GetDefaultBaseUrl("vllm").OriginalString);
            Assert.Equal("http://127.0.0.1:11434/v1", AgentSettings.GetDefaultBaseUrl("other").OriginalString);
            Assert.Equal("local", settings.GetOpenCodeProviderId());
            Assert.Equal(settings.Provider, settings.Clone().Provider);
        }

        /// <summary>
        /// Tests that model provider catalog describes presets and aliases
        /// </summary>
        [Fact]
        public void ModelProviderCatalog_DescribesPresetsAndAliases()
        {
            List<AgentModelProviderInfo> providers = AgentModelProviderCatalog.CreateDefaults();
            Assert.Equal(4, providers.Count);
            Assert.Contains(providers, provider => provider.Id == "ollama" && provider.SupportsToolCalling);
            Assert.Contains(providers, provider => provider.Id == "lmstudio" &&
                                                   provider.DefaultBaseUrl.OriginalString == "http://127.0.0.1:1234/v1");
            Assert.Contains(providers, provider => provider.Id == "vllm");
            Assert.Contains(providers, provider => provider.Id == "openai-compatible");
            Assert.Equal(4, AgentModelProviderCatalog.GetIds().Count);
            Assert.Equal("openai-compatible", AgentModelProviderCatalog.Find("custom").Id);
            Assert.Equal("lmstudio", AgentModelProviderCatalog.Find("lm-studio").Id);
            Assert.Equal("ollama", AgentModelProviderCatalog.Find("missing").Id);
            AgentModelProviderInfo provider = AgentModelProviderCatalog.Find("ollama");
            provider.DisplayName = "changed";
            Assert.Equal("Ollama", AgentModelProviderCatalog.Find("ollama").DisplayName);
        }

        /// <summary>
        /// Tests that profiles merge defaults sanitize and normalize
        /// </summary>
        [Fact]
        public void Profiles_MergeDefaultsSanitizeAndNormalize()
        {
            List<AgentProfile> defaults = AgentProfileCatalog.CreateDefaults();
            Assert.Equal(5, defaults.Count);
            Assert.All(defaults, profile => Assert.True(profile.BuiltIn));
            Assert.Contains(defaults, profile => profile.Id == AgentProfileCatalog.AssistantId);
            Assert.Contains(defaults, profile => profile.Id == AgentProfileCatalog.GameDesignerId);
            Assert.Contains(defaults, profile => profile.Id == AgentProfileCatalog.GameplayProgrammerId);
            Assert.Contains(defaults, profile => profile.Id == AgentProfileCatalog.WorldBuilderId);
            Assert.Contains(defaults, profile => profile.Id == AgentProfileCatalog.QaPlaytesterId);
            Assert.All(defaults, profile => Assert.False(string.IsNullOrWhiteSpace(profile.SystemPrompt)));

            List<AgentProfile> merged = AgentProfileCatalog.Merge(new[]
            {
                null,
                new AgentProfile {Id = "assistant", Name = "Hijack"},
                new AgentProfile {Id = "Extra Role", Name = "Extra", Mode = "invalid"}
            });
            Assert.Equal("Assistant", merged[0].Name);
            AgentProfile extra = Assert.Single(merged, profile => profile.Id == "extra-role");
            Assert.Equal(AgentModes.Build, extra.Mode);

            Assert.Equal("assistant", AgentProfile.NormalizeId(" "));
            Assert.Equal("pixel-artist", AgentProfile.NormalizeId("Pixel.Artist"));
            Assert.Equal("pixel-artist-2", AgentProfile.NormalizeId("Pixel  Artist 2"));
            Assert.Equal("assistant", AgentProfileCatalog.Find(null, "missing").Id);
            AgentProfile normalized = new AgentProfile {Id = "", Name = " ", Mode = "unknown"};
            normalized.Normalize();
            Assert.Equal("assistant", normalized.Id);
            Assert.Equal("assistant", normalized.Name);
            Assert.Equal(AgentModes.Build, normalized.Mode);
            AgentProfile fromJson = AgentProfile.FromJson(new Dictionary<string, object>
            {
                ["id"] = "Custom", ["name"] = "Custom", ["mode"] = "plan", ["builtIn"] = true
            });
            Assert.Equal("custom", fromJson.Id);
            Assert.True(fromJson.BuiltIn);
            Assert.Equal("custom", AgentJson.GetString(fromJson.ToJson(), "id"));

            List<AgentProfile> custom = new List<AgentProfile>
            {
                new AgentProfile {Id = "one", Name = "One", BuiltIn = true},
                new AgentProfile {Id = "one", Name = "Duplicate"},
                new AgentProfile {Id = "two", Name = "Two"}
            };
            List<AgentProfile> sanitized = AgentProfileCatalog.SanitizeCustom(custom);
            Assert.Equal(2, sanitized.Count);
            Assert.All(sanitized, profile => Assert.False(profile.BuiltIn));
            Assert.Empty(AgentProfileCatalog.SanitizeCustom(null));
        }

        /// <summary>
        /// Tests that modes and prompt library provide defaults
        /// </summary>
        [Fact]
        public void ModesAndPromptLibrary_ProvideDefaults()
        {
            Assert.Equal(AgentModes.Build, AgentModes.Normalize("unknown"));
            Assert.Equal(AgentModes.Ask, AgentModes.Normalize(" ASK "));
            Assert.Equal("Ask", AgentModes.GetLabel("ask"));
            Assert.Equal("Plan", AgentModes.GetLabel("plan"));
            Assert.Equal("Build", AgentModes.GetLabel("other"));
            Assert.Equal(3, AgentModes.All.Length);

            List<AgentQuickPrompt> prompts = AgentPromptLibrary.CreateQuickPrompts();
            Assert.Equal(6, prompts.Count);
            Assert.All(prompts, prompt =>
            {
                Assert.False(string.IsNullOrWhiteSpace(prompt.Title));
                Assert.False(string.IsNullOrWhiteSpace(prompt.Prompt));
            });
        }

        /// <summary>
        /// Tests that session manages agents modes and transcript
        /// </summary>
        [Fact]
        public void Session_ManagesAgentsModesAndTranscript()
        {
            AgentSession session = new AgentSession();
            session.Configure(null, AgentProfileCatalog.GameDesignerId, AgentModes.Plan);
            Assert.Equal(AgentProfileCatalog.GameDesignerId, session.ActiveAgentId);
            Assert.Equal(AgentModes.Plan, session.Mode);
            Assert.False(session.SelectAgent("missing"));
            Assert.True(session.SelectAgent(AgentProfileCatalog.WorldBuilderId));
            session.SetMode("ask");
            Assert.Equal(AgentModes.Ask, session.Mode);
            Assert.Equal(5, session.GetAgents().Count);

            AgentProfile custom = new AgentProfile
            {
                Id = "Level Critic",
                Name = "Level Critic",
                Description = "Reviews levels.",
                SystemPrompt = "Review levels clearly.",
                Mode = "ask"
            };
            Assert.True(session.AddOrUpdateAgent(custom, out string error), error);
            Assert.Equal("level-critic", session.ActiveAgentId);
            Assert.Equal("Reviews levels.", session.GetActiveAgent().Description);
            Assert.Single(session.GetCustomAgents());
            Assert.False(session.AddOrUpdateAgent(null, out error));
            Assert.False(session.AddOrUpdateAgent(new AgentProfile {Id = "assistant", Name = "Override"}, out error));
            Assert.Contains("Built-in", error, StringComparison.OrdinalIgnoreCase);

            custom.Description = "Updated description";
            Assert.True(session.AddOrUpdateAgent(custom, out error), error);
            Assert.Equal("Updated description", session.GetActiveAgent().Description);
            Assert.False(session.RemoveAgent("assistant", out error));
            Assert.False(session.RemoveAgent("missing", out error));
            Assert.True(session.RemoveAgent("level-critic", out error), error);
            Assert.Equal(AgentProfileCatalog.AssistantId, session.ActiveAgentId);

            Assert.True(session.BeginTask("Explain the scene", null));
            session.RecordToolCall("scene_summary", "{\"ok\":true}", false);
            session.AppendAssistantMessage("It has one player.");
            session.CompleteTask();
            string transcript = session.ExportTranscript();
            Assert.Contains("\"kind\": \"tool\"", transcript);
            Assert.Contains("scene_summary", transcript);

            AgentSession restored = new AgentSession();
            Assert.True(restored.ImportTranscript(transcript, out error), error);
            Assert.Equal(3, restored.GetMessages().Count);
            Assert.Equal(AgentMessageKind.Tool, restored.GetMessages()[1].Kind);
            Assert.Equal("scene_summary", restored.GetMessages()[1].ToolName);
            Assert.False(restored.ImportTranscript("{}", out error));
            Assert.True(restored.ClearMessages());
            Assert.Empty(restored.GetMessages());

            string root = CreateTempDirectory();
            try
            {
                string path = Path.Combine(root, "chat", "transcript.json");
                Assert.True(session.SaveTranscript(path, out error), error);
                Assert.True(File.Exists(path));
                AgentSession loaded = new AgentSession();
                Assert.True(loaded.LoadTranscript(path, out error), error);
                Assert.Equal(3, loaded.GetMessages().Count);
                Assert.False(loaded.LoadTranscript(Path.Combine(root, "missing.json"), out error));
                Assert.Contains("not found", error, StringComparison.OrdinalIgnoreCase);
                Assert.False(session.SaveTranscript("", out error));
                Assert.False(session.LoadTranscript("", out error));
            }
            finally
            {
                DeleteDirectory(root);
            }
        }

        /// <summary>
        /// Tests that session tracks task lifecycle cancel and system prompt
        /// </summary>
        [Fact]
        public void Session_TracksTaskLifecycleCancelAndSystemPrompt()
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
            Assert.False(session.ClearMessages());

            session.RecordToolCall("create_game_from_prompt", "{\"success\":true}", false);
            session.AppendAssistantMessage("Created the platformer.");
            session.AppendSystemMessage("Note.");
            session.CompleteTask("Task completed.");
            Assert.False(session.IsRunning);
            Assert.Equal(AgentTaskState.Completed, session.State);
            Assert.Equal("Task completed.", session.StatusMessage);
            Assert.Equal(4, session.GetMessages().Count);

            string prompt = session.BuildSystemPrompt("/tmp/game-project", "http://127.0.0.1:43710/mcp");
            Assert.Contains("Gameplay Programmer", prompt);
            Assert.Contains("Mode: Build", prompt);
            Assert.Contains("/tmp/game-project", prompt);
            Assert.Contains("create_game_from_prompt", prompt);
            Assert.Contains("move_window", prompt);
            Assert.Contains("http://127.0.0.1:43710/mcp", prompt);
            Assert.Contains("Role instructions:", prompt);

            session.SetMode(AgentModes.Ask);
            Assert.Contains("Ask mode", session.BuildSystemPrompt(""));
            session.SetMode(AgentModes.Plan);
            Assert.Contains("Plan mode", session.BuildSystemPrompt(""));

            Assert.True(session.BeginTask("Ask a question", AgentProfileCatalog.QaPlaytesterId));
            Assert.False(session.ImportTranscript("[]", out string runningError));
            Assert.Contains("running", runningError, StringComparison.OrdinalIgnoreCase);
            session.FailTask("");
            Assert.Equal(AgentTaskState.Failed, session.State);
            Assert.Equal("Task failed.", session.LastError);
            Assert.Equal(AgentMessageKind.Error, session.GetMessages()[^1].Kind);
            session.CancelTask();
            Assert.Equal(AgentTaskState.Failed, session.State);
            Assert.True(session.BeginTask("Cancel me", null));
            session.CancelTask("Cancelled");
            Assert.Equal(AgentTaskState.Cancelled, session.State);
            Assert.Equal("Cancelled", session.StatusMessage);
        }

        /// <summary>
        /// Tests that transcript codec parses all kinds and rejects malformed
        /// </summary>
        [Fact]
        public void TranscriptCodec_ParsesAllKindsAndRejectsMalformed()
        {
            AgentSession session = new AgentSession();
            Assert.True(session.BeginTask("Hello", null));
            session.AppendSystemMessage("System note");
            session.RecordToolCall("tool", "result", true);
            session.FailTask("Oops");
            string json = session.ExportTranscript();
            Assert.True(AgentTranscriptCodec.TryDeserialize(json, out List<AgentChatMessage> messages, out string error), error);
            Assert.Equal(4, messages.Count);
            Assert.Equal(AgentMessageKind.User, messages[0].Kind);
            Assert.Equal(AgentMessageKind.System, messages[1].Kind);
            Assert.Equal(AgentMessageKind.Tool, messages[2].Kind);
            Assert.True(messages[2].IsError);
            Assert.Equal(AgentMessageKind.Error, messages[3].Kind);
            Assert.Equal("user", AgentTranscriptCodec.KindToText(AgentMessageKind.User));
            Assert.Equal("assistant", AgentTranscriptCodec.KindToText(AgentMessageKind.Assistant));
            Assert.Equal("system", AgentTranscriptCodec.KindToText(AgentMessageKind.System));
            Assert.Equal("tool", AgentTranscriptCodec.KindToText(AgentMessageKind.Tool));
            Assert.Equal("error", AgentTranscriptCodec.KindToText(AgentMessageKind.Error));
            Assert.True(AgentTranscriptCodec.TryParseKind("TOOL", out AgentMessageKind parsedKind));
            Assert.Equal(AgentMessageKind.Tool, parsedKind);
            Assert.False(AgentTranscriptCodec.TryParseKind("unknown", out _));
            Assert.False(AgentTranscriptCodec.TryDeserialize("not json", out _, out error));
            Assert.False(AgentTranscriptCodec.TryDeserialize("{}", out _, out error));
            Assert.False(AgentTranscriptCodec.TryDeserialize("[1]", out _, out error));
            Assert.False(AgentTranscriptCodec.TryDeserialize("[{\"kind\":\"nope\"}]", out _, out error));
            Assert.True(AgentTranscriptCodec.TryDeserialize("[]", out List<AgentChatMessage> empty, out error), error);
            Assert.Empty(empty);
            string root = CreateTempDirectory();
            try
            {
                Assert.True(AgentTranscriptCodec.Save(Path.Combine(root, "t.json"),
                    new List<AgentChatMessage> {AgentChatMessage.Create(AgentMessageKind.User, "hi")}, out error), error);
                Assert.True(AgentTranscriptCodec.TryLoad(Path.Combine(root, "t.json"),
                    out List<AgentChatMessage> loaded, out error), error);
                Assert.Single(loaded);
                Assert.False(AgentTranscriptCodec.Save("", null, out error));
                Assert.False(AgentTranscriptCodec.TryLoad("", out _, out error));
            }
            finally
            {
                DeleteDirectory(root);
            }
        }

        /// <summary>
        /// Tests that open code config generates local remote and merges
        /// </summary>
        [Fact]
        public void OpenCodeConfig_GeneratesLocalRemoteAndMerges()
        {
            string root = CreateTempDirectory();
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
                Assert.True(AgentJson.TryParse(localJson, out object parsed, out string error), error);
                Dictionary<string, object> local = AgentJson.AsObject(parsed);
                Assert.Equal("https://opencode.ai/config.json", AgentJson.GetString(local, "$schema"));
                Dictionary<string, object> servers = AgentJson.GetObject(AgentJson.GetObject(local, "mcp"), "servers");
                Dictionary<string, object> alis = AgentJson.GetObject(servers, "alis");
                Assert.Equal("local", AgentJson.GetString(alis, "type"));
                Assert.Equal("legacy", AgentJson.GetString(alis, "protocol"));
                List<object> args = AgentJson.GetArray(alis, "command");
                Assert.Contains("--mcp-server", args);
                Assert.Contains("--project", args);
                Assert.Contains(root, args);
                Dictionary<string, object> provider = AgentJson.GetObject(
                    AgentJson.GetObject(local, "providers"), "ollama");
                Assert.Equal("http://127.0.0.1:11434/v1",
                    AgentJson.GetString(AgentJson.GetObject(provider, "settings"), "baseURL"));
                Assert.Equal("ollama/qwen3:8b", AgentJson.GetString(local, "model"));

                settings.Provider = "openai-compatible";
                settings.BaseUrl = new Uri("http://127.0.0.1:8080/v1");
                settings.Model = "my-coder";
                string customJson = OpenCodeConfigBuilder.BuildJson(settings, root, command, false);
                Assert.True(AgentJson.TryParse(customJson, out object customParsed, out error), error);
                Dictionary<string, object> custom = AgentJson.AsObject(customParsed);
                Dictionary<string, object> customProvider = AgentJson.GetObject(
                    AgentJson.GetObject(custom, "providers"), "local");
                Assert.Equal("@opencode/ai/providers/openai-compatible",
                    AgentJson.GetString(customProvider, "package"));
                Assert.NotNull(AgentJson.GetObject(AgentJson.GetObject(customProvider, "models"), "my-coder"));
                Assert.Equal("local/my-coder", AgentJson.GetString(custom, "model"));

                string remoteJson = OpenCodeConfigBuilder.BuildJson(settings, root, command, true);
                Assert.True(AgentJson.TryParse(remoteJson, out object remoteParsed, out error), error);
                Dictionary<string, object> remoteAlis = AgentJson.GetObject(
                    AgentJson.GetObject(AgentJson.GetObject(AgentJson.AsObject(remoteParsed), "mcp"), "servers"), "alis");
                Assert.Equal("remote", AgentJson.GetString(remoteAlis, "type"));
                Assert.Equal("http://127.0.0.1:43888/mcp", AgentJson.GetString(remoteAlis, "url"));
                Assert.False(AgentJson.GetBool(remoteAlis, "oauth", true));
                Assert.Equal("Bearer secret-token",
                    AgentJson.GetString(AgentJson.GetObject(remoteAlis, "headers"), "Authorization"));

                string existing = "{\n // keep\n \"theme\": \"dark\", \"mcp\": {\"servers\": {\"other\": {\"type\": \"local\"}}}, \"providers\": {\"anthropic\": {\"settings\": {\"baseURL\": \"https://example.invalid\"}}}}";
                Assert.True(OpenCodeConfigBuilder.MergeJson(existing,
                    OpenCodeConfigBuilder.BuildConfig(settings, root, command, false), out string mergedJson,
                    out error), error);
                Assert.True(AgentJson.TryParse(mergedJson, out object mergedParsed, out error), error);
                Dictionary<string, object> merged = AgentJson.AsObject(mergedParsed);
                Assert.Equal("dark", AgentJson.GetString(merged, "theme"));
                Dictionary<string, object> mergedServers = AgentJson.GetObject(AgentJson.GetObject(merged, "mcp"), "servers");
                Assert.NotNull(AgentJson.GetObject(mergedServers, "other"));
                Assert.NotNull(AgentJson.GetObject(mergedServers, "alis"));
                Assert.NotNull(AgentJson.GetObject(AgentJson.GetObject(merged, "providers"), "anthropic"));
                Assert.NotNull(AgentJson.GetObject(AgentJson.GetObject(merged, "providers"), "local"));
                Assert.False(OpenCodeConfigBuilder.MergeJson("{broken", new Dictionary<string, object>(), out _, out error));
                Assert.False(OpenCodeConfigBuilder.MergeJson("[]", new Dictionary<string, object>(), out _, out error));
                Assert.False(OpenCodeConfigBuilder.WriteConfig("", settings, command, false, out _, out error));
                Assert.True(OpenCodeConfigBuilder.WriteConfig(root, settings, command, false, out string configPath,
                    out error), error);
                Assert.True(File.Exists(configPath));
                Assert.EndsWith(Path.Combine(".opencode", "opencode.json"), configPath);
                Assert.Contains("\"alis\"", File.ReadAllText(configPath));
            }
            finally
            {
                DeleteDirectory(root);
            }
        }
    }
}
