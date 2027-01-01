using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>
    ///     Covers remaining MCP client, transport and server branches without real external
    ///     network calls.
    /// </summary>
    public class McpClientAndServerRemainingCoverageTests
    {
        /// <summary>
        ///     Scripted transport returning queued responses and optional one-shot failures.
        /// </summary>
        private sealed class ScriptedTransport : IMcpClientTransport
        {
            /// <summary>
            ///     Gets the queued response payloads.
            /// </summary>
            public Queue<string> Responses { get; } = new Queue<string>();

            /// <summary>
            ///     Gets or sets whether the next send fails.
            /// </summary>
            public bool FailOnNext { get; set; }

            /// <summary>
            ///     Gets or sets the error reported for the next failed send.
            /// </summary>
            public string Error { get; set; } = string.Empty;

            /// <summary>
            ///     Sends a message to the scripted transport.
            /// </summary>
            public bool Send(string messageJson, bool expectsResponse, out string responseJson, out string error)
            {
                if (FailOnNext)
                {
                    FailOnNext = false;
                    responseJson = null;
                    error = Error;
                    return false;
                }

                responseJson = expectsResponse && Responses.Count > 0 ? Responses.Dequeue() : null;
                error = string.Empty;
                return true;
            }

            /// <summary>
            ///     Releases no resources.
            /// </summary>
            public void Dispose()
            {
            }
        }

        /// <summary>
        ///     HTTP handler that delegates each request to a queued responder.
        /// </summary>
        private sealed class QueueHandler : HttpMessageHandler
        {
            /// <summary>
            ///     Gets the queued responders.
            /// </summary>
            public Queue<Func<HttpRequestMessage, HttpResponseMessage>> Responders { get; } =
                new Queue<Func<HttpRequestMessage, HttpResponseMessage>>();

            /// <summary>
            ///     Invokes the next queued responder.
            /// </summary>
            protected override HttpResponseMessage Send(HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                return Responders.Dequeue()(request);
            }

            /// <summary>
            ///     Invokes the next queued responder asynchronously.
            /// </summary>
            protected override System.Threading.Tasks.Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                return System.Threading.Tasks.Task.FromResult(Responders.Dequeue()(request));
            }
        }

        /// <summary>
        ///     Verifies HTTP transport null auth, null message body, null response content and
        ///     session header blank-value handling.
        /// </summary>
        [Fact]
        public void McpHttpClientTransport_CoversNullInputsAndSessionHeaderValues()
        {
            QueueHandler handler = new QueueHandler();
            handler.Responders.Enqueue(_ =>
            {
                HttpResponseMessage response = new HttpResponseMessage(HttpStatusCode.OK) { Content = null };
                response.Headers.TryAddWithoutValidation("Mcp-Session-Id", new[] { "   " });
                return response;
            });
            handler.Responders.Enqueue(_ =>
            {
                HttpResponseMessage response = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("ignored")
                };
                response.Headers.TryAddWithoutValidation("Mcp-Session-Id", new[] { "  ", " sid-2 " });
                return response;
            });
            McpHttpClientTransport transport = new McpHttpClientTransport(
                "https://example.test/mcp", null, handler);

            Assert.True(transport.Send(null, false, out string responseJson, out string error), error);
            Assert.Null(responseJson);
            Assert.Equal(string.Empty, transport.SessionId);

            Assert.True(transport.Send("{}", false, out _, out error), error);
            Assert.Equal("sid-2", transport.SessionId);

            transport.Dispose();
        }

        /// <summary>
        ///     Verifies stdio transport null constructor values, repeated sends, invalid process
        ///     state and stderr draining paths.
        /// </summary>
        [Fact]
        public void McpStdioClientTransport_CoversNullsRepeatSendAndFailurePaths()
        {
            using (McpStdioClientTransport empty = new McpStdioClientTransport(null, null, null, null))
            {
                Assert.False(empty.Send("{}", true, out _, out string error));
                Assert.Contains("required", error, StringComparison.OrdinalIgnoreCase);
            }

            if (OperatingSystem.IsWindows())
            {
                return;
            }

            using (McpStdioClientTransport cat = new McpStdioClientTransport("/bin/cat"))
            {
                Assert.True(cat.Send("first", false, out _, out string error), error);
                Assert.True(cat.Send(null, false, out _, out error), error);
            }

            McpStdioClientTransport broken = new McpStdioClientTransport("/bin/cat");
            Process unstarted = new Process
            {
                StartInfo = new ProcessStartInfo { RedirectStandardInput = true }
            };
            FieldInfo processField = typeof(McpStdioClientTransport).GetField("_process",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(processField);
            processField.SetValue(broken, unstarted);

            Assert.False(broken.Send("{}", true, out _, out string brokenError));
            Assert.Contains("MCP stdio request failed", brokenError);
            broken.Dispose();

            using (McpStdioClientTransport shell = new McpStdioClientTransport(
                       "/bin/sh", "-c \"echo err >&2; read line\"", "/"))
            {
                Assert.False(shell.Send("one", true, out _, out string shellError));
                Assert.Contains("closed", shellError, StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>
        ///     Verifies client disposal, malformed initialize result and all uninitialized guard
        ///     branches.
        /// </summary>
        [Fact]
        public void McpClient_DisposedInitializeAndUninitializedGuards_ReturnErrors()
        {
            ScriptedTransport transport = new ScriptedTransport();
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":5}");
            McpClient client = new McpClient(transport);

            Assert.False(client.Initialize(out string error));
            Assert.Contains("JSON object", error);

            Assert.True(client.CallTool("tool", null).IsError);
            Assert.Contains("not initialized", client.CallTool("tool", null).Text,
                StringComparison.OrdinalIgnoreCase);
            Assert.False(client.ListResources(out _, out error));
            Assert.Contains("not initialized", error, StringComparison.OrdinalIgnoreCase);
            Assert.False(client.ReadResource("uri", out _, out error));
            Assert.Contains("not initialized", error, StringComparison.OrdinalIgnoreCase);
            Assert.False(client.ListPrompts(out _, out error));
            Assert.Contains("not initialized", error, StringComparison.OrdinalIgnoreCase);
            Assert.False(client.GetPrompt("prompt", null, out _, out error));
            Assert.Contains("not initialized", error, StringComparison.OrdinalIgnoreCase);

            client.Dispose();
            Assert.False(client.Initialize(out error));
            Assert.Contains("disposed", error, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        ///     Verifies initialized client failure, null argument, structured result, prompt content
        ///     and null prefix import branches.
        /// </summary>
        [Fact]
        public void McpClient_InitializedOperations_CoverFailureAndParsingBranches()
        {
            ScriptedTransport transport = new ScriptedTransport();
            transport.Responses.Enqueue(
                "{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{\"protocolVersion\":\"2025-11-25\",\"serverInfo\":{\"name\":\"srv\",\"version\":\"1\"}}}");
            using McpClient client = new McpClient(transport);
            Assert.True(client.Initialize(out string error), error);

            transport.FailOnNext = true;
            transport.Error = "tools offline";
            Assert.False(client.ListTools(out _, out error));
            Assert.Contains("tools offline", error);

            transport.FailOnNext = true;
            transport.Error = "call offline";
            McpToolResult callFailure = client.CallTool("tool", null);
            Assert.True(callFailure.IsError);
            Assert.Contains("call offline", callFailure.Text);

            transport.FailOnNext = true;
            transport.Error = "resources offline";
            Assert.False(client.ListResources(out _, out error));
            Assert.Contains("resources offline", error);

            transport.FailOnNext = true;
            transport.Error = "prompts offline";
            Assert.False(client.ListPrompts(out _, out error));
            Assert.Contains("prompts offline", error);

            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"result\":{\"contents\":[]}}");
            Assert.True(client.ReadResource(null, out List<McpResourceContent> contents, out error), error);
            Assert.Empty(contents);

            transport.Responses.Enqueue(
                "{\"jsonrpc\":\"2.0\",\"result\":{\"content\":[{\"type\":\"text\",\"text\":\"ok\"}]}}");
            McpToolResult plain = client.CallTool(null, null);
            Assert.False(plain.IsError);
            Assert.Equal("ok", plain.Text);
            Assert.Null(plain.StructuredContent);

            transport.Responses.Enqueue(
                "{\"jsonrpc\":\"2.0\",\"result\":{\"messages\":[{\"role\":\"user\"},{\"role\":\"assistant\",\"content\":null}]}}");
            Assert.True(client.GetPrompt("prompt", null, out McpPromptResult prompt, out error), error);
            Assert.Equal(2, prompt.Messages.Count);
            Assert.Equal(string.Empty, prompt.Messages[0].Content);
            Assert.Equal(string.Empty, prompt.Messages[1].Content);

            transport.Responses.Enqueue(
                "{\"jsonrpc\":\"2.0\",\"result\":{\"tools\":[{\"name\":\"remote\",\"description\":\"d\"}]}}");
            McpToolRegistry registry = new McpToolRegistry();
            Assert.True(client.ImportTools(registry, null));
            Assert.Equal(1, registry.Count);
            Assert.Equal("remote", registry.Definitions[0].Name);
        }

        /// <summary>
        ///     Verifies the server exposes its underlying tool registry.
        /// </summary>
        [Fact]
        public void McpServer_ToolsProperty_ReturnsRegistryInstance()
        {
            McpToolRegistry registry = new McpToolRegistry();
            McpServer server = new McpServer(registry);

            Assert.Same(registry, server.Tools);
        }
    }
}
