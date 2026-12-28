//  --------------------------------------------------------------------------
//  File:MapLayoutTests.cs
//  Alis Sample RTS - larger personalized map layouts, decorated terrain assets and connectivity
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using Alis.Core.Graphic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Missions
{
    /// <summary>Guards larger, unique and themed layouts for campaign and custom battle maps.</summary>
    public class MapLayoutTests
    {
        /// <summary>Campaign and custom battles use larger maps with unique map ids, tile grids and richer resources.</summary>
        [Fact]
        public void ShouldUseLargerUniqueMapsWithRicherResourceNodes()
        {
            GameDatabase db = TestWorld.Database();
            HashSet<string> mapIds = new HashSet<string>();
            HashSet<string> signatures = new HashSet<string>();

            foreach (MissionInfo info in MissionCatalog.Missions)
            {
                MissionDef mission = GameDatabase.LoadMission(info.Id);
                Assert.True(mission.Map.Width >= 48 && mission.Map.Height >= 40,
                    $"{info.Id} should be at least 48x40 but is {mission.Map.Width}x{mission.Map.Height}.");
                Assert.True(mapIds.Add(mission.Map.MapId), "Duplicated campaign map id " + mission.Map.MapId);
                Assert.True(signatures.Add(MapSignature(mission)), "Duplicated campaign tile layout " + info.Id);
                Assert.True(mission.Nodes.Count(n => n.Kind == "wood") >= 15, info.Id + " wood nodes");
                Assert.True(mission.Nodes.Count(n => n.Kind == "gold") >= 4, info.Id + " gold nodes");
                Assert.True(mission.Nodes.Count(n => n.Kind == "hunt") >= 5, info.Id + " hunt nodes");
                Assert.Contains("f", string.Concat(mission.Map.Tiles));
                Assert.Contains("#", string.Concat(mission.Map.Tiles));
            }

            int expectedCustomMaps = GameBuild.IsDebug ? 13 : 12;
            int expectedCustomTemplates = GameBuild.IsDebug ? 10 : 9;
            Assert.Equal(expectedCustomMaps, FrontEndCatalog.AllMaps.Select(m => m.MissionId).Distinct().Count());
            Assert.Equal(expectedCustomMaps, FrontEndCatalog.DistinctCustomMapCount());
            Assert.Equal(expectedCustomTemplates, MissionCatalog.CustomTemplates.Count);
            Assert.Equal(3, MissionCatalog.SpecialTemplates.Count);

            foreach (CustomMapInfo map in FrontEndCatalog.AllMaps)
            {
                MissionDef template = GameDatabase.LoadMission(map.MissionId);
                Assert.Empty(db.ValidateMission(template));
                if (map.Players >= 8)
                {
                    Assert.True(template.Map.Width >= 56 && template.Map.Height >= 40,
                        map.MissionId + " needs room for eight bases.");
                }
                else if (map.Players >= 6)
                {
                    Assert.True(template.Map.Width >= 48 && template.Map.Height >= 40,
                        map.MissionId + " needs room for six bases.");
                }
                else if (map.Players >= 4)
                {
                    Assert.True(template.Map.Width >= 48 && template.Map.Height >= 32,
                        map.MissionId + " needs room for four bases.");
                }
                else
                {
                    Assert.True(template.Map.Width >= 40 && template.Map.Height >= 32,
                        map.MissionId + " should be larger than the original 36x28 template.");
                }

                Assert.True(mapIds.Add(template.Map.MapId), "Duplicated custom map id " + template.Map.MapId);
                Assert.True(signatures.Add(MapSignature(template)), "Duplicated custom tile layout " + map.MissionId);
                Assert.True(template.Nodes.Count(n => n.Kind == "wood") >= 15, map.MissionId + " wood nodes");
                Assert.True(template.Nodes.Count(n => n.Kind == "gold") >= 4, map.MissionId + " gold nodes");
                Assert.True(template.Nodes.Count(n => n.Kind == "hunt") >= 5, map.MissionId + " hunt nodes");
                if (map.IsSpecial)
                {
                    Assert.NotNull(MissionCatalog.FindSpecialTemplate(map.MissionId));
                }
                else
                {
                    Assert.NotNull(MissionCatalog.FindCustomTemplate(map.MissionId));
                }
            }

            int expectedLayouts = GameBuild.IsDebug ? 25 : 24;
            Assert.Equal(expectedLayouts, mapIds.Count);
            Assert.Equal(expectedLayouts, signatures.Count);
        }

        /// <summary>Every unique map id has all its pre-rendered 256x256 terrain chunks embedded.</summary>
        [Fact]
        public void ShouldEmbedEveryTerrainChunkForEveryUniqueMap()
        {
            IEnumerable<MissionInfo> templates = MissionCatalog.Missions
                .Concat(MissionCatalog.CustomTemplates)
                .Concat(MissionCatalog.SpecialTemplates);
            HashSet<string> seen = new HashSet<string>();
            int chunks = 0;
            foreach (MissionInfo info in templates)
            {
                MissionDef mission = GameDatabase.LoadMission(info.Id);
                if (!seen.Add(mission.Map.MapId))
                {
                    continue;
                }

                int chunk = mission.Map.ChunkSize;
                int cols = (mission.Map.Width + chunk - 1) / chunk;
                int rows = (mission.Map.Height + chunk - 1) / chunk;
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        Image image = Image.LoadImageFromResources($"chunk_{mission.Map.MapId}_r{r}_c{c}.bmp");
                        Assert.True(image != null, $"Missing terrain chunk {mission.Map.MapId} r{r} c{c}.");
                        Assert.Equal(chunk * 32, image.Width);
                        Assert.Equal(chunk * 32, image.Height);
                        chunks++;
                    }
                }
            }

            Assert.Equal(GameBuild.IsDebug ? 25 : 24, seen.Count);
            Assert.Equal(GameBuild.IsDebug ? 748 : 685, chunks);
        }

        /// <summary>Main bases stay connected by walkable ground, using fords and causeways where needed.</summary>
        [Fact]
        public void ShouldKeepOpposingMainBasesConnectedOnEveryMap()
        {
            GameDatabase db = TestWorld.Database();
            IEnumerable<MissionInfo> templates = MissionCatalog.Missions
                .Concat(MissionCatalog.CustomTemplates)
                .Concat(MissionCatalog.SpecialTemplates);
            foreach (MissionInfo info in templates)
            {
                MissionDef mission = GameDatabase.LoadMission(info.Id);
                StartBuildingDef playerMain = mission.InitialBuildings.First(b => b.Owner == 0);
                StartBuildingDef enemyMain = mission.InitialBuildings.First(b => b.Owner == 1);
                BuildingDef playerDef = db.Building(playerMain.Def);
                BuildingDef enemyDef = db.Building(enemyMain.Def);
                (int Col, int Row) start = (playerMain.Col + playerDef.Width / 2, playerMain.Row + playerDef.Height / 2);
                (int Col, int Row) goal = (enemyMain.Col + enemyDef.Width / 2, enemyMain.Row + enemyDef.Height / 2);
                Assert.True(IsReachable(mission, start, goal),
                    $"{info.Id}: no walkable route from player base to enemy base on map {mission.Map.MapId}.");
            }
        }

        /// <summary>
        /// Maps the signature using the specified mission
        /// </summary>
        /// <param name="mission">The mission</param>
        /// <returns>The string</returns>
        private static string MapSignature(MissionDef mission)
        {
            return mission.Map.Width + "x" + mission.Map.Height + ":" + string.Join("|", mission.Map.Tiles);
        }

        /// <summary>
        /// Ises the reachable using the specified mission
        /// </summary>
        /// <param name="mission">The mission</param>
        /// <param name="start">The start</param>
        /// <param name="goal">The goal</param>
        /// <returns>The bool</returns>
        private static bool IsReachable(MissionDef mission, (int Col, int Row) start, (int Col, int Row) goal)
        {
            int width = mission.Map.Width;
            int height = mission.Map.Height;
            bool[,] seen = new bool[width, height];
            Queue<(int Col, int Row)> queue = new Queue<(int, int)>();
            seen[start.Col, start.Row] = true;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                (int col, int row) = queue.Dequeue();
                if (col == goal.Col && row == goal.Row)
                {
                    return true;
                }

                foreach ((int dx, int dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nx = col + dx;
                    int ny = row + dy;
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height || seen[nx, ny])
                    {
                        continue;
                    }

                    char terrain = mission.Map.Tiles[ny][nx];
                    if (terrain == '#' || terrain == '~')
                    {
                        continue;
                    }

                    seen[nx, ny] = true;
                    queue.Enqueue((nx, ny));
                }
            }

            return false;
        }
    }
}
