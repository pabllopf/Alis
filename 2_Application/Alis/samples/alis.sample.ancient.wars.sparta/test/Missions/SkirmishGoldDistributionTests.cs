//  --------------------------------------------------------------------------
//  File:SkirmishGoldDistributionTests.cs
//  Alis Sample RTS - per-base gold deposits and fair AI mine placement in custom battles
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Missions
{
    /// <summary>Verifies that every custom-battle base gets a nearby gold deposit and AI mines it fairly.</summary>
    public class SkirmishGoldDistributionTests
    {
        /// <summary>Every base on every custom map has a dedicated gold deposit nearby that does not overlap structures.</summary>
        [Fact]
        public void Skirmish_ShouldPlaceGoldNodeNearEveryBase()
        {
            GameDatabase db = TestWorld.Database();
            foreach (CustomMapInfo map in FrontEndCatalog.AllMaps)
            {
                int opponents = map.Players - 1;
                MissionDef mission = SkirmishBuilder.Build(db, map.MissionId, "lacedaemonians", "normal", opponents, 0);
                Assert.Empty(db.ValidateMission(mission));
                SimWorld world = SimWorld.Create(db, mission, 5150UL);
                List<Building> bases = world.Buildings.Where(b => b.Def.PopCapBonus > 0).ToList();
                for (int owner = 0; owner <= opponents; owner++)
                {
                    Assert.Contains(bases, b => b.OwnerId == owner);
                }

                foreach (Building ownBase in bases)
                {
                    bool hasOwnNode = false;
                    foreach (ResourceNode node in world.Nodes)
                    {
                        if (!node.IsGold)
                        {
                            continue;
                        }

                        float ownDistance = Vector2.DistanceSquared(node.Center, ownBase.Center);
                        if (ownDistance > 16f * 16f)
                        {
                            continue;
                        }

                        bool closerToAnyOtherBase = false;
                        foreach (Building otherBase in bases)
                        {
                            if (otherBase.OwnerId != ownBase.OwnerId &&
                                Vector2.DistanceSquared(node.Center, otherBase.Center) < ownDistance)
                            {
                                closerToAnyOtherBase = true;
                                break;
                            }
                        }

                        if (!closerToAnyOtherBase)
                        {
                            hasOwnNode = true;
                            break;
                        }
                    }

                    string detail = string.Join("; ", world.Nodes.Where(n => n.IsGold).Select(n =>
                    {
                        float own = Vector2.Distance(n.Center, ownBase.Center);
                        float other = bases.Where(o => o.OwnerId != ownBase.OwnerId).Select(o => Vector2.Distance(n.Center, o.Center)).DefaultIfEmpty(float.MaxValue).Min();
                        return $"gold@{n.Col},{n.Row} own={own:0.0} other={other:0.0}";
                    }));
                    Assert.True(hasOwnNode,
                        $"{map.MissionId}: owner {ownBase.OwnerId} base=({ownBase.Col},{ownBase.Row}) has no nearby dedicated gold deposit. {detail}");
                }

                foreach (ResourceNode node in world.Nodes)
                {
                    foreach (Building building in world.Buildings)
                    {
                        Assert.False(building.ContainsCell(node.Col, node.Row),
                            $"{map.MissionId}: node {node.Kind}@{node.Col},{node.Row} overlaps {building.DefId}.");
                    }
                }
            }
        }

        /// <summary>The economic AI builds its gold mine on the deposit near its own base instead of the player's.</summary>
        [Fact]
        public void AiGoldMine_ShouldPreferOwnBaseGoldNode()
        {
            GameDatabase db = TestWorld.Database();
            MissionDef mission = SkirmishBuilder.Build(db, "sparta_plain", "lacedaemonians", "normal", 1, 0);
            mission.Players[1].Gold = 1000;
            mission.Players[1].Wood = 2000;
            mission.Players[1].Food = 2000;
            SimWorld world = SimWorld.Create(db, mission, 6161UL);
            Building humanBase = world.Buildings.First(b => !b.IsDead && b.OwnerId == 0 && b.Def.PopCapBonus > 0);
            Building aiBase = world.Buildings.First(b => !b.IsDead && b.OwnerId == 1 && b.Def.PopCapBonus > 0);
            bool builtMine = TestWorld.RunUntil(world, () =>
                world.Buildings.Any(b => !b.IsDead && b.OwnerId == 1 && b.Def != null && b.Def.RequiresGoldNode), 180f);
            Assert.True(builtMine, "The AI should build a gold mine in the custom battle.");
            Building mine = world.Buildings.First(b => !b.IsDead && b.OwnerId == 1 && b.Def != null && b.Def.RequiresGoldNode);
            Assert.True(world.NodesById.TryGetValue(mine.GoldNodeId, out ResourceNode node));
            float aiDistance = Vector2.DistanceSquared(node.Center, aiBase.Center);
            float humanDistance = Vector2.DistanceSquared(node.Center, humanBase.Center);
            Assert.True(aiDistance < humanDistance,
                $"AI mine at ({node.Col},{node.Row}) should be closer to its own base ({aiDistance:0}) than the player's ({humanDistance:0}).");
            Assert.True(aiDistance <= 16f * 16f);
        }
    }
}
