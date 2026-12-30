using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;

namespace Alis.Extension.Ai.Agent
{
    /// <summary>Describes one model exposed by an OpenAI-compatible provider.</summary>
    public sealed class AgentModelInfo
    {
        /// <summary>Gets or sets the model identifier used in chat requests.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the provider preset identifier that owns the model.</summary>
        public string ProviderId { get; set; } = string.Empty;

        /// <summary>Gets or sets the optional model owner reported by the provider.</summary>
        public string OwnedBy { get; set; } = string.Empty;

        /// <summary>Gets or sets the optional context window size in tokens, or zero when unknown.</summary>
        public long ContextLength { get; set; }

        /// <summary>Gets or sets whether the provider reports tool-call support for the model.</summary>
        public bool SupportsTools { get; set; }
    }

    /// <summary>Static metadata for a local or OpenAI-compatible model provider preset.</summary>
    public sealed class AgentModelProviderInfo
    {
        /// <summary>Gets or sets the canonical provider identifier.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the display name.</summary>
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>Gets or sets the provider description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the default OpenAI-compatible base URL.</summary>
        public Uri DefaultBaseUrl { get; set; }

        /// <summary>Gets or sets whether the provider normally requires an API key.</summary>
        public bool RequiresApiKey { get; set; }

        /// <summary>Gets or sets whether the provider exposes a model listing endpoint.</summary>
        public bool SupportsModelListing { get; set; } = true;

        /// <summary>Gets or sets whether the provider supports OpenAI-style function tool calling.</summary>
        public bool SupportsToolCalling { get; set; } = true;
    }

    /// <summary>Catalog of supported OpenAI-compatible model provider presets.</summary>
    public static class AgentModelProviderCatalog
    {
        /// <summary>Returns fresh metadata for every supported provider preset.</summary>
        public static List<AgentModelProviderInfo> CreateDefaults()
        {
            return new List<AgentModelProviderInfo>
            {
                new AgentModelProviderInfo
                {
                    Id = "ollama",
                    DisplayName = "Ollama",
                    Description = "Local Ollama runtime exposing the OpenAI-compatible /v1 API.",
                    DefaultBaseUrl = AgentSettings.GetDefaultBaseUrl("ollama")
                },
                new AgentModelProviderInfo
                {
                    Id = "lmstudio",
                    DisplayName = "LM Studio",
                    Description = "Local LM Studio server exposing the OpenAI-compatible /v1 API.",
                    DefaultBaseUrl = AgentSettings.GetDefaultBaseUrl("lmstudio")
                },
                new AgentModelProviderInfo
                {
                    Id = "vllm",
                    DisplayName = "vLLM",
                    Description = "Local or remote vLLM OpenAI-compatible server.",
                    DefaultBaseUrl = AgentSettings.GetDefaultBaseUrl("vllm")
                },
                new AgentModelProviderInfo
                {
                    Id = "openai-compatible",
                    DisplayName = "OpenAI-compatible",
                    Description = "Any custom OpenAI-compatible endpoint, local or hosted.",
                    DefaultBaseUrl = AgentSettings.GetDefaultBaseUrl("openai-compatible"),
                    RequiresApiKey = false
                }
            };
        }

        /// <summary>Returns the provider identifiers in display order.</summary>
        public static List<string> GetIds()
        {
            List<AgentModelProviderInfo> providers = CreateDefaults();
            List<string> ids = new List<string>(providers.Count);
            for (int i = 0; i < providers.Count; i++)
            {
                ids.Add(providers[i].Id);
            }

            return ids;
        }

        /// <summary>Finds metadata for a provider preset, normalizing aliases.</summary>
        public static AgentModelProviderInfo Find(string provider)
        {
            string normalized = AgentSettings.NormalizeProvider(provider);
            List<AgentModelProviderInfo> providers = CreateDefaults();
            for (int i = 0; i < providers.Count; i++)
            {
                if (string.Equals(providers[i].Id, normalized, StringComparison.Ordinal))
                {
                    return providers[i];
                }
            }

            return providers[0];
        }
    }

    /// <summary>One tool call requested by a model response.</summary>
    public sealed class AgentToolCallRequest
    {
        /// <summary>Gets or sets the provider tool call identifier.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the tool name requested by the model.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the raw JSON arguments requested by the model.</summary>
        public string ArgumentsJson { get; set; } = "{}";
    }

