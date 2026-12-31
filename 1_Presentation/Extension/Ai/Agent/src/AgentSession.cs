using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Alis.Extension.Ai.Agent
{
    /// <summary>Identifies the origin and purpose of one transcript entry.</summary>
    public enum AgentMessageKind
    {
        /// <summary>Message written by the user.</summary>
        User,

        /// <summary>Final response written by the assistant.</summary>
        Assistant,

        /// <summary>Engine or role instruction note.</summary>
        System,

        /// <summary>Record of an MCP tool invocation.</summary>
        Tool,

        /// <summary>Error reported while running the task.</summary>
        Error
    }

    /// <summary>Lifecycle state of the active assistant task.</summary>
    public enum AgentTaskState
    {
        /// <summary>No task has been submitted yet.</summary>
        Idle,

        /// <summary>The model is running the task and may call tools.</summary>
        Running,

        /// <summary>The task finished with a final assistant response.</summary>
        Completed,

        /// <summary>The task failed because of a provider, tool or runtime error.</summary>
        Failed,

        /// <summary>The task was cancelled by the user or because the project changed.</summary>
        Cancelled
    }

    /// <summary>One immutable transcript entry shown in the assistant panel.</summary>
    public sealed class AgentChatMessage
    {
        /// <summary>Gets the unique message identifier.</summary>
        public string Id { get; private set; } = string.Empty;

        /// <summary>Gets the message kind.</summary>
        public AgentMessageKind Kind { get; private set; }

        /// <summary>Gets the identifier of the agent that produced or handled the message.</summary>
        public string AgentId { get; private set; } = string.Empty;

        /// <summary>Gets the message text.</summary>
        public string Content { get; private set; } = string.Empty;

        /// <summary>Gets the MCP tool name for tool messages.</summary>
        public string ToolName { get; private set; } = string.Empty;

        /// <summary>Gets the UTC timestamp in ISO 8601 format.</summary>
        public string TimestampUtc { get; private set; } = string.Empty;

        /// <summary>Gets whether the message reports an error.</summary>
        public bool IsError { get; private set; }

        /// <summary>Creates a transcript message.</summary>
        public static AgentChatMessage Create(AgentMessageKind kind, string content, string agentId = "",
            string toolName = "", bool isError = false)
        {
            return new AgentChatMessage
            {
                Id = Guid.NewGuid().ToString("N"),
                Kind = kind,
                Content = content ?? string.Empty,
                AgentId = agentId ?? string.Empty,
                ToolName = toolName ?? string.Empty,
                IsError = isError,
                TimestampUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
            };
        }

        /// <summary>Creates a shallow immutable copy for safe cross-thread reads.</summary>
        public AgentChatMessage Clone()
        {
            return new AgentChatMessage
            {
                Id = Id,
                Kind = Kind,
                AgentId = AgentId,
                Content = Content,
                ToolName = ToolName,
                TimestampUtc = TimestampUtc,
                IsError = IsError
            };
        }

        /// <summary>Restores a transcript message from persisted fields.</summary>
        internal static AgentChatMessage Restore(string id, AgentMessageKind kind, string content, string agentId,
            string toolName, string timestampUtc, bool isError)
        {
            return new AgentChatMessage
            {
                Id = string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id,
                Kind = kind,
                Content = content ?? string.Empty,
                AgentId = agentId ?? string.Empty,
                ToolName = toolName ?? string.Empty,
                TimestampUtc = string.IsNullOrWhiteSpace(timestampUtc)
                    ? DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
                    : timestampUtc,
                IsError = isError
            };
        }
    }

    /// <summary>
    ///     Thread-safe state for the in-engine AI assistant: managed agent profiles, the active
    ///     agent and mode, the conversation transcript and the active task lifecycle.
    /// </summary>
    public sealed class AgentSession
    {
        /// <summary>
        /// The max messages
        /// </summary>
        private const int MaxMessages = 400;
        /// <summary>
        /// The max transcript characters
        /// </summary>
        private const int MaxTranscriptCharacters = 6000;
        /// <summary>
        /// The gate
        /// </summary>
        private readonly object _gate = new object();
        /// <summary>
        /// The agent chat message
        /// </summary>
        private readonly List<AgentChatMessage> _messages = new List<AgentChatMessage>();
        /// <summary>
        /// The create defaults
        /// </summary>
        private List<AgentProfile> _agents = AgentProfileCatalog.CreateDefaults();
        /// <summary>
        /// The assistant id
        /// </summary>
        private string _activeAgentId = AgentProfileCatalog.AssistantId;
        /// <summary>
        /// The build
        /// </summary>
        private string _mode = AgentModes.Build;
        /// <summary>
        /// The idle
        /// </summary>
        private AgentTaskState _state = AgentTaskState.Idle;
        /// <summary>
        /// The default ready status message.
        /// </summary>
        private const string StatusReady = "Ready";
        /// <summary>
        /// The status message
        /// </summary>
        private string _statusMessage = StatusReady;
        /// <summary>
        /// The empty
        /// </summary>
        private string _lastError = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _activePrompt = string.Empty;

        /// <summary>Gets whether a task is currently running.</summary>
        public bool IsRunning
        {
            get
            {
                lock (_gate)
                {
                    return _state == AgentTaskState.Running;
                }
            }
        }

        /// <summary>Gets the active task state.</summary>
        public AgentTaskState State
        {
            get
            {
                lock (_gate)
                {
                    return _state;
                }
            }
        }

        /// <summary>Gets the last status line.</summary>
        public string StatusMessage
        {
            get
            {
                lock (_gate)
                {
                    return _statusMessage;
                }
            }
        }

        /// <summary>Gets the last task error, if any.</summary>
        public string LastError
        {
            get
            {
                lock (_gate)
                {
                    return _lastError;
                }
            }
        }

        /// <summary>Gets the prompt of the active or last task.</summary>
        public string ActivePrompt
        {
            get
            {
                lock (_gate)
                {
                    return _activePrompt;
                }
            }
        }

        /// <summary>Gets the identifier of the selected agent.</summary>
        public string ActiveAgentId
        {
            get
            {
                lock (_gate)
                {
                    return _activeAgentId;
                }
            }
        }

        /// <summary>Gets the selected execution mode.</summary>
        public string Mode
        {
            get
            {
                lock (_gate)
                {
                    return _mode;
                }
            }
        }

        /// <summary>Configures managed profiles, selected agent and mode from settings.</summary>
        public void Configure(IEnumerable<AgentProfile> customAgents, string selectedAgent, string mode)
        {
            lock (_gate)
            {
                _agents = AgentProfileCatalog.Merge(AgentProfileCatalog.SanitizeCustom(customAgents));
                _activeAgentId = FindProfileId(_agents, selectedAgent);
                _mode = AgentModes.Normalize(string.IsNullOrWhiteSpace(mode)
                    ? AgentProfileCatalog.Find(_agents, _activeAgentId).Mode
                    : mode);
            }
        }

        /// <summary>Returns snapshots of every available agent profile.</summary>
        public List<AgentProfile> GetAgents()
        {
            lock (_gate)
            {
                List<AgentProfile> result = new List<AgentProfile>(_agents.Count);
                for (int i = 0; i < _agents.Count; i++)
                {
                    result.Add(_agents[i].Clone());
                }

                return result;
            }
        }

        /// <summary>Returns the active agent profile snapshot.</summary>
        public AgentProfile GetActiveAgent()
        {
            lock (_gate)
            {
                return AgentProfileCatalog.Find(_agents, _activeAgentId);
            }
        }

        /// <summary>Returns custom (non-built-in) agent profile snapshots for persistence.</summary>
        public List<AgentProfile> GetCustomAgents()
        {
            lock (_gate)
            {
                List<AgentProfile> result = new List<AgentProfile>();
                for (int i = 0; i < _agents.Count; i++)
                {
                    if (!_agents[i].BuiltIn)
                    {
                        result.Add(_agents[i].Clone());
                    }
                }

                return result;
            }
        }

        /// <summary>Returns a snapshot of the conversation transcript.</summary>
        public List<AgentChatMessage> GetMessages()
        {
            lock (_gate)
            {
                List<AgentChatMessage> result = new List<AgentChatMessage>(_messages.Count);
                for (int i = 0; i < _messages.Count; i++)
                {
                    result.Add(_messages[i].Clone());
                }

                return result;
            }
        }

        /// <summary>Selects an existing agent profile by identifier.</summary>
        public bool SelectAgent(string agentId)
        {
            lock (_gate)
            {
                string id = FindProfileId(_agents, agentId, false);
                if (string.IsNullOrEmpty(id))
                {
                    return false;
                }

                _activeAgentId = id;
                return true;
            }
        }

        /// <summary>Sets the execution mode.</summary>
        public void SetMode(string mode)
        {
            lock (_gate)
            {
                _mode = AgentModes.Normalize(mode);
            }
        }

        /// <summary>Adds a custom agent profile or updates an existing profile with the same id.</summary>
        public bool AddOrUpdateAgent(AgentProfile profile, out string error)
        {
            error = string.Empty;
            if (profile == null)
            {
                error = "Agent profile is null.";
                return false;
            }

            AgentProfile normalized = profile.Clone();
            if (string.IsNullOrWhiteSpace(normalized.Name))
            {
                error = "Agent name is required.";
                return false;
            }

            lock (_gate)
            {
                normalized.BuiltIn = false;
                int index = -1;
                for (int i = 0; i < _agents.Count; i++)
                {
                    if (string.Equals(_agents[i].Id, normalized.Id, StringComparison.Ordinal))
                    {
                        index = i;
                        break;
                    }
                }

                if (index >= 0)
                {
                    if (_agents[index].BuiltIn)
                    {
                        error = "Built-in agents cannot be replaced. Choose a different id.";
                        return false;
                    }

                    _agents[index] = normalized;
                }
                else
                {
                    _agents.Add(normalized);
                }

                _activeAgentId = normalized.Id;
                return true;
            }
        }

        /// <summary>Removes a custom agent profile. Built-in agents cannot be removed.</summary>
        public bool RemoveAgent(string agentId, out string error)
        {
            error = string.Empty;
            lock (_gate)
            {
                string id = AgentProfile.NormalizeId(agentId);
                for (int i = 0; i < _agents.Count; i++)
                {
                    if (!string.Equals(_agents[i].Id, id, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (_agents[i].BuiltIn)
                    {
                        error = "Built-in agents cannot be removed.";
                        return false;
                    }

                    _agents.RemoveAt(i);
                    if (string.Equals(_activeAgentId, id, StringComparison.Ordinal))
                    {
                        _activeAgentId = AgentProfileCatalog.AssistantId;
                        _mode = AgentModes.Build;
                    }

                    return true;
                }

                error = "Agent not found: " + id;
                return false;
            }
        }

        /// <summary>Starts a new task and appends the user prompt to the transcript.</summary>
        public bool BeginTask(string prompt, string agentId)
        {
            string text = (prompt ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return false;
            }

            lock (_gate)
            {
                if (_state == AgentTaskState.Running)
                {
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(agentId))
                {
                    string id = FindProfileId(_agents, agentId, false);
                    if (!string.IsNullOrEmpty(id))
                    {
                        _activeAgentId = id;
                    }
                }

                _activePrompt = text;
                _state = AgentTaskState.Running;
                _lastError = string.Empty;
                _statusMessage = "Running " + AgentProfileCatalog.Find(_agents, _activeAgentId).Name + "...";
                AppendLocked(AgentChatMessage.Create(AgentMessageKind.User, text, _activeAgentId));
                return true;
            }
        }

        /// <summary>Appends a final assistant response to the transcript.</summary>
        public void AppendAssistantMessage(string content)
        {
            lock (_gate)
            {
                AppendLocked(AgentChatMessage.Create(AgentMessageKind.Assistant, Trim(content), _activeAgentId));
            }
        }

        /// <summary>Appends a system notice to the transcript.</summary>
        public void AppendSystemMessage(string content)
        {
            lock (_gate)
            {
                AppendLocked(AgentChatMessage.Create(AgentMessageKind.System, Trim(content), _activeAgentId));
            }
        }

        /// <summary>Records one MCP tool invocation and a compact result in the transcript.</summary>
        public void RecordToolCall(string toolName, string resultText, bool isError)
        {
            lock (_gate)
            {
                string name = string.IsNullOrWhiteSpace(toolName) ? "tool" : toolName.Trim();
                string content = Trim(resultText);
                AgentChatMessage message = AgentChatMessage.Create(AgentMessageKind.Tool, content, _activeAgentId,
                    name, isError);
                AppendLocked(message);
                _statusMessage = (isError ? "Tool failed: " : "Called tool: ") + name;
            }
        }

        /// <summary>Marks the active task as completed.</summary>
        public void CompleteTask(string summary = "")
        {
            lock (_gate)
            {
                _state = AgentTaskState.Completed;
                _statusMessage = string.IsNullOrWhiteSpace(summary) ? "Task completed." : summary.Trim();
            }
        }

        /// <summary>Marks the active task as failed and records an error message.</summary>
        public void FailTask(string error)
        {
            lock (_gate)
            {
                _lastError = string.IsNullOrWhiteSpace(error) ? "Task failed." : error.Trim();
                _state = AgentTaskState.Failed;
                _statusMessage = "Task failed.";
                AppendLocked(AgentChatMessage.Create(AgentMessageKind.Error, Trim(_lastError), _activeAgentId,
                    string.Empty, true));
            }
        }

        /// <summary>Marks the active task as cancelled.</summary>
        public void CancelTask(string reason = "")
        {
            lock (_gate)
            {
                if (_state == AgentTaskState.Running)
                {
                    _state = AgentTaskState.Cancelled;
                    _statusMessage = string.IsNullOrWhiteSpace(reason) ? "Task cancelled." : reason.Trim();
                }
            }
        }

        /// <summary>Clears the transcript when no task is running.</summary>
        public bool ClearMessages()
        {
            lock (_gate)
            {
                if (_state == AgentTaskState.Running)
                {
                    return false;
                }

                _messages.Clear();
                _state = AgentTaskState.Idle;
                _statusMessage = StatusReady;
                _lastError = string.Empty;
                _activePrompt = string.Empty;
                return true;
            }
        }

        /// <summary>Serializes the current transcript as JSON.</summary>
        public string ExportTranscript()
        {
            return AgentTranscriptCodec.Serialize(GetMessages());
        }

        /// <summary>Replaces the transcript with messages parsed from a JSON transcript document.</summary>
        public bool ImportTranscript(string json, out string error)
        {
            error = string.Empty;
            if (!AgentTranscriptCodec.TryDeserialize(json, out List<AgentChatMessage> messages, out error))
            {
                return false;
            }

            lock (_gate)
            {
                if (_state == AgentTaskState.Running)
                {
                    error = "Cannot load a transcript while an agent task is running.";
                    return false;
                }

                _messages.Clear();
                int start = messages.Count > MaxMessages ? messages.Count - MaxMessages : 0;
                for (int i = start; i < messages.Count; i++)
                {
                    _messages.Add(messages[i].Clone());
                }

                _state = AgentTaskState.Idle;
                _statusMessage = messages.Count == 0 ? StatusReady : "Transcript loaded.";
                _lastError = string.Empty;
                _activePrompt = string.Empty;
            }

            return true;
        }

        /// <summary>Writes the current transcript to a JSON file.</summary>
        public bool SaveTranscript(string path, out string error)
        {
            return AgentTranscriptCodec.Save(path, GetMessages(), out error);
        }

        /// <summary>Loads a transcript from a JSON file when no task is running.</summary>
        public bool LoadTranscript(string path, out string error)
        {
            if (!AgentTranscriptCodec.TryLoad(path, out List<AgentChatMessage> messages, out error))
            {
                return false;
            }

            lock (_gate)
            {
                if (_state == AgentTaskState.Running)
                {
                    error = "Cannot load a transcript while an agent task is running.";
                    return false;
                }

                _messages.Clear();
                int start = messages.Count > MaxMessages ? messages.Count - MaxMessages : 0;
                for (int i = start; i < messages.Count; i++)
                {
                    _messages.Add(messages[i].Clone());
                }

                _state = AgentTaskState.Idle;
                _statusMessage = messages.Count == 0 ? StatusReady : "Transcript loaded.";
                _lastError = string.Empty;
                _activePrompt = string.Empty;
            }

            return true;
        }

        /// <summary>
        ///     Builds the system prompt sent to the model, combining the active agent profile,
        ///     the selected mode, the project root, MCP endpoint and the game creation workflow.
        /// </summary>
        public string BuildSystemPrompt(string projectRoot, string mcpServerUrl = "")
        {
            AgentProfile active;
            string mode;
            lock (_gate)
            {
                active = AgentProfileCatalog.Find(_agents, _activeAgentId);
                mode = _mode;
            }

            StringBuilder builder = new StringBuilder(2048);
            builder.Append("You are ").Append(active.Name).Append(", an AI agent inside the Alis Engine editor. ");
            builder.Append(active.Description).Append('\n');
            builder.Append("Active agent: ").Append(active.Id).Append('\n');
            builder.Append("Mode: ").Append(AgentModes.GetLabel(mode)).Append('\n');
            if (!string.IsNullOrWhiteSpace(projectRoot))
            {
                builder.Append("Project root: ").Append(projectRoot.Trim()).Append('\n');
            }

            if (!string.IsNullOrWhiteSpace(mcpServerUrl))
            {
                builder.Append("Embedded MCP server: ").Append(mcpServerUrl.Trim()).Append('\n');
            }

            switch (AgentModes.Normalize(mode))
            {
                case AgentModes.Ask:
                    builder.Append("In Ask mode, inspect and explain. Do not edit project files or change the editor layout unless the user explicitly asks.\n");
                    break;
                case AgentModes.Plan:
                    builder.Append("In Plan mode, analyze the project and propose a concrete implementation plan. Prefer read-only tools; only edit when the user explicitly requests implementation.\n");
                    break;
                default:
                    builder.Append("In Build mode, carry the task through: call the MCP tools, edit scripts and scenes, validate them, arrange windows and test the result in play mode.\n");
                    break;
            }

            builder.Append("Editor automation tools: list_windows, get_editor_state, show_window, hide_window, toggle_window, ");
            builder.Append("set_window_visibility, move_window, show_all_windows, reset_layout, apply_layout_preset, execute_menu_action, ");
            builder.Append("set_play_state, open_scene and save_scene. Use apply_layout_preset with game-dev, coding, play or default ");
            builder.Append("to rearrange the whole workspace, or move_window to dock a single tool window on the left or right ");
            builder.Append("sidebar and top or bottom section.\n");
            builder.Append("Game creation tools: create_game_from_prompt generates a complete playable scene and starter C# script ");
            builder.Append("from a prompt; refine it with write_script, write_file and write_scene, verify with validate_scene ");
            builder.Append("and scene_summary, then open_scene and set_play_state play.\n");
            if (!string.IsNullOrWhiteSpace(active.SystemPrompt))
            {
                builder.Append("Role instructions:\n").Append(active.SystemPrompt.Trim()).Append('\n');
            }

            return builder.ToString();
        }

        /// <summary>
        /// Appends the locked using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        private void AppendLocked(AgentChatMessage message)
        {
            _messages.Add(message);
            while (_messages.Count > MaxMessages)
            {
                _messages.RemoveAt(0);
            }
        }

        /// <summary>
        /// Finds the profile id using the specified agents
        /// </summary>
        /// <param name="agents">The agents</param>
        /// <param name="agentId">The agent id</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The string</returns>
        private static string FindProfileId(List<AgentProfile> agents, string agentId, bool fallback = true)
        {
            string id = AgentProfile.NormalizeId(agentId);
            for (int i = 0; i < agents.Count; i++)
            {
                if (string.Equals(agents[i].Id, id, StringComparison.Ordinal))
                {
                    return id;
                }
            }

            return fallback ? AgentProfileCatalog.AssistantId : string.Empty;
        }

        /// <summary>
        /// Trims the text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The string</returns>
        private static string Trim(string text)
        {
            string value = text ?? string.Empty;
            if (value.Length <= MaxTranscriptCharacters)
            {
                return value;
            }

            int keep = MaxTranscriptCharacters / 2;
            return value.Substring(0, keep) + "\n... (truncated) ...\n" +
                   value.Substring(value.Length - keep);
        }
    }
}
