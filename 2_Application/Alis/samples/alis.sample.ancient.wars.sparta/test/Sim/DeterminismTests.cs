//  --------------------------------------------------------------------------
//  File:DeterminismTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

using Alis.Sample.Ancient.Wars.Sparta.Game.Ai;
namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Replays scripted games to prove the simulation is deterministic.</summary>
    public class DeterminismTests
    {
        /// <summary>
        ///     Two worlds created from the real mission with the same seed and commands produce the
        ///     same state hash on every checkpoint, even with the AI training and launching a wave.
        /// </summary>
        [Fact]
        public void ShouldProduceIdenticalHashesWhenSameMissionIsReplayed()
        {
            GameDatabase database = GameDatabase.LoadDefault();
            MissionDef mission = GameDatabase.LoadDefaultMission();
            SimWorld a = SimWorld.Create(database, mission, 777UL);
            SimWorld b = SimWorld.Create(database, mission, 777UL);

            List<ulong> hashesA = new List<ulong>();
            List<ulong> hashesB = new List<ulong>();
            for (int tick = 1; tick <= 3000; tick++)
            {
                ApplyScript(a, tick);
                ApplyScript(b, tick);
                a.Step();
                b.Step();
                if (tick % 300 == 0)
                {
                    hashesA.Add(SimHash.Compute(a));
                    hashesB.Add(SimHash.Compute(b));
                }
            }

            Assert.Equal(hashesA, hashesB);
            Assert.NotEmpty(a.Units);
            Assert.True(a.Ai.WaveNumber >= 1, "The AI should have launched at least one wave within 100 s.");
            Assert.Equal(a.Ai.WaveNumber, b.Ai.WaveNumber);
            Assert.Equal(a.Units.Count, b.Units.Count);
        }

        /// <summary>A different command history produces a different state hash.</summary>
        [Fact]
        public void ShouldProduceDifferentHashesWhenCommandsDiffer()
        {
            SimWorld a = TestWorld.Create();
            SimWorld b = TestWorld.Create();
            Unit workerA = TestWorld.AddUnit(a, "ilota", 0, 8.5f, 6.5f);
            Unit workerB = TestWorld.AddUnit(b, "ilota", 0, 8.5f, 6.5f);

            a.Step();
            b.Step();
            Assert.Equal(SimHash.Compute(a), SimHash.Compute(b));

            a.Enqueue(new MoveCommand { PlayerId = 0, UnitIds = new[] { workerA.Id }, Destination = new Vector2(12.5f, 6.5f) });
            TestWorld.Run(a, 2f);
            TestWorld.Run(b, 2f);

            Assert.NotEqual(SimHash.Compute(a), SimHash.Compute(b));
            Assert.True(workerA.Pos.X > workerB.Pos.X);
        }

        /// <summary>Different seeds produce different random sequences.</summary>
        [Fact]
        public void ShouldProduceDifferentRandomSequencesWhenSeedsDiffer()
        {
            Rng a = new Rng(1UL);
            Rng aCopy = new Rng(1UL);
            Rng b = new Rng(2UL);

            Assert.Equal(a.NextULong(), aCopy.NextULong());
            Assert.NotEqual(a.NextULong(), b.NextULong());
        }

        /// <summary>
        /// Applies the script using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="tick">The tick</param>
        private static void ApplyScript(SimWorld world, int tick)
        {
            if (tick == 15)
            {
                // Gather wood with the two closest workers.
                ResourceNode tree = null;
                foreach (ResourceNode node in world.Nodes)
                {
                    if (node.Kind == "wood" && node.Col < 10)
                    {
                        tree = node;
                        break;
                    }
                }

                List<int> workers = new List<int>();
                foreach (Unit unit in world.Units)
                {
                    if (unit.OwnerId == 0 && unit.DefId == "ilota")
                    {
                        workers.Add(unit.Id);
                    }
                }

                if (tree != null && workers.Count >= 2)
                {
                    world.Enqueue(new GatherCommand { PlayerId = 0, UnitIds = new[] { workers[0], workers[1] }, NodeId = tree.Id });
                }
            }
            else if (tick == 40)
            {
                Building hq = FindBuilding(world, 0, "acropolis");
                if (hq != null)
                {
                    world.Enqueue(new TrainUnitCommand { PlayerId = 0, BuildingId = hq.Id, UnitDefId = "ilota" });
                }
            }
            else if (tick == 90)
            {
                Building hq = FindBuilding(world, 0, "acropolis");
                if (hq != null)
                {
                    world.Enqueue(new TrainUnitCommand { PlayerId = 0, BuildingId = hq.Id, UnitDefId = "ilota" });
                }
            }
            else if (tick == 140)
            {
                world.Enqueue(new PlaceBuildingCommand { PlayerId = 0, DefId = "granja", Col = 9, Row = 9 });
            }
            else if (tick == 200)
            {
                // Send the starting soldiers on an attack-move into the pass.
                List<int> soldiers = new List<int>();
                foreach (Unit unit in world.Units)
                {
                    if (unit.OwnerId == 0 && unit.Def.IsMilitary)
                    {
                        soldiers.Add(unit.Id);
                    }
                }

                if (soldiers.Count > 0)
                {
                    world.Enqueue(new MoveCommand { PlayerId = 0, UnitIds = soldiers.ToArray(), Destination = new Vector2(22.5f, 16.5f), AttackMove = true });
                }
            }
        }

        /// <summary>
        /// Finds the building using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="ownerId">The owner id</param>
        /// <param name="defId">The def id</param>
        /// <returns>The building</returns>
        private static Building FindBuilding(SimWorld world, int ownerId, string defId)
        {
            foreach (Building building in world.Buildings)
            {
                if (!building.IsDead && building.OwnerId == ownerId && building.DefId == defId)
                {
                    return building;
                }
            }

            return null;
        }
    }
}