    /// <summary>One chat-completions message in an OpenAI-compatible request.</summary>
    public sealed class AgentChatCompletionMessage
    {
        /// <summary>Gets or sets the message role (system, user, assistant or tool).</summary>
        public string Role { get; set; } = "user";

        /// <summary>Gets or sets the text content. Null is preserved for assistant tool-call messages.</summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>Gets or sets the tool call identifier for tool result messages.</summary>
        public string ToolCallId { get; set; } = string.Empty;

        /// <summary>Gets or sets the tool calls emitted by an assistant message.</summary>
        public List<AgentToolCallRequest> ToolCalls { get; set; } = new List<AgentToolCallRequest>();

        /// <summary>Converts the message into a JSON-compatible object tree.</summary>
        public Dictionary<string, object> ToJson()
        {
            Dictionary<string, object> json = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["role"] = string.IsNullOrWhiteSpace(Role) ? "user" : Role,
                ["content"] = Content
            };
            if (!string.IsNullOrEmpty(ToolCallId))
            {
                json["tool_call_id"] = ToolCallId;
            }

            if (ToolCalls != null && ToolCalls.Count > 0)
            {
                List<object> calls = new List<object>(ToolCalls.Count);
                for (int i = 0; i < ToolCalls.Count; i++)
                {
                    AgentToolCallRequest call = ToolCalls[i];
                    if (call == null)
                    {
                        continue;
                    }

                    calls.Add(new Dictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["id"] = call.Id ?? string.Empty,
                        ["type"] = "function",
                        ["function"] = new Dictionary<string, object>(StringComparer.Ordinal)
                        {
                            ["name"] = call.Name ?? string.Empty,
                            ["arguments"] = string.IsNullOrWhiteSpace(call.ArgumentsJson) ? "{}" : call.ArgumentsJson
                        }
                    });
                }

                json["tool_calls"] = calls;
            }

