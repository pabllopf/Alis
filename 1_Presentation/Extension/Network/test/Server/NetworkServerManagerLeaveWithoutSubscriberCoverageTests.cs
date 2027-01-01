using System.Threading.Tasks;
using Alis.Extension.Network.Core;
using Alis.Extension.Network.Server;
using Xunit;

namespace Alis.Extension.Network.Test.Server
{
    /// <summary>
    ///     Covers leave-session event dispatch when no player-left subscribers are attached.
    /// </summary>
    public class NetworkServerManagerLeaveWithoutSubscriberCoverageTests
    {
        /// <summary>
        ///     Verifies removing a joined player completes when the PlayerLeft event is null.
        /// </summary>
        [Fact]
        public async Task LeaveSessionAsync_WithoutPlayerLeftSubscriber_RemovesPlayer()
        {
            using NetworkServerManager server = new NetworkServerManager();
            await server.InitializeAsync(new NetworkConfig { MaxPlayers = 4 });
            NetworkSession session = await server.CreateSessionAsync("Room", 4);
            await server.JoinSessionAsync(session.SessionId, "p1", "Player");

            bool removed = await server.LeaveSessionAsync(session.SessionId, "p1");

            Assert.True(removed);
            Assert.Equal(1, session.PlayerCount);
            Assert.DoesNotContain(session.Players, player => player.PlayerId == "p1");
        }
    }
}
