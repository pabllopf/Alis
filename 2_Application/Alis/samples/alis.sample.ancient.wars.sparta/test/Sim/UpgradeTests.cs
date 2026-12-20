//  --------------------------------------------------------------------------
//  File:UpgradeTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests building upgrades, requirements and building auras.</summary>
    public class UpgradeTests
    {
        /// <summary>Acropolis upgrades to the Palace after paying and waiting, increasing population and keeping objective identity.</summary>
        [Fact]
        public void ShouldUpgradeAcropolisToPalaceAfterCostAndTime()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            PlayerState player = world.Player(0);
            Building acropolis = TestWorld.FindBuilding(world, 0, "acropolis");
            Assert.NotNull(acropolis);

            player.Gold = 0;
            player.Wood = 0;
            world.Enqueue(new UpgradeBuildingCommand { PlayerId = 0, BuildingId = acropolis.Id });
            world.Step();
            Assert.Equal(string.Empty, acropolis.UpgradingTo);
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "alert.not_enough_resources_upgrade");

            player.Gold = 200;
            player.Wood = 150;
            world.Enqueue(new UpgradeBuildingCommand { PlayerId = 0, BuildingId = acropolis.Id });
            world.Step();
            Assert.Equal("palacio", acropolis.UpgradingTo);
            Assert.Equal(50f, player.Gold, 1);
            Assert.Equal(50f, player.Wood, 1);
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "notify.upgrade_started");

            TestWorld.Run(world, 10f);
            Assert.Equal("acropolis", acropolis.DefId);
            Assert.True(acropolis.UpgradeRemaining > 0f);
            TestWorld.Run(world, 16f);

            Assert.Equal("palacio", acropolis.DefId);
            Assert.Equal(2200f, acropolis.MaxHp, 2);
            Assert.Equal(40, world.GetPopCap(player));
            Assert.Equal(1, world.CountBuildings(0, "acropolis"));
            Assert.Equal(1, world.CountBuildings(0, "palacio"));
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "alert.building_upgraded");
        }

        /// <summary>Required buildings gate construction of advanced structures.</summary>
        [Fact]
        public void ShouldRequireCompletedCuartelBeforePlacingSiegeWorkshop()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            PlayerState player = world.Player(0);
            player.Gold = 500;
            player.Wood = 500;

            TestWorld.Place(world, "taller_de_asedio", 8, 4);
            Assert.Null(TestWorld.FindBuilding(world, 0, "taller_de_asedio"));
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "place.requires_building");

            world.SpawnBuilding("cuartel", 0, 12, 4, true);
            TestWorld.Place(world, "taller_de_asedio", 8, 4);
            Assert.NotNull(TestWorld.FindBuilding(world, 0, "taller_de_asedio"));
        }

        /// <summary>Fire Altar and Sanctuary apply stacking upgrade auras to nearby allied troops.</summary>
        [Fact]
        public void ShouldApplyAndImproveAuraWhenAltarUpgradesToSanctuary()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            PlayerState player = world.Player(1);
            player.Gold = 300;
            player.Wood = 300;
            Building altar = world.SpawnBuilding("altar_de_fuego", 1, 20, 10, true);
            Unit ally = TestWorld.AddUnit(world, "lancero_persa", 1, 22.5f, 12.5f);

            Assert.Equal(1.10f, world.GetUnitDamageMultiplier(ally), 3);

            world.Enqueue(new UpgradeBuildingCommand { PlayerId = 1, BuildingId = altar.Id });
            world.Step();
            Assert.Equal("santuario", altar.UpgradingTo);
            TestWorld.Run(world, 21f);

            Assert.Equal("santuario", altar.DefId);
            Assert.Equal(1.15f, world.GetUnitDamageMultiplier(ally), 3);
            Unit farAlly = TestWorld.AddUnit(world, "lancero_persa", 1, 35.5f, 12.5f);
            Assert.Equal(1f, world.GetUnitDamageMultiplier(farAlly), 3);
        }

        /// <summary>Egyptian campaign starts with Pharaoh House and upgrades it to the Palace.</summary>
        [Fact]
        public void ShouldStartEgyptianMissionWithPharaohHouseAndUpgradeToPalace()
        {
            GameDatabase database = TestWorld.Database();
            MissionDef mission = GameDatabase.LoadMission("egipto");
            Assert.Contains(mission.InitialBuildings, b => b.Def == "casa_del_faraon" && b.Owner == 0);
            Assert.Contains(mission.Objectives, o => o.Kind == "ProtectBuilding" && o.Building == "casa_del_faraon");
            Assert.Empty(database.ValidateMission(mission));

            SimWorld world = SimWorld.Create(database, mission);
            PlayerState player = world.Player(0);
            player.Gold = 500;
            player.Wood = 500;
            Building house = TestWorld.FindBuilding(world, 0, "casa_del_faraon");
            Assert.NotNull(house);
            world.Enqueue(new UpgradeBuildingCommand { PlayerId = 0, BuildingId = house.Id });
            world.Step();
            TestWorld.Run(world, 26f);

            Assert.Equal("palacio_del_faraon", house.DefId);
            Assert.Equal(600f, world.GetStorageCap(player, ResourceKind.Gold));
            Assert.Equal(40, world.GetPopCap(player));
            Assert.True(world.Mission.Objectives.Where(o => o.Def.Kind == "ProtectBuilding").All(o => o.State == ObjectiveState.Pending));
        }
    }
}
