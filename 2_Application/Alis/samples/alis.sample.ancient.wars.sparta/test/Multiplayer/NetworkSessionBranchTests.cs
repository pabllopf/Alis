//  --------------------------------------------------------------------------
//  File:NetworkSessionBranchTests.cs
//  Alis Sample RTS - match API guards and guest protocol edge cases
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Multiplayer
{
    /// <summary>Covers defensive match guards and direct guest message branches.</summary>
    [Collection("NetworkTests")]
    public class NetworkSessionBranchTests
    {
        /// <summary>Invalid owners, missing turns, malformed guest messages and stale ticks are handled safely.</summary>
        [Fact]
        public async Task ShouldGuardMatchApiAndIgnoreMalformedGuestMessages()
        {
            int port = MultiplayerTestSupport.FreePort();
            Uri uri = MultiplayerTestSupport.LoopbackUri(port);
            NetworkMultiplayerSession host = null;
            NetworkMultiplayerSession guest = null;
            try
            {
                host = MultiplayerTestSupport.HostRoom("Host", port, "Branches", 0, 8, out uri);
                guest = MultiplayerTestSupport.ProbeAndJoin(host, "Guest", uri, out _, out _);
                host.Pump();
                host.Pump();
                guest.Pump();
                Assert.False(host.IsMatchActive);
                Assert.Null(guest.BeginHostMatch("normal"));
                guest.SendLobbyAction("ready", 0, true);
                host.SendLobbyAction("ready", 0, true);
                host.SendMatchChat("ignored before match", false);
                guest.SendMatchChat("ignored before match", false);

                NetworkMatchConfig config = host.BeginHostMatch("easy");
                Assert.NotNull(config);
                await MultiplayerTestSupport.AssertPumpUntilAsync(() => guest.MatchConfig != null, 5000, host, guest);
                Assert.True(guest.TryTakePendingMatch(out NetworkMatchConfig guestConfig));
                Assert.Equal("easy", guestConfig.Difficulty);
                GameDatabase db = TestWorld.Database();
                NetworkMatchPlayer hostLocal = config.FindByPlayerId(host.LocalPlayerId);
                NetworkMatchPlayer guestLocal = config.FindByPlayerId(guest.LocalPlayerId);
                SimWorld hostWorld = MultiplayerTestSupport.CreateMatchWorld(db, config, hostLocal, out _);
                SimWorld guestWorld = MultiplayerTestSupport.CreateMatchWorld(db, guestConfig, guestLocal, out _);
                host.QueueMatchCommand(null);

                host.AttachMatchWorld(hostWorld, 99);
                Assert.False(host.TryAdvanceHost(hostWorld));
                host.AttachMatchWorld(hostWorld, hostLocal.OwnerId);
                Assert.False(host.TryAdvanceHost(hostWorld));

                guest.AttachMatchWorld(guestWorld, hostLocal.OwnerId);
                Assert.False(guest.TryAdvanceClient(guestWorld));
                guest.AttachMatchWorld(guestWorld, guestLocal.OwnerId);
                MultiplayerTestSupport.AssertPumpUntil(() => host.TryAdvanceHost(hostWorld), 5000, host, guest);
                Assert.Equal(1, hostWorld.Tick);
                MultiplayerTestSupport.AssertPumpUntil(() => guest.TryAdvanceClient(guestWorld), 5000, host, guest);
                Assert.Equal(1, guestWorld.Tick);
                MultiplayerTestSupport.AssertPumpUntil(() => host.TryAdvanceHost(hostWorld), 5000, host, guest);
                Assert.Equal(2, hostWorld.Tick);
                MultiplayerTestSupport.AssertPumpUntil(() => guest.TryAdvanceClient(guestWorld), 5000, host, guest);
                Assert.Equal(2, guestWorld.Tick);

                // Guest-only handlers tolerate malformed JSON and ignore irrelevant channels.
                MethodInfo handleClient = typeof(NetworkMultiplayerSession).GetMethod("HandleClientMessage", BindingFlags.Instance | BindingFlags.NonPublic);
                string status = string.Empty;
                List<NetworkChatMessage> chats = new List<NetworkChatMessage>();
                guest.StatusChanged += (key, arg) => status = key;
                guest.MatchChatReceived += message => chats.Add(message);
                Invoke(handleClient, guest, "lobby.state", "", "bad");
                Invoke(handleClient, guest, "lobby.chat", "", "not-json");
                Invoke(handleClient, guest, "lobby.chat", "", NetworkProtocol.EncodeLobbyChat(new LobbyChatMessage { IsSystem = true, Text = "system line" }));
                Invoke(handleClient, guest, "lobby.chat", "", NetworkProtocol.EncodeLobbyChat(new LobbyChatMessage { SenderName = "Host", Text = "hello" }));
                Assert.Contains(guest.Lobby.Chat, line => line.Contains("system line"));
                Assert.Contains(guest.Lobby.Chat, line => line.Contains("Host: hello"));
                Invoke(handleClient, guest, "lobby.error", "", "not-json");
                Invoke(handleClient, guest, "lobby.error", "", NetworkProtocol.EncodeError("mp.room_full"));
                Assert.Equal("mp.room_full", status);
                Assert.True(guest.IsConnected);
                Invoke(handleClient, guest, "game.match", "", "bad");
                Invoke(handleClient, guest, "game.tick", "", "bad");
                string staleTick = NetworkProtocol.EncodeTurn(0, null);
                string nextTick = NetworkProtocol.EncodeTurn(guestWorld.Tick, null);
                Invoke(handleClient, guest, "game.tick", "", staleTick);
                Invoke(handleClient, guest, "game.tick", "", nextTick);
                Invoke(handleClient, guest, "game.tick", "", nextTick);
                Invoke(handleClient, guest, "game.tick", "", NetworkProtocol.EncodeTurn(-5, null));
                Invoke(handleClient, guest, "game.chat", "", "bad");
                NetworkChatMessage chat = new NetworkChatMessage { SenderId = host.LocalPlayerId, SenderName = "Wrong", Text = "Hi", AlliesOnly = true };
                Invoke(handleClient, guest, "game.chat", "", NetworkProtocol.EncodeChat(chat));
                Assert.Single(chats);
                Assert.Equal(hostLocal.Name, chats[0].SenderName);
                Assert.Equal(hostLocal.OwnerId, chats[0].SenderOwnerId);
                NetworkChatMessage unknownSender = new NetworkChatMessage { SenderId = "unknown", Text = "ignored" };
                Invoke(handleClient, guest, "game.chat", "", NetworkProtocol.EncodeChat(unknownSender));
                Assert.Single(chats);
                Invoke(handleClient, guest, "unknown-channel", "", "{}");

                Assert.True(guest.TryAdvanceClient(guestWorld));
                Assert.Equal(3, guestWorld.Tick);
                Assert.False(guest.TryAdvanceClient(guestWorld));
                Invoke(handleClient, guest, "game.tick", "", staleTick);
                guest.Pump();
                Assert.False(guest.TryAdvanceClient(guestWorld));

                // Invalid chat, empty text and unknown players are ignored by SendMatchChat.
                host.SendMatchChat(" ", false);
                host.SendMatchChat("ok", false);
                guest.SendMatchChat(" ", false);
                guest.SendMatchChat("ok", false);

                guest.Probe(null, "Guest");
                guest.Dispose();
                guest.Dispose();
                Assert.False(guest.Join(uri, "Guest", "id", -1));
                guest.Probe(uri, "Guest");
                Assert.False(host.TryAdvanceClient(hostWorld));
            }
            finally
            {
                host?.Dispose();
                guest?.Dispose();
            }
        }

        /// <summary>
        /// Invokes the method
        /// </summary>
        /// <param name="method">The method</param>
        /// <param name="target">The target</param>
        /// <param name="args">The args</param>
        private static void Invoke(MethodInfo method, object target, params object[] args)
        {
            method.Invoke(target, args);
        }
    }
}
