//  --------------------------------------------------------------------------
//  File:NetworkAddressTests.cs
//  Alis Sample RTS - tests for host/join WebSocket address parsing
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Multiplayer
{
    /// <summary>Covers valid and malformed multiplayer addresses.</summary>
    public class NetworkAddressTests
    {
        /// <summary>Host, ws, wss and http-style inputs normalize to WebSocket URIs.</summary>
        [Fact]
        public void ShouldParseSupportedAddressForms()
        {
            Assert.True(NetworkAddress.TryParse("127.0.0.1:47624", 8888, out System.Uri bare));
            Assert.Equal("ws", bare.Scheme);
            Assert.Equal(47624, bare.Port);
            Assert.Equal("127.0.0.1", bare.Host);

            Assert.True(NetworkAddress.TryParse("ws://127.0.0.1", 47624, out System.Uri defaultPort));
            Assert.Equal(47624, defaultPort.Port);

            Assert.True(NetworkAddress.TryParse("  http://localhost:8080/room  ", 47624, out System.Uri http));
            Assert.Equal("ws", http.Scheme);
            Assert.Equal(8080, http.Port);
            Assert.Equal("/room", http.AbsolutePath);

            Assert.True(NetworkAddress.TryParse("https://example.com", 47624, out System.Uri https));
            Assert.Equal("wss", https.Scheme);
            Assert.Equal(47624, https.Port);
            Assert.Equal("/", https.AbsolutePath);

            Assert.True(NetworkAddress.TryParse("wss://example.com:9443", 47624, out System.Uri wss));
            Assert.Equal("wss", wss.Scheme);
            Assert.Equal(9443, wss.Port);
        }

        /// <summary>Blank, unsupported, malformed and out-of-range inputs fail cleanly.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("ftp://127.0.0.1:47624")]
        [InlineData("ws://:47624")]
        [InlineData("ws://")]
        [InlineData("ws://127.0.0.1:0")]
        [InlineData("ws://127.0.0.1:99999")]
        [InlineData("://bad")]
        public void ShouldRejectInvalidAddresses(string input)
        {
            Assert.False(NetworkAddress.TryParse(input, 47624, out _));
        }
    }
}
