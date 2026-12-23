//  --------------------------------------------------------------------------
//  File:AnimalEcologyTests.cs
//  Alis Sample RTS - ecosystem species, wandering, fleeing and hunting behaviour
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Verifies ecosystem animals, their movement territory, hunting and persistence.</summary>
    public class AnimalEcologyTests
    {
        /// <summary>Each ecosystem gets native species and all missions classify into a known ecosystem.</summary>
        [Fact]
        public void EcosystemsShouldSelectNativeSpeciesAcrossMissions()
        {
            GameDatabase db = TestWorld.Database();
            Assert.Equal("highlands", AnimalSpecies.EcosystemFor(GameDatabase.LoadMission("thermopylae")));
            Assert.Equal("desert", AnimalSpecies.EcosystemFor(GameDatabase.LoadMission("persia_desert")));
            Assert.Equal("nile", AnimalSpecies.EcosystemFor(GameDatabase.LoadMission("egypt")));
            Assert.Equal("coast", AnimalSpecies.EcosystemFor(GameDatabase.LoadMission("sparta_coast")));
            Assert.Equal("islands", AnimalSpecies.EcosystemFor(GameDatabase.LoadMission("sparta_islands")));
            Assert.Equal("plains", AnimalSpecies.EcosystemFor(GameDatabase.LoadMission("sparta_plain")));
            Assert.Equal("wetlands", AnimalSpecies.EcosystemFor(GameDatabase.LoadMission("lake_of_war")));

            HashSet<string> seenSpecies = new HashSet<string>();
            List<MissionInfo> templates = MissionCatalog.Missions
                .Concat(MissionCatalog.CustomTemplates)
                .Concat(MissionCatalog.SpecialTemplates)
                .ToList();
            foreach (MissionInfo info in templates)
            {
                MissionDef mission = GameDatabase.LoadMission(info.Id);
                string ecosystem = AnimalSpecies.EcosystemFor(mission);
                Assert.Contains(ecosystem, new[] { "highlands", "forest", "plains", "desert", "nile", "wetlands", "coast", "islands" });
                string[] native = AnimalSpecies.ForEcosystem(ecosystem);
                Assert.True(native.Length >= 2, ecosystem + " should offer at least two native species");
                foreach (string species in native)
                {
                    Assert.True(AnimalSpecies.IsNative(species, ecosystem), species + " should be native to " + ecosystem);
                }
            }

            foreach (string missionId in new[] { "thermopylae", "persia_desert", "egypt", "sparta_coast", "sparta_islands", "sparta_plain" })
            {
                MissionDef mission = GameDatabase.LoadMission(missionId);
                SimWorld world = SimWorld.Create(db, mission);
                string ecosystem = AnimalSpecies.EcosystemFor(mission);
                List<ResourceNode> hunts = world.Nodes.Where(n => n.IsHunt).ToList();
                Assert.NotEmpty(hunts);
                HashSet<string> missionSpecies = new HashSet<string>();
                foreach (ResourceNode node in hunts)
                {
                    Assert.True(AnimalSpecies.IsNative(node.Species, ecosystem), $"{missionId}: {node.Species} is not native to {ecosystem}");
                    Assert.True(Vector2.Distance(node.Center, node.Home) < 0.01f, "Animals should start at their home cell");
                    missionSpecies.Add(node.Species);
                    seenSpecies.Add(node.Species);
                }

                Assert.True(missionSpecies.Count >= 2, missionId + " should mix at least two native species");
            }

            Assert.True(seenSpecies.Count >= 5, "All ecosystems together should expose the complete animal roster");
            Assert.Equal("deer", AnimalSpecies.PickForEcosystem("plains", 0));
            Assert.Equal("gazelle", AnimalSpecies.PickForEcosystem("desert", 0));
            Assert.Equal("oryx", AnimalSpecies.PickForEcosystem("desert", 1));
            Assert.Equal("gazelle", AnimalSpecies.PickForEcosystem("nile", 0));
        }

        /// <summary>Animals wander deterministically, stay near home and keep the map cell in sync.</summary>
        [Fact]
        public void AnimalsShouldWanderDeterministicallyWithinTheirTerritory()
        {
            MissionDef mission = TestWorld.FlatMission(30, 20);
            mission.Nodes.Add(new NodeDef { Kind = "hunt", Col = 15, Row = 10, Amount = 60 });
            SimWorld first = TestWorld.Create(mission, 4242UL);
            SimWorld second = TestWorld.Create(mission, 4242UL);
            ResourceNode a = first.Nodes.Single(n => n.IsHunt);
            ResourceNode b = second.Nodes.Single(n => n.IsHunt);
            Vector2 start = a.Center;
            Assert.Equal(a.Species, b.Species);
            Assert.False(string.IsNullOrEmpty(a.Species));
            Assert.Equal(15.5f, start.X, 3);
            Assert.Equal(10.5f, start.Y, 3);

            bool moved = false;
            for (int i = 0; i < 600; i++)
            {
                first.Step();
                second.Step();
                if (Vector2.Distance(a.Center, start) > 0.5f)
                {
                    moved = true;
                }

                Assert.True(Vector2.Distance(a.Center, a.Home) <= 13.5f, "Animal wandered outside its territory");
                MapGrid map = first.Map;
                Assert.True(map.IsTerrainWalkable(a.Col, a.Row), "Animal entered blocked terrain");
                Assert.Equal((int) System.MathF.Floor(a.Center.X), a.Col);
                Assert.Equal((int) System.MathF.Floor(a.Center.Y), a.Row);
                Assert.Equal(a.Id, map.NodeAt(a.Col, a.Row));
                Assert.Equal(a.Center.X, b.Center.X, 4);
                Assert.Equal(a.Center.Y, b.Center.Y, 4);
            }

            Assert.True(moved, "Animals should wander away from their spawn cell");
            Assert.Equal(SimHash.Compute(first), SimHash.Compute(second));
        }

        /// <summary>A hunter chases, catches and harvests a fleeing animal until it is depleted.</summary>
        [Fact]
        public void HuntersShouldChaseAndHarvestFleeingAnimals()
        {
            MissionDef mission = TestWorld.FlatMission(30, 20);
            mission.Nodes.Add(new NodeDef { Kind = "hunt", Col = 16, Row = 10, Amount = 40 });
            SimWorld world = TestWorld.Create(mission);
            PlayerState player = world.Player(0);
            float initialFood = player.TotalFoodCollected;
            ResourceNode hunt = world.Nodes.Single(n => n.IsHunt);
            Vector2 start = hunt.Center;
            Unit worker = TestWorld.AddUnit(world, "helot", 0, 10.5f, 10.5f);
            world.Enqueue(new HuntCommand { PlayerId = 0, UnitIds = new[] { worker.Id }, NodeId = hunt.Id });
            bool movedWhileHunted = false;
            bool delivered = TestWorld.RunUntil(world, () =>
            {
                if (hunt.Depleted)
                {
                    return player.TotalFoodCollected >= initialFood + 9f;
                }

                if (Vector2.Distance(hunt.Center, start) > 0.35f)
                {
                    movedWhileHunted = true;
                }

                return player.TotalFoodCollected >= initialFood + 9f;
            }, 45f);

            Assert.True(movedWhileHunted, "The animal should move away when a hunter approaches");
            Assert.True(delivered, "The hunter should deliver food from the moving animal");
            Assert.True(player.TotalFoodCollected >= initialFood + 8f);
            Assert.True(hunt.Depleted || hunt.Amount < 40f);
        }

        /// <summary>Active animal movement survives a save/load roundtrip with identical SimHash.</summary>
        [Fact]
        public void ShouldPersistMovingAnimalStateAcrossSaveRoundtrip()
        {
            GameDatabase database = TestWorld.Database();
            MissionDef mission = TestWorld.FlatMission(30, 20);
            mission.Nodes.Add(new NodeDef { Kind = "hunt", Col = 15, Row = 10, Amount = 60 });
            SimWorld world = SimWorld.Create(database, mission);
            TestWorld.Run(world, 7f);
            ResourceNode node = world.Nodes.Single(n => n.IsHunt);
            string json = SaveStore.SaveToJson(world, new SaveMetadata { MissionId = "animals" }, out string hash);
            SimWorld loaded = SaveStore.LoadFromJson(json, database, out _, mission);
            Assert.Equal(hash, SimHash.ComputeHex(loaded));
            ResourceNode restored = loaded.Nodes.Single(n => n.IsHunt);
            Assert.Equal(node.Species, restored.Species);
            Assert.Equal(node.Center.X, restored.Center.X, 3);
            Assert.Equal(node.Center.Y, restored.Center.Y, 3);
            Assert.Equal(node.Home.X, restored.Home.X, 3);
            Assert.Equal(node.MoveTarget.X, restored.MoveTarget.X, 3);
            Assert.Equal(node.MoveTarget.Y, restored.MoveTarget.Y, 3);
            Assert.Equal(node.IdleTimer, restored.IdleTimer, 3);
            Assert.Equal(node.Facing, restored.Facing, 3);
            Assert.Equal(node.Id, loaded.Map.NodeAt(restored.Col, restored.Row));
        }

        /// <summary>Campaign animals roam visibly across their map territory and stay on walkable cells.</summary>
        [Fact]
        public void CampaignAnimalsShouldRoamVisiblyAcrossTheMap()
        {
            GameDatabase db = TestWorld.Database();
            foreach (string missionId in new[] { "thermopylae", "persia_desert", "egypt" })
            {
                SimWorld world = SimWorld.Create(db, GameDatabase.LoadMission(missionId));
                List<ResourceNode> hunts = world.Nodes.Where(n => n.IsHunt).ToList();
                Dictionary<int, Vector2> starts = hunts.ToDictionary(n => n.Id, n => n.Center);
                TestWorld.Run(world, 14f);
                float maxTravel = 0f;
                foreach (ResourceNode hunt in hunts)
                {
                    if (hunt.Depleted)
                    {
                        continue;
                    }

                    maxTravel = System.MathF.Max(maxTravel, Vector2.Distance(hunt.Center, starts[hunt.Id]));
                    Assert.True(world.Map.IsTerrainWalkable(hunt.Col, hunt.Row));
                    Assert.Equal(hunt.Id, world.Map.NodeAt(hunt.Col, hunt.Row));
                }

                Assert.True(maxTravel > 2.2f, $"{missionId}: animals should visibly roam the map (max {maxTravel:0.00}).");
            }
        }
    }
}
