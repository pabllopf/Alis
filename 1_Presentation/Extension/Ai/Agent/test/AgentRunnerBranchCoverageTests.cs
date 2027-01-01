// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AgentRunnerBranchCoverageTests.cs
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
using System.Threading;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>
    ///     The agent runner branch coverage tests class
    /// </summary>
    public class AgentRunnerBranchCoverageTests
    {
        /// <summary>
        ///     Tests that run result factories normalize null and whitespace input
        /// </summary>
        [Fact]
        public void RunResultFactories_NormalizeInputs()
        {
            AgentRunResult ok = AgentRunResult.Ok(null, 3);
            Assert.True(ok.Success);
            Assert.Equal(string.Empty, ok.Content);
            Assert.Equal(3, ok.ToolCalls);

            AgentRunResult failed = AgentRunResult.Fail("   ", 2);
            Assert.False(failed.Success);
            Assert.Equal("Agent run failed.", failed.Error);
            Assert.Equal(2, failed.ToolCalls);

            AgentRunResult explicitFailure = AgentRunResult.Fail("boom");
            Assert.Equal("boom", explicitFailure.Error);
        }

        /// <summary>
        ///     Tests that allow and deny ignore null empty and normalized-empty names
        /// </summary>
        [Fact]
        public void ToolPolicy_AllowAndDeny_IgnoreInvalidNames()
        {
            AgentToolPolicy policy = AgentToolPolicy.AllowOnly(null, string.Empty, "   ");
            Assert.False(policy.IsAllowed("read_file"));

            policy.Allow(null, string.Empty, "   ", "alis_");
            policy.Deny(null, string.Empty, "   ", "alis_");
            Assert.False(policy.IsAllowed("read_file"));
            Assert.False(policy.IsAllowed("echo"));
        }

        /// <summary>
        ///     Tests that the runner handles blank tool-call metadata and a null policy
        /// </summary>
        [Fact]
        public void Runner_WithBlankToolMetadataAndNullPolicy_ExecutesTool()
        {
            McpToolRegistry registry = new McpToolRegistry();
            registry.Register("echo", "echo", null, args => McpToolResult.Success("echoed"));
            ScriptedChatClient client = new ScriptedChatClient();
            client.Responses.Enqueue(AgentChatResponse.Ok(null, new[]
            {
                new AgentToolCallRequest {Id = " ", Name = "alis_echo", ArgumentsJson = "  "},
                null
            }));
            client.Responses.Enqueue(AgentChatResponse.Ok(null, null));
            using OpenAiCompatibleAgentRunner runner = new OpenAiCompatibleAgentRunner(client,
                new AgentSettings {Model = " "});
            runner.ToolPolicy = null;
            List<AgentToolInvocation> invocations = new List<AgentToolInvocation>();

            AgentRunResult result = runner.Run(null, null, registry, invocations.Add, CancellationToken.None);

            Assert.True(result.Success, result.Error);
            Assert.Equal(string.Empty, result.Content);
            Assert.Equal(1, result.ToolCalls);
            AgentToolInvocation invocation = Assert.Single(invocations);
            Assert.Equal("echo", invocation.ToolName);
            Assert.Equal("{}", invocation.ArgumentsJson);
            Assert.Equal("echoed", invocation.ResultText);
        }

        /// <summary>
        ///     The scripted chat client class
        /// </summary>
        private sealed class ScriptedChatClient : IAgentChatClient
        {
            /// <summary>
            ///     Gets the queued responses.
            /// </summary>
            public Queue<AgentChatResponse> Responses { get; } = new Queue<AgentChatResponse>();

            /// <inheritdoc />
            public Uri EndpointUrl => new Uri("http://custom.invalid/v1/chat/completions");

            /// <inheritdoc />
            public Uri ModelsEndpointUrl => new Uri("http://custom.invalid/v1/models");

            /// <inheritdoc />
            public bool TryListModels(out List<AgentModelInfo> models, out string error)
            {
                models = new List<AgentModelInfo>();
                error = string.Empty;
                return true;
            }

            /// <inheritdoc />
            public AgentChatResponse Chat(AgentChatCompletionRequest request, CancellationToken cancellationToken)
            {
                return Responses.Count > 0 ? Responses.Dequeue() : AgentChatResponse.Ok("done", null);
            }

            /// <inheritdoc />
            public void Dispose()
            {
            }
        }
    }
}
