using System.Net;
using Alis.Extension.Network.Core;
using Xunit;

namespace Alis.Extension.Network.Test.Core
{
    /// <summary>
    ///     Covers non-digit host character validation in <see cref="WebSocketNetworkTransport" />.
    /// </summary>
    public class WebSocketNetworkTransportHostValidationCoverageTests
    {
        /// <summary>
        ///     Verifies a host containing punctuation above the digit range is passed to the resolver.
        /// </summary>
        [Fact]
        public void ResolveListenAddress_HostWithCharacterAboveDigitRange_UsesResolver()
        {
            string resolvedHost = null;

            IPAddress address = WebSocketNetworkTransport.ResolveListenAddress(":8080", host =>
            {
                resolvedHost = host;
                return new[] { IPAddress.Loopback };
            });

            Assert.Equal(":8080", resolvedHost);
            Assert.Equal(IPAddress.Loopback, address);
        }
    }
}
