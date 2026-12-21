//  --------------------------------------------------------------------------
//  File:NetworkMultiplayerSessionTests.cs
//  Alis Sample RTS - real loopback room, lobby, chat and capacity tests
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Multiplayer
{
    /// <summary>Exercises real host/client sessions over loopback WebSockets for up to four players.</summary>
    [Collection("NetworkTests")]
    public class NetworkMultiplayerSessionTests
    {
        /// <summary>Four simultaneous players probe, join, mutate seats, chat and receive the match start.</summary>
        [Fact]
        public async Task ShouldHostFourPlayerRoomSynchronizeLobbyAndStartMatch()
        {
            int port = MultiplayerTestSupport.FreePort();
            Uri uri = MultiplayerTestSupport.LoopbackUri(port);
            List<NetworkMultiplayerSession> all = new List<NetworkMultiplayerSession>();
            try
            {
                NetworkMultiplayerSession host = MultiplayerTestSupport.HostRoom("Host", port, "Battle Room", 0, 8, out uri);
                all.Add(host);
                Assert.True(host.IsHost);
                Assert.True(host.IsConnected);
                Assert.False(host.IsMatchActive);
                Assert.Equal(LobbyMode.Room, host.Lobby.Mode);
                Assert.Single(host.Lobby.Players);
                Assert.False(string.IsNullOrEmpty(host.SessionId));
                Assert.False(string.IsNullOrEmpty(host.LocalPlayerId));
                Assert.Equal(host.LocalPlayerId, host.Lobby.Players[0].Id);

                for (int i = 1; i <= 3; i++)
                {
                    string guestName = "Guest " + i;
                    LocalLobby lobby = new LocalLobby(guestName);
                    NetworkMultiplayerSession guest = new NetworkMultiplayerSession(lobby);
                    all.Add(guest);
                    string status = string.Empty;
                    guest.StatusChanged += (key, arg) => status = string.IsNullOrEmpty(arg) ? key : key + ":" + arg;
                    guest.Probe(uri, guestName);
                    await MultiplayerTestSupport.AssertPumpUntilAsync(() => lobby.Sessions.Count == 1, 6000, all.ToArray());
                    LobbySessionInfo info = lobby.Sessions[0];
                    Assert.True(info.CanJoin);
                    Assert.Equal("Battle Room", info.Name);
                    Assert.Equal(0, info.MapIndex);
                    Assert.Equal(i, info.Players);
                    Assert.Equal(4, info.MaxPlayers);
                    Assert.Equal("Host", info.Host);
                    Assert.False(string.IsNullOrEmpty(info.Address));

                    Assert.True(guest.Join(uri, guestName, info.Id, -1));
                    await MultiplayerTestSupport.AssertPumpUntilAsync(() => lobby.Mode == LobbyMode.Room && guest.IsConnected && host.Lobby.Players.Count == i + 1, 6000, all.ToArray());
                    Assert.False(guest.IsHost);
                    Assert.Equal(LobbyMode.Room, lobby.Mode);
                    Assert.Equal(i, lobby.LocalPlayerIndex);
                    Assert.Contains("mp.joined", status);
                }

                NetworkMultiplayerSession[] room = all.ToArray();
                Assert.Equal(4, room.Length);
                await MultiplayerTestSupport.AssertPumpUntilAsync(() => host.Lobby.Players.Count == 4 && room.All(s => s.Lobby.Players.Count == 4), 6000, room);
                Assert.Equal(new[] { "Host", "Guest 1", "Guest 2", "Guest 3" }, host.Lobby.Players.Select(p => p.Name).ToArray());
                Assert.Equal(new[] { 0, 1, 2, 0 }, host.Lobby.Players.Select(p => p.ColourIndex).ToArray());
                Assert.All(host.Lobby.Players, p => Assert.True(p.IsHuman));
                Assert.All(host.Lobby.Players, p => Assert.False(p.IsAi));
                Assert.False(host.Lobby.CanStart);
                Assert.Contains(host.Lobby.Chat, line => line.Contains("Guest 1"));
                Assert.Contains(room[1].Lobby.Chat, line => line.Contains("Guest 1"));

                // Fifth human player is rejected once the four-player room is full.
                LocalLobby fifthLobby = new LocalLobby("Fifth");
                NetworkMultiplayerSession fifth = new NetworkMultiplayerSession(fifthLobby);
                all.Add(fifth);
                string fifthStatus = string.Empty;
                fifth.StatusChanged += (key, arg) => fifthStatus = string.IsNullOrEmpty(arg) ? key : key + ":" + arg;
                fifth.Probe(uri, "Fifth");
                await MultiplayerTestSupport.AssertPumpUntilAsync(() => fifthLobby.Sessions.Count == 1, 6000, all.ToArray());
                LobbySessionInfo fullInfo = fifthLobby.Sessions[0];
                Assert.False(fullInfo.CanJoin);
                Assert.Equal(4, fullInfo.Players);
                Assert.True(fifth.Join(uri, "Fifth", fullInfo.Id, -1));
                await MultiplayerTestSupport.AssertPumpUntilAsync(() => fifthStatus.Contains("mp.room_full"), 6000, all.ToArray());
                Assert.Equal(4, host.Lobby.Players.Count);
                Assert.NotEqual(LobbyMode.Room, fifthLobby.Mode);

                // Guest ready/faction/colour/team changes are applied by the host and broadcast.
                NetworkMultiplayerSession guest1 = room[1];
                NetworkMultiplayerSession guest2 = room[2];
                NetworkMultiplayerSession guest3 = room[3];
                guest1.SendLobbyAction("ready", 0, true);
                MultiplayerTestSupport.AssertPumpUntil(() => host.Lobby.Players[1].Ready && room.All(s => s.Lobby.Players[1].Ready), 5000, room);
                guest2.SendLobbyAction("ready", 0, true);
                guest3.SendLobbyAction("ready", 0, true);
                MultiplayerTestSupport.AssertPumpUntil(() => host.Lobby.CanStart && room.All(s => s.Lobby.Players.All(p => p.Ready)), 5000, room);
                guest1.SendLobbyAction("faction", 1, false);
                guest1.SendLobbyAction("colour", 1, false);
                guest1.SendLobbyAction("team", 1, false);
                MultiplayerTestSupport.AssertPumpUntil(() => host.Lobby.Players[1].FactionIndex == 2 && host.Lobby.Players[1].ColourIndex == 2 && host.Lobby.Players[1].Team == 2 &&
                                                               room.All(s => s.Lobby.Players[1].FactionIndex == 2 && s.Lobby.Players[1].Team == 2), 5000, room);
                guest1.SendLobbyAction("unknown", 1, false);
                guest1.SendLobbyAction("faction", -1, false);
                MultiplayerTestSupport.AssertPumpUntil(() => host.Lobby.Players[1].FactionIndex == 1 && room.All(s => s.Lobby.Players[1].FactionIndex == 1), 5000, room);
                host.Lobby.CycleTeam(0, 1);
                host.BroadcastRoomState();
                MultiplayerTestSupport.AssertPumpUntil(() => room.Skip(1).All(s => s.Lobby.Players[0].Team == 2), 5000, room);

                // Lobby chat synchronizes from host and guests exactly once.
                Assert.True(host.SendLobbyChat(" Hello all "));
                Assert.False(host.SendLobbyChat("   "));
                MultiplayerTestSupport.AssertPumpUntil(() => room.Skip(1).All(s => s.Lobby.Chat.Any(line => line.Contains("Host: Hello all"))), 5000, room);
                Assert.True(guest1.SendLobbyChat("Hi host"));
                MultiplayerTestSupport.AssertPumpUntil(() => host.Lobby.Chat.Any(line => line.Contains("Guest 1: Hi host")) &&
                                                               room.All(s => s.Lobby.Chat.Count(line => line.Contains("Guest 1: Hi host")) == 1), 5000, room);
                Assert.False(guest1.SendLobbyChat(" "));

                NetworkMatchConfig config = host.BeginHostMatch("hard");
                Assert.NotNull(config);
                Assert.Equal("hard", config.Difficulty);
                Assert.Equal(4, config.Players.Count);
                Assert.Equal(new[] { 0, 1, 2, 3 }, config.Players.Select(p => p.OwnerId).ToArray());
                Assert.Equal(new[] { "Host", "Guest 1", "Guest 2", "Guest 3" }, config.Players.Select(p => p.Name).ToArray());
                Assert.All(config.Players, p => Assert.True(p.IsHuman));
                Assert.All(config.Players, p => Assert.False(p.IsAi));
                Assert.True(config.Players[0].IsHost);
                Assert.Null(host.BeginHostMatch("normal"));

                await MultiplayerTestSupport.AssertPumpUntilAsync(() => room.Skip(1).All(s => s.MatchConfig != null && s.IsMatchActive), 5000, room);
                foreach (NetworkMultiplayerSession guest in room.Skip(1))
                {
                    Assert.True(guest.TryTakePendingMatch(out NetworkMatchConfig received));
                    Assert.Equal(config.SessionId, received.SessionId);
                    Assert.Equal(config.GameName, received.GameName);
                    Assert.Equal(config.Players.Count, received.Players.Count);
                    Assert.Equal("Guest " + (room.ToList().IndexOf(guest)), received.FindByPlayerId(guest.LocalPlayerId).Name);
                    Assert.False(guest.TryTakePendingMatch(out _));
                }

                Assert.False(host.TryTakePendingMatch(out _));

                // Joining after the match started is rejected.
                fifth.Join(uri, "Fifth", fullInfo.Id, -1);
                await MultiplayerTestSupport.AssertPumpUntilAsync(() => fifthStatus.Contains("mp.room_started"), 6000, all.ToArray());
                Assert.Equal(4, host.Lobby.Players.Count);
            }
            finally
            {
                for (int i = all.Count - 1; i >= 0; i--)
                {
                    all[i]?.Dispose();
                }
            }
        }

        /// <summary>Map capacity clamps rooms to two players, disconnects free seats and host errors are reported.</summary>
        [Fact]
        public async Task ShouldEnforceMapCapacityAndRecoverSeatsAfterDisconnect()
        {
            int port = MultiplayerTestSupport.FreePort();
            Uri uri = MultiplayerTestSupport.LoopbackUri(port);
            List<NetworkMultiplayerSession> all = new List<NetworkMultiplayerSession>();
            try
            {
                NetworkMultiplayerSession host = MultiplayerTestSupport.HostRoom("Host", port, "Duel", 6, 2, out uri);
                all.Add(host);
                Assert.False(host.Host(uri, "Duplicate", 0, 0, 8, out string duplicateError));
                Assert.Equal("mp.host_failed", duplicateError);
                Assert.False(host.Host(null, "Null", 0, 0, 8, out string nullError));
                Assert.Equal("mp.invalid_address", nullError);

                // Port already in use produces host_failed and cleans up the failed server.
                NetworkMultiplayerSession blocked = new NetworkMultiplayerSession(new LocalLobby("Blocked"));
                all.Add(blocked);
                Assert.False(blocked.Host(uri, "Blocked", 0, 0, 8, out string busyError));
                Assert.Equal("mp.host_failed", busyError);
                Assert.False(blocked.IsConnected);

                LocalLobby guestLobby = new LocalLobby("Guest");
                NetworkMultiplayerSession guest = new NetworkMultiplayerSession(guestLobby);
                all.Add(guest);
                guest.Probe(uri, "Guest");
                await MultiplayerTestSupport.AssertPumpUntilAsync(() => guestLobby.Sessions.Count == 1, 5000, all.ToArray());
                LobbySessionInfo info = guestLobby.Sessions[0];
                Assert.Equal(2, info.MaxPlayers);
                Assert.True(guest.Join(uri, "Guest", info.Id, 1));
                await MultiplayerTestSupport.AssertPumpUntilAsync(() => host.Lobby.Players.Count == 2 && guest.IsConnected, 5000, all.ToArray());

                LocalLobby thirdLobby = new LocalLobby("Third");
                NetworkMultiplayerSession third = new NetworkMultiplayerSession(thirdLobby);
                all.Add(third);
                string thirdStatus = string.Empty;
                third.StatusChanged += (key, arg) => thirdStatus = string.IsNullOrEmpty(arg) ? key : key + ":" + arg;
                third.Probe(uri, "Third");
                await MultiplayerTestSupport.AssertPumpUntilAsync(() => thirdLobby.Sessions.Count == 1, 5000, all.ToArray());
                Assert.False(thirdLobby.Sessions[0].CanJoin);
                third.Join(uri, "Third", thirdLobby.Sessions[0].Id, -1);
                await MultiplayerTestSupport.AssertPumpUntilAsync(() => thirdStatus.Contains("mp.room_full"), 5000, all.ToArray());
                Assert.Equal(2, host.Lobby.Players.Count);
                Assert.False(host.Lobby.AddAi(2));

                // Closing the guest connection is detected by the host module and frees the seat.
                guestLobby.SetLocalReady(true);
                guest.Dispose();
                MultiplayerTestSupport.AssertPumpUntil(() => host.Lobby.Players.Count == 1, 6000, host, third);
                Assert.Contains(host.Lobby.Chat, line => line.Contains("Guest") && line.Contains("left"));
                host.Pump();

                // The freed seat can be filled again.
                LocalLobby replacementLobby = new LocalLobby("Fourth");
                NetworkMultiplayerSession replacement = new NetworkMultiplayerSession(replacementLobby);
                all.Add(replacement);
                replacement.Probe(uri, "Fourth");
                await MultiplayerTestSupport.AssertPumpUntilAsync(() => replacementLobby.Sessions.Count == 1, 5000, all.ToArray());
                Assert.True(replacementLobby.Sessions[0].CanJoin);
                Assert.True(replacement.Join(uri, "Fourth", replacementLobby.Sessions[0].Id, -1));
                await MultiplayerTestSupport.AssertPumpUntilAsync(() => host.Lobby.Players.Count == 2 && replacementLobby.Mode == LobbyMode.Room, 5000, all.ToArray());
                Assert.Equal("Fourth", host.Lobby.Players[1].Name);
            }
            finally
            {
                for (int i = all.Count - 1; i >= 0; i--)
                {
                    all[i]?.Dispose();
                }
            }
        }

        /// <summary>Unreachable probes, invalid joins and client-side operations fail with status feedback.</summary>
        [Fact]
        public async Task ShouldReportProbeAndJoinFailures()
        {
            int deadPort = MultiplayerTestSupport.FreePort();
            Uri deadUri = MultiplayerTestSupport.LoopbackUri(deadPort);
            NetworkMultiplayerSession session = new NetworkMultiplayerSession(new LocalLobby("Tester"));
            string status = string.Empty;
            session.StatusChanged += (key, arg) => status = key;
            try
            {
                Assert.False(session.IsHost);
                Assert.False(session.SendLobbyChat("nope"));
                Assert.False(session.SendLobbyChat(" "));
                Assert.False(session.Join(null, "Tester", "id", -1));
                Assert.Equal("mp.join_failed", status);
                Assert.False(session.Join(deadUri, "Tester", "", -1));
                session.Probe(null, "Tester");
                Assert.Equal("mp.invalid_address", status);
                session.Probe(deadUri, "Tester");
                await MultiplayerTestSupport.AssertPumpUntilAsync(() => status == "mp.unreachable" && session.Lobby.Sessions.Count == 0, 6000, session);
                Assert.True(session.Join(deadUri, "Tester", "missing-session", -1));
                await MultiplayerTestSupport.AssertPumpUntilAsync(() => status == "mp.disconnected" || status == "mp.join_failed", 6000, session);
                session.BroadcastRoomState();
                session.SendLobbyAction("ready", 0, true);
                Assert.Null(session.BeginHostMatch("normal"));
                Assert.False(session.TryAdvanceHost(null));
                Assert.False(session.TryAdvanceClient(null));
                session.QueueMatchCommand(null);
                Assert.False(session.TryTakePendingMatch(out _));
                session.AttachMatchWorld(null, 0);
            }
            finally
            {
                session.Dispose();
                session.Dispose();
            }
        }
    }
}
