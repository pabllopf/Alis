using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;

namespace Alis.Extension.Ai.Agent
{
    /// <summary>Records one MCP tool execution performed while an AI task is running.</summary>
    public sealed class AgentToolInvocation
    {
        /// <summary>Gets the MCP tool name as called by the model.</summary>
        public string ToolName { get; internal set; } = string.Empty;

        /// <summary>Gets the JSON arguments supplied by the model.</summary>
        public string ArgumentsJson { get; internal set; } = string.Empty;

        /// <summary>Gets the text result returned to the model.</summary>
        public string ResultText { get; internal set; } = string.Empty;

        /// <summary>Gets whether the tool returned an error.</summary>
        public bool IsError { get; internal set; }

        /// <summary>Gets the one-based model round in which the tool ran.</summary>
        public int Round { get; internal set; }
    }

    /// <summary>Outcome of one in-engine AI task run.</summary>
    public sealed class AgentRunResult
    {
        /// <summary>Gets whether the task produced a final assistant response.</summary>
        public bool Success { get; internal set; }

        /// <summary>Gets the final assistant text.</summary>
        public string Content { get; internal set; } = string.Empty;

        /// <summary>Gets the failure reason when <see cref="Success" /> is false.</summary>
        public string Error { get; internal set; } = string.Empty;

        /// <summary>Gets the number of MCP tool calls executed for the task.</summary>
        public int ToolCalls { get; internal set; }

        /// <summary>Creates a successful result.</summary>
        public static AgentRunResult Ok(string content, int toolCalls)
        {
            return new AgentRunResult {Success = true, Content = content ?? string.Empty, ToolCalls = toolCalls};
        }

        /// <summary>Creates a failed result.</summary>
        public static AgentRunResult Fail(string error, int toolCalls = 0)
        {
            return new AgentRunResult
            {
                Success = false,
                Error = string.IsNullOrWhiteSpace(error) ? "Agent run failed." : error,
                ToolCalls = toolCalls
            };
        }
    }

    /// <summary>
    ///     Per-agent allow/deny policy for MCP tools. Policies can restrict agents in Ask/Plan
    ///     modes or limit custom profiles to a curated tool set while keeping Build unrestricted.
    /// </summary>
    public sealed class AgentToolPolicy
    {
        /// <summary>
        /// The gate
        /// </summary>
        private readonly object _gate = new object();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly HashSet<string> _allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly HashSet<string> _denied = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The allow all by default
        /// </summary>
        private bool _allowAllByDefault;

        /// <summary>Initializes an unrestricted allow-all policy.</summary>
        public AgentToolPolicy()
            : this(true)
        {
        }

        /// <summary>Initializes a policy with the desired default decision.</summary>
        public AgentToolPolicy(bool allowAllByDefault)
        {
            _allowAllByDefault = allowAllByDefault;
        }

        /// <summary>Gets whether tools not listed in the allow/deny sets are permitted.</summary>
        public bool AllowAllByDefault
        {
            get
            {
                lock (_gate)
                {
                    return _allowAllByDefault;
                }
            }

            set
            {
                lock (_gate)
                {
                    _allowAllByDefault = value;
                }
            }
        }

        /// <summary>Creates an unrestricted policy that allows every registered tool.</summary>
        public static AgentToolPolicy AllowAll()
        {
            return new AgentToolPolicy(true);
        }

        /// <summary>Creates a policy that only allows explicitly listed tools.</summary>
        public static AgentToolPolicy AllowOnly(params string[] toolNames)
        {
            AgentToolPolicy policy = new AgentToolPolicy(false);
            policy.Allow(toolNames);
            return policy;
        }

        /// <summary>
        ///     Creates the default policy for an assistant mode. Ask and Plan modes block project
        ///     and editor mutation tools; Build mode allows every registered tool.
        /// </summary>
        public static AgentToolPolicy ForMode(string mode)
        {
            string normalized = AgentModes.Normalize(mode);
            if (normalized == AgentModes.Build)
            {
                return AllowAll();
            }

            return new AgentToolPolicy(true).Deny(
                "write_file", "delete_file", "create_directory",
                "write_script", "create_script", "delete_script",
                "write_scene", "delete_scene",
                "set_extension", "create_game_from_prompt",
                "show_window", "focus_window", "hide_window", "toggle_window", "set_window_visibility",
                "move_window", "show_all_windows", "reset_layout", "apply_layout_preset",
                "execute_menu_action", "set_play_state", "open_scene", "save_scene");
        }

        /// <summary>Allows one or more tool names.</summary>
        public AgentToolPolicy Allow(params string[] toolNames)
        {
            lock (_gate)
            {
                AddNames(_allowed, toolNames);
                RemoveNames(_denied, toolNames);
            }

            return this;
        }

