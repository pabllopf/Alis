//  --------------------------------------------------------------------------
//  File:QueueAndFeedbackTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests queue cancellation refunds and positioned alert events for UI feedback.</summary>
    public class QueueAndFeedbackTests
    {
        /// <summary>Cancelling a custom training order refunds resources and restores the consumed loot stock.</summary>
        [Fact]
        public void ShouldRefundResourcesAndRestoreStockWhenCancellingQueueEntry()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            PlayerState player = world.Player(0);
            player.Gold = 500;
            player.Wood = 500;
            player.Food = 500;
            player.AvailableEquipment.Add("war_axe");
            UnitDesigner.AddStock(player, "war_axe");
            Building barracks = world.SpawnBuilding("barracks", 0, 8, 4, true);
            world.Enqueue(new TrainUnitCommand
            {
                PlayerId = 0,
                BuildingId = barracks.Id,
                UnitDefId = "hoplite",
                Loadout = new Loadout("war_axe", string.Empty, string.Empty)
            });
            world.Step();
            Assert.Equal(0, player.LootStockOf("war_axe"));
            Assert.Equal(465f, player.Gold, 2);
            Assert.Equal(420f, player.Food, 2);

            world.Enqueue(new CancelQueueCommand { PlayerId = 0, BuildingId = barracks.Id, QueueIndex = 0 });
            world.Step();

            Assert.Empty(barracks.Queue);
            Assert.Equal(1, player.LootStockOf("war_axe"));
            Assert.Equal(500f, player.Gold, 1);
            Assert.Equal(500f, player.Food, 1);
            Assert.Equal(500f, player.Wood, 1);
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "notify.queue_cancelled");
        }

        /// <summary>Cancelling a research entry refunds its gold and wood and leaves the tech unresearched.</summary>
        [Fact]
        public void ShouldRefundResearchAndCraftCostsWhenCancelled()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            PlayerState player = world.Player(0);
            player.Gold = 500;
            player.Wood = 500;
            player.Food = 500;
            Building workshop = world.SpawnBuilding("workshop", 0, 8, 4, true);
            Unit worker = TestWorld.AddUnit(world, "helot", 0, 10.5f, 5.5f);
            world.Enqueue(new ResearchCommand { PlayerId = 0, BuildingId = workshop.Id, TechId = "axe_forge" });
            world.Enqueue(new AssignWorkerCommand { PlayerId = 0, UnitIds = new[] { worker.Id }, BuildingId = workshop.Id });
            Assert.True(TestWorld.RunUntil(world, () => worker.State == UnitState.Working, 10f));
            TestWorld.Run(world, 1f);
            int spentGold = (int) (500f - player.Gold);
            int spentWood = (int) (500f - player.Wood);
            Assert.True(spentGold >= 40 && spentWood >= 25);

            world.Enqueue(new CancelQueueCommand { PlayerId = 0, BuildingId = workshop.Id, QueueIndex = 0 });
            world.Step();

            Assert.Empty(workshop.Queue);
            Assert.False(player.Techs.Contains("axe_forge"));
            Assert.Equal(500f, player.Gold, 1);
            Assert.Equal(500f, player.Wood, 1);
        }

        /// <summary>Positioned alerts carry their world position and severity for minimap pings.</summary>
        [Fact]
        public void ShouldEmitPositionedAlertWithWorldCoordinates()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(20, 14));
            world.AlertAt(new Vector2(3.4f, 5.6f), "alert.building_under_attack", AlertKind.Danger, "Test");

            AlertEvent alert = world.DrainEvents().OfType<AlertEvent>().Single();

            Assert.True(alert.HasWorldPosition);
            Assert.Equal(new Vector2(3.4f, 5.6f), alert.WorldPosition);
            Assert.Equal(AlertKind.Danger, alert.Kind);
            Assert.Equal("alert.building_under_attack", alert.Key);
        }
    }
}
