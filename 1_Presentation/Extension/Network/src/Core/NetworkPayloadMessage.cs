// --------------------------------------------------------------------------
//  File:NetworkPayloadMessage.cs
//  Alis Extension Network - generic text/JSON payload message for game protocols
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Core.Aspect.Data.Json;

namespace Alis.Extension.Network.Core
{
    /// <summary>
    ///     Generic single-field message carrying an already encoded text or JSON payload.
    ///     Games can use it as a transport envelope for their own AOT-safe protocol codecs
    ///     without adding game-specific message types to the reusable network extension.
    /// </summary>
    public sealed class NetworkPayloadMessage : IJsonSerializable, IJsonDesSerializable<NetworkPayloadMessage>
    {
        /// <summary>Gets or sets the encoded text or JSON payload.</summary>
        public string Payload { get; set; } = string.Empty;

        /// <summary>Creates an empty payload message.</summary>
        public NetworkPayloadMessage()
        {
        }

        /// <summary>Creates a payload message with the given text.</summary>
        /// <param name="payload">Encoded text or JSON payload.</param>
        public NetworkPayloadMessage(string payload)
        {
            Payload = payload ?? string.Empty;
        }

        /// <inheritdoc />
        public NetworkPayloadMessage CreateFromProperties(Dictionary<string, string> properties)
        {
            string payload = string.Empty;
            if (properties != null && properties.TryGetValue(nameof(Payload), out string value))
            {
                payload = value ?? string.Empty;
            }

            return new NetworkPayloadMessage(payload);
        }

        /// <inheritdoc />
        public IEnumerable<(string, string)> GetSerializableProperties()
        {
            yield return (nameof(Payload), Payload ?? string.Empty);
        }
    }
}
