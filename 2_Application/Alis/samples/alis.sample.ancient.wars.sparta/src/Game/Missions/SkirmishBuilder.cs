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
            if (string.IsNullOrEmpty(templateMissionId) || MissionCatalog.Find(templateMissionId) == null)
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

            AddStartingUnits(mission, db, humanFaction.Id, 0, humanCol, humanRow, used, width, height, 3, 2);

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
                string enemyBarracks = Barracks(enemyFactionId);
                mission.InitialBuildings.Add(new StartBuildingDef { Def = enemyMain, Owner = owner, Col = mainCol, Row = mainRow });
                int enemyBarracksCol = 0, enemyBarracksRow = 0;
                bool hasBarracks = TryPlaceBuilding(tiles, width, height, mission.Nodes, used, mainCol, mainRow, 3, 3, 6, out enemyBarracksCol, out enemyBarracksRow) ||
                                   TryPlaceBuilding(tiles, width, height, mission.Nodes, used, mainCol, mainRow, 3, 3, 16, out enemyBarracksCol, out enemyBarracksRow);
                if (hasBarracks)
                {
                    mission.InitialBuildings.Add(new StartBuildingDef { Def = enemyBarracks, Owner = owner, Col = enemyBarracksCol, Row = enemyBarracksRow });
                }

                AddStartingUnits(mission, db, enemyFactionId, owner, mainCol, mainRow, used, width, height, 2, 3);

                mission.Ais.Add(CreateAiConfig(db, enemyFactionId, owner, difficulty, mainCol + 2.5f, mainRow + 6.5f, i));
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
                case "egyptians": return new List<string> { "egyptian_battering_ram" };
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
        }

        private static bool FindUnitSpot(List<string> tiles, int width, int height, List<NodeDef> nodes, bool[,] used,
            int baseCol, int baseRow, ref int index, out float x, out float y)
        {
            x = 0f;
            y = 0f;
            int start = index;
            for (int step = 0; step < width * height; step++)
            {
                int attempt = (start + step) % (width * height);
                int ring = 1 + (attempt % 5);
                int slots = ring * 8;
                int slot = (attempt / 5) % slots;
                int dx;
                int dy;
                if (slot < ring * 2)
                {
                    dx = slot - ring;
                    dy = -ring;
                }
                else if (slot < ring * 4)
                {
                    dx = ring;
                    dy = slot - ring * 3;
                }
                else if (slot < ring * 6)
                {
                    dx = ring - (slot - ring * 4);
                    dy = ring;
                }
                else
                {
                    dx = -ring;
                    dy = ring - (slot - ring * 6);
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
                index = (attempt + 1) % (width * height);
                return true;
            }

            return false;
        }
    }
}
