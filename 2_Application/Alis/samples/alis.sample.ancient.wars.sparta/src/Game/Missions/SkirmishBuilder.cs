//  --------------------------------------------------------------------------
//  File:SkirmishBuilder.cs
//  Alis Sample RTS - configurable skirmish mission generator (up to 8 players)
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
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

        /// <summary>
        /// The testing camp min col
        /// </summary>
        private const int TestingCampMinCol = 8;
        /// <summary>
        /// The testing camp min row
        /// </summary>
        private const int TestingCampMinRow = 8;
        /// <summary>
        /// The testing camp max col exclusive
        /// </summary>
        private const int TestingCampMaxColExclusive = 37;
        /// <summary>
        /// The testing camp max row exclusive
        /// </summary>
        private const int TestingCampMaxRowExclusive = 31;
        /// <summary>
        /// The testing anchor margin
        /// </summary>
        private const int TestingAnchorMargin = 8;
        /// <summary>
        /// The base border margin
        /// </summary>
        private const int BaseBorderMargin = 4;

        /// <summary>
        /// Bases the anchors using the specified width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="testingGrounds">The testing grounds</param>
        /// <returns>A list of int col and int row</returns>
        private static List<(int Col, int Row)> BaseAnchors(int width, int height, bool testingGrounds)
        {
            if (testingGrounds)
            {
                const int m = TestingAnchorMargin;
                return new List<(int, int)>
                {
                    (m, m), (width - m - 4, m), (m, height - m - 4), (width - m - 4, height - m - 4),
                    (m, height / 2 - 2), (width - m - 4, height / 2 - 2),
                    (width / 2 - 2, m), (width / 2 - 2, height - m - 4)
                };
            }

            return new List<(int, int)>
            {
                (2, 2), (width - 7, 2), (2, height - 7), (width - 7, height - 7),
                (2, height / 2 - 2), (width - 7, height / 2 - 2), (width / 2 - 2, 2), (width / 2 - 2, height - 7)
            };
        }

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

#if DEBUG
            bool testingGrounds = templateMissionId == MissionCatalog.TestingGroundsId;
#else
            const bool testingGrounds = false;
