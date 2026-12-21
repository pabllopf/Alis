// --------------------------------------------------------------------------
//  File:NetworkPayloadMessageTest.cs
//  Alis Extension Network - tests for generic payload message serialization
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using Alis.Extension.Network.Core;
using Xunit;

namespace Alis.Extension.Network.Test.Core
{
    /// <summary>Tests <see cref="NetworkPayloadMessage" /> constructors, properties and JSON roundtrip.</summary>
    public class NetworkPayloadMessageTest
    {
        /// <summary>Constructors and null inputs normalize the payload to an empty string.</summary>
        [Fact]
        public void Constructor_ShouldNormalizeNullPayload()
        {
            Assert.Equal(string.Empty, new NetworkPayloadMessage().Payload);
            Assert.Equal(string.Empty, new NetworkPayloadMessage(null).Payload);
            Assert.Equal("value", new NetworkPayloadMessage("value").Payload);
        }

        /// <summary>Property extraction handles null dictionaries, missing keys and null values.</summary>
        [Fact]
        public void CreateFromProperties_ShouldHandleMissingAndNullValues()
        {
            Assert.Equal(string.Empty, new NetworkPayloadMessage("x").CreateFromProperties(null).Payload);
            Assert.Equal(string.Empty, new NetworkPayloadMessage("x").CreateFromProperties(new System.Collections.Generic.Dictionary<string, string>()).Payload);
            var properties = new System.Collections.Generic.Dictionary<string, string> { ["Payload"] = null };
            Assert.Equal(string.Empty, new NetworkPayloadMessage("x").CreateFromProperties(properties).Payload);
            properties["Payload"] = "payload";
            Assert.Equal("payload", new NetworkPayloadMessage().CreateFromProperties(properties).Payload);
        }

        /// <summary>Serializable properties and ALIS serializer roundtrip preserve the payload.</summary>
        [Fact]
        public void Serializer_ShouldRoundtripPayload()
        {
            NetworkPayloadMessage message = new NetworkPayloadMessage("{\"key\":\"value with \\\"quotes\\\"\"}");
            var property = Assert.Single(message.GetSerializableProperties());
            Assert.Equal("Payload", property.Item1);
            Assert.Equal(message.Payload, property.Item2);
            NetworkPayloadMessage withNull = new NetworkPayloadMessage { Payload = null };
            Assert.Equal(string.Empty, withNull.GetSerializableProperties().Single().Item2);

            NetworkSerializer serializer = new NetworkSerializer();
            string json = serializer.Serialize(message);
            NetworkPayloadMessage decoded = serializer.Deserialize<NetworkPayloadMessage>(json);
            Assert.Equal(message.Payload, decoded.Payload);
        }
    }
}
