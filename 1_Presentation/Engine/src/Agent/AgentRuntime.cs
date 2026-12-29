#if ALIS_EXTENSION_AI_AGENT
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Extensions;
using Alis.Core.Aspect.Data.Localization;
using Alis.Extension.Ai.Agent;

namespace Alis.App.Engine.Agent
{
    /// <summary>
    ///     Owns the embedded MCP server lifecycle for the active project, project agent settings,
    ///     OpenCode configuration generation and the in-engine AI assistant session/runner.
    /// </summary>
    public sealed class AgentRuntime : IDisposable
    {
        private readonly SpaceWork _spaceWork;
        private readonly AgentSession _session = new AgentSession();
        private readonly EditorAutomationController _editorAutomation;
        private readonly object _taskGate = new object();
        private AgentSettings _settings = new AgentSettings();
        private McpHttpServer _server;
        private string _loadedRoot = "\0";
        private string _serverToken = string.Empty;
        private CancellationTokenSource _taskCancellation;
        private bool _disposed;

        /// <summary>Initializes the agent runtime for a host space work.</summary>
        public AgentRuntime(SpaceWork spaceWork)
        {
            _spaceWork = spaceWork;
            _settings.Normalize();
            _editorAutomation = spaceWork != null ? new EditorAutomationController(spaceWork) : null;
            _session.Configure(_settings.Agents, _settings.SelectedAgent, _settings.Mode);
        }

        /// <summary>Gets the active project root.</summary>
        public string ProjectRoot => _spaceWork?.Project.Path ?? string.Empty;

        /// <summary>Gets the loaded agent settings.</summary>
        public AgentSettings Settings => _settings;

        /// <summary>Gets the in-engine assistant conversation, agent roster and task state.</summary>
        public AgentSession Session => _session;

        /// <summary>Gets the live editor automation controller, or null when unavailable.</summary>
        public EditorAutomationController EditorAutomation => _editorAutomation;

        /// <summary>
        ///     Test seam that creates the chat runner used for assistant tasks. When null the
        ///     runtime creates a standard <see cref="OpenAiCompatibleAgentRunner" />.
        /// </summary>
        internal Func<AgentSettings, OpenAiCompatibleAgentRunner> RunnerFactory { get; set; }

        /// <summary>Gets whether an assistant task is currently running.</summary>
        public bool IsTaskRunning => _session.IsRunning;

        /// <summary>Drains queued editor automation commands on the UI thread.</summary>
        public void ProcessEditorCommands()
        {
            _editorAutomation?.ProcessPending();
        }

        /// <summary>Gets whether the HTTP MCP server is currently listening.</summary>
        public bool IsServerRunning => _server != null && _server.IsRunning;

        /// <summary>Gets the active MCP endpoint URL, or an empty string when stopped.</summary>
        public string ServerUrl => _server != null && _server.IsRunning ? _server.Url.OriginalString : string.Empty;

        /// <summary>Gets the active or configured HTTP port.</summary>
        public int ActivePort => _server != null ? _server.Port : _settings.Port;

        /// <summary>Gets the last server or settings error.</summary>
        public string LastError { get; private set; } = string.Empty;

        /// <summary>Reloads settings for the current project.</summary>
        public void Reload()
        {
            string root = ProjectRoot;
            bool projectChanged = _loadedRoot != "\0" && !string.Equals(_loadedRoot, root, StringComparison.Ordinal);
            _loadedRoot = root;
            _settings = AgentProjectSettingsStore.Load(ProjectRoot);
            _settings.Normalize();
            _session.Configure(_settings.Agents, _settings.SelectedAgent, _settings.Mode);
            if (projectChanged)
            {
                CancelTask();
                _session.ClearMessages();
            }
        }

        /// <summary>Gets whether the ai.agent extension is enabled for the active project.</summary>
        public bool IsExtensionEnabled()
        {
            return ProjectExtensionStore.Load(ProjectRoot).IsEnabled("ai.agent");
        }

        /// <summary>Synchronizes server and settings with the current project and extension state.</summary>
        public void SyncWithProject()
        {
            string root = ProjectRoot;
            if (!string.Equals(root, _loadedRoot, StringComparison.Ordinal))
            {
                Reload();
            }

            if (!IsExtensionEnabled() || !_settings.EnableMcpServer)
            {
                StopServer();
                return;
            }

            if (OperatingSystem.IsBrowser() || Engine2DPlatform.IsBrowser())
            {
                StopServer();
                return;
            }

            if (IsServerRunning && (!string.Equals(_server.Host, _settings.Host, StringComparison.OrdinalIgnoreCase) ||
                                   _server.Port != _settings.Port ||
                                   !string.Equals(_serverToken, _settings.AuthToken, StringComparison.Ordinal)))
            {
                StopServer();
            }

            if (_settings.AutoStartServer && !IsServerRunning)
            {
                StartServer(out string error);
                if (!string.IsNullOrEmpty(error))
                {
                    LastError = error;
                }
            }
        }