        /// <summary>Denies one or more tool names.</summary>
        public AgentToolPolicy Deny(params string[] toolNames)
        {
            lock (_gate)
            {
                AddNames(_denied, toolNames);
                RemoveNames(_allowed, toolNames);
            }

            return this;
        }

        /// <summary>Clears explicit overrides and restores the default decision.</summary>
        public AgentToolPolicy Clear()
        {
            lock (_gate)
            {
                _allowed.Clear();
                _denied.Clear();
            }

            return this;
        }

        /// <summary>Returns whether a normalized tool name is allowed by this policy.</summary>
        public bool IsAllowed(string toolName)
        {
            string name = NormalizeToolName(toolName);
            lock (_gate)
            {
                if (_denied.Contains(name))
                {
                    return false;
                }

                if (_allowed.Contains(name))
                {
                    return true;
                }

                return _allowAllByDefault;
            }
        }

        /// <summary>Returns copies of the registry definitions accepted by this policy.</summary>
        public List<McpToolDefinition> Filter(McpToolRegistry registry)
        {
            List<McpToolDefinition> result = new List<McpToolDefinition>();
            if (registry == null)
            {
                return result;
            }

            for (int i = 0; i < registry.Definitions.Count; i++)
            {
                McpToolDefinition definition = registry.Definitions[i];
                if (definition != null && IsAllowed(definition.Name))
                {
                    result.Add(definition);
                }
            }

            return result;
        }

        /// <summary>Normalizes model-supplied tool names, including OpenCode <c>alis_</c> prefixes.</summary>
        public static string NormalizeToolName(string toolName)
        {
            return OpenAiCompatibleAgentRunner.NormalizeToolName(toolName);
        }

        /// <summary>
        /// Adds the names using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        /// <param name="toolNames">The tool names</param>
        private static void AddNames(HashSet<string> target, string[] toolNames)
        {
            if (toolNames == null)
            {
                return;
            }

            for (int i = 0; i < toolNames.Length; i++)
            {
                string normalized = NormalizeToolName(toolNames[i]);
                if (!string.IsNullOrEmpty(normalized))
                {
                    target.Add(normalized);
                }
            }
        }

        /// <summary>
        /// Removes the names using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        /// <param name="toolNames">The tool names</param>
        private static void RemoveNames(HashSet<string> target, string[] toolNames)
        {
            if (toolNames == null)
            {
                return;
            }

            for (int i = 0; i < toolNames.Length; i++)
            {
                string normalized = NormalizeToolName(toolNames[i]);
                if (!string.IsNullOrEmpty(normalized))
                {
                    target.Remove(normalized);
                }
            }
        }
    }

    /// <summary>
    ///     OpenAI-compatible chat-completions runner that executes model tool calls in-process
    ///     against the Alis MCP tool registry. Works with Ollama, LM Studio, vLLM and any
    ///     OpenAI-compatible local or hosted endpoint. The chat transport can be replaced by
    ///     any <see cref="IAgentChatClient" /> implementation.
    /// </summary>
    public sealed class OpenAiCompatibleAgentRunner : IDisposable
    {
        /// <summary>Maximum number of tool-call rounds before the run is aborted.</summary>
        public const int MaxToolRounds = 16;

        /// <summary>
        /// The settings
        /// </summary>
        private readonly AgentSettings _settings;
        /// <summary>
        /// The chat client
        /// </summary>
        private readonly IAgentChatClient _chatClient;
        /// <summary>
        /// The owns client
        /// </summary>
        private readonly bool _ownsClient;
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;

        /// <summary>Initializes a runner for the supplied agent settings.</summary>
        public OpenAiCompatibleAgentRunner(AgentSettings settings, HttpMessageHandler handler = null)
        {
            _settings = (settings ?? new AgentSettings()).Clone();
            _settings.Normalize();
            _chatClient = new OpenAiCompatibleChatClient(_settings, handler);
            _ownsClient = true;
        }

        /// <summary>Initializes a runner around a custom chat client implementation.</summary>
        public OpenAiCompatibleAgentRunner(IAgentChatClient chatClient, AgentSettings settings = null)
        {
            _chatClient = chatClient ?? throw new ArgumentNullException(nameof(chatClient));
            _settings = (settings ?? new AgentSettings()).Clone();
            _settings.Normalize();
            _ownsClient = false;
        }

        /// <summary>Gets the chat-completions endpoint derived from the configured base URL.</summary>
        public Uri EndpointUrl => _chatClient.EndpointUrl;

        /// <summary>Gets the model listing endpoint derived from the configured base URL.</summary>
        public Uri ModelsEndpointUrl => _chatClient.ModelsEndpointUrl;

        /// <summary>Gets the normalized settings used by this runner.</summary>
        public AgentSettings Settings => _settings.Clone();

