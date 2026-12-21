//  --------------------------------------------------------------------------
//  File:LocalLobbyTests.cs
//  Alis Sample RTS - tests for the network lobby room model
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Tests lobby rooms, capacity, network snapshots, chat and AI slots.</summary>
    public class LocalLobbyTests
    {
        /// <summary>Hosting creates the host seat and fills AI slots up to the four-player room limit.</summary>
        [Fact]
        public void ShouldCreateHostRoomAndManageAiSlots()
        {
            LocalLobby lobby = new LocalLobby("Player");
            Assert.Equal(LobbyMode.Browser, lobby.Mode);
            Assert.Empty(lobby.Sessions);
            Assert.Equal(-1, lobby.LocalPlayerIndex);
            Assert.False(lobby.CanStart);

            lobby.OpenCreate();
            Assert.Equal(LobbyMode.Create, lobby.Mode);
            lobby.CreateGame("Host Room", 0, 0);
            Assert.Equal(LobbyMode.Room, lobby.Mode);
            Assert.True(lobby.IsHost);
            Assert.True(lobby.CanStart);
            Assert.Equal(0, lobby.LocalPlayerIndex);
            Assert.True(lobby.AddAi(8));
            Assert.Equal(2, lobby.Players.Count);
            Assert.True(lobby.AddAi(8));
            Assert.True(lobby.AddAi(8));
            Assert.Equal(4, lobby.Players.Count);
            Assert.False(lobby.AddAi(8));
            Assert.Equal("AI 1", lobby.Players[1].Name);
            Assert.Equal("AI 3", lobby.Players[3].Name);
            lobby.CountStartSlots(out int ai, out int guests);
            Assert.Equal(3, ai);
            Assert.Equal(0, guests);
            Assert.True(lobby.RemoveAi());
            Assert.Equal(3, lobby.Players.Count);
            Assert.True(lobby.RemoveAi());
            Assert.True(lobby.RemoveAi());
            Assert.Equal(1, lobby.Players.Count);
            Assert.False(lobby.RemoveAi());
            Assert.Equal(4, LocalLobby.MaxTeams);
            Assert.Equal(4, LocalLobby.RoomCapacity(8));
            Assert.Equal(4, LocalLobby.RoomCapacity(6));
            Assert.Equal(4, LocalLobby.RoomCapacity(4));
            Assert.Equal(2, LocalLobby.RoomCapacity(2));
            Assert.Equal(2, LocalLobby.RoomCapacity(-1));

            lobby.CycleFaction(0, 1);
            lobby.CycleColour(0, 1);
            lobby.CycleTeam(0, 1);
            Assert.Equal(1, lobby.Players[0].FactionIndex);
            Assert.Equal(1, lobby.Players[0].ColourIndex);
            Assert.Equal(2, lobby.Players[0].Team);
            lobby.CycleMap(1, 9);
            Assert.Equal(1, lobby.SelectedMap);
            lobby.CycleMap(-1, 9);
            Assert.Equal(0, lobby.SelectedMap);
        }

        /// <summary>Guests, AI and host seats roundtrip through room snapshots and guest local indexes resolve.</summary>
        [Fact]
        public void ShouldSynchronizeGuestsAndSnapshots()
        {
            LocalLobby host = new LocalLobby("Host");
            host.CreateNetworkGame("Network Room", 2, 1, "host-1");
            Assert.Equal("host-1", host.LocalPlayerId);
            Assert.Equal(0, host.LocalPlayerIndex);
            Assert.True(host.TryAddGuest("g1", "Guest One", -1, 8));
            Assert.True(host.TryAddGuest("g2", "Guest Two", 2, 8));
            Assert.True(host.TryAddGuest("g3", "Guest Three", 5, 8));
            Assert.False(host.TryAddGuest("g4", "Guest Four", 0, 8));
            Assert.False(host.TryAddGuest("g1", "Duplicate", 0, 8));
            Assert.False(host.TryAddGuest("", "Bad", 0, 8));
            Assert.Equal(4, host.Players.Count);
            Assert.Equal(0, host.Players[0].ColourIndex);
            Assert.Equal(1, host.Players[1].ColourIndex);
            Assert.Equal(2, host.Players[2].ColourIndex);
            Assert.Equal(0, host.Players[3].ColourIndex);
            Assert.Equal(1, host.Players[1].FactionIndex);
            Assert.Equal(2, host.Players[2].FactionIndex);
            Assert.Equal(2, host.Players[3].FactionIndex);
            host.CountStartSlots(out int ai, out int guests);
            Assert.Equal(0, ai);
            Assert.Equal(3, guests);

            LobbyRoomState state = host.CreateRoomState("session-1");
            Assert.Equal("session-1", state.SessionId);
            Assert.Equal("host-1", state.HostId);
            Assert.Equal(4, state.Players.Count);
            host.Players[1].Name = "Mutated";
            Assert.Equal("Guest One", state.Players[1].Name);

            LocalLobby guest = new LocalLobby("Guest One");
            guest.ApplyRoomState(null, "g1");
            Assert.Equal(LobbyMode.Browser, guest.Mode);
            guest.ApplyRoomState(state, "g1");
            Assert.Equal(LobbyMode.Room, guest.Mode);
            Assert.False(guest.IsHost);
            Assert.Equal("Network Room", guest.GameName);
            Assert.Equal(2, guest.SelectedMap);
            Assert.Equal(1, guest.LocalPlayerIndex);
            Assert.False(guest.CanStart);
            Assert.False(guest.AddAi(8));
            Assert.False(guest.RemoveAi());
            Assert.False(guest.TryAddGuest("x", "X", 0, 8));
            guest.ToggleLocalReady();
            Assert.True(guest.Players[1].Ready);
            guest.SetLocalReady(false);
            Assert.False(guest.Players[1].Ready);
            guest.SetReady(99, true);
            guest.SetReady(-1, true);

            LocalLobby hostView = new LocalLobby("Host");
            hostView.ApplyRoomState(state, "host-1");
            Assert.True(hostView.IsHost);
            Assert.Equal(0, hostView.LocalPlayerIndex);
            Assert.True(hostView.RemoveGuest("g2"));
            Assert.False(hostView.RemoveGuest("g2"));
            Assert.False(hostView.RemoveGuest("host-1"));
            Assert.False(hostView.RemoveGuest("missing"));
            Assert.Equal(-1, hostView.FindPlayerIndex("g2"));
            Assert.Equal("Host", hostView.Players[0].Name);

            LobbyRoomState noHostId = new LobbyRoomState
            {
                SessionId = "s2",
                GameName = "",
                MapIndex = -3,
                HostId = ""
            };
            noHostId.Players.Add(new LobbyPlayer { Id = "g1", Name = "Guest", IsHuman = true, Team = 1 });
            LocalLobby fallback = new LocalLobby("Guest");
            fallback.ApplyRoomState(noHostId, "g1");
            Assert.False(fallback.IsHost);
            Assert.Equal("Aegean Host", fallback.GameName);
            Assert.Equal(0, fallback.SelectedMap);
            Assert.Equal(0, fallback.LocalPlayerIndex);

            noHostId.Players.Add(new LobbyPlayer { Id = "host-2", Name = "Host", IsHost = true, IsHuman = true });
            LocalLobby fallbackHost = new LocalLobby("Host");
            fallbackHost.ApplyRoomState(noHostId, "host-2");
            Assert.True(fallbackHost.IsHost);
            Assert.Equal(1, fallbackHost.LocalPlayerIndex);
            fallbackHost.SetLocalPlayerId("");
            Assert.Equal(1, fallbackHost.LocalPlayerIndex);
        }

        /// <summary>Browsing, map cycling, chat helpers and clear operations normalize edge values.</summary>
        [Fact]
        public void ShouldNormalizeSelectionsAndChat()
        {
            LocalLobby lobby = new LocalLobby("   ");
            Assert.Equal("Player", lobby.LocalName);
            Assert.Equal("Aegean Host", lobby.GameName);
            lobby.OpenJoin();
            Assert.Equal(LobbyMode.Join, lobby.Mode);
            lobby.SelectSession(99);
            Assert.Equal(0, lobby.SelectedSession);
            lobby.SetSessions(null);
            Assert.Empty(lobby.Sessions);
            lobby.SetSessions(new LobbySessionInfo[]
            {
                null,
                new LobbySessionInfo { Id = "s1", Name = "One" },
                new LobbySessionInfo { Id = "s2", Name = "Two" }
            });
            Assert.Equal(2, lobby.Sessions.Count);
            lobby.SelectSession(99);
            Assert.Equal(1, lobby.SelectedSession);
            lobby.SelectSession(-10);
            Assert.Equal(0, lobby.SelectedSession);

            lobby.SetMap(9, 9);
            Assert.Equal(0, lobby.ClampedMapIndex(9));
            lobby.SetMap(-1, 9);
            Assert.Equal(8, lobby.ClampedMapIndex(9));
            lobby.SetMap(2, 0);
            Assert.Equal(0, lobby.SelectedMap);
            Assert.Equal(0, lobby.ClampedMapIndex(0));
            lobby.CycleMap(1, 0);
            Assert.Equal(0, lobby.SelectedMap);
            lobby.CycleMap(-1, 9);
            Assert.Equal(8, lobby.SelectedMap);
            lobby.SelectSession(0);
            lobby.ClearSessions();
            lobby.SelectSession(2);
            Assert.Equal(0, lobby.SelectedSession);

            Assert.False(lobby.SendLocalChat(null));
            Assert.False(lobby.SendLocalChat("   "));
            Assert.True(lobby.SendLocalChat(" hello "));
            Assert.Equal("Player: hello", lobby.Chat[lobby.Chat.Count - 1]);
            lobby.AppendChat(null, null);
            lobby.AppendChat("Guest", "hi");
            lobby.AppendSystemChat("");
            lobby.AppendSystemChat("joined");
            lobby.AppendRawChatLine(null);
            for (int i = 0; i < 45; i++)
            {
                lobby.AppendRawChatLine("line " + i);
            }

            Assert.Equal(40, lobby.Chat.Count);
            Assert.Equal("line 44", lobby.Chat[lobby.Chat.Count - 1]);
            lobby.Password = "secret";
            Assert.Equal("secret", lobby.Password);

            lobby.SetSessions(new[] { new LobbySessionInfo { Id = "s1" } });
            lobby.BackToBrowser();
            Assert.Equal(LobbyMode.Browser, lobby.Mode);
            Assert.Empty(lobby.Players);
            Assert.Empty(lobby.Chat);
            Assert.Empty(lobby.Sessions);
        }

        /// <summary>Invalid participant indices and negative/short map capacities are handled safely.</summary>
        [Fact]
        public void ShouldHandleInvalidCyclesAndSmallRooms()
        {
            LocalLobby lobby = new LocalLobby("Host");
            lobby.CycleFaction(0, 1);
            lobby.CycleColour(-1, 1);
            lobby.CycleTeam(99, 1);
            lobby.OpenCreate();
            lobby.CreateGame(null, -5, -2);
            Assert.Equal("Aegean Host", lobby.GameName);
            Assert.Equal(0, lobby.SelectedMap);
            Assert.Equal(1, lobby.Players[0].FactionIndex);
            lobby.CycleFaction(0, -1);
            lobby.CycleColour(0, 4);
            lobby.CycleTeam(0, -1);
            Assert.Equal(0, lobby.Players[0].FactionIndex);
            Assert.Equal(1, lobby.Players[0].ColourIndex);
            Assert.Equal(4, lobby.Players[0].Team);
            lobby.CycleFaction(99, 1);
            lobby.CycleColour(-1, 1);
            lobby.CycleTeam(99, 1);

            LocalLobby small = new LocalLobby("Small");
            small.CreateNetworkGame("Small Room", 6, 0, null);
            Assert.True(small.TryAddGuest("g1", "   ", 0, 2));
            Assert.Equal("Guest", small.Players[1].Name);
            Assert.False(small.TryAddGuest("g2", "G2", 0, 2));
            Assert.False(small.RemoveAi());
            Assert.Equal(0, small.LocalPlayerIndex);
            small.SetLocalName("   ");
            Assert.Equal("Player", small.LocalName);
            Assert.Equal("Player", small.Players[0].Name);
            Assert.Equal(0, small.LocalPlayerIndex);
            Assert.Equal(-1, small.FindPlayerIndex("missing"));
            Assert.Equal(-1, small.FindPlayerIndex(null));
            LocalLobby emptyNames = new LocalLobby("Ghost");
            emptyNames.SetLocalPlayerId("missing-id");
            Assert.Equal(-1, emptyNames.LocalPlayerIndex);

            LocalLobby single = new LocalLobby("Only");
            single.OpenCreate();
            single.CreateGame("Solo", -1, 1);
            Assert.False(single.RemoveAi());
            Assert.True(single.TryAddGuest("guest", "Guest", 1, 2));
            Assert.False(single.TryAddGuest("guest2", "Guest2", 1, 2));
            Assert.Equal(1, single.Players[0].FactionIndex);
            single.CycleMap(-1, 0);
            Assert.Equal(0, single.SelectedMap);
        }
    }
}
