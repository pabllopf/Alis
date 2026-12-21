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
                         "movilizacion_espartiata", "instruccion_hoplita", "tiro_de_precision", "combate_a_dos_espadas",
                         "aishma", "cambio_de_espiritu", "fuerza_del_nilo", "aliento_de_fuego", "equilibrio_mejorado"
                     })
            {
                Assert.True(db.TryTech(id, out TechDef tech), id);
                Assert.NotEmpty(tech.Name.En);
                Assert.NotEmpty(tech.Name.Es);
            }

            Assert.Equal("lacedemonios", db.Tech("movilizacion_espartiata").Faction);
            Assert.Equal("persas", db.Tech("aishma").Faction);
            Assert.Equal("egipcios", db.Tech("equilibrio_mejorado").Faction);
            Assert.Equal("cambio_de_espiritu", db.Tech("fuerza_del_nilo").RequiresTech);
            Assert.Equal("espada_doble", db.Tech("combate_a_dos_espadas").Unlocks);
            Assert.Empty(db.Validate());
        }

        /// <summary>Faction passives apply to gather, build and research effects to their own fields.</summary>
        [Fact]
        public void ShouldApplyFactionPassivesAndTechEffectsWhenResearched()
        {
            MissionDef mission = TestWorld.FlatMission();
            mission.Players[0].Faction = "lacedemonios";
            mission.Players[1].Faction = "persas";
            SimWorld world = TestWorld.Create(mission);

            Assert.Equal(0.15f, world.Player(0).BuildSpeedBonus, 3);
            Assert.Equal(1.10f, world.Player(1).GatherMultiplier, 3);
            Assert.Equal(1f, world.Player(0).GatherMultiplier, 3);

            world.Player(0).Wood = 500;
            world.Player(0).Gold = 500;
            TestWorld.AddUnit(world, "ilota", 0, 8.5f, 4.5f);
            Unit worker = TestWorld.AddUnit(world, "ilota", 0, 10.5f, 5.5f);
            TestWorld.Place(world, "taller", 8, 4);
            Building workshop = TestWorld.FindBuilding(world, 0, "taller");
            Assert.True(TestWorld.RunUntil(world, () => workshop.Complete, 35f));
            world.Enqueue(new AssignWorkerCommand { PlayerId = 0, UnitIds = new[] { worker.Id }, BuildingId = workshop.Id });
            Assert.True(TestWorld.RunUntil(world, () => worker.State == UnitState.Working, 10f));

            world.Enqueue(new ResearchCommand { PlayerId = 0, BuildingId = workshop.Id, TechId = "tiro_de_precision" });
            world.Step();
            Assert.DoesNotContain("tiro_de_precision", world.Player(0).Techs);

            world.Enqueue(new ResearchCommand { PlayerId = 0, BuildingId = workshop.Id, TechId = "instruccion_hoplita" });
            world.Step();
            Assert.Empty(workshop.Queue);
            Assert.DoesNotContain("instruccion_hoplita", world.Player(0).Techs);

            world.Enqueue(new ResearchCommand { PlayerId = 0, BuildingId = workshop.Id, TechId = "movilizacion_espartiata" });
            world.Step();
            Assert.True(TestWorld.RunUntil(world, () => world.Player(0).Techs.Contains("movilizacion_espartiata"), 40f));
            Assert.Equal(0.30f, world.Player(0).BuildSpeedBonus, 3);
        }

        /// <summary>Sanctuary heals and boosts allies while the obelisk slows nearby enemies.</summary>
        [Fact]
        public void ShouldHealWithSanctuaryAuraAndSlowEnemiesWithObelisk()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            world.Player(1).Gold = 500;
            world.Player(1).Wood = 500;
            Building sanctuary = world.SpawnBuilding("santuario", 1, 17, 9, true);
            Unit ally = TestWorld.AddUnit(world, "lancero_persa", 1, 19.5f, 11.5f);
            ally.Hp = ally.MaxHp - 50f;
            float before = ally.Hp;

            TestWorld.Run(world, 2f);
            Assert.True(sanctuary.Complete);
            Assert.True(ally.Hp > before, "Sanctuary aura must slowly heal allies inside its radius.");

            Building obelisk = world.SpawnBuilding("obelisco", 1, 30, 20, true);
            Unit enemy = TestWorld.AddUnit(world, "hoplita", 0, 29.5f, 20.5f);
            Assert.True(obelisk.Def.AuraEnemySlow > 0f);
            Assert.Equal(0.25f, world.GetEnemyBuildingSlow(enemy), 3);
            float speedAtObelisk = MoveSpeedFor(world, enemy);
            Unit far = TestWorld.AddUnit(world, "hoplita", 0, 5.5f, 25.5f);
            float speedFar = MoveSpeedFor(world, far);
            Assert.True(speedAtObelisk < speedFar, "Obelisk slow must reduce enemy movement speed.");
        }

        private static float MoveSpeedFor(SimWorld world, Unit unit)
        {
            return unit.Def.Speed * (1f - world.GetEnemyBuildingSlow(unit));
        }

        /// <summary>Santaury definition exposes damage and healing aura radii and fire-vulnerable walls exist per faction.</summary>
        [Fact]
        public void ShouldExposeDocumentedBuildingRostersAndFireVulnerableWalls()
        {
            GameDatabase db = TestWorld.Database();
            Assert.Equal(1.15f, db.Building("santuario").AuraDamageMultiplier, 3);
            Assert.True(db.Building("santuario").AuraHealPerSecond > 0f);
            Assert.True(db.Building("obelisco").AuraEnemySlow > 0f);
            foreach (string suffix in new[] { "", "_persa", "_egipcia" })
            {
                Assert.True(db.Building("muralla_madera" + suffix).IsWall);
                Assert.True(db.Building("muralla_madera" + suffix).FireVulnerable);
                Assert.True(db.Building("muralla_piedra" + suffix).IsWall);
                Assert.True(db.Building("puerta" + suffix).IsGate);
                Assert.True(db.Building("trampa_estacas" + suffix).IsTrap);
                Assert.True(db.Building("trampa_piedra" + suffix).IsTrap);
            }

            Assert.True(db.Building("puerto").RequiresCoast);
            Assert.True(db.Building("astillero").RequiresCoast);
            Assert.True(db.Building("sala_de_trazado").BuildsShipsOnCoast);
        }
    }
}