        /// <summary>Gets or sets the tool allow/deny policy applied to model tool calls.</summary>
        public AgentToolPolicy ToolPolicy { get; set; } = AgentToolPolicy.AllowAll();

        /// <summary>Lists models exposed by the configured provider.</summary>
        public bool TryListModels(out List<AgentModelInfo> models, out string error)
        {
            if (_disposed)
            {
                models = new List<AgentModelInfo>();
                error = "The agent runner has been disposed.";
                return false;
            }

            return _chatClient.TryListModels(out models, out error);
        }

        /// <summary>
        ///     Runs one model turn loop: sends the conversation and tool catalog, executes
        ///     requested MCP tools, feeds results back to the model and returns the final answer.
        /// </summary>
        public AgentRunResult Run(string systemPrompt, IReadOnlyList<AgentChatMessage> history,
            McpToolRegistry registry, Action<AgentToolInvocation> onToolCall, CancellationToken cancellationToken)
        {
            if (_disposed)
            {
                return AgentRunResult.Fail("The agent runner has been disposed.");
            }

            if (registry == null)
            {
                return AgentRunResult.Fail("No MCP tool registry is available.");
            }

            List<AgentChatCompletionMessage> messages = BuildCompletionMessages(systemPrompt, history);
            List<object> tools = BuildTools(registry, ToolPolicy);
            int toolCalls = 0;
            for (int round = 1; round <= MaxToolRounds; round++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                AgentChatResponse response = _chatClient.Chat(CreateCompletionRequest(messages, tools),
                    cancellationToken);
                if (!response.Success)
                {
                    return AgentRunResult.Fail(response.Error, toolCalls);
                }

                List<AgentToolCallRequest> requestedTools = response.ToolCalls;
                if (requestedTools == null || requestedTools.Count == 0)
                {
                    return AgentRunResult.Ok(response.Content, toolCalls);
                }

                AddAssistantToolCallMessage(messages, response.Content, requestedTools);
                ExecuteToolCalls(messages, requestedTools, registry, onToolCall, round,
                    ref toolCalls , cancellationToken);
            }

            return AgentRunResult.Fail("The model exceeded the maximum number of tool rounds (" + MaxToolRounds + ").", toolCalls);
        }

        /// <summary>Creates the chat completion request for the current model, messages and tools.</summary>
        private AgentChatCompletionRequest CreateCompletionRequest(List<AgentChatCompletionMessage> messages,
            List<object> tools)
        {
            return new AgentChatCompletionRequest
            {
                Model = string.IsNullOrWhiteSpace(_settings.Model) ? "qwen3:8b" : _settings.Model,
                Messages = messages,
                Tools = tools,
                ToolChoice = "auto"
            };
        }

        /// <summary>Adds the assistant message carrying requested tool calls to the transcript.</summary>
        private static void AddAssistantToolCallMessage(List<AgentChatCompletionMessage> messages, string content,
            List<AgentToolCallRequest> requestedTools)
        {
            string assistantContent = string.IsNullOrEmpty(content) ? null : content;
            messages.Add(new AgentChatCompletionMessage
            {
                Role = "assistant",
                Content = assistantContent,
                ToolCalls = new List<AgentToolCallRequest>(requestedTools)
            });
        }

        /// <summary>Executes all requested tool calls and appends their results to the transcript.</summary>
        private void ExecuteToolCalls(List<AgentChatCompletionMessage> messages,
            List<AgentToolCallRequest> requestedTools, McpToolRegistry registry,
            Action<AgentToolInvocation> onToolCall, int round,
            ref int toolCalls, CancellationToken cancellationToken)
        {
            for (int i = 0; i < requestedTools.Count; i++)
            {
                AgentToolCallRequest call = requestedTools[i];
                if (call != null)
                {
                    ExecuteToolCall(messages, call, registry, onToolCall, round, i,
                        ref toolCalls, cancellationToken);
                }
            }
        }

        /// <summary>Executes one requested tool call and records its transcript entry.</summary>
        private void ExecuteToolCall(List<AgentChatCompletionMessage> messages, AgentToolCallRequest call,
            McpToolRegistry registry, Action<AgentToolInvocation> onToolCall,
            int round, int index, ref int toolCalls, CancellationToken cancellationToken)
        {
            string callId = string.IsNullOrWhiteSpace(call.Id)
                ? "call_" + round.ToString() + "_" + index.ToString()
                : call.Id;
            string argumentsJson = string.IsNullOrWhiteSpace(call.ArgumentsJson) ? "{}" : call.ArgumentsJson;
            Dictionary<string, object> arguments = ParseArguments(argumentsJson);
            string normalizedTool = NormalizeToolName(call.Name);
            cancellationToken.ThrowIfCancellationRequested();
            McpToolResult toolResult = ResolveToolResult(normalizedTool, arguments, registry);
            toolCalls++;
            string resultText = toolResult.Text ?? string.Empty;
            onToolCall?.Invoke(new AgentToolInvocation
            {
                ToolName = normalizedTool,
                ArgumentsJson = argumentsJson,
                ResultText = resultText,
                IsError = toolResult.IsError,
                Round = round
            });
            messages.Add(new AgentChatCompletionMessage
            {
                Role = "tool",
                ToolCallId = callId,
                Content = resultText
            });
        }

