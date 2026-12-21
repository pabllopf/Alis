//  --------------------------------------------------------------------------
//  File:LocalLobby.cs
//  Alis Sample RTS - offline LAN-style lobby model for the multiplayer screen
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

    /// <summary>Participant in the local lobby room.</summary>
    public sealed class LobbyPlayer
    {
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
        /// <summary>Current human participant count.</summary>
        public int Players { get; set; }
        /// <summary>Maximum participants for the map.</summary>
        public int MaxPlayers { get; set; }
        /// <summary>Host display name.</summary>
        public string Host { get; set; } = string.Empty;
    }

    /// <summary>
    ///     Deterministic offline lobby used by the multiplayer screen. It reproduces the documented
    ///     create/join, team, colour, ready and chat flow without opening sockets; starting a room
    ///     launches a local generated skirmish with the configured participants.
    /// </summary>
    public sealed class LocalLobby
    {
        /// <summary>Maximum human slots shown by the LAN lobby.</summary>
        public const int MaxHumanSlots = 6;

        /// <summary>Maximum team number.</summary>
        public const int MaxTeams = 4;

        private static readonly string[] SampleIds = { "aegean-room", "oasis-skirmish", "persian-front" };
        private readonly List<string> _chat = new List<string>();
        private readonly List<LobbySessionInfo> _sessions = new List<LobbySessionInfo>();
        private string _localName = "Player";

        /// <summary>Creates the lobby for a local profile name.</summary>
        /// <param name="localName">Display name used for the local human participant.</param>
        public LocalLobby(string localName = "Player")
        {
            _localName = string.IsNullOrWhiteSpace(localName) ? "Player" : localName.Trim();
            Mode = LobbyMode.Browser;
            GameName = "Aegean Host";
            RefreshSessions();
        }

        /// <summary>Active lobby sub-screen.</summary>
        public LobbyMode Mode { get; private set; }

        /// <summary>Name assigned to a hosted game.</summary>
        public string GameName { get; set; } = "Aegean Host";

        /// <summary>Selected map index.</summary>
        public int SelectedMap { get; private set; }

        /// <summary>Optional password placeholder shown by the create form.</summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>True when the local participant is the host.</summary>
        public bool IsHost { get; private set; }

        /// <summary>Selected game browser row.</summary>
        public int SelectedSession { get; private set; }

        /// <summary>Participants in the current room.</summary>
        public List<LobbyPlayer> Players { get; } = new List<LobbyPlayer>();

        /// <summary>Chat lines in the room ("Sender: text").</summary>
        public IReadOnlyList<string> Chat => _chat;

        /// <summary>Games offered by the join browser.</summary>
        public IReadOnlyList<LobbySessionInfo> Sessions => _sessions;

        /// <summary>Local participant name.</summary>
        public string LocalName => _localName;

        /// <summary>Index of the local human participant in <see cref="Players" /> (or -1).</summary>
        public int LocalPlayerIndex
        {
            get
            {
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

        /// <summary>Map capacity clamped to the six documented LAN human slots.</summary>
        /// <param name="mapCapacity">Map player capacity from the front-end catalogue.</param>
        /// <returns>Maximum participants for the room.</returns>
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

        /// <summary>Returns to the multiplayer browser.</summary>
        public void BackToBrowser()
        {
            Mode = LobbyMode.Browser;
            RefreshSessions();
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
            Players.Clear();
            Players.Add(new LobbyPlayer
            {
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

        /// <summary>Opens the join browser and refreshes the deterministic game list.</summary>
        public void OpenJoin()
        {
            Mode = LobbyMode.Join;
            SelectedSession = 0;
            RefreshSessions();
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

        /// <summary>Joins the selected browser session as a guest.</summary>
        /// <returns>True when a session was joined.</returns>
        public bool JoinSelectedSession()
        {
            if (_sessions.Count == 0)
            {
                return false;
            }

            LobbySessionInfo session = _sessions[Math.Clamp(SelectedSession, 0, _sessions.Count - 1)];
            SelectedMap = session.MapIndex;
            GameName = session.Name;
            IsHost = false;
            Players.Clear();
            Players.Add(new LobbyPlayer
            {
                Name = session.Host,
                FactionIndex = 0,
                ColourIndex = 0,
                Team = 1,
                IsHuman = true,
                IsHost = true,
                Ready = true
            });
            Players.Add(new LobbyPlayer
            {
                Name = _localName,
                FactionIndex = 1,
                ColourIndex = 1,
                Team = 1,
                IsHuman = true,
                IsHost = false,
                Ready = false
            });
            _chat.Clear();
            AddChatLine("System: Joined " + session.Name + ".");
            AddChatLine(session.Host + ": Welcome, " + _localName + ".");
            Mode = LobbyMode.Room;
            return true;
        }

        /// <summary>Rebuilds the deterministic list of joinable local sessions.</summary>
        public void RefreshSessions()
        {
            _sessions.Clear();
            string[] names = { "Aegean Host", "The Oasis Skirmish", "Persian Frontier" };
            string[] hosts = { "Strategos", "Pharaoh", "Immortal" };
            int[] maps = { 0, 3, 2 };
            int[] players = { 1, 2, 1 };
            int[] caps = { 8, 4, 6 };
            for (int i = 0; i < SampleIds.Length; i++)
            {
                _sessions.Add(new LobbySessionInfo
                {
                    Id = SampleIds[i],
                    Name = names[i],
                    Host = hosts[i],
                    MapIndex = maps[i],
                    Players = players[i],
                    MaxPlayers = caps[i]
                });
            }

            SelectedSession = Math.Clamp(SelectedSession, 0, _sessions.Count - 1);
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

        /// <summary>Counts AI participants and human guests for starting the offline skirmish.</summary>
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

        /// <summary>Selects a specific map index, clamped by the caller-provided catalogue size when used.</summary>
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

        private void AddChatLine(string line)
        {
            _chat.Add(line ?? string.Empty);
            if (_chat.Count > 40)
            {
                _chat.RemoveAt(0);
            }
        }

        private static int Mod(int value, int modulo)
        {
            return ((value % modulo) + modulo) % modulo;
        }
    }
}
