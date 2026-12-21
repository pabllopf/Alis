//  --------------------------------------------------------------------------
//  File:NetworkSessionRobustnessTests.cs
//  Alis Sample RTS - malformed and unauthorized room protocol handling
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using Alis.Extension.Network.Client;
using Alis.Extension.Network.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Multiplayer
{
    /// <summary>Feeds malformed and unauthorized frames to a real host session.</summary>
    [Collection("NetworkTests")]
    public class NetworkSessionRobustnessTests
    {
        /// <summary>Host rejects invalid requests, ignores spoofed actions and accepts valid guest updates.</summary>
        [Fact]
        public async Task HostShouldValidateRequestsAndIgnoreMalformedMessages()
        {
            int port = MultiplayerTestSupport.FreePort();
            Uri uri = MultiplayerTestSupport.LoopbackUri(port);
            NetworkMultiplayerSession host = null;
            NetworkClientManager raw = new NetworkClientManager();
            NetworkClientManager rawUnjoined = new NetworkClientManager();
            try
            {
                host = MultiplayerTestSupport.HostRoom("Host", port, "Robust", 0, 8, out uri);
                ConcurrentQueue<string> errors = new ConcurrentQueue<string>();
                ConcurrentQueue<string> summaries = new ConcurrentQueue<string>();
                ConcurrentQueue<string> states = new ConcurrentQueue<string>();
                ConcurrentQueue<string> lobbies = new ConcurrentQueue<string>();
                raw.RegisterMessageHandler("lobby.error", (sender, payload) => { errors.Enqueue(payload); return Task.CompletedTask; });
                raw.RegisterMessageHandler("lobby.summary", (sender, payload) => { summaries.Enqueue(payload); return Task.CompletedTask; });
                raw.RegisterMessageHandler("lobby.state", (sender, payload) => { states.Enqueue(payload); return Task.CompletedTask; });
                raw.RegisterMessageHandler("lobby.chat", (sender, payload) => { lobbies.Enqueue(payload); return Task.CompletedTask; });
                await raw.InitializeAsync(new NetworkConfig());
                await raw.ConnectAsync(uri, "Raw");
                await raw.BroadcastMessageAsync("lobby.query", new NetworkPayloadMessage());
                MultiplayerTestSupport.AssertPumpUntil(() => summaries.Count == 1, 5000, host);
                Assert.Contains("Robust", summaries.First());
                Assert.Contains(host.SessionId, summaries.First());

                await raw.BroadcastMessageAsync("lobby.join", new NetworkPayloadMessage("not-json"));
                MultiplayerTestSupport.AssertPumpUntil(() => errors.Count == 1, 5000, host);
                Assert.Contains("mp.invalid_request", errors.Last());

                await raw.BroadcastMessageAsync("lobby.join", new NetworkPayloadMessage(NetworkProtocol.EncodeJoinRequest(new LobbyJoinRequest
                {
                    SessionId = "wrong-session", PlayerName = "Raw"
                })));
                MultiplayerTestSupport.AssertPumpUntil(() => errors.Count == 2, 5000, host);
                Assert.Contains("mp.room_closed", errors.Last());

                await raw.BroadcastMessageAsync("lobby.join", new NetworkPayloadMessage(NetworkProtocol.EncodeJoinRequest(new LobbyJoinRequest
                {
                    SessionId = host.SessionId, PlayerName = "Raw Guest", FactionIndex = 1
                })));
                MultiplayerTestSupport.AssertPumpUntil(() => host.Lobby.Players.Count == 2 && states.Count >= 1, 5000, host);
                Assert.Equal("Raw Guest", host.Lobby.Players[1].Name);
                Assert.Equal(raw.LocalPlayer.PlayerId, host.Lobby.Players[1].Id);

                // Duplicate join is idempotent and sends a fresh snapshot.
                int previousStates = states.Count;
                await raw.BroadcastMessageAsync("lobby.join", new NetworkPayloadMessage(NetworkProtocol.EncodeJoinRequest(new LobbyJoinRequest
                {
                    SessionId = host.SessionId, PlayerName = "Raw Guest"
                })));
                MultiplayerTestSupport.AssertPumpUntil(() => states.Count > previousStates, 5000, host);
                Assert.Equal(2, host.Lobby.Players.Count);

                await raw.BroadcastMessageAsync("lobby.action", new NetworkPayloadMessage("bad-action"));
                await raw.BroadcastMessageAsync("lobby.action", new NetworkPayloadMessage(NetworkProtocol.EncodePlayerAction(new LobbyPlayerAction
                {
                    PlayerId = host.LocalPlayerId, Kind = "faction", Delta = 1
                })));
                await raw.BroadcastMessageAsync("lobby.action", new NetworkPayloadMessage(NetworkProtocol.EncodePlayerAction(new LobbyPlayerAction
                {
                    PlayerId = raw.LocalPlayer.PlayerId, Kind = "unknown", Delta = 1
                })));
                await raw.BroadcastMessageAsync("lobby.action", new NetworkPayloadMessage(NetworkProtocol.EncodePlayerAction(new LobbyPlayerAction
                {
                    PlayerId = raw.LocalPlayer.PlayerId, Kind = "faction", Delta = 1
                })));
                MultiplayerTestSupport.AssertPumpUntil(() => host.Lobby.Players[1].FactionIndex == 2, 5000, host);
                Assert.Equal(0, host.Lobby.Players[0].FactionIndex);

                await raw.BroadcastMessageAsync("lobby.chat", new NetworkPayloadMessage("bad-chat"));
                await raw.BroadcastMessageAsync("lobby.chat", new NetworkPayloadMessage(NetworkProtocol.EncodeLobbyChat(new LobbyChatMessage { Text = "  " })));
                await raw.BroadcastMessageAsync("lobby.chat", new NetworkPayloadMessage(NetworkProtocol.EncodeLobbyChat(new LobbyChatMessage { Text = "Hello" })));
                MultiplayerTestSupport.AssertPumpUntil(() => host.Lobby.Chat.Any(line => line.Contains("Raw Guest: Hello")) &&
                                                                 lobbies.Any(line => line.Contains("Hello")), 5000, host);
                Assert.Contains("Hello", string.Join("|", lobbies));

                // A second connected client that never joined cannot mutate, chat or send turns.
                await rawUnjoined.InitializeAsync(new NetworkConfig());
                rawUnjoined.RegisterMessageHandler("lobby.error", (sender, payload) => { errors.Enqueue(payload); return Task.CompletedTask; });
                await rawUnjoined.ConnectAsync(uri, "Unjoined");
                await rawUnjoined.BroadcastMessageAsync("lobby.action", new NetworkPayloadMessage(NetworkProtocol.EncodePlayerAction(new LobbyPlayerAction
                {
                    PlayerId = rawUnjoined.LocalPlayer.PlayerId, Kind = "faction", Delta = 1
                })));
                await rawUnjoined.BroadcastMessageAsync("lobby.chat", new NetworkPayloadMessage(NetworkProtocol.EncodeLobbyChat(new LobbyChatMessage { Text = "intrude" })));
                await rawUnjoined.BroadcastMessageAsync("game.turn", new NetworkPayloadMessage(NetworkProtocol.EncodeTurn(0, null)));
                await rawUnjoined.BroadcastMessageAsync("game.chat", new NetworkPayloadMessage(NetworkProtocol.EncodeChat(new NetworkChatMessage
                {
                    SenderId = rawUnjoined.LocalPlayer.PlayerId, SenderName = "Unjoined", Text = "intrude"
                })));
                Assert.False(await MultiplayerTestSupport.PumpUntilAsync(() => host.Lobby.Players.Count != 2, 100, host));
                Assert.DoesNotContain(host.Lobby.Chat, line => line.Contains("intrude"));
                Assert.Equal(2, host.Lobby.Players.Count);
                Assert.True(host.SendLobbyChat("Host reply"));
                Assert.Contains(host.Lobby.Chat, line => line.Contains("Host: Host reply"));
                MultiplayerTestSupport.AssertPumpUntil(() => lobbies.Any(line => line.Contains("Host reply")), 5000, host);
                Assert.Contains("Host reply", string.Join("|", lobbies));

                // Invalid session identifiers do not join either.
                await rawUnjoined.BroadcastMessageAsync("lobby.join", new NetworkPayloadMessage(NetworkProtocol.EncodeJoinRequest(new LobbyJoinRequest
                {
                    SessionId = "",
                    PlayerName = "Nobody"
                })));
                Assert.True(await MultiplayerTestSupport.PumpUntilAsync(() => errors.Count >= 3, 5000, host));
                Assert.Contains("mp.room_closed", errors.Last());
            }
            finally
            {
                host?.Dispose();
                raw.Dispose();
                rawUnjoined.Dispose();
            }
        }
    }
}
