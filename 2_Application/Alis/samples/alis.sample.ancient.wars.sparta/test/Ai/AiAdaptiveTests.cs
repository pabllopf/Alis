//  --------------------------------------------------------------------------
//  File:AiAdaptiveTests.cs
//  Tests for adaptive army composition, retreat, support abilities and three-faction AI
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Numerics;
using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Ai
{
    /// <summary>Verifies adaptive military AI, retreat, abilities and all three factions.</summary>
    public class AiAdaptiveTests
    {
        /// <summary>
        /// Bases the config using the specified barracks
        /// </summary>
        /// <param name="barracks">The barracks</param>
        /// <param name="difficulty">The difficulty</param>
        /// <returns>The ai config</returns>
        private static AiConfig BaseConfig(string barracks, string difficulty = "normal")
        {
            return new AiConfig
            {
                Owner = 1,
                IncomePerSecond = new Dictionary<string, float>(),
                Barracks = barracks,
                Composition = new List<string> { "persian_spearman", "immortal" },
                MaxUnits = 12,
                Garrison = 1,
                WaveFirstSeconds = 1000f,
                WaveIntervalSeconds = 500f,
                WaveBaseSize = 2,
                WaveSizeGrowth = 1,
                RallyX = 35.5f,
                RallyY = 25.5f,
                Difficulty = difficulty
            };
        }

        /// <summary>
        /// Firsts the queued ai unit using the specified enemy def id
        /// </summary>
        /// <param name="enemyDefId">The enemy def id</param>
        /// <returns>The string</returns>
        private static string FirstQueuedAiUnit(string enemyDefId)
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            mission.Players[1].Gold = 3000;
            mission.Players[1].Wood = 3000;
            mission.Players[1].Food = 3000;
            mission.Ai = BaseConfig("persian_barracks");
            SimWorld world = TestWorld.Create(mission);
            Building barracks = world.SpawnBuilding("persian_barracks", 1, 28, 8, true);
            for (int i = 0; i < 5; i++)
            {
                Unit enemy = TestWorld.AddUnit(world, enemyDefId, 0, 4.5f + i * 0.8f, 24.5f);
                enemy.Stance = Stance.Passive;
            }

            TestWorld.Run(world, 2f);
            Assert.NotEmpty(barracks.Queue);
            return barracks.Queue[0].DefId;
        }

        /// <summary>The AI adapts its trained troops to the enemy's armour mix.</summary>
        [Fact]
        public void ShouldChooseAdaptiveCounterUnitsAgainstHeavyAndLightEnemies()
        {
            string vsHeavy = FirstQueuedAiUnit("hoplite");
            string vsLight = FirstQueuedAiUnit("psiloi");
            Assert.Equal("immortal", vsHeavy);
            Assert.Equal("persian_spearman", vsLight);
            Assert.NotEqual(vsHeavy, vsLight);
        }

        /// <summary>Wounded far-away AI soldiers retreat and support units trigger their abilities.</summary>
        [Fact]
        public void ShouldRetreatWoundedUnitsAndTriggerSupportAbilities()
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            mission.Ai = BaseConfig("persian_barracks");
            SimWorld world = TestWorld.Create(mission);
            Unit wounded = TestWorld.AddUnit(world, "hoplite", 1, 5.5f, 5.5f);
            wounded.Hp = wounded.MaxHp * 0.2f;

            TestWorld.Run(world, 2.5f);
            Assert.True(wounded.Order == UnitOrder.Move || Vector2.Distance(wounded.Destination, new System.Numerics.Vector2(35.5f, 25.5f)) < 3f,
                $"Wounded unit should be ordered back to rally (order={wounded.Order}, destination={wounded.Destination}).");

            SimWorld abilityWorld = TestWorld.Create(TestWorld.FlatMission(30, 20));
            Unit acolyte = TestWorld.AddUnit(abilityWorld, "fire_acolyte", 1, 15.5f, 10.5f);
            Unit target = TestWorld.AddUnit(abilityWorld, "hoplite", 0, 17.0f, 10.5f);
            target.Stance = Stance.Passive;
            mission = TestWorld.FlatMission(30, 20);
            mission.Ai = new AiConfig
            {
                Owner = 1,
                Barracks = "persian_barracks",
                Composition = new List<string> { "persian_spearman" },
                WaveFirstSeconds = 1000f,
                WaveIntervalSeconds = 500f,
                WaveBaseSize = 2,
                WaveSizeGrowth = 1,
                RallyX = 25.5f,
                RallyY = 15.5f,
                Difficulty = "normal"
            };
            SimWorld abilitySim = TestWorld.Create(mission);
            acolyte = TestWorld.AddUnit(abilitySim, "fire_acolyte", 1, 15.5f, 10.5f);
            target = TestWorld.AddUnit(abilitySim, "hoplite", 0, 17.0f, 10.5f);
            target.Stance = Stance.Passive;
            TestWorld.Run(abilitySim, 3f);
            Assert.True(acolyte.AbilityCooldownLeft > 0f || target.Hp < target.MaxHp || target.Statuses.Count > 0,
                "AI support acolyte should use its fire orb when an enemy is nearby.");
        }

        /// <summary>
        /// Economics the faction mission using the specified faction
        /// </summary>
        /// <param name="faction">The faction</param>
        /// <returns>The mission</returns>
        private static MissionDef EconomicFactionMission(string faction)
        {
            MissionDef mission = TestWorld.FlatMission(40, 30);
            string mainDef = faction == "persians" ? "tachara" : faction == "egyptians" ? "pharaohs_house" : "acropolis";
            string barracks = faction == "persians" ? "persian_barracks" : faction == "egyptians" ? "egyptian_barracks" : "barracks";
            string worker = faction == "persians" ? "persian_slave" : faction == "egyptians" ? "nubian_mercenary" : "helot";
            string[] army = faction == "persians" ? new[] { "persian_archer", "persian_spearman" } : faction == "egyptians" ? new[] { "pharaohs_guard", "mighty_nadsez" } : new[] { "psiloi", "hoplite" };
            string supportBuilding = faction == "persians" ? "ritual_hall" : faction == "egyptians" ? "egyptian_temple" : "oracle";
            string[] supportUnits = faction == "persians" ? new[] { "fire_acolyte" } : faction == "egyptians" ? new[] { "priest_of_horus" } : new[] { "mystery" };
            string siegeBuilding = faction == "persians" ? "hall_of_records" : faction == "egyptians" ? "egyptian_siege_workshop" : "siege_workshop";
            string[] siegeUnits = faction == "persians" ? new[] { "persian_battering_ram" } : faction == "egyptians" ? new[] { "egyptian_battering_ram" } : new[] { "battering_ram" };
            mission.Players[1].Faction = faction;
            mission.Players[1].Name = new Alis.Sample.Ancient.Wars.Sparta.Game.Localization.LocalizedText(faction, faction, faction);
            mission.Players[1].Gold = 320;
            mission.Players[1].Wood = 320;
            mission.Players[1].Food = 360;
            foreach (ObjectiveDef objective in mission.Objectives)
            {
                if (objective.Kind == "DestroyAll")
                {
                    objective.Building = mainDef;
                }
            }

            mission.InitialBuildings.RemoveAll(b => b.Owner == 1);
            mission.InitialBuildings.Add(new StartBuildingDef { Def = mainDef, Owner = 1, Col = 35, Row = 2 });
            mission.InitialBuildings.Add(new StartBuildingDef { Def = barracks, Owner = 1, Col = 30, Row = 8 });
            mission.InitialUnits.RemoveAll(u => u.Owner == 1);
            mission.InitialUnits.Add(new StartUnitDef { Def = worker, Owner = 1, X = 33.5f, Y = 6.5f });
            mission.InitialUnits.Add(new StartUnitDef { Def = worker, Owner = 1, X = 33.5f, Y = 7.5f });
            mission.InitialUnits.Add(new StartUnitDef { Def = army[0], Owner = 1, X = 32.5f, Y = 7.5f });
            mission.Nodes.Add(new NodeDef { Kind = "wood", Col = 20, Row = 22, Amount = 500 });
            mission.Nodes.Add(new NodeDef { Kind = "wood", Col = 21, Row = 23, Amount = 500 });
            mission.Nodes.Add(new NodeDef { Kind = "wood", Col = 22, Row = 22, Amount = 500 });
            mission.Nodes.Add(new NodeDef { Kind = "gold", Col = 25, Row = 20, Amount = 999999 });
            mission.Nodes.Add(new NodeDef { Kind = "hunt", Col = 28, Row = 24, Amount = 600 });
            mission.Ai = new AiConfig
            {
                Owner = 1,
                EconomicMode = true,
                Difficulty = "normal",
                Barracks = barracks,
                Composition = new List<string>(army),
                SupportBuilding = supportBuilding,
                SupportUnits = supportUnits.ToList(),
                SiegeBuilding = siegeBuilding,
                SiegeUnits = siegeUnits.ToList(),
                MaxUnits = 14,
                Garrison = 1,
                WaveFirstSeconds = 35f,
                WaveIntervalSeconds = 80f,
                WaveBaseSize = 1,
                WaveSizeGrowth = 0,
                RallyX = 36.5f,
                RallyY = 12.5f
            };
            return mission;
        }

        /// <summary>All three factions grow their economy, build extra structures and launch attacks with no magic income.</summary>
        [Theory]
        [InlineData("lacedaemonians", 0)]
        [InlineData("persians", 1)]
        [InlineData("egyptians", 2)]
        public void ShouldGrowEconomyAndAttackWithEachFaction(string faction, int index)
        {
            GameDatabase db = TestWorld.Database();
            MissionDef mission = EconomicFactionMission(faction);
            Assert.Empty(db.ValidateMission(mission));
            SimWorld world = SimWorld.Create(db, mission, 4242UL + (ulong) index);
            int initialMilitary = world.Units.Count(u => u.OwnerId == 1 && u.Def.IsMilitary);
            int initialWorkers = world.Units.Count(u => u.OwnerId == 1 && u.Def.IsWorker);

            TestWorld.Run(world, 300f);

            PlayerState ai = world.Player(1);
            string debug = $"ended={world.Ended} victory={world.Victory} time={world.Time:0} gold={ai.Gold:0} wood={ai.Wood:0} food={ai.Food:0} mil={world.Units.Count(u => u.OwnerId == 1 && u.Def.IsMilitary)}/{initialMilitary} workers={world.Units.Count(u => u.OwnerId == 1 && u.Def.IsWorker)}/{initialWorkers} collected={ai.TotalWoodCollected:0}/{ai.TotalGoldCollected:0}/{ai.TotalFoodCollected:0} wave={world.Ai.WaveNumber} blds={string.Join(',', world.Buildings.Where(b => b.OwnerId == 1 && !b.IsDead).Select(b => b.DefId + (b.Complete ? "" : "*")))} workers=[{string.Join(';', world.Units.Where(u => u.OwnerId == 1 && u.Def.IsWorker).Select(u => u.DefId + ":" + u.Order + ":" + u.State + "@" + u.Pos.X.ToString("0") + "," + u.Pos.Y.ToString("0") + ">" + u.TargetId))}] staff=[{string.Join(',', world.Buildings.Where(b => b.OwnerId == 1 && b.Complete && b.Def.WorkerSlots > 0).Select(b => b.DefId + ":" + b.Workers.Count))}] nodes=[{string.Join(',', world.Nodes.Select(n => n.Kind + '@' + n.Col + ',' + n.Row))}]";
            Assert.True(world.Units.Count(u => u.OwnerId == 1 && u.Def.IsMilitary) > initialMilitary, $"{faction}: AI must train military units ({debug}).");
            Assert.True(world.Units.Count(u => u.OwnerId == 1 && u.Def.IsWorker) > initialWorkers, $"{faction}: AI must train workers ({debug}).");
            Assert.True(ai.TotalWoodCollected > 5f || ai.TotalGoldCollected > 5f || ai.TotalFoodCollected > 5f, $"{faction}: AI must gather resources with workers ({debug}).");
            Assert.True(world.Ai.WaveNumber >= 1, $"{faction}: AI must launch at least one wave ({debug}).");
            Assert.True(world.CountBuildings(1, mission.Ai.SupportBuilding) >= 1, $"{faction}: AI must build its support structure ({debug}).");
            Assert.True(world.CountBuildings(1, mission.Ai.SiegeBuilding) >= 1, $"{faction}: AI must build its siege workshop ({debug}).");
        }
    }
}
