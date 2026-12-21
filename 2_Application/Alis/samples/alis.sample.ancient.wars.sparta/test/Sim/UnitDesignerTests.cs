//  --------------------------------------------------------------------------
//  File:UnitDesignerTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests the unit designer rules, variable costs and limited loot stock.</summary>
    public class UnitDesignerTests
    {
        /// <summary>Researched equipment adds its surcharge and time to a custom loadout.</summary>
        [Fact]
        public void ShouldAddSurchargeWhenPlanningCustomLoadoutWithResearchedAxe()
        {
            SimWorld world = TestWorld.Create();
            PlayerState player = world.Player(0);
            player.AvailableEquipment.Add("war_axe");
            UnitDef hoplite = world.Db.Unit("hoplite");
            BuildingDef barracks = world.Db.Building("barracks");

            UnitTrainPlan plan = UnitDesigner.Plan(world.Db, player, hoplite, barracks, new Loadout("war_axe", string.Empty, string.Empty), true);

            Assert.True(plan.IsValid, plan.ErrorKey);
            Assert.Equal(53, plan.Gold);
            Assert.Equal(13, plan.Wood);
            Assert.Equal(80, plan.Food);
            Assert.Equal(23f, plan.Seconds, 3);
            Assert.Empty(plan.StockPieces);
        }

        /// <summary>Default planning keeps the base unit cost and time unchanged.</summary>
        [Fact]
        public void ShouldKeepBaseCostWhenPlanningDefaultTraining()
        {
            SimWorld world = TestWorld.Create();
            UnitDef hoplite = world.Db.Unit("hoplite");

            UnitTrainPlan plan = UnitDesigner.Plan(world.Db, world.Player(0), hoplite, world.Db.Building("barracks"), default, false);

            Assert.True(plan.IsValid);
            Assert.Equal(35, plan.Gold);
            Assert.Equal(0, plan.Wood);
            Assert.Equal(20f, plan.Seconds, 3);
        }

        /// <summary>Loot stock is consumed first, avoids surcharges, and exhaustion falls back to researched gear or fails.</summary>
        [Fact]
        public void ShouldUseLootStockBeforeResearchedVersionAndFailWhenBothAreGone()
        {
            SimWorld world = TestWorld.Create();
            PlayerState player = world.Player(0);
            UnitDef hoplite = world.Db.Unit("hoplite");
            BuildingDef barracks = world.Db.Building("barracks");
            Loadout loadout = new Loadout("war_axe", string.Empty, string.Empty);
            UnitDesigner.AddStock(player, "war_axe");

            UnitTrainPlan fromStock = UnitDesigner.Plan(world.Db, player, hoplite, barracks, loadout, true);
            Assert.True(fromStock.IsValid, fromStock.ErrorKey);
            Assert.Equal(35, fromStock.Gold);
            Assert.Equal(0, fromStock.Wood);
            Assert.Equal(20f, fromStock.Seconds, 3);
            Assert.Equal(new[] { "war_axe" }, fromStock.StockPieces);

            UnitDesigner.ConsumeStock(player, fromStock);
            Assert.Equal(0, player.LootStockOf("war_axe"));

            UnitTrainPlan exhausted = UnitDesigner.Plan(world.Db, player, hoplite, barracks, loadout, true);
            Assert.False(exhausted.IsValid);
            Assert.Equal("alert.equipment_not_available", exhausted.ErrorKey);

            player.AvailableEquipment.Add("war_axe");
            UnitTrainPlan researched = UnitDesigner.Plan(world.Db, player, hoplite, barracks, loadout, true);
            Assert.True(researched.IsValid, researched.ErrorKey);
            Assert.Equal(53, researched.Gold);
        }

        /// <summary>Invalid slot combinations and ranged-building restrictions are rejected with alert keys.</summary>
        [Fact]
        public void ShouldRejectInvalidLoadoutsWhenPlanning()
        {
            SimWorld world = TestWorld.Create();
            PlayerState player = world.Player(0);
            UnitDef hoplite = world.Db.Unit("hoplite");
            BuildingDef range = world.Db.Building("archery_range");

            Assert.Equal("alert.loadout_not_editable",
                UnitDesigner.Plan(world.Db, player, world.Db.Unit("helot"), world.Db.Building("acropolis"), new Loadout("sword", string.Empty, string.Empty), true).ErrorKey);
            Assert.Equal("alert.loadout_primary_required",
                UnitDesigner.Plan(world.Db, player, hoplite, world.Db.Building("barracks"), new Loadout(string.Empty, string.Empty, string.Empty), true).ErrorKey);
            Assert.Equal("alert.no_shield_with_bow",
                UnitDesigner.Plan(world.Db, player, hoplite, range, new Loadout("short_bow", string.Empty, "aspis"), true).ErrorKey);
            Assert.Equal("alert.ranged_loadout_required",
                UnitDesigner.Plan(world.Db, player, hoplite, range, new Loadout("sword", string.Empty, string.Empty), true).ErrorKey);
            Assert.Equal("alert.weapon_two_slots",
                UnitDesigner.Plan(world.Db, player, hoplite, world.Db.Building("barracks"), new Loadout("sword", "sword", string.Empty), true).ErrorKey);

            UnitTrainPlan ranged = UnitDesigner.Plan(world.Db, player, hoplite, range, new Loadout("short_bow", string.Empty, string.Empty), true);
            Assert.True(ranged.IsValid, ranged.ErrorKey);
        }

        /// <summary>Training with a custom loadout charges variable cost, consumes stock and spawns the designed unit.</summary>
        [Fact]
        public void ShouldChargeCustomLoadoutAndSpawnDesignedUnitWhenTrained()
        {
            SimWorld world = TestWorld.Create();
            PlayerState player = world.Player(0);
            player.Gold = 500;
            player.Wood = 500;
            player.Food = 500;
            player.AvailableEquipment.Add("war_axe");
            Building barracks = world.SpawnBuilding("barracks", 0, 8, 5, true);

            world.Enqueue(new TrainUnitCommand
            {
                PlayerId = 0,
                BuildingId = barracks.Id,
                UnitDefId = "hoplite",
                Loadout = new Loadout("war_axe", string.Empty, string.Empty)
            });
            world.Step();

            Assert.Equal(447f, player.Gold, 3);
            Assert.Equal(487f, player.Wood, 3);
            Assert.Equal(420f, player.Food, 3);
            Assert.True(barracks.Queue.Single().HasCustomLoadout);
            Assert.Equal(23f, barracks.Queue.Single().Total, 3);

            Assert.True(TestWorld.RunUntil(world, () => TestWorld.FindUnit(world, 0, "hoplite") != null, 30f));
            Unit hoplite = TestWorld.FindUnit(world, 0, "hoplite");
            Assert.Equal("war_axe", hoplite.Loadout.Primary);
            Assert.Equal(string.Empty, hoplite.Loadout.Secondary);
            Assert.Equal(string.Empty, hoplite.Loadout.Shield);
        }

        /// <summary>Training from loot stock consumes the piece when the order is queued and is cheaper.</summary>
        [Fact]
        public void ShouldConsumeLootStockAtQueueTimeAndSkipSurcharge()
        {
            SimWorld world = TestWorld.Create();
            PlayerState player = world.Player(0);
            player.Gold = 500;
            player.Wood = 500;
            player.Food = 500;
            UnitDesigner.AddStock(player, "war_axe");
            Building barracks = world.SpawnBuilding("barracks", 0, 8, 5, true);

            world.Enqueue(new TrainUnitCommand
            {
                PlayerId = 0,
                BuildingId = barracks.Id,
                UnitDefId = "hoplite",
                Loadout = new Loadout("war_axe", string.Empty, string.Empty)
            });
            world.Step();

            Assert.Equal(465f, player.Gold, 3);
            Assert.Equal(500f, player.Wood, 3);
            Assert.Equal(0, player.LootStockOf("war_axe"));
            Assert.True(TestWorld.RunUntil(world, () => TestWorld.FindUnit(world, 0, "hoplite") != null, 25f));
            Assert.Equal("war_axe", TestWorld.FindUnit(world, 0, "hoplite").Loadout.Primary);
        }

        /// <summary>Equipping a loot-only piece consumes stock and warns when no copies remain.</summary>
        [Fact]
        public void ShouldConsumeStockWhenEquippingLootOnlyWeapon()
        {
            SimWorld world = TestWorld.Create();
            PlayerState player = world.Player(0);
            Unit first = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 8.5f);
            Unit second = TestWorld.AddUnit(world, "hoplite", 0, 9.5f, 8.5f);
            UnitDesigner.AddStock(player, "war_axe");

            world.Enqueue(new EquipCommand { PlayerId = 0, UnitIds = new[] { first.Id, second.Id }, Slot = "secondary", EquipmentId = "war_axe" });
            world.Step();
            Assert.Equal("war_axe", first.Loadout.Secondary);
            Assert.Equal(string.Empty, second.Loadout.Secondary);
            Assert.Equal(0, player.LootStockOf("war_axe"));
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "alert.equipment_stock_empty");
        }
        /// <summary>Two-handed weapons reject shields in the designer and clear them when equipped.</summary>
        [Fact]
        public void ShouldRejectShieldWithTwoHandedWeapon()
        {
            SimWorld world = TestWorld.Create();
            PlayerState player = world.Player(0);
            player.AvailableEquipment.Add("war_axe");
            UnitDef hoplite = world.Db.Unit("hoplite");
            BuildingDef barracks = world.Db.Building("barracks");

            UnitTrainPlan invalid = UnitDesigner.Plan(world.Db, player, hoplite, barracks, new Loadout("war_axe", string.Empty, "aspis"), true);
            Assert.False(invalid.IsValid);
            Assert.Equal("alert.no_shield_with_two_handed", invalid.ErrorKey);
            Assert.True(UnitDesigner.Plan(world.Db, player, hoplite, barracks, new Loadout("war_axe", string.Empty, string.Empty), true).IsValid);

            Unit unit = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 8.5f);
            world.Enqueue(new EquipCommand { PlayerId = 0, UnitIds = new[] { unit.Id }, Slot = "primary", EquipmentId = "war_axe" });
            world.Step();
            Assert.Equal("war_axe", unit.Loadout.Primary);
            Assert.Equal(string.Empty, unit.Loadout.Shield);
            world.DrainEvents();
            world.Enqueue(new EquipCommand { PlayerId = 0, UnitIds = new[] { unit.Id }, Slot = "shield", EquipmentId = "aspis" });
            world.Step();
            Assert.Equal(string.Empty, unit.Loadout.Shield);
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "alert.no_shield_with_two_handed");
        }

        /// <summary>Recovered loot can be sold individually or in batches of five at half value.</summary>
        [Fact]
        public void ShouldSellLootIndividuallyAndInBatchesOfFive()
        {
            SimWorld world = TestWorld.Create();
            PlayerState player = world.Player(0);
            player.Gold = 100f;
            for (int i = 0; i < 6; i++) UnitDesigner.AddStock(player, "war_axe");
            Assert.Equal(20, UnitDesigner.SellValue(world.Db.EquipmentById("war_axe")));

            world.Enqueue(new SellLootCommand { PlayerId = 0, EquipmentId = "war_axe", Amount = 5 });
            world.Step();
            Assert.Equal(1, player.LootStockOf("war_axe"));
            Assert.Equal(200f, player.Gold, 2);

            world.Enqueue(new SellLootCommand { PlayerId = 0, EquipmentId = "war_axe", Amount = 1 });
            world.Step();
            Assert.Equal(0, player.LootStockOf("war_axe"));
            Assert.Equal(220f, player.Gold, 2);

            world.DrainEvents();
            world.Enqueue(new SellLootCommand { PlayerId = 0, EquipmentId = "war_axe", Amount = 1 });
            world.Step();
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "alert.not_enough_loot");
            Assert.Equal(220f, player.Gold, 2);
        }

    }
}
