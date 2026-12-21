//  --------------------------------------------------------------------------
//  File:NetworkAddress.cs
//  Alis Sample RTS - WebSocket room address parser for host and join forms
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer
{
    /// <summary>Parses user-entered host/port values into valid ALIS Network WebSocket URIs.</summary>
    public static class NetworkAddress
    {
        /// <summary>
        ///     Parses <paramref name="input" /> as a ws/wss address, applying <paramref name="defaultPort" />
        ///     when no explicit port is supplied. Bare host names default to the ws scheme.
        /// </summary>
        public static bool TryParse(string input, int defaultPort, out Uri uri)
        {
            uri = null;
            if (string.IsNullOrWhiteSpace(input))
            {
                return false;
            }

            string text = input.Trim();
            bool hasScheme = text.Contains("://", StringComparison.Ordinal);
            if (!hasScheme)
            {
                text = "ws://" + text;
            }

            if (!Uri.TryCreate(text, UriKind.Absolute, out Uri parsed))
            {
                return false;
            }

            string scheme = parsed.Scheme.ToLowerInvariant();
            if (scheme == "http")
            {
                scheme = "ws";
            }
            else if (scheme == "https")
            {
                scheme = "wss";
            }
            else if (scheme != "ws" && scheme != "wss")
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(parsed.Host))
            {
                return false;
            }

            int port = parsed.IsDefaultPort ? defaultPort : parsed.Port;
            if (port <= 0 || port > 65535)
            {
                return false;
            }

            UriBuilder builder = new UriBuilder(parsed)
            {
                Scheme = scheme,
                Port = port,
                Path = string.IsNullOrEmpty(parsed.AbsolutePath) || parsed.AbsolutePath == "/" ? "/" : parsed.AbsolutePath
            };
            uri = builder.Uri;
            return true;
        }
    }
}
