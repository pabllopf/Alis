//  --------------------------------------------------------------------------
//  File:FactionDifferentialTests.cs
//  Tests for documented technologies, faction passives, building auras and obelisk slow
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Covers faction differentials, named technologies and building auras.</summary>
    public class FactionDifferentialTests
    {
        /// <summary>All nine documented technologies exist, are faction-gated where appropriate and validate.</summary>
        [Fact]
        public void ShouldExposeDocumentedTechnologiesAndValidate()
        {
            GameDatabase db = TestWorld.Database();
            foreach (string id in new[]
                     {
                         "spartiate_mobilization", "hoplite_training", "sharpshooting", "dual_sword_combat",
                         "aishma", "spirit_shift", "strength_of_the_nile", "fire_breath", "improved_balance"
                     })
            {
                Assert.True(db.TryTech(id, out TechDef tech), id);
                Assert.NotEmpty(tech.Name.En);
                Assert.NotEmpty(tech.Name.Es);
            }

            Assert.Equal("lacedaemonians", db.Tech("spartiate_mobilization").Faction);
            Assert.Equal("persians", db.Tech("aishma").Faction);
            Assert.Equal("egyptians", db.Tech("improved_balance").Faction);
            Assert.Equal("spirit_shift", db.Tech("strength_of_the_nile").RequiresTech);
            Assert.Equal("dual_swords", db.Tech("dual_sword_combat").Unlocks);
            Assert.Empty(db.Validate());
        }

        /// <summary>Faction passives apply to gather, build and research effects to their own fields.</summary>
        [Fact]
        public void ShouldApplyFactionPassivesAndTechEffectsWhenResearched()
        {
            MissionDef mission = TestWorld.FlatMission();
            mission.Players[0].Faction = "lacedaemonians";
            mission.Players[1].Faction = "persians";
            SimWorld world = TestWorld.Create(mission);

            Assert.Equal(0.15f, world.Player(0).BuildSpeedBonus, 3);
            Assert.Equal(1.10f, world.Player(1).GatherMultiplier, 3);
            Assert.Equal(1f, world.Player(0).GatherMultiplier, 3);

            world.Player(0).Wood = 500;
            world.Player(0).Gold = 500;
            TestWorld.AddUnit(world, "helot", 0, 8.5f, 4.5f);
            Unit worker = TestWorld.AddUnit(world, "helot", 0, 10.5f, 5.5f);
            TestWorld.Place(world, "workshop", 8, 4);
            Building workshop = TestWorld.FindBuilding(world, 0, "workshop");
            Assert.True(TestWorld.RunUntil(world, () => workshop.Complete, 35f));
            world.Enqueue(new AssignWorkerCommand { PlayerId = 0, UnitIds = new[] { worker.Id }, BuildingId = workshop.Id });
            Assert.True(TestWorld.RunUntil(world, () => worker.State == UnitState.Working, 10f));

            world.Enqueue(new ResearchCommand { PlayerId = 0, BuildingId = workshop.Id, TechId = "sharpshooting" });
            world.Step();
            Assert.DoesNotContain("sharpshooting", world.Player(0).Techs);

            world.Enqueue(new ResearchCommand { PlayerId = 0, BuildingId = workshop.Id, TechId = "hoplite_training" });
            world.Step();
            Assert.Empty(workshop.Queue);
            Assert.DoesNotContain("hoplite_training", world.Player(0).Techs);

            world.Enqueue(new ResearchCommand { PlayerId = 0, BuildingId = workshop.Id, TechId = "spartiate_mobilization" });
            world.Step();
            Assert.True(TestWorld.RunUntil(world, () => world.Player(0).Techs.Contains("spartiate_mobilization"), 40f));
            Assert.Equal(0.30f, world.Player(0).BuildSpeedBonus, 3);
        }

        /// <summary>Sanctuary heals and boosts allies while the obelisk slows nearby enemies.</summary>
        [Fact]
        public void ShouldHealWithSanctuaryAuraAndSlowEnemiesWithObelisk()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            world.Player(1).Gold = 500;
            world.Player(1).Wood = 500;
            Building sanctuary = world.SpawnBuilding("sanctuary", 1, 17, 9, true);
            Unit ally = TestWorld.AddUnit(world, "persian_spearman", 1, 19.5f, 11.5f);
            ally.Hp = ally.MaxHp - 50f;
            float before = ally.Hp;

            TestWorld.Run(world, 2f);
            Assert.True(sanctuary.Complete);
            Assert.True(ally.Hp > before, "Sanctuary aura must slowly heal allies inside its radius.");

            Building obelisk = world.SpawnBuilding("obelisk", 1, 30, 20, true);
            Unit enemy = TestWorld.AddUnit(world, "hoplite", 0, 29.5f, 20.5f);
            Assert.True(obelisk.Def.AuraEnemySlow > 0f);
            Assert.Equal(0.25f, world.GetEnemyBuildingSlow(enemy), 3);
            float speedAtObelisk = MoveSpeedFor(world, enemy);
            Unit far = TestWorld.AddUnit(world, "hoplite", 0, 5.5f, 25.5f);
            float speedFar = MoveSpeedFor(world, far);
            Assert.True(speedAtObelisk < speedFar, "Obelisk slow must reduce enemy movement speed.");
        }

        /// <summary>
        /// Moves the speed for using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="unit">The unit</param>
        /// <returns>The float</returns>
        private static float MoveSpeedFor(SimWorld world, Unit unit)
        {
            return unit.Def.Speed * (1f - world.GetEnemyBuildingSlow(unit));
        }

        /// <summary>Santaury definition exposes damage and healing aura radii and fire-vulnerable walls exist per faction.</summary>
        [Fact]
        public void ShouldExposeDocumentedBuildingRostersAndFireVulnerableWalls()
        {
            GameDatabase db = TestWorld.Database();
            Assert.Equal(1.15f, db.Building("sanctuary").AuraDamageMultiplier, 3);
            Assert.True(db.Building("sanctuary").AuraHealPerSecond > 0f);
            Assert.True(db.Building("obelisk").AuraEnemySlow > 0f);
            foreach (string prefix in new[] { "", "persian_", "egyptian_" })
            {
                Assert.True(db.Building(prefix + "wooden_wall").IsWall);
                Assert.True(db.Building(prefix + "wooden_wall").FireVulnerable);
                Assert.True(db.Building(prefix + "stone_wall").IsWall);
                Assert.True(db.Building(prefix + "gate").IsGate);
                Assert.True(db.Building(prefix + "stake_trap").IsTrap);
                Assert.True(db.Building(prefix + "stone_trap").IsTrap);
            }

            Assert.True(db.Building("port").RequiresCoast);
            Assert.True(db.Building("shipyard").RequiresCoast);
            Assert.True(db.Building("hall_of_records").BuildsShipsOnCoast);
        }
    }
}