#endif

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
                Name = LocalizedText.FromKey(testingGrounds ? "map.testing_grounds.name" : "skirmish.name"),
                Briefing = LocalizedText.FromKey(testingGrounds ? "map.testing_grounds.description" : "skirmish.briefing"),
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
                Gold = testingGrounds ? 5000 : 180,
                Wood = testingGrounds ? 5000 : 220,
                Food = testingGrounds ? 5000 : 260
            });

            List<(int Col, int Row)> anchors = BaseAnchors(width, height, testingGrounds);
            int humanCol = anchors[0].Col, humanRow = anchors[0].Row;
            if (!TryPlaceBase(tiles, width, height, used, anchors[0].Col, anchors[0].Row, out humanCol, out humanRow))
            {
                throw new InvalidOperationException("The map has no free 4x4 area for the player's main building.");
            }

            string humanMain = MainBuilding(humanFaction.Id);
            string humanBarracks = Barracks(humanFaction.Id);
            mission.InitialBuildings.Add(new StartBuildingDef { Def = humanMain, Owner = 0, Col = humanCol, Row = humanRow });
            List<(int Owner, int Col, int Row)> goldBases = new List<(int, int, int)>();
            if (testingGrounds)
            {
                List<(int Owner, int Col, int Row)> humanBase = new List<(int, int, int)> { (0, humanCol, humanRow) };
                EnsureBaseGoldNodes(mission, humanBase, used, width, height);
                AddTestingGroundsBuildings(mission, db, humanFaction.Id, humanCol, humanRow, used, width, height);
            }
            else
            {
                int barracksCol = 0, barracksRow = 0;
                bool hasHumanBarracks = TryPlaceBuilding(tiles, width, height, mission.Nodes, used, humanCol, humanRow, 3, 3, 6, out barracksCol, out barracksRow) ||
                                        TryPlaceBuilding(tiles, width, height, mission.Nodes, used, humanCol, humanRow, 3, 3, 16, out barracksCol, out barracksRow);
                if (hasHumanBarracks)
                {
                    mission.InitialBuildings.Add(new StartBuildingDef { Def = humanBarracks, Owner = 0, Col = barracksCol, Row = barracksRow });
                }

                goldBases.Add((0, humanCol, humanRow));
            }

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
            if (testingGrounds)
            {
                AddTestingGroundsUnits(mission, db, humanFaction.Id, humanCol, humanRow, used, width, height);
            }
            else
            {
                AddStartingUnits(mission, db, humanFaction.Id, 0, humanCol, humanRow, used, width, height, 3, 2);
            }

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
                    Amount = testingGrounds ? 86400f : 120f,
                    Text = LocalizedText.FromKey(testingGrounds ? "skirmish.objective.testing_grounds" : "skirmish.objective.survive")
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
                ChunkSize = mission.Map.ChunkSize,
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
                SkirmishSeat seat = seats.ElementAt(i);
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

            bool testingGroundsTemplate = templateMissionId == MissionCatalog.TestingGroundsId && MissionCatalog.HasTemplate(templateMissionId);
            List<(int Col, int Row)> anchors = BaseAnchors(width, height, testingGroundsTemplate);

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
                SkirmishSeat seat = seats.ElementAt(i);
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
                SkirmishSeat seat = seats.ElementAt(i);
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
                SkirmishSeat seat = seats.ElementAt(i);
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

        /// <summary>
        /// Fortifies the base using the specified mission
        /// </summary>
        /// <param name="mission">The mission</param>
        /// <param name="faction">The faction</param>
        /// <param name="owner">The owner</param>
        /// <param name="mainCol">The main col</param>
        /// <param name="mainRow">The main row</param>
        /// <param name="used">The used</param>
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

        /// <summary>
        /// Main the building using the specified faction
        /// </summary>
        /// <param name="faction">The faction</param>
        /// <returns>The string</returns>
        private static string MainBuilding(string faction)
        {
            switch (faction)
            {
                case "persians": return "tachara";
                case "egyptians": return "pharaohs_house";
                default: return "acropolis";
            }
        }

        /// <summary>
        /// Barrackses the faction
        /// </summary>
        /// <param name="faction">The faction</param>
        /// <returns>The string</returns>
        private static string Barracks(string faction)
        {
            switch (faction)
            {
                case "persians": return "persian_barracks";
                case "egyptians": return "egyptian_barracks";
                default: return "barracks";
            }
        }

        /// <summary>
        /// Workers the faction
        /// </summary>
        /// <param name="faction">The faction</param>
        /// <returns>The string</returns>
        private static string Worker(string faction)
        {
            switch (faction)
            {
                case "persians": return "persian_slave";
                case "egyptians": return "nubian_mercenary";
                default: return "helot";
            }
        }

        /// <summary>
        /// Armies the faction
        /// </summary>
        /// <param name="faction">The faction</param>
        /// <returns>The string array</returns>
        private static string[] Army(string faction)
        {
            switch (faction)
            {
                case "persians": return new[] { "persian_archer", "persian_spearman" };
                case "egyptians": return new[] { "egyptian_archer", "pharaohs_guard" };
                default: return new[] { "psiloi", "hoplite" };
            }
        }

        /// <summary>
        /// Horses the faction
        /// </summary>
        /// <param name="faction">The faction</param>
        /// <returns>The string</returns>
        private static string Horse(string faction)
        {
            switch (faction)
            {
                case "persians": return "persian_horse";
                case "egyptians": return "egyptian_horse";
                default: return "horse";
            }
        }

        /// <summary>
        /// Specials the mount using the specified faction
        /// </summary>
        /// <param name="faction">The faction</param>
        /// <returns>The string</returns>
        private static string SpecialMount(string faction)
        {
            switch (faction)
            {
                case "persians": return "war_elephant";
                case "egyptians": return "heavy_battle_chariot";
                default: return "battle_chariot";
            }
        }

        /// <summary>
        /// Sieges the machine using the specified faction
        /// </summary>
        /// <param name="faction">The faction</param>
        /// <returns>The string</returns>
        private static string SiegeMachine(string faction)
        {
            switch (faction)
            {
                case "persians": return "persian_battering_ram";
                case "egyptians": return "stone_thrower";
                default: return "catapult";
            }
        }

        /// <summary>
        /// Supports the building for using the specified faction
        /// </summary>
        /// <param name="faction">The faction</param>
        /// <returns>The string</returns>
        private static string SupportBuildingFor(string faction)
        {
            switch (faction)
            {
                case "persians": return "ritual_hall";
                case "egyptians": return "egyptian_temple";
                default: return "oracle";
            }
        }

        /// <summary>
        /// Supports the units for using the specified faction
        /// </summary>
        /// <param name="faction">The faction</param>
        /// <returns>A list of string</returns>
        private static List<string> SupportUnitsFor(string faction)
        {
            switch (faction)
            {
                case "persians": return new List<string> { "fire_acolyte" };
                case "egyptians": return new List<string> { "priest_of_horus" };
                default: return new List<string> { "mystery" };
            }
        }

        /// <summary>
        /// Sieges the building for using the specified faction
        /// </summary>
        /// <param name="faction">The faction</param>
        /// <returns>The string</returns>
        private static string SiegeBuildingFor(string faction)
        {
            switch (faction)
            {
                case "persians": return "hall_of_records";
                case "egyptians": return "egyptian_siege_workshop";
                default: return "siege_workshop";
            }
        }

        /// <summary>
        /// Sieges the units for using the specified faction
        /// </summary>
        /// <param name="faction">The faction</param>
        /// <returns>A list of string</returns>
        private static List<string> SiegeUnitsFor(string faction)
        {
            switch (faction)
            {
                case "persians": return new List<string> { "persian_battering_ram" };
                case "egyptians": return new List<string> { "egyptian_battering_ram", "heavy_battle_chariot", "stone_thrower" };
                default: return new List<string> { "battering_ram" };
            }
        }

        /// <summary>
        /// Compositions the for using the specified faction
        /// </summary>
        /// <param name="faction">The faction</param>
        /// <returns>A list of string</returns>
        private static List<string> CompositionFor(string faction)
        {
            switch (faction)
            {
                case "persians": return new List<string> { "persian_archer", "persian_spearman", "persian_archer", "immortal" };
                case "egyptians": return new List<string> { "pharaohs_guard", "mighty_nadsez", "pharaohs_guard", "mighty_nadsez" };
                default: return new List<string> { "psiloi", "hoplite", "spartiate", "hoplite" };
            }
        }

        /// <summary>
        /// Terrains the ok using the specified tile row
        /// </summary>
        /// <param name="tileRow">The tile row</param>
        /// <param name="col">The col</param>
        /// <param name="row">The row</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        private static bool TerrainOk(string tileRow, int col, int row, int x, int y)
        {
            if (x < 0 || y < 0 || x >= tileRow.Length || y >= 1)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Cells the land using the specified tiles
        /// </summary>
        /// <param name="tiles">The tiles</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="col">The col</param>
        /// <param name="row">The row</param>
        /// <returns>The bool</returns>
        private static bool CellLand(List<string> tiles, int width, int height, int col, int row)
        {
            if (col < 0 || row < 0 || col >= width || row >= height)
            {
                return false;
            }

            char c = tiles[row][col];
            return c == '.' || c == ',' || c == 'f';
        }

        /// <summary>
        /// Rects the free using the specified tiles
        /// </summary>
        /// <param name="tiles">The tiles</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="nodes">The nodes</param>
        /// <param name="used">The used</param>
        /// <param name="col">The col</param>
        /// <param name="row">The row</param>
        /// <param name="sizeW">The size</param>
        /// <param name="sizeH">The size</param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Distances the to corner using the specified col
        /// </summary>
        /// <param name="col">The col</param>
        /// <param name="row">The row</param>
        /// <param name="prefCol">The pref col</param>
        /// <param name="prefRow">The pref row</param>
        /// <returns>The int</returns>
        private static int DistanceToCorner(int col, int row, int prefCol, int prefRow)
        {
            return Math.Abs(col - prefCol) + Math.Abs(row - prefRow);
        }

        /// <summary>
        /// Tries the place base using the specified tiles
        /// </summary>
        /// <param name="tiles">The tiles</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="used">The used</param>
        /// <param name="prefCol">The pref col</param>
        /// <param name="prefRow">The pref row</param>
        /// <param name="col">The col</param>
        /// <param name="row">The row</param>
        /// <returns>The bool</returns>
        private static bool TryPlaceBase(List<string> tiles, int width, int height, bool[,] used, int prefCol, int prefRow,
            out int col, out int row)
        {
            return TryPlaceRect(tiles, width, height, new List<NodeDef>(), used, 4, 4, prefCol, prefRow, 1000, out col, out row, true, BaseBorderMargin);
        }

        /// <summary>
        /// Tries the place building using the specified tiles
        /// </summary>
        /// <param name="tiles">The tiles</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="nodes">The nodes</param>
        /// <param name="used">The used</param>
        /// <param name="baseCol">The base col</param>
        /// <param name="baseRow">The base row</param>
        /// <param name="sizeW">The size</param>
        /// <param name="sizeH">The size</param>
        /// <param name="radius">The radius</param>
        /// <param name="col">The col</param>
        /// <param name="row">The row</param>
        /// <returns>The bool</returns>
        private static bool TryPlaceBuilding(List<string> tiles, int width, int height, List<NodeDef> nodes, bool[,] used,
            int baseCol, int baseRow, int sizeW, int sizeH, int radius, out int col, out int row)
        {
            return TryPlaceRect(tiles, width, height, nodes, used, sizeW, sizeH, baseCol + 2, baseRow + 5, radius, out col, out row, false);
        }

        /// <summary>
        /// Tries the place rect using the specified tiles
        /// </summary>
        /// <param name="tiles">The tiles</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="nodes">The nodes</param>
        /// <param name="used">The used</param>
        /// <param name="sizeW">The size</param>
        /// <param name="sizeH">The size</param>
        /// <param name="prefCol">The pref col</param>
        /// <param name="prefRow">The pref row</param>
        /// <param name="maxDistance">The max distance</param>
        /// <param name="bestCol">The best col</param>
        /// <param name="bestRow">The best row</param>
        /// <param name="reserveMargin">The reserve margin</param>
        /// <param name="borderMargin">The border margin</param>
        /// <returns>The bool</returns>
        private static bool TryPlaceRect(List<string> tiles, int width, int height, List<NodeDef> nodes, bool[,] used,
            int sizeW, int sizeH, int prefCol, int prefRow, int maxDistance, out int bestCol, out int bestRow, bool reserveMargin,
            int borderMargin = 0)
        {
            bestCol = -1;
            bestRow = -1;
            int bestDistance = int.MaxValue;
            for (int row = borderMargin; row + sizeH <= height - borderMargin; row++)
            {
                for (int col = borderMargin; col + sizeW <= width - borderMargin; col++)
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

        /// <summary>
        /// Adds the starting units using the specified mission
        /// </summary>
        /// <param name="mission">The mission</param>
        /// <param name="db">The db</param>
        /// <param name="factionId">The faction id</param>
        /// <param name="owner">The owner</param>
        /// <param name="baseCol">The base col</param>
        /// <param name="baseRow">The base row</param>
        /// <param name="used">The used</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="workers">The workers</param>
        /// <param name="soldiers">The soldiers</param>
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

        /// <summary>
        /// Ensures the base gold nodes using the specified mission
        /// </summary>
        /// <param name="mission">The mission</param>
        /// <param name="bases">The bases</param>
        /// <param name="used">The used</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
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

        /// <summary>
        /// Adds the showcase group using the specified mission
        /// </summary>
        /// <param name="mission">The mission</param>
        /// <param name="db">The db</param>
        /// <param name="factionId">The faction id</param>
        /// <param name="owner">The owner</param>
        /// <param name="carrierDefId">The carrier def id</param>
        /// <param name="riderOffset">The rider offset</param>
        /// <param name="baseCol">The base col</param>
        /// <param name="baseRow">The base row</param>
        /// <param name="used">The used</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="index">The index</param>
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

        /// <summary>
        /// Finds the unit spot using the specified tiles
        /// </summary>
        /// <param name="tiles">The tiles</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="nodes">The nodes</param>
        /// <param name="used">The used</param>
        /// <param name="baseCol">The base col</param>
        /// <param name="baseRow">The base row</param>
        /// <param name="index">The index</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Adds the testing grounds buildings using the specified mission
        /// </summary>
        /// <param name="mission">The mission</param>
        /// <param name="db">The db</param>
        /// <param name="factionId">The faction id</param>
        /// <param name="mainCol">The main col</param>
        /// <param name="mainRow">The main row</param>
        /// <param name="used">The used</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <exception cref="InvalidOperationException"></exception>
        private static void AddTestingGroundsBuildings(MissionDef mission, GameDatabase db, string factionId,
            int mainCol, int mainRow, bool[,] used, int width, int height)
        {
            string mainDef = MainBuilding(factionId);
            List<BuildingDef> defs = new List<BuildingDef>();
            foreach (BuildingDef def in db.Buildings)
            {
                if (def.Faction == factionId && def.Id != mainDef)
                {
                    defs.Add(def);
                }
            }

            defs.Sort((a, b) =>
            {
                int coastA = a.RequiresCoast || a.BuildsShipsOnCoast ? 0 : 1;
                int coastB = b.RequiresCoast || b.BuildsShipsOnCoast ? 0 : 1;
                if (coastA != coastB)
                {
                    return coastA.CompareTo(coastB);
                }

                int areaA = a.Width * a.Height;
                int areaB = b.Width * b.Height;
                if (areaA != areaB)
                {
                    return areaB.CompareTo(areaA);
                }

                return string.CompareOrdinal(a.Id, b.Id);
            });

            foreach (BuildingDef def in defs)
            {
                bool coastal = def.RequiresCoast || def.BuildsShipsOnCoast;
                if (!TryPlaceTestingBuilding(mission.Map.Tiles, width, height, mission.Nodes, used,
                        def.Width, def.Height, coastal, mainCol + 2, mainRow + 2, out int col, out int row))
                {
                    throw new InvalidOperationException("The testing grounds have no room for building " + def.Id + ".");
                }

                mission.InitialBuildings.Add(new StartBuildingDef { Def = def.Id, Owner = 0, Col = col, Row = row });
            }
        }

        /// <summary>
        /// Tries the place testing building using the specified tiles
        /// </summary>
        /// <param name="tiles">The tiles</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="nodes">The nodes</param>
        /// <param name="used">The used</param>
        /// <param name="sizeW">The size</param>
        /// <param name="sizeH">The size</param>
        /// <param name="coastal">The coastal</param>
        /// <param name="prefCol">The pref col</param>
        /// <param name="prefRow">The pref row</param>
        /// <param name="bestCol">The best col</param>
        /// <param name="bestRow">The best row</param>
        /// <returns>The bool</returns>
        private static bool TryPlaceTestingBuilding(List<string> tiles, int width, int height, List<NodeDef> nodes,
            bool[,] used, int sizeW, int sizeH, bool coastal, int prefCol, int prefRow, out int bestCol, out int bestRow)
        {
            bestCol = -1;
            bestRow = -1;
            int bestDistance = int.MaxValue;
            int endCol = Math.Min(width, TestingCampMaxColExclusive);
            int endRow = Math.Min(height, TestingCampMaxRowExclusive);
            for (int row = TestingCampMinRow; row + sizeH <= endRow; row++)
            {
                for (int col = TestingCampMinCol; col + sizeW <= endCol; col++)
                {
                    if (coastal && !RingHasWater(tiles, width, height, col, row, sizeW, sizeH))
                    {
                        continue;
                    }

                    if (!RectFree(tiles, width, height, nodes, used, col, row, sizeW, sizeH))
                    {
                        continue;
                    }

                    int dx = col - prefCol;
                    int dy = row - prefRow;
                    int distance = dx * dx + dy * dy;
                    if (distance >= bestDistance)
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

            for (int y = Math.Max(0, bestRow - 1); y < Math.Min(height, bestRow + sizeH + 1); y++)
            {
                for (int x = Math.Max(0, bestCol - 1); x < Math.Min(width, bestCol + sizeW + 1); x++)
                {
                    used[x, y] = true;
                }
            }

            return true;
        }

        /// <summary>
        /// Rings the has water using the specified tiles
        /// </summary>
        /// <param name="tiles">The tiles</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="col">The col</param>
        /// <param name="row">The row</param>
        /// <param name="sizeW">The size</param>
        /// <param name="sizeH">The size</param>
        /// <returns>The bool</returns>
        private static bool RingHasWater(List<string> tiles, int width, int height, int col, int row, int sizeW, int sizeH)
        {
            for (int y = row - 1; y <= row + sizeH; y++)
            {
                for (int x = col - 1; x <= col + sizeW; x++)
                {
                    bool edge = x == col - 1 || x == col + sizeW || y == row - 1 || y == row + sizeH;
                    if (edge && x >= 0 && y >= 0 && x < width && y < height && tiles[y][x] == '~')
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Adds the testing grounds units using the specified mission
        /// </summary>
        /// <param name="mission">The mission</param>
        /// <param name="db">The db</param>
        /// <param name="factionId">The faction id</param>
        /// <param name="mainCol">The main col</param>
        /// <param name="mainRow">The main row</param>
        /// <param name="used">The used</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="InvalidOperationException"></exception>
        private static void AddTestingGroundsUnits(MissionDef mission, GameDatabase db, string factionId,
            int mainCol, int mainRow, bool[,] used, int width, int height)
        {
            float prefX = mainCol + 2.5f;
            float prefY = mainRow + 2.5f;
            foreach (UnitDef def in db.Units)
            {
                if (def.Faction != factionId)
                {
                    continue;
                }

                if (!TryFindTestingUnitSpot(mission.Map.Tiles, width, height, mission.Nodes, used,
                        def.IsNaval, prefX, prefY, out float x, out float y))
                {
                    throw new InvalidOperationException("The testing grounds have no free cell for unit " + def.Id + ".");
                }

                int carrierIndex = mission.InitialUnits.Count;
                mission.InitialUnits.Add(new StartUnitDef { Def = def.Id, Owner = 0, X = x, Y = y });
                if (def.CrewRequired <= 0)
                {
                    continue;
                }

                string workerDef = Worker(factionId);
                for (int crew = 0; crew < def.CrewRequired; crew++)
                {
                    if (!TryFindTestingUnitSpot(mission.Map.Tiles, width, height, mission.Nodes, used,
                            false, x, y, out float crewX, out float crewY))
                    {
                        throw new InvalidOperationException("The testing grounds have no free cell for crew of " + def.Id + ".");
                    }

                    mission.InitialUnits.Add(new StartUnitDef
                    {
                        Def = workerDef,
                        Owner = 0,
                        X = crewX,
                        Y = crewY,
                        CarrierIndex = carrierIndex,
                        AsCrew = true
                    });
                }
            }
        }

        /// <summary>
        /// Tries the find testing unit spot using the specified tiles
        /// </summary>
        /// <param name="tiles">The tiles</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="nodes">The nodes</param>
        /// <param name="used">The used</param>
        /// <param name="naval">The naval</param>
        /// <param name="prefX">The pref</param>
        /// <param name="prefY">The pref</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        private static bool TryFindTestingUnitSpot(List<string> tiles, int width, int height, List<NodeDef> nodes,
            bool[,] used, bool naval, float prefX, float prefY, out float x, out float y)
        {
            x = 0f;
            y = 0f;
            int bestCol = -1;
            int bestRow = -1;
            float bestDistance = float.MaxValue;
            int minCol = naval ? 6 : TestingCampMinCol;
            int maxCol = naval ? width - 6 : TestingCampMaxColExclusive;
            int minRow = naval ? 6 : TestingCampMinRow;
            int maxRow = naval ? height - 6 : TestingCampMaxRowExclusive;
            for (int row = minRow; row < maxRow; row++)
            {
                for (int col = minCol; col < maxCol; col++)
                {
                    if (used[col, row])
                    {
                        continue;
                    }

                    char terrain = tiles[row][col];
                    if (naval ? terrain != '~' : terrain != '.' && terrain != ',' && terrain != 'f')
                    {
                        continue;
                    }

                    if (!naval)
                    {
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
                    }

                    float dx = col + 0.5f - prefX;
                    float dy = row + 0.5f - prefY;
                    float distance = dx * dx + dy * dy;
                    if (distance >= bestDistance)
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

            used[bestCol, bestRow] = true;
            x = bestCol + 0.5f;
            y = bestRow + 0.5f;
            return true;
        }
    }
}
