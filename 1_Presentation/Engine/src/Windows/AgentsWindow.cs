using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Extensions;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

#if ALIS_EXTENSION_AI_AGENT
using Alis.App.Engine.Agent;
using Alis.Extension.Ai.Agent;
#endif

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     Rider-style AI assistant and agent manager window. It hosts the task prompt box,
    ///     conversation transcript, managed agent profiles, Ask/Plan/Build modes, MCP server
    ///     controls and local model configuration.
    /// </summary>
    public class AgentsWindow : IWindow, IDisposable
    {
        /// <summary>Window title.</summary>
        public static string WindowName => $"{FontAwesome5.Robot} {Loc.T("Agents")}###AgentsWindow";

#if ALIS_EXTENSION_AI_AGENT
        private readonly UiTextBuffer _hostBuffer = new UiTextBuffer(128);
        private readonly UiTextBuffer _tokenBuffer = new UiTextBuffer(256);
        private readonly UiTextBuffer _baseUrlBuffer = new UiTextBuffer(256);
        private readonly UiTextBuffer _modelBuffer = new UiTextBuffer(128);
        private readonly UiTextBuffer _apiKeyBuffer = new UiTextBuffer(256);
        private AgentSettings _draft = new AgentSettings();
        private string _loadedRoot = "\0";
        private string _feedback = string.Empty;
        private string _lastConfigPath = string.Empty;
        private bool _feedbackIsError;
        private bool _useRemoteConfig;
        private bool _disposed;
        private string _promptText = string.Empty;
        private string _agentFeedback = string.Empty;
        private bool _agentFeedbackIsError;
        private string _newAgentId = string.Empty;
        private string _newAgentName = string.Empty;
        private string _newAgentDescription = string.Empty;
        private string _newAgentPrompt = string.Empty;
        private string _newAgentMode = AgentModes.Build;
        private int _activeTab;
#endif

        /// <summary>Initializes the agents window for a host space work.</summary>
        public AgentsWindow(SpaceWork spaceWork) => SpaceWork = spaceWork;

        /// <summary>Gets the owning space work.</summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>Gets the last status or error feedback.</summary>
        public string Feedback
        {
            get
            {
#if ALIS_EXTENSION_AI_AGENT
                return _feedback;
#else
                return string.Empty;
#endif
            }
        }

        /// <summary>Gets whether the last operation failed.</summary>
        public bool HasError
        {
            get
            {
#if ALIS_EXTENSION_AI_AGENT
                return _feedbackIsError;
#else
                return false;
#endif
            }
        }

        /// <summary>Gets the last assistant prompt or agent manager feedback.</summary>
        public string AgentFeedback
        {
            get
            {
#if ALIS_EXTENSION_AI_AGENT
                return _agentFeedback;
#else
                return string.Empty;
#endif
            }
        }

        /// <summary>Gets whether the last assistant prompt or agent manager operation failed.</summary>
        public bool AgentHasError
        {
            get
            {
#if ALIS_EXTENSION_AI_AGENT
                return _agentFeedbackIsError;
#else
                return false;
#endif
            }
        }

        /// <inheritdoc />
        public void Initialize()
        {
        }

        /// <inheritdoc />
        public void Start()
        {
        }

        /// <summary>Reloads agent settings and session state for the active project.</summary>
        public void Reload()
        {
#if ALIS_EXTENSION_AI_AGENT
            string root = SpaceWork?.Project.Path ?? string.Empty;
            _loadedRoot = root;
            AgentRuntime runtime = SpaceWork?.AgentRuntime;
            runtime?.Reload();
            _draft = runtime != null
                ? runtime.Settings.Clone()
                : AgentProjectSettingsStore.Load(root);
            _draft.Normalize();
            if (runtime != null)
            {
                runtime.Session.Configure(_draft.Agents, _draft.SelectedAgent, _draft.Mode);
            }

            WriteBuffers();
            _lastConfigPath = string.Empty;
            _newAgentMode = _draft.Mode;
#endif
        }

        /// <summary>Persists the current draft settings and synchronizes the MCP server.</summary>
        public bool SaveSettings()
        {
#if ALIS_EXTENSION_AI_AGENT
            EnsureLoaded();
            AgentRuntime runtime = SpaceWork?.AgentRuntime;
            _draft.Host = _hostBuffer.Text;
            _draft.AuthToken = _tokenBuffer.Text;
            _draft.BaseUrl = AgentSettings.ParseBaseUrl(_baseUrlBuffer.Text);
            _draft.Model = _modelBuffer.Text;
            _draft.ApiKey = _apiKeyBuffer.Text;
            if (runtime != null)
            {
                _draft.SelectedAgent = runtime.Session.ActiveAgentId;
                _draft.Mode = runtime.Session.Mode;
                _draft.Agents = runtime.Session.GetCustomAgents();
            }

            _draft.Normalize();
            string error = string.Empty;
            if (runtime != null)
            {
                if (runtime.SaveSettings(_draft, out error))
                {
                    _draft = runtime.Settings.Clone();
                    WriteBuffers();
                    SetFeedback("Agent settings saved.", false);
                    return true;
                }
            }
            else if (AgentProjectSettingsStore.Save(SpaceWork?.Project.Path ?? string.Empty, _draft, out error))
            {
                SetFeedback("Agent settings saved.", false);
                return true;
            }

            SetFeedback(error, true);
            return false;
#else
            return false;
#endif
        }

        /// <summary>Starts the embedded MCP server on demand.</summary>
        public bool StartServer()
        {
#if ALIS_EXTENSION_AI_AGENT
            if (!SaveSettings())
            {
                return false;
            }

            if (SpaceWork?.AgentRuntime == null)
            {
                SetFeedback("Agent runtime is unavailable.", true);
                return false;
            }

            if (SpaceWork.AgentRuntime.StartServer(out string error))
            {
                SetFeedback("MCP server started at " + SpaceWork.AgentRuntime.ServerUrl + ".", false);
                return true;
            }

            SetFeedback(error, true);
            return false;
#else
            return false;
#endif
        }

        /// <summary>Stops the embedded MCP server.</summary>
        public void StopServer()
        {
#if ALIS_EXTENSION_AI_AGENT
            SpaceWork?.AgentRuntime?.StopServer();
            SetFeedback("MCP server stopped.", false);
#endif
        }

        /// <summary>Writes or updates the OpenCode project configuration for the current settings.</summary>
        public bool WriteOpenCodeConfig(bool useRemoteServer)
        {
#if ALIS_EXTENSION_AI_AGENT
            if (!SaveSettings())
            {
                return false;
            }

            if (SpaceWork?.AgentRuntime == null)
            {
                SetFeedback("Agent runtime is unavailable.", true);
                return false;
            }

            if (SpaceWork.AgentRuntime.WriteOpenCodeConfig(useRemoteServer, out string path, out string error))
            {
                _lastConfigPath = path;
                SetFeedback("OpenCode configuration written to " + path + ".", false);
                return true;
            }

            SetFeedback(error, true);
            return false;
#else
            return false;
#endif
        }

        /// <summary>Enables or disables the ai.agent extension for the active project.</summary>
        public bool SetExtensionEnabled(bool enabled)
        {
            string root = SpaceWork?.Project.Path ?? string.Empty;
            if (!ProjectExtensionStore.SetEnabled(root, "ai.agent", enabled, out string error))
            {
#if ALIS_EXTENSION_AI_AGENT
                SetFeedback(error, true);
#endif
                return false;
            }

            SpaceWork?.RefreshExtensionStates(true);
#if ALIS_EXTENSION_AI_AGENT
            SetFeedback(enabled ? "ai.agent extension enabled for this project." : "ai.agent extension disabled for this project.", false);
#endif
            return true;
        }

        /// <summary>Sends the current prompt text to the active agent.</summary>
        public bool SubmitPrompt()
        {
#if ALIS_EXTENSION_AI_AGENT
            EnsureLoaded();
            AgentRuntime runtime = SpaceWork?.AgentRuntime;
            if (runtime == null)
            {
                SetAgentFeedback("Agent runtime is unavailable.", true);
                return false;
            }

            if (runtime.RunTask(_promptText, out string error))
            {
                _promptText = string.Empty;
                SetAgentFeedback("Task started.", false);
                return true;
            }

            SetAgentFeedback(error, true);
            return false;
#else
            return false;
#endif
        }

        /// <summary>Cancels the running assistant task.</summary>
        public bool CancelPrompt()
        {
#if ALIS_EXTENSION_AI_AGENT
            bool cancelled = SpaceWork?.AgentRuntime?.CancelTask() == true;
            SetAgentFeedback(cancelled ? "Cancelling task..." : "No task is running.", !cancelled);
            return cancelled;
#else
            return false;
#endif
        }

        /// <summary>Creates a playable game scaffold directly from the current prompt without a model.</summary>
        public bool CreateGameFromPrompt()
        {
#if ALIS_EXTENSION_AI_AGENT
            EnsureLoaded();
            AgentRuntime runtime = SpaceWork?.AgentRuntime;
            if (runtime == null)
            {
                SetAgentFeedback("Agent runtime is unavailable.", true);
                return false;
            }

            if (runtime.ScaffoldGameFromPrompt(_promptText, out string error))
            {
                _promptText = string.Empty;
                SetAgentFeedback("Playable game scaffold created from the prompt.", false);
                return true;
            }

            SetAgentFeedback(error, true);
            return false;
#else
            return false;
#endif
        }

        /// <summary>Creates a custom agent from the form fields and persists it.</summary>
        public bool CreateCustomAgent()
        {
#if ALIS_EXTENSION_AI_AGENT
            EnsureLoaded();
            AgentRuntime runtime = SpaceWork?.AgentRuntime;
            if (runtime == null)
            {
                SetAgentFeedback("Agent runtime is unavailable.", true);
                return false;
            }

            string name = (_newAgentName ?? string.Empty).Trim();
            string id = string.IsNullOrWhiteSpace(_newAgentId) ? name : _newAgentId;
            AgentProfile profile = new AgentProfile
            {
                Id = id,
                Name = name,
                Description = _newAgentDescription,
                SystemPrompt = _newAgentPrompt,
                Mode = _newAgentMode
            };
            if (runtime.SaveCustomAgent(profile, out string error))
            {
                _newAgentId = string.Empty;
                _newAgentName = string.Empty;
                _newAgentDescription = string.Empty;
                _newAgentPrompt = string.Empty;
                SetAgentFeedback("Custom agent saved.", false);
                return true;
            }

            SetAgentFeedback(error, true);
            return false;
#else
            return false;
#endif
        }

        /// <inheritdoc />
        public void Render()
        {
            bool open = ImGui.Begin(WindowName, ImGuiWindowFlags.NoCollapse);
            EditorUi.ObserveToolWindowBounds(SpaceWork, EditorToolWindowId.Agents);
            if (!open)
            {
                ImGui.End();
                return;
            }

#if ALIS_EXTENSION_AI_AGENT
            EnsureLoaded();
            if (!ProjectExtensionStore.Load(SpaceWork?.Project.Path ?? string.Empty).IsEnabled("ai.agent"))
            {
                RenderDisabledState("The ai.agent extension is disabled for this project. Enable it to configure the embedded MCP server and agent tooling.");
                ImGui.End();
                return;
            }

            RenderHeader();
            ImGui.Separator();
            RenderAssistantTabSelector();
            if (_activeTab == 1)
            {
                RenderAgentManagerTab();
            }
            else if (_activeTab == 2)
            {
                RenderServerSettings();
                ImGui.Separator();
                RenderModelSettings();
                ImGui.Separator();
                RenderOpenCodeSettings();
            }
            else
            {
                RenderAssistantTab();
            }
#else
            ImGui.TextWrapped("The optional AI Agent extension (Alis.Extension.Ai.Agent) is not compiled into this engine build.");
#endif
            ImGui.End();
        }

        /// <inheritdoc />
        public void Dispose()
        {
#if ALIS_EXTENSION_AI_AGENT
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _hostBuffer.Dispose();
            _tokenBuffer.Dispose();
            _baseUrlBuffer.Dispose();
            _modelBuffer.Dispose();
            _apiKeyBuffer.Dispose();
#endif
        }

#if ALIS_EXTENSION_AI_AGENT
        private string ProjectRoot => SpaceWork?.Project.Path ?? string.Empty;

        private void EnsureLoaded()
        {
            if (!string.Equals(_loadedRoot, ProjectRoot, StringComparison.Ordinal))
            {
                Reload();
            }
        }

        private void RenderDisabledState(string message)
        {
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Warning);
            ImGui.TextWrapped(message);
            ImGui.PopStyleColor();
            if (ImGui.Button("Enable ai.agent for this project##agentsEnableExtension"))
            {
                SetExtensionEnabled(true);
            }
        }

        private void RenderHeader()
        {
            AgentRuntime runtime = SpaceWork?.AgentRuntime;
            bool running = runtime != null && runtime.IsServerRunning;
            if (running)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Success);
                ImGui.TextUnformatted("MCP server: running");
                ImGui.PopStyleColor();
                ImGui.SameLine();
                ImGui.TextDisabled(runtime.ServerUrl);
            }
            else
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextSecondary);
                ImGui.TextUnformatted("MCP server: stopped");
                ImGui.PopStyleColor();
            }

            if (ImGui.Button(FontAwesome5.Play + " Start##agentsStart"))
            {
                StartServer();
            }

            ImGui.SameLine();
            ImGui.BeginDisabled(!running);
            if (ImGui.Button(FontAwesome5.Stop + " Stop##agentsStop"))
            {
                StopServer();
            }

            ImGui.EndDisabled();
            ImGui.SameLine();
            if (ImGui.Button(FontAwesome5.Save + " Save settings##agentsSave"))
            {
                SaveSettings();
            }

            ImGui.SameLine();
            if (ImGui.Button(FontAwesome5.Times + " Disable extension##agentsDisableExtension"))
            {
                SetExtensionEnabled(false);
            }

            ImGui.TextDisabled("Project: " + ProjectRoot);
            ImGui.TextDisabled("Settings: " + AgentProjectSettingsStore.GetSettingsPath(ProjectRoot));
            if (!string.IsNullOrEmpty(_feedback))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, _feedbackIsError ? EditorTheme.Error : EditorTheme.Success);
                ImGui.TextWrapped(_feedback);
                ImGui.PopStyleColor();
            }

            if (runtime != null && !string.IsNullOrEmpty(runtime.LastError))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Error);
                ImGui.TextWrapped(runtime.LastError);
                ImGui.PopStyleColor();
            }
        }

        private void RenderAssistantTabSelector()
        {
            string[] labels = {"AI Assistant##agentsTabAssistant", "Agents##agentsTabAgents", "MCP & Model##agentsTabSettings"};
            float width = MathF.Max(110f, MathF.Min(180f, ImGui.GetContentRegionAvail().X / 3f - 4f));
            for (int i = 0; i < labels.Length; i++)
            {
                if (i > 0)
                {
                    ImGui.SameLine();
                }

                if (i == _activeTab)
                {
                    ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Selection);
                    ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.Selection);
                }

                if (ImGui.Button(labels[i], new Vector2F(width, 26f)))
                {
                    _activeTab = i;
                }

                if (i == _activeTab)
                {
                    ImGui.PopStyleColor(2);
                }
            }
        }

        private void RenderAssistantTab()
        {
            AgentRuntime runtime = SpaceWork?.AgentRuntime;
            if (runtime == null)
            {
                ImGui.TextWrapped("Agent runtime is unavailable.");
                return;
            }

            AgentSession session = runtime.Session;
            string projectName = SpaceWork?.Project.Name ?? "Project";
            ImGui.TextDisabled("Local  |  " + projectName);
            RenderAgentAndModeSelectors(runtime, session);
            ImGui.TextDisabled("Model: " + _draft.Provider + " / " +
                               (string.IsNullOrWhiteSpace(_draft.Model) ? "qwen3:8b" : _draft.Model));
            RenderTaskStatus(session);

            float reservedHeight = 156f;
            float transcriptHeight = MathF.Max(80f, ImGui.GetContentRegionAvail().Y - reservedHeight);
            RenderTranscript(session, transcriptHeight);

            ImGui.TextDisabled("Describe the task for the agent");
            ImGui.InputTextMultiline("##AssistantPrompt", ref _promptText, 4096, new Vector2F(0f, 52f));
            bool running = session.IsRunning;
            ImGui.BeginDisabled(running || string.IsNullOrWhiteSpace(_promptText));
            if (ImGui.Button(FontAwesome5.PaperPlane + " Send##assistantSend"))
            {
                SubmitPrompt();
            }

            ImGui.EndDisabled();
            ImGui.SameLine();
            ImGui.BeginDisabled(running || string.IsNullOrWhiteSpace(_promptText));
            if (ImGui.Button("Create game##assistantScaffold"))
            {
                CreateGameFromPrompt();
            }

            ImGui.EndDisabled();
            ImGui.SameLine();
            ImGui.BeginDisabled(!running);
            if (ImGui.Button(FontAwesome5.Stop + " Stop##assistantStop"))
            {
                CancelPrompt();
            }

            ImGui.EndDisabled();
            ImGui.SameLine();
            ImGui.BeginDisabled(running || session.GetMessages().Count == 0);
            if (ImGui.Button("Clear##assistantClear"))
            {
                session.ClearMessages();
            }

            ImGui.EndDisabled();
            ImGui.SameLine();
            List<AgentQuickPrompt> quickPrompts = AgentPromptLibrary.CreateQuickPrompts();
            if (ImGui.BeginCombo("Quick prompt##assistantQuickPrompt", "Game templates"))
            {
                for (int i = 0; i < quickPrompts.Count; i++)
                {
                    if (ImGui.Selectable(quickPrompts[i].Title + "##quickPrompt" + i))
                    {
                        _promptText = quickPrompts[i].Prompt;
                    }
                }

                ImGui.EndCombo();
            }

            if (!string.IsNullOrEmpty(_agentFeedback))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, _agentFeedbackIsError ? EditorTheme.Error : EditorTheme.Success);
                ImGui.TextWrapped(_agentFeedback);
                ImGui.PopStyleColor();
            }
        }

        private void RenderAgentAndModeSelectors(AgentRuntime runtime, AgentSession session)
        {
            List<AgentProfile> agents = session.GetAgents();
            string activeId = session.ActiveAgentId;
            AgentProfile active = session.GetActiveAgent();
            ImGui.SetNextItemWidth(180f);
            if (ImGui.BeginCombo("Agent##assistantAgent", active.Name))
            {
                for (int i = 0; i < agents.Count; i++)
                {
                    if (ImGui.Selectable(agents[i].Name + "##assistantAgent" + agents[i].Id,
                            string.Equals(agents[i].Id, activeId, StringComparison.Ordinal)))
                    {
                        if (runtime.SelectAgent(agents[i].Id, out string error))
                        {
                            _draft.SelectedAgent = agents[i].Id;
                            SetAgentFeedback("Active agent: " + agents[i].Name, false);
                        }
                        else
                        {
                            SetAgentFeedback(error, true);
                        }
                    }
                }

                ImGui.EndCombo();
            }

            ImGui.SameLine();
            string currentMode = session.Mode;
            ImGui.SetNextItemWidth(110f);
            if (ImGui.BeginCombo("Mode##assistantMode", AgentModes.GetLabel(currentMode)))
            {
                for (int i = 0; i < AgentModes.All.Length; i++)
                {
                    string mode = AgentModes.All[i];
                    if (ImGui.Selectable(AgentModes.GetLabel(mode) + "##assistantMode" + mode,
                            string.Equals(mode, currentMode, StringComparison.Ordinal)))
                    {
                        if (runtime.SetMode(mode, out string error))
                        {
                            _draft.Mode = mode;
                            SetAgentFeedback("Mode: " + AgentModes.GetLabel(mode), false);
                        }
                        else
                        {
                            SetAgentFeedback(error, true);
                        }
                    }
                }

                ImGui.EndCombo();
            }

            if (active != null && !string.IsNullOrEmpty(active.Description))
            {
                ImGui.TextWrapped(active.Description);
            }
        }

        private static void RenderTaskStatus(AgentSession session)
        {
            AgentTaskState state = session.State;
            Vector4F color = EditorTheme.TextSecondary;
            if (state == AgentTaskState.Running)
            {
                color = EditorTheme.Warning;
            }
            else if (state == AgentTaskState.Completed)
            {
                color = EditorTheme.Success;
            }
            else if (state == AgentTaskState.Failed)
            {
                color = EditorTheme.Error;
            }

            ImGui.PushStyleColor(ImGuiCol.Text, color);
            ImGui.TextWrapped(session.StatusMessage);
            ImGui.PopStyleColor();
        }

        private static void RenderTranscript(AgentSession session, float height)
        {
            ImGui.BeginChild("##AssistantTranscript", new Vector2F(0f, height), true);
            List<AgentChatMessage> messages = session.GetMessages();
            if (messages.Count == 0)
            {
                ImGui.TextWrapped("Ask the assistant to design, build or test a game. Try a quick prompt, or write a task such as \"Create a complete platformer with coins, enemies and a goal\".");
            }

            for (int i = 0; i < messages.Count; i++)
            {
                AgentChatMessage message = messages[i];
                string label;
                Vector4F color;
                switch (message.Kind)
                {
                    case AgentMessageKind.User:
                        label = "You";
                        color = EditorTheme.Info;
                        break;
                    case AgentMessageKind.Assistant:
                        label = "Assistant";
                        color = EditorTheme.Success;
                        break;
                    case AgentMessageKind.Tool:
                        label = "Tool: " + message.ToolName;
                        color = EditorTheme.Cyan;
                        break;
                    case AgentMessageKind.Error:
                        label = "Error";
                        color = EditorTheme.Error;
                        break;
                    default:
                        label = "System";
                        color = EditorTheme.TextMuted;
                        break;
                }

                ImGui.PushStyleColor(ImGuiCol.Text, color);
                ImGui.TextUnformatted(label);
                ImGui.PopStyleColor();
                ImGui.TextWrapped(message.Content);
                ImGui.Spacing();
            }

            ImGui.EndChild();
        }

        private void RenderAgentManagerTab()
        {
            AgentRuntime runtime = SpaceWork?.AgentRuntime;
            if (runtime == null)
            {
                ImGui.TextWrapped("Agent runtime is unavailable.");
                return;
            }

            AgentSession session = runtime.Session;
            EditorUi.Section("Managed agents");
            List<AgentProfile> agents = session.GetAgents();
            string activeId = session.ActiveAgentId;
            AgentProfile active = session.GetActiveAgent();
            for (int i = 0; i < agents.Count; i++)
            {
                AgentProfile profile = agents[i];
                string suffix = profile.BuiltIn ? "built-in" : "custom";
                if (ImGui.Selectable(profile.Name + " (" + profile.Id + ") [" + AgentModes.GetLabel(profile.Mode) + ", " +
                                     suffix + "]##agentProfile" + profile.Id,
                        string.Equals(profile.Id, activeId, StringComparison.Ordinal)))
                {
                    if (runtime.SelectAgent(profile.Id, out string error))
                    {
                        _draft.SelectedAgent = profile.Id;
                        _newAgentMode = profile.Mode;
                        SetAgentFeedback("Active agent: " + profile.Name, false);
                    }
                    else
                    {
                        SetAgentFeedback(error, true);
                    }
                }
            }

            if (active != null)
            {
                ImGui.Separator();
                ImGui.TextUnformatted(active.Name + " (" + active.Id + ")");
                ImGui.TextWrapped(active.Description);
                ImGui.TextDisabled("Mode: " + AgentModes.GetLabel(active.Mode) + "   Built-in: " + (active.BuiltIn ? "yes" : "no"));
                if (!string.IsNullOrEmpty(active.SystemPrompt))
                {
                    ImGui.TextWrapped(active.SystemPrompt);
                }

                if (!active.BuiltIn)
                {
                    if (ImGui.Button(FontAwesome5.Trash + " Remove custom agent##removeCustomAgent"))
                    {
                        if (runtime.RemoveCustomAgent(active.Id, out string error))
                        {
                            SetAgentFeedback("Removed agent: " + active.Name, false);
                        }
                        else
                        {
                            SetAgentFeedback(error, true);
                        }
                    }
                }
            }

            EditorUi.Section("Add custom agent");
            ImGui.SetNextItemWidth(220f);
            ImGui.InputText("Id (optional)##newAgentId", ref _newAgentId, 64);
            ImGui.SetNextItemWidth(220f);
            ImGui.InputText("Name##newAgentName", ref _newAgentName, 128);
            ImGui.SetNextItemWidth(320f);
            ImGui.InputText("Description##newAgentDescription", ref _newAgentDescription, 256);
            string[] modes = AgentModes.All;
            ImGui.SetNextItemWidth(140f);
            if (ImGui.BeginCombo("Default mode##newAgentMode", AgentModes.GetLabel(_newAgentMode)))
            {
                for (int i = 0; i < modes.Length; i++)
                {
                    if (ImGui.Selectable(AgentModes.GetLabel(modes[i]) + "##newAgentMode" + modes[i],
                            string.Equals(modes[i], _newAgentMode, StringComparison.Ordinal)))
                    {
                        _newAgentMode = modes[i];
                    }
                }

                ImGui.EndCombo();
            }

            ImGui.InputTextMultiline("System prompt##newAgentPrompt", ref _newAgentPrompt, 4096, new Vector2F(0f, 90f));
            if (ImGui.Button(FontAwesome5.Plus + " Add agent##addCustomAgent"))
            {
                CreateCustomAgent();
            }

            if (!string.IsNullOrEmpty(_agentFeedback))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, _agentFeedbackIsError ? EditorTheme.Error : EditorTheme.Success);
                ImGui.TextWrapped(_agentFeedback);
                ImGui.PopStyleColor();
            }
        }

        private void RenderServerSettings()
        {
            EditorUi.Section("MCP server");
            bool enable = _draft.EnableMcpServer;
            if (ImGui.Checkbox("Enable MCP server for this project##agentsEnableMcp", ref enable))
            {
                _draft.EnableMcpServer = enable;
            }

            bool autoStart = _draft.AutoStartServer;
            if (ImGui.Checkbox("Start automatically with the engine##agentsAutoStart", ref autoStart))
            {
                _draft.AutoStartServer = autoStart;
            }

            ImGui.SetNextItemWidth(180f);
            _hostBuffer.InputText("Host##agentsHost", 128);
            ImGui.SameLine();
            ImGui.SetNextItemWidth(110f);
            int port = _draft.Port;
            if (ImGui.InputInt("Port##agentsPort", ref port))
            {
                _draft.Port = Math.Clamp(port, 1, 65535);
            }

            ImGui.SetNextItemWidth(360f);
            _tokenBuffer.InputText("Bearer token (optional)##agentsToken", 256);
            ImGui.TextDisabled("Leave the token empty for localhost-only desktop use.");

            bool writes = _draft.AllowFileWrites;
            if (ImGui.Checkbox("Allow file and script writes##agentsAllowWrites", ref writes))
            {
                _draft.AllowFileWrites = writes;
            }

            ImGui.SameLine();
            bool deletes = _draft.AllowFileDeletes;
            if (ImGui.Checkbox("Allow file and script deletes##agentsAllowDeletes", ref deletes))
            {
                _draft.AllowFileDeletes = deletes;
            }

            ImGui.SetNextItemWidth(160f);
            int maxFileBytes = _draft.MaxFileBytes;
            if (ImGui.DragInt("Max file bytes##agentsMaxBytes", ref maxFileBytes, 1024f, 1024, 64 * 1024 * 1024, "%d"))
            {
                _draft.MaxFileBytes = maxFileBytes;
            }
        }

        private void RenderModelSettings()
        {
            EditorUi.Section("Local AI model");
            string[] providers = {"ollama", "lmstudio", "vllm", "openai-compatible"};
            string[] labels = {"Ollama", "LM Studio", "vLLM", "Custom OpenAI-compatible"};
            int current = 0;
            for (int i = 0; i < providers.Length; i++)
            {
                if (string.Equals(providers[i], _draft.Provider, StringComparison.OrdinalIgnoreCase))
                {
                    current = i;
                    break;
                }
            }

            ImGui.SetNextItemWidth(240f);
            if (ImGui.BeginCombo("Provider##agentsProvider", labels[current]))
            {
                for (int i = 0; i < providers.Length; i++)
                {
                    if (ImGui.Selectable(labels[i] + "##agentsProvider" + i, i == current))
                    {
                        _draft.Provider = providers[i];
                        _draft.BaseUrl = AgentSettings.GetDefaultBaseUrl(providers[i]);
                        _baseUrlBuffer.Write(_draft.BaseUrl.OriginalString);
                    }
                }

                ImGui.EndCombo();
            }

            ImGui.SetNextItemWidth(360f);
            _baseUrlBuffer.InputText("Base URL##agentsBaseUrl", 256);
            ImGui.SetNextItemWidth(240f);
            _modelBuffer.InputText("Model##agentsModel", 128);
            ImGui.SetNextItemWidth(360f);
            _apiKeyBuffer.InputText("API key (optional)##agentsApiKey", 256);
            ImGui.TextDisabled("Model reference: " + _draft.GetModelReference());
        }

        private void RenderOpenCodeSettings()
        {
            EditorUi.Section("OpenCode configuration");
            ImGui.TextWrapped("Generates or merges .opencode/opencode.json with the Alis MCP server (alis) and the selected local provider. Unrelated OpenCode settings are preserved.");
            bool remote = _useRemoteConfig;
            if (ImGui.Checkbox("Use HTTP/remote MCP entry##agentsRemoteConfig", ref remote))
            {
                _useRemoteConfig = remote;
            }

            if (ImGui.Button("Write OpenCode config##agentsWriteConfig"))
            {
                WriteOpenCodeConfig(_useRemoteConfig);
            }

            ImGui.SameLine();
            if (ImGui.Button("Copy MCP endpoint##agentsCopyUrl"))
            {
                string url = SpaceWork?.AgentRuntime != null && SpaceWork.AgentRuntime.IsServerRunning
                    ? SpaceWork.AgentRuntime.ServerUrl
                    : "http://" + _draft.Host + ":" + _draft.Port + "/mcp";
                ImGui.SetClipboardText(url);
                SetFeedback("Copied MCP endpoint: " + url, false);
            }

            if (!string.IsNullOrEmpty(_lastConfigPath))
            {
                ImGui.TextDisabled("OpenCode config: " + _lastConfigPath);
            }

            List<string> command = AgentRuntime.BuildEngineLaunchCommand();
            ImGui.TextDisabled("Local command: " + string.Join(" ", command) + " --mcp-server --project \"" + ProjectRoot + "\"");
            string provider = _draft.Provider;
            string baseUrl = _baseUrlBuffer.Text;
            ImGui.TextDisabled("Provider preset: " + provider + " @ " + baseUrl);
        }

        private void WriteBuffers()
        {
            _hostBuffer.Write(_draft.Host);
            _tokenBuffer.Write(_draft.AuthToken);
            _baseUrlBuffer.Write(_draft.BaseUrl == null ? string.Empty : _draft.BaseUrl.OriginalString);
            _modelBuffer.Write(_draft.Model);
            _apiKeyBuffer.Write(_draft.ApiKey);
        }

        private void SetFeedback(string message, bool isError)
        {
            _feedback = message ?? string.Empty;
            _feedbackIsError = isError;
        }

        private void SetAgentFeedback(string message, bool isError)
        {
            _agentFeedback = message ?? string.Empty;
            _agentFeedbackIsError = isError;
        }
#endif
    }
}
