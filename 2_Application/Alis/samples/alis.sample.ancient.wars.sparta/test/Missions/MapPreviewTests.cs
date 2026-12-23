//  --------------------------------------------------------------------------
//  File:MapPreviewTests.cs
//  Alis Sample RTS - custom battle map preview data tests
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Missions
{
    /// <summary>Verifies that the custom-battle preview matches the generated skirmish map and bases.</summary>
    public class MapPreviewTests
    {
        /// <summary>The preview mirrors terrain, resource counts and placed starting bases for every custom map.</summary>
        [Fact]
        public void BuildPreview_ShouldMatchGeneratedSkirmishMapResourcesAndBases()
        {
            GameDatabase db = TestWorld.Database();
            foreach (CustomMapInfo map in FrontEndCatalog.AllMaps)
            {
                int opponents = map.Players - 1;
                string[] factions = Enumerable.Repeat("persians", opponents).ToArray();
                int[] teams = Enumerable.Repeat(0, opponents).ToArray();
                SkirmishPreview preview = SkirmishBuilder.BuildPreview(db, map.MissionId, "lacedaemonians",
                    opponents, 0, factions, 0, teams);
                MissionDef mission = SkirmishBuilder.Build(db, map.MissionId, "lacedaemonians", "normal",
                    opponents, 0, factions, 0, teams);

                Assert.Equal(mission.Map.MapId, preview.MapId);
                Assert.Equal(mission.Map.Width, preview.Width);
                Assert.Equal(mission.Map.Height, preview.Height);
                Assert.Equal(mission.Map.ChunkSize, preview.ChunkSize);
                Assert.Equal(mission.Map.Tiles, preview.Tiles);
                Assert.Equal(mission.Nodes.Count(n => n.Kind == "wood"), preview.WoodNodeCount);
                Assert.Equal(mission.Nodes.Count(n => n.Kind == "gold"), preview.GoldNodeCount);
                Assert.Equal(mission.Nodes.Count(n => n.Kind == "hunt"), preview.HuntNodeCount);
                Assert.Equal(mission.Nodes.Count, preview.Resources.Count);

                HashSet<int> owners = new HashSet<int>();
                List<(int Col, int Row)> bases = new List<(int, int)>();
                foreach (StartBuildingDef start in mission.InitialBuildings)
                {
                    if (!owners.Add(start.Owner))
                    {
                        continue;
                    }

                    List<SkirmishPreviewBase> matching = preview.Bases.Where(b => b.OwnerId == start.Owner).ToList();
                    Assert.Single(matching);
                    SkirmishPreviewBase previewBase = matching[0];
                    Assert.Equal(start.Col, previewBase.Col);
                    Assert.Equal(start.Row, previewBase.Row);
                    Assert.Equal(start.Owner == 0, previewBase.IsHuman);
                    Assert.False(string.IsNullOrEmpty(previewBase.FactionId));
                    Assert.InRange(previewBase.Col + previewBase.Width, 1, preview.Width);
                    Assert.InRange(previewBase.Row + previewBase.Height, 1, preview.Height);
                    bases.Add((previewBase.Col, previewBase.Row));
                }

                Assert.Equal(opponents + 1, preview.Bases.Count);
                Assert.Equal(preview.Bases.Count, bases.Distinct().Count());
            }
        }

        /// <summary>Changing the number of configured opponents adds their deterministic bases to the preview.</summary>
        [Fact]
        public void BuildPreview_ShouldFollowConfiguredOpponentCount()
        {
            GameDatabase db = TestWorld.Database();
            SkirmishPreview solo = SkirmishBuilder.BuildPreview(db, "waterway", "lacedaemonians", 0);
            SkirmishPreview battle = SkirmishBuilder.BuildPreview(db, "waterway", "lacedaemonians", 3);
            Assert.Single(solo.Bases);
            Assert.Equal(4, battle.Bases.Count);
            Assert.True(solo.WoodNodeCount > 0);
            Assert.True(solo.GoldNodeCount > 0);
            Assert.True(solo.HuntNodeCount > 0);
            Assert.Equal(0, solo.Bases[0].OwnerId);
            Assert.True(solo.Bases[0].IsHuman);
            for (int owner = 1; owner < battle.Bases.Count; owner++)
            {
                Assert.Equal(owner, battle.Bases[owner].OwnerId);
                Assert.False(battle.Bases[owner].IsHuman);
            }
        }
    }
}
