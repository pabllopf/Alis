//  --------------------------------------------------------------------------
//  File:PerformanceBudgetTests.cs
//  F5-04 / F4-92 simulation budget: 500 units + 200 buildings, average tick time
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Measures the large-battle tick budget and validates the physics broadphase.</summary>
    public class PerformanceBudgetTests
    {
        /// <summary>Alis.Core.Physic AABB queries return nearby unit bodies and ignore distant ones.</summary>
        [Fact]
        public void ShouldQueryPhysicsBroadPhaseByAabb()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 40));
            Unit nearA = TestWorld.AddUnit(world, "hoplite", 0, 5.5f, 5.5f);
            Unit nearB = TestWorld.AddUnit(world, "psiloi", 0, 6.0f, 6.0f);
            Unit far = TestWorld.AddUnit(world, "hoplite", 1, 30.0f, 30.0f);
            world.Step();

            List<int> results = new List<int>();
            world.Physics.QueryUnits(new Vector2(5.5f, 5.5f), 2f, results);
            Assert.Contains(nearA.Id, results);
            Assert.Contains(nearB.Id, results);
            Assert.DoesNotContain(far.Id, results);
            Assert.NotNull(world.Physics.GetUnitBody(nearA.Id));
            Assert.Equal(3, world.Physics.UnitBodyCount);
        }

        /// <summary>The designated 500-unit + 200-building battle stays under the 4 ms average tick budget.</summary>
        [Fact]
        public void ShouldStayWithinTickBudgetForLargeBattle()
        {
            GameDatabase db = TestWorld.Database();
            MissionDef mission = TestWorld.FlatMission(48, 40);
            mission.Players[0].Gold = 5000;
            mission.Players[1].Gold = 5000;
            SimWorld world = TestWorld.Create(mission);
            int buildingCount = 0;
            for (int row = 1; row < 38 && buildingCount < 200; row += 2)
            {
                for (int col = 1; col < 47 && buildingCount < 200; col += 3)
                {
                    if (Math.Abs(col - 2) < 5 && Math.Abs(row - 2) < 5) continue;
                    if (Math.Abs(col - 40) < 5 && Math.Abs(row - 2) < 5) continue;
                    world.SpawnBuilding("storehouse", buildingCount % 2, col, row, true);
                    buildingCount++;
                }
            }

            Assert.Equal(200, buildingCount);
            int unitCount = 0;
            for (int i = 0; i < 250; i++)
            {
                float x = 3.5f + (i % 25) * 1.6f;
                float y = 12.5f + (i / 25) * 1.6f;
                TestWorld.AddUnit(world, i % 2 == 0 ? "hoplite" : "psiloi", 0, x, y);
                TestWorld.AddUnit(world, i % 2 == 0 ? "immortal" : "persian_archer", 1, x + 0.6f, y + 0.6f);
                unitCount += 2;
            }

            Assert.True(unitCount >= 500);
            world.Enqueue(new MoveCommand { PlayerId = 0, UnitIds = new int[] { world.Units[0].Id }, Destination = new Vector2(24.5f, 20.5f), AttackMove = true });
            for (int i = 0; i < 20; i++) world.Step();

            Stopwatch watch = Stopwatch.StartNew();
            const int measuredTicks = 60;
            for (int i = 0; i < measuredTicks; i++) world.Step();
            watch.Stop();
            double averageMs = watch.Elapsed.TotalMilliseconds / measuredTicks;
            Assert.True(averageMs <= 4.0, $"Average tick time for 500 units + 200 buildings was {averageMs:0.00} ms (budget 4 ms).");
        }
    }
}
