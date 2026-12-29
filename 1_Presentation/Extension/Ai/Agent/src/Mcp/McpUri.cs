using System;

namespace Alis.Extension.Ai.Agent
{
    /// <summary>
    ///     Helpers for MCP resource identifiers that use custom URI schemes. The original text is
    ///     preserved because <see cref="Uri" /> normalizes empty paths with a trailing slash.
    /// </summary>
    internal static class McpUri
    {
        /// <summary>Parses an MCP resource URI, returning null for empty or malformed text.</summary>
        internal static Uri TryParse(string value)
        {
            string text = (value ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return null;
            }

            return Uri.TryCreate(text, UriKind.RelativeOrAbsolute, out Uri parsed) ? parsed : null;
        }

        /// <summary>Returns the URI text exactly as supplied when the resource was registered.</summary>
        internal static string ToText(Uri uri)
        {
            return uri == null ? string.Empty : uri.OriginalString;
        }
    }
}