        /// <summary>Persists settings and applies their effect to the running server.</summary>
        public bool SaveSettings(AgentSettings settings, out string error)
        {
            error = string.Empty;
            if (settings == null)
            {
                error = "Agent settings are null.";
                return false;
            }

            AgentSettings normalized = settings.Clone();
            if (!AgentProjectSettingsStore.Save(ProjectRoot, normalized, out error))
            {
                return false;
            }

            bool wasRunning = IsServerRunning;
            _settings = normalized;
            _loadedRoot = ProjectRoot;
            _session.Configure(normalized.Agents, normalized.SelectedAgent, normalized.Mode);
            if (!normalized.EnableMcpServer)
            {
                StopServer();
            }
            else if (wasRunning || normalized.AutoStartServer)
            {
                StopServer();
                SyncWithProject();
            }

            return true;
        }

        /// <summary>Starts the embedded HTTP MCP server on the configured host and port.</summary>
        public bool StartServer(out string error)
        {
            error = string.Empty;
            LastError = string.Empty;
            if (OperatingSystem.IsBrowser() || Engine2DPlatform.IsBrowser())
            {
                error = "The MCP HTTP server is only available in desktop hosts.";
                LastError = error;
                return false;
            }

            if (!IsExtensionEnabled())
            {
                error = "The ai.agent extension is disabled for this project.";
                LastError = error;
                return false;
            }

            if (!_settings.EnableMcpServer)
            {
                error = "The MCP server is disabled in project.agent.json.";
                LastError = error;
                return false;
            }

            if (IsServerRunning)
            {
                return true;
            }

            string projectRoot = ResolveProjectRoot();
            AlisMcpToolProvider provider = new AlisMcpToolProvider(projectRoot, _settings, OnProjectChanged, _editorAutomation);
            int startPort = _settings.Port;
            string lastError = string.Empty;
            for (int offset = 0; offset < 10 && startPort + offset <= 65535; offset++)
            {
                int candidatePort = startPort + offset;
                McpServer mcpServer = provider.CreateServer();
                McpHttpServer server = new McpHttpServer(mcpServer, _settings.Host, candidatePort, _settings.AuthToken);
                if (server.Start(out lastError))
                {
                    _server = server;
                    _serverToken = _settings.AuthToken;
                    LastError = string.Empty;
                    return true;
                }

                server.Dispose();
            }

            error = string.IsNullOrEmpty(lastError) ? "Could not start MCP server." : lastError;
            LastError = error;
            return false;
        }

        /// <summary>Stops the embedded HTTP MCP server when running.</summary>
        public void StopServer()
        {
            McpHttpServer server = _server;
            _server = null;
            _serverToken = string.Empty;
            if (server != null)
            {
                try
                {
                    server.Dispose();
                }
                catch
                {
                    // Best-effort shutdown.
                }
            }
        }

        /// <summary>Selects the active assistant agent and persists the choice.</summary>
        public bool SelectAgent(string agentId, out string error)
        {
            error = string.Empty;
            if (!_session.SelectAgent(agentId))
            {
                error = "Agent not found: " + (agentId ?? string.Empty);
                return false;
            }

            return PersistSessionSettings(out error);
        }

        /// <summary>Sets the selected assistant mode and persists the choice.</summary>
        public bool SetMode(string mode, out string error)
        {
            error = string.Empty;
            _session.SetMode(mode);
            return PersistSessionSettings(out error);
        }

        /// <summary>Adds or updates a custom agent profile and persists it.</summary>
        public bool SaveCustomAgent(AgentProfile profile, out string error)
        {
            if (!_session.AddOrUpdateAgent(profile, out error))
            {
                return false;
            }

            return PersistSessionSettings(out error);
        }

        /// <summary>Removes a custom agent profile and persists the change.</summary>
        public bool RemoveCustomAgent(string agentId, out string error)
        {
            if (!_session.RemoveAgent(agentId, out error))
            {
                return false;
            }

            return PersistSessionSettings(out error);
        }

