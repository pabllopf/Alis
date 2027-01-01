// --------------------------------------------------------------------------
//  File:NetworkServerManagerSessionTests.cs
//  Alis Extension Network - session membership, scoped broadcasts and disconnects
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Alis.Extension.Network.Core;
using Alis.Extension.Network.Server;
using Moq;
using Xunit;

namespace Alis.Extension.Network.Test.Server
{
    /// <summary>Tests the generic session routing and payload broadcast additions.</summary>
    public class NetworkServerManagerSessionTests
    {
        /// <summary>
        /// Sets the field using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.NotNull(field);
            field.SetValue(target, value);
        }

        /// <summary>
        /// News the session using the specified server
        /// </summary>
        /// <param name="server">The server</param>
        /// <param name="maxPlayers">The max players</param>
        /// <returns>A task containing the network session</returns>
        private static async Task<NetworkSession> NewSessionAsync(NetworkServerManager server, int maxPlayers = 4)
        {
            await server.InitializeAsync(new NetworkConfig { MaxPlayers = maxPlayers });
            return await server.CreateSessionAsync("Room", maxPlayers);
        }

        /// <summary>JoinSession validates sessions, handles duplicates/full/closed rooms and generates ids.</summary>
        [Fact]
        public async Task JoinSession_ShouldValidateAndFireEvents()
        {
            using NetworkServerManager server = new NetworkServerManager();
            await Assert.ThrowsAsync<KeyNotFoundException>(() => server.JoinSessionAsync("missing", "p1", "Player"));
            await Assert.ThrowsAsync<KeyNotFoundException>(() => server.JoinSessionAsync(null, "p1", "Player"));

            NetworkSession session = await NewSessionAsync(server);
            NetworkPlayer joined = null;
            server.PlayerJoined += (sender, args) => joined = args.Player;
            NetworkPlayer player = await server.JoinSessionAsync(session.SessionId, "p1", "Player 1");
            Assert.Equal("p1", player.PlayerId);
            Assert.Equal("Player 1", player.PlayerName);
            Assert.Equal(PlayerConnectionState.Connected, player.ConnectionState);
            Assert.Equal(2, session.PlayerCount);
            Assert.Same(player, joined);
            Assert.Equal(2, server.GetSessionPlayers(session.SessionId).Count);

            NetworkPlayer duplicate = await server.JoinSessionAsync(session.SessionId, "p1", "Ignored");
            Assert.Same(player, duplicate);
            Assert.Equal(2, session.PlayerCount);

            NetworkPlayer generated = await server.JoinSessionAsync(session.SessionId, "", null);
            Assert.False(string.IsNullOrEmpty(generated.PlayerId));
            Assert.Equal(string.Empty, generated.PlayerName);
            Assert.Equal(3, session.PlayerCount);

            session.State = SessionState.InProgress;
            await Assert.ThrowsAsync<InvalidOperationException>(() => server.JoinSessionAsync(session.SessionId, "late", "Late"));
            session.State = SessionState.Waiting;
            session.MaxPlayers = 3;
            InvalidOperationException full = await Assert.ThrowsAsync<InvalidOperationException>(() => server.JoinSessionAsync(session.SessionId, "full", "Full"));
            Assert.Contains("full", full.Message);
            session.MaxPlayers = 4;
            session.Players.Add(null);
            Assert.Equal(4, server.GetSessionPlayers(session.SessionId).Count);
        }

        /// <summary>LeaveSession removes players, updates counts and reports missing entries safely.</summary>
        [Fact]
        public async Task LeaveSession_ShouldRemoveAndFireEvents()
        {
            using NetworkServerManager server = new NetworkServerManager();
            NetworkSession session = await NewSessionAsync(server);
            await server.JoinSessionAsync(session.SessionId, "p1", "Player");
            NetworkPlayer left = null;
            int leftEvents = 0;
            server.PlayerLeft += (sender, args) =>
            {
                left = args.Player;
                leftEvents++;
            };

            Assert.False(await server.LeaveSessionAsync(null, "p1"));
            Assert.False(await server.LeaveSessionAsync(session.SessionId, null));
            Assert.False(await server.LeaveSessionAsync("missing", "p1"));
            Assert.False(await server.LeaveSessionAsync(session.SessionId, "missing"));
            Assert.True(await server.LeaveSessionAsync(session.SessionId, "p1"));
            Assert.Equal("p1", left.PlayerId);
            Assert.Equal(1, leftEvents);
            Assert.Equal(1, session.PlayerCount);
            Assert.False(await server.LeaveSessionAsync(session.SessionId, "p1"));
            Assert.Equal(1, leftEvents);
        }

