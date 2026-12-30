using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>Tests for the model chat client, request codecs, agent runner and tool policies.</summary>
    public class ChatTests
    {
        /// <summary>
        /// The captured request class
        /// </summary>
        private sealed class CapturedRequest
        {
            /// <summary>
            /// Gets or sets the value of the method
            /// </summary>
            public HttpMethod Method { get; set; }

            /// <summary>
            /// Gets or sets the value of the uri
            /// </summary>
            public string Uri { get; set; } = string.Empty;

            /// <summary>
            /// Gets or sets the value of the authorization
            /// </summary>
            public string Authorization { get; set; } = string.Empty;

            /// <summary>
            /// Gets or sets the value of the accept
            /// </summary>
            public string Accept { get; set; } = string.Empty;

            /// <summary>
            /// Gets or sets the value of the body
            /// </summary>
            public string Body { get; set; } = string.Empty;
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
            /// Gets the value of the requests
            /// </summary>
            public List<CapturedRequest> Requests { get; } = new List<CapturedRequest>();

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
                Requests.Add(new CapturedRequest
                {
                    Method = request.Method,
                    Uri = request.RequestUri != null ? request.RequestUri.ToString() : string.Empty,
                    Authorization = request.Headers.Authorization != null ? request.Headers.Authorization.ToString() : string.Empty,
                    Accept = string.Join(", ", request.Headers.Accept),
                    Body = body
                });
                return _responses.Count > 0
                    ? _responses.Dequeue().Invoke(request)
                    : Json("{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\"ok\"}}]}");
            }
        }

        /// <summary>
        /// The scripted chat client class
        /// </summary>
        /// <seealso cref="IAgentChatClient"/>
        private sealed class ScriptedChatClient : IAgentChatClient
        {
            /// <summary>
            /// Gets the value of the responses
            /// </summary>
            public Queue<AgentChatResponse> Responses { get; } = new Queue<AgentChatResponse>();

            /// <summary>
            /// Gets or sets the value of the chat calls
            /// </summary>
            public int ChatCalls { get; private set; }

            /// <summary>
            /// Gets or sets the value of the disposed
            /// </summary>
            public bool Disposed { get; private set; }

            /// <summary>
            /// Gets the value of the endpoint url
            /// </summary>
            public Uri EndpointUrl => new Uri("http://custom.invalid/v1/chat/completions");

            /// <summary>
            /// Gets the value of the models endpoint url
            /// </summary>
            public Uri ModelsEndpointUrl => new Uri("http://custom.invalid/v1/models");

            /// <summary>
            /// Gets the value of the models
            /// </summary>
            public List<AgentModelInfo> Models { get; } = new List<AgentModelInfo>
            {
                new AgentModelInfo {Id = "custom-model", ProviderId = "openai-compatible"}
            };

            /// <summary>
            /// Tries the list models using the specified models
            /// </summary>
            /// <param name="models">The models</param>
            /// <param name="error">The error</param>
            /// <returns>The bool</returns>
            public bool TryListModels(out List<AgentModelInfo> models, out string error)
            {
                error = string.Empty;
                models = new List<AgentModelInfo>(Models);
                return true;
            }

            /// <summary>
            /// Chats the request
            /// </summary>
            /// <param name="request">The request</param>
            /// <param name="cancellationToken">The cancellation token</param>
            /// <returns>The agent chat response</returns>
            public AgentChatResponse Chat(AgentChatCompletionRequest request, CancellationToken cancellationToken)
            {
                ChatCalls++;
                return Responses.Count > 0 ? Responses.Dequeue() : AgentChatResponse.Ok("done", null);
            }

            /// <summary>
            /// Disposes this instance
            /// </summary>
            public void Dispose()
            {
                Disposed = true;
            }
        }

        /// <summary>
        /// Jsons the call using the specified content
        /// </summary>
        /// <param name="content">The content</param>
        /// <param name="toolName">The tool name</param>
        /// <param name="arguments">The arguments</param>
        /// <returns>The string</returns>
        private static string JsonCall(string content, string toolName = null, string arguments = "{}")
        {
            if (string.IsNullOrEmpty(toolName))
            {
                return "{\"model\":\"test-model\",\"choices\":[{\"finish_reason\":\"stop\",\"message\":{\"role\":\"assistant\",\"content\":\"" +
                       content + "\"}}]}";
            }

            string toolCall = "{\"id\":\"call_1\",\"type\":\"function\",\"function\":{\"name\":\"" + toolName +
                              "\",\"arguments\":" + AgentJson.Serialize(arguments, false) + "}}";
            return "{\"model\":\"test-model\",\"choices\":[{\"finish_reason\":\"tool_calls\",\"message\":{\"role\":\"assistant\",\"content\":null,\"tool_calls\":[" +
                   toolCall + "]}}]}";
        }

        /// <summary>
        /// Creates the echo registry using the specified calls
        /// </summary>
        /// <param name="calls">The calls</param>
        /// <exception cref="InvalidOperationException">tool boom</exception>
        /// <returns>The registry</returns>
        private static McpToolRegistry CreateEchoRegistry(out int[] calls)
        {
            int[] counter = {0};
            calls = counter;
            McpToolRegistry registry = new McpToolRegistry();
            registry.Register("echo", "Echoes text.",
                """{"type":"object","properties":{"text":{"type":"string"}},"required":["text"]}""",
                arguments =>
                {
                    counter[0]++;
                    return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["echo"] = AgentJson.GetString(arguments, "text", string.Empty)
                    });
                });
            registry.Register("write_file", "Writes a file.", """{"type":"object","properties":{}}""",
                _ => McpToolResult.Success("written"));
            registry.Register("read_file", "Reads a file.", """{"type":"object","properties":{}}""",
                _ => McpToolResult.Success("read"));
            registry.Register("throw", "Throws.", """{"type":"object","properties":{}}""",
                _ => throw new InvalidOperationException("tool boom"));
            return registry;
        }

        /// <summary>
        /// Tests that chat models serialize requests and responses
        /// </summary>
        [Fact]
        public void ChatModels_SerializeRequestsAndResponses()
        {
            AgentChatCompletionMessage user = new AgentChatCompletionMessage {Role = "user", Content = "Hello"};
            Assert.Equal("Hello", AgentJson.GetString(user.ToJson(), "content"));
            AgentChatCompletionMessage tool = new AgentChatCompletionMessage
            {
                Role = "tool",
                ToolCallId = "call_1",
                Content = "result"
            };
            Assert.Equal("call_1", AgentJson.GetString(tool.ToJson(), "tool_call_id"));
            AgentChatCompletionMessage assistant = new AgentChatCompletionMessage
            {
                Role = "assistant",
                Content = null,
                ToolCalls = new List<AgentToolCallRequest>
                {
                    null,
                    new AgentToolCallRequest {Id = "call_1", Name = "echo", ArgumentsJson = "{\"text\":\"hi\"}"}
                }
            };
            Dictionary<string, object> assistantJson = assistant.ToJson();
            Assert.True(assistantJson.ContainsKey("content"));
            Assert.Null(assistantJson["content"]);
            List<object> calls = AgentJson.GetArray(assistantJson, "tool_calls");
            Assert.Single(calls);
            Dictionary<string, object> callJson = AgentJson.AsObject(calls[0]);
            Assert.Equal("function", AgentJson.GetString(callJson, "type"));
            Dictionary<string, object> function = AgentJson.GetObject(callJson, "function");
            Assert.Equal("echo", AgentJson.GetString(function, "name"));
            Assert.Equal("{\"text\":\"hi\"}", AgentJson.GetString(function, "arguments"));

            AgentChatCompletionRequest request = new AgentChatCompletionRequest
            {
                Model = "custom-model",
                Messages = new List<AgentChatCompletionMessage> {user, null},
                Tools = new List<object> {new Dictionary<string, object> {["type"] = "function"}},
                ToolChoice = "required",
                Temperature = 0.2,
                MaxTokens = 256
            };
            Dictionary<string, object> payload = request.ToJson("fallback");
            Assert.Equal("custom-model", AgentJson.GetString(payload, "model"));
            Assert.False(AgentJson.GetBool(payload, "stream", true));
            Assert.Single(AgentJson.GetArray(payload, "messages"));
            Assert.Equal(0.2d, payload["temperature"]);
            Assert.Equal(256, payload["max_tokens"]);
            Assert.Equal("required", AgentJson.GetString(payload, "tool_choice"));

            AgentChatCompletionRequest fallback = new AgentChatCompletionRequest
            {
                Messages = new List<AgentChatCompletionMessage> {user}
            };
            Assert.Equal("fallback", AgentJson.GetString(fallback.ToJson("fallback"), "model"));
            Assert.Equal("qwen3:8b", AgentJson.GetString(fallback.ToJson(""), "model"));
            Assert.False(fallback.ToJson("fallback").ContainsKey("tools"));
            Assert.False(fallback.ToJson("fallback").ContainsKey("temperature"));

            AgentChatResponse ok = AgentChatResponse.Ok("hello", new[]
            {
                null,
                new AgentToolCallRequest {Id = "1", Name = "echo"}
            }, "stop", "model");
            Assert.True(ok.Success);
            Assert.Equal("hello", ok.Content);
            Assert.Equal("stop", ok.FinishReason);
            Assert.Equal("model", ok.Model);
            Assert.Single(ok.ToolCalls);
            AgentChatResponse fail = AgentChatResponse.Fail(" ");
            Assert.False(fail.Success);
            Assert.Equal("Model request failed.", fail.Error);
            Assert.Equal("explicit", AgentChatResponse.Fail("explicit").Error);
        }

        /// <summary>
        /// Tests that chat client derives endpoints and lists models
        /// </summary>
        [Fact]
        public void ChatClient_DerivesEndpointsAndListsModels()
        {
            StubHttpHandler handler = new StubHttpHandler();
            handler.Then(_ => StubHttpHandler.Json(
                "{\"data\":[{\"id\":\"qwen3:8b\",\"owned_by\":\"ollama\",\"context_length\":8192},{\"name\":\"llama3\"},\"bad\",{\"id\":\"\"}]}"));
            AgentSettings settings = new AgentSettings
            {
                Provider = "ollama",
                BaseUrl = new Uri("http://127.0.0.1:11434/v1/"),
                Model = "qwen3:8b",
                ApiKey = "key-1"
            };
            using (OpenAiCompatibleChatClient client = new OpenAiCompatibleChatClient(settings, handler))
            {
                Assert.Equal("http://127.0.0.1:11434/v1/chat/completions", client.EndpointUrl.OriginalString);
                Assert.Equal("http://127.0.0.1:11434/v1/models", client.ModelsEndpointUrl.OriginalString);
                Assert.True(client.TryListModels(out List<AgentModelInfo> models, out string error), error);
                Assert.Equal(2, models.Count);
                Assert.Equal("qwen3:8b", models[0].Id);
                Assert.Equal("ollama", models[0].OwnedBy);
                Assert.Equal(8192, models[0].ContextLength);
                Assert.True(models[0].SupportsTools);
                Assert.Equal("llama3", models[1].Id);
                CapturedRequest request = Assert.Single(handler.Requests);
                Assert.Equal(HttpMethod.Get, request.Method);
                Assert.Equal("http://127.0.0.1:11434/v1/models", request.Uri);
                Assert.Equal("Bearer key-1", request.Authorization);

                AgentSettings custom = new AgentSettings
                {
                    Provider = "openai-compatible",
                    BaseUrl = new Uri("https://host/v1/chat/completions")
                };
                Assert.Equal("https://host/v1/chat/completions",
                    OpenAiCompatibleChatClient.BuildEndpointUrl(custom, "/chat/completions").OriginalString);
                Assert.Equal("https://host/v1/chat/completions/models",
                    OpenAiCompatibleChatClient.BuildEndpointUrl(custom, "/models").OriginalString);
                Assert.Equal("http://127.0.0.1:8080/v1/models",
                    OpenAiCompatibleChatClient.BuildEndpointUrl(
                        new AgentSettings {Provider = "openai-compatible", BaseUrl = null}, "/models").OriginalString);
            }
        }

        /// <summary>
        /// Tests that chat client reports model listing failures
        /// </summary>
        [Fact]
        public void ChatClient_ReportsModelListingFailures()
        {
            StubHttpHandler handler = new StubHttpHandler();
            handler.Then(_ => StubHttpHandler.Json("{\"error\":\"no\"}", HttpStatusCode.Unauthorized));
            handler.Then(_ => StubHttpHandler.Json("not json"));
            handler.Then(_ => StubHttpHandler.Json("{\"unexpected\":[]}"));
            handler.Then(_ => StubHttpHandler.Json("{\"models\":[{\"id\":\"fallback-model\"}]}"));
            OpenAiCompatibleChatClient client = new OpenAiCompatibleChatClient(new AgentSettings(), handler);
            Assert.False(client.TryListModels(out _, out string error));
            Assert.Contains("401", error);
            Assert.Contains("no", error);
            Assert.False(client.TryListModels(out _, out error));
            Assert.Contains("not valid JSON", error);
            Assert.False(client.TryListModels(out _, out error));
            Assert.Contains("no data array", error);
            Assert.True(client.TryListModels(out List<AgentModelInfo> models, out error), error);
            Assert.Equal("fallback-model", Assert.Single(models).Id);
            client.Dispose();
            Assert.False(client.TryListModels(out _, out error));
            Assert.Contains("disposed", error, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Tests that chat client sends chat requests and parses tool calls
        /// </summary>
        [Fact]
        public void ChatClient_SendsChatRequestsAndParsesToolCalls()
        {
            StubHttpHandler handler = new StubHttpHandler();
            handler.Then(_ => StubHttpHandler.Json(JsonCall(null, "alis_echo", "{\"text\":\"hi\"}")));
            handler.Then(_ => StubHttpHandler.Json(JsonCall("final answer")));
            handler.Then(_ => StubHttpHandler.Json(
                "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\"plain\",\"tool_calls\":[{\"id\":\"c2\",\"function\":{\"name\":\"sum\",\"arguments\":{\"a\":1}}},null]}}]}"));
            AgentSettings settings = new AgentSettings
            {
                Provider = "openai-compatible",
                BaseUrl = new Uri("http://127.0.0.1:8080/v1"),
                Model = "test-model",
                ApiKey = "token-123"
            };
            using OpenAiCompatibleChatClient client = new OpenAiCompatibleChatClient(settings, handler);
            AgentChatCompletionRequest request = new AgentChatCompletionRequest
            {
                Messages = new List<AgentChatCompletionMessage>
                {
                    new AgentChatCompletionMessage {Role = "system", Content = "System"},
                    new AgentChatCompletionMessage {Role = "user", Content = "Hello"}
                },
                Tools = new List<object>
                {
                    new Dictionary<string, object>
                    {
                        ["type"] = "function",
                        ["function"] = new Dictionary<string, object> {["name"] = "echo"}
                    }
                },
                Temperature = 0.1,
                MaxTokens = 512
            };
            AgentChatResponse response = client.Chat(request, CancellationToken.None);
            Assert.True(response.Success, response.Error);
            Assert.Equal("test-model", response.Model);
            Assert.Equal("tool_calls", response.FinishReason);
            AgentToolCallRequest toolCall = Assert.Single(response.ToolCalls);
            Assert.Equal("call_1", toolCall.Id);
            Assert.Equal("alis_echo", toolCall.Name);
            Assert.Equal("{\"text\":\"hi\"}", toolCall.ArgumentsJson);
            CapturedRequest first = handler.Requests[0];
            Assert.Equal(HttpMethod.Post, first.Method);
            Assert.Equal("http://127.0.0.1:8080/v1/chat/completions", first.Uri);
            Assert.Equal("Bearer token-123", first.Authorization);
            Dictionary<string, object> payload = AgentJson.AsObject(AgentJson.ParseOrNull(first.Body));
            Assert.Equal("test-model", AgentJson.GetString(payload, "model"));
            Assert.Equal(0.1d, payload["temperature"]);
            Assert.Equal(512L, payload["max_tokens"]);
            Assert.Single(AgentJson.GetArray(payload, "tools"));
            Assert.Equal("auto", AgentJson.GetString(payload, "tool_choice"));
            Assert.Equal(2, AgentJson.GetArray(payload, "messages").Count);

            AgentChatResponse second = client.Chat(request, CancellationToken.None);
            Assert.True(second.Success);
            Assert.Equal("final answer", second.Content);
            Assert.Empty(second.ToolCalls);

            AgentChatResponse third = client.Chat(request, CancellationToken.None);
            Assert.True(third.Success);
            Assert.Equal("plain", third.Content);
            AgentToolCallRequest secondCall = Assert.Single(third.ToolCalls);
            Assert.Equal("c2", secondCall.Id);
            Assert.Equal("sum", secondCall.Name);
            Assert.Equal("{\"a\":1}", secondCall.ArgumentsJson);

            Assert.False(client.Chat(null, CancellationToken.None).Success);
            Assert.False(client.Chat(new AgentChatCompletionRequest(), CancellationToken.None).Success);
            using CancellationTokenSource cancelled = new CancellationTokenSource();
            cancelled.Cancel();
            AgentChatResponse cancelledResponse = client.Chat(request, cancelled.Token);
            Assert.False(cancelledResponse.Success);
            Assert.Contains("cancelled", cancelledResponse.Error, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Tests that chat client reports response and transport errors
        /// </summary>
        /// <exception cref="HttpRequestException">network down</exception>
        [Fact]
        public void ChatClient_ReportsResponseAndTransportErrors()
        {
            StubHttpHandler handler = new StubHttpHandler();
            handler.Then(_ => StubHttpHandler.Json("{\"error\":\"invalid model\"}", HttpStatusCode.BadRequest));
            handler.Then(_ => StubHttpHandler.Json("not json"));
            handler.Then(_ => StubHttpHandler.Json("{\"choices\":[]}"));
            handler.Then(_ => StubHttpHandler.Json("{\"choices\":[{\"message\":null}]}"));
            handler.Then(_ => throw new HttpRequestException("network down"));
            OpenAiCompatibleChatClient client = new OpenAiCompatibleChatClient(new AgentSettings(), handler);
            AgentChatCompletionRequest request = new AgentChatCompletionRequest
            {
                Messages = new List<AgentChatCompletionMessage>
                {
                    new AgentChatCompletionMessage {Role = "user", Content = "Hi"}
                }
            };
            AgentChatResponse badRequest = client.Chat(request, CancellationToken.None);
            Assert.False(badRequest.Success);
            Assert.Contains("400", badRequest.Error);
            Assert.Contains("invalid model", badRequest.Error);
            Assert.Contains("not valid JSON", client.Chat(request, CancellationToken.None).Error);
            Assert.Contains("no choices", client.Chat(request, CancellationToken.None).Error);
            Assert.Contains("no message", client.Chat(request, CancellationToken.None).Error);
            Assert.Contains("network down", client.Chat(request, CancellationToken.None).Error);
            client.Dispose();
            AgentChatResponse disposed = client.Chat(request, CancellationToken.None);
            Assert.False(disposed.Success);
            Assert.Contains("disposed", disposed.Error, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Tests that runner executes tool calls and returns final response
        /// </summary>
        [Fact]
        public void Runner_ExecutesToolCallsAndReturnsFinalResponse()
        {
            StubHttpHandler handler = new StubHttpHandler();
            handler.Then(_ => StubHttpHandler.Json(JsonCall(null, "alis_echo", "{\"text\":\"hello\"}")));
            handler.Then(_ => StubHttpHandler.Json(JsonCall("Finished after echo.")));
            McpToolRegistry registry = CreateEchoRegistry(out int[] calls);
            List<AgentToolInvocation> invocations = new List<AgentToolInvocation>();
            List<AgentChatMessage> history = new List<AgentChatMessage>
            {
                AgentChatMessage.Create(AgentMessageKind.User, "Say hello", "assistant"),
                AgentChatMessage.Create(AgentMessageKind.Assistant, "Previous answer", "assistant"),
                AgentChatMessage.Create(AgentMessageKind.Tool, "ignored", "assistant", "echo")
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
            Assert.Equal("http://127.0.0.1:8080/v1/models", runner.ModelsEndpointUrl.OriginalString);
            Assert.Equal("test-model", runner.Settings.Model);
            AgentRunResult result = runner.Run("System prompt", history, registry, invocations.Add, CancellationToken.None);
            Assert.True(result.Success, result.Error);
            Assert.Equal("Finished after echo.", result.Content);
            Assert.Equal(1, result.ToolCalls);
            Assert.Equal(1, calls[0]);
            AgentToolInvocation invocation = Assert.Single(invocations);
            Assert.Equal("echo", invocation.ToolName);
            Assert.False(invocation.IsError);
            Assert.Contains("hello", invocation.ResultText);
            Assert.Equal(1, invocation.Round);
            Assert.Equal(2, handler.Requests.Count);

            Dictionary<string, object> firstRequest = AgentJson.AsObject(AgentJson.ParseOrNull(handler.Requests[0].Body));
            Assert.Equal("test-model", AgentJson.GetString(firstRequest, "model"));
            List<object> tools = AgentJson.GetArray(firstRequest, "tools");
            Assert.Equal(4, tools.Count);
            Dictionary<string, object> function = AgentJson.GetObject(AgentJson.AsObject(tools[0]), "function");
            Assert.Equal("echo", AgentJson.GetString(function, "name"));
            List<object> messages = AgentJson.GetArray(firstRequest, "messages");
            Assert.Equal(3, messages.Count);
            Assert.DoesNotContain(messages, item =>
                string.Equals(AgentJson.GetString(AgentJson.AsObject(item), "role"), "tool", StringComparison.Ordinal));
            Dictionary<string, object> secondRequest = AgentJson.AsObject(AgentJson.ParseOrNull(handler.Requests[1].Body));
            List<object> secondMessages = AgentJson.GetArray(secondRequest, "messages");
            Assert.Contains(secondMessages, item =>
            {
                Dictionary<string, object> message = AgentJson.AsObject(item);
                return string.Equals(AgentJson.GetString(message, "role"), "tool", StringComparison.Ordinal) &&
                       string.Equals(AgentJson.GetString(message, "tool_call_id"), "call_1", StringComparison.Ordinal);
            });
        }

        /// <summary>
        /// Tests that runner applies tool policy modes and tool errors
        /// </summary>
        [Fact]
        public void Runner_AppliesToolPolicyModesAndToolErrors()
        {
            Assert.True(AgentToolPolicy.AllowAll().IsAllowed("write_file"));
            AgentToolPolicy ask = AgentToolPolicy.ForMode(AgentModes.Ask);
            Assert.False(ask.IsAllowed("write_file"));
            Assert.False(ask.IsAllowed("move_window"));
            Assert.True(ask.IsAllowed("read_file"));
            Assert.True(ask.IsAllowed("list_windows"));
            AgentToolPolicy plan = AgentToolPolicy.ForMode(AgentModes.Plan);
            Assert.False(plan.IsAllowed("delete_file"));
            Assert.True(plan.IsAllowed("get_project_info"));
            AgentToolPolicy build = AgentToolPolicy.ForMode(AgentModes.Build);
            Assert.True(build.IsAllowed("write_file"));
            AgentToolPolicy custom = new AgentToolPolicy().Deny("echo").Allow("echo").Deny("echo");
            Assert.False(custom.IsAllowed("echo"));
            Assert.True(custom.IsAllowed("other"));
            AgentToolPolicy only = AgentToolPolicy.AllowOnly("READ_FILE", "alis_echo");
            Assert.True(only.IsAllowed("read_file"));
            Assert.True(only.IsAllowed("echo"));
            Assert.False(only.IsAllowed("write_file"));
            Assert.Equal("echo", AgentToolPolicy.NormalizeToolName(" ALIS_echo "));
            Assert.Empty(only.Filter(null));
            only.AllowAllByDefault = false;
            Assert.False(only.IsAllowed("other"));
            only.Clear();
            Assert.False(only.IsAllowed("read_file"));
            only.AllowAllByDefault = true;
            Assert.True(only.IsAllowed("read_file"));
            only.Allow(null);
            only.Deny(null);

            StubHttpHandler handler = new StubHttpHandler();
            handler.Then(_ => StubHttpHandler.Json(JsonCall(null, "write_file", "{\"path\":\"x\"}")));
            handler.Then(_ => StubHttpHandler.Json(JsonCall("denied gracefully")));
            McpToolRegistry registry = CreateEchoRegistry(out int[] calls);
            List<AgentToolInvocation> invocations = new List<AgentToolInvocation>();
            using (OpenAiCompatibleAgentRunner runner = new OpenAiCompatibleAgentRunner(new AgentSettings(), handler))
            {
                runner.ToolPolicy = AgentToolPolicy.ForMode(AgentModes.Ask);
                AgentRunResult result = runner.Run("System", new List<AgentChatMessage>(), registry,
                    invocations.Add, CancellationToken.None);
                Assert.True(result.Success, result.Error);
                Assert.Equal("denied gracefully", result.Content);
                Assert.Equal(1, result.ToolCalls);
                AgentToolInvocation invocation = Assert.Single(invocations);
                Assert.True(invocation.IsError);
                Assert.Contains("not allowed", invocation.ResultText, StringComparison.OrdinalIgnoreCase);
                Dictionary<string, object> firstRequest = AgentJson.AsObject(AgentJson.ParseOrNull(handler.Requests[0].Body));
                List<object> tools = AgentJson.GetArray(firstRequest, "tools");
                Assert.DoesNotContain(tools, item =>
                    string.Equals(AgentJson.GetString(AgentJson.GetObject(AgentJson.AsObject(item), "function"), "name"),
                        "write_file", StringComparison.Ordinal));
                Assert.Contains(tools, item =>
                    string.Equals(AgentJson.GetString(AgentJson.GetObject(AgentJson.AsObject(item), "function"), "name"),
                        "read_file", StringComparison.Ordinal));
            }

            StubHttpHandler errorHandler = new StubHttpHandler();
            errorHandler.Then(_ => StubHttpHandler.Json(JsonCall(null, "throw", "not-json")));
            errorHandler.Then(_ => StubHttpHandler.Json(JsonCall("handled tool error")));
            List<AgentToolInvocation> errorInvocations = new List<AgentToolInvocation>();
            using (OpenAiCompatibleAgentRunner runner = new OpenAiCompatibleAgentRunner(new AgentSettings(), errorHandler))
            {
                AgentRunResult result = runner.Run("System", new List<AgentChatMessage>(), registry,
                    errorInvocations.Add, CancellationToken.None);
                Assert.True(result.Success, result.Error);
                AgentToolInvocation invocation = Assert.Single(errorInvocations);
                Assert.True(invocation.IsError);
                Assert.Contains("tool boom", invocation.ResultText);
                Assert.Equal("not-json", invocation.ArgumentsJson);
            }

            StubHttpHandler parsedArgsHandler = new StubHttpHandler();
            parsedArgsHandler.Then(_ => StubHttpHandler.Json(JsonCall(null, "echo", "{}")));
            parsedArgsHandler.Then(_ => StubHttpHandler.Json(JsonCall("ok")));
            using (OpenAiCompatibleAgentRunner runner = new OpenAiCompatibleAgentRunner(new AgentSettings(), parsedArgsHandler))
            {
                AgentRunResult result = runner.Run("System", new List<AgentChatMessage>(), registry, null,
                    CancellationToken.None);
                Assert.True(result.Success, result.Error);
                Assert.Equal(1, calls[0]);
            }
        }

        /// <summary>
        /// Tests that runner handles failures max rounds cancellation and custom client
        /// </summary>
        [Fact]
        public void Runner_HandlesFailuresMaxRoundsCancellationAndCustomClient()
        {
            McpToolRegistry registry = CreateEchoRegistry(out _);
            StubHttpHandler errorHandler = new StubHttpHandler();
            errorHandler.Then(_ => StubHttpHandler.Json("{\"error\":\"invalid model\"}", HttpStatusCode.BadRequest));
            using (OpenAiCompatibleAgentRunner runner = new OpenAiCompatibleAgentRunner(new AgentSettings(), errorHandler))
            {
                Assert.False(runner.Run("System", new List<AgentChatMessage>(), null, null, CancellationToken.None).Success);
                AgentRunResult failure = runner.Run("System", new List<AgentChatMessage>(), registry, null,
                    CancellationToken.None);
                Assert.False(failure.Success);
                Assert.Contains("400", failure.Error);
                using CancellationTokenSource cancelled = new CancellationTokenSource();
                cancelled.Cancel();
                Assert.Throws<OperationCanceledException>(() =>
                    runner.Run("System", new List<AgentChatMessage>(), registry, null, cancelled.Token));
            }

            using (OpenAiCompatibleAgentRunner disposed = new OpenAiCompatibleAgentRunner(
                       new AgentSettings(), new StubHttpHandler()))
            {
                disposed.Dispose();
                AgentRunResult result = disposed.Run("System", new List<AgentChatMessage>(), registry, null,
                    CancellationToken.None);
                Assert.False(result.Success);
                Assert.Contains("disposed", result.Error, StringComparison.OrdinalIgnoreCase);
                Assert.False(disposed.TryListModels(out _, out string listError));
                Assert.Contains("disposed", listError, StringComparison.OrdinalIgnoreCase);
                disposed.Dispose();
            }

            StubHttpHandler looping = new StubHttpHandler();
            for (int i = 0; i < OpenAiCompatibleAgentRunner.MaxToolRounds; i++)
            {
                looping.Then(_ => StubHttpHandler.Json(JsonCall(null, "echo", "{\"text\":\"loop\"}")));
            }

            using (OpenAiCompatibleAgentRunner runner = new OpenAiCompatibleAgentRunner(new AgentSettings(), looping))
            {
                AgentRunResult result = runner.Run("System", new List<AgentChatMessage>(), registry, null,
                    CancellationToken.None);
                Assert.False(result.Success);
                Assert.Contains("maximum number of tool rounds", result.Error);
                Assert.Equal(OpenAiCompatibleAgentRunner.MaxToolRounds, result.ToolCalls);
                Assert.Equal(OpenAiCompatibleAgentRunner.MaxToolRounds, looping.Requests.Count);
            }

            ScriptedChatClient customClient = new ScriptedChatClient();
            customClient.Responses.Enqueue(AgentChatResponse.Ok(null, new[]
            {
                new AgentToolCallRequest {Id = "call_custom", Name = "echo", ArgumentsJson = "{\"text\":\"custom\"}"}
            }));
            customClient.Responses.Enqueue(AgentChatResponse.Ok("custom final", null));
            List<AgentToolInvocation> invocations = new List<AgentToolInvocation>();
            using (OpenAiCompatibleAgentRunner runner = new OpenAiCompatibleAgentRunner(customClient))
            {
                Assert.Equal("http://custom.invalid/v1/chat/completions", runner.EndpointUrl.OriginalString);
                Assert.Equal("http://custom.invalid/v1/models", runner.ModelsEndpointUrl.OriginalString);
                Assert.True(runner.TryListModels(out List<AgentModelInfo> models, out string listError), listError);
                Assert.Equal("custom-model", Assert.Single(models).Id);
                AgentRunResult result = runner.Run("System", new List<AgentChatMessage>(), registry,
                    invocations.Add, CancellationToken.None);
                Assert.True(result.Success, result.Error);
                Assert.Equal("custom final", result.Content);
                Assert.Equal(2, customClient.ChatCalls);
                Assert.Contains("custom", Assert.Single(invocations).ResultText);
            }

            Assert.False(customClient.Disposed);
            Assert.Throws<ArgumentNullException>(() => new OpenAiCompatibleAgentRunner((IAgentChatClient) null));
        }

        /// <summary>
        /// Tests that runner build helpers normalize names and filter messages
        /// </summary>
        [Fact]
        public void Runner_BuildHelpersNormalizeNamesAndFilterMessages()
        {
            Assert.Equal("echo", OpenAiCompatibleAgentRunner.NormalizeToolName(" ALIS_echo "));
            Assert.Equal("read_file", OpenAiCompatibleAgentRunner.NormalizeToolName("read_file"));
            Assert.Equal(string.Empty, OpenAiCompatibleAgentRunner.NormalizeToolName(null));

            List<object> messages = OpenAiCompatibleAgentRunner.BuildMessages("System", new List<AgentChatMessage>
            {
                null,
                AgentChatMessage.Create(AgentMessageKind.User, "Hello"),
                AgentChatMessage.Create(AgentMessageKind.Assistant, "Hi"),
                AgentChatMessage.Create(AgentMessageKind.Tool, "tool result", "assistant", "echo"),
                AgentChatMessage.Create(AgentMessageKind.System, "system note"),
                AgentChatMessage.Create(AgentMessageKind.Error, "error"),
                AgentChatMessage.Create(AgentMessageKind.User, "   ")
            });
            Assert.Equal(3, messages.Count);
            Assert.Equal("system", AgentJson.GetString(AgentJson.AsObject(messages[0]), "role"));
            Assert.Equal("user", AgentJson.GetString(AgentJson.AsObject(messages[1]), "role"));
            Assert.Equal("assistant", AgentJson.GetString(AgentJson.AsObject(messages[2]), "role"));
            List<AgentChatCompletionMessage> completionMessages =
                OpenAiCompatibleAgentRunner.BuildCompletionMessages("", null);
            Assert.Empty(completionMessages);
            Assert.Empty(OpenAiCompatibleAgentRunner.BuildMessages("", null));

            McpToolRegistry registry = CreateEchoRegistry(out _);
            Assert.Empty(OpenAiCompatibleAgentRunner.BuildTools(null));
            Assert.Equal(4, OpenAiCompatibleAgentRunner.BuildTools(registry).Count);
            AgentToolPolicy policy = AgentToolPolicy.AllowOnly("read_file");
            List<object> filtered = OpenAiCompatibleAgentRunner.BuildTools(registry, policy);
            Assert.Single(filtered);
            Assert.Equal("read_file", AgentJson.GetString(
                AgentJson.GetObject(AgentJson.AsObject(filtered[0]), "function"), "name"));
            Assert.Empty(AgentToolPolicy.AllowOnly().Filter(registry));
            Assert.Equal(2, AgentToolPolicy.AllowOnly("echo", "read_file").Filter(registry).Count);
        }
    }
}