        /// <summary>
        ///     Starts an asynchronous AI assistant task using the configured OpenAI-compatible
        ///     provider and the in-process Alis MCP tool registry.
        /// </summary>
        public bool RunTask(string prompt, out string error)
        {
            error = string.Empty;
            if (!IsExtensionEnabled())
            {
                error = "The ai.agent extension is disabled for this project.";
                return false;
            }

            if (_session.IsRunning)
            {
                error = "An agent task is already running.";
                return false;
            }

            string text = (prompt ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                error = "Enter a task prompt for the agent.";
                return false;
            }

            if (!_session.BeginTask(text, _session.ActiveAgentId))
            {
                error = "Could not start the agent task.";
                return false;
            }

            PersistSessionSettings(out _);
            AgentSettings snapshot = _settings.Clone();
            string projectRoot = ResolveProjectRoot();
            string systemPrompt = _session.BuildSystemPrompt(projectRoot, ServerUrl);
            string mode = _session.Mode;
            List<AgentChatMessage> history = _session.GetMessages();
            AlisMcpToolProvider provider = new AlisMcpToolProvider(projectRoot, snapshot, OnProjectChanged, _editorAutomation);
            McpToolRegistry registry = provider.CreateRegistry();
            CancellationTokenSource cancellation = new CancellationTokenSource();
            lock (_taskGate)
            {
                _taskCancellation = cancellation;
            }

            string processDetail = text.Length > 180 ? text.Substring(0, 177) + "..." : text;
            BackgroundProcess tracked = _spaceWork?.BackgroundProcesses?.Begin(Loc.T("AI agent task"),
                Loc.T("Running assistant task..."), processDetail, true, false);
            int processId = tracked != null ? tracked.Id : 0;
            Task.Run(() => RunTaskCore(systemPrompt, snapshot, mode, history, registry, cancellation,
                processId));
            return true;
        }

        /// <summary>
        ///     Creates a complete playable game scaffold directly from a prompt without calling a
        ///     model provider, using the same prompt-to-game tool exposed through MCP.
        /// </summary>
        public bool ScaffoldGameFromPrompt(string prompt, out string error)
        {
            error = string.Empty;
            if (!IsExtensionEnabled())
            {
                error = "The ai.agent extension is disabled for this project.";
                return false;
            }

            string text = (prompt ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                error = "Enter a prompt describing the game to create.";
                return false;
            }

            AlisMcpToolProvider provider = new AlisMcpToolProvider(ResolveProjectRoot(), _settings, OnProjectChanged, _editorAutomation);
            McpToolResult result = provider.CreateRegistry().Call("create_game_from_prompt",
                new Dictionary<string, object>(StringComparer.Ordinal) {["prompt"] = text});
            if (result.IsError)
            {
                error = result.Text;
                return false;
            }

            Dictionary<string, object> payload = AgentJson.AsObject(AgentJson.ParseOrNull(result.Text));
            string summary = payload != null ? AgentJson.GetString(payload, "summary", result.Text) : result.Text;
            _session.AppendSystemMessage("Created a playable game from the prompt. " + summary);
            return true;
        }

        /// <summary>Cancels the active assistant task, if any.</summary>
        public bool CancelTask()
        {
            CancellationTokenSource cancellation;
            lock (_taskGate)
            {
                cancellation = _taskCancellation;
            }

            if (cancellation == null)
            {
                return false;
            }

            try
            {
                cancellation.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // The task already finished.
            }

            _session.CancelTask("Task cancelled.");
            return true;
        }

        private void RunTaskCore(string systemPrompt, AgentSettings settings, string mode,
            List<AgentChatMessage> history, McpToolRegistry registry, CancellationTokenSource cancellation,
            int processId)
        {
            CancellationToken token = cancellation.Token;
            string finalStatus;
            try
            {
                using OpenAiCompatibleAgentRunner runner = RunnerFactory != null
                    ? RunnerFactory(settings)
                    : new OpenAiCompatibleAgentRunner(settings);
                runner.ToolPolicy = AgentToolPolicy.ForMode(mode);
                AgentRunResult result = runner.Run(systemPrompt, history, registry, OnToolInvoked, token);
                if (token.IsCancellationRequested)
                {
                    _session.CancelTask("Task cancelled.");
                    finalStatus = "Agent task cancelled.";
                }
                else if (result.Success)
                {
                    string content = string.IsNullOrWhiteSpace(result.Content)
                        ? "(The model returned an empty response.)"
                        : result.Content;
                    _session.AppendAssistantMessage(content);
                    finalStatus = "Agent finished with " + result.ToolCalls + " tool call(s).";
                    _session.CompleteTask(finalStatus);
                }
                else
                {
                    _session.FailTask(result.Error);
                    finalStatus = "Agent task failed: " + result.Error;
                }
            }
            catch (OperationCanceledException)
            {
                _session.CancelTask("Task cancelled.");
                finalStatus = "Agent task cancelled.";
            }
            catch (Exception exception)
            {
                _session.FailTask(exception.Message);
                finalStatus = "Agent task failed: " + exception.Message;
            }
            finally
            {
                lock (_taskGate)
                {
                    if (ReferenceEquals(_taskCancellation, cancellation))
                    {
                        _taskCancellation = null;
                    }
                }

                cancellation.Dispose();
            }

            if (processId != 0 && _spaceWork?.BackgroundProcesses != null)
            {
                if (_session.State == AgentTaskState.Completed)
                {
                    _spaceWork.BackgroundProcesses.Complete(processId, finalStatus);
                }
                else if (_session.State == AgentTaskState.Cancelled)
                {
                    _spaceWork.BackgroundProcesses.Cancel(processId, finalStatus);
                }
                else
                {
                    _spaceWork.BackgroundProcesses.Fail(processId, finalStatus);
                }
            }

            EditorAutomationController automation = _editorAutomation;
            if (automation != null)
            {
                automation.Post(() => _spaceWork?.Editor?.SetStatus(finalStatus));
            }
        }

