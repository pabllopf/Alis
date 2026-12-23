//  --------------------------------------------------------------------------
//  File:RetrainingTests.cs
//  Alis Sample RTS - paid unit retraining rules, vulnerability and save roundtrip
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests that changing loadouts requires paid timed retraining and leaves the unit vulnerable.</summary>
    public class RetrainingTests
    {
        /// <summary>Retraining spends resources, locks the unit and only changes the loadout when the timer ends.</summary>
        [Fact]
        public void ShouldChargeAndDelayNewLoadoutWhileBlockingUnit()
        {
            SimWorld world = TestWorld.Create();
            PlayerState player = world.Player(0);
            player.Gold = 500f;
            player.Wood = 500f;
            player.Food = 500f;
            player.AvailableEquipment.Remove("war_axe");
            Building barracks = world.SpawnBuilding("barracks", 0, 8, 5, true);
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 8.5f);
            hoplite.Stance = Stance.Passive;
            Vector2 start = hoplite.Pos;

            world.Enqueue(new RetrainUnitCommand
            {
                PlayerId = 0,
                BuildingId = barracks.Id,
                UnitDefId = "hoplite",
                UnitIds = new[] { hoplite.Id },
                Loadout = new Loadout("sword", string.Empty, "aspis")
            });
            world.Step();

            Assert.Equal(465f, player.Gold, 3);
            Assert.Equal(500f, player.Wood, 3);
            Assert.Equal(420f, player.Food, 1);
            Assert.True(hoplite.IsRetraining);
            Assert.Equal(UnitState.Retraining, hoplite.State);
            Assert.False(world.CanUnitAct(hoplite));
            Assert.Equal("long_spear", hoplite.Loadout.Primary);
            Assert.InRange(hoplite.RetrainRemaining, 19.9f, 20f);

            world.Enqueue(new MoveCommand
            {
                PlayerId = 0,
                UnitIds = new[] { hoplite.Id },
                Destination = new Vector2(15.5f, 8.5f)
            });
            TestWorld.Run(world, 5f);
            Assert.True(Vector2.Distance(hoplite.Pos, start) < 0.05f, "A retraining unit must ignore orders and stay in place.");
            Assert.Equal(UnitOrder.None, hoplite.Order);
            Assert.True(hoplite.IsRetraining);

            Assert.True(TestWorld.RunUntil(world, () => !hoplite.IsRetraining, 20f));
            Assert.Equal("sword", hoplite.Loadout.Primary);
            Assert.Equal(string.Empty, hoplite.Loadout.Secondary);
            Assert.Equal("aspis", hoplite.Loadout.Shield);
            Assert.Equal(UnitState.Idle, hoplite.State);
            Assert.True(world.CanUnitAct(hoplite));
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "alert.retrain_completed");
        }

        /// <summary>An enemy can attack and kill a unit while it is retraining; death does not apply the new loadout.</summary>
        [Fact]
        public void ShouldExposeRetrainingUnitToAttacksAndCancelOnDeath()
        {
            SimWorld world = TestWorld.Create();
            PlayerState player = world.Player(0);
            player.Gold = 500f;
            player.Wood = 500f;
            player.Food = 500f;
            player.AvailableEquipment.Add("war_axe");
            Building barracks = world.SpawnBuilding("barracks", 0, 8, 5, true);
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 8.5f);
            Unit enemy = TestWorld.AddUnit(world, "persian_spearman", 1, 11.5f, 8.5f);
            enemy.Stance = Stance.Aggressive;

            world.Enqueue(new RetrainUnitCommand
            {
                PlayerId = 0,
                BuildingId = barracks.Id,
                UnitDefId = "hoplite",
                UnitIds = new[] { hoplite.Id },
                Loadout = new Loadout("war_axe", string.Empty, string.Empty)
            });
            world.Step();
            Assert.True(hoplite.IsRetraining);

            TestWorld.Run(world, 2f);
            Assert.True(hoplite.Hp < hoplite.MaxHp, "The enemy must be able to attack a retraining unit.");
            Assert.True(hoplite.IsRetraining);
            Assert.Equal(UnitOrder.None, hoplite.Order);

            hoplite.Hp = 1f;
            Assert.True(TestWorld.RunUntil(world, () => hoplite.IsDead, 10f));
            Assert.False(hoplite.IsRetraining);
            Assert.Equal("long_spear", hoplite.Loadout.Primary);
            Assert.DoesNotContain(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "alert.retrain_completed");
        }

        /// <summary>Retraining plans combine stock copies and researched surcharges for a group of units.</summary>
        [Fact]
        public void PlanRetrain_ShouldPriceStockAndResearchedCopiesTogether()
        {
            SimWorld world = TestWorld.Create();
            PlayerState player = world.Player(0);
            player.AvailableEquipment.Add("war_axe");
            UnitDesigner.AddStock(player, "war_axe");
            UnitDef hoplite = world.Db.Unit("hoplite");
            BuildingDef barracks = world.Db.Building("barracks");

            UnitTrainPlan plan = UnitDesigner.PlanRetrain(world.Db, player, hoplite, barracks,
                new Loadout("long_spear", "war_axe", string.Empty), 2);

            Assert.True(plan.IsValid, plan.ErrorKey);
            Assert.Equal(88, plan.Gold);
            Assert.Equal(13, plan.Wood);
            Assert.Equal(160, plan.Food);
            Assert.Equal(23f, plan.Seconds, 3);
            Assert.Equal(new[] { "war_axe" }, plan.StockPieces);
        }

        /// <summary>An active retraining order survives a full JSON save roundtrip and still completes afterwards.</summary>
        [Fact]
        public void ShouldPersistActiveRetrainingAcrossSaveRoundtrip()
        {
            GameDatabase database = TestWorld.Database();
            MissionDef mission = TestWorld.FlatMission();
            SimWorld world = SimWorld.Create(database, mission);
            PlayerState player = world.Player(0);
            player.Gold = 500f;
            player.Wood = 500f;
            player.Food = 500f;
            Building barracks = world.SpawnBuilding("barracks", 0, 8, 5, true);
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 8.5f);
            world.Enqueue(new RetrainUnitCommand
            {
                PlayerId = 0,
                BuildingId = barracks.Id,
                UnitDefId = "hoplite",
                UnitIds = new[] { hoplite.Id },
                Loadout = new Loadout("sword", string.Empty, "aspis")
            });
            world.Step();
            TestWorld.Run(world, 4f);

            string json = SaveStore.SaveToJson(world, new SaveMetadata { MissionId = "test" }, out string hash);
            SimWorld loaded = SaveStore.LoadFromJson(json, database, out _, mission);
            Assert.Equal(hash, SimHash.ComputeHex(loaded));
            Unit restored = loaded.Units.Single(u => u.Id == hoplite.Id);
            Assert.True(restored.IsRetraining);
            Assert.Equal(hoplite.RetrainRemaining, restored.RetrainRemaining, 3);
            Assert.Equal("sword", restored.RetrainLoadout.Primary);
            Assert.Equal("long_spear", restored.Loadout.Primary);
            Assert.False(loaded.CanUnitAct(restored));

            Assert.True(TestWorld.RunUntil(loaded, () => !restored.IsRetraining, 20f));
            Assert.Equal("sword", restored.Loadout.Primary);
        }
    }
}
