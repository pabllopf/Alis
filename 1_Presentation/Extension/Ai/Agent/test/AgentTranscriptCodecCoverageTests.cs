using System.Collections.Generic;
using System.IO;
using Alis.Extension.Ai.Agent;
using Xunit;

namespace Alis.Extension.Ai.Agent.Test
{
    /// <summary>
    ///     Covers null/empty serialization inputs, unknown kind fallbacks and transcript save/load
    ///     failure paths of <see cref="AgentTranscriptCodec" />.
    /// </summary>
    public class AgentTranscriptCodecCoverageTests
    {
        /// <summary>
        ///     Verifies null sequences and null entries are skipped while unknown kinds map to system.
        /// </summary>
        [Fact]
        public void Serialize_WithNullSequenceAndEntries_SkipsNullsAndDefaultsUnknownKind()
        {
            Assert.Equal("[]\n", AgentTranscriptCodec.Serialize(null));

            string json = AgentTranscriptCodec.Serialize(new AgentChatMessage[]
            {
                null,
                AgentChatMessage.Create(AgentMessageKind.User, "hello")
            });

            Assert.True(AgentTranscriptCodec.TryDeserialize(json, out List<AgentChatMessage> messages,
                out string error), error);
            AgentChatMessage message = Assert.Single(messages);
            Assert.Equal("hello", message.Content);
            Assert.Equal("system", AgentTranscriptCodec.KindToText((AgentMessageKind) 999));
        }

        /// <summary>
        ///     Verifies kind parsing handles null and whitespace/casing normalization.
        /// </summary>
        [Fact]
        public void TryParseKind_WithNullAndMixedCase_DefaultsAndNormalizes()
        {
            Assert.False(AgentTranscriptCodec.TryParseKind(null, out AgentMessageKind fallback));
            Assert.Equal(AgentMessageKind.System, fallback);

            Assert.True(AgentTranscriptCodec.TryParseKind("  AsSiStAnT  ", out AgentMessageKind parsed));
            Assert.Equal(AgentMessageKind.Assistant, parsed);
        }

        /// <summary>
        ///     Verifies unsafe paths return errors without creating transcript files.
        /// </summary>
        [Fact]
        public void SaveAndTryLoad_WithInvalidOrMissingPaths_ReturnErrors()
        {
            AgentChatMessage[] messages = { AgentChatMessage.Create(AgentMessageKind.User, "hello") };

            Assert.False(AgentTranscriptCodec.Save("/", messages, out string saveError));
            Assert.Contains("Could not save", saveError);
            Assert.False(AgentTranscriptCodec.Save("\0", messages, out string invalidSaveError));
            Assert.Contains("Could not save", invalidSaveError);

            string missing = Path.Combine(Path.GetTempPath(), "alis_missing_agent_transcript.json");
            Assert.False(AgentTranscriptCodec.TryLoad(missing, out _, out string missingError));
            Assert.Contains("not found", missingError);
            Assert.False(AgentTranscriptCodec.TryLoad("\0", out _, out string invalidLoadError));
            Assert.Contains("Could not load", invalidLoadError);
        }
    }
}