        private void OnToolInvoked(AgentToolInvocation invocation)
        {
            string details = invocation.ResultText ?? string.Empty;
            if (!string.IsNullOrEmpty(invocation.ArgumentsJson) &&
                !string.Equals(invocation.ArgumentsJson, "{}", StringComparison.Ordinal))
            {
                details = "Arguments: " + invocation.ArgumentsJson + "\n" + details;
            }

            _session.RecordToolCall(invocation.ToolName, details, invocation.IsError);
        }

        private bool PersistSessionSettings(out string error)
        {
            error = string.Empty;
            _settings.SelectedAgent = _session.ActiveAgentId;
            _settings.Mode = _session.Mode;
            _settings.Agents = _session.GetCustomAgents();
            _settings.Normalize();
            return AgentProjectSettingsStore.Save(ProjectRoot, _settings, out error);
        }

        /// <summary>Writes or merges the OpenCode configuration for the active project.</summary>
        public bool WriteOpenCodeConfig(bool useRemoteServer, out string configPath, out string error)
        {
            configPath = string.Empty;
            error = string.Empty;
            List<string> command = BuildEngineLaunchCommand();
            return OpenCodeConfigBuilder.WriteConfig(ResolveProjectRoot(), _settings, command, useRemoteServer,
                out configPath, out error);
        }

        /// <summary>Builds the command OpenCode should run for the local stdio MCP server.</summary>
        public static List<string> BuildEngineLaunchCommand()
        {
            List<string> command = new List<string>();
            string processPath = Environment.ProcessPath ?? string.Empty;
            string processName = string.IsNullOrEmpty(processPath)
                ? string.Empty
                : Path.GetFileNameWithoutExtension(processPath);
            bool dotnetHost = string.Equals(processName, "dotnet", StringComparison.OrdinalIgnoreCase) ||
                              string.Equals(processName, "testhost", StringComparison.OrdinalIgnoreCase) ||
                              processName.IndexOf("vstest", StringComparison.OrdinalIgnoreCase) >= 0 ||
                              processName.IndexOf("xunit", StringComparison.OrdinalIgnoreCase) >= 0;
            string dllPath = Path.Combine(AppContext.BaseDirectory, "Alis.App.Engine.dll");
            if (!File.Exists(dllPath))
            {
                dllPath = Path.Combine(AppContext.BaseDirectory, "Alis.App.Engine.Test.dll");
            }

            if (dotnetHost)
            {
                string host = string.IsNullOrEmpty(processPath) ? "dotnet" : processPath;
                command.Add(host);
                if (File.Exists(dllPath))
                {
                    command.Add(dllPath);
                }
            }
            else if (!string.IsNullOrEmpty(processPath) && File.Exists(processPath))
            {
                command.Add(processPath);
            }
            else if (File.Exists(dllPath))
            {
                command.Add("dotnet");
                command.Add(dllPath);
            }
            else
            {
                command.Add("Alis.App.Engine");
            }

            return command;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            CancelTask();
            StopServer();
            _editorAutomation?.Dispose();
        }

        private string ResolveProjectRoot()
        {
            string root = ProjectRoot;
            if (string.IsNullOrWhiteSpace(root) || root.StartsWith("/alis/", StringComparison.Ordinal))
            {
                return Environment.CurrentDirectory;
            }

            return Path.GetFullPath(root);
        }

        private void OnProjectChanged()
        {
            void ApplyProjectRefresh()
            {
                try
                {
                    _spaceWork?.RefreshExtensionStates(true);
                    _spaceWork?.ScriptEditorWindow?.RefreshFromDisk();
                    _spaceWork?.AssetsWindow?.RefreshAssets(false);
                    _spaceWork?.Editor?.SetStatus("Agent updated project files.");
                }
                catch
                {
                    // UI refreshes are best-effort.
                }
            }

            if (_editorAutomation != null)
            {
                _editorAutomation.Post(ApplyProjectRefresh);
            }
            else
            {
                ApplyProjectRefresh();
            }
        }
    }
}
#endif
