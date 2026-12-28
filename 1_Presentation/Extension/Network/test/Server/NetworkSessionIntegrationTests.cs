// --------------------------------------------------------------------------
//  File:NetworkSessionIntegrationTests.cs
//  Alis Extension Network - real loopback tests for session routing
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Alis.Extension.Network.Client;
using Alis.Extension.Network.Core;
using Alis.Extension.Network.Server;
using Xunit;

namespace Alis.Extension.Network.Test.Server
{
    /// <summary>Exercises server/client managers over real loopback WebSockets for multi-client sessions.</summary>
    [Collection("NetworkSocketTests")]
    public class NetworkSessionIntegrationTests
    {
        /// <summary>
        /// Frees the port
        /// </summary>
        /// <returns>The port</returns>
        private static int FreePort()
        {
            using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint) listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        /// <summary>Two clients join a session, receive scoped/targeted messages and leave on disconnect.</summary>
        [Fact]
        public async Task ShouldRouteSessionBroadcastsAndDetectClientDisconnect()
        {
            int port = FreePort();
            using NetworkServerManager server = new NetworkServerManager();
            NetworkClientManager client1 = new NetworkClientManager();
            NetworkClientManager client2 = new NetworkClientManager();
            try
            {
                await server.InitializeAsync(new NetworkConfig { MaxPlayers = 4 });
                NetworkSession session = await server.CreateSessionAsync("Integration", 4);
                TaskCompletionSource<bool> joined1 = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                TaskCompletionSource<bool> joined2 = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                TaskCompletionSource<bool> left = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                server.PlayerJoined += (sender, args) =>
                {
                    NetworkPlayer player = args.Player;
                    if (!player.PlayerName.StartsWith("Client", StringComparison.Ordinal))
                    {
                        return;
                    }

                    if (player.PlayerName == "Client 1")
                    {
                        joined1.TrySetResult(true);
                    }
                    else if (player.PlayerName == "Client 2")
                    {
                        joined2.TrySetResult(true);
                    }
                };
                server.PlayerLeft += (sender, args) => left.TrySetResult(args.Player.PlayerName == "Client 2");
                server.RegisterMessageHandler("session.join", async (senderId, payload) =>
                {
                    try
                    {
                        bool first = session.PlayerCount == 1;
                        await server.JoinSessionAsync(session.SessionId, senderId, first ? "Client 1" : "Client 2");
                        await server.BroadcastToSessionAsync(session.SessionId, "welcome", new NetworkPayloadMessage("joined:" + senderId));
                    }
                    catch (Exception)
                    {
                    }
                });

                // "localhost" exercises DNS resolution for the listen socket.
                await server.ListenAsync(new Uri("ws://localhost:" + port + "/"));

                TaskCompletionSource<string> welcome1 = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                TaskCompletionSource<string> welcome2 = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                TaskCompletionSource<string> targeted1 = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                TaskCompletionSource<string> afterLeave = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
                client1.RegisterMessageHandler("welcome", (senderId, payload) =>
                {
                    if (payload.Contains("Client 1", StringComparison.Ordinal) || payload.Contains(client1.LocalPlayer.PlayerId, StringComparison.Ordinal))
                    {
                        welcome1.TrySetResult(payload);
                    }

                    return Task.CompletedTask;
                });
                client1.RegisterMessageHandler("targeted", (senderId, payload) =>
                {
                    targeted1.TrySetResult(payload);
                    return Task.CompletedTask;
                });
                client1.RegisterMessageHandler("after", (senderId, payload) =>
                {
                    afterLeave.TrySetResult(payload);
                    return Task.CompletedTask;
                });
                client2.RegisterMessageHandler("welcome", (senderId, payload) =>
                {
                    if (payload.Contains(client2.LocalPlayer.PlayerId, StringComparison.Ordinal))
                    {
                        welcome2.TrySetResult(payload);
                    }

                    return Task.CompletedTask;
                });

                await client1.InitializeAsync(new NetworkConfig());
                await client2.InitializeAsync(new NetworkConfig());
                Uri uri = new Uri("ws://127.0.0.1:" + port + "/");
                await client1.ConnectAsync(uri, "Client 1");
                await client1.BroadcastMessageAsync("session.join", new NetworkPayloadMessage("join"));
                Assert.True(await joined1.Task.WaitAsync(TimeSpan.FromSeconds(10)));
                Assert.False(string.IsNullOrEmpty(await welcome1.Task.WaitAsync(TimeSpan.FromSeconds(10))));

                await client2.ConnectAsync(uri, "Client 2");
                await client2.BroadcastMessageAsync("session.join", new NetworkPayloadMessage("join"));
                Assert.True(await joined2.Task.WaitAsync(TimeSpan.FromSeconds(10)));
                Assert.False(string.IsNullOrEmpty(await welcome2.Task.WaitAsync(TimeSpan.FromSeconds(10))));
                Assert.Equal(3, session.PlayerCount);

                await server.SendMessageAsync(client1.LocalPlayer.PlayerId, "targeted", new NetworkPayloadMessage("secret"));
                string targeted = await targeted1.Task.WaitAsync(TimeSpan.FromSeconds(10));
                Assert.Contains("secret", targeted, StringComparison.Ordinal);

                await client2.DisconnectAsync();
                Assert.True(await left.Task.WaitAsync(TimeSpan.FromSeconds(10)));
                Assert.Equal(2, session.PlayerCount);
                Assert.DoesNotContain(session.Players, player => player.PlayerName == "Client 2");

                await server.BroadcastToSessionAsync(session.SessionId, "after", new NetworkPayloadMessage("remaining"));
                string after = await afterLeave.Task.WaitAsync(TimeSpan.FromSeconds(10));
                Assert.Contains("remaining", after, StringComparison.Ordinal);
            }
            finally
            {
                client1.Dispose();
                client2.Dispose();
            }
        }
    }
}
