//  --------------------------------------------------------------------------
//  File:OrdersTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests patrol loops and Shift-queued movement orders.</summary>
    public class OrdersTests
    {
        /// <summary>A patrolling unit reaches the destination, returns to its start and stops on demand.</summary>
        [Fact]
        public void ShouldPatrolBetweenStartAndDestinationUntilStopped()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            Vector2 start = new Vector2(10.5f, 10.5f);
            Vector2 destination = new Vector2(14.5f, 10.5f);
            Unit unit = TestWorld.AddUnit(world, "hoplite", 0, start.X, start.Y);
            world.Enqueue(new PatrolCommand { PlayerId = 0, UnitIds = new[] { unit.Id }, Destination = destination });
            world.Step();
            Assert.Equal(UnitOrder.Patrol, unit.Order);

            Assert.True(TestWorld.RunUntil(world, () => Vector2.Distance(unit.Pos, destination) < 0.7f, 8f),
                "The patrol should reach its destination.");
            Assert.True(TestWorld.RunUntil(world, () => Vector2.Distance(unit.Pos, start) < 0.7f, 10f),
                "The patrol should return to its starting point.");

            world.Enqueue(new StopCommand { PlayerId = 0, UnitIds = new[] { unit.Id } });
            world.Step();
            Assert.Equal(UnitOrder.None, unit.Order);
            Assert.Equal(UnitState.Idle, unit.State);
        }

        /// <summary>Shift-queued move destinations are executed after the current move completes.</summary>
        [Fact]
        public void ShouldExecuteQueuedMovesAfterCurrentDestination()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            Vector2 first = new Vector2(14.5f, 10.5f);
            Vector2 second = new Vector2(14.5f, 14.5f);
            Unit unit = TestWorld.AddUnit(world, "hoplite", 0, 10.5f, 10.5f);
            world.Enqueue(new MoveCommand { PlayerId = 0, UnitIds = new[] { unit.Id }, Destination = first, Formation = Formation.Free });
            world.Step();
            world.Enqueue(new MoveCommand { PlayerId = 0, UnitIds = new[] { unit.Id }, Destination = second, Formation = Formation.Free, Queue = true });
            world.Step();
            Assert.Single(unit.QueuedMoves);

            Assert.True(TestWorld.RunUntil(world, () => unit.Order == UnitOrder.None && Vector2.Distance(unit.Pos, second) < 1.0f, 15f),
                "The queued destination should be reached after the first one.");
            Assert.Empty(unit.QueuedMoves);
            Assert.Equal(UnitOrder.None, unit.Order);
        }
    }
}
