using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>
    ///     Covers default field restoration, profile validation, transcript trimming and history
    ///     limits in <see cref="AgentSession" /> and <see cref="AgentChatMessage" />.
    /// </summary>
    public class AgentSessionBranchCoverageTests
    {
        /// <summary>
        ///     Verifies null fields in created and restored messages fall back to safe defaults.
        /// </summary>
        [Fact]
        public void AgentChatMessage_CreateAndRestore_WithNullFields_ApplyDefaults()
        {
            AgentChatMessage created = AgentChatMessage.Create(AgentMessageKind.User, null, null, null);

            Assert.False(string.IsNullOrEmpty(created.Id));
            Assert.Equal(string.Empty, created.Content);
            Assert.Equal(string.Empty, created.AgentId);
            Assert.Equal(string.Empty, created.ToolName);
            Assert.False(string.IsNullOrEmpty(created.TimestampUtc));
            Assert.False(created.IsError);

            AgentChatMessage restored = AgentChatMessage.Restore(null, AgentMessageKind.Tool, null, null, null, null, true);

            Assert.False(string.IsNullOrEmpty(restored.Id));
            Assert.Equal(AgentMessageKind.Tool, restored.Kind);
            Assert.Equal(string.Empty, restored.Content);
            Assert.Equal(string.Empty, restored.AgentId);
            Assert.Equal(string.Empty, restored.ToolName);
            Assert.False(string.IsNullOrEmpty(restored.TimestampUtc));
            Assert.True(restored.IsError);
        }

        /// <summary>
        ///     Verifies configuration fallback, prompt tracking and blank prompt rejection.
        /// </summary>
        [Fact]
        public void Session_ConfigureAndTrackPrompt_WithDefaultsAndMissingAgent_CoverFallbacks()
        {
            AgentSession session = new AgentSession();

            session.Configure(null, "missing-agent", " ");

            Assert.Equal(AgentProfileCatalog.AssistantId, session.ActiveAgentId);
            Assert.Equal(AgentModes.Build, session.Mode);
            Assert.Equal(string.Empty, session.ActivePrompt);
            Assert.False(session.BeginTask(null, null));
            Assert.False(session.BeginTask("   ", null));

            Assert.True(session.BeginTask("  do work  ", "missing-agent"));
            Assert.Equal("do work", session.ActivePrompt);
            Assert.Equal(AgentProfileCatalog.AssistantId, session.ActiveAgentId);
            Assert.True(session.IsRunning);

            session.CancelTask();
            Assert.Equal(AgentTaskState.Cancelled, session.State);
            Assert.Equal("Task cancelled.", session.StatusMessage);

            Assert.True(session.ClearMessages());
            Assert.Equal(string.Empty, session.ActivePrompt);
        }

        /// <summary>
        ///     Verifies removing a non-active custom profile preserves the active profile and mode.
        /// </summary>
        [Fact]
        public void Session_AddOrUpdateAndRemoveAgents_PreserveActiveProfileUntilRemoved()
        {
            AgentSession session = new AgentSession();

            AgentProfile first = new AgentProfile {Id = "first", Name = "First", Mode = AgentModes.Ask};
            AgentProfile second = new AgentProfile {Id = "second", Name = "Second", Mode = AgentModes.Plan};
            Assert.True(session.AddOrUpdateAgent(first, out string error), error);
            Assert.True(session.AddOrUpdateAgent(second, out error), error);
            session.SetMode(AgentModes.Plan);

            Assert.True(session.RemoveAgent("first", out error), error);
            Assert.Equal("second", session.ActiveAgentId);
            Assert.Equal(AgentModes.Plan, session.Mode);

            Assert.True(session.RemoveAgent("second", out error), error);
            Assert.Equal(AgentProfileCatalog.AssistantId, session.ActiveAgentId);
            Assert.Equal(AgentModes.Build, session.Mode);
        }

        /// <summary>
        ///     Verifies blank tool names, null content and long content truncation, plus history
        ///     eviction once the maximum message count is exceeded.
        /// </summary>
        [Fact]
        public void Session_RecordToolCallAndAppendMessages_TrimContentAndCapHistory()
        {
            AgentSession session = new AgentSession();

            session.RecordToolCall("   ", null, false);
            AgentChatMessage tool = Assert.Single(session.GetMessages());
            Assert.Equal(AgentMessageKind.Tool, tool.Kind);
            Assert.Equal("tool", tool.ToolName);
            Assert.Equal(string.Empty, tool.Content);
            Assert.Equal("Called tool: tool", session.StatusMessage);

            session.AppendAssistantMessage(new string('x', 7000));
            AgentChatMessage longMessage = session.GetMessages()[^1];
            Assert.StartsWith(new string('x', 3000), longMessage.Content);
            Assert.Contains("... (truncated) ...", longMessage.Content);
            Assert.EndsWith(new string('x', 3000), longMessage.Content);

            for (int i = 0; i < 405; i++)
            {
                session.AppendSystemMessage("n" + i);
            }

            List<AgentChatMessage> messages = session.GetMessages();
            Assert.Equal(400, messages.Count);
            Assert.Equal("n5", messages[0].Content);
            Assert.Equal("n404", messages[^1].Content);
        }

        /// <summary>
        ///     Verifies transcript imports cover empty arrays and truncation to the latest 400 entries.
        /// </summary>
        [Fact]
        public void Session_ImportTranscript_WithEmptyAndOversizedArrays_ReportsExpectedStatus()
        {
            AgentSession session = new AgentSession();

            Assert.True(session.ImportTranscript("[]", out string error), error);
            Assert.Empty(session.GetMessages());
            Assert.Equal("Ready", session.StatusMessage);
            Assert.Equal(AgentTaskState.Idle, session.State);

            List<AgentChatMessage> source = new List<AgentChatMessage>();
            for (int i = 0; i < 405; i++)
            {
                source.Add(AgentChatMessage.Create(AgentMessageKind.User, "item" + i));
            }

            string json = AgentTranscriptCodec.Serialize(source);
            Assert.True(session.ImportTranscript(json, out error), error);

            List<AgentChatMessage> messages = session.GetMessages();
            Assert.Equal(400, messages.Count);
            Assert.Equal("item5", messages[0].Content);
            Assert.Equal("item404", messages[^1].Content);
            Assert.Equal("Transcript loaded.", session.StatusMessage);
        }

        /// <summary>
        ///     Verifies loading a transcript is rejected while running, trims oversized files and
        ///     reports Ready for an empty transcript file.
        /// </summary>
        [Fact]
        public void Session_LoadTranscript_WithRunningStateOversizedAndEmptyFiles_BehavesAsExpected()
        {
            string path = Path.Combine(Path.GetTempPath(), "alis_agent_session_coverage_" + Environment.ProcessId + ".json");
            string emptyPath = Path.Combine(Path.GetTempPath(), "alis_agent_session_empty_" + Environment.ProcessId + ".json");
            try
            {
                List<AgentChatMessage> source = new List<AgentChatMessage>();
                for (int i = 0; i < 405; i++)
                {
                    source.Add(AgentChatMessage.Create(AgentMessageKind.User, "file" + i));
                }

                Assert.True(AgentTranscriptCodec.Save(path, source, out string error), error);
                Assert.True(AgentTranscriptCodec.Save(emptyPath, new List<AgentChatMessage>(), out error), error);

                AgentSession running = new AgentSession();
                Assert.True(running.BeginTask("Busy", null));
                Assert.False(running.LoadTranscript(path, out string runningError));
                Assert.Contains("running", runningError, StringComparison.OrdinalIgnoreCase);

                AgentSession loaded = new AgentSession();
                Assert.True(loaded.LoadTranscript(path, out error), error);
                List<AgentChatMessage> messages = loaded.GetMessages();
                Assert.Equal(400, messages.Count);
                Assert.Equal("file5", messages[0].Content);
                Assert.Equal("file404", messages[^1].Content);
                Assert.Equal("Transcript loaded.", loaded.StatusMessage);

                Assert.True(loaded.LoadTranscript(emptyPath, out error), error);
                Assert.Empty(loaded.GetMessages());
                Assert.Equal("Ready", loaded.StatusMessage);
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                if (File.Exists(emptyPath))
                {
                    File.Delete(emptyPath);
                }
            }
        }
    }
}
