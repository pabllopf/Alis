using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Alis.Extension.Ai.Agent
{
    /// <summary>JSON codec and file helpers for persisting assistant conversation transcripts.</summary>
    public static class AgentTranscriptCodec
    {
        /// <summary>Serializes transcript messages as a readable JSON array.</summary>
        public static string Serialize(IEnumerable<AgentChatMessage> messages)
        {
            List<object> items = new List<object>();
            if (messages != null)
            {
                foreach (AgentChatMessage message in messages)
                {
                    if (message == null)
                    {
                        continue;
                    }

                    items.Add(new Dictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["id"] = message.Id,
                        ["kind"] = KindToText(message.Kind),
                        ["content"] = message.Content,
                        ["agentId"] = message.AgentId,
                        ["toolName"] = message.ToolName,
                        ["timestampUtc"] = message.TimestampUtc,
                        ["isError"] = message.IsError
                    });
                }
            }

            return AgentJson.Serialize(items, true) + "\n";
        }

        /// <summary>Parses transcript messages from a JSON array.</summary>
        public static bool TryDeserialize(string json, out List<AgentChatMessage> messages, out string error)
        {
            messages = new List<AgentChatMessage>();
            error = string.Empty;
            if (!AgentJson.TryParse(json, out object parsed, out error))
            {
                return false;
            }

            List<object> items = AgentJson.AsArray(parsed);
            if (items == null)
            {
                error = "Transcript JSON must be an array.";
                return false;
            }

            for (int i = 0; i < items.Count; i++)
            {
                Dictionary<string, object> item = AgentJson.AsObject(items[i]);
                if (item == null)
                {
                    error = "Transcript entry " + i.ToString() + " must be a JSON object.";
                    return false;
                }

                if (!TryParseKind(AgentJson.GetString(item, "kind", string.Empty), out AgentMessageKind kind))
                {
                    error = "Transcript entry " + i.ToString() + " has an unknown kind.";
                    return false;
                }

                messages.Add(AgentChatMessage.Restore(
                    AgentJson.GetString(item, "id", string.Empty),
                    kind,
                    AgentJson.GetString(item, "content", string.Empty),
                    AgentJson.GetString(item, "agentId", string.Empty),
                    AgentJson.GetString(item, "toolName", string.Empty),
                    AgentJson.GetString(item, "timestampUtc", string.Empty),
                    AgentJson.GetBool(item, "isError", false)));
            }

            return true;
        }

        /// <summary>Writes transcript messages to a JSON file.</summary>
        public static bool Save(string path, IEnumerable<AgentChatMessage> messages, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                error = "Transcript path is required.";
                return false;
            }

            try
            {
                string fullPath = Path.GetFullPath(path);
                string directory = Path.GetDirectoryName(fullPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(fullPath, Serialize(messages), new UTF8Encoding(false));
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not save transcript: " + exception.Message;
                return false;
            }
        }

        /// <summary>Reads and parses transcript messages from a JSON file.</summary>
        public static bool TryLoad(string path, out List<AgentChatMessage> messages, out string error)
        {
            messages = new List<AgentChatMessage>();
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                error = "Transcript path is required.";
                return false;
            }

            try
            {
                string fullPath = Path.GetFullPath(path);
                if (!File.Exists(fullPath))
                {
                    error = "Transcript file not found: " + fullPath;
                    return false;
                }

                string json = File.ReadAllText(fullPath, Encoding.UTF8);
                return TryDeserialize(json, out messages, out error);
            }
            catch (Exception exception)
            {
                error = "Could not load transcript: " + exception.Message;
                return false;
            }
        }

        /// <summary>Converts a message kind to its stable JSON identifier.</summary>
        public static string KindToText(AgentMessageKind kind)
        {
            switch (kind)
            {
                case AgentMessageKind.User:
                    return "user";
                case AgentMessageKind.Assistant:
                    return "assistant";
                case AgentMessageKind.System:
                    return "system";
                case AgentMessageKind.Tool:
                    return "tool";
                case AgentMessageKind.Error:
                    return "error";
                default:
                    return "system";
            }
        }

        /// <summary>Parses a stable JSON kind identifier.</summary>
        public static bool TryParseKind(string text, out AgentMessageKind kind)
        {
            switch ((text ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "user":
                    kind = AgentMessageKind.User;
                    return true;
                case "assistant":
                    kind = AgentMessageKind.Assistant;
                    return true;
                case "system":
                    kind = AgentMessageKind.System;
                    return true;
                case "tool":
                    kind = AgentMessageKind.Tool;
                    return true;
                case "error":
                    kind = AgentMessageKind.Error;
                    return true;
                default:
                    kind = AgentMessageKind.System;
                    return false;
            }
        }
    }
}