            return json;
        }
    }

    /// <summary>Request payload sent to an OpenAI-compatible chat-completions endpoint.</summary>
    public sealed class AgentChatCompletionRequest
    {
        /// <summary>Gets or sets the model identifier. Empty uses the configured default model.</summary>
        public string Model { get; set; } = string.Empty;

        /// <summary>Gets or sets the ordered conversation messages.</summary>
        public List<AgentChatCompletionMessage> Messages { get; set; } = new List<AgentChatCompletionMessage>();

        /// <summary>Gets or sets OpenAI function tool declarations.</summary>
        public List<object> Tools { get; set; } = new List<object>();

        /// <summary>Gets or sets the tool choice policy (defaults to auto when tools are present).</summary>
        public string ToolChoice { get; set; } = "auto";

        /// <summary>Gets or sets the optional sampling temperature.</summary>
        public double? Temperature { get; set; }

        /// <summary>Gets or sets the optional maximum output token count.</summary>
        public int? MaxTokens { get; set; }

        /// <summary>Converts the request into a JSON-compatible payload.</summary>
        public Dictionary<string, object> ToJson(string fallbackModel)
        {
            string model = string.IsNullOrWhiteSpace(Model) ? fallbackModel : Model.Trim();
            if (string.IsNullOrWhiteSpace(model))
            {
                model = "qwen3:8b";
            }

            List<object> messages = new List<object>();
            if (Messages != null)
            {
                for (int i = 0; i < Messages.Count; i++)
                {
                    if (Messages[i] != null)
                    {
                        messages.Add(Messages[i].ToJson());
                    }
                }
            }

            Dictionary<string, object> payload = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["model"] = model,
                ["messages"] = messages,
                ["stream"] = false
            };
            if (Tools != null && Tools.Count > 0)
            {
                payload["tools"] = Tools;
                payload["tool_choice"] = string.IsNullOrWhiteSpace(ToolChoice) ? "auto" : ToolChoice.Trim();
            }

            if (Temperature.HasValue)
            {
                payload["temperature"] = Temperature.Value;
            }

            if (MaxTokens.HasValue)
            {
                payload["max_tokens"] = MaxTokens.Value;
            }

            return payload;
        }
    }

    /// <summary>Result of one model chat-completions call.</summary>
    public sealed class AgentChatResponse
    {
        /// <summary>Gets whether the provider returned a valid completion.</summary>
        public bool Success { get; private set; }

        /// <summary>Gets the failure reason when <see cref="Success" /> is false.</summary>
        public string Error { get; private set; } = string.Empty;

        /// <summary>Gets the assistant text content, or an empty string when only tool calls were returned.</summary>
        public string Content { get; private set; } = string.Empty;

        /// <summary>Gets the provider finish reason, if any.</summary>
        public string FinishReason { get; private set; } = string.Empty;

        /// <summary>Gets the model identifier reported by the provider, if any.</summary>
        public string Model { get; private set; } = string.Empty;

        /// <summary>Gets the tool calls requested by the model.</summary>
        public List<AgentToolCallRequest> ToolCalls { get; private set; } = new List<AgentToolCallRequest>();

        /// <summary>Creates a successful completion response.</summary>
        public static AgentChatResponse Ok(string content, IEnumerable<AgentToolCallRequest> toolCalls,
            string finishReason = "", string model = "")
        {
            List<AgentToolCallRequest> calls = new List<AgentToolCallRequest>();
            if (toolCalls != null)
            {
                foreach (AgentToolCallRequest call in toolCalls)
                {
                    if (call != null)
                    {
                        calls.Add(call);
                    }
                }
            }

            return new AgentChatResponse
            {
                Success = true,
                Content = content ?? string.Empty,
                ToolCalls = calls,
                FinishReason = finishReason ?? string.Empty,
                Model = model ?? string.Empty
            };
        }

        /// <summary>Creates a failed completion response.</summary>
        public static AgentChatResponse Fail(string error)
        {
            return new AgentChatResponse
            {
                Success = false,
                Error = string.IsNullOrWhiteSpace(error) ? "Model request failed." : error.Trim()
            };
        }
    }

    /// <summary>Low-level chat-completions client used by the AI extension and engine runner.</summary>
    public interface IAgentChatClient : IDisposable
    {
        /// <summary>Gets the resolved chat-completions endpoint URL.</summary>
        Uri EndpointUrl { get; }

        /// <summary>Gets the resolved models listing endpoint URL.</summary>
        Uri ModelsEndpointUrl { get; }

        /// <summary>Lists models exposed by the provider.</summary>
        bool TryListModels(out List<AgentModelInfo> models, out string error);

        /// <summary>Sends one chat-completions request.</summary>
        AgentChatResponse Chat(AgentChatCompletionRequest request, CancellationToken cancellationToken);
    }

    /// <summary>
    ///     OpenAI-compatible chat client supporting Ollama, LM Studio, vLLM and custom
    ///     OpenAI-compatible endpoints. Uses synchronous HTTP calls so editor background
    ///     threads, headless tools and tests share one deterministic execution model.
    /// </summary>
    public sealed class OpenAiCompatibleChatClient : IAgentChatClient
    {
        /// <summary>
        /// The settings
        /// </summary>
        private readonly AgentSettings _settings;
        /// <summary>
        /// The client
        /// </summary>
        private readonly HttpClient _client;
        /// <summary>
        /// The owns client
        /// </summary>
        private readonly bool _ownsClient;
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;

        /// <summary>Initializes a chat client for the supplied agent settings.</summary>
        public OpenAiCompatibleChatClient(AgentSettings settings, HttpMessageHandler handler = null)
        {
            _settings = (settings ?? new AgentSettings()).Clone();
            _settings.Normalize();
            _client = handler != null ? new HttpClient(handler, false) : new HttpClient();
            _ownsClient = true;
            _client.Timeout = TimeSpan.FromMinutes(3);
        }

        /// <summary>Gets the chat-completions endpoint derived from the configured base URL.</summary>
        public Uri EndpointUrl => BuildEndpointUrl(_settings, "/chat/completions");

        /// <summary>Gets the models endpoint derived from the configured base URL.</summary>
        public Uri ModelsEndpointUrl => BuildEndpointUrl(_settings, "/models");

        /// <summary>Gets the normalized settings used by this client.</summary>
        public AgentSettings Settings => _settings.Clone();

        /// <summary>Builds an endpoint URL under the configured base URL, accepting a full endpoint too.</summary>
        public static Uri BuildEndpointUrl(AgentSettings settings, string suffix)
        {
            AgentSettings normalized = (settings ?? new AgentSettings()).Clone();
            normalized.Normalize();
            string baseUrl = (normalized.BaseUrl ?? AgentSettings.GetDefaultBaseUrl(normalized.Provider))
                .OriginalString.TrimEnd('/');
            if (!string.IsNullOrEmpty(suffix) && baseUrl.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                return new Uri(baseUrl);
            }

            return new Uri(baseUrl + (suffix ?? string.Empty));
        }

        /// <summary>Lists models exposed by the configured OpenAI-compatible endpoint.</summary>
        public bool TryListModels(out List<AgentModelInfo> models, out string error)
        {
            models = new List<AgentModelInfo>();
            error = string.Empty;
            if (_disposed)
            {
                error = "The chat client has been disposed.";
                return false;
            }

            try
            {
                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, ModelsEndpointUrl);
                ApplyAuthorization(request);
                using HttpResponseMessage response = AgentHttp.Send(_client, request, CancellationToken.None);
                string body = ReadBody(response);
                if (!response.IsSuccessStatusCode)
                {
                    error = "Model listing failed (" + ((int) response.StatusCode).ToString(CultureInfo.InvariantCulture) +
                            " " + response.ReasonPhrase + "): " + Excerpt(body);
                    return false;
                }

                if (!AgentJson.TryParse(body, out object parsed, out string parseError))
                {
                    error = "Model listing response is not valid JSON: " + parseError;
                    return false;
                }

                Dictionary<string, object> root = AgentJson.AsObject(parsed);
                List<object> items = AgentJson.GetArray(root, "data");
                if (items == null)
                {
                    items = AgentJson.GetArray(root, "models");
                }

                if (items == null)
                {
                    error = "Model listing response has no data array.";
                    return false;
                }

                for (int i = 0; i < items.Count; i++)
                {
                    Dictionary<string, object> item = AgentJson.AsObject(items[i]);
                    if (item == null)
                    {
                        continue;
                    }

                    string id = AgentJson.GetString(item, "id", string.Empty);
                    if (string.IsNullOrWhiteSpace(id))
                    {
                        id = AgentJson.GetString(item, "name", string.Empty);
                    }

                    if (string.IsNullOrWhiteSpace(id))
                    {
                        continue;
                    }

                    models.Add(new AgentModelInfo
                    {
                        Id = id.Trim(),
                        ProviderId = _settings.GetOpenCodeProviderId(),
                        OwnedBy = AgentJson.GetString(item, "owned_by", string.Empty),
                        ContextLength = GetLong(item, "context_length", GetLong(item, "context_window", 0)),
                        SupportsTools = AgentJson.GetBool(item, "supports_tools", true)
                    });
                }

                return true;
            }
            catch (Exception exception)
            {
                error = "Model listing failed: " + exception.Message;
                return false;
            }
        }

        /// <summary>Sends one chat-completions request and parses assistant text and tool calls.</summary>
        public AgentChatResponse Chat(AgentChatCompletionRequest request, CancellationToken cancellationToken)
        {
            if (_disposed)
            {
                return AgentChatResponse.Fail("The chat client has been disposed.");
            }

            if (request == null)
            {
                return AgentChatResponse.Fail("Chat request is null.");
            }

            if (request.Messages == null || request.Messages.Count == 0)
            {
                return AgentChatResponse.Fail("Chat request has no messages.");
            }

            string requestBody = AgentJson.Serialize(request.ToJson(_settings.Model), false);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                using HttpRequestMessage message = new HttpRequestMessage(HttpMethod.Post, EndpointUrl);
                message.Content = new StringContent(requestBody, Encoding.UTF8, "application/json");
                ApplyAuthorization(message);
                using HttpResponseMessage response = AgentHttp.Send(_client, message, cancellationToken);
                string body = ReadBody(response);
                if (!response.IsSuccessStatusCode)
                {
                    return AgentChatResponse.Fail(
                        "Model request failed (" + ((int) response.StatusCode).ToString(CultureInfo.InvariantCulture) +
                        " " + response.ReasonPhrase + "): " + Excerpt(body));
                }

                if (!AgentJson.TryParse(body, out object parsed, out string parseError))
                {
                    return AgentChatResponse.Fail("Model response is not valid JSON: " + parseError);
                }

                Dictionary<string, object> root = AgentJson.AsObject(parsed);
                List<object> choices = AgentJson.GetArray(root, "choices");
                if (choices == null || choices.Count == 0)
                {
                    return AgentChatResponse.Fail("Model response has no choices: " + Excerpt(body));
                }

                Dictionary<string, object> first = AgentJson.AsObject(choices[0]);
                Dictionary<string, object> assistant = AgentJson.GetObject(first, "message");
                if (assistant == null)
                {
                    return AgentChatResponse.Fail("Model response has no message: " + Excerpt(body));
                }

                string content = AgentJson.GetString(assistant, "content", string.Empty);
                List<AgentToolCallRequest> toolCalls = ParseToolCalls(assistant);
                string finishReason = AgentJson.GetString(first, "finish_reason", string.Empty);
                string model = AgentJson.GetString(root, "model", _settings.Model);
                return AgentChatResponse.Ok(content, toolCalls, finishReason, model);
            }
            catch (OperationCanceledException)
            {
                return AgentChatResponse.Fail("The model request timed out or was cancelled.");
            }
            catch (Exception exception)
            {
                return AgentChatResponse.Fail("Model request failed: " + exception.Message);
            }
        }

        /// <summary>Parses tool calls from an assistant message object.</summary>
        public static List<AgentToolCallRequest> ParseToolCalls(Dictionary<string, object> message)
        {
            List<AgentToolCallRequest> result = new List<AgentToolCallRequest>();
            List<object> requestedTools = AgentJson.GetArray(message, "tool_calls");
            if (requestedTools == null)
            {
                return result;
            }

            for (int i = 0; i < requestedTools.Count; i++)
            {
                Dictionary<string, object> call = AgentJson.AsObject(requestedTools[i]);
                if (call == null)
                {
                    continue;
                }

                Dictionary<string, object> function = AgentJson.GetObject(call, "function");
                string name = AgentJson.GetString(function, "name", string.Empty);
                if (string.IsNullOrWhiteSpace(name) && function == null)
                {
                    name = AgentJson.GetString(call, "name", string.Empty);
                }

                result.Add(new AgentToolCallRequest
                {
                    Id = AgentJson.GetString(call, "id", "call_" + i.ToString(CultureInfo.InvariantCulture)),
                    Name = name,
                    ArgumentsJson = ExtractArguments(function, call)
                });
            }

            return result;
        }

        /// <summary>
        /// Applies the authorization using the specified request
        /// </summary>
        /// <param name="request">The request</param>
        private void ApplyAuthorization(HttpRequestMessage request)
        {
            if (!string.IsNullOrWhiteSpace(_settings.ApiKey))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.ApiKey);
            }
        }

        /// <summary>
        /// Reads the body using the specified response
        /// </summary>
        /// <param name="response">The response</param>
        /// <returns>The string</returns>
        private static string ReadBody(HttpResponseMessage response)
        {
            return response.Content != null
                ? response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                : string.Empty;
        }

        /// <summary>
        /// Extracts the arguments using the specified function
        /// </summary>
        /// <param name="function">The function</param>
        /// <param name="call">The call</param>
        /// <returns>The string</returns>
        private static string ExtractArguments(Dictionary<string, object> function, Dictionary<string, object> call)
        {
            Dictionary<string, object> source = function ?? call;
            if (source == null || !source.TryGetValue("arguments", out object value) || value == null)
            {
                if (call != null && call.TryGetValue("arguments", out object direct) && direct != null)
                {
                    value = direct;
                }
                else
                {
                    return "{}";
                }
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

        /// <summary>
        /// Gets the long using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The fallback</returns>
        private static long GetLong(Dictionary<string, object> data, string key, long fallback)
        {
            if (data == null || !data.TryGetValue(key, out object value) || value == null)
            {
                return fallback;
            }

            if (value is long longValue)
            {
                return longValue;
            }

            if (value is int intValue)
            {
                return intValue;
            }

            if (value is double doubleValue)
            {
                return (long) Math.Round(doubleValue);
            }

            if (value is string text &&
                long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed))
            {
                return parsed;
            }

            return fallback;
        }

        /// <summary>
        /// Excerpts the text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The string</returns>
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
