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
    ///     Agent tool window: configures the optional ai.agent extension, starts/stops the
    ///     in-engine MCP server and generates OpenCode configuration for local models.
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
        private AgentSettings _draft = new AgentSettings();
        private string _loadedRoot = "\0";
        private string _feedback = string.Empty;
        private string _lastConfigPath = string.Empty;
        private bool _feedbackIsError;
        private bool _useRemoteConfig;
        private bool _disposed;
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

        /// <inheritdoc />
        public void Initialize()
        {
        }

        /// <inheritdoc />
        public void Start()
        {
        }

        /// <summary>Reloads agent settings for the active project.</summary>
        public void Reload()
        {
#if ALIS_EXTENSION_AI_AGENT
            string root = SpaceWork?.Project.Path ?? string.Empty;
            _loadedRoot = root;
            _draft = AgentProjectSettingsStore.Load(root);
            _draft.Normalize();
            _hostBuffer.Write(_draft.Host);
            _tokenBuffer.Write(_draft.AuthToken);
            _baseUrlBuffer.Write(_draft.BaseUrl);
            _modelBuffer.Write(_draft.Model);
            _lastConfigPath = string.Empty;
#endif
        }

        /// <summary>Persists the current draft settings and synchronizes the MCP server.</summary>
        public bool SaveSettings()
        {
#if ALIS_EXTENSION_AI_AGENT
            EnsureLoaded();
            _draft.Host = _hostBuffer.Text;
            _draft.AuthToken = _tokenBuffer.Text;
            _draft.BaseUrl = _baseUrlBuffer.Text;
            _draft.Model = _modelBuffer.Text;
            _draft.Normalize();
            string error = string.Empty;
            AgentRuntime runtime = SpaceWork?.AgentRuntime;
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

#if ALIS_EXTENSION_AI_AGENT
            SpaceWork?.AgentRuntime?.SyncWithProject();
            SetFeedback(enabled ? "ai.agent extension enabled for this project." : "ai.agent extension disabled for this project.", false);
#endif
            return true;
        }

        /// <inheritdoc />
        public void Render()
        {
            bool open = ImGui.Begin(WindowName, ImGuiWindowFlags.NoCollapse);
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
            RenderServerSettings();
            ImGui.Separator();
            RenderModelSettings();
            ImGui.Separator();
            RenderOpenCodeSettings();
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
            EditorUi.Section("OpenCode local model");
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
                        _baseUrlBuffer.Write(_draft.BaseUrl);
                    }
                }

                ImGui.EndCombo();
            }

            ImGui.SetNextItemWidth(360f);
            _baseUrlBuffer.InputText("Base URL##agentsBaseUrl", 256);
            ImGui.SetNextItemWidth(240f);
            _modelBuffer.InputText("Model##agentsModel", 128);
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
            _baseUrlBuffer.Write(_draft.BaseUrl);
            _modelBuffer.Write(_draft.Model);
        }

        private void SetFeedback(string message, bool isError)
        {
            _feedback = message ?? string.Empty;
            _feedbackIsError = isError;
        }
#endif
    }
}
