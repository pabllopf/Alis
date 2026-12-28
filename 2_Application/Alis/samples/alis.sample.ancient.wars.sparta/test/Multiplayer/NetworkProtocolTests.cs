//  --------------------------------------------------------------------------
//  File:NetworkProtocolTests.cs
//  Alis Sample RTS - AOT-safe multiplayer protocol codec and command coverage
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Numerics;
using Alis.Extension.Network.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Multiplayer
{
    /// <summary>Roundtrips every multiplayer DTO and simulation command through the JSON codec.</summary>
    public class NetworkProtocolTests
    {
        /// <summary>Room, session, error, chat, action and match DTOs survive encoding and malformed input is rejected.</summary>
        [Fact]
        public void ShouldRoundtripLobbyAndMatchMessages()
        {
            LobbyJoinRequest join = new LobbyJoinRequest { SessionId = "s-1", PlayerName = "Alice \"A\"", FactionIndex = 2 };
            Assert.True(NetworkProtocol.TryDecodeJoinRequest(NetworkProtocol.EncodeJoinRequest(join), out LobbyJoinRequest join2));
            Assert.Equal("s-1", join2.SessionId);
            Assert.Equal("Alice \"A\"", join2.PlayerName);
            Assert.Equal(2, join2.FactionIndex);
            Assert.Equal(-1, DecodeRequest(NetworkProtocol.EncodeJoinRequest(null)).FactionIndex);
            Assert.False(NetworkProtocol.TryDecodeJoinRequest(null, out _));
            Assert.False(NetworkProtocol.TryDecodeJoinRequest(" ", out _));
            Assert.False(NetworkProtocol.TryDecodeJoinRequest("[]", out _));
            Assert.False(NetworkProtocol.TryDecodeJoinRequest("{bad", out _));

            LobbyRoomState room = new LobbyRoomState
            {
                SessionId = "s-1",
                GameName = "Room",
                MapIndex = 3,
                HostId = "p0",
                Started = true
            };
            room.Players.Add(new LobbyPlayer { Id = "p0", Name = "Host", FactionIndex = 1, ColourIndex = 2, Team = 3, IsHuman = true, IsHost = true, Ready = true });
            room.Players.Add(new LobbyPlayer { Name = "AI 1", IsAi = true, Team = 2, Ready = true });
            Assert.True(NetworkProtocol.TryDecodeRoomState(NetworkProtocol.EncodeRoomState(room), out LobbyRoomState room2));
            Assert.Equal("s-1", room2.SessionId);
            Assert.Equal("Room", room2.GameName);
            Assert.Equal(3, room2.MapIndex);
            Assert.Equal("p0", room2.HostId);
            Assert.True(room2.Started);
            Assert.Equal(2, room2.Players.Count);
            Assert.Equal(2, room2.Players[0].ColourIndex);
            Assert.Equal(3, room2.Players[0].Team);
            Assert.True(room2.Players[1].IsAi);
            RoomDefaults(NetworkProtocol.EncodeRoomState(null));
            Assert.False(NetworkProtocol.TryDecodeRoomState("{} []", out _));
            const string sparseRoom = "{\"players\":[null,1,{\"name\":\"Sparse\"}]}";
            Assert.True(NetworkProtocol.TryDecodeRoomState(sparseRoom, out LobbyRoomState sparse));
            Assert.Equal(1, sparse.Players.Count);
            Assert.Equal("Sparse", sparse.Players[0].Name);
            Assert.Equal(1, sparse.Players[0].Team);

            LobbySessionInfo info = new LobbySessionInfo
            {
                Id = "s-1", Name = "Lobby", MapIndex = 2, Players = 3, MaxPlayers = 4, Host = "Host",
                Address = "ws://127.0.0.1:47624", CanJoin = false
            };
            Assert.True(NetworkProtocol.TryDecodeSessionInfo(NetworkProtocol.EncodeSessionInfo(info), out LobbySessionInfo info2));
            Assert.Equal("s-1", info2.Id);
            Assert.Equal("ws://127.0.0.1:47624", info2.Address);
            Assert.False(info2.CanJoin);
            Assert.True(NetworkProtocol.TryDecodeSessionInfo(NetworkProtocol.EncodeSessionInfo(null), out LobbySessionInfo emptyInfo));
            Assert.Equal(0, emptyInfo.Players);
            Assert.True(emptyInfo.CanJoin);
            Assert.True(NetworkProtocol.TryDecodeSessionInfo("{\"id\":\"only\"}", out LobbySessionInfo shallowInfo));
            Assert.Equal("only", shallowInfo.Id);
            Assert.False(NetworkProtocol.TryDecodeSessionInfo("nope", out _));

            LobbyPlayerAction action = new LobbyPlayerAction { PlayerId = "p1", Kind = "ready", Delta = -1, Value = true };
            Assert.True(NetworkProtocol.TryDecodePlayerAction(NetworkProtocol.EncodePlayerAction(action), out LobbyPlayerAction action2));
            Assert.Equal("p1", action2.PlayerId);
            Assert.Equal("ready", action2.Kind);
            Assert.Equal(-1, action2.Delta);
            Assert.True(action2.Value);
            Assert.False(NetworkProtocol.TryDecodePlayerAction(NetworkProtocol.EncodePlayerAction(new LobbyPlayerAction()), out _));
            Assert.False(NetworkProtocol.TryDecodePlayerAction("bad", out _));

            LobbyChatMessage lobbyChat = new LobbyChatMessage { SenderId = "p1", SenderName = "Alice", Text = "Hello", IsSystem = true };
            Assert.True(NetworkProtocol.TryDecodeLobbyChat(NetworkProtocol.EncodeLobbyChat(lobbyChat), out LobbyChatMessage lobbyChat2));
            Assert.Equal("Hello", lobbyChat2.Text);
            Assert.True(lobbyChat2.IsSystem);
            Assert.False(NetworkProtocol.TryDecodeLobbyChat(NetworkProtocol.EncodeLobbyChat(new LobbyChatMessage { Text = "" }), out _));
            Assert.False(NetworkProtocol.TryDecodeLobbyChat("", out _));

            string error = NetworkProtocol.EncodeError("mp.room_full");
            Assert.True(NetworkProtocol.TryDecodeError(error, out string code));
            Assert.Equal("mp.room_full", code);
            Assert.False(NetworkProtocol.TryDecodeError(NetworkProtocol.EncodeError(""), out _));
            Assert.False(NetworkProtocol.TryDecodeError("[]", out _));

            NetworkMatchConfig config = new NetworkMatchConfig
            {
                SessionId = "s-1",
                GameName = "Battle",
                MapIndex = 1,
                Difficulty = "hard"
            };
            config.Players.Add(new NetworkMatchPlayer { OwnerId = 0, PlayerId = "p0", Name = "Host", FactionIndex = 0, FactionId = "lacedaemonians", ColourIndex = 0, Team = 1, IsHuman = true, IsHost = true });
            config.Players.Add(new NetworkMatchPlayer { OwnerId = 1, PlayerId = "", Name = "AI 1", FactionIndex = 2, FactionId = "egyptians", ColourIndex = 2, Team = 2, IsAi = true });
            Assert.True(NetworkProtocol.TryDecodeMatchConfig(NetworkProtocol.EncodeMatchConfig(config), out NetworkMatchConfig config2));
            Assert.Equal("Battle", config2.GameName);
            Assert.Equal(2, config2.Players.Count);
            Assert.NotNull(config2.FindByPlayerId("p0"));
            Assert.Null(config2.FindByPlayerId(""));
            Assert.Null(config2.FindByPlayerId("missing"));
            Assert.Equal("egyptians", config2.FindByOwnerId(1).FactionId);
            Assert.Null(config2.FindByOwnerId(9));
            Assert.True(NetworkProtocol.TryDecodeMatchConfig("{\"players\":[{\"owner\":0}]}", out NetworkMatchConfig defaults));
            Assert.Equal("normal", defaults.Difficulty);
            Assert.False(NetworkProtocol.TryDecodeMatchConfig(NetworkProtocol.EncodeMatchConfig(null), out _));
            Assert.False(NetworkProtocol.TryDecodeMatchConfig("{\"players\":[]}", out _));
            Assert.False(NetworkProtocol.TryDecodeMatchConfig("junk", out _));

            Assert.True(NetworkProtocol.TryDecodeChat(NetworkProtocol.EncodeChat(new NetworkChatMessage
            {
                SenderId = "p1", SenderOwnerId = 2, SenderName = "Bob", Text = "Attack", AlliesOnly = true
            }), out NetworkChatMessage matchChat));
            Assert.Equal(2, matchChat.SenderOwnerId);
            Assert.Equal("Attack", matchChat.Text);
            Assert.True(matchChat.AlliesOnly);
            Assert.False(NetworkProtocol.TryDecodeChat(NetworkProtocol.EncodeChat(new NetworkChatMessage()), out _));
            Assert.False(NetworkProtocol.TryDecodeChat("invalid", out _));
            Assert.Equal(string.Empty, NetworkProtocol.FormatAddress(null));
            Assert.Equal("ws://127.0.0.1:47624", NetworkProtocol.FormatAddress(new System.Uri("ws://127.0.0.1:47624/")));
            Assert.True(NetworkProtocol.TryDecodeSessionInfo(NetworkProtocol.EncodeSessionInfo(new LobbySessionInfo()), out LobbySessionInfo blank));
            Assert.Equal(string.Empty, blank.Id);
            Assert.Equal("4", NetworkProtocol.Number(4));
        }

        /// <summary>The ALIS network serializer roundtrips a JSON payload inside a generic payload message.</summary>
        [Fact]
        public void ShouldRoundtripPayloadMessageThroughNetworkSerializer()
        {
            string encoded = NetworkProtocol.EncodeSessionInfo(new LobbySessionInfo
            {
                Id = "session-1", Name = "Room", MapIndex = 3, Players = 2, MaxPlayers = 4, Host = "Host", Address = "ws://127.0.0.1:47624", CanJoin = false
            });
            NetworkSerializer serializer = new NetworkSerializer();
            string json = serializer.Serialize(new NetworkPayloadMessage(encoded));
            NetworkPayloadMessage decoded = serializer.Deserialize<NetworkPayloadMessage>(json);
            Assert.Equal(encoded, decoded.Payload);
            Assert.True(NetworkProtocol.TryDecodeSessionInfo(decoded.Payload, out LobbySessionInfo info));
            Assert.Equal("session-1", info.Id);
            Assert.Equal("Room", info.Name);
            Assert.Equal(4, info.MaxPlayers);
        }

        /// <summary>Every simulation command subtype roundtrips with its payload fields and owner.</summary>
        [Fact]
        public void ShouldRoundtripEverySimulationCommand()
        {
            List<SimCommand> commands = new List<SimCommand>
            {
                new MoveCommand { PlayerId = 1, UnitIds = new[] { 2, 3 }, Destination = new Vector2(4.5f, 6.25f), AttackMove = true, Formation = Formation.Column, Facing = new Vector2(0.6f, 0.8f), Queue = true },
                new PatrolCommand { PlayerId = 1, UnitIds = new[] { 4 }, Destination = new Vector2(1f, 2f) },
                new AttackCommand { PlayerId = 1, UnitIds = new[] { 5 }, TargetId = 6 },
                new StopCommand { PlayerId = 1, UnitIds = new[] { 7 } },
                new GatherCommand { PlayerId = 1, UnitIds = new[] { 8 }, NodeId = 9 },
                new BuildCommand { PlayerId = 1, UnitIds = new[] { 10 }, BuildingId = 11 },
                new RepairCommand { PlayerId = 1, UnitIds = new[] { 12 }, BuildingId = 13 },
                new HuntCommand { PlayerId = 1, UnitIds = new[] { 14 }, NodeId = 15 },
                new SalvageCommand { PlayerId = 1, UnitIds = new[] { 16 }, CorpseId = 17 },
                new AssignWorkerCommand { PlayerId = 1, UnitIds = new[] { 18 }, BuildingId = 19 },
                new PlaceBuildingCommand { PlayerId = 1, DefId = "farm", Col = 20, Row = 21 },
                new TrainUnitCommand { PlayerId = 1, BuildingId = 22, UnitDefId = "hoplite", Loadout = new Loadout("long_spear", "short_bow", "aspis") },
                new TrainUnitCommand { PlayerId = 1, BuildingId = 23, UnitDefId = "psiloi", Loadout = null },
                new ResearchCommand { PlayerId = 1, BuildingId = 24, TechId = "bronze" },
                new CraftCommand { PlayerId = 1, BuildingId = 25, EquipmentId = "aspis" },
                new RetrainUnitCommand { PlayerId = 1, BuildingId = 26, UnitIds = new[] { 27 }, UnitDefId = "hoplite", Loadout = new Loadout("war_axe", string.Empty, "aspis") },
                new StanceCommand { PlayerId = 1, UnitIds = new[] { 27 }, Stance = Stance.Defensive },
                new FormationCommand { PlayerId = 1, UnitIds = new[] { 28 }, Formation = Formation.Free },
                new ToggleWeaponCommand { PlayerId = 1, UnitIds = new[] { 29 } },
                new CancelQueueCommand { PlayerId = 1, BuildingId = 30, QueueIndex = 2 },
                new UpgradeBuildingCommand { PlayerId = 1, BuildingId = 31 },
                new SellLootCommand { PlayerId = 1, EquipmentId = "pelta", Amount = 5 },
                new ChooseHeroSkillCommand { PlayerId = 1, UnitId = 32, SkillId = "strength" },
                new UseAbilityCommand { PlayerId = 1, UnitId = 33 },
                new ReviveHeroCommand { PlayerId = 1, UnitDefId = "leonidas" },
                new HeroAbilityCommand { PlayerId = 1, UnitId = 34 },
                new RallyCommand { PlayerId = 1, BuildingId = 35, Destination = new Vector2(9.5f, 3.5f) },
                new CrewCommand { PlayerId = 1, UnitIds = new[] { 36 }, TargetId = 37 },
                new MountCommand { PlayerId = 1, UnitIds = new[] { 38 }, TargetId = 39 },
                new DismountCommand { PlayerId = 1, UnitIds = new[] { 40 } },
                new EmbarkCommand { PlayerId = 1, UnitIds = new[] { 41 }, TargetId = 42 },
                new DisembarkCommand { PlayerId = 1, UnitIds = new[] { 43 } },
                new TransferCommand { PlayerId = 1, TargetPlayerId = 2, Gold = 10, Wood = 20, Food = 30 },
                new ToggleGateCommand { PlayerId = 1, BuildingId = 44 },
                new GarrisonCommand { PlayerId = 1, BuildingId = 45, UnitIds = new[] { 46, 47 }, Ungarrison = false },
                new GarrisonCommand { PlayerId = 1, BuildingId = 45, Ungarrison = true }
            };

            string payload = NetworkProtocol.EncodeTurn(42, commands);
            Assert.True(NetworkProtocol.TryDecodeTurn(payload, out NetworkGameTurn turn));
            Assert.Equal(42, turn.Tick);
            Assert.Equal(commands.Count, turn.Commands.Count);
            for (int i = 0; i < commands.Count; i++)
            {
                Assert.Equal(commands[i].GetType(), turn.Commands[i].GetType());
                Assert.Equal(commands[i].PlayerId, turn.Commands[i].PlayerId);
            }

            MoveCommand move = Assert.IsType<MoveCommand>(turn.Commands[0]);
            Assert.Equal(new[] { 2, 3 }, move.UnitIds);
            Assert.Equal(new Vector2(4.5f, 6.25f), move.Destination);
            Assert.True(move.AttackMove);
            Assert.Equal(Formation.Column, move.Formation);
            Assert.Equal(new Vector2(0.6f, 0.8f), move.Facing);
            Assert.True(move.Queue);
            PatrolCommand patrol = Assert.IsType<PatrolCommand>(turn.Commands[1]);
            Assert.Equal(new Vector2(1f, 2f), patrol.Destination);
            AttackCommand attack = Assert.IsType<AttackCommand>(turn.Commands[2]);
            Assert.Equal(6, attack.TargetId);
            GatherCommand gather = Assert.IsType<GatherCommand>(turn.Commands[4]);
            Assert.Equal(9, gather.NodeId);
            HuntCommand hunt = Assert.IsType<HuntCommand>(turn.Commands[7]);
            Assert.Equal(15, hunt.NodeId);
            SalvageCommand salvage = Assert.IsType<SalvageCommand>(turn.Commands[8]);
            Assert.Equal(17, salvage.CorpseId);
            AssignWorkerCommand assign = Assert.IsType<AssignWorkerCommand>(turn.Commands[9]);
            Assert.Equal(19, assign.BuildingId);
            PlaceBuildingCommand place = Assert.IsType<PlaceBuildingCommand>(turn.Commands[10]);
            Assert.Equal("farm", place.DefId);
            Assert.Equal(20, place.Col);
            Assert.Equal(21, place.Row);
            TrainUnitCommand train = Assert.IsType<TrainUnitCommand>(turn.Commands[11]);
            Assert.True(train.Loadout.HasValue);
            Assert.Equal("long_spear", train.Loadout.Value.Primary);
            Assert.Equal("short_bow", train.Loadout.Value.Secondary);
            Assert.Equal("aspis", train.Loadout.Value.Shield);
            TrainUnitCommand plainTrain = Assert.IsType<TrainUnitCommand>(turn.Commands[12]);
            Assert.False(plainTrain.Loadout.HasValue);
            ResearchCommand research = Assert.IsType<ResearchCommand>(turn.Commands[13]);
            Assert.Equal("bronze", research.TechId);
            CraftCommand craft = Assert.IsType<CraftCommand>(turn.Commands[14]);
            Assert.Equal("aspis", craft.EquipmentId);
            RetrainUnitCommand retrain = Assert.IsType<RetrainUnitCommand>(turn.Commands[15]);
            Assert.Equal(26, retrain.BuildingId);
            Assert.Equal(new[] { 27 }, retrain.UnitIds);
            Assert.Equal("hoplite", retrain.UnitDefId);
            Assert.Equal("war_axe", retrain.Loadout.Primary);
            Assert.Equal(string.Empty, retrain.Loadout.Secondary);
            Assert.Equal("aspis", retrain.Loadout.Shield);
            StanceCommand stance = Assert.IsType<StanceCommand>(turn.Commands[16]);
            Assert.Equal(Stance.Defensive, stance.Stance);
            FormationCommand formation = Assert.IsType<FormationCommand>(turn.Commands[17]);
            Assert.Equal(Formation.Free, formation.Formation);
            CancelQueueCommand cancel = Assert.IsType<CancelQueueCommand>(turn.Commands[19]);
            Assert.Equal(2, cancel.QueueIndex);
            SellLootCommand sell = Assert.IsType<SellLootCommand>(turn.Commands[21]);
            Assert.Equal(5, sell.Amount);
            ChooseHeroSkillCommand skill = Assert.IsType<ChooseHeroSkillCommand>(turn.Commands[22]);
            Assert.Equal("strength", skill.SkillId);
            ReviveHeroCommand revive = Assert.IsType<ReviveHeroCommand>(turn.Commands[24]);
            Assert.Equal("leonidas", revive.UnitDefId);
            RallyCommand rally = Assert.IsType<RallyCommand>(turn.Commands[26]);
            Assert.Equal(new Vector2(9.5f, 3.5f), rally.Destination);
            CrewCommand crew = Assert.IsType<CrewCommand>(turn.Commands[27]);
            Assert.Equal(37, crew.TargetId);
            MountCommand mount = Assert.IsType<MountCommand>(turn.Commands[28]);
            Assert.Equal(39, mount.TargetId);
            EmbarkCommand embark = Assert.IsType<EmbarkCommand>(turn.Commands[30]);
            Assert.Equal(42, embark.TargetId);
            TransferCommand transfer = Assert.IsType<TransferCommand>(turn.Commands[32]);
            Assert.Equal(2, transfer.TargetPlayerId);
            Assert.Equal(10, transfer.Gold);
            Assert.Equal(20, transfer.Wood);
            Assert.Equal(30, transfer.Food);
            Assert.IsType<AttackCommand>(turn.Commands[2]);
            Assert.IsType<StopCommand>(turn.Commands[3]);
            Assert.IsType<BuildCommand>(turn.Commands[5]);
            Assert.IsType<RepairCommand>(turn.Commands[6]);
            Assert.IsType<ToggleWeaponCommand>(turn.Commands[18]);
            Assert.IsType<UpgradeBuildingCommand>(turn.Commands[20]);
            Assert.IsType<UseAbilityCommand>(turn.Commands[23]);
            Assert.IsType<HeroAbilityCommand>(turn.Commands[25]);
            Assert.IsType<DismountCommand>(turn.Commands[29]);
            Assert.IsType<DisembarkCommand>(turn.Commands[31]);
            ToggleGateCommand toggleGate = Assert.IsType<ToggleGateCommand>(turn.Commands[33]);
            Assert.Equal(44, toggleGate.BuildingId);
            GarrisonCommand garrison = Assert.IsType<GarrisonCommand>(turn.Commands[34]);
            Assert.Equal(45, garrison.BuildingId);
            Assert.Equal(new[] { 46, 47 }, garrison.UnitIds);
            Assert.False(garrison.Ungarrison);
            GarrisonCommand release = Assert.IsType<GarrisonCommand>(turn.Commands[35]);
            Assert.True(release.Ungarrison);
            Assert.Empty(release.UnitIds ?? Array.Empty<int>());
        }

        /// <summary>Unknown, missing and malformed turn payloads are ignored without throwing.</summary>
        [Fact]
        public void ShouldIgnoreMalformedAndUnknownTurnData()
        {
            Assert.False(NetworkProtocol.TryDecodeTurn(null, out _));
            Assert.False(NetworkProtocol.TryDecodeTurn("not json", out _));
            Assert.False(NetworkProtocol.TryDecodeTurn("{\"commands\":[]}", out _));
            Assert.False(NetworkProtocol.TryDecodeTurn(NetworkProtocol.EncodeTurn(-1, new List<SimCommand>()), out _));
            Assert.True(NetworkProtocol.TryDecodeTurn("{\"tick\":3,\"commands\":[null,5,{\"kind\":\"mystery\"},{\"kind\":\"stop\",\"u\":[1,2]}]}", out NetworkGameTurn turn));
            Assert.Equal(3, turn.Tick);
            StopCommand stop = Assert.IsType<StopCommand>(turn.Commands[0]);
            Assert.Equal(new[] { 1, 2 }, stop.UnitIds);
            Assert.True(NetworkProtocol.TryDecodeTurn("{\"tick\":0,\"commands\":[{\"kind\":\"move\",\"u\":[\"bad\",4],\"x\":\"bad\",\"y\":2.5}]}", out NetworkGameTurn fallback));
            MoveCommand move = Assert.IsType<MoveCommand>(fallback.Commands[0]);
            Assert.Equal(new[] { 4 }, move.UnitIds);
            Assert.Equal(2.5f, move.Destination.Y);
            Assert.Equal(0f, move.Destination.X);
            Assert.Equal(Vector2.Zero, move.Facing);
            Assert.True(NetworkProtocol.TryDecodeTurn("{\"tick\":0,\"commands\":{}}", out NetworkGameTurn noArray));
            Assert.Empty(noArray.Commands);
            string nullCommandTurn = NetworkProtocol.EncodeTurn(0, new SimCommand[] { null, new StopCommand { UnitIds = null } });
            Assert.True(NetworkProtocol.TryDecodeTurn(nullCommandTurn, out NetworkGameTurn nullTurn));
            Assert.Single(nullTurn.Commands);
            Assert.Empty(Assert.IsType<StopCommand>(nullTurn.Commands[0]).UnitIds);
            Assert.True(NetworkProtocol.TryDecodeTurn(NetworkProtocol.EncodeTurn(0, null), out NetworkGameTurn nullList));
            Assert.Empty(nullList.Commands);
        }

        /// <summary>
        /// Decodes the request using the specified payload
        /// </summary>
        /// <param name="payload">The payload</param>
        /// <returns>The request</returns>
        private static LobbyJoinRequest DecodeRequest(string payload)
        {
            Assert.True(NetworkProtocol.TryDecodeJoinRequest(payload, out LobbyJoinRequest request));
            return request;
        }

        /// <summary>
        /// Rooms the defaults using the specified payload
        /// </summary>
        /// <param name="payload">The payload</param>
        private static void RoomDefaults(string payload)
        {
            Assert.True(NetworkProtocol.TryDecodeRoomState(payload, out LobbyRoomState state));
            Assert.Equal(0, state.MapIndex);
            Assert.False(state.Started);
            Assert.Empty(state.Players);
        }
    }
}
