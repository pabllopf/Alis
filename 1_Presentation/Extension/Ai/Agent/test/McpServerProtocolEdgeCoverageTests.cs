// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:McpServerProtocolEdgeCoverageTests.cs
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
using Alis.Extension.Ai.Agent;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>
    ///     Covers malformed JSON-RPC requests and handler failure diagnostics of <see cref="McpServer" />.
    /// </summary>
    public class McpServerProtocolEdgeCoverageTests
    {
        /// <summary>
        ///     Verifies parse errors, invalid request shapes and unsupported methods return protocol errors.
        /// </summary>
        [Fact]
        public void HandleMessage_WithMalformedRequests_ReturnsProtocolErrors()
        {
            McpServer server = new McpServer(new McpToolRegistry());

            Assert.True(server.HandleMessage("{", out string response));
            Assert.Contains("-32700", response);

            Assert.True(server.HandleMessage("[]", out response));
            Assert.Contains("-32600", response);

            Assert.True(server.HandleMessage("{\"jsonrpc\":\"2.0\",\"id\":1}", out response));
            Assert.Contains("missing method", response);

            Assert.False(server.HandleMessage("{\"jsonrpc\":\"2.0\"}", out response));
            Assert.Null(response);

            Assert.True(server.HandleMessage(
                "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"unknown/method\"}", out response));
            Assert.Contains("-32601", response);
        }

        /// <summary>
        ///     Verifies initialization negotiates unsupported versions and resource/prompt failures become internal errors.
        /// </summary>
        [Fact]
        public void HandleMessage_WithHandlerFailures_ReturnsInternalErrors()
        {
            McpServer server = new McpServer(new McpToolRegistry());
            server.RegisterResource(new McpResourceDefinition("alis://throwing", "throwing", "d", "text/plain",
                () => throw new InvalidOperationException("read failed")));
            server.RegisterPrompt(new McpPromptDefinition("throwing", "d", Array.Empty<McpPromptArgument>(),
                _ => throw new InvalidOperationException("prompt failed")));

            Assert.True(server.HandleMessage(
                "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"1999-01-01\"}}",
                out string response));
            Assert.Contains("2025-11-25", response);

            Assert.True(server.HandleMessage(
                "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"resources/read\",\"params\":{\"uri\":\"alis://throwing\"}}",
                out response));
            Assert.Contains("-32603", response);
            Assert.Contains("Resource read failed", response);

            Assert.True(server.HandleMessage(
                "{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"prompts/get\",\"params\":{\"name\":\"throwing\"}}",
                out response));
            Assert.Contains("-32603", response);
            Assert.Contains("Prompt expansion failed", response);
        }
    }
}
