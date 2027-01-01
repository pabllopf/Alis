// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:McpClientErrorResponseCoverageTests.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Extension.Ai.Agent;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>
    ///     Covers malformed MCP client response diagnostics across list and get operations.
    /// </summary>
    public class McpClientErrorResponseCoverageTests
    {
        /// <summary>
        ///     Transport returning queued JSON responses.
        /// </summary>
        private sealed class QueueTransport : IMcpClientTransport
        {
            /// <summary>
            ///     Gets the queued response payloads.
            /// </summary>
            public Queue<string> Responses { get; } = new Queue<string>();

            /// <summary>
            ///     Returns the next queued response for request messages.
            /// </summary>
            /// <param name="messageJson">Request JSON.</param>
            /// <param name="expectsResponse">Whether a response is expected.</param>
            /// <param name="responseJson">Dequeued response.</param>
            /// <param name="error">Empty error.</param>
            /// <returns>True when the send succeeds.</returns>
            public bool Send(string messageJson, bool expectsResponse, out string responseJson, out string error)
            {
                responseJson = expectsResponse ? Responses.Dequeue() : null;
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
        ///     Creates an initialized client with the supplied queued responses.
        /// </summary>
        /// <param name="transport">The queue transport.</param>
        /// <returns>The initialized client.</returns>
        private static McpClient CreateClient(QueueTransport transport)
        {
            transport.Responses.Enqueue(
                "{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{\"protocolVersion\":\"2025-11-25\",\"serverInfo\":{\"name\":\"srv\",\"version\":\"1\"}}}");
            McpClient client = new McpClient(transport);
            Assert.True(client.Initialize(out string error), error);
            return client;
        }

        /// <summary>
        ///     Verifies missing result arrays and non-object results report descriptive errors.
        /// </summary>
        [Fact]
        public void Operations_WhenResultPayloadIsMalformed_ReportDescriptiveErrors()
        {
            QueueTransport transport = new QueueTransport();
            using McpClient client = CreateClient(transport);
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":2,\"result\":{}}");
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":3,\"result\":{}}");
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":4,\"result\":{}}");
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":5,\"result\":{}}");
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":6,\"result\":5}");
            transport.Responses.Enqueue("{\"jsonrpc\":\"2.0\",\"id\":7,\"result\":5}");

            Assert.False(client.ListTools(out _, out string error));
            Assert.Contains("no tools array", error);

            Assert.False(client.ListResources(out _, out error));
            Assert.Contains("no resources array", error);

            Assert.False(client.ReadResource("uri", out _, out error));
            Assert.Contains("no contents array", error);

            Assert.False(client.ListPrompts(out _, out error));
            Assert.Contains("no prompts array", error);

            Assert.False(client.GetPrompt("prompt", null, out _, out error));
            Assert.Contains("JSON object", error);

            McpToolResult result = client.CallTool("tool", null);
            Assert.True(result.IsError);
            Assert.Contains("JSON object", result.Text);
        }
    }
}
