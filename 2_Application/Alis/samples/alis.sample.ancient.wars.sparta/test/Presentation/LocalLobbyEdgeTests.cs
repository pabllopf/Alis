//  --------------------------------------------------------------------------
//  File:LocalLobbyEdgeTests.cs
//  Alis Sample RTS - defensive branch tests for the offline lobby model
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Covers invalid indices, host/guest restrictions, naming fallback and chat limits in <see cref="LocalLobby" />.</summary>
    public class LocalLobbyEdgeTests
    {
        /// <summary>Invalid selections, negative cycles and blank names are normalized safely.</summary>
        [Fact]
        public void ShouldNormalizeInvalidSelectionsNamesAndCycles()
        {
            LocalLobby lobby = new LocalLobby("   ");
            Assert.Equal("Player", lobby.LocalName);
            Assert.Equal(-1, lobby.LocalPlayerIndex);
            Assert.False(lobby.CanStart);

            lobby.SelectSession(99);
            Assert.Equal(2, lobby.SelectedSession);
            lobby.SelectSession(-10);
            Assert.Equal(0, lobby.SelectedSession);
            Assert.Equal(6, LocalLobby.RoomCapacity(99));
            Assert.Equal(2, LocalLobby.RoomCapacity(-1));

            lobby.SetLocalName("  Alexander  ");
            Assert.Equal("Alexander", lobby.LocalName);
            lobby.SetLocalName(" ");
            Assert.Equal("Player", lobby.LocalName);

            lobby.OpenCreate();
            Assert.Equal(LobbyMode.Create, lobby.Mode);
            Assert.Equal(0, lobby.SelectedMap);
            lobby.GameName = "   ";
            lobby.CreateGame(null, -5, -2);
            Assert.Equal("Aegean Host", lobby.GameName);
            Assert.Equal(0, lobby.SelectedMap);
            Assert.Equal(1, lobby.Players[0].FactionIndex);
            Assert.Equal("Player", lobby.Players[0].Name);
            Assert.True(lobby.IsHost);
            Assert.True(lobby.Players[0].Ready);

            lobby.CycleFaction(0, -1);
            lobby.CycleColour(0, 4);
            lobby.CycleTeam(0, -1);
            Assert.Equal(0, lobby.Players[0].FactionIndex);
            Assert.Equal(1, lobby.Players[0].ColourIndex);
            Assert.Equal(4, lobby.Players[0].Team);
            lobby.CycleFaction(99, 1);
            lobby.CycleColour(-1, 1);
            lobby.CycleTeam(99, 1);

            lobby.SetMap(9, 9);
            Assert.Equal(0, lobby.ClampedMapIndex(9));
            lobby.SetMap(-1, 9);
            Assert.Equal(8, lobby.ClampedMapIndex(9));
            lobby.SetMap(2, 0);
            Assert.Equal(0, lobby.SelectedMap);
            lobby.CycleMap(1, 0);
            Assert.Equal(0, lobby.SelectedMap);
            Assert.Equal(0, lobby.ClampedMapIndex(0));
            lobby.CycleMap(-1, 9);
            Assert.Equal(8, lobby.SelectedMap);
        }

        /// <summary>Only a host in the room can manage AI slots and guests cannot start the battle.</summary>
        [Fact]
        public void ShouldRestrictHostActionsAndCountStartSlots()
        {
            LocalLobby host = new LocalLobby("Host");
            Assert.False(host.AddAi(8));
            Assert.False(host.RemoveAi());
            host.CreateGame("Room", 1, 1);
            Assert.True(host.RemoveAi() == false);
            Assert.True(host.AddAi(4));
            Assert.Equal("AI 1", host.Players[1].Name);
            Assert.Equal(1, host.Players[1].FactionIndex);
            Assert.True(host.AddAi(4));
            Assert.Equal("AI 2", host.Players[2].Name);
            Assert.True(host.AddAi(4));
            Assert.Equal("AI 3", host.Players[3].Name);
            Assert.False(host.AddAi(4));
            host.CountStartSlots(out int ai, out int guests);
            Assert.Equal(3, ai);
            Assert.Equal(0, guests);
            Assert.True(host.CanStart);
            host.BackToBrowser();
            Assert.Equal(LobbyMode.Browser, host.Mode);
            Assert.Equal(3, host.Sessions.Count);

            LocalLobby guest = new LocalLobby("Guest");
            guest.OpenJoin();
            Assert.Equal(LobbyMode.Join, guest.Mode);
            Assert.True(guest.JoinSelectedSession());
            Assert.False(guest.IsHost);
            Assert.False(guest.AddAi(8));
            Assert.False(guest.RemoveAi());
            guest.SetLocalReady(false);
            Assert.False(guest.CanStart);
            guest.SetLocalReady(true);
            Assert.False(guest.CanStart);
            guest.ToggleLocalReady();
            Assert.False(guest.Players[1].Ready);
            guest.CountStartSlots(out ai, out guests);
            Assert.Equal(0, ai);
            Assert.Equal(1, guests);
            guest.CycleFaction(1, 1);
            Assert.Equal(2, guest.Players[1].FactionIndex);
            Assert.False(guest.CanStart);
        }

        /// <summary>Chat keeps at most forty recent lines and ignores blank messages.</summary>
        [Fact]
        public void ShouldTrimChatLogAndIgnoreBlankMessages()
        {
            LocalLobby lobby = new LocalLobby("Chatter");
            lobby.CreateGame("Chat Room", 0, 0);
            Assert.Single(lobby.Chat);
            Assert.False(lobby.SendLocalChat(null));
            Assert.False(lobby.SendLocalChat("   "));
            for (int i = 0; i < 45; i++)
            {
                Assert.True(lobby.SendLocalChat(" message " + i + " "));
            }

            Assert.Equal(40, lobby.Chat.Count);
            Assert.Contains("Chatter: message 44", lobby.Chat[lobby.Chat.Count - 1]);
            Assert.DoesNotContain(lobby.Chat, line => line.Contains("message 0"));
            lobby.SetLocalName("Renamed");
            Assert.Equal("Renamed", lobby.Players[lobby.LocalPlayerIndex].Name);
        }
    }
}
