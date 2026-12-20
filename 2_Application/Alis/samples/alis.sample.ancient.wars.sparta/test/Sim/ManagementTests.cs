//  --------------------------------------------------------------------------
//  File:ManagementTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests workshop staffing, repair orders, auto-repair and hunting nodes.</summary>
    public class ManagementTests
    {
        /// <summary>Research and crafting wait without a worker and advance faster with two workers.</summary>
        [Fact]
        public void ShouldRequireWorkshopWorkersAndSpeedUpWithTwo()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            PlayerState player = world.Player(0);
            player.Gold = 500;
            player.Wood = 500;
            player.Food = 500;
            Building taller = world.SpawnBuilding("taller", 0, 8, 4, true);
            Unit first = TestWorld.AddUnit(world, "ilota", 0, 10.5f, 5.5f);
            Unit second = TestWorld.AddUnit(world, "ilota", 0, 10.5f, 6.5f);

            world.Enqueue(new ResearchCommand { PlayerId = 0, BuildingId = taller.Id, TechId = "forja_hachas" });
            world.Step();
            Assert.Single(taller.Queue);
            TestWorld.Run(world, 2f);
            Assert.False(player.Techs.Contains("forja_hachas"));
            Assert.Equal(14f, taller.Queue[0].Remaining, 2);

            world.Enqueue(new AssignWorkerCommand { PlayerId = 0, UnitIds = new[] { first.Id }, BuildingId = taller.Id });
            Assert.True(TestWorld.RunUntil(world, () => first.State == UnitState.Working, 10f));
            Assert.True(TestWorld.RunUntil(world, () => player.Techs.Contains("forja_hachas"), 25f));

            world.Enqueue(new CraftCommand { PlayerId = 0, BuildingId = taller.Id, EquipmentId = "hacha" });
            world.Enqueue(new AssignWorkerCommand { PlayerId = 0, UnitIds = new[] { second.Id }, BuildingId = taller.Id });
            Assert.True(TestWorld.RunUntil(world, () => second.State == UnitState.Working, 10f));
            Assert.Equal(2, taller.Workers.Count);
            float remainingBefore = taller.Queue[0].Remaining;
            TestWorld.Run(world, 1f);
            Assert.True(taller.Queue.Count == 0 || taller.Queue[0].Remaining <= remainingBefore - 1.4f);

            Assert.True(TestWorld.RunUntil(world, () => player.AvailableEquipment.Contains("hacha"), 15f));
        }

        /// <summary>Repair restores a damaged building, spends wood and stops once full.</summary>
        [Fact]
        public void ShouldRepairDamagedBuildingWithWoodWhenWorkerIsOrdered()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            PlayerState player = world.Player(0);
            player.Wood = 200;
            Building almacen = world.SpawnBuilding("almacen", 0, 8, 4, true);
            almacen.Hp = 80f;
            Unit worker = TestWorld.AddUnit(world, "ilota", 0, 10.5f, 5.5f);
            float woodBefore = player.Wood;

            world.Enqueue(new RepairCommand { PlayerId = 0, UnitIds = new[] { worker.Id }, BuildingId = almacen.Id });
            Assert.True(TestWorld.RunUntil(world, () => almacen.Hp > 85f, 10f), "The worker should repair the building.");
            Assert.True(player.Wood < woodBefore);
            Assert.True(TestWorld.RunUntil(world, () => almacen.Hp >= almacen.MaxHp - 0.01f, 20f));
            Assert.True(TestWorld.RunUntil(world, () => worker.Order == UnitOrder.None, 2f));

            world.DrainEvents();
            world.Enqueue(new RepairCommand { PlayerId = 0, UnitIds = new[] { worker.Id }, BuildingId = almacen.Id });
            world.Step();
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "alert.building_not_damaged");
        }

        /// <summary>Idle workers with auto-repair enabled head to nearby damaged buildings.</summary>
        [Fact]
        public void ShouldAutoRepairNearbyDamagedBuildingWhenEnabled()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            PlayerState player = world.Player(0);
            player.Wood = 200;
            player.AutoRepair = true;
            Building granja = world.SpawnBuilding("granja", 0, 8, 4, true);
            granja.Hp = 20f;
            Unit worker = TestWorld.AddUnit(world, "ilota", 0, 10.5f, 5.5f);

            TestWorld.Run(world, 5f);

            Assert.True(granja.Hp > 20f);
            Assert.True(worker.Order == UnitOrder.Repair || granja.Hp >= granja.MaxHp - 0.01f);
        }

        /// <summary>Hunters gather food from animal nodes and carry it to the nearest drop-off.</summary>
        [Fact]
        public void ShouldHuntAnimalsForFoodAndDepositAtDropoff()
        {
            MissionDef mission = TestWorld.FlatMission(20, 14);
            mission.Nodes.Add(new NodeDef { Kind = "hunt", Col = 8, Row = 5, Amount = 30 });
            SimWorld world = TestWorld.Create(mission);
            PlayerState player = world.Player(0);
            float initialFood = player.Food;
            float woodBefore = player.Wood;
            ResourceNode hunt = world.Nodes.Single(n => n.IsHunt);
            Unit worker = TestWorld.AddUnit(world, "ilota", 0, 8.5f, 6.5f);

            world.Enqueue(new HuntCommand { PlayerId = 0, UnitIds = new[] { worker.Id }, NodeId = hunt.Id });
            bool delivered = TestWorld.RunUntil(world, () => player.TotalFoodCollected >= 9f, 30f);

            Assert.True(delivered, "The hunter should deliver food to the drop-off.");
            Assert.True(player.Food >= initialFood + 8f);
            Assert.Equal(woodBefore, player.Wood);
            Assert.True(hunt.Amount < 30f);
        }
    }
}
