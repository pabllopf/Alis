#if ALIS_EXTENSION_AI_AGENT
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using Alis.Extension.Ai.Agent;

namespace Alis.App.Engine.Agent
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
            return new AgentRunResult {Success = false, Error = error ?? "Agent run failed.", ToolCalls = toolCalls};
        }
    }

    /// <summary>
    ///     OpenAI-compatible chat-completions client that executes model tool calls in-process
    ///     against the Alis MCP tool registry. Works with Ollama, LM Studio, vLLM and any
    ///     OpenAI-compatible local or hosted endpoint.
    /// </summary>
    public sealed class OpenAiCompatibleAgentRunner : IDisposable
    {
        /// <summary>Maximum number of tool-call rounds before the run is aborted.</summary>
        public const int MaxToolRounds = 16;

        private readonly AgentSettings _settings;
        private readonly HttpClient _client;
        private readonly bool _ownsClient;
        private bool _disposed;

        /// <summary>Initializes a runner for the supplied agent settings.</summary>
        public OpenAiCompatibleAgentRunner(AgentSettings settings, HttpMessageHandler handler = null)
        {
            _settings = (settings ?? new AgentSettings()).Clone();
            _settings.Normalize();
            if (handler != null)
            {
                _client = new HttpClient(handler, false);
                _ownsClient = true;
            }
            else
            {
                _client = new HttpClient();
                _ownsClient = true;
            }

            _client.Timeout = TimeSpan.FromMinutes(3);
        }

        /// <summary>Gets the chat-completions endpoint derived from the configured base URL.</summary>
        public string EndpointUrl
        {
            get
            {
                string baseUrl = (_settings.BaseUrl ?? string.Empty).Trim();
                if (baseUrl.Length == 0)
                {
                    baseUrl = AgentSettings.GetDefaultBaseUrl(_settings.Provider);
                }

                baseUrl = baseUrl.TrimEnd('/');
                if (baseUrl.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
                {
                    return baseUrl;
                }

                return baseUrl + "/chat/completions";
            }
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

            List<object> messages = BuildMessages(systemPrompt, history);
            List<object> tools = BuildTools(registry);
            int toolCalls = 0;
            for (int round = 1; round <= MaxToolRounds; round++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Dictionary<string, object> payload = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["model"] = string.IsNullOrWhiteSpace(_settings.Model) ? "qwen3:8b" : _settings.Model,
                    ["messages"] = messages,
                    ["stream"] = false
                };
                if (tools.Count > 0)
                {
                    payload["tools"] = tools;
                    payload["tool_choice"] = "auto";
                }

                string requestBody = AgentJson.Serialize(payload, false);
                if (!SendChatRequest(requestBody, cancellationToken, out Dictionary<string, object> message, out string requestError))
                {
                    return AgentRunResult.Fail(requestError, toolCalls);
                }

                List<object> requestedTools = AgentJson.GetArray(message, "tool_calls");
                if (requestedTools != null && requestedTools.Count > 0)
                {
                    Dictionary<string, object> assistantMessage = new Dictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["role"] = "assistant",
                        ["content"] = AgentJson.GetString(message, "content", null),
                        ["tool_calls"] = AgentJson.Clone(requestedTools)
                    };
                    messages.Add(assistantMessage);
                    for (int i = 0; i < requestedTools.Count; i++)
                    {
                        Dictionary<string, object> call = AgentJson.AsObject(requestedTools[i]);
                        if (call == null)
                        {
                            continue;
                        }

                        string callId = AgentJson.GetString(call, "id", "call_" + round.ToString() + "_" + i.ToString());
                        string toolName = AgentJson.GetString(AgentJson.GetObject(call, "function"), "name", string.Empty);
                        string argumentsJson = ExtractArguments(call);
                        Dictionary<string, object> arguments = ParseArguments(argumentsJson);
                        string normalizedTool = NormalizeToolName(toolName);
                        cancellationToken.ThrowIfCancellationRequested();
                        McpToolResult toolResult = registry.Call(normalizedTool, arguments);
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
                        messages.Add(new Dictionary<string, object>(StringComparer.Ordinal)
                        {
                            ["role"] = "tool",
                            ["tool_call_id"] = callId,
                            ["content"] = resultText
                        });
                    }

                    continue;
                }

                string content = AgentJson.GetString(message, "content", string.Empty);
                return AgentRunResult.Ok(content, toolCalls);
            }

            return AgentRunResult.Fail("The model exceeded the maximum number of tool rounds (" + MaxToolRounds + ").", toolCalls);
        }

        /// <summary>Builds the OpenAI-compatible message array from transcript entries.</summary>
        public static List<object> BuildMessages(string systemPrompt, IReadOnlyList<AgentChatMessage> history)
        {
            List<object> messages = new List<object>();
            if (!string.IsNullOrWhiteSpace(systemPrompt))
            {
                messages.Add(new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["role"] = "system",
                    ["content"] = systemPrompt
                });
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

                    messages.Add(new Dictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["role"] = role,
                        ["content"] = message.Content
                    });
                }
            }

            return messages;
        }

        /// <summary>Converts registered MCP tools into OpenAI function tool declarations.</summary>
        public static List<object> BuildTools(McpToolRegistry registry)
        {
            List<object> tools = new List<object>();
            if (registry == null)
            {
                return tools;
            }

            for (int i = 0; i < registry.Definitions.Count; i++)
            {
                McpToolDefinition definition = registry.Definitions[i];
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

        private bool SendChatRequest(string requestBody, CancellationToken cancellationToken,
            out Dictionary<string, object> message, out string error)
        {
            message = null;
            error = string.Empty;
            try
            {
                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, EndpointUrl);
                request.Content = new StringContent(requestBody, Encoding.UTF8, "application/json");
                if (!string.IsNullOrWhiteSpace(_settings.ApiKey))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.ApiKey);
                }

                using HttpResponseMessage response = _client.Send(request, cancellationToken);
                string body = response.Content != null
                    ? response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                    : string.Empty;
                if (!response.IsSuccessStatusCode)
                {
                    error = "Model request failed (" + (int) response.StatusCode + " " + response.ReasonPhrase + "): " +
                            Excerpt(body);
                    return false;
                }

                if (!AgentJson.TryParse(body, out object parsed, out string parseError))
                {
                    error = "Model response is not valid JSON: " + parseError;
                    return false;
                }

                Dictionary<string, object> root = AgentJson.AsObject(parsed);
                List<object> choices = AgentJson.GetArray(root, "choices");
                if (choices == null || choices.Count == 0)
                {
                    error = "Model response has no choices: " + Excerpt(body);
                    return false;
                }

                Dictionary<string, object> first = AgentJson.AsObject(choices[0]);
                message = AgentJson.GetObject(first, "message");
                if (message == null)
                {
                    error = "Model response has no message: " + Excerpt(body);
                    return false;
                }

                return true;
            }
            catch (OperationCanceledException)
            {
                error = "The model request timed out or was cancelled.";
                return false;
            }
            catch (Exception exception)
            {
                error = "Model request failed: " + exception.Message;
                return false;
            }
        }

        private static string ExtractArguments(Dictionary<string, object> call)
        {
            Dictionary<string, object> function = AgentJson.GetObject(call, "function");
            if (function == null || !function.TryGetValue("arguments", out object value) || value == null)
            {
                return "{}";
            }

            if (value is string text)
            {
                return string.IsNullOrWhiteSpace(text) ? "{}" : text;
            }

            if (value is Dictionary<string, object>)
            {
                return AgentJson.Serialize(value, false);
            }

            return "{}";
        }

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

        private static string Excerpt(string text)
        {
            string value = (text ?? string.Empty).Trim();
            return value.Length <= 1000 ? value : value.Substring(0, 1000) + "...";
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
                _client.Dispose();
            }
        }
    }
}
#endif