        /// <summary>GetSessionPlayers returns an empty list for invalid ids and a copy for valid sessions.</summary>
        [Fact]
        public async Task GetSessionPlayers_ShouldHandleInvalidAndCopyList()
        {
            using NetworkServerManager server = new NetworkServerManager();
            Assert.Empty(server.GetSessionPlayers(null));
            Assert.Empty(server.GetSessionPlayers("missing"));
            NetworkSession session = await NewSessionAsync(server);
            IReadOnlyList<NetworkPlayer> players = server.GetSessionPlayers(session.SessionId);
            Assert.Single(players);
            Assert.NotSame(session.Players, players);
            await server.CloseSessionAsync(session.SessionId);
            Assert.Single(server.GetSessionPlayers(session.SessionId));
        }

        /// <summary>BroadcastToSession sends only to mapped, non-excluded session clients.</summary>
        [Fact]
        public async Task BroadcastToSession_ShouldFilterPlayersAndDeliverEnvelope()
        {
            using NetworkServerManager server = new NetworkServerManager();
            NetworkSession session = await NewSessionAsync(server);
            NetworkPlayer p1 = await server.JoinSessionAsync(session.SessionId, "p1", "P1");
            NetworkPlayer p2 = await server.JoinSessionAsync(session.SessionId, "p2", "P2");
            NetworkPlayer p3 = await server.JoinSessionAsync(session.SessionId, "p3", "P3");
            session.Players.Add(null);
            Mock<INetworkTransport> transport = new Mock<INetworkTransport>();
            List<(string ClientId, NetworkMessageEnvelope Envelope)> sent = new List<(string, NetworkMessageEnvelope)>();
            transport.Setup(t => t.SendAsync(It.IsAny<string>(), It.IsAny<NetworkMessageEnvelope>(), It.IsAny<CancellationToken>()))
                .Callback<string, NetworkMessageEnvelope, CancellationToken>((client, envelope, token) => sent.Add((client, envelope)))
                .Returns(Task.CompletedTask);
            SetField(server, "_transport", transport.Object);
            SetField(server, "_clientToSessionMap", new System.Collections.Concurrent.ConcurrentDictionary<string, string>
            {
                ["p1"] = "c1",
                ["p2"] = "c2"
            });

            await server.BroadcastToSessionAsync(null, "chat", new NetworkPayloadMessage("none"));
            await server.BroadcastToSessionAsync("missing", "chat", new NetworkPayloadMessage("none"));
            await server.BroadcastToSessionAsync(session.SessionId, "chat", new NetworkPayloadMessage("hello"), false, "p1");
            (string ClientId, NetworkMessageEnvelope Envelope) only = Assert.Single(sent);
            Assert.Equal("c2", only.ClientId);
            Assert.Equal("chat", only.Envelope.Channel);
            Assert.Equal("hello", new NetworkSerializer().Deserialize<NetworkPayloadMessage>(only.Envelope.Payload).Payload);
            Assert.False(only.Envelope.IsReliable);
            Assert.Equal(server.LocalPlayer.PlayerId, only.Envelope.SenderId);

            sent.Clear();
            await server.BroadcastToSessionAsync(session.SessionId, "all", new NetworkPayloadMessage("all"));
            Assert.Equal(2, sent.Count);
            Assert.Contains(sent, item => item.ClientId == "c1");
            Assert.Contains(sent, item => item.ClientId == "c2");

            sent.Clear();
            SetField(server, "_transport", null);
            await server.BroadcastToSessionAsync(session.SessionId, "none", new NetworkPayloadMessage("none"));
            Assert.Empty(sent);

            await server.CloseSessionAsync(session.SessionId);
            SetField(server, "_transport", transport.Object);
            await server.BroadcastToSessionAsync(session.SessionId, "closed", new NetworkPayloadMessage("closed"));
            Assert.Empty(sent);
            Assert.NotNull(p1);
            Assert.NotNull(p2);
            Assert.NotNull(p3);
        }

