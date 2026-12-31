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
    /// <summary>
    ///     Covers remaining model, serialization, HTTP response and tool-call parsing branches
    ///     of <see cref="AgentChat" />.
    /// </summary>
    public class AgentChatAdditionalCoverageTests
    {
        private sealed class QueueHandler : HttpMessageHandler
        {
            private readonly Queue<Func<HttpRequestMessage, HttpResponseMessage>> _responses =
                new Queue<Func<HttpRequestMessage, HttpResponseMessage>>();

            public void Then(Func<HttpRequestMessage, HttpResponseMessage> response) => _responses.Enqueue(response);

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                return Task.FromResult(_responses.Dequeue()(request));
            }

            protected override HttpResponseMessage Send(HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                return _responses.Dequeue()(request);
            }
        }

        private static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK)
        {
            return new HttpResponseMessage(status)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }

        private static AgentChatCompletionRequest SimpleRequest() => new AgentChatCompletionRequest
        {
            Messages = new List<AgentChatCompletionMessage>
            {
                new AgentChatCompletionMessage { Role = "user", Content = "hi" }
            }
        };

        /// <summary>
        ///     Verifies message, request, response and endpoint edge branches.
        /// </summary>
        [Fact]
        public void ChatModels_EdgeInputs_SerializeExpectedDefaultsAndEndpoints()
        {
            AgentChatCompletionMessage empty = new AgentChatCompletionMessage
            {
                Role = "   ",
                Content = null,
                ToolCallId = string.Empty,
                ToolCalls = null
            };
            Dictionary<string, object> emptyJson = empty.ToJson();
            Assert.Equal("user", AgentJson.GetString(emptyJson, "role"));
            Assert.Null(emptyJson["content"]);
            Assert.False(emptyJson.ContainsKey("tool_call_id"));
            Assert.False(emptyJson.ContainsKey("tool_calls"));

            AgentChatCompletionMessage callsMessage = new AgentChatCompletionMessage
            {
                Role = "assistant",
                ToolCalls = new List<AgentToolCallRequest>
                {
                    null,
                    new AgentToolCallRequest { Id = null, Name = null, ArgumentsJson = "  " }
                }
            };
            List<object> callList = AgentJson.GetArray(callsMessage.ToJson(), "tool_calls");
            Dictionary<string, object> call = AgentJson.AsObject(callList[0]);
            Assert.Equal(string.Empty, AgentJson.GetString(call, "id"));
            Dictionary<string, object> function = AgentJson.GetObject(call, "function");
            Assert.Equal(string.Empty, AgentJson.GetString(function, "name"));
            Assert.Equal("{}", AgentJson.GetString(function, "arguments"));

            AgentChatCompletionRequest request = new AgentChatCompletionRequest
            {
                Model = "   ",
                Messages = null,
                Tools = new List<object> { new Dictionary<string, object>() },
                ToolChoice = "   ",
                Temperature = null,
                MaxTokens = null
            };
            Dictionary<string, object> payload = request.ToJson("fallback");
            Assert.Equal("fallback", AgentJson.GetString(payload, "model"));
            Assert.Empty(AgentJson.GetArray(payload, "messages"));
            Assert.Equal("auto", AgentJson.GetString(payload, "tool_choice"));
            Assert.False(payload.ContainsKey("temperature"));
            Assert.False(payload.ContainsKey("max_tokens"));

            AgentChatCompletionRequest noTools = new AgentChatCompletionRequest
            {
                Model = "  trimmed  ",
                Messages = new List<AgentChatCompletionMessage>(),
                Tools = null
            };
            Dictionary<string, object> noToolsPayload = noTools.ToJson("fallback");
            Assert.Equal("trimmed", AgentJson.GetString(noToolsPayload, "model"));
            Assert.False(noToolsPayload.ContainsKey("tools"));

            AgentChatResponse ok = AgentChatResponse.Ok(null, null, null, null);
            Assert.True(ok.Success);
            Assert.Equal(string.Empty, ok.Content);
            Assert.Empty(ok.ToolCalls);
            Assert.Equal(string.Empty, ok.FinishReason);
            Assert.Equal(string.Empty, ok.Model);
            Assert.Equal("Model request failed.", AgentChatResponse.Fail(null).Error);

            Uri defaultEndpoint = OpenAiCompatibleChatClient.BuildEndpointUrl(null, null);
            Assert.EndsWith("/v1", defaultEndpoint.OriginalString);
            AgentSettings custom = new AgentSettings
            {
                Provider = "openai-compatible",
                BaseUrl = new Uri("http://host/v1/MODELS")
            };
            Assert.Equal("http://host/v1/MODELS",
                OpenAiCompatibleChatClient.BuildEndpointUrl(custom, "/models").OriginalString);
        }

        /// <summary>
        ///     Verifies listing fallback fields, numeric parsing, transport failures, truncated
        ///     excerpts and null response content.
        /// </summary>
        [Fact]
        public void ChatClient_TryListModels_CoversFallbackParsingAndErrors()
        {
            QueueHandler handler = new QueueHandler();
            handler.Then(_ => Json(
                "{\"models\":[{\"id\":\" m1 \",\"context_window\":4096,\"supports_tools\":false},"
                + "{\"name\":\"m2\",\"context_window\":123.6},"
                + "{\"id\":\"m3\",\"context_window\":\"2048\"},"
                + "{\"id\":\"m4\",\"context_length\":\"bad\",\"context_window\":true},"
                + "null,{\"id\":\"  \"}]}"));
            handler.Then(_ => throw new HttpRequestException("listing boom"));
            handler.Then(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = null });
            handler.Then(_ => new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent(new string('x', 1200), Encoding.UTF8, "text/plain")
            });
            handler.Then(_ => new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = null });

            using OpenAiCompatibleChatClient client =
                new OpenAiCompatibleChatClient(new AgentSettings(), handler);

            Assert.True(client.TryListModels(out List<AgentModelInfo> models, out string error), error);
            Assert.Equal(4, models.Count);
            Assert.Equal("m1", models[0].Id);
            Assert.Equal(4096, models[0].ContextLength);
            Assert.False(models[0].SupportsTools);
            Assert.Equal("m2", models[1].Id);
            Assert.Equal(124, models[1].ContextLength);
            Assert.Equal("m3", models[2].Id);
            Assert.Equal(2048, models[2].ContextLength);
            Assert.Equal("m4", models[3].Id);
            Assert.Equal(0, models[3].ContextLength);
            Assert.True(models[3].SupportsTools);

            Assert.False(client.TryListModels(out _, out error));
            Assert.Contains("listing boom", error);

            Assert.False(client.TryListModels(out _, out error));
            Assert.Contains("not valid JSON", error);

            Assert.False(client.TryListModels(out _, out error));
            Assert.Contains("...", error);
            Assert.Contains("400", error);

            Assert.False(client.TryListModels(out _, out error));
            Assert.Contains("400", error);
        }

        /// <summary>
        ///     Verifies chat request validation, malformed responses, tool-call variants and
        ///     null response content.
        /// </summary>
        [Fact]
        public void ChatClient_Chat_CoversMalformedResponsesAndToolCallVariants()
        {
            QueueHandler handler = new QueueHandler();
            handler.Then(_ => Json("{}"));
            handler.Then(_ => Json("{\"choices\":[123]}"));
            handler.Then(_ => Json(
                "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":null,\"tool_calls\":["
                + "{\"name\":\"topLevel\"},"
                + "{\"function\":{\"arguments\":{\"x\":1}}},"
                + "{\"function\":{\"name\":\"f\",\"arguments\":\"   \"},\"arguments\":{\"top\":1}},"
                + "{\"function\":{\"name\":\"g\"},\"arguments\":5},"
                + "{\"name\":\"   \",\"arguments\":{\"direct\":2}},"
                + "{\"id\":\"fixed\",\"function\":null,\"arguments\":\"{\\\"a\\\":2}\"}"
                + "]},\"finish_reason\":null}],\"model\":null}"));
            handler.Then(_ => Json("{\"choices\":[{\"message\":{\"content\":\"ok\"}}]}"));
            handler.Then(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = null });

            OpenAiCompatibleChatClient client =
                new OpenAiCompatibleChatClient(new AgentSettings(), handler);
            try
            {
                AgentChatResponse noChoices = client.Chat(SimpleRequest(), CancellationToken.None);
                Assert.False(noChoices.Success);
                Assert.Contains("no choices", noChoices.Error);

                AgentChatResponse invalidChoice = client.Chat(SimpleRequest(), CancellationToken.None);
                Assert.False(invalidChoice.Success);
                Assert.Contains("no message", invalidChoice.Error);

                AgentChatResponse parsed = client.Chat(SimpleRequest(), CancellationToken.None);
                Assert.True(parsed.Success, parsed.Error);
                Assert.Equal(string.Empty, parsed.Content);
                Assert.Equal("qwen3:8b", parsed.Model);
                Assert.Equal(6, parsed.ToolCalls.Count);
                Assert.Equal("call_0", parsed.ToolCalls[0].Id);
                Assert.Equal("topLevel", parsed.ToolCalls[0].Name);
                Assert.Equal("{}", parsed.ToolCalls[0].ArgumentsJson);
                Assert.Equal("call_1", parsed.ToolCalls[1].Id);
                Assert.Equal(string.Empty, parsed.ToolCalls[1].Name);
                Assert.Equal("{\"x\":1}", parsed.ToolCalls[1].ArgumentsJson);
                Assert.Equal("call_2", parsed.ToolCalls[2].Id);
                Assert.Equal("f", parsed.ToolCalls[2].Name);
                Assert.Equal("{}", parsed.ToolCalls[2].ArgumentsJson);
                Assert.Equal("call_3", parsed.ToolCalls[3].Id);
                Assert.Equal("g", parsed.ToolCalls[3].Name);
                Assert.Equal("{}", parsed.ToolCalls[3].ArgumentsJson);
                Assert.Equal("call_4", parsed.ToolCalls[4].Id);
                Assert.Equal("   ", parsed.ToolCalls[4].Name);
                Assert.Equal("{\"direct\":2}", parsed.ToolCalls[4].ArgumentsJson);
                Assert.Equal("fixed", parsed.ToolCalls[5].Id);
                Assert.Equal(string.Empty, parsed.ToolCalls[5].Name);
                Assert.Equal("{\"a\":2}", parsed.ToolCalls[5].ArgumentsJson);

                AgentChatResponse defaults = client.Chat(SimpleRequest(), CancellationToken.None);
                Assert.True(defaults.Success, defaults.Error);
                Assert.Equal("ok", defaults.Content);
                Assert.Equal(string.Empty, defaults.FinishReason);
                Assert.Equal("qwen3:8b", defaults.Model);

                AgentChatResponse nullBody = client.Chat(SimpleRequest(), CancellationToken.None);
                Assert.False(nullBody.Success);
                Assert.Contains("not valid JSON", nullBody.Error);

                AgentChatResponse nullMessages = client.Chat(
                    new AgentChatCompletionRequest { Messages = null }, CancellationToken.None);
                Assert.False(nullMessages.Success);
                Assert.Contains("no messages", nullMessages.Error);
            }
            finally
            {
                client.Dispose();
                client.Dispose();
            }
        }
    }
}
