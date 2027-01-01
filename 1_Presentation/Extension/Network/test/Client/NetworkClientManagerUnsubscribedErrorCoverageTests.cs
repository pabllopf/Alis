using System;
using System.Threading.Tasks;
using Alis.Extension.Network.Client;
using Alis.Extension.Network.Core;
using Xunit;

namespace Alis.Extension.Network.Test.Client
{
    /// <summary>
    ///     Covers disconnect error handling when no error subscriber is registered.
    /// </summary>
    public class NetworkClientManagerUnsubscribedErrorCoverageTests
    {
        /// <summary>
        ///     Verifies a failing disconnected subscriber is contained when the Error event is null.
        /// </summary>
        [Fact]
        public async Task DisconnectAsync_WhenSubscriberThrowsAndErrorHasNoSubscribers_CompletesWithoutThrowing()
        {
            using NetworkClientManager manager = new NetworkClientManager();
            await manager.InitializeAsync(new NetworkConfig());
            manager.Disconnected += (sender, args) => throw new InvalidOperationException("subscriber failure");

            Exception exception = await Record.ExceptionAsync(() => manager.DisconnectAsync());

            Assert.Null(exception);
        }
    }
}
