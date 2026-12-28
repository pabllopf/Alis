//  --------------------------------------------------------------------------
//  File:LocalLobby.cs
//  Alis Sample RTS - network lobby room model and participant slots
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer
{
    /// <summary>Active sub-screen of the multiplayer browser.</summary>
    public enum LobbyMode
    {
        /// <summary>Game browser with create/join entries.</summary>
        Browser,
        /// <summary>Host configuration form.</summary>
        Create,
        /// <summary>Found-games list.</summary>
        Join,
        /// <summary>Participant list and chat of a room.</summary>
        Room
    }

    /// <summary>Participant in a multiplayer room.</summary>
    public sealed class LobbyPlayer
    {
        /// <summary>Stable network player identifier (empty for AI slots).</summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>Display name.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>Faction index (0 Lacedaemonians, 1 Persians, 2 Egyptians).</summary>
        public int FactionIndex { get; set; }
        /// <summary>Army colour index (0 red, 1 blue, 2 gold).</summary>
        public int ColourIndex { get; set; }
        /// <summary>Team number (1-4).</summary>
        public int Team { get; set; } = 1;
        /// <summary>True for a human participant.</summary>
        public bool IsHuman { get; set; }
        /// <summary>True for the room host.</summary>
        public bool IsHost { get; set; }
        /// <summary>True for an AI-controlled slot.</summary>
        public bool IsAi { get; set; }
        /// <summary>True when the participant reports ready.</summary>
        public bool Ready { get; set; }
    }

    /// <summary>Entry shown in the join browser.</summary>
    public sealed class LobbySessionInfo
    {
        /// <summary>Stable session identifier.</summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>Host-assigned game name.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>Map index in the front-end catalogue.</summary>
        public int MapIndex { get; set; }
        /// <summary>Current participant count.</summary>
        public int Players { get; set; }
        /// <summary>Maximum participants for the room.</summary>
        public int MaxPlayers { get; set; }
        /// <summary>Host display name.</summary>
        public string Host { get; set; } = string.Empty;
        /// <summary>Server WebSocket address reported by the host.</summary>
        public string Address { get; set; } = string.Empty;
        /// <summary>True while the room accepts new human players.</summary>
        public bool CanJoin { get; set; } = true;
    }

    /// <summary>Serializable room snapshot shared between network peers.</summary>
    public sealed class LobbyRoomState
    {
        /// <summary>Stable session identifier.</summary>
        public string SessionId { get; set; } = string.Empty;
        /// <summary>Host-assigned game name.</summary>
        public string GameName { get; set; } = string.Empty;
        /// <summary>Selected map index.</summary>
        public int MapIndex { get; set; }
        /// <summary>Identifier of the hosting player.</summary>
        public string HostId { get; set; } = string.Empty;
        /// <summary>True once the match started on the host.</summary>
        public bool Started { get; set; }
        /// <summary>Participants in stable owner order.</summary>
        public List<LobbyPlayer> Players { get; } = new List<LobbyPlayer>();
    }

    /// <summary>
    ///     Multiplayer room model used by the lobby UI and synchronized over
    ///     <c>Alis.Extension.Network</c>. Up to four participants (humans and AI slots) share a room.
    /// </summary>
    public sealed class LocalLobby
    {
        /// <summary>Maximum human slots supported by the network lobby (four simultaneous players).</summary>
        public const int MaxHumanSlots = 4;

        /// <summary>Maximum team number.</summary>
        public const int MaxTeams = 4;

        /// <summary>
        /// The list
        /// </summary>
        private readonly List<string> _chat = new List<string>();
        /// <summary>
        /// The lobby session info
        /// </summary>
        private readonly List<LobbySessionInfo> _sessions = new List<LobbySessionInfo>();
        /// <summary>
        /// The local name
        /// </summary>
        private string _localName = "Player";
        /// <summary>
        /// The empty
        /// </summary>
        private string _localPlayerId = string.Empty;

        /// <summary>Creates the lobby for a local profile name.</summary>
        /// <param name="localName">Display name used for the local human participant.</param>
        public LocalLobby(string localName = "Player")
        {
            _localName = string.IsNullOrWhiteSpace(localName) ? "Player" : localName.Trim();
            Mode = LobbyMode.Browser;
            GameName = "Aegean Host";
        }

        /// <summary>Active lobby sub-screen.</summary>
        public LobbyMode Mode { get; private set; }

        /// <summary>Name assigned to a hosted game.</summary>
        public string GameName { get; set; } = "Aegean Host";

        /// <summary>Selected map index.</summary>
        public int SelectedMap { get; private set; }

        /// <summary>Optional password placeholder kept for backwards compatibility.</summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>True when the local participant is the host.</summary>
        public bool IsHost { get; private set; }

        /// <summary>Selected game browser row.</summary>
        public int SelectedSession { get; private set; }

        /// <summary>Participants in the current room.</summary>
        public List<LobbyPlayer> Players { get; } = new List<LobbyPlayer>();

        /// <summary>Chat lines in the room ("Sender: text").</summary>
        public IReadOnlyList<string> Chat => _chat;

        /// <summary>Remote sessions discovered by the join probe.</summary>
        public IReadOnlyList<LobbySessionInfo> Sessions => _sessions;

        /// <summary>Local participant name.</summary>
        public string LocalName => _localName;

        /// <summary>Local network player identifier shown in the room.</summary>
        public string LocalPlayerId => _localPlayerId;

        /// <summary>Index of the local human participant in <see cref="Players" /> (or -1).</summary>
        public int LocalPlayerIndex
        {
            get
            {
                if (!string.IsNullOrEmpty(_localPlayerId))
                {
                    for (int i = 0; i < Players.Count; i++)
                    {
                        if (string.Equals(Players[i].Id, _localPlayerId, StringComparison.Ordinal))
                        {
                            return i;
                        }
                    }
                }

                for (int i = 0; i < Players.Count; i++)
                {
                    if (Players[i].IsHuman && !Players[i].IsAi && string.Equals(Players[i].Name, _localName, StringComparison.OrdinalIgnoreCase) &&
                        Players[i].IsHost == IsHost)
                    {
                        return i;
                    }
                }

                return -1;
            }
        }

        /// <summary>True when the host may start the battle.</summary>
        public bool CanStart
        {
            get
            {
                if (Mode != LobbyMode.Room || !IsHost || Players.Count == 0)
                {
                    return false;
                }

                for (int i = 0; i < Players.Count; i++)
                {
                    if (Players[i].IsHuman && !Players[i].Ready)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>Map capacity clamped to the four-player room limit.</summary>
        /// <param name="mapCapacity">Map player capacity from the front-end catalogue.</param>
        /// <returns>Maximum participants for the room (2-4).</returns>
        public static int RoomCapacity(int mapCapacity) => Math.Clamp(mapCapacity, 2, MaxHumanSlots);

        /// <summary>Updates the local display name when the active profile changes.</summary>
        /// <param name="localName">New display name.</param>
        public void SetLocalName(string localName)
        {
            string clean = string.IsNullOrWhiteSpace(localName) ? "Player" : localName.Trim();
            int index = LocalPlayerIndex;
            _localName = clean;
            if (index >= 0)
            {
                Players[index].Name = clean;
            }
        }

        /// <summary>Sets the local network player identifier.</summary>
        /// <param name="playerId">Network player id or empty to clear.</param>
        public void SetLocalPlayerId(string playerId)
        {
            _localPlayerId = string.IsNullOrWhiteSpace(playerId) ? string.Empty : playerId.Trim();
        }

        /// <summary>Clears room participants, chat and found sessions.</summary>
        public void ClearRoom()
        {
            Players.Clear();
            _chat.Clear();
            _localPlayerId = string.Empty;
            IsHost = false;
            SelectedSession = 0;
        }

        /// <summary>Clears the discovered sessions list.</summary>
        public void ClearSessions()
        {
            _sessions.Clear();
            SelectedSession = 0;
        }

        /// <summary>Replaces the discovered sessions list.</summary>
        /// <param name="sessions">New session entries.</param>
        public void SetSessions(IEnumerable<LobbySessionInfo> sessions)
        {
            _sessions.Clear();
            if (sessions != null)
            {
                foreach (LobbySessionInfo session in sessions)
                {
                    if (session != null)
                    {
                        _sessions.Add(session);
                    }
                }
            }

            SelectedSession = _sessions.Count == 0 ? 0 : Math.Clamp(SelectedSession, 0, _sessions.Count - 1);
        }

        /// <summary>Returns to the multiplayer browser and clears the room state.</summary>
        public void BackToBrowser()
        {
            ClearRoom();
            ClearSessions();
            Mode = LobbyMode.Browser;
        }

        /// <summary>Opens the host configuration form.</summary>
        public void OpenCreate()
        {
            Mode = LobbyMode.Create;
            SelectedMap = 0;
            GameName = string.IsNullOrWhiteSpace(GameName) ? "Aegean Host" : GameName;
        }

        /// <summary>Creates a room where the local player is host.</summary>
        /// <param name="gameName">Room display name.</param>
        /// <param name="mapIndex">Selected map index.</param>
        /// <param name="factionIndex">Host faction index.</param>
        public void CreateGame(string gameName, int mapIndex, int factionIndex)
        {
            GameName = string.IsNullOrWhiteSpace(gameName) ? "Aegean Host" : gameName.Trim();
            SelectedMap = Math.Max(0, mapIndex);
            IsHost = true;
            _localPlayerId = string.Empty;
            Players.Clear();
            Players.Add(new LobbyPlayer
            {
                Id = string.Empty,
                Name = _localName,
                FactionIndex = Mod(factionIndex, 3),
                ColourIndex = 0,
                Team = 1,
                IsHuman = true,
                IsHost = true,
                Ready = true
            });
            _chat.Clear();
            AddChatLine("System: " + GameName + " created. Waiting for players...");
            Mode = LobbyMode.Room;
        }

        /// <summary>Creates a hosted network room bound to the host's stable network player id.</summary>
        /// <param name="gameName">Room display name.</param>
        /// <param name="mapIndex">Selected map index.</param>
        /// <param name="factionIndex">Host faction index.</param>
        /// <param name="hostPlayerId">Host network player id.</param>
        public void CreateNetworkGame(string gameName, int mapIndex, int factionIndex, string hostPlayerId)
        {
            CreateGame(gameName, mapIndex, factionIndex);
            _localPlayerId = hostPlayerId ?? string.Empty;
            Players[0].Id = _localPlayerId;
        }

        /// <summary>Opens the join browser and keeps the entered address for the probe.</summary>
        public void OpenJoin()
        {
            Mode = LobbyMode.Join;
            SelectedSession = 0;
        }

        /// <summary>Selects a game row in the join browser.</summary>
        /// <param name="index">Zero-based session index.</param>
        public void SelectSession(int index)
        {
            if (_sessions.Count == 0)
            {
                SelectedSession = 0;
                return;
            }

            SelectedSession = Math.Clamp(index, 0, _sessions.Count - 1);
        }

        /// <summary>Captures the current room into a network snapshot.</summary>
        /// <param name="sessionId">Stable session identifier.</param>
        /// <returns>Room snapshot with cloned participant rows.</returns>
        public LobbyRoomState CreateRoomState(string sessionId)
        {
            LobbyRoomState state = new LobbyRoomState
            {
                SessionId = sessionId ?? string.Empty,
                GameName = GameName,
                MapIndex = SelectedMap,
                HostId = string.Empty
            };
            for (int i = 0; i < Players.Count; i++)
            {
                LobbyPlayer player = Players[i];
                if (player.IsHost)
                {
                    state.HostId = player.Id ?? string.Empty;
                }

                state.Players.Add(ClonePlayer(player));
            }

            return state;
        }

        /// <summary>Replaces the local room state from a network snapshot.</summary>
        /// <param name="state">Snapshot received from the host.</param>
        /// <param name="localPlayerId">Local network player identifier.</param>
        public void ApplyRoomState(LobbyRoomState state, string localPlayerId)
        {
            if (state == null)
            {
                return;
            }

            GameName = string.IsNullOrWhiteSpace(state.GameName) ? "Aegean Host" : state.GameName;
            SelectedMap = Math.Max(0, state.MapIndex);
            _localPlayerId = localPlayerId ?? string.Empty;
            IsHost = !string.IsNullOrEmpty(state.HostId) && string.Equals(state.HostId, _localPlayerId, StringComparison.Ordinal);
            if (string.IsNullOrEmpty(state.HostId))
            {
                for (int i = 0; i < state.Players.Count; i++)
                {
                    if (state.Players[i].IsHost)
                    {
                        IsHost = string.Equals(state.Players[i].Id, _localPlayerId, StringComparison.Ordinal);
                        break;
                    }
                }
            }

            Players.Clear();
            for (int i = 0; i < state.Players.Count; i++)
            {
                Players.Add(ClonePlayer(state.Players[i]));
            }

            Mode = LobbyMode.Room;
        }

        /// <summary>Adds a human guest to the host room when capacity and human slots allow it.</summary>
        /// <param name="playerId">Guest network player id.</param>
        /// <param name="name">Guest display name.</param>
        /// <param name="factionIndex">Requested faction index, or negative to auto-assign.</param>
        /// <param name="mapCapacity">Map player capacity.</param>
        /// <returns>True when the guest was added.</returns>
        public bool TryAddGuest(string playerId, string name, int factionIndex, int mapCapacity)
        {
            if (!IsHost || Mode != LobbyMode.Room || string.IsNullOrEmpty(playerId) || FindPlayerIndex(playerId) >= 0)
            {
                return false;
            }

            int capacity = RoomCapacity(mapCapacity);
            if (Players.Count >= capacity)
            {
                return false;
            }

            int humans = 0;
            for (int i = 0; i < Players.Count; i++)
            {
                if (Players[i].IsHuman)
                {
                    humans++;
                }
            }

            if (humans >= MaxHumanSlots)
            {
                return false;
            }

            int faction = factionIndex < 0 ? humans % 3 : Mod(factionIndex, 3);
            int colour = 0;
            while (colour < 2 && IsColourTaken(colour))
            {
                colour++;
            }

            if (IsColourTaken(colour))
            {
                colour = humans % 3;
            }

            Players.Add(new LobbyPlayer
            {
                Id = playerId.Trim(),
                Name = string.IsNullOrWhiteSpace(name) ? "Guest" : name.Trim(),
                FactionIndex = faction,
                ColourIndex = colour,
                Team = 1,
                IsHuman = true,
                IsHost = false,
                Ready = false
            });
            return true;
        }

        /// <summary>Removes a human guest from the host room.</summary>
        /// <param name="playerId">Guest network player id.</param>
        /// <returns>True when a guest was removed.</returns>
        public bool RemoveGuest(string playerId)
        {
            int index = FindPlayerIndex(playerId);
            if (index < 0 || Players[index].IsHost || !Players[index].IsHuman)
            {
                return false;
            }

            Players.RemoveAt(index);
            return true;
        }

        /// <summary>Finds the participant index for a network player id.</summary>
        /// <param name="playerId">Network player id.</param>
        /// <returns>Zero-based index or -1.</returns>
        public int FindPlayerIndex(string playerId)
        {
            if (string.IsNullOrEmpty(playerId))
            {
                return -1;
            }

            for (int i = 0; i < Players.Count; i++)
            {
                if (string.Equals(Players[i].Id, playerId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Adds an AI participant to the host room when a free seat exists.</summary>
        /// <param name="mapCapacity">Map capacity for the room.</param>
        /// <returns>True when an AI slot was added.</returns>
        public bool AddAi(int mapCapacity)
        {
            if (!IsHost || Mode != LobbyMode.Room || Players.Count >= RoomCapacity(mapCapacity))
            {
                return false;
            }

            int aiCount = 0;
            for (int i = 0; i < Players.Count; i++)
            {
                if (Players[i].IsAi)
                {
                    aiCount++;
                }
            }

            Players.Add(new LobbyPlayer
            {
                Id = string.Empty,
                Name = "AI " + (aiCount + 1),
                FactionIndex = Mod(1 + aiCount, 3),
                ColourIndex = Mod(1 + aiCount, 3),
                Team = 2,
                IsAi = true,
                IsHuman = false,
                Ready = true
            });
            return true;
        }

        /// <summary>Removes the last AI participant from the host room.</summary>
        /// <returns>True when one was removed.</returns>
        public bool RemoveAi()
        {
            if (!IsHost)
            {
                return false;
            }

            for (int i = Players.Count - 1; i >= 0; i--)
            {
                if (Players[i].IsAi)
                {
                    Players.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Cycles the faction of one participant.</summary>
        /// <param name="index">Participant index.</param>
        /// <param name="delta">+1 or -1.</param>
        public void CycleFaction(int index, int delta)
        {
            if (index < 0 || index >= Players.Count)
            {
                return;
            }

            Players[index].FactionIndex = Mod(Players[index].FactionIndex + delta, 3);
        }

        /// <summary>Cycles the army colour of one participant.</summary>
        /// <param name="index">Participant index.</param>
        /// <param name="delta">+1 or -1.</param>
        public void CycleColour(int index, int delta)
        {
            if (index < 0 || index >= Players.Count)
            {
                return;
            }

            Players[index].ColourIndex = Mod(Players[index].ColourIndex + delta, 3);
        }

        /// <summary>Cycles the team number of one participant (1-4).</summary>
        /// <param name="index">Participant index.</param>
        /// <param name="delta">+1 or -1.</param>
        public void CycleTeam(int index, int delta)
        {
            if (index < 0 || index >= Players.Count)
            {
                return;
            }

            Players[index].Team = Mod(Players[index].Team - 1 + delta, MaxTeams) + 1;
        }

        /// <summary>Sets a participant's ready state by index.</summary>
        /// <param name="index">Participant index.</param>
        /// <param name="ready">Ready flag.</param>
        public void SetReady(int index, bool ready)
        {
            if (index >= 0 && index < Players.Count)
            {
                Players[index].Ready = ready;
            }
        }

        /// <summary>Sets the local human participant's ready state.</summary>
        /// <param name="ready">Ready flag.</param>
        public void SetLocalReady(bool ready)
        {
            int index = LocalPlayerIndex;
            if (index >= 0)
            {
                Players[index].Ready = ready;
            }
        }

        /// <summary>Toggles the local human participant's ready state.</summary>
        public void ToggleLocalReady()
        {
            int index = LocalPlayerIndex;
            if (index >= 0)
            {
                Players[index].Ready = !Players[index].Ready;
            }
        }

        /// <summary>Appends a chat line from the local player.</summary>
        /// <param name="text">Message body; empty messages are ignored.</param>
        /// <returns>True when a line was added.</returns>
        public bool SendLocalChat(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            AddChatLine(_localName + ": " + text.Trim());
            return true;
        }

        /// <summary>Appends a chat line from a named participant.</summary>
        /// <param name="sender">Sender display name.</param>
        /// <param name="text">Message body.</param>
        public void AppendChat(string sender, string text)
        {
            AddChatLine((string.IsNullOrWhiteSpace(sender) ? "Player" : sender.Trim()) + ": " + (text ?? string.Empty).Trim());
        }

        /// <summary>Appends a system chat line (prefixed with "System: ").</summary>
        /// <param name="text">System message body.</param>
        public void AppendSystemChat(string text)
        {
            if (!string.IsNullOrWhiteSpace(text))
            {
                AddChatLine("System: " + text.Trim());
            }
        }

        /// <summary>Adds a raw chat line.</summary>
        /// <param name="line">Complete line.</param>
        public void AppendRawChatLine(string line)
        {
            AddChatLine(line ?? string.Empty);
        }

        /// <summary>Counts AI participants and human guests for starting a skirmish.</summary>
        /// <param name="aiCount">Number of AI opponents.</param>
        /// <param name="humanGuests">Number of other human slots.</param>
        public void CountStartSlots(out int aiCount, out int humanGuests)
        {
            aiCount = 0;
            humanGuests = 0;
            for (int i = 0; i < Players.Count; i++)
            {
                if (Players[i].IsAi)
                {
                    aiCount++;
                }
                else if (Players[i].IsHuman && !Players[i].IsHost)
                {
                    humanGuests++;
                }
            }
        }

        /// <summary>Cycles the map selection in a browser/form.</summary>
        /// <param name="delta">+1 or -1.</param>
        /// <param name="mapCount">Number of maps in the front-end catalogue.</param>
        public void CycleMap(int delta, int mapCount)
        {
            if (mapCount <= 0)
            {
                SelectedMap = 0;
                return;
            }

            SelectedMap = Mod(SelectedMap + delta, mapCount);
        }

        /// <summary>Selects a specific map index, wrapped to the catalogue size.</summary>
        /// <param name="index">Requested map index.</param>
        /// <param name="mapCount">Number of maps in the catalogue.</param>
        public void SetMap(int index, int mapCount)
        {
            if (mapCount <= 0)
            {
                SelectedMap = 0;
                return;
            }

            SelectedMap = Mod(index, mapCount);
        }

        /// <summary>Gets the map index selected in the room, clamped to catalogue bounds.</summary>
        /// <param name="mapCount">Number of maps in the front-end catalogue.</param>
        /// <returns>Zero-based map index.</returns>
        public int ClampedMapIndex(int mapCount)
        {
            if (mapCount <= 0)
            {
                return 0;
            }

            return Mod(SelectedMap, mapCount);
        }

        /// <summary>
        /// Ises the colour taken using the specified colour
        /// </summary>
        /// <param name="colour">The colour</param>
        /// <returns>The bool</returns>
        private bool IsColourTaken(int colour)
        {
            for (int i = 0; i < Players.Count; i++)
            {
                if (Players[i].ColourIndex == colour)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Clones the player using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <returns>The lobby player</returns>
        private static LobbyPlayer ClonePlayer(LobbyPlayer player)
        {
            return new LobbyPlayer
            {
                Id = player.Id ?? string.Empty,
                Name = player.Name ?? string.Empty,
                FactionIndex = player.FactionIndex,
                ColourIndex = player.ColourIndex,
                Team = player.Team,
                IsHuman = player.IsHuman,
                IsHost = player.IsHost,
                IsAi = player.IsAi,
                Ready = player.Ready
            };
        }

        /// <summary>
        /// Adds the chat line using the specified line
        /// </summary>
        /// <param name="line">The line</param>
        private void AddChatLine(string line)
        {
            _chat.Add(line ?? string.Empty);
            if (_chat.Count > 40)
            {
                _chat.RemoveAt(0);
            }
        }

        /// <summary>
        /// Mods the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="modulo">The modulo</param>
        /// <returns>The int</returns>
        private static int Mod(int value, int modulo)
        {
            return ((value % modulo) + modulo) % modulo;
        }
    }
}