        /// <summary>Applies the active tool policy and invokes the registry when allowed.</summary>
        private McpToolResult ResolveToolResult(string normalizedTool, Dictionary<string, object> arguments,
            McpToolRegistry registry)
        {
            AgentToolPolicy policy = ToolPolicy;
            if (policy != null && !policy.IsAllowed(normalizedTool))
            {
                return McpToolResult.Error("Tool '" + normalizedTool +
                                           "' is not allowed by the active agent policy.");
            }

            return registry.Call(normalizedTool, arguments);
        }

        /// <summary>Builds the OpenAI-compatible message array from transcript entries.</summary>
        public static List<object> BuildMessages(string systemPrompt, IReadOnlyList<AgentChatMessage> history)
        {
            List<AgentChatCompletionMessage> messages = BuildCompletionMessages(systemPrompt, history);
            List<object> result = new List<object>(messages.Count);
            for (int i = 0; i < messages.Count; i++)
            {
                result.Add(messages[i].ToJson());
            }

            return result;
        }

        /// <summary>Builds strongly typed completion messages from transcript entries.</summary>
        public static List<AgentChatCompletionMessage> BuildCompletionMessages(string systemPrompt,
            IReadOnlyList<AgentChatMessage> history)
        {
            List<AgentChatCompletionMessage> messages = new List<AgentChatCompletionMessage>();
            if (!string.IsNullOrWhiteSpace(systemPrompt))
            {
                messages.Add(new AgentChatCompletionMessage {Role = "system", Content = systemPrompt});
            }

            if (history != null)
            {
                for (int i = 0; i < history.Count; i++)
                {
                    AgentChatMessage message = history[i];
                    if (message == null)
                    {
                        continue;
                    }

                    string role;
                    if (message.Kind == AgentMessageKind.User)
                    {
                        role = "user";
                    }
                    else if (message.Kind == AgentMessageKind.Assistant)
                    {
                        role = "assistant";
                    }
                    else
                    {
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(message.Content))
                    {
                        continue;
                    }

                    messages.Add(new AgentChatCompletionMessage {Role = role, Content = message.Content});
                }
            }

            return messages;
        }

        /// <summary>Converts registered MCP tools into OpenAI function tool declarations.</summary>
        public static List<object> BuildTools(McpToolRegistry registry)
        {
            return BuildTools(registry, null);
        }

        /// <summary>Converts the registry tools accepted by a policy into OpenAI function declarations.</summary>
        public static List<object> BuildTools(McpToolRegistry registry, AgentToolPolicy policy)
        {
            List<object> tools = new List<object>();
            if (registry == null)
            {
                return tools;
            }

            List<McpToolDefinition> definitions = policy != null
                ? policy.Filter(registry)
                : new List<McpToolDefinition>(registry.Definitions);
            for (int i = 0; i < definitions.Count; i++)
            {
                McpToolDefinition definition = definitions[i];
                tools.Add(new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["type"] = "function",
                    ["function"] = new Dictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["name"] = definition.Name,
                        ["description"] = definition.Description,
                        ["parameters"] = definition.InputSchema
                    }
                });
            }

            return tools;
        }

        /// <summary>Normalizes model-supplied tool names, including OpenCode <c>alis_</c> prefixes.</summary>
        public static string NormalizeToolName(string toolName)
        {
            string name = (toolName ?? string.Empty).Trim();
            if (name.StartsWith("alis_", StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring("alis_".Length);
            }

            return name;
        }

        /// <summary>
        /// Parses the arguments using the specified arguments json
        /// </summary>
        /// <param name="argumentsJson">The arguments json</param>
        /// <returns>A dictionary of string and object</returns>
        private static Dictionary<string, object> ParseArguments(string argumentsJson)
        {
            if (string.IsNullOrWhiteSpace(argumentsJson))
            {
                return new Dictionary<string, object>(StringComparer.Ordinal);
            }

            if (AgentJson.TryParse(argumentsJson, out object parsed, out _))
            {
                Dictionary<string, object> arguments = AgentJson.AsObject(parsed);
                if (arguments != null)
                {
                    return arguments;
                }
            }

            return new Dictionary<string, object>(StringComparer.Ordinal);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_ownsClient)
            {
                _chatClient.Dispose();
            }
        }
    }
}
