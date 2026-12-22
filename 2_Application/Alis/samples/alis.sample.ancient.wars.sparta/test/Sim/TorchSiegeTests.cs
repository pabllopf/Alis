//  --------------------------------------------------------------------------
//  File:TorchSiegeTests.cs
//  Alis Sample RTS - fire torch attacks and gradual structure degradation tests
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Covers thrown fire torches, ongoing building damage and repair response.</summary>
    public class TorchSiegeTests
    {
        /// <summary>Units throw a fire torch at buildings and walls, which keep degrading while burning unattended.</summary>
        /// <param name="defId">Structure definition attacked by the hoplite.</param>
        [Theory]
        [InlineData("wooden_wall")]
        [InlineData("stone_wall")]
        [InlineData("storehouse")]
        public void ShouldThrowFireTorchAndDegradeStructureOverTime(string defId)
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(20, 14));
            Building target = world.SpawnBuilding(defId, 1, 10, 6, true);
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 6.5f);
            world.DrainEvents();
            world.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { hoplite.Id }, TargetId = target.Id });

            bool lit = TestWorld.RunUntil(world, () => target.BurnTime > 0f, 8f);
            Assert.True(lit, "Attacking a building or wall must set it alight with a fire torch.");

            List<SimEvent> events = world.DrainEvents();
            Assert.Contains(events, e => e is AttackEvent attack && attack.TargetId == target.Id &&
                                         attack.TargetIsBuilding && attack.Torch);

            hoplite.IsDead = true;
            world.Step();
            float hpAfterTorch = target.Hp;
            Assert.True(TestWorld.RunUntil(world, () => target.IsDead || target.Hp < hpAfterTorch - 1f, 2.5f),
                "An unrepaired burning structure must gradually lose health over time.");
        }

        /// <summary>An active repair puts out the fire and restores health for the remaining damage.</summary>
        [Fact]
        public void ShouldExtinguishFlamesAndRepairWhenWorkerRepairsBurningStructure()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(20, 14));
            Building storehouse = world.SpawnBuilding("storehouse", 0, 8, 6, true);
            Unit enemy = TestWorld.AddUnit(world, "hoplite", 1, 6.5f, 7.5f);
            world.Enqueue(new AttackCommand { PlayerId = 1, UnitIds = new[] { enemy.Id }, TargetId = storehouse.Id });
            Assert.True(TestWorld.RunUntil(world, () => storehouse.BurnTime > 0f, 8f),
                "The enemy hoplite must set the storehouse alight.");

            enemy.IsDead = true;
            world.Step();
            float hpBeforeFire = storehouse.Hp;
            Assert.True(TestWorld.RunUntil(world, () => storehouse.Hp < hpBeforeFire - 1f, 3f),
                "Unrepaired fire must keep degrading the building.");

            float damagedHp = storehouse.Hp;
            PlayerState player = world.Player(0);
            player.Wood = 500f;
            Unit worker = TestWorld.AddUnit(world, "helot", 0, 11.5f, 7.5f);
            world.Enqueue(new RepairCommand { PlayerId = 0, UnitIds = new[] { worker.Id }, BuildingId = storehouse.Id });

            Assert.True(TestWorld.RunUntil(world, () => storehouse.BurnTime <= 0f, 5f),
                "Repairing a burning building must smother the flames.");
            Assert.True(TestWorld.RunUntil(world, () => storehouse.Hp > damagedHp + 5f, 6f),
                "The worker must restore health after putting out the fire.");
            Assert.False(storehouse.IsBurning);
        }

        /// <summary>Burning timers and damage roundtrip through a save and evolve identically.</summary>
        [Fact]
        public void ShouldPreserveBurningStateAndTorchEvolutionAcrossSaveLoad()
        {
            GameDatabase database = TestWorld.Database();
            MissionDef mission = TestWorld.FlatMission(20, 14);
            SimWorld world = SimWorld.Create(database, mission, 4242UL);
            Building wall = world.SpawnBuilding("stone_wall", 1, 10, 6, true);
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 6.5f);
            world.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { hoplite.Id }, TargetId = wall.Id });
            Assert.True(TestWorld.RunUntil(world, () => wall.BurnTime > 0f, 8f));

            string json = SaveStore.SaveToJson(world, new SaveMetadata { MissionId = "test" }, out string hash);
            SimWorld loaded = SaveStore.LoadFromJson(json, database, out SaveMetadata metadata, mission);
            Assert.Equal(hash, SimHash.ComputeHex(loaded));
            Building loadedWall = TestWorld.FindBuilding(loaded, 1, "stone_wall");
            Assert.NotNull(loadedWall);
            Assert.Equal(wall.BurnTime, loadedWall.BurnTime);
            Assert.Equal(wall.Hp, loadedWall.Hp);

            TestWorld.Run(world, 4f);
            TestWorld.Run(loaded, 4f);
            Assert.Equal(SimHash.ComputeHex(world), SimHash.ComputeHex(loaded));
            Assert.True(loadedWall.Hp < loadedWall.MaxHp);
        }
    }
}
