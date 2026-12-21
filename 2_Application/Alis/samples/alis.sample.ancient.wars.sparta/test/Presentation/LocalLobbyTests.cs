//  --------------------------------------------------------------------------
//  File:LocalLobbyTests.cs
//  Alis Sample RTS - tests for the offline multiplayer lobby model
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Tests the offline LAN-style lobby rooms, ready states, chat and AI slots.</summary>
    public class LocalLobbyTests
    {
        /// <summary>Hosting a room allows AI slots up to the map capacity and starts when ready.</summary>
        [Fact]
        public void ShouldCreateHostRoomAndManageAiSlots()
        {
            LocalLobby lobby = new LocalLobby("Player");
            Assert.Equal(LobbyMode.Browser, lobby.Mode);
            Assert.Equal(3, lobby.Sessions.Count);
            lobby.OpenCreate();
            lobby.CreateGame("Host Room", 0, 0);
            Assert.Equal(LobbyMode.Room, lobby.Mode);
            Assert.True(lobby.IsHost);
            Assert.True(lobby.CanStart);
            Assert.Equal(0, lobby.LocalPlayerIndex);
            Assert.True(lobby.AddAi(8));
            Assert.Equal(2, lobby.Players.Count);
            for (int i = 0; i < 4; i++)
            {
                Assert.True(lobby.AddAi(8));
            }

            Assert.Equal(6, lobby.Players.Count);
            Assert.False(lobby.AddAi(8));
            lobby.CountStartSlots(out int ai, out int guests);
            Assert.Equal(5, ai);
            Assert.Equal(0, guests);
            Assert.True(lobby.RemoveAi());
            Assert.Equal(5, lobby.Players.Count);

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

        /// <summary>Joining a session starts as a waiting guest and requires ready to signal readiness.</summary>
        [Fact]
        public void ShouldJoinSessionAsGuestAndToggleReady()
        {
            LocalLobby lobby = new LocalLobby("Guest");
            lobby.OpenJoin();
            lobby.SelectSession(1);
            Assert.True(lobby.JoinSelectedSession());
            Assert.Equal(LobbyMode.Room, lobby.Mode);
            Assert.False(lobby.IsHost);
            Assert.Equal(2, lobby.Players.Count);
            Assert.Equal(1, lobby.LocalPlayerIndex);
            Assert.False(lobby.CanStart);
            Assert.False(lobby.Players[1].Ready);
            lobby.ToggleLocalReady();
            Assert.True(lobby.Players[1].Ready);
            Assert.False(lobby.CanStart);
            Assert.True(lobby.SendLocalChat("Hello"));
            Assert.Contains("Guest: Hello", lobby.Chat);
            Assert.False(lobby.SendLocalChat("   "));
            lobby.BackToBrowser();
            Assert.Equal(LobbyMode.Browser, lobby.Mode);
            Assert.Equal(6, LocalLobby.RoomCapacity(8));
            Assert.Equal(2, LocalLobby.RoomCapacity(2));
        }
    }
}
