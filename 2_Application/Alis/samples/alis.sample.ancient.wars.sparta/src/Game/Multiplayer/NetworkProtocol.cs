//  --------------------------------------------------------------------------
//  File:NetworkProtocol.cs
//  Alis Sample RTS - AOT-safe protocol messages and codecs for networked rooms
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Text;
using Alis.Core.Aspect.Data.Json;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer
{
    /// <summary>Request sent by a guest to join a room.</summary>
    public sealed class LobbyJoinRequest
    {
        /// <summary>
        /// Gets or sets the value of the session id
        /// </summary>
        public string SessionId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the player name
        /// </summary>
        public string PlayerName { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the faction index
        /// </summary>
        public int FactionIndex { get; set; } = -1;
    }

    /// <summary>Participant-local lobby mutation relayed to the host.</summary>
    public sealed class LobbyPlayerAction
    {
        /// <summary>
        /// Gets or sets the value of the player id
        /// </summary>
        public string PlayerId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the kind
        /// </summary>
        public string Kind { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the delta
        /// </summary>
        public int Delta { get; set; }
        /// <summary>
        /// Gets or sets the value of the value
        /// </summary>
        public bool Value { get; set; }
    }

    /// <summary>Lobby chat line synchronized between peers.</summary>
    public sealed class LobbyChatMessage
    {
        /// <summary>
        /// Gets or sets the value of the sender id
        /// </summary>
        public string SenderId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the sender name
        /// </summary>
        public string SenderName { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the text
        /// </summary>
        public string Text { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the is system
        /// </summary>
        public bool IsSystem { get; set; }
    }

    /// <summary>One participant in a networked skirmish.</summary>
    public sealed class NetworkMatchPlayer
    {
        /// <summary>
        /// Gets or sets the value of the owner id
        /// </summary>
        public int OwnerId { get; set; }
        /// <summary>
        /// Gets or sets the value of the player id
        /// </summary>
        public string PlayerId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the name
        /// </summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the faction index
        /// </summary>
        public int FactionIndex { get; set; }
        /// <summary>
        /// Gets or sets the value of the faction id
        /// </summary>
        public string FactionId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the colour index
        /// </summary>
        public int ColourIndex { get; set; }
        /// <summary>
        /// Gets or sets the value of the team
        /// </summary>
        public int Team { get; set; }
        /// <summary>
        /// Gets or sets the value of the is human
        /// </summary>
        public bool IsHuman { get; set; }
        /// <summary>
        /// Gets or sets the value of the is ai
        /// </summary>
        public bool IsAi { get; set; }
        /// <summary>
        /// Gets or sets the value of the is host
        /// </summary>
        public bool IsHost { get; set; }
    }

    /// <summary>Complete deterministic battle setup sent by the host at match start.</summary>
    public sealed class NetworkMatchConfig
    {
        /// <summary>
        /// Gets or sets the value of the session id
        /// </summary>
        public string SessionId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the game name
        /// </summary>
        public string GameName { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the map index
        /// </summary>
        public int MapIndex { get; set; }
        /// <summary>
        /// Gets or sets the value of the difficulty
        /// </summary>
        public string Difficulty { get; set; } = "normal";
        /// <summary>
        /// Gets the value of the players
        /// </summary>
        public List<NetworkMatchPlayer> Players { get; } = new List<NetworkMatchPlayer>();

        /// <summary>Finds the participant bound to a network player identifier.</summary>
        public NetworkMatchPlayer FindByPlayerId(string playerId)
        {
            if (string.IsNullOrEmpty(playerId))
            {
                return null;
            }

            for (int i = 0; i < Players.Count; i++)
            {
                if (string.Equals(Players[i].PlayerId, playerId, StringComparison.Ordinal))
                {
                    return Players[i];
                }
            }

            return null;
        }

        /// <summary>Finds the participant bound to a simulation owner id.</summary>
        public NetworkMatchPlayer FindByOwnerId(int ownerId)
        {
            for (int i = 0; i < Players.Count; i++)
            {
                if (Players[i].OwnerId == ownerId)
                {
                    return Players[i];
                }
            }

            return null;
        }
    }

    /// <summary>One lockstep turn containing commands tagged for a simulation tick.</summary>
    public sealed class NetworkGameTurn
    {
        /// <summary>
        /// Gets or sets the value of the tick
        /// </summary>
        public int Tick { get; set; }
        /// <summary>
        /// Gets the value of the commands
        /// </summary>
        public List<SimCommand> Commands { get; } = new List<SimCommand>();
    }

    /// <summary>In-game chat relayed by the host.</summary>
    public sealed class NetworkChatMessage
    {
        /// <summary>
        /// Gets or sets the value of the sender id
        /// </summary>
        public string SenderId { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the sender owner id
        /// </summary>
        public int SenderOwnerId { get; set; } = -1;
        /// <summary>
        /// Gets or sets the value of the sender name
        /// </summary>
        public string SenderName { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the text
        /// </summary>
        public string Text { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the allies only
        /// </summary>
        public bool AlliesOnly { get; set; }
    }

    /// <summary>
    ///     Encodes and decodes all multiplayer payloads using <see cref="JsonWriter" /> and
    ///     <see cref="JsonDocument" /> so the protocol stays compatible with native AOT and browser builds.
    /// </summary>
    public static class NetworkProtocol
    {
        /// <summary>Encodes a lobby join request.</summary>
        public static string EncodeJoinRequest(LobbyJoinRequest request)
        {
            request ??= new LobbyJoinRequest();
            return Write(writer =>
            {
                writer.WriteString("sessionId", request.SessionId ?? string.Empty);
                writer.WriteString("name", request.PlayerName ?? string.Empty);
                writer.WriteNumber("faction", request.FactionIndex);
            });
        }

        /// <summary>Decodes a lobby join request.</summary>
        public static bool TryDecodeJoinRequest(string payload, out LobbyJoinRequest request)
        {
            request = null;
            if (!TryParseObject(payload, out JsonDocument document))
            {
                return false;
            }

            using (document)
            {
                JsonElement root = document.RootElement;
                request = new LobbyJoinRequest
                {
                    SessionId = ReadString(root, "sessionId"),
                    PlayerName = ReadString(root, "name"),
                    FactionIndex = ReadInt(root, "faction", -1)
                };
                return true;
            }
        }

        /// <summary>Encodes a lobby room state snapshot.</summary>
        public static string EncodeRoomState(LobbyRoomState state)
        {
            state ??= new LobbyRoomState();
            return Write(writer =>
            {
                writer.WriteString("sessionId", state.SessionId ?? string.Empty);
                writer.WriteString("gameName", state.GameName ?? string.Empty);
                writer.WriteNumber("map", state.MapIndex);
                writer.WriteString("hostId", state.HostId ?? string.Empty);
                writer.WriteBoolean("started", state.Started);
                writer.WriteStartArray("players");
                for (int i = 0; i < state.Players.Count; i++)
                {
                    WriteLobbyPlayer(writer, state.Players[i]);
                }

                writer.WriteEndArray();
            });
        }

        /// <summary>Decodes a lobby room state snapshot.</summary>
        public static bool TryDecodeRoomState(string payload, out LobbyRoomState state)
        {
            state = null;
            if (!TryParseObject(payload, out JsonDocument document))
            {
                return false;
            }

            using (document)
            {
                JsonElement root = document.RootElement;
                state = new LobbyRoomState
                {
                    SessionId = ReadString(root, "sessionId"),
                    GameName = ReadString(root, "gameName"),
                    MapIndex = Math.Max(0, ReadInt(root, "map", 0)),
                    HostId = ReadString(root, "hostId"),
                    Started = ReadBool(root, "started", false)
                };
                if (root.TryGetProperty("players", out JsonElement players) && players.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement item in players.EnumerateArray())
                    {
                        if (item.ValueKind != JsonValueKind.Object)
                        {
                            continue;
                        }

                        state.Players.Add(new LobbyPlayer
                        {
                            Id = ReadString(item, "id"),
                            Name = ReadString(item, "name"),
                            FactionIndex = ReadInt(item, "faction", 0),
                            ColourIndex = ReadInt(item, "colour", 0),
                            Team = Math.Max(1, ReadInt(item, "team", 1)),
                            IsHuman = ReadBool(item, "human", false),
                            IsHost = ReadBool(item, "host", false),
                            IsAi = ReadBool(item, "ai", false),
                            Ready = ReadBool(item, "ready", false)
                        });
                    }
                }

                return true;
            }
        }

        /// <summary>Encodes a discovered session summary.</summary>
        public static string EncodeSessionInfo(LobbySessionInfo info)
        {
            info ??= new LobbySessionInfo();
            return Write(writer =>
            {
                writer.WriteString("id", info.Id ?? string.Empty);
                writer.WriteString("name", info.Name ?? string.Empty);
                writer.WriteNumber("map", info.MapIndex);
                writer.WriteNumber("players", info.Players);
                writer.WriteNumber("maxPlayers", info.MaxPlayers);
                writer.WriteString("host", info.Host ?? string.Empty);
                writer.WriteString("address", info.Address ?? string.Empty);
                writer.WriteBoolean("canJoin", info.CanJoin);
            });
        }

        /// <summary>Decodes a discovered session summary.</summary>
        public static bool TryDecodeSessionInfo(string payload, out LobbySessionInfo info)
        {
            info = null;
            if (!TryParseObject(payload, out JsonDocument document))
            {
                return false;
            }

            using (document)
            {
                JsonElement root = document.RootElement;
                info = new LobbySessionInfo
                {
                    Id = ReadString(root, "id"),
                    Name = ReadString(root, "name"),
                    MapIndex = Math.Max(0, ReadInt(root, "map", 0)),
                    Players = Math.Max(0, ReadInt(root, "players", 0)),
                    MaxPlayers = Math.Max(0, ReadInt(root, "maxPlayers", 0)),
                    Host = ReadString(root, "host"),
                    Address = ReadString(root, "address"),
                    CanJoin = ReadBool(root, "canJoin", true)
                };
                return true;
            }
        }

        /// <summary>Encodes a participant lobby action request.</summary>
        public static string EncodePlayerAction(LobbyPlayerAction action)
        {
            action ??= new LobbyPlayerAction();
            return Write(writer =>
            {
                writer.WriteString("playerId", action.PlayerId ?? string.Empty);
                writer.WriteString("kind", action.Kind ?? string.Empty);
                writer.WriteNumber("delta", action.Delta);
                writer.WriteBoolean("value", action.Value);
            });
        }

        /// <summary>Decodes a participant lobby action request.</summary>
        public static bool TryDecodePlayerAction(string payload, out LobbyPlayerAction action)
        {
            action = null;
            if (!TryParseObject(payload, out JsonDocument document))
            {
                return false;
            }

            using (document)
            {
                JsonElement root = document.RootElement;
                action = new LobbyPlayerAction
                {
                    PlayerId = ReadString(root, "playerId"),
                    Kind = ReadString(root, "kind"),
                    Delta = ReadInt(root, "delta", 0),
                    Value = ReadBool(root, "value", false)
                };
                return action.Kind.Length > 0;
            }
        }

        /// <summary>Encodes a lobby chat message.</summary>
        public static string EncodeLobbyChat(LobbyChatMessage message)
        {
            message ??= new LobbyChatMessage();
            return Write(writer =>
            {
                writer.WriteString("senderId", message.SenderId ?? string.Empty);
                writer.WriteString("senderName", message.SenderName ?? string.Empty);
                writer.WriteString("text", message.Text ?? string.Empty);
                writer.WriteBoolean("system", message.IsSystem);
            });
        }

        /// <summary>Decodes a lobby chat message.</summary>
        public static bool TryDecodeLobbyChat(string payload, out LobbyChatMessage message)
        {
            message = null;
            if (!TryParseObject(payload, out JsonDocument document))
            {
                return false;
            }

            using (document)
            {
                JsonElement root = document.RootElement;
                message = new LobbyChatMessage
                {
                    SenderId = ReadString(root, "senderId"),
                    SenderName = ReadString(root, "senderName"),
                    Text = ReadString(root, "text"),
                    IsSystem = ReadBool(root, "system", false)
                };
                return message.Text.Length > 0;
            }
        }

        /// <summary>Encodes a simple protocol error code.</summary>
        public static string EncodeError(string code)
        {
            return Write(writer => writer.WriteString("code", code ?? string.Empty));
        }

        /// <summary>Decodes a protocol error code.</summary>
        public static bool TryDecodeError(string payload, out string code)
        {
            code = string.Empty;
            if (!TryParseObject(payload, out JsonDocument document))
            {
                return false;
            }

            using (document)
            {
                code = ReadString(document.RootElement, "code");
                return code.Length > 0;
            }
        }

        /// <summary>Encodes a full match configuration.</summary>
        public static string EncodeMatchConfig(NetworkMatchConfig config)
        {
            config ??= new NetworkMatchConfig();
            return Write(writer =>
            {
                writer.WriteString("sessionId", config.SessionId ?? string.Empty);
                writer.WriteString("gameName", config.GameName ?? string.Empty);
                writer.WriteNumber("map", config.MapIndex);
                writer.WriteString("difficulty", config.Difficulty ?? "normal");
                writer.WriteStartArray("players");
                for (int i = 0; i < config.Players.Count; i++)
                {
                    NetworkMatchPlayer player = config.Players[i];
                    writer.WriteStartObject();
                    writer.WriteNumber("owner", player.OwnerId);
                    writer.WriteString("playerId", player.PlayerId ?? string.Empty);
                    writer.WriteString("name", player.Name ?? string.Empty);
                    writer.WriteNumber("faction", player.FactionIndex);
                    writer.WriteString("factionId", player.FactionId ?? string.Empty);
                    writer.WriteNumber("colour", player.ColourIndex);
                    writer.WriteNumber("team", player.Team);
                    writer.WriteBoolean("human", player.IsHuman);
                    writer.WriteBoolean("ai", player.IsAi);
                    writer.WriteBoolean("host", player.IsHost);
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
            });
        }

        /// <summary>Decodes a full match configuration.</summary>
        public static bool TryDecodeMatchConfig(string payload, out NetworkMatchConfig config)
        {
            config = null;
            if (!TryParseObject(payload, out JsonDocument document))
            {
                return false;
            }

            using (document)
            {
                JsonElement root = document.RootElement;
                config = new NetworkMatchConfig
                {
                    SessionId = ReadString(root, "sessionId"),
                    GameName = ReadString(root, "gameName"),
                    MapIndex = Math.Max(0, ReadInt(root, "map", 0)),
                    Difficulty = ReadString(root, "difficulty")
                };
                if (root.TryGetProperty("players", out JsonElement players) && players.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement item in players.EnumerateArray())
                    {
                        if (item.ValueKind != JsonValueKind.Object)
                        {
                            continue;
                        }

                        config.Players.Add(new NetworkMatchPlayer
                        {
                            OwnerId = ReadInt(item, "owner", 0),
                            PlayerId = ReadString(item, "playerId"),
                            Name = ReadString(item, "name"),
                            FactionIndex = ReadInt(item, "faction", 0),
                            FactionId = ReadString(item, "factionId"),
                            ColourIndex = ReadInt(item, "colour", 0),
                            Team = ReadInt(item, "team", 0),
                            IsHuman = ReadBool(item, "human", false),
                            IsAi = ReadBool(item, "ai", false),
                            IsHost = ReadBool(item, "host", false)
                        });
                    }
                }

                if (config.Difficulty.Length == 0)
                {
                    config.Difficulty = "normal";
                }

                return config.Players.Count > 0;
            }
        }

        /// <summary>Encodes one lockstep turn (tick plus command list).</summary>
        public static string EncodeTurn(int tick, IReadOnlyList<SimCommand> commands)
        {
            return Write(writer =>
            {
                writer.WriteNumber("tick", tick);
                WriteCommands(writer, commands);
            });
        }

        /// <summary>Decodes one lockstep turn.</summary>
        public static bool TryDecodeTurn(string payload, out NetworkGameTurn turn)
        {
            turn = null;
            if (!TryParseObject(payload, out JsonDocument document))
            {
                return false;
            }

            using (document)
            {
                JsonElement root = document.RootElement;
                int tick = ReadInt(root, "tick", -1);
                if (tick < 0)
                {
                    return false;
                }

                turn = new NetworkGameTurn { Tick = tick };
                if (root.TryGetProperty("commands", out JsonElement commands) && commands.ValueKind == JsonValueKind.Array)
                {
                    ReadCommands(commands, turn.Commands);
                }

                return true;
            }
        }

        /// <summary>Encodes an in-game chat message.</summary>
        public static string EncodeChat(NetworkChatMessage message)
        {
            message ??= new NetworkChatMessage();
            return Write(writer =>
            {
                writer.WriteString("senderId", message.SenderId ?? string.Empty);
                writer.WriteNumber("owner", message.SenderOwnerId);
                writer.WriteString("senderName", message.SenderName ?? string.Empty);
                writer.WriteString("text", message.Text ?? string.Empty);
                writer.WriteBoolean("allies", message.AlliesOnly);
            });
        }

        /// <summary>Decodes an in-game chat message.</summary>
        public static bool TryDecodeChat(string payload, out NetworkChatMessage message)
        {
            message = null;
            if (!TryParseObject(payload, out JsonDocument document))
            {
                return false;
            }

            using (document)
            {
                JsonElement root = document.RootElement;
                message = new NetworkChatMessage
                {
                    SenderId = ReadString(root, "senderId"),
                    SenderOwnerId = ReadInt(root, "owner", -1),
                    SenderName = ReadString(root, "senderName"),
                    Text = ReadString(root, "text"),
                    AlliesOnly = ReadBool(root, "allies", false)
                };
                return message.Text.Length > 0;
            }
        }

        /// <summary>Writes the lobby player fields into an open JSON object.</summary>
        private static void WriteLobbyPlayer(JsonWriter writer, LobbyPlayer player)
        {
            writer.WriteStartObject();
            writer.WriteString("id", player.Id ?? string.Empty);
            writer.WriteString("name", player.Name ?? string.Empty);
            writer.WriteNumber("faction", player.FactionIndex);
            writer.WriteNumber("colour", player.ColourIndex);
            writer.WriteNumber("team", player.Team);
            writer.WriteBoolean("human", player.IsHuman);
            writer.WriteBoolean("host", player.IsHost);
            writer.WriteBoolean("ai", player.IsAi);
            writer.WriteBoolean("ready", player.Ready);
            writer.WriteEndObject();
        }

        /// <summary>
        /// Writes the commands using the specified writer
        /// </summary>
        /// <param name="writer">The writer</param>
        /// <param name="commands">The commands</param>
        private static void WriteCommands(JsonWriter writer, IReadOnlyList<SimCommand> commands)
        {
            writer.WriteStartArray("commands");
            if (commands != null)
            {
                for (int i = 0; i < commands.Count; i++)
                {
                    SimCommand command = commands[i];
                    if (command != null)
                    {
                        WriteCommand(writer, command);
                    }
                }
            }

            writer.WriteEndArray();
        }

        /// <summary>
        /// Writes the command using the specified writer
        /// </summary>
        /// <param name="writer">The writer</param>
        /// <param name="command">The command</param>
        private static void WriteCommand(JsonWriter writer, SimCommand command)
        {
            writer.WriteStartObject();
            writer.WriteString("kind", KindOf(command));
            writer.WriteNumber("p", command.PlayerId);
            switch (command)
            {
                case MoveCommand move:
                    WriteInts(writer, "u", move.UnitIds);
                    WriteVector(writer, move.Destination);
                    writer.WriteBoolean("attack", move.AttackMove);
                    writer.WriteNumber("formation", (int) move.Formation);
                    writer.WriteBoolean("queue", move.Queue);
                    writer.WriteNumber("fx", move.Facing.X);
                    writer.WriteNumber("fy", move.Facing.Y);
                    break;
                case PatrolCommand patrol:
                    WriteInts(writer, "u", patrol.UnitIds);
                    WriteVector(writer, patrol.Destination);
                    break;
                case AttackCommand attack:
                    WriteInts(writer, "u", attack.UnitIds);
                    writer.WriteNumber("target", attack.TargetId);
                    break;
                case StopCommand stop:
                    WriteInts(writer, "u", stop.UnitIds);
                    break;
                case GatherCommand gather:
                    WriteInts(writer, "u", gather.UnitIds);
                    writer.WriteNumber("node", gather.NodeId);
                    break;
                case BuildCommand build:
                    WriteInts(writer, "u", build.UnitIds);
                    writer.WriteNumber("building", build.BuildingId);
                    break;
                case RepairCommand repair:
                    WriteInts(writer, "u", repair.UnitIds);
                    writer.WriteNumber("building", repair.BuildingId);
                    break;
                case HuntCommand hunt:
                    WriteInts(writer, "u", hunt.UnitIds);
                    writer.WriteNumber("node", hunt.NodeId);
                    break;
                case SalvageCommand salvage:
                    WriteInts(writer, "u", salvage.UnitIds);
                    writer.WriteNumber("corpse", salvage.CorpseId);
                    break;
                case AssignWorkerCommand assign:
                    WriteInts(writer, "u", assign.UnitIds);
                    writer.WriteNumber("building", assign.BuildingId);
                    break;
                case PlaceBuildingCommand place:
                    writer.WriteString("def", place.DefId ?? string.Empty);
                    writer.WriteNumber("col", place.Col);
                    writer.WriteNumber("row", place.Row);
                    break;
                case ToggleGateCommand gate:
                    writer.WriteNumber("building", gate.BuildingId);
                    break;
                case GarrisonCommand garrison:
                    writer.WriteNumber("building", garrison.BuildingId);
                    WriteInts(writer, "u", garrison.UnitIds);
                    writer.WriteBoolean("ungarrison", garrison.Ungarrison);
                    break;
                case TrainUnitCommand train:
                    writer.WriteNumber("building", train.BuildingId);
                    writer.WriteString("def", train.UnitDefId ?? string.Empty);
                    writer.WriteBoolean("hasLoadout", train.Loadout.HasValue);
                    if (train.Loadout.HasValue)
                    {
                        writer.WriteString("primary", train.Loadout.Value.Primary ?? string.Empty);
                        writer.WriteString("secondary", train.Loadout.Value.Secondary ?? string.Empty);
                        writer.WriteString("shield", train.Loadout.Value.Shield ?? string.Empty);
                    }

                    break;
                case ResearchCommand research:
                    writer.WriteNumber("building", research.BuildingId);
                    writer.WriteString("tech", research.TechId ?? string.Empty);
                    break;
                case CraftCommand craft:
                    writer.WriteNumber("building", craft.BuildingId);
                    writer.WriteString("equipment", craft.EquipmentId ?? string.Empty);
                    break;
                case RetrainUnitCommand retrain:
                    writer.WriteNumber("building", retrain.BuildingId);
                    WriteInts(writer, "u", retrain.UnitIds);
                    writer.WriteString("def", retrain.UnitDefId ?? string.Empty);
                    writer.WriteString("primary", retrain.Loadout.Primary ?? string.Empty);
                    writer.WriteString("secondary", retrain.Loadout.Secondary ?? string.Empty);
                    writer.WriteString("shield", retrain.Loadout.Shield ?? string.Empty);
                    break;
                case StanceCommand stance:
                    WriteInts(writer, "u", stance.UnitIds);
                    writer.WriteNumber("stance", (int) stance.Stance);
                    break;
                case FormationCommand formation:
                    WriteInts(writer, "u", formation.UnitIds);
                    writer.WriteNumber("formation", (int) formation.Formation);
                    break;
                case ToggleWeaponCommand toggle:
                    WriteInts(writer, "u", toggle.UnitIds);
                    break;
                case CancelQueueCommand cancel:
                    writer.WriteNumber("building", cancel.BuildingId);
                    writer.WriteNumber("index", cancel.QueueIndex);
                    break;
                case UpgradeBuildingCommand upgrade:
                    writer.WriteNumber("building", upgrade.BuildingId);
                    break;
                case SellLootCommand sell:
                    writer.WriteString("equipment", sell.EquipmentId ?? string.Empty);
                    writer.WriteNumber("amount", sell.Amount);
                    break;
                case ChooseHeroSkillCommand skill:
                    writer.WriteNumber("unit", skill.UnitId);
                    writer.WriteString("skill", skill.SkillId ?? string.Empty);
                    break;
                case UseAbilityCommand ability:
                    writer.WriteNumber("unit", ability.UnitId);
                    break;
                case ReviveHeroCommand revive:
                    writer.WriteString("def", revive.UnitDefId ?? string.Empty);
                    break;
                case HeroAbilityCommand hero:
                    writer.WriteNumber("unit", hero.UnitId);
                    break;
                case RallyCommand rally:
                    writer.WriteNumber("building", rally.BuildingId);
                    WriteVector(writer, rally.Destination);
                    break;
                case CrewCommand crew:
                    WriteInts(writer, "u", crew.UnitIds);
                    writer.WriteNumber("target", crew.TargetId);
                    break;
                case MountCommand mount:
                    WriteInts(writer, "u", mount.UnitIds);
                    writer.WriteNumber("target", mount.TargetId);
                    break;
                case DismountCommand dismount:
                    WriteInts(writer, "u", dismount.UnitIds);
                    break;
                case EmbarkCommand embark:
                    WriteInts(writer, "u", embark.UnitIds);
                    writer.WriteNumber("target", embark.TargetId);
                    break;
                case DisembarkCommand disembark:
                    WriteInts(writer, "u", disembark.UnitIds);
                    break;
                case TransferCommand transfer:
                    writer.WriteNumber("targetPlayer", transfer.TargetPlayerId);
                    writer.WriteNumber("gold", transfer.Gold);
                    writer.WriteNumber("wood", transfer.Wood);
                    writer.WriteNumber("food", transfer.Food);
                    break;
            }

            writer.WriteEndObject();
        }

        /// <summary>
        /// Kinds the of using the specified command
        /// </summary>
        /// <param name="command">The command</param>
        /// <returns>The string</returns>
        private static string KindOf(SimCommand command)
        {
            switch (command)
            {
                case MoveCommand _: return "move";
                case PatrolCommand _: return "patrol";
                case AttackCommand _: return "attack";
                case StopCommand _: return "stop";
                case GatherCommand _: return "gather";
                case BuildCommand _: return "build";
                case RepairCommand _: return "repair";
                case HuntCommand _: return "hunt";
                case SalvageCommand _: return "salvage";
                case AssignWorkerCommand _: return "assign";
                case PlaceBuildingCommand _: return "place";
                case ToggleGateCommand _: return "toggleGate";
                case GarrisonCommand _: return "garrison";
                case TrainUnitCommand _: return "train";
                case ResearchCommand _: return "research";
                case CraftCommand _: return "craft";
                case RetrainUnitCommand _: return "retrain";
                case StanceCommand _: return "stance";
                case FormationCommand _: return "formation";
                case ToggleWeaponCommand _: return "toggleWeapon";
                case CancelQueueCommand _: return "cancelQueue";
                case UpgradeBuildingCommand _: return "upgrade";
                case SellLootCommand _: return "sellLoot";
                case ChooseHeroSkillCommand _: return "chooseSkill";
                case UseAbilityCommand _: return "useAbility";
                case ReviveHeroCommand _: return "reviveHero";
                case HeroAbilityCommand _: return "heroAbility";
                case RallyCommand _: return "rally";
                case CrewCommand _: return "crew";
                case MountCommand _: return "mount";
                case DismountCommand _: return "dismount";
                case EmbarkCommand _: return "embark";
                case DisembarkCommand _: return "disembark";
                case TransferCommand _: return "transfer";
                default: return "unknown";
            }
        }

        /// <summary>
        /// Writes the ints using the specified writer
        /// </summary>
        /// <param name="writer">The writer</param>
        /// <param name="name">The name</param>
        /// <param name="values">The values</param>
        private static void WriteInts(JsonWriter writer, string name, int[] values)
        {
            writer.WriteStartArray(name);
            if (values != null)
            {
                for (int i = 0; i < values.Length; i++)
                {
                    writer.WriteNumberValue(values[i]);
                }
            }

            writer.WriteEndArray();
        }

        /// <summary>
        /// Writes the vector using the specified writer
        /// </summary>
        /// <param name="writer">The writer</param>
        /// <param name="value">The value</param>
        private static void WriteVector(JsonWriter writer, Vector2 value)
        {
            writer.WriteNumber("x", value.X);
            writer.WriteNumber("y", value.Y);
        }

        /// <summary>
        /// Reads the commands using the specified array
        /// </summary>
        /// <param name="array">The array</param>
        /// <param name="output">The output</param>
        private static void ReadCommands(JsonElement array, List<SimCommand> output)
        {
            foreach (JsonElement item in array.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                SimCommand command = ReadCommand(item);
                if (command != null)
                {
                    output.Add(command);
                }
            }
        }

        /// <summary>
        /// Reads the command using the specified item
        /// </summary>
        /// <param name="item">The item</param>
        /// <returns>The command</returns>
        private static SimCommand ReadCommand(JsonElement item)
        {
            SimCommand command;
            switch (ReadString(item, "kind"))
            {
                case "move":
                    command = new MoveCommand
                    {
                        UnitIds = ReadInts(item, "u"),
                        Destination = ReadVector(item),
                        AttackMove = ReadBool(item, "attack", false),
                        Formation = (Formation) ReadInt(item, "formation", 0),
                        Queue = ReadBool(item, "queue", false),
                        Facing = new Vector2(ReadFloat(item, "fx", 0f), ReadFloat(item, "fy", 0f))
                    };
                    break;
                case "patrol":
                    command = new PatrolCommand { UnitIds = ReadInts(item, "u"), Destination = ReadVector(item) };
                    break;
                case "attack":
                    command = new AttackCommand { UnitIds = ReadInts(item, "u"), TargetId = ReadInt(item, "target", -1) };
                    break;
                case "stop":
                    command = new StopCommand { UnitIds = ReadInts(item, "u") };
                    break;
                case "gather":
                    command = new GatherCommand { UnitIds = ReadInts(item, "u"), NodeId = ReadInt(item, "node", -1) };
                    break;
                case "build":
                    command = new BuildCommand { UnitIds = ReadInts(item, "u"), BuildingId = ReadInt(item, "building", -1) };
                    break;
                case "repair":
                    command = new RepairCommand { UnitIds = ReadInts(item, "u"), BuildingId = ReadInt(item, "building", -1) };
                    break;
                case "hunt":
                    command = new HuntCommand { UnitIds = ReadInts(item, "u"), NodeId = ReadInt(item, "node", -1) };
                    break;
                case "salvage":
                    command = new SalvageCommand { UnitIds = ReadInts(item, "u"), CorpseId = ReadInt(item, "corpse", -1) };
                    break;
                case "assign":
                    command = new AssignWorkerCommand { UnitIds = ReadInts(item, "u"), BuildingId = ReadInt(item, "building", -1) };
                    break;
                case "place":
                    command = new PlaceBuildingCommand { DefId = ReadString(item, "def"), Col = ReadInt(item, "col", 0), Row = ReadInt(item, "row", 0) };
                    break;
                case "toggleGate":
                    command = new ToggleGateCommand { BuildingId = ReadInt(item, "building", -1) };
                    break;
                case "garrison":
                    command = new GarrisonCommand
                    {
                        BuildingId = ReadInt(item, "building", -1),
                        UnitIds = ReadInts(item, "u"),
                        Ungarrison = ReadBool(item, "ungarrison", false)
                    };
                    break;
                case "train":
                    Loadout? loadout = null;
                    if (ReadBool(item, "hasLoadout", false))
                    {
                        loadout = new Loadout(ReadString(item, "primary"), ReadString(item, "secondary"), ReadString(item, "shield"));
                    }

                    command = new TrainUnitCommand { BuildingId = ReadInt(item, "building", -1), UnitDefId = ReadString(item, "def"), Loadout = loadout };
                    break;
                case "research":
                    command = new ResearchCommand { BuildingId = ReadInt(item, "building", -1), TechId = ReadString(item, "tech") };
                    break;
                case "craft":
                    command = new CraftCommand { BuildingId = ReadInt(item, "building", -1), EquipmentId = ReadString(item, "equipment") };
                    break;
                case "retrain":
                    command = new RetrainUnitCommand
                    {
                        BuildingId = ReadInt(item, "building", -1),
                        UnitIds = ReadInts(item, "u"),
                        UnitDefId = ReadString(item, "def"),
                        Loadout = new Loadout(ReadString(item, "primary"), ReadString(item, "secondary"), ReadString(item, "shield"))
                    };
                    break;
                case "stance":
                    command = new StanceCommand { UnitIds = ReadInts(item, "u"), Stance = (Stance) ReadInt(item, "stance", 0) };
                    break;
                case "formation":
                    command = new FormationCommand { UnitIds = ReadInts(item, "u"), Formation = (Formation) ReadInt(item, "formation", 0) };
                    break;
                case "toggleWeapon":
                    command = new ToggleWeaponCommand { UnitIds = ReadInts(item, "u") };
                    break;
                case "cancelQueue":
                    command = new CancelQueueCommand { BuildingId = ReadInt(item, "building", -1), QueueIndex = ReadInt(item, "index", 0) };
                    break;
                case "upgrade":
                    command = new UpgradeBuildingCommand { BuildingId = ReadInt(item, "building", -1) };
                    break;
                case "sellLoot":
                    command = new SellLootCommand { EquipmentId = ReadString(item, "equipment"), Amount = ReadInt(item, "amount", 1) };
                    break;
                case "chooseSkill":
                    command = new ChooseHeroSkillCommand { UnitId = ReadInt(item, "unit", -1), SkillId = ReadString(item, "skill") };
                    break;
                case "useAbility":
                    command = new UseAbilityCommand { UnitId = ReadInt(item, "unit", -1) };
                    break;
                case "reviveHero":
                    command = new ReviveHeroCommand { UnitDefId = ReadString(item, "def") };
                    break;
                case "heroAbility":
                    command = new HeroAbilityCommand { UnitId = ReadInt(item, "unit", -1) };
                    break;
                case "rally":
                    command = new RallyCommand { BuildingId = ReadInt(item, "building", -1), Destination = ReadVector(item) };
                    break;
                case "crew":
                    command = new CrewCommand { UnitIds = ReadInts(item, "u"), TargetId = ReadInt(item, "target", -1) };
                    break;
                case "mount":
                    command = new MountCommand { UnitIds = ReadInts(item, "u"), TargetId = ReadInt(item, "target", -1) };
                    break;
                case "dismount":
                    command = new DismountCommand { UnitIds = ReadInts(item, "u") };
                    break;
                case "embark":
                    command = new EmbarkCommand { UnitIds = ReadInts(item, "u"), TargetId = ReadInt(item, "target", -1) };
                    break;
                case "disembark":
                    command = new DisembarkCommand { UnitIds = ReadInts(item, "u") };
                    break;
                case "transfer":
                    command = new TransferCommand
                    {
                        TargetPlayerId = ReadInt(item, "targetPlayer", -1),
                        Gold = ReadInt(item, "gold", 0),
                        Wood = ReadInt(item, "wood", 0),
                        Food = ReadInt(item, "food", 0)
                    };
                    break;
                default:
                    return null;
            }

            command.PlayerId = ReadInt(item, "p", 0);
            return command;
        }

        /// <summary>
        /// Reads the ints using the specified item
        /// </summary>
        /// <param name="item">The item</param>
        /// <param name="name">The name</param>
        /// <returns>The int array</returns>
        private static int[] ReadInts(JsonElement item, string name)
        {
            if (!item.TryGetProperty(name, out JsonElement array) || array.ValueKind != JsonValueKind.Array)
            {
                return Array.Empty<int>();
            }

            List<int> values = new List<int>();
            foreach (JsonElement value in array.EnumerateArray())
            {
                if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number))
                {
                    values.Add(number);
                }
            }

            return values.Count == 0 ? Array.Empty<int>() : values.ToArray();
        }

        /// <summary>
        /// Reads the vector using the specified item
        /// </summary>
        /// <param name="item">The item</param>
        /// <returns>The vector</returns>
        private static Vector2 ReadVector(JsonElement item)
        {
            return new Vector2(ReadFloat(item, "x", 0f), ReadFloat(item, "y", 0f));
        }

        /// <summary>
        /// Tries the parse object using the specified payload
        /// </summary>
        /// <param name="payload">The payload</param>
        /// <param name="document">The document</param>
        /// <returns>The bool</returns>
        private static bool TryParseObject(string payload, out JsonDocument document)
        {
            document = null;
            if (string.IsNullOrWhiteSpace(payload))
            {
                return false;
            }

            try
            {
                document = JsonDocument.Parse(payload);
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    document.Dispose();
                    document = null;
                    return false;
                }

                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        /// <summary>
        /// Reads the string using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <param name="name">The name</param>
        /// <returns>The string</returns>
        private static string ReadString(JsonElement element, string name)
        {
            if (element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String)
            {
                return value.GetString() ?? string.Empty;
            }

            return string.Empty;
        }

        /// <summary>
        /// Reads the int using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <param name="name">The name</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The fallback</returns>
        private static int ReadInt(JsonElement element, string name, int fallback)
        {
            if (element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int result))
            {
                return result;
            }

            return fallback;
        }

        /// <summary>
        /// Reads the float using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <param name="name">The name</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The fallback</returns>
        private static float ReadFloat(JsonElement element, string name, float fallback)
        {
            if (element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Number && value.TryGetSingle(out float result))
            {
                return result;
            }

            return fallback;
        }

        /// <summary>
        /// Reads the bool using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <param name="name">The name</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The fallback</returns>
        private static bool ReadBool(JsonElement element, string name, bool fallback)
        {
            if (element.TryGetProperty(name, out JsonElement value) &&
                (value.ValueKind == JsonValueKind.True || value.ValueKind == JsonValueKind.False))
            {
                return value.GetBoolean();
            }

            return fallback;
        }

        /// <summary>
        /// Writes the write
        /// </summary>
        /// <param name="write">The write</param>
        /// <returns>The string</returns>
        private static string Write(Action<JsonWriter> write)
        {
            using MemoryStream stream = new MemoryStream();
            using (JsonWriter writer = new JsonWriter(stream))
            {
                writer.WriteStartObject();
                write(writer);
                writer.WriteEndObject();
            }

            return Encoding.UTF8.GetString(stream.ToArray());
        }

        /// <summary>Formats a diagnostic address string (kept invariant for network UI).</summary>
        public static string FormatAddress(Uri uri)
        {
            return uri == null ? string.Empty : uri.ToString().TrimEnd('/');
        }

        /// <summary>Formats an invariant number for UI labels.</summary>
        public static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
