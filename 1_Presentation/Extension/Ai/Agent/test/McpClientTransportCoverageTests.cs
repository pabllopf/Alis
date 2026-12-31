using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>
    ///     Covers local, HTTP and stdio transport fallbacks plus malformed/rich MCP client
    ///     list, prompt and error-conversion branches.
    /// </summary>
    public class McpClientTransportCoverageTests
    {
        private sealed class ScriptedTransport : IMcpClientTransport
        {
            public Queue<string> Responses { get; } = new Queue<string>();
            public List<string> SentMessages { get; } = new List<string>();
            public bool Succeed { get; set; } = true;
            public string Error { get; set; } = string.Empty;
            public int FailOnCall { get; set; }
            private int _calls;

            public bool Send(string messageJson, bool expectsResponse, out string responseJson, out string error)
            {
                _calls++;
                SentMessages.Add(messageJson);
                if (!Succeed || (FailOnCall > 0 && _calls == FailOnCall))
                {
                    responseJson = null;
                    error = Error;
                    return false;
                }

                responseJson = expectsResponse && Responses.Count > 0 ? Responses.Dequeue() : null;
                error = string.Empty;
                return true;
            }

            public void Dispose()
            {
            }
        }

        private sealed class RecordingHandler : HttpMessageHandler
        {
            public Func<HttpRequestMessage, HttpResponseMessage> Responder { get; set; }
            public List<HttpRequestMessage> Requests { get; } = new List<HttpRequestMessage>();

            protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Requests.Add(request);
                return Responder(request);
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                return Task.FromResult(Send(request, cancellationToken));
            }
        }

        /// <summary>
        ///     Verifies the in-process transport validates its server, handles notifications and
        ///     reports disposal and unhandled request errors.
        /// </summary>
        [Fact]
        public void LocalTransport_HandlesDisposalNotificationsAndFailures()
        {
            Assert.Throws<ArgumentNullException>(() => new McpLocalClientTransport(null));
            McpServer server = new McpServer(new McpToolRegistry());
            McpLocalClientTransport transport = new McpLocalClientTransport(server);

            Assert.True(transport.Send("{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}", false,
                out string response, out string error));
            Assert.Null(response);
            Assert.Equal(string.Empty, error);

            bool handled = transport.Send("{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}", true, out response, out error);
            Assert.False(handled);
            Assert.Contains("did not return a response", error);

            transport.Dispose();
            Assert.False(transport.Send("{}", false, out _, out error));
            Assert.Contains("disposed", error, StringComparison.OrdinalIgnoreCase);
            transport.Dispose();
        }

        /// <summary>
        ///     Verifies the HTTP transport validates endpoints, tracks session headers, truncates
        ///     long errors and tolerates handler exceptions.
        /// </summary>
        [Fact]
        public void HttpTransport_HandlesEndpointValidationSessionsStatusesAndExceptions()
        {
            McpHttpClientTransport empty = new McpHttpClientTransport(null);
            Assert.Null(empty.EndpointUrl);
            Assert.False(empty.Send("{}", true, out _, out string error));
            Assert.Contains("endpoint URL", error, StringComparison.OrdinalIgnoreCase);

            RecordingHandler handler = new RecordingHandler();
            int call = 0;
            handler.Responder = request =>
            {
                call++;
                if (call == 1)
                {
                    HttpResponseMessage first = new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("{\"result\":{}}")
                    };
                    first.Headers.TryAddWithoutValidation("Mcp-Session-Id", "  session-42  ");
                    return first;
                }

                if (call == 2)
                {
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("ignored") };
                }

                if (call == 3)
                {
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("   ") };
                }

                if (call == 4)
                {
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("body") };
                }

                if (call == 5)
                {
                    return new HttpResponseMessage(HttpStatusCode.InternalServerError)
                    {
                        Content = new StringContent(new string('x', 1200))
                    };
                }

                throw new HttpRequestException("network down");
            };

            McpHttpClientTransport transport = new McpHttpClientTransport("https://example.test/mcp", " secret ", handler);
            Assert.Equal("https://example.test/mcp", transport.EndpointUrl.OriginalString);
            Assert.True(transport.Send("{\"id\":1}", true, out string response, out error), error);
            Assert.Equal("{\"result\":{}}", response);
            Assert.Equal("session-42", transport.SessionId);
            Assert.Equal("Bearer secret", handler.Requests[0].Headers.Authorization.ToString());

            Assert.True(transport.Send("{\"method\":\"notify\"}", false, out _, out error));
            Assert.NotNull(handler.Requests[1].Headers.GetValues("Mcp-Session-Id"));

            Assert.False(transport.Send("{}", true, out _, out error));
            Assert.Contains("empty", error, StringComparison.OrdinalIgnoreCase);

            Assert.True(transport.Send("{}", false, out _, out error));

            Assert.False(transport.Send("{}", true, out _, out error));
            Assert.Contains("500", error);
            Assert.EndsWith("...", error);

            Assert.False(transport.Send("{}", true, out _, out error));
            Assert.Contains("network down", error);

            transport.Dispose();
            transport.Dispose();
            Assert.False(transport.Send("{}", true, out _, out error));
            Assert.Contains("disposed", error, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        ///     Verifies stdio transports echo responses, skip blank lines, detect closed output
        ///     and dispose processes cleanly.
        /// </summary>
        [Fact]
        public void StdioTransport_CatAndShellProcessesCoverResponsesAndDisposal()
        {
            if (!OperatingSystem.IsMacOS() && !OperatingSystem.IsLinux())
            {
                return;
            }

            McpStdioClientTransport notifyCat = new McpStdioClientTransport("/bin/cat");
            Assert.True(notifyCat.Send("{}", false, out _, out string error));
            Assert.Equal(string.Empty, error);
            notifyCat.Dispose();

            McpStdioClientTransport cat = new McpStdioClientTransport("/bin/cat");
            Assert.True(cat.Send("\n\nfinal-message", true, out string response, out error));
            Assert.Equal("final-message", response);
            cat.Dispose();
            Assert.False(cat.Send("{}", true, out _, out error));
            Assert.Contains("disposed", error, StringComparison.OrdinalIgnoreCase);
            cat.Dispose();

            McpStdioClientTransport shell = new McpStdioClientTransport("/bin/sh", "-c \"read x\"", "/",
                new Dictionary<string, string> { ["ALIS_MCP_TEST"] = "1" });
            Assert.False(shell.Send("one-line", true, out _, out error));
            Assert.Contains("closed", error, StringComparison.OrdinalIgnoreCase);
            shell.Dispose();
            shell.Dispose();
        }

        /// <summary>
        ///     Verifies client list and prompt parsing handles malformed items, schema defaults,
        ///     blob content, structured tool output, text concatenation and error fallbacks.
        /// </summary>
        [Fact]
        public void Client_ParsingHandlesMalformedAndRichItems()
        {
            ScriptedTransport transport = new ScriptedTransport();
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{\"protocolVersion\":\"2025-11-25\",\"serverInfo\":{\"name\":\"srv\",\"version\":\"9\"}}}");
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":2,\"result\":{\"tools\":[5,{\"description\":\"no-name\"},{\"name\":\"good\"},{\"name\":\"schema\",\"description\":\"d\",\"inputSchema\":{\"type\":\"object\"}}]}}");
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":3,\"result\":{\"content\":[null,{\"type\":\"image\",\"text\":\"ignored\"},{\"type\":\"text\",\"text\":\"first\"},{\"type\":\"text\",\"text\":\"second\"}],\"structuredContent\":{\"k\":1}}}");
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":4,\"result\":{\"isError\":true,\"content\":[]}}");
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":5,\"result\":{\"isError\":true,\"content\":[{\"type\":\"text\",\"text\":\"bad\"}]}}");
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":6,\"result\":{\"resources\":[null,{\"uri\":\"https://example.test/a\",\"name\":\"A\",\"description\":\"d\",\"mimeType\":\"text/plain\"}]}}");
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":7,\"result\":{\"contents\":[null,{\"blob\":\"AAAA\",\"mimeType\":\"image/png\"},{\"text\":\"body\",\"uri\":\"alis://x\"}]}}");
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":8,\"result\":{\"prompts\":[null,{\"name\":\"p\",\"description\":\"d\",\"arguments\":\"not-array\"},{\"name\":\"q\",\"arguments\":[null,{\"name\":\"arg\",\"description\":\"ad\",\"required\":true}]}]}}");
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":9,\"result\":{\"description\":\"desc\",\"messages\":[null,{\"role\":\"assistant\",\"content\":\"plain\"},{\"content\":{\"text\":\"obj\"}},{\"role\":\"tool\",\"content\":123}]}}");
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":10,\"result\":{\"messages\":null}}");
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":11,\"error\":{}}");
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"result\":{}}");
            transport.Responses.Enqueue("{\"id\":null,\"result\":{}}");

            using McpClient client = new McpClient(transport, "  ", " ");
            Assert.True(client.Initialize(out string error), error);
            Assert.Contains("alis-ai-extension", transport.SentMessages[0]);
            Assert.Contains("1.0.0", transport.SentMessages[0]);

            Assert.True(client.ListTools(out List<McpToolDefinition> tools, out error), error);
            Assert.Equal(2, tools.Count);
            Assert.Equal("good", tools[0].Name);
            Assert.Equal("object", AgentJson.GetString(tools[0].InputSchema, "type", string.Empty));

            McpToolResult rich = client.CallTool("x", null);
            Assert.False(rich.IsError);
            Assert.Equal("first\nsecond", rich.Text);
            Assert.NotNull(rich.StructuredContent);

            McpToolResult emptyError = client.CallTool("x", null);
            Assert.True(emptyError.IsError);
            Assert.Equal("Remote tool failed.", emptyError.Text);

            McpToolResult textError = client.CallTool("x", null);
            Assert.True(textError.IsError);
            Assert.Equal("bad", textError.Text);

            Assert.True(client.ListResources(out List<McpResourceInfo> resources, out error), error);
            Assert.Equal("https://example.test/a", Assert.Single(resources).Uri.OriginalString);

            Assert.True(client.ReadResource("req://fallback", out List<McpResourceContent> contents, out error), error);
            Assert.Equal(2, contents.Count);
            Assert.True(contents[0].IsBinary);
            Assert.Equal("req://fallback", contents[0].Uri.OriginalString);
            Assert.Equal("alis://x", contents[1].Uri.OriginalString);
            Assert.Equal("body", contents[1].Text);

            Assert.True(client.ListPrompts(out List<McpPromptInfo> prompts, out error), error);
            Assert.Equal(2, prompts.Count);
            Assert.Empty(prompts[0].Arguments);
            McpPromptArgument argument = Assert.Single(prompts[1].Arguments);
            Assert.Equal("arg", argument.Name);
            Assert.True(argument.Required);

            Assert.True(client.GetPrompt("p", new Dictionary<string, string> { ["x"] = null }, out McpPromptResult prompt, out error), error);
            Assert.Equal("desc", prompt.Description);
            Assert.Equal(3, prompt.Messages.Count);
            Assert.Equal("plain", prompt.Messages[0].Content);
            Assert.Equal("user", prompt.Messages[1].Role);
            Assert.Equal("obj", prompt.Messages[1].Content);
            Assert.Equal("tool", prompt.Messages[2].Role);
            Assert.Equal("123", prompt.Messages[2].Content);

            Assert.True(client.GetPrompt(null, null, out McpPromptResult emptyPrompt, out error), error);
            Assert.Empty(emptyPrompt.Messages);

            Assert.False(client.Ping(out error));
            Assert.Contains("MCP error -32000", error);
            Assert.Contains("MCP request failed.", error);
            Assert.True(client.Ping(out error), error);
            Assert.True(client.Ping(out error), error);
        }

        /// <summary>
        ///     Verifies client transport failure branches and uninitialized imports are reported.
        /// </summary>
        [Fact]
        public void Client_DefaultTransportFailuresAndUninitializedImports_AreReported()
        {
            ScriptedTransport offline = new ScriptedTransport { Succeed = false, Error = string.Empty };
            using (McpClient client = new McpClient(offline))
            {
                Assert.False(client.Initialize(out string error));
                Assert.Equal("MCP transport failed.", error);
                Assert.False(client.ImportTools(new McpToolRegistry()));
            }

            ScriptedTransport notificationFail = new ScriptedTransport { FailOnCall = 2, Error = string.Empty };
            notificationFail.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{\"protocolVersion\":\"2025-11-25\"}}");
            using (McpClient client = new McpClient(notificationFail))
            {
                Assert.False(client.Initialize(out string error));
                Assert.Equal("MCP transport failed.", error);
                Assert.False(client.IsInitialized);
            }
        }
    }
}
