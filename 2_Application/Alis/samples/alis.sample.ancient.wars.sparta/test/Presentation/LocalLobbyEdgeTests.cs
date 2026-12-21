//  --------------------------------------------------------------------------
//  File:LocalLobbyEdgeTests.cs
//  Alis Sample RTS - defensive branch tests for lobby limits and cloning
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Covers fourth-human colour fallback and repeated room transitions in <see cref="LocalLobby" />.</summary>
    public class LocalLobbyEdgeTests
    {
        /// <summary>Fourth human uses a fallback colour, and browser transitions reset room state.</summary>
        [Fact]
        public void ShouldReuseFallbackColourAndResetRoomTransitions()
        {
            LocalLobby lobby = new LocalLobby("Host");
            lobby.CreateNetworkGame("Room", 0, 0, "host");
            Assert.True(lobby.TryAddGuest("g1", "Guest 1", -1, 8));
            Assert.True(lobby.TryAddGuest("g2", "Guest 2", 1, 8));
            Assert.True(lobby.TryAddGuest("g3", "Guest 3", 2, 8));
            Assert.Equal(0, lobby.Players[3].ColourIndex);
            Assert.Equal(2, lobby.Players[3].FactionIndex);
            Assert.False(lobby.TryAddGuest("g4", "Guest 4", 0, 8));

            lobby.OpenCreate();
            lobby.CreateGame("Other", 1, 2);
            Assert.Equal(1, lobby.SelectedMap);
            Assert.Equal(2, lobby.Players[0].FactionIndex);
            Assert.Equal("Other", lobby.GameName);
            Assert.True(lobby.TryAddGuest("g5", "Guest 5", 0, 2));
            Assert.False(lobby.TryAddGuest("g6", "Guest 6", 0, 2));

            lobby.BackToBrowser();
            Assert.Equal(LobbyMode.Browser, lobby.Mode);
            Assert.Equal(0, lobby.SelectedSession);
            Assert.Empty(lobby.Players);
            Assert.Empty(lobby.Chat);

            lobby.OpenCreate();
            Assert.Equal(LobbyMode.Create, lobby.Mode);
            Assert.Equal(0, lobby.SelectedMap);
            Assert.Equal("Other", lobby.GameName);
            lobby.Password = "x";
            Assert.Equal("x", lobby.Password);
            lobby.GameName = "   ";
            lobby.OpenCreate();
            Assert.Equal("Aegean Host", lobby.GameName);
        }
    }
}
