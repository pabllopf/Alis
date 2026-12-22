//  --------------------------------------------------------------------------
//  File:UnlockProgressionTests.cs
//  Alis Sample RTS - logical structure unlocking through buildings and technologies
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Covers progressive building availability and placement locks.</summary>
    public class UnlockProgressionTests
    {
        /// <summary>Buildings unlock only when prerequisite structures finish or technologies are researched.</summary>
        [Fact]
        public void ShouldUnlockBuildingsProgressivelyThroughCompletedPrerequisitesAndTechnologies()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            PlayerState player = world.Player(0);
            player.Gold = 500;
            player.Wood = 500;
            player.Food = 500;
            GameDatabase db = world.Db;

            List<string> initial = world.GetUnlockedBuildings(player).Select(b => b.Id).ToList();
            foreach (string basic in new[]
                     {
                         "storehouse", "farm", "gold_mine", "barracks", "archery_range", "workshop",
                         "wooden_wall", "stake_trap"
                     })
            {
                Assert.Contains(basic, initial);
            }

            foreach (string locked in new[]
                     {
                         "granary", "oracle", "siege_workshop", "forge", "arena", "stables", "port",
                         "gymnasium", "stone_wall", "gate", "stone_trap", "siege_machine_workshop"
                     })
            {
                Assert.DoesNotContain(locked, initial);
            }

            // A site under construction does not unlock its dependants yet.
            Building storehouse = world.SpawnBuilding("storehouse", 0, 8, 4, false);
            Assert.False(world.IsBuildingUnlocked(player, db.Building("granary"), out string reasonKey, out string requirementName));
            Assert.Equal("place.requires_building", reasonKey);
            Assert.NotEmpty(requirementName);
            storehouse.Complete = true;
            storehouse.Hp = storehouse.MaxHp;
            Assert.True(world.IsBuildingUnlocked(player, db.Building("granary")));

            // Barracks unlock the military tier, while the arena still needs a researched technology.
            world.SpawnBuilding("barracks", 0, 12, 4, true);
            List<string> afterBarracks = world.GetUnlockedBuildings(player).Select(b => b.Id).ToList();
            Assert.Contains("oracle", afterBarracks);
            Assert.Contains("siege_workshop", afterBarracks);
            Assert.Contains("stables", afterBarracks);
            Assert.Contains("stone_wall", afterBarracks);
            Assert.DoesNotContain("arena", afterBarracks);
            Assert.False(world.IsBuildingUnlocked(player, db.Building("arena"), out string techKey, out string techName));
            Assert.Equal("place.requires_tech", techKey);
            Assert.NotEmpty(techName);

            world.DrainEvents();
            TestWorld.Place(world, "arena", 24, 20);
            Assert.Null(TestWorld.FindBuilding(world, 0, "arena"));
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "place.requires_tech");

            player.Techs.Add("discipline");
            Assert.True(world.IsBuildingUnlocked(player, db.Building("arena")));
            TestWorld.Place(world, "arena", 24, 20);
            Assert.NotNull(TestWorld.FindBuilding(world, 0, "arena"));

            // Upgrading the Acropolis into a Palace unlocks the Gymnasium once mobilization is researched.
            Assert.False(world.IsBuildingUnlocked(player, db.Building("gymnasium")));
            player.Techs.Add("spartiate_mobilization");
            Assert.False(world.IsBuildingUnlocked(player, db.Building("gymnasium")));
            world.SpawnBuilding("palace", 0, 16, 10, true);
            Assert.True(world.IsBuildingUnlocked(player, db.Building("gymnasium")));

            // Stone defences unlock in a chain after the barracks and stone wall.
            world.SpawnBuilding("stone_wall", 0, 20, 4, true);
            Assert.True(world.IsBuildingUnlocked(player, db.Building("gate")));
            Assert.True(world.IsBuildingUnlocked(player, db.Building("stone_trap")));
        }

        /// <summary>Every faction starts with a basic set and unlocks further structures through its own chains.</summary>
        [Theory]
        [InlineData("lacedaemonians")]
        [InlineData("persians")]
        [InlineData("egyptians")]
        public void ShouldStartEachFactionWithAFractionOfItsBuildingsUnlocked(string faction)
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            mission.Players[0].Faction = faction;
            mission.InitialBuildings.Clear();
            string main = faction == "persians" ? "tachara" : faction == "egyptians" ? "pharaohs_house" : "acropolis";
            mission.InitialBuildings.Add(new StartBuildingDef { Def = main, Owner = 0, Col = 1, Row = 1 });
            SimWorld world = TestWorld.Create(mission);
            PlayerState player = world.Player(0);
            List<BuildingDef> all = world.Db.BuildableBuildings(faction).ToList();
            List<BuildingDef> unlocked = world.GetUnlockedBuildings(player);
            Assert.NotEmpty(unlocked);
            Assert.True(unlocked.Count < all.Count, $"{faction} should unlock advanced buildings progressively.");
            Assert.All(unlocked, building => Assert.True(world.IsBuildingUnlocked(player, building)));
        }
    }
}
