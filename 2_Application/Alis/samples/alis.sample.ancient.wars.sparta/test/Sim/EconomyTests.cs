//  --------------------------------------------------------------------------
//  File:EconomyTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

using System.Collections.Generic;
namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests gathering, staffing, construction, production, research and upkeep.</summary>
    public class EconomyTests
    {
        /// <summary>A worker ordered to gather chops a tree, carries the wood and deposits it at the HQ.</summary>
        [Fact]
        public void ShouldGatherWoodAndDepositWhenWorkerIsOrderedToGather()
        {
            MissionDef mission = TestWorld.FlatMission();
            TestWorld.AddWoodNode(mission, 8, 3, 70);
            SimWorld world = TestWorld.Create(mission);
            Unit worker = TestWorld.AddUnit(world, "helot", 0, 6.5f, 3.5f);
            float initialWood = world.Player(0).Wood;
            ResourceNode node = world.Nodes[0];

            world.Enqueue(new GatherCommand { PlayerId = 0, UnitIds = new[] { worker.Id }, NodeId = node.Id });
            bool deposited = TestWorld.RunUntil(world, () => world.Player(0).Wood >= initialWood + 9.5f, 45f);

            Assert.True(deposited, "The worker should have delivered wood within 45 s.");
            Assert.True(world.Player(0).TotalWoodCollected >= 9.5f);
            Assert.True(node.Amount < 70f);
            Assert.True(worker.CarryAmount < 10f, "After depositing, the load must be empty or the next one started.");
        }

        /// <summary>Chopping a small tree depletes it, removes it from the map and leaves the worker idle.</summary>
        [Fact]
        public void ShouldDepleteNodeWhenTreeRunsOutOfWood()
        {
            MissionDef mission = TestWorld.FlatMission();
            TestWorld.AddWoodNode(mission, 8, 3, 5);
            SimWorld world = TestWorld.Create(mission);
            Unit worker = TestWorld.AddUnit(world, "helot", 0, 6.5f, 3.5f);
            ResourceNode node = world.Nodes[0];

            world.Enqueue(new GatherCommand { PlayerId = 0, UnitIds = new[] { worker.Id }, NodeId = node.Id });
            TestWorld.Run(world, 30f);

            Assert.True(node.Depleted);
            Assert.Empty(world.Nodes);
            Assert.Equal(UnitOrder.None, worker.Order);
            Assert.Equal(UnitState.Idle, worker.State);
            Assert.True(world.Player(0).TotalWoodCollected >= 4.9f);
            Assert.True(world.Map.IsWalkable(8, 3),
                $"The tree cell must be free after chopping it (terrain='{world.Map.TerrainAt(8, 3)}', node={world.Map.NodeAt(8, 3)}, building={world.Map.BuildingAt(8, 3)}).");
        }

        /// <summary>A farm produces food only after a worker arrives and occupies it.</summary>
        [Fact]
        public void ShouldProduceFoodOnlyWhenWorkerOccupiesFarm()
        {
            MissionDef mission = TestWorld.FlatMission();
            SimWorld world = TestWorld.Create(mission);
            Unit worker = TestWorld.AddUnit(world, "helot", 0, 8.5f, 4.5f);
            world.Player(0).Wood = 200;

            TestWorld.Place(world, "farm", 8, 5);
            Building farm = TestWorld.FindBuilding(world, 0, "farm");
            Assert.NotNull(farm);
            Assert.False(farm.Complete);

            float foodAtCompletion = 0f;
            bool completed = TestWorld.RunUntil(world, () =>
            {
                if (farm.Complete && foodAtCompletion == 0f)
                {
                    foodAtCompletion = world.Player(0).Food;
                }

                return farm.Complete;
            }, 30f);
            Assert.True(completed, "The automatically assigned worker should complete the farm.");
            Assert.Equal(UnitState.Idle, worker.State);

            TestWorld.Run(world, 2f);
            Assert.True(System.MathF.Abs(foodAtCompletion - world.Player(0).Food) < 0.2f,
                "A farm without assigned workers must not produce food (only upkeep decreases).");
            Assert.Empty(farm.Workers);

            world.Enqueue(new AssignWorkerCommand { PlayerId = 0, UnitIds = new[] { worker.Id }, BuildingId = farm.Id });
            bool started = TestWorld.RunUntil(world, () => worker.State == UnitState.Working && farm.Workers.Count == 1, 10f);
            Assert.True(started);

            TestWorld.Run(world, 10f);
            float produced = world.Player(0).Food - foodAtCompletion;
            Assert.True(produced > 5f, $"The farm with one worker should produce at least 5 food in 10 s (produced {produced:0.00}).");
            Assert.Contains(worker.Id, farm.Workers);
        }

        /// <summary>A gold mine can only be placed on a gold deposit and produces gold with workers inside.</summary>
        [Fact]
        public void ShouldProduceGoldWhenMineIsBuiltOnGoldDepositAndStaffed()
        {
            MissionDef mission = TestWorld.FlatMission();
            TestWorld.AddGoldNode(mission, 12, 9);
            SimWorld world = TestWorld.Create(mission);
            Unit worker = TestWorld.AddUnit(world, "helot", 0, 11.5f, 9.5f);
            world.Player(0).Wood = 200;
            float woodBefore = world.Player(0).Wood;

            // A mine off the deposit is rejected and costs nothing.
            TestWorld.Place(world, "gold_mine", 14, 9);
            Assert.Null(TestWorld.FindBuilding(world, 0, "gold_mine"));
            Assert.Equal(woodBefore, world.Player(0).Wood);

            TestWorld.Place(world, "gold_mine", 12, 9);
            Building mine = TestWorld.FindBuilding(world, 0, "gold_mine");
            Assert.NotNull(mine);
            Assert.Equal(60, (int) (woodBefore - world.Player(0).Wood));
            Assert.Equal(-1, world.Map.NodeAt(12, 9));
            ResourceNode node = world.Nodes.Single(n => n.IsGold);
            Assert.True(node.Covered);

            bool completed = TestWorld.RunUntil(world, () => mine.Complete, 25f);
            Assert.True(completed, "The worker should build the mine.");
            float goldAtCompletion = world.Player(0).Gold;

            world.Enqueue(new AssignWorkerCommand { PlayerId = 0, UnitIds = new[] { worker.Id }, BuildingId = mine.Id });
            Assert.True(TestWorld.RunUntil(world, () => worker.State == UnitState.Working, 8f));

            TestWorld.Run(world, 10f);
            Assert.True(world.Player(0).Gold - goldAtCompletion > 4f, "The mine with one worker should produce gold.");
        }

        /// <summary>A worker slot limit is enforced when several workers are assigned to one building.</summary>
        [Fact]
        public void ShouldRejectWorkerWhenBuildingSlotsAreFull()
        {
            MissionDef mission = TestWorld.FlatMission();
            SimWorld world = TestWorld.Create(mission);
            Unit worker1 = TestWorld.AddUnit(world, "helot", 0, 8.5f, 4.5f);
            Unit worker2 = TestWorld.AddUnit(world, "helot", 0, 9.5f, 4.5f);
            Unit worker3 = TestWorld.AddUnit(world, "helot", 0, 10.5f, 4.5f);
            Unit worker4 = TestWorld.AddUnit(world, "helot", 0, 10.5f, 5.5f);
            world.Player(0).Wood = 200;
            TestWorld.Place(world, "farm", 8, 5);
            Building farm = TestWorld.FindBuilding(world, 0, "farm");
            TestWorld.Run(world, 25f);
            Assert.True(farm.Complete);

            world.Enqueue(new AssignWorkerCommand { PlayerId = 0, UnitIds = new[] { worker1.Id, worker2.Id, worker3.Id, worker4.Id }, BuildingId = farm.Id });
            TestWorld.Run(world, 8f);

            Assert.Equal(3, farm.Workers.Count);
            Assert.Equal(UnitState.Idle, worker4.State);
        }

        /// <summary>Placement validation rejects blocked cells and insufficient resources without charging.</summary>
        [Fact]
        public void ShouldRejectPlacementWhenCellIsBlockedOrResourcesAreMissing()
        {
            MissionDef mission = TestWorld.FlatMission();
            mission.Map.Tiles[6] = "..........~~........";
            SimWorld world = TestWorld.Create(mission);
            float woodBefore = world.Player(0).Wood;

            TestWorld.Place(world, "farm", 3, 3); // overlaps the Acropolis
            Assert.Null(TestWorld.FindBuilding(world, 0, "farm"));
            Assert.Equal(woodBefore, world.Player(0).Wood);

            TestWorld.Place(world, "farm", 9, 6); // water cell
            Assert.Null(TestWorld.FindBuilding(world, 0, "farm"));
            Assert.Equal(woodBefore, world.Player(0).Wood);

            TestWorld.Place(world, "farm", 19, 13); // out of bounds footprint
            Assert.Null(TestWorld.FindBuilding(world, 0, "farm"));

            world.Player(0).Wood = 10;
            TestWorld.Place(world, "farm", 8, 5);
            Assert.Null(TestWorld.FindBuilding(world, 0, "farm"));
            Assert.Equal(10f, world.Player(0).Wood);
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "alert.not_enough_resources_build");
        }

        /// <summary>Training deducts resources, reserves population and spawns the unit at the building.</summary>
        [Fact]
        public void ShouldTrainUnitWhenQueuedAtHeadquarters()
        {
            MissionDef mission = TestWorld.FlatMission();
            SimWorld world = TestWorld.Create(mission);
            Building hq = TestWorld.FindBuilding(world, 0, "acropolis");
            float foodBefore = world.Player(0).Food;
            int popBefore = world.GetPopUsed(world.Player(0));

            world.Enqueue(new TrainUnitCommand { PlayerId = 0, BuildingId = hq.Id, UnitDefId = "helot" });
            world.Step();

            Assert.Single(hq.Queue);
            Assert.Equal(50 + 0, (int) (foodBefore - world.Player(0).Food));
            Assert.Equal(popBefore + 1, world.GetPopUsed(world.Player(0)));

            bool trained = TestWorld.RunUntil(world, () => TestWorld.CountUnits(world, 0, "helot") == 1, 15f);
            Assert.True(trained);
            Assert.Empty(hq.Queue);
            Unit soldier = TestWorld.FindUnit(world, 0, "helot");
            Assert.NotNull(soldier);
            Assert.NotEqual(0, soldier.Id);
            Assert.True(world.DrainEvents().Any(e => e is UnitSpawnedEvent spawned && spawned.FromQueue));
        }

        /// <summary>Training over the population cap is rejected.</summary>
        [Fact]
        public void ShouldRejectTrainingWhenPopulationCapIsReached()
        {
            MissionDef mission = TestWorld.FlatMission();
            SimWorld world = TestWorld.Create(mission);
            Building hq = TestWorld.FindBuilding(world, 0, "acropolis");
            for (int i = 0; i < 25; i++)
            {
                TestWorld.AddUnit(world, "psiloi", 0, 6f + (i % 5), 8f + (i / 5));
            }

            Assert.Equal(25, world.GetPopUsed(world.Player(0)));
            world.Enqueue(new TrainUnitCommand { PlayerId = 0, BuildingId = hq.Id, UnitDefId = "helot" });
            world.Step();

            Assert.Empty(hq.Queue);
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Key == "alert.population_limit");
        }

        /// <summary>A hero can only be trained once, including while one is still in a queue.</summary>
        [Fact]
        public void ShouldTrainHeroOnlyOnceWhenRequestedRepeatedly()
        {
            MissionDef mission = TestWorld.FlatMission();
            SimWorld world = TestWorld.Create(mission);
            Building hq = TestWorld.FindBuilding(world, 0, "acropolis");
            world.Player(0).Gold = 400;
            world.Player(0).Food = 400;

            world.Enqueue(new TrainUnitCommand { PlayerId = 0, BuildingId = hq.Id, UnitDefId = "leonidas" });
            world.Enqueue(new TrainUnitCommand { PlayerId = 0, BuildingId = hq.Id, UnitDefId = "leonidas" });
            world.Step();
            Assert.Single(hq.Queue);

            TestWorld.Run(world, 40f);
            Assert.Equal(1, TestWorld.CountUnits(world, 0, "leonidas"));

            world.Enqueue(new TrainUnitCommand { PlayerId = 0, BuildingId = hq.Id, UnitDefId = "leonidas" });
            world.Step();
            Assert.Empty(hq.Queue);
        }

        /// <summary>Research unlocks crafting, crafting makes equipment available once, and units can equip it.</summary>
        [Fact]
        public void ShouldResearchCraftAndEquipEquipmentWhenWorkshopIsOperational()
        {
            MissionDef mission = TestWorld.FlatMission();
            SimWorld world = TestWorld.Create(mission);
            world.Player(0).Wood = 300;
            world.Player(0).Gold = 300;
            Unit worker = TestWorld.AddUnit(world, "helot", 0, 8.5f, 4.5f);
            Building workshop = null;

            TestWorld.Place(world, "workshop", 8, 4);
            workshop = TestWorld.FindBuilding(world, 0, "workshop");
            Assert.NotNull(workshop);
            Assert.True(TestWorld.RunUntil(world, () => workshop.Complete, 35f), "The workshop should complete.");
            Assert.Equal(UnitState.Idle, worker.State);
            world.Enqueue(new AssignWorkerCommand { PlayerId = 0, UnitIds = new[] { worker.Id }, BuildingId = workshop.Id });
            Assert.True(TestWorld.RunUntil(world, () => worker.State == UnitState.Working, 10f), "The worker should staff the workshop.");

            // Crafting before researching is rejected.
            world.Enqueue(new CraftCommand { PlayerId = 0, BuildingId = workshop.Id, EquipmentId = "war_axe" });
            world.Step();
            Assert.Empty(workshop.Queue);
            Assert.False(world.Player(0).AvailableEquipment.Contains("war_axe"));

            world.Enqueue(new ResearchCommand { PlayerId = 0, BuildingId = workshop.Id, TechId = "axe_forge" });
            world.Step();
            Assert.Single(workshop.Queue);
            Assert.Equal(QueueKind.Tech, workshop.Queue[0].Kind);
            Assert.True(TestWorld.RunUntil(world, () => world.Player(0).Techs.Contains("axe_forge"), 25f));
            Assert.True(world.CanCraftEquipment(world.Player(0), "war_axe"));

            // Duplicate research is rejected.
            world.Enqueue(new ResearchCommand { PlayerId = 0, BuildingId = workshop.Id, TechId = "axe_forge" });
            world.Step();
            Assert.Empty(workshop.Queue);

            world.Enqueue(new CraftCommand { PlayerId = 0, BuildingId = workshop.Id, EquipmentId = "war_axe" });
            world.Step();
            Assert.Single(workshop.Queue);
            Assert.Equal(QueueKind.Craft, workshop.Queue[0].Kind);
            Assert.True(TestWorld.RunUntil(world, () => world.Player(0).AvailableEquipment.Contains("war_axe"), 25f));
            Assert.Contains("war_axe", world.Player(0).CraftedEquipment);
            Assert.False(world.CanCraftEquipment(world.Player(0), "war_axe"));

            // Crafting the same piece again is rejected.
            world.Enqueue(new CraftCommand { PlayerId = 0, BuildingId = workshop.Id, EquipmentId = "war_axe" });
            world.Step();
            Assert.Empty(workshop.Queue);

            // Retrain it on a fresh hoplite with the researched axe as secondary weapon.
            PlayerState player = world.Player(0);
            player.Gold = 500f;
            player.Wood = 500f;
            player.Food = 500f;
            Building barracks = world.SpawnBuilding("barracks", 0, 12, 8, true);
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 12.5f, 9.5f);
            world.Enqueue(new RetrainUnitCommand
            {
                PlayerId = 0,
                BuildingId = barracks.Id,
                UnitDefId = "hoplite",
                UnitIds = new[] { hoplite.Id },
                Loadout = new Loadout("long_spear", "war_axe", string.Empty)
            });
            world.Step();
            Assert.True(hoplite.IsRetraining);
            Assert.True(TestWorld.RunUntil(world, () => !hoplite.IsRetraining, 30f));
            Assert.Equal("war_axe", hoplite.Loadout.Secondary);

            // Retraining with the axe as primary frees the secondary slot.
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
            Assert.True(TestWorld.RunUntil(world, () => !hoplite.IsRetraining, 30f));
            Assert.Equal("war_axe", hoplite.Loadout.Primary);
            Assert.Equal(string.Empty, hoplite.Loadout.Secondary);

            // Equipment that is not available yet is rejected without starting retraining.
            world.Enqueue(new RetrainUnitCommand
            {
                PlayerId = 0,
                BuildingId = barracks.Id,
                UnitDefId = "hoplite",
                UnitIds = new[] { hoplite.Id },
                Loadout = new Loadout("long_spear", "long_bow", string.Empty)
            });
            world.Step();
            Assert.False(hoplite.IsRetraining);
            Assert.Equal("war_axe", hoplite.Loadout.Primary);
            Assert.Equal(string.Empty, hoplite.Loadout.Secondary);
        }

        /// <summary>Ranged training requires an available bow; the ranged building spawns archers with a bow.</summary>
        [Fact]
        public void ShouldTrainRangedUnitsOnlyWhenRangedWeaponIsAvailable()
        {
            MissionDef mission = TestWorld.FlatMission();
            SimWorld world = TestWorld.Create(mission);
            world.Player(0).Wood = 300;
            world.Player(0).Gold = 300;
            Unit worker = TestWorld.AddUnit(world, "helot", 0, 8.5f, 4.5f);
            TestWorld.Place(world, "archery_range", 8, 4);
            Building range = TestWorld.FindBuilding(world, 0, "archery_range");
            Assert.True(TestWorld.RunUntil(world, () => range.Complete, 35f));

            world.Enqueue(new TrainUnitCommand { PlayerId = 0, BuildingId = range.Id, UnitDefId = "psiloi" });
            world.Step();
            Assert.Single(range.Queue);

            Assert.True(TestWorld.RunUntil(world, () => TestWorld.CountUnits(world, 0, "psiloi") == 1, 20f));
            Unit archer = TestWorld.FindUnit(world, 0, "psiloi");
            Assert.Equal("short_bow", archer.Loadout.Primary);
            Assert.Equal(string.Empty, archer.Loadout.Shield);
        }

        /// <summary>Tech effects apply to economy and armour calculations.</summary>
        [Fact]
        public void ShouldApplyTechEffectsWhenResearched()
        {
            MissionDef mission = TestWorld.FlatMission();
            SimWorld world = TestWorld.Create(mission);
            world.Player(0).Wood = 300;
            world.Player(0).Gold = 300;
            TestWorld.AddUnit(world, "helot", 0, 8.5f, 4.5f);
            Unit workshopWorker = TestWorld.AddUnit(world, "helot", 0, 10.5f, 5.5f);
            TestWorld.Place(world, "workshop", 8, 4);
            Building workshop = TestWorld.FindBuilding(world, 0, "workshop");
            Assert.True(TestWorld.RunUntil(world, () => workshop.Complete, 35f));
            world.Enqueue(new AssignWorkerCommand { PlayerId = 0, UnitIds = new[] { workshopWorker.Id }, BuildingId = workshop.Id });
            Assert.True(TestWorld.RunUntil(world, () => workshopWorker.State == UnitState.Working, 10f));

            world.Enqueue(new ResearchCommand { PlayerId = 0, BuildingId = workshop.Id, TechId = "logistics" });
            world.Step();
            world.Enqueue(new ResearchCommand { PlayerId = 0, BuildingId = workshop.Id, TechId = "bronze_cuirass" });
            world.Step();
            TestWorld.Run(world, 40f);

            Assert.Contains("logistics", world.Player(0).Techs);
            Assert.Contains("bronze_cuirass", world.Player(0).Techs);
            Assert.Equal(1.15f, world.Player(0).GatherMultiplier, 3);
            Assert.Equal(0.08f, world.Player(0).ArmorBonus, 3);

            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 13.5f, 10.5f);
            float expected = 0.1f + 0.08f + 0.14f; // base + tech + aspis
            Assert.Equal(expected, world.GetUnitArmor(hoplite), 3);
        }

        /// <summary>Food upkeep drains the stock and starvation caps health at 10 % without killing.</summary>
        [Fact]
        public void ShouldReduceHealthToTenPercentWhenArmyStarves()
        {
            MissionDef mission = TestWorld.FlatMission();
            mission.Players[0].Food = 0;
            SimWorld world = TestWorld.Create(mission);
            Unit hoplite = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 8.5f);

            TestWorld.Run(world, 30f);

            Assert.Equal(0f, world.Player(0).Food);
            Assert.True(world.Player(0).Starving);
            Assert.True(hoplite.Hp < hoplite.MaxHp, "Starvation must reduce unit health.");
            Assert.True(hoplite.Hp > hoplite.MaxHp * 0.5f);

            TestWorld.Run(world, 150f);

            Assert.Equal(hoplite.MaxHp * 0.1f, hoplite.Hp, 1);
            Assert.False(hoplite.IsDead);
            Assert.Contains(world.DrainEvents(), e => e is AlertEvent alert && alert.Kind == AlertKind.Danger);
        }

        /// <summary>Food upkeep per minute is deducted continuously while food lasts.</summary>
        [Fact]
        public void ShouldDeductFoodUpkeepWhenUnitsAreAlive()
        {
            MissionDef mission = TestWorld.FlatMission();
            mission.Players[0].Food = 200;
            SimWorld world = TestWorld.Create(mission);
            TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 8.5f); // 5 food per minute
            TestWorld.AddUnit(world, "helot", 0, 11.5f, 8.5f);   // 2 food per minute

            TestWorld.Run(world, 60f);

            // 200 - 7 - 50 (starting unit training not involved) => only upkeep; HQ gave no units.
            Assert.Equal(200f - 7f, world.Player(0).Food, 1);
        }

        /// <summary>Idle workers with auto salvage enabled recover equipment from nearby corpses.</summary>
        [Fact]
        public void ShouldRecoverEquipmentFromCorpseWhenWorkerSalvagesIt()
        {
            MissionDef mission = TestWorld.FlatMission();
            SimWorld world = TestWorld.Create(mission);
            Unit victor = TestWorld.AddUnit(world, "hoplite", 0, 11.5f, 8.5f);
            Unit victim = TestWorld.AddUnit(world, "immortal", 1, 12.5f, 8.5f);
            victim.Loadout = new Loadout("sword", "war_axe", "aspis");
            victim.Hp = 20f;

            world.Enqueue(new AttackCommand { PlayerId = 0, UnitIds = new[] { victor.Id }, TargetId = victim.Id });
            Assert.True(TestWorld.RunUntil(world, () => victim.IsDead, 20f), "The hoplite should defeat the wounded Immortal.");
            Corpse corpse = world.Corpses.Single();
            Assert.Equal("war_axe", corpse.Loadout.Secondary);

            Unit worker = TestWorld.AddUnit(world, "helot", 0, 12.0f, 9.6f);
            world.Enqueue(new SalvageCommand { PlayerId = 0, UnitIds = new[] { worker.Id }, CorpseId = corpse.Id });
            Assert.True(TestWorld.RunUntil(world, () => world.Player(0).LootStockOf("war_axe") == 1, 15f),
                "The worker should salvage the corpse and store the axe in the loot stock.");

            Assert.DoesNotContain(world.Corpses, c => c.Id == corpse.Id);
            Assert.Equal(1, world.Player(0).LootStockOf("war_axe"));
            Assert.True(world.DrainEvents().Any(e => e is EquipmentUnlockedEvent unlocked && unlocked.EquipmentId == "war_axe" && unlocked.Source == "salvaged"));
        }
    }
}
