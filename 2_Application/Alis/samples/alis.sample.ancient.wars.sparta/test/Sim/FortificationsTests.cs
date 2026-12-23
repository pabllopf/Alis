//  --------------------------------------------------------------------------
//  File:FortificationsTests.cs
//  Alis Sample RTS - connected walls, toggled gates and garrisoned wall towers
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Verifies wall connection masks, gate states and wall-tower placement, garrisons and volleys.</summary>
    public class FortificationsTests
    {
        /// <summary>Four-neighbour masks identify straights, corners, junctions and isolated wall tiles.</summary>
        [Fact]
        public void WallConnectionMasks_ShouldDescribeConnectedStraightsCornersAndJunctions()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(20, 14));
            Building center = world.SpawnBuilding("stone_wall", 0, 10, 6, true);
            Building north = world.SpawnBuilding("stone_wall", 0, 10, 5, true);
            Building east = world.SpawnBuilding("stone_wall", 0, 11, 6, true);
            Building south = world.SpawnBuilding("stone_wall", 0, 10, 7, true);
            Building west = world.SpawnBuilding("stone_wall", 0, 9, 6, true);

            Assert.Equal(15, world.WallConnectionMask(center));
            Assert.Equal(SimWorld.WallConnectionSouth, world.WallConnectionMask(north));
            Assert.Equal(SimWorld.WallConnectionWest, world.WallConnectionMask(east));
            Assert.Equal(SimWorld.WallConnectionNorth, world.WallConnectionMask(south));
            Assert.Equal(SimWorld.WallConnectionEast, world.WallConnectionMask(west));

            Building isolated = world.SpawnBuilding("wooden_wall", 0, 14, 10, true);
            Assert.Equal(0, world.WallConnectionMask(isolated));

            // Enemy walls do not connect to player fortifications.
            Building enemy = world.SpawnBuilding("stone_wall", 1, 13, 10, true);
            Assert.Equal(0, world.WallConnectionMask(isolated));
            Assert.Equal(0, world.WallConnectionMask(enemy));
            Assert.Equal(8, SimWorld.WallConnectionWest);
        }

        /// <summary>Closed gates block enemies while open gates let everyone pass through movement and physics.</summary>
        [Fact]
        public void GateToggle_ShouldOpenAndCloseMovementPhysicsAndSurviveSaveLoad()
        {
            GameDatabase db = TestWorld.Database();
            MissionDef mission = TestWorld.FlatMission(20, 14);
            SimWorld world = SimWorld.Create(db, mission, 321UL);
            Building gate = world.SpawnBuilding("gate", 0, 10, 7, true);
            Unit owner = TestWorld.AddUnit(world, "hoplite", 0, 7.5f, 7.5f);
            Unit enemy = TestWorld.AddUnit(world, "hoplite", 1, 8.5f, 7.5f);
            owner.Stance = Stance.Passive;
            enemy.Stance = Stance.Passive;
            world.Step();

            Assert.False(gate.GateOpen);
            Assert.True(world.IsCellWalkableFor(owner, 10, 7));
            Assert.False(world.IsCellWalkableFor(enemy, 10, 7));
            Assert.False(world.Physics.IsLineWalkableFor(enemy, new System.Numerics.Vector2(8.5f, 7.5f), new System.Numerics.Vector2(11.5f, 7.5f)));

            string closedHash = SimHash.ComputeHex(world);
            world.Enqueue(new ToggleGateCommand { PlayerId = 0, BuildingId = gate.Id });
            world.Step();
            Assert.True(gate.GateOpen);
            Assert.True(world.IsCellWalkableFor(enemy, 10, 7));
            Assert.True(world.Physics.IsLineWalkableFor(enemy, new System.Numerics.Vector2(8.5f, 7.5f), new System.Numerics.Vector2(11.5f, 7.5f)));
            Assert.NotEqual(closedHash, SimHash.ComputeHex(world));

            string json = SaveStore.SaveToJson(world, new SaveMetadata { MissionId = "test" }, out string hash);
            SimWorld loaded = SaveStore.LoadFromJson(json, db, out _, mission);
            Assert.Equal(hash, SimHash.ComputeHex(loaded));
            Building loadedGate = TestWorld.FindBuilding(loaded, 0, "gate");
            Assert.NotNull(loadedGate);
            Assert.True(loadedGate.GateOpen);
            Unit loadedEnemy = loaded.Units.Single(u => u.Id == enemy.Id);
            Assert.True(loaded.IsCellWalkableFor(loadedEnemy, 10, 7));
            Assert.True(loaded.Physics.IsLineWalkableFor(loadedEnemy, new System.Numerics.Vector2(8.5f, 7.5f), new System.Numerics.Vector2(11.5f, 7.5f)));

            loaded.Enqueue(new ToggleGateCommand { PlayerId = 0, BuildingId = loadedGate.Id });
            loaded.Step();
            Assert.False(loadedGate.GateOpen);
            Assert.False(loaded.IsCellWalkableFor(loadedEnemy, 10, 7));
            Assert.False(loaded.Physics.IsLineWalkableFor(loadedEnemy, new System.Numerics.Vector2(8.5f, 7.5f), new System.Numerics.Vector2(11.5f, 7.5f)));
        }

        /// <summary>Watchtowers require an owned completed wall, replace it, and finish construction with a worker.</summary>
        [Fact]
        public void TowerPlacement_ShouldRequireOwnedCompletedWallAndReplaceIt()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(20, 14));
            world.Player(0).Wood = 200;
            world.Player(0).Gold = 200;
            Unit worker = TestWorld.AddUnit(world, "helot", 0, 9.5f, 7.5f);
            Building prerequisite = world.SpawnBuilding("stone_wall", 0, 14, 7, true);

            // Empty ground and enemy-owned walls are rejected without spending resources.
            world.Enqueue(new PlaceBuildingCommand { PlayerId = 0, DefId = "watchtower", Col = 10, Row = 7 });
            world.Step();
            Assert.Null(TestWorld.FindBuilding(world, 0, "watchtower"));
            Assert.Equal(200f, world.Player(0).Wood);
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "place.tower_needs_wall");

            Building enemyWall = world.SpawnBuilding("stone_wall", 1, 12, 9, true);
            world.Enqueue(new PlaceBuildingCommand { PlayerId = 0, DefId = "watchtower", Col = 12, Row = 9 });
            world.Step();
            Assert.Null(TestWorld.FindBuilding(world, 0, "watchtower"));
            Assert.True(world.TryGetBuilding(enemyWall.Id, out _));

            // Incomplete own wall is rejected too.
            Building unfinished = world.SpawnBuilding("wooden_wall", 0, 16, 7, false);
            world.Enqueue(new PlaceBuildingCommand { PlayerId = 0, DefId = "watchtower", Col = 16, Row = 7 });
            world.Step();
            Assert.Null(TestWorld.FindBuilding(world, 0, "watchtower"));
            Assert.True(world.TryGetBuilding(unfinished.Id, out _));

            // A completed own wall unlocks and accepts the tower.
            Building ownWall = world.SpawnBuilding("stone_wall", 0, 10, 7, true);
            world.Enqueue(new PlaceBuildingCommand { PlayerId = 0, DefId = "watchtower", Col = 10, Row = 7 });
            world.Step();
            Building tower = TestWorld.FindBuilding(world, 0, "watchtower");
            Assert.NotNull(tower);
            Assert.False(tower.Complete);
            Assert.False(world.TryGetBuilding(ownWall.Id, out _));
            Assert.True(world.TryGetBuilding(prerequisite.Id, out _));
            Assert.Equal(0, world.WallConnectionMask(tower));
            Assert.False(world.TryGetTowerBase(world.Player(0), 10, 7, out _));

            bool completed = TestWorld.RunUntil(world, () => tower.Complete, 25f);
            Assert.True(completed, "The automatically assigned helot should finish the watchtower.");
            Assert.Equal(world.Map.BuildingAt(10, 7), tower.Id);
            Assert.Equal(4, tower.Def.GarrisonCapacity);
            Assert.True(tower.Def.IsTower);
            Assert.False(worker.IsDead);
        }

        /// <summary>Garrisoned units shelter in the tower, stop acting, let it fire, and survive save/load and release.</summary>
        [Fact]
        public void GarrisonedTower_ShouldFireVolleysAndReleaseUnitsWithDeterministicSave()
        {
            GameDatabase db = TestWorld.Database();
            MissionDef mission = TestWorld.FlatMission(20, 14);
            SimWorld world = SimWorld.Create(db, mission, 909UL);
            world.SpawnBuilding("stone_wall", 0, 10, 6, true);
            Building tower = world.SpawnBuilding("watchtower", 0, 10, 7, true);
            Unit guardian = TestWorld.AddUnit(world, "hoplite", 0, 12.5f, 7.5f);
            Unit enemy = TestWorld.AddUnit(world, "persian_spearman", 1, 13.5f, 7.5f);
            guardian.Stance = Stance.Passive;
            enemy.Stance = Stance.Passive;
            world.UpdateVisibility();

            world.Enqueue(new GarrisonCommand { PlayerId = 0, BuildingId = tower.Id, UnitIds = new[] { guardian.Id } });
            world.Step();
            Assert.Equal(tower.Id, guardian.GarrisonBuildingId);
            Assert.Contains(guardian.Id, tower.Garrison);
            Assert.Equal(tower.Center, guardian.Pos);
            Assert.Null(world.Physics.GetUnitBody(guardian.Id));
            Assert.False(world.CanUnitAct(guardian));
            Assert.True(world.WallConnectionMask(tower) == SimWorld.WallConnectionNorth);

            float enemyHp = enemy.Hp;
            TestWorld.Run(world, 2f);
            Assert.True(enemy.Hp < enemyHp || enemy.IsDead, "A garrisoned tower should shoot enemies within range.");
            Assert.True(tower.AttackCooldown >= 0f);

            string json = SaveStore.SaveToJson(world, new SaveMetadata { MissionId = "test" }, out string hash);
            SimWorld loaded = SaveStore.LoadFromJson(json, db, out _, mission);
            Assert.Equal(hash, SimHash.ComputeHex(loaded));
            Building loadedTower = TestWorld.FindBuilding(loaded, 0, "watchtower");
            Unit loadedGuardian = loaded.Units.Single(u => u.Id == guardian.Id);
            Assert.NotNull(loadedTower);
            Assert.Contains(guardian.Id, loadedTower.Garrison);
            Assert.Equal(tower.Id, loadedGuardian.GarrisonBuildingId);
            Assert.Equal(tower.AttackCooldown, loadedTower.AttackCooldown, 3);
            Assert.Null(loaded.Physics.GetUnitBody(guardian.Id));

            TestWorld.Run(world, 1.5f);
            TestWorld.Run(loaded, 1.5f);
            Assert.Equal(SimHash.ComputeHex(world), SimHash.ComputeHex(loaded));

            loaded.Enqueue(new GarrisonCommand { PlayerId = 0, BuildingId = loadedTower.Id, Ungarrison = true });
            loaded.Step();
            Assert.Empty(loadedTower.Garrison);
            Assert.Equal(-1, loadedGuardian.GarrisonBuildingId);
            Assert.False(loadedGuardian.IsGarrisoned);
            Assert.NotNull(loaded.Physics.GetUnitBody(guardian.Id));
            Assert.True(System.MathF.Abs(loadedGuardian.Pos.X - loadedTower.Center.X) <= 5.5f);
            Assert.True(System.MathF.Abs(loadedGuardian.Pos.Y - loadedTower.Center.Y) <= 5.5f);
            Assert.True(loaded.CanUnitAct(loadedGuardian));
        }

        /// <summary>Destroying a occupied tower releases its garrison instead of leaving units hidden forever.</summary>
        [Fact]
        public void DestroyedTower_ShouldReleaseItsGarrison()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(20, 14));
            Building tower = world.SpawnBuilding("watchtower", 0, 10, 7, true);
            Unit guardian = TestWorld.AddUnit(world, "hoplite", 0, 12.5f, 7.5f);
            Unit artillery = TestWorld.AddCrewedUnit(world, "stationary_bow", 0, 13.5f, 8.5f);
            guardian.Stance = Stance.Passive;
            world.Enqueue(new GarrisonCommand { PlayerId = 0, BuildingId = tower.Id, UnitIds = new[] { guardian.Id, artillery.Id } });
            world.Step();
            Assert.Equal(2, tower.Garrison.Count);

            Unit attacker = TestWorld.AddUnit(world, "hoplite", 1, 11.5f, 7.5f);
            world.Enqueue(new AttackCommand { PlayerId = 1, UnitIds = new[] { attacker.Id }, TargetId = tower.Id });
            tower.Hp = 0.5f;
            bool destroyed = TestWorld.RunUntil(world, () => tower.IsDead, 12f);
            Assert.True(destroyed, "The attacker should destroy the weakened tower.");
            Assert.Empty(tower.Garrison);
            Assert.Equal(-1, guardian.GarrisonBuildingId);
            Assert.Equal(-1, artillery.GarrisonBuildingId);
            Assert.NotNull(world.Physics.GetUnitBody(guardian.Id));
            Assert.NotNull(world.Physics.GetUnitBody(artillery.Id));
        }
    }
}
