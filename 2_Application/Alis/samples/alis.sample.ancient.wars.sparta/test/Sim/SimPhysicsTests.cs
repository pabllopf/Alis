//  --------------------------------------------------------------------------
//  File:SimPhysicsTests.cs
//  Tests for the Alis.Core.Physic integration in the sample simulation
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Covers game physics bodies, static colliders, filtering, raycasts and soft separation.</summary>
    public class SimPhysicsTests
    {
        /// <summary>Physics raycasts filter walls by cross-wall rules and gates by owner and allies.</summary>
        [Fact]
        public void ShouldFilterWallsGatesAndCrossWallUnitsWithPhysicsRayCasts()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(20, 14));
            Unit owner = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 6.5f);
            Unit enemy = TestWorld.AddUnit(world, "hoplite", 1, 8.5f, 6.5f);
            Unit tower = TestWorld.AddUnit(world, "siege_tower", 0, 8.5f, 6.5f);
            Vector2 from = new Vector2(8.5f, 6.5f);
            Vector2 to = new Vector2(12.5f, 6.5f);

            Building wall = world.SpawnBuilding("stone_wall", 0, 10, 6, true);
            Assert.False(world.Physics.IsLineWalkableFor(owner, from, to));
            Assert.False(world.Physics.IsLineWalkableFor(enemy, from, to));
            Assert.True(world.Physics.IsLineWalkableFor(tower, from, to));

            world.Physics.RemoveBuilding(wall.Id);
            Assert.True(world.Physics.IsLineWalkableFor(owner, from, to));

            Vector2 gateFrom = new Vector2(8.5f, 8.5f);
            Vector2 gateTo = new Vector2(12.5f, 8.5f);
            Unit gateOwner = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 8.5f);
            Unit gateEnemy = TestWorld.AddUnit(world, "hoplite", 1, 8.5f, 8.5f);
            Unit gateTower = TestWorld.AddUnit(world, "siege_tower", 1, 8.5f, 8.5f);
            world.SpawnBuilding("gate", 0, 10, 8, true);

            Assert.True(world.Physics.IsLineWalkableFor(gateOwner, gateFrom, gateTo));
            Assert.False(world.Physics.IsLineWalkableFor(gateEnemy, gateFrom, gateTo));
            Assert.False(world.Physics.IsLineWalkableFor(gateTower, gateFrom, gateTo));
        }

        /// <summary>Water and land static fixtures block land units and ships respectively while allowing their own domain.</summary>
        [Fact]
        public void ShouldFilterWaterAndLandTerrainCollidersForShipsAndLandUnits()
        {
            MissionDef mission = TestWorld.FlatMission(20, 14);
            mission.Map.Tiles[12] = new string('~', 20);
            SimWorld world = TestWorld.Create(mission);
            Unit barge = TestWorld.AddUnit(world, "barge", 0, 5.5f, 12.5f);
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 5.5f, 10.5f);

            Assert.True(world.Physics.IsLineWalkableFor(barge, new Vector2(5.5f, 12.5f), new Vector2(10.5f, 12.5f)));
            Assert.False(world.Physics.IsLineWalkableFor(barge, new Vector2(5.5f, 12.5f), new Vector2(5.5f, 10.5f)));
            Assert.False(world.Physics.IsLineWalkableFor(hoplite, new Vector2(5.5f, 10.5f), new Vector2(5.5f, 12.5f)));
            Assert.True(world.Physics.IsLineWalkableFor(hoplite, new Vector2(5.5f, 10.5f), new Vector2(10.5f, 10.5f)));
        }

        /// <summary>Overlapping friendly units are softly separated by the physics contact callback without blocking movement.</summary>
        [Fact]
        public void ShouldSeparateOverlappingUnitsSoftlyUsingPhysicsContacts()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(20, 14));
            Unit a = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 8.5f);
            Unit b = TestWorld.AddUnit(world, "psiloi", 0, 12.5f, 8.5f);
            a.Stance = Stance.Passive;
            b.Stance = Stance.Passive;
            b.Pos = a.Pos + new Vector2(0.1f, 0f);
            float initial = Vector2.Distance(a.Pos, b.Pos);
            Assert.True(initial < 0.2f);

            for (int i = 0; i < 20; i++)
            {
                world.Step();
            }

            float separated = Vector2.Distance(a.Pos, b.Pos);
            Assert.True(separated > initial + 0.4f, $"Units should be pushed apart softly (initial={initial:0.00}, separated={separated:0.00}).");
            Assert.InRange(separated, 0.6f, 0.7f);
        }

        /// <summary>Node and building colliders enter and leave the physics broadphase with their map state.</summary>
        [Fact]
        public void ShouldSynchronizeNodeAndBuildingCollidersWithMapState()
        {
            MissionDef mission = TestWorld.FlatMission(20, 14);
            TestWorld.AddWoodNode(mission, 10, 6);
            SimWorld world = TestWorld.Create(mission);
            Unit scout = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 6.5f);
            Vector2 from = new Vector2(8.5f, 6.5f);
            Vector2 to = new Vector2(12.5f, 6.5f);
            Assert.Equal(4, world.Physics.StaticBodyCount);

            Assert.False(world.Physics.IsLineWalkableFor(scout, from, to));
            ResourceNode node = world.Nodes.Single(n => n.Col == 10 && n.Row == 6);
            world.Physics.RemoveNode(node.Id);
            Assert.Equal(3, world.Physics.StaticBodyCount);
            Assert.True(world.Physics.IsLineWalkableFor(scout, from, to));

            Building building = world.SpawnBuilding("storehouse", 0, 10, 6, true);
            Assert.Equal(4, world.Physics.StaticBodyCount);
            Assert.False(world.Physics.IsLineWalkableFor(scout, from, to));
            world.Physics.RemoveBuilding(building.Id);
            Assert.Equal(3, world.Physics.StaticBodyCount);
            Assert.True(world.Physics.IsLineWalkableFor(scout, from, to));
        }
    }
}
