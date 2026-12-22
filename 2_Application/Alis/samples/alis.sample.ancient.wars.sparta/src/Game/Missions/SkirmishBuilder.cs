//  --------------------------------------------------------------------------
//  File:SkirmishBuilder.cs
//  Alis Sample RTS - configurable skirmish mission generator (up to 8 players)
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Missions
{
    /// <summary>Participant seat passed to <see cref="SkirmishBuilder.BuildMultiplayer" />.</summary>
    public sealed class SkirmishSeat
    {
        /// <summary>Simulation owner id (0 to seat count minus one).</summary>
        public int OwnerId { get; set; }
        /// <summary>Display name for human players (empty for AI uses the faction name).</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>Faction definition id.</summary>
        public string FactionId { get; set; } = string.Empty;
        /// <summary>Alliance team number; 0 means no allies.</summary>
        public int Team { get; set; }
        /// <summary>True for a human-controlled participant.</summary>
        public bool IsHuman { get; set; }
        /// <summary>True for an AI-controlled participant.</summary>
        public bool IsAi { get; set; }
    }

    /// <summary>Builds a validated custom battle mission on the fly from a map template.</summary>
    public static class SkirmishBuilder
    {
        /// <summary>Maximum number of players in a custom battle (one human plus seven opponent/open slots).</summary>
        public const int MaxPlayers = 8;

        /// <summary>Builds a skirmish mission definition.</summary>
        /// <param name="db">Validated game database.</param>
        /// <param name="templateMissionId">Mission id whose map and nodes are reused.</param>
        /// <param name="factionId">Human player faction id.</param>
        /// <param name="difficulty">easy, normal or hard.</param>
        /// <param name="opponents">Number of AI opponents (0-7).</param>
        /// <param name="openSlots">Number of open/closed player slots without AI (0 to remaining seats).</param>
        /// <returns>A mission definition ready for <c>SimWorld.Create</c>.</returns>
        public static MissionDef Build(GameDatabase db, string templateMissionId, string factionId, string difficulty,
            int opponents, int openSlots = 0)
        {
            return Build(db, templateMissionId, factionId, difficulty, opponents, openSlots, null);
        }

        /// <summary>Builds a skirmish mission definition with optional per-opponent faction choices.</summary>
        /// <param name="db">Validated game database.</param>
        /// <param name="templateMissionId">Mission id whose map and nodes are reused.</param>
        /// <param name="factionId">Human player faction id.</param>
        /// <param name="difficulty">easy, normal or hard.</param>
        /// <param name="opponents">Number of AI opponents (0-7).</param>
        /// <param name="openSlots">Number of open/closed player slots without AI.</param>
        /// <param name="opponentFactionIds">Optional faction id for each AI opponent, or null.</param>
        /// <param name="humanTeam">Human alliance team number (0 for free-for-all).</param>
        /// <param name="opponentTeams">Optional team number for each AI opponent.</param>
        /// <returns>A mission definition ready for <c>SimWorld.Create</c>.</returns>
        public static MissionDef Build(GameDatabase db, string templateMissionId, string factionId, string difficulty,
            int opponents, int openSlots, string[] opponentFactionIds, int humanTeam = 0, int[] opponentTeams = null)
        {
            if (db == null)
            {
                throw new ArgumentNullException(nameof(db));
            }

            MissionDef template = GameDatabase.LoadMission(string.IsNullOrEmpty(templateMissionId) ? MissionCatalog.DefaultId : templateMissionId);
            if (string.IsNullOrEmpty(templateMissionId) || !MissionCatalog.HasTemplate(templateMissionId))
            {
                template = GameDatabase.LoadMission(MissionCatalog.DefaultId);
            }

            if (!db.TryFaction(factionId, out FactionDef humanFaction))
            {
                humanFaction = db.Faction("lacedaemonians");
            }

            difficulty = difficulty == "easy" || difficulty == "hard" ? difficulty : "normal";
            opponents = Math.Clamp(opponents, 0, MaxPlayers - 1);
            openSlots = Math.Clamp(openSlots, 0, MaxPlayers - 1 - opponents);

            List<string> opponentFactions = new List<string>();
            for (int i = 0; i < opponents; i++)
            {
                if (opponentFactionIds != null && i < opponentFactionIds.Length &&
                    !string.IsNullOrEmpty(opponentFactionIds[i]) && db.TryFaction(opponentFactionIds[i], out FactionDef chosen))
                {
                    opponentFactions.Add(chosen.Id);
                    continue;
                }

                string first;
                string second;
                string third;
                switch (humanFaction.Id)
                {
                    case "lacedaemonians": first = "persians"; second = "egyptians"; third = "lacedaemonians"; break;
                    case "persians": first = "lacedaemonians"; second = "egyptians"; third = "persians"; break;
                    default: first = "persians"; second = "lacedaemonians"; third = "egyptians"; break;
                }

                string candidate = first;
                if (opponentFactions.Contains(first))
                {
                    if (!opponentFactions.Contains(second)) candidate = second;
                    else if (!opponentFactions.Contains(third)) candidate = third;
                }

                opponentFactions.Add(candidate);
            }

            MissionDef mission = new MissionDef
            {
                Id = "skirmish",
                Name = LocalizedText.FromKey("skirmish.name"),
                Briefing = LocalizedText.FromKey("skirmish.briefing"),
                Weather = template.Weather,
                WindX = template.WindX,
                WindY = template.WindY,
                Map = new MapDef
                {
                    Width = template.Map.Width,
                    Height = template.Map.Height,
                    TileSize = template.Map.TileSize,
                    ChunkSize = template.Map.ChunkSize,
                    MapId = template.Map.MapId,
                    Tiles = new List<string>(template.Map.Tiles)
                },
                Nodes = new List<NodeDef>()
            };
            foreach (NodeDef node in template.Nodes)
            {
                mission.Nodes.Add(new NodeDef { Kind = node.Kind, Col = node.Col, Row = node.Row, Amount = node.Amount });
            }

            int width = mission.Map.Width;
            int height = mission.Map.Height;
            List<string> tiles = mission.Map.Tiles;
            bool[,] used = new bool[width, height];
            foreach (NodeDef node in mission.Nodes)
            {
                if (node.Col >= 0 && node.Row >= 0 && node.Col < width && node.Row < height)
                {
                    used[node.Col, node.Row] = true;
                }
            }

            mission.Players.Add(new PlayerDef
            {
                Id = 0,
                Name = humanFaction.Name,
                Faction = humanFaction.Id,
                Human = true,
                Team = Math.Max(0, humanTeam),
                Gold = 180,
                Wood = 220,
                Food = 260
            });

            List<(int Col, int Row)> anchors = new List<(int, int)>
            {
                (2, 2), (width - 7, 2), (2, height - 7), (width - 7, height - 7),
                (2, height / 2 - 2), (width - 7, height / 2 - 2), (width / 2 - 2, 2), (width / 2 - 2, height - 7)
            };
            int humanCol = 2, humanRow = 2;
            if (!TryPlaceBase(tiles, width, height, used, anchors[0].Col, anchors[0].Row, out humanCol, out humanRow))
            {
                throw new InvalidOperationException("The map has no free 4x4 area for the player's main building.");
            }

            string humanMain = MainBuilding(humanFaction.Id);
            string humanBarracks = Barracks(humanFaction.Id);
            mission.InitialBuildings.Add(new StartBuildingDef { Def = humanMain, Owner = 0, Col = humanCol, Row = humanRow });
            int barracksCol = 0, barracksRow = 0;
            bool hasHumanBarracks = TryPlaceBuilding(tiles, width, height, mission.Nodes, used, humanCol, humanRow, 3, 3, 6, out barracksCol, out barracksRow) ||
                                    TryPlaceBuilding(tiles, width, height, mission.Nodes, used, humanCol, humanRow, 3, 3, 16, out barracksCol, out barracksRow);
            if (hasHumanBarracks)
            {
                mission.InitialBuildings.Add(new StartBuildingDef { Def = humanBarracks, Owner = 0, Col = barracksCol, Row = barracksRow });
            }

            List<(int Owner, int Col, int Row)> goldBases = new List<(int, int, int)>();
            goldBases.Add((0, humanCol, humanRow));
            List<(string Faction, int Owner, int MainCol, int MainRow)> fortifyBases = new List<(string, int, int, int)>();
            List<(string Faction, int Owner, int MainCol, int MainRow)> enemyUnitBases = new List<(string, int, int, int)>();
            for (int i = 0; i < opponents; i++)
            {
                int owner = i + 1;
                string enemyFactionId = opponentFactions[i];
                FactionDef enemyFaction = db.Faction(enemyFactionId);
                mission.Players.Add(new PlayerDef
                {
                    Id = owner,
                    Name = enemyFaction.Name,
                    Faction = enemyFactionId,
                    Human = false,
                    Team = opponentTeams != null && i < opponentTeams.Length ? Math.Max(0, opponentTeams[i]) : 0,
                    Gold = 320,
                    Wood = 320,
                    Food = 1600
                });

                int preferred = i % anchors.Count;
                int preferredIndex = (preferred + 1) % anchors.Count;
                int mainCol, mainRow;
                if (!TryPlaceBase(tiles, width, height, used, anchors[preferredIndex].Col,
                        anchors[preferredIndex].Row, out mainCol, out mainRow))
                {
                    throw new InvalidOperationException("The map has no free 4x4 area for an opponent base.");
                }

                string enemyMain = MainBuilding(enemyFactionId);
                mission.InitialBuildings.Add(new StartBuildingDef { Def = enemyMain, Owner = owner, Col = mainCol, Row = mainRow });
                int enemyBarracksCol = 0, enemyBarracksRow = 0;
                bool hasEnemyBarracks = TryPlaceBuilding(tiles, width, height, mission.Nodes, used, mainCol, mainRow, 3, 3, 6, out enemyBarracksCol, out enemyBarracksRow) ||
                                        TryPlaceBuilding(tiles, width, height, mission.Nodes, used, mainCol, mainRow, 3, 3, 16, out enemyBarracksCol, out enemyBarracksRow);
                if (hasEnemyBarracks)
                {
                    mission.InitialBuildings.Add(new StartBuildingDef { Def = Barracks(enemyFactionId), Owner = owner, Col = enemyBarracksCol, Row = enemyBarracksRow });
                }

                fortifyBases.Add((enemyFactionId, owner, mainCol, mainRow));
                enemyUnitBases.Add((enemyFactionId, owner, mainCol, mainRow));
                goldBases.Add((owner, mainCol, mainRow));
                mission.Ais.Add(CreateAiConfig(db, enemyFactionId, owner, difficulty, mainCol + 2.5f, mainRow + 6.5f, i));
            }

            for (int i = 0; i < fortifyBases.Count; i++)
            {
                (string faction, int owner, int mainCol, int mainRow) = fortifyBases[i];
                FortifyBase(mission, faction, owner, mainCol, mainRow, used);
            }

            EnsureBaseGoldNodes(mission, goldBases, used, width, height);
            AddStartingUnits(mission, db, humanFaction.Id, 0, humanCol, humanRow, used, width, height, 3, 2);
            for (int i = 0; i < enemyUnitBases.Count; i++)
            {
                (string faction, int owner, int mainCol, int mainRow) = enemyUnitBases[i];
                AddStartingUnits(mission, db, faction, owner, mainCol, mainRow, used, width, height, 2, 3);
            }

            for (int i = 0; i < openSlots; i++)
            {
                int owner = 1 + opponents + i;
                mission.Players.Add(new PlayerDef
                {
                    Id = owner,
                    Name = LocalizedText.FromKey("skirmish.open_slot", owner + 1),
                    Faction = humanFaction.Id,
                    Human = false,
                    Gold = 150,
                    Wood = 150,
                    Food = 200
                });
            }

            if (mission.Ais.Count > 0)
            {
                mission.Ai = mission.Ais[0];
            }

            mission.Objectives.Add(new ObjectiveDef
            {
                Id = "hold_home",
                Primary = true,
                Kind = "ProtectBuilding",
                Building = humanMain,
                Owner = 0,
                Text = LocalizedText.FromKey("skirmish.objective.hold_home")
            });

            int hostileOpponents = 0;
            for (int i = 0; i < opponents; i++)
            {
                int owner = i + 1;
                int enemyTeam = opponentTeams != null && i < opponentTeams.Length ? Math.Max(0, opponentTeams[i]) : 0;
                if (humanTeam > 0 && enemyTeam == humanTeam)
                {
                    continue;
                }

                hostileOpponents++;
                string enemyMain = MainBuilding(opponentFactions[i]);
                mission.Objectives.Add(new ObjectiveDef
                {
                    Id = "destroy_" + owner,
                    Primary = true,
                    Kind = "DestroyAll",
                    Building = enemyMain,
                    Owner = owner,
                    Text = LocalizedText.FromKey("skirmish.objective.destroy_hq", owner + 1)
                });
            }

            if (hostileOpponents == 0)
            {
                mission.Objectives.Add(new ObjectiveDef
                {
                    Id = "sandbox_endure",
                    Primary = true,
                    Kind = "SurviveTime",
                    Amount = 120f,
                    Text = LocalizedText.FromKey("skirmish.objective.survive")
                });
            }

            mission.Objectives.Add(new ObjectiveDef
            {
                Id = "skirmish_treasury",
                Primary = false,
                Kind = "CollectResource",
                Resource = "gold",
                Amount = 300f,
                Reward = new RewardDef { Gold = 80, Wood = 80, Food = 120 },
                Text = LocalizedText.FromKey("skirmish.objective.gather_gold")
            });
            return mission;
        }

        /// <summary>Builds a lightweight preview of the map layout, resources and starting bases for a custom battle.</summary>
        /// <param name="db">Validated game database.</param>
        /// <param name="templateMissionId">Mission id whose map and nodes are reused.</param>
        /// <param name="factionId">Human player faction id.</param>
        /// <param name="opponents">Number of AI opponents (0-7).</param>
        /// <param name="openSlots">Number of open/closed player slots without AI (0 to remaining seats).</param>
        /// <param name="opponentFactionIds">Optional faction id for each AI opponent, or null.</param>
        /// <param name="humanTeam">Human alliance team number (0 for free-for-all).</param>
        /// <param name="opponentTeams">Optional team number for each AI opponent, or null.</param>
        /// <returns>A preview matching the deterministic placement used by <see cref="Build(GameDatabase, string, string, string, int, int, string[], int, int[])" />.</returns>
        public static SkirmishPreview BuildPreview(GameDatabase db, string templateMissionId, string factionId,
            int opponents, int openSlots = 0, string[] opponentFactionIds = null, int humanTeam = 0, int[] opponentTeams = null)
        {
            MissionDef mission = Build(db, templateMissionId, factionId, "normal", opponents, openSlots, opponentFactionIds, humanTeam, opponentTeams);
            SkirmishPreview preview = new SkirmishPreview
            {
                MapId = mission.Map.MapId,
                Width = mission.Map.Width,
                Height = mission.Map.Height,
                Tiles = new List<string>(mission.Map.Tiles)
            };

            foreach (NodeDef node in mission.Nodes)
            {
                preview.Resources.Add(new SkirmishPreviewResource { Kind = node.Kind, Col = node.Col, Row = node.Row });
                if (node.Kind == "wood")
                {
                    preview.WoodNodeCount++;
                }
                else if (node.Kind == "gold")
                {
                    preview.GoldNodeCount++;
                }
                else if (node.Kind == "hunt")
                {
                    preview.HuntNodeCount++;
                }
            }

            HashSet<int> baseOwners = new HashSet<int>();
            foreach (StartBuildingDef start in mission.InitialBuildings)
            {
                if (!baseOwners.Add(start.Owner))
                {
                    continue;
                }

                int width = 4;
                int height = 4;
                if (db.TryBuilding(start.Def, out BuildingDef building))
                {
                    width = building.Width;
                    height = building.Height;
                }

                PlayerDef owner = null;
                for (int i = 0; i < mission.Players.Count; i++)
                {
                    if (mission.Players[i].Id == start.Owner)
                    {
                        owner = mission.Players[i];
                        break;
                    }
                }

                preview.Bases.Add(new SkirmishPreviewBase
                {
                    OwnerId = start.Owner,
                    FactionId = owner != null ? owner.Faction : string.Empty,
                    IsHuman = owner != null && owner.Human,
                    Col = start.Col,
                    Row = start.Row,
                    Width = width,
                    Height = height
                });
            }

            return preview;
        }

        /// <summary>
        ///     Builds a validated skirmish mission for one or more human players and optional AI seats,
        ///     using the same deterministic placement and AI setup as single-player skirmishes.
        /// </summary>
        /// <param name="db">Validated game database.</param>
        /// <param name="templateMissionId">Mission id whose map and nodes are reused.</param>
        /// <param name="difficulty">easy, normal or hard.</param>
        /// <param name="seats">Participants ordered by contiguous owner id (1 to 8 seats).</param>
        /// <returns>A mission definition ready for <c>SimWorld.Create</c>.</returns>
        public static MissionDef BuildMultiplayer(GameDatabase db, string templateMissionId, string difficulty,
            IReadOnlyList<SkirmishSeat> seats)
        {
            if (db == null)
            {
                throw new ArgumentNullException(nameof(db));
            }

            if (seats == null || seats.Count == 0)
            {
                throw new ArgumentException("At least one participant is required.", nameof(seats));
            }

            if (seats.Count > MaxPlayers)
            {
                throw new ArgumentException("A skirmish supports at most " + MaxPlayers + " participants.", nameof(seats));
            }

            bool[] seenOwners = new bool[seats.Count];
            bool hasHuman = false;
            for (int i = 0; i < seats.Count; i++)
            {
                SkirmishSeat seat = seats[i];
                if (seat == null)
                {
                    throw new ArgumentException("Participant seats cannot contain null entries.", nameof(seats));
                }

                if (seat.OwnerId < 0 || seat.OwnerId >= seats.Count || seenOwners[seat.OwnerId])
                {
                    throw new ArgumentException("Participant owner ids must be contiguous from 0 to seat count minus one.", nameof(seats));
                }

                seenOwners[seat.OwnerId] = true;
                if (seat.IsHuman)
                {
                    hasHuman = true;
                }
            }

            if (!hasHuman)
            {
                throw new ArgumentException("A skirmish requires at least one human participant.", nameof(seats));
            }

            MissionDef template = GameDatabase.LoadMission(string.IsNullOrEmpty(templateMissionId) ? MissionCatalog.DefaultId : templateMissionId);
            if (string.IsNullOrEmpty(templateMissionId) || !MissionCatalog.HasTemplate(templateMissionId))
            {
                template = GameDatabase.LoadMission(MissionCatalog.DefaultId);
            }

            difficulty = difficulty == "easy" || difficulty == "hard" ? difficulty : "normal";
            MissionDef mission = new MissionDef
            {
                Id = "skirmish",
                Name = LocalizedText.FromKey("skirmish.name"),
                Briefing = LocalizedText.FromKey("skirmish.briefing"),
                Weather = template.Weather,
                WindX = template.WindX,
                WindY = template.WindY,
                Map = new MapDef
                {
                    Width = template.Map.Width,
                    Height = template.Map.Height,
                    TileSize = template.Map.TileSize,
                    ChunkSize = template.Map.ChunkSize,
                    MapId = template.Map.MapId,
                    Tiles = new List<string>(template.Map.Tiles)
                },
                Nodes = new List<NodeDef>()
            };
            for (int n = 0; n < template.Nodes.Count; n++)
            {
                NodeDef node = template.Nodes[n];
                mission.Nodes.Add(new NodeDef { Kind = node.Kind, Col = node.Col, Row = node.Row, Amount = node.Amount });
            }

            int width = mission.Map.Width;
            int height = mission.Map.Height;
            List<string> tiles = mission.Map.Tiles;
            bool[,] used = new bool[width, height];
            for (int n = 0; n < mission.Nodes.Count; n++)
            {
                NodeDef node = mission.Nodes[n];
                if (node.Col >= 0 && node.Row >= 0 && node.Col < width && node.Row < height)
                {
                    used[node.Col, node.Row] = true;
                }
            }

            List<(int Col, int Row)> anchors = new List<(int, int)>
            {
                (2, 2), (width - 7, 2), (2, height - 7), (width - 7, height - 7),
                (2, height / 2 - 2), (width - 7, height / 2 - 2), (width / 2 - 2, 2), (width / 2 - 2, height - 7)
            };

            int hostOwner = -1;
            int hostTeam = 0;
            int[] spawnCols = new int[seats.Count];
            int[] spawnRows = new int[seats.Count];
            string[] seatFactions = new string[seats.Count];
            List<(string Faction, int Owner, int MainCol, int MainRow)> fortifyBases = new List<(string, int, int, int)>();
            List<(string Faction, int Owner, int MainCol, int MainRow, int Workers, int Soldiers)> unitBases =
                new List<(string, int, int, int, int, int)>();
            List<(int Owner, int Col, int Row)> goldBases = new List<(int, int, int)>();
            for (int i = 0; i < seats.Count; i++)
            {
                SkirmishSeat seat = seats[i];
                if (!db.TryFaction(string.IsNullOrEmpty(seat.FactionId) ? "lacedaemonians" : seat.FactionId, out FactionDef faction))
                {
                    throw new ArgumentException("Unknown participant faction: " + seat.FactionId, nameof(seats));
                }

                seatFactions[i] = faction.Id;
                if (seat.IsHuman && hostOwner < 0)
                {
                    hostOwner = seat.OwnerId;
                    hostTeam = Math.Max(0, seat.Team);
                }

                LocalizedText displayName = string.IsNullOrWhiteSpace(seat.Name)
                    ? faction.Name
                    : new LocalizedText(seat.Name.Trim(), seat.Name.Trim(), seat.Name.Trim());
                bool human = seat.IsHuman;
                mission.Players.Add(new PlayerDef
                {
                    Id = seat.OwnerId,
                    Name = displayName,
                    Faction = faction.Id,
                    Human = human,
                    Team = Math.Max(0, seat.Team),
                    Gold = human ? 180 : 320,
                    Wood = human ? 220 : 320,
                    Food = human ? 260 : 1600
                });

                (int Col, int Row) anchor = anchors[i % anchors.Count];
                int mainCol, mainRow;
                if (!TryPlaceBase(tiles, width, height, used, anchor.Col, anchor.Row, out mainCol, out mainRow))
                {
                    throw new InvalidOperationException("The map has no free 4x4 area for participant " + seat.OwnerId + ".");
                }

                spawnCols[i] = mainCol;
                spawnRows[i] = mainRow;
                string mainBuilding = MainBuilding(faction.Id);
                mission.InitialBuildings.Add(new StartBuildingDef { Def = mainBuilding, Owner = seat.OwnerId, Col = mainCol, Row = mainRow });
                int barracksCol = 0, barracksRow = 0;
                bool hasBarracks = TryPlaceBuilding(tiles, width, height, mission.Nodes, used, mainCol, mainRow, 3, 3, 6, out barracksCol, out barracksRow) ||
                                   TryPlaceBuilding(tiles, width, height, mission.Nodes, used, mainCol, mainRow, 3, 3, 16, out barracksCol, out barracksRow);
                if (hasBarracks)
                {
                    mission.InitialBuildings.Add(new StartBuildingDef { Def = Barracks(faction.Id), Owner = seat.OwnerId, Col = barracksCol, Row = barracksRow });
                }

                if (seat.IsAi)
                {
                    fortifyBases.Add((faction.Id, seat.OwnerId, mainCol, mainRow));
                }

                unitBases.Add((faction.Id, seat.OwnerId, mainCol, mainRow, human ? 3 : 2, human ? 2 : 3));
                goldBases.Add((seat.OwnerId, mainCol, mainRow));
            }

            for (int i = 0; i < fortifyBases.Count; i++)
            {
                (string faction, int owner, int mainCol, int mainRow) = fortifyBases[i];
                FortifyBase(mission, faction, owner, mainCol, mainRow, used);
            }

            EnsureBaseGoldNodes(mission, goldBases, used, width, height);
            for (int i = 0; i < unitBases.Count; i++)
            {
                (string faction, int owner, int mainCol, int mainRow, int workers, int soldiers) = unitBases[i];
                AddStartingUnits(mission, db, faction, owner, mainCol, mainRow, used, width, height, workers, soldiers);
            }

            for (int i = 0; i < seats.Count; i++)
            {
                SkirmishSeat seat = seats[i];
                if (!seat.IsAi)
                {
                    continue;
                }

                string factionId = seatFactions[i];
                mission.Ais.Add(CreateAiConfig(db, factionId, seat.OwnerId, difficulty, spawnCols[i] + 2.5f, spawnRows[i] + 6.5f, i));
            }

            if (mission.Ais.Count > 0)
            {
                mission.Ai = mission.Ais[0];
            }

            int hostileCount = 0;
            for (int i = 0; i < seats.Count; i++)
            {
                SkirmishSeat seat = seats[i];
                bool alliedWithHost = seat.OwnerId == hostOwner || (hostTeam > 0 && Math.Max(0, seat.Team) == hostTeam);
                string mainBuilding = MainBuilding(seatFactions[i]);
                if (seat.IsHuman && alliedWithHost)
                {
                    mission.Objectives.Add(new ObjectiveDef
                    {
                        Id = "hold_home_" + seat.OwnerId,
                        Primary = true,
                        Kind = "ProtectBuilding",
                        Building = mainBuilding,
                        Owner = seat.OwnerId,
                        Text = LocalizedText.FromKey("skirmish.objective.hold_home")
                    });
                }
                else if (!alliedWithHost)
                {
                    hostileCount++;
                    mission.Objectives.Add(new ObjectiveDef
                    {
                        Id = "destroy_" + seat.OwnerId,
                        Primary = true,
                        Kind = "DestroyAll",
                        Building = mainBuilding,
                        Owner = seat.OwnerId,
                        Text = LocalizedText.FromKey("skirmish.objective.destroy_hq", seat.OwnerId + 1)
                    });
                }
            }

            if (hostileCount == 0)
            {
                mission.Objectives.Add(new ObjectiveDef
                {
                    Id = "sandbox_endure",
                    Primary = true,
                    Kind = "SurviveTime",
                    Amount = 120f,
                    Text = LocalizedText.FromKey("skirmish.objective.survive")
                });
            }

            mission.Objectives.Add(new ObjectiveDef
            {
                Id = "skirmish_treasury",
                Primary = false,
                Kind = "CollectResource",
                Resource = "gold",
                Amount = 300f,
                Reward = new RewardDef { Gold = 80, Wood = 80, Food = 120 },
                Text = LocalizedText.FromKey("skirmish.objective.gather_gold")
            });
            return mission;
        }

        /// <summary>Creates a standard economic/adaptive AI configuration for a faction and owner.</summary>
        /// <param name="db">Game database.</param>
        /// <param name="faction">AI faction id.</param>
        /// <param name="owner">Player id controlled by the AI.</param>
        /// <param name="difficulty">easy, normal or hard.</param>
        /// <param name="rallyX">Rally X coordinate.</param>
        /// <param name="rallyY">Rally Y coordinate.</param>
        /// <param name="slot">Slot index used for wave timing staggering.</param>
        /// <returns>AI configuration.</returns>
        public static AiConfig CreateAiConfig(GameDatabase db, string faction, int owner, string difficulty,
            float rallyX, float rallyY, int slot = 0)
        {
            return new AiConfig
            {
                Owner = owner,
                EconomicMode = true,
                Difficulty = difficulty,
                Barracks = Barracks(faction),
                Composition = CompositionFor(faction),
                SupportBuilding = SupportBuildingFor(faction),
                SupportUnits = SupportUnitsFor(faction),
                SiegeBuilding = SiegeBuildingFor(faction),
                SiegeUnits = SiegeUnitsFor(faction),
                MaxUnits = 24,
                Garrison = 3,
                WaveFirstSeconds = 95 + slot * 15,
                WaveIntervalSeconds = 60,
                WaveBaseSize = 3,
                WaveSizeGrowth = 2,
                RallyX = rallyX,
                RallyY = rallyY
            };
        }

        private static void FortifyBase(MissionDef mission, string faction, int owner, int mainCol, int mainRow, bool[,] used)
        {
            int width = mission.Map.Width;
            int height = mission.Map.Height;
            List<string> tiles = mission.Map.Tiles;
            bool Free(int col, int row) => col >= 0 && row >= 0 && col < width && row < height &&
                                           CellLand(tiles, width, height, col, row) && !used[col, row];

            int minCol = mainCol - 2;
            int maxCol = mainCol + 5;
            int minRow = mainRow - 2;
            int maxRow = mainRow + 5;
            int gateCol = -1;
            int gateRow = maxRow;
            int[] preferred = { mainCol + 2, mainCol + 1, mainCol + 3, mainCol, mainCol + 4, minCol, maxCol, mainCol - 1 };
            for (int i = 0; i < preferred.Length; i++)
            {
                if (preferred[i] >= minCol && preferred[i] <= maxCol && Free(preferred[i], maxRow))
                {
                    gateCol = preferred[i];
                    gateRow = maxRow;
                    break;
                }
            }

            if (gateCol < 0)
            {
                for (int row = minRow; row <= maxRow && gateCol < 0; row++)
                {
                    for (int col = minCol; col <= maxCol; col++)
                    {
                        bool perimeter = col == minCol || col == maxCol || row == minRow || row == maxRow;
                        if (perimeter && Free(col, row))
                        {
                            gateCol = col;
                            gateRow = row;
                            break;
                        }
                    }
                }
            }

            if (gateCol < 0)
            {
                return;
            }

            List<(int Col, int Row)> wallCells = new List<(int, int)>();
            for (int row = minRow; row <= maxRow; row++)
            {
                for (int col = minCol; col <= maxCol; col++)
                {
                    bool perimeter = col == minCol || col == maxCol || row == minRow || row == maxRow;
                    if (!perimeter || (col == gateCol && row == gateRow) || !Free(col, row))
                    {
                        continue;
                    }

                    wallCells.Add((col, row));
                }
            }

            if (wallCells.Count < 8)
            {
                return;
            }

            string wallDef;
            string gateDef;
            string stakeDef;
            string stoneDef;
            switch (faction)
            {
                case "persians":
                    wallDef = "persian_stone_wall"; gateDef = "persian_gate";
                    stakeDef = "persian_stake_trap"; stoneDef = "persian_stone_trap";
                    break;
                case "egyptians":
                    wallDef = "egyptian_stone_wall"; gateDef = "egyptian_gate";
                    stakeDef = "egyptian_stake_trap"; stoneDef = "egyptian_stone_trap";
                    break;
                default:
                    wallDef = "stone_wall"; gateDef = "gate";
                    stakeDef = "stake_trap"; stoneDef = "stone_trap";
                    break;
            }

            mission.InitialBuildings.Add(new StartBuildingDef { Def = gateDef, Owner = owner, Col = gateCol, Row = gateRow });
            used[gateCol, gateRow] = true;
            for (int i = 0; i < wallCells.Count; i++)
            {
                (int col, int row) = wallCells[i];
                mission.InitialBuildings.Add(new StartBuildingDef { Def = wallDef, Owner = owner, Col = col, Row = row });
                used[col, row] = true;
            }

            // Two traps guard the approach in front of a south-facing gate.
            if (gateRow == maxRow)
            {
                int trapRow = maxRow + 2;
                if (Free(gateCol, trapRow))
                {
                    mission.InitialBuildings.Add(new StartBuildingDef { Def = stakeDef, Owner = owner, Col = gateCol, Row = trapRow });
                    used[gateCol, trapRow] = true;
                }

                if (Free(gateCol - 1, trapRow))
                {
                    mission.InitialBuildings.Add(new StartBuildingDef { Def = stoneDef, Owner = owner, Col = gateCol - 1, Row = trapRow });
                    used[gateCol - 1, trapRow] = true;
                }
            }
        }

        private static string MainBuilding(string faction)
        {
            switch (faction)
            {
                case "persians": return "tachara";
                case "egyptians": return "pharaohs_house";
                default: return "acropolis";
            }
        }

        private static string Barracks(string faction)
        {
            switch (faction)
            {
                case "persians": return "persian_barracks";
                case "egyptians": return "egyptian_barracks";
                default: return "barracks";
            }
        }

        private static string Worker(string faction)
        {
            switch (faction)
            {
                case "persians": return "persian_slave";
                case "egyptians": return "nubian_mercenary";
                default: return "helot";
            }
        }

        private static string[] Army(string faction)
        {
            switch (faction)
            {
                case "persians": return new[] { "persian_archer", "persian_spearman" };
                case "egyptians": return new[] { "egyptian_archer", "pharaohs_guard" };
                default: return new[] { "psiloi", "hoplite" };
            }
        }

        private static string Horse(string faction)
        {
            switch (faction)
            {
                case "persians": return "persian_horse";
                case "egyptians": return "egyptian_horse";
                default: return "horse";
            }
        }

        private static string SpecialMount(string faction)
        {
            switch (faction)
            {
                case "persians": return "war_elephant";
                case "egyptians": return "heavy_battle_chariot";
                default: return "battle_chariot";
            }
        }

        private static string SiegeMachine(string faction)
        {
            switch (faction)
            {
                case "persians": return "persian_battering_ram";
                case "egyptians": return "stone_thrower";
                default: return "catapult";
            }
        }

        private static string SupportBuildingFor(string faction)
        {
            switch (faction)
            {
                case "persians": return "ritual_hall";
                case "egyptians": return "egyptian_temple";
                default: return "oracle";
            }
        }

        private static List<string> SupportUnitsFor(string faction)
        {
            switch (faction)
            {
                case "persians": return new List<string> { "fire_acolyte" };
                case "egyptians": return new List<string> { "priest_of_horus" };
                default: return new List<string> { "mystery" };
            }
        }

        private static string SiegeBuildingFor(string faction)
        {
            switch (faction)
            {
                case "persians": return "hall_of_records";
                case "egyptians": return "egyptian_siege_workshop";
                default: return "siege_workshop";
            }
        }

        private static List<string> SiegeUnitsFor(string faction)
        {
            switch (faction)
            {
                case "persians": return new List<string> { "persian_battering_ram" };
                case "egyptians": return new List<string> { "egyptian_battering_ram", "heavy_battle_chariot", "stone_thrower" };
                default: return new List<string> { "battering_ram" };
            }
        }

        private static List<string> CompositionFor(string faction)
        {
            switch (faction)
            {
                case "persians": return new List<string> { "persian_archer", "persian_spearman", "persian_archer", "immortal" };
                case "egyptians": return new List<string> { "pharaohs_guard", "mighty_nadsez", "pharaohs_guard", "mighty_nadsez" };
                default: return new List<string> { "psiloi", "hoplite", "spartiate", "hoplite" };
            }
        }

        private static bool TerrainOk(string tileRow, int col, int row, int x, int y)
        {
            if (x < 0 || y < 0 || x >= tileRow.Length || y >= 1)
            {
                return false;
            }

            return true;
        }

        private static bool CellLand(List<string> tiles, int width, int height, int col, int row)
        {
            if (col < 0 || row < 0 || col >= width || row >= height)
            {
                return false;
            }

            char c = tiles[row][col];
            return c == '.' || c == ',' || c == 'f';
        }

        private static bool RectFree(List<string> tiles, int width, int height, List<NodeDef> nodes, bool[,] used,
            int col, int row, int sizeW, int sizeH)
        {
            for (int y = row; y < row + sizeH; y++)
            {
                for (int x = col; x < col + sizeW; x++)
                {
                    if (!CellLand(tiles, width, height, x, y) || used[x, y])
                    {
                        return false;
                    }

                    for (int n = 0; n < nodes.Count; n++)
                    {
                        if (nodes[n].Col == x && nodes[n].Row == y)
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        private static int DistanceToCorner(int col, int row, int prefCol, int prefRow)
        {
            return Math.Abs(col - prefCol) + Math.Abs(row - prefRow);
        }

        private static bool TryPlaceBase(List<string> tiles, int width, int height, bool[,] used, int prefCol, int prefRow,
            out int col, out int row)
        {
            return TryPlaceRect(tiles, width, height, new List<NodeDef>(), used, 4, 4, prefCol, prefRow, 1000, out col, out row, true);
        }

        private static bool TryPlaceBuilding(List<string> tiles, int width, int height, List<NodeDef> nodes, bool[,] used,
            int baseCol, int baseRow, int sizeW, int sizeH, int radius, out int col, out int row)
        {
            return TryPlaceRect(tiles, width, height, nodes, used, sizeW, sizeH, baseCol + 2, baseRow + 5, radius, out col, out row, false);
        }

        private static bool TryPlaceRect(List<string> tiles, int width, int height, List<NodeDef> nodes, bool[,] used,
            int sizeW, int sizeH, int prefCol, int prefRow, int maxDistance, out int bestCol, out int bestRow, bool reserveMargin)
        {
            bestCol = -1;
            bestRow = -1;
            int bestDistance = int.MaxValue;
            for (int row = 0; row + sizeH <= height; row++)
            {
                for (int col = 0; col + sizeW <= width; col++)
                {
                    int distance = DistanceToCorner(col, row, prefCol, prefRow);
                    if (distance > maxDistance || distance >= bestDistance)
                    {
                        continue;
                    }

                    if (!RectFree(tiles, width, height, nodes, used, col, row, sizeW, sizeH))
                    {
                        continue;
                    }

                    bestDistance = distance;
                    bestCol = col;
                    bestRow = row;
                }
            }

            if (bestCol < 0)
            {
                return false;
            }

            int margin = reserveMargin ? 1 : 1;
            for (int y = Math.Max(0, bestRow - margin); y < Math.Min(height, bestRow + sizeH + margin); y++)
            {
                for (int x = Math.Max(0, bestCol - margin); x < Math.Min(width, bestCol + sizeW + margin); x++)
                {
                    used[x, y] = true;
                }
            }

            return true;
        }

        private static void AddStartingUnits(MissionDef mission, GameDatabase db, string factionId, int owner,
            int baseCol, int baseRow, bool[,] used, int width, int height, int workers, int soldiers)
        {
            string workerDef = Worker(factionId);
            string[] army = Army(factionId);
            int index = 0;
            for (int i = 0; i < workers; i++)
            {
                if (FindUnitSpot(mission.Map.Tiles, width, height, mission.Nodes, used, baseCol, baseRow, ref index, out float x, out float y))
                {
                    mission.InitialUnits.Add(new StartUnitDef { Def = workerDef, Owner = owner, X = x, Y = y });
                }
            }

            for (int i = 0; i < soldiers; i++)
            {
                if (FindUnitSpot(mission.Map.Tiles, width, height, mission.Nodes, used, baseCol, baseRow, ref index, out float x, out float y))
                {
                    mission.InitialUnits.Add(new StartUnitDef { Def = army[i % army.Length], Owner = owner, X = x, Y = y });
                }
            }

            AddShowcaseGroup(mission, db, factionId, owner, Horse(factionId), 1, baseCol, baseRow, used, width, height, ref index);
            AddShowcaseGroup(mission, db, factionId, owner, SpecialMount(factionId), 0, baseCol, baseRow, used, width, height, ref index);
            AddShowcaseGroup(mission, db, factionId, owner, SiegeMachine(factionId), 0, baseCol, baseRow, used, width, height, ref index);
        }

        private static void EnsureBaseGoldNodes(MissionDef mission, List<(int Owner, int Col, int Row)> bases,
            bool[,] used, int width, int height)
        {
            for (int b = 0; b < bases.Count; b++)
            {
                int mainCol = bases[b].Col;
                int mainRow = bases[b].Row;
                int centerCol = mainCol + 2;
                int centerRow = mainRow + 2;
                int bestCol = -1;
                int bestRow = -1;
                int fallbackCol = -1;
                int fallbackRow = -1;
                float bestFallbackScore = float.NegativeInfinity;
                const int maxRadius = 12;
                bool foundSafe = false;
                for (int radius = 3; radius <= maxRadius && !foundSafe; radius++)
                {
                    int perimeter = radius * 8;
                    for (int slot = 0; slot < perimeter && !foundSafe; slot++)
                    {
                        int dx;
                        int dy;
                        if (slot < radius * 2)
                        {
                            dx = slot - radius;
                            dy = -radius;
                        }
                        else if (slot < radius * 4)
                        {
                            dx = radius;
                            dy = slot - radius * 3;
                        }
                        else if (slot < radius * 6)
                        {
                            dx = radius - (slot - radius * 4);
                            dy = radius;
                        }
                        else
                        {
                            dx = -radius;
                            dy = radius - (slot - radius * 6);
                        }

                        int col = centerCol + dx;
                        int row = centerRow + dy;
                        if (!CellLand(mission.Map.Tiles, width, height, col, row) || used[col, row])
                        {
                            continue;
                        }

                        float ownDistance = (col + 0.5f - centerCol) * (col + 0.5f - centerCol) +
                                            (row + 0.5f - centerRow) * (row + 0.5f - centerRow);
                        float closestOther = float.MaxValue;
                        for (int o = 0; o < bases.Count; o++)
                        {
                            if (o == b)
                            {
                                continue;
                            }

                            float otherCol = bases[o].Col + 2 + 0.5f;
                            float otherRow = bases[o].Row + 2 + 0.5f;
                            float otherDistance = (col + 0.5f - otherCol) * (col + 0.5f - otherCol) +
                                                  (row + 0.5f - otherRow) * (row + 0.5f - otherRow);
                            if (otherDistance < closestOther)
                            {
                                closestOther = otherDistance;
                            }
                        }

                        if (ownDistance < closestOther)
                        {
                            bestCol = col;
                            bestRow = row;
                            foundSafe = true;
                            break;
                        }

                        float score = closestOther - ownDistance;
                        if (score > bestFallbackScore)
                        {
                            bestFallbackScore = score;
                            fallbackCol = col;
                            fallbackRow = row;
                        }
                    }
                }

                if (!foundSafe)
                {
                    bestCol = fallbackCol;
                    bestRow = fallbackRow;
                }

                if (bestCol >= 0)
                {
                    mission.Nodes.Add(new NodeDef { Kind = "gold", Col = bestCol, Row = bestRow, Amount = 999999 });
                    used[bestCol, bestRow] = true;
                }
            }
        }

        private static void AddShowcaseGroup(MissionDef mission, GameDatabase db, string factionId, int owner, string carrierDefId,
            int riderOffset, int baseCol, int baseRow, bool[,] used, int width, int height, ref int index)
        {
            if (string.IsNullOrEmpty(carrierDefId) || !db.TryUnit(carrierDefId, out UnitDef carrierDef))
            {
                return;
            }

            if (!FindUnitSpot(mission.Map.Tiles, width, height, mission.Nodes, used, baseCol, baseRow, ref index, out float carrierX, out float carrierY))
            {
                return;
            }

            int carrierIndex = mission.InitialUnits.Count;
            mission.InitialUnits.Add(new StartUnitDef { Def = carrierDefId, Owner = owner, X = carrierX, Y = carrierY });
            string workerDef = Worker(factionId);
            for (int i = 0; i < carrierDef.CrewRequired; i++)
            {
                if (!FindUnitSpot(mission.Map.Tiles, width, height, mission.Nodes, used, baseCol, baseRow, ref index, out float crewX, out float crewY))
                {
                    break;
                }

                mission.InitialUnits.Add(new StartUnitDef
                {
                    Def = workerDef, Owner = owner, X = crewX, Y = crewY, CarrierIndex = carrierIndex, AsCrew = true
                });
            }

            string[] army = Army(factionId);
            for (int i = 0; i < carrierDef.TransportCapacity; i++)
            {
                if (!FindUnitSpot(mission.Map.Tiles, width, height, mission.Nodes, used, baseCol, baseRow, ref index, out float riderX, out float riderY))
                {
                    break;
                }

                mission.InitialUnits.Add(new StartUnitDef
                {
                    Def = army[(riderOffset + i) % army.Length], Owner = owner, X = riderX, Y = riderY, CarrierIndex = carrierIndex
                });
            }
        }

        private static bool FindUnitSpot(List<string> tiles, int width, int height, List<NodeDef> nodes, bool[,] used,
            int baseCol, int baseRow, ref int index, out float x, out float y)
        {
            x = 0f;
            y = 0f;
            const int maxRing = 12;
            int startOffset = index;
            for (int radius = 1; radius <= maxRing; radius++)
            {
                int perimeter = radius * 8;
                for (int step = 0; step < perimeter; step++)
                {
                    int slot = (step + startOffset) % perimeter;
                    int dx;
                    int dy;
                    if (slot < radius * 2)
                    {
                        dx = slot - radius;
                        dy = -radius;
                    }
                    else if (slot < radius * 4)
                    {
                        dx = radius;
                        dy = slot - radius * 3;
                    }
                    else if (slot < radius * 6)
                    {
                        dx = radius - (slot - radius * 4);
                        dy = radius;
                    }
                    else
                    {
                        dx = -radius;
                        dy = radius - (slot - radius * 6);
                    }

                    int col = baseCol + dx;
                    int row = baseRow + dy;
                    if (!CellLand(tiles, width, height, col, row) || used[col, row])
                    {
                        continue;
                    }

                    bool onNode = false;
                    for (int n = 0; n < nodes.Count; n++)
                    {
                        if (nodes[n].Col == col && nodes[n].Row == row)
                        {
                            onNode = true;
                            break;
                        }
                    }

                    if (onNode)
                    {
                        continue;
                    }

                    x = col + 0.5f;
                    y = row + 0.5f;
                    used[col, row] = true;
                    index = (startOffset + step + 1) % Math.Max(1, width * height);
                    return true;
                }
            }

            return false;
        }
    }
}