        /// <summary>Kick removes session members and updates the player count.</summary>
        [Fact]
        public async Task KickPlayer_ShouldUpdateCountAndMappings()
        {
            using NetworkServerManager server = new NetworkServerManager();
            NetworkSession session = await NewSessionAsync(server);
            await server.JoinSessionAsync(session.SessionId, "p1", "Player");
            NetworkPlayer left = null;
            server.PlayerLeft += (sender, args) => left = args.Player;
            await server.KickPlayerAsync("p1", session.SessionId, "reason");
            Assert.Equal("p1", left.PlayerId);
            Assert.Equal(1, session.PlayerCount);
            await server.KickPlayerAsync("missing", session.SessionId);
            await server.KickPlayerAsync("p1", "missing");
        }

        /// <summary>ProcessMessages maps sender ids to client connections and route auto-disconnects to Leave.</summary>
        [Fact]
        public async Task ProcessMessages_ShouldBindClientAndHandleDisconnectEnvelope()
        {
            using NetworkServerManager server = new NetworkServerManager();
            NetworkSession session = await NewSessionAsync(server);
            await server.JoinSessionAsync(session.SessionId, "p1", "Player");
            TaskCompletionSource<bool> handlerCalled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource<bool> leftCalled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            server.RegisterMessageHandler("chat", (sender, payload) =>
            {
                handlerCalled.TrySetResult(sender == "p1" && payload == "hello");
                return Task.CompletedTask;
            });
            server.PlayerLeft += (sender, args) => leftCalled.TrySetResult(args.Player.PlayerId == "p1");

            Mock<INetworkTransport> transport = new Mock<INetworkTransport>();
            int calls = 0;
            transport.Setup(t => t.ReceiveAsync(It.IsAny<CancellationToken>()))
                .Returns((CancellationToken token) =>
                {
                    calls++;
                    if (calls == 1)
                    {
                        return Task.FromResult(("c1", new NetworkMessageEnvelope { Channel = "chat", SenderId = "p1", Payload = "hello" }));
                    }

                    if (calls == 2)
                    {
                        return Task.FromResult(("c1", new NetworkMessageEnvelope { Channel = "system.disconnect", SenderId = "c1" }));
                    }

                    return DelayForever(token);
                });
            SetField(server, "_transport", transport.Object);
            using CancellationTokenSource cts = new CancellationTokenSource();
            MethodInfo method = typeof(NetworkServerManager).GetMethod("ProcessMessagesAsync", BindingFlags.Instance | BindingFlags.NonPublic);
            Task processTask = (Task) method.Invoke(server, new object[] { cts.Token });
            Assert.True(await handlerCalled.Task.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.True(await leftCalled.Task.WaitAsync(TimeSpan.FromSeconds(5)));
            cts.Cancel();
            await processTask.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(1, session.PlayerCount);
            Assert.DoesNotContain(session.Players, player => player.PlayerId == "p1");
            var clientToSession = (System.Collections.Concurrent.ConcurrentDictionary<string, string>) GetField(server, "_clientToSessionMap");
            Assert.False(clientToSession.ContainsKey("p1"));
        }

        /// <summary>Disconnect envelopes for unknown clients and fallback SenderId still clean up safely.</summary>
        [Fact]
        public async Task ProcessMessages_ShouldHandleDisconnectWithoutMapping()
        {
            using NetworkServerManager server = new NetworkServerManager();
            await NewSessionAsync(server);
            TaskCompletionSource<bool> disconnectHandler = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource<bool> emptySender = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            server.RegisterMessageHandler("system.disconnect", (sender, payload) =>
            {
                if (sender == "unknown-client")
                {
                    disconnectHandler.TrySetResult(true);
                }

                return Task.CompletedTask;
            });
            server.RegisterMessageHandler("ping", (sender, payload) =>
            {
                if (sender == null || sender.Length == 0)
                {
                    emptySender.TrySetResult(true);
                }

                return Task.CompletedTask;
            });
            Mock<INetworkTransport> transport = new Mock<INetworkTransport>();
            int calls = 0;
            transport.Setup(t => t.ReceiveAsync(It.IsAny<CancellationToken>()))
                .Returns((CancellationToken token) =>
                {
                    calls++;
                    if (calls == 1)
                    {
                        return Task.FromResult(("c1", new NetworkMessageEnvelope { Channel = "ping", SenderId = "", Payload = "" }));
                    }

                    if (calls == 2)
                    {
                        return Task.FromResult(("c2", new NetworkMessageEnvelope { Channel = "system.disconnect", SenderId = "unknown-client" }));
                    }

                    return DelayForever(token);
                });
            SetField(server, "_transport", transport.Object);
            using CancellationTokenSource cts = new CancellationTokenSource();
            MethodInfo method = typeof(NetworkServerManager).GetMethod("ProcessMessagesAsync", BindingFlags.Instance | BindingFlags.NonPublic);
            Task processTask = (Task) method.Invoke(server, new object[] { cts.Token });
            Assert.True(await emptySender.Task.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.True(await disconnectHandler.Task.WaitAsync(TimeSpan.FromSeconds(5)));
            cts.Cancel();
            await processTask.WaitAsync(TimeSpan.FromSeconds(5));
        }

        /// <summary>Disconnect envelopes with no client mapping and no sender id are ignored.</summary>
        [Fact]
        public async Task ProcessMessages_ShouldIgnoreDisconnectWithUnknownClientAndNullSender()
        {
            using NetworkServerManager server = new NetworkServerManager();
            TaskCompletionSource<bool> processed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource<bool> handlerCalled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            server.RegisterMessageHandler("system.disconnect", (sender, payload) =>
            {
                handlerCalled.TrySetResult(true);
                return Task.CompletedTask;
            });
            Mock<INetworkTransport> transport = new Mock<INetworkTransport>();
            int calls = 0;
            transport.Setup(t => t.ReceiveAsync(It.IsAny<CancellationToken>()))
                .Returns((CancellationToken token) =>
                {
                    calls++;
                    if (calls == 1)
                    {
                        return Task.FromResult(("c1", new NetworkMessageEnvelope { Channel = "system.disconnect", SenderId = null }));
                    }

                    processed.TrySetResult(true);
                    return DelayForever(token);
                });
            SetField(server, "_transport", transport.Object);
            using CancellationTokenSource cts = new CancellationTokenSource();
            MethodInfo method = typeof(NetworkServerManager).GetMethod("ProcessMessagesAsync", BindingFlags.Instance | BindingFlags.NonPublic);
            Task processTask = (Task) method.Invoke(server, new object[] { cts.Token });
            Assert.True(await processed.Task.WaitAsync(TimeSpan.FromSeconds(5)));
            cts.Cancel();
            await processTask.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.False(handlerCalled.Task.IsCompletedSuccessfully);
        }

        /// <summary>
        /// Delays the forever using the specified token
        /// </summary>
        /// <param name="token">The token</param>
        /// <returns>A task containing the string client id network message envelope message</returns>
        private static Task<(string ClientId, NetworkMessageEnvelope Message)> DelayForever(CancellationToken token)
        {
            return WaitAsync(token);
        }

        /// <summary>
        /// Waits the token
        /// </summary>
        /// <param name="token">The token</param>
        /// <returns>A task containing the string client id network message envelope message</returns>
        private static async Task<(string ClientId, NetworkMessageEnvelope Message)> WaitAsync(CancellationToken token)
        {
            await Task.Delay(Timeout.Infinite, token);
            return (null, null);
        }

        /// <summary>
        /// Gets the field using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        /// <param name="name">The name</param>
        /// <returns>The object</returns>
        private static object GetField(object target, string name)
        {
            return target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(target);
        }
    }
}
