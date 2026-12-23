//  --------------------------------------------------------------------------
//  File:FormationTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Ai;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Ai
{
    /// <summary>Tests the slot layout computed for group moves.</summary>
    public class FormationTests
    {
        /// <summary>
        /// Groups the count
        /// </summary>
        /// <param name="count">The count</param>
        /// <param name="startX">The start</param>
        /// <param name="y">The </param>
        /// <returns>The units</returns>
        private static List<Unit> Group(int count, float startX = 5f, float y = 5f)
        {
            List<Unit> units = new List<Unit>();
            for (int i = 0; i < count; i++)
            {
                units.Add(new Unit { Id = i + 1, Pos = new Vector2(startX, y) });
            }

            return units;
        }

        /// <summary>Every unit moves to the same point in free formation.</summary>
        [Fact]
        public void ShouldSendEveryUnitToDestinationWhenFormationIsFree()
        {
            List<Vector2> slots = FormationLayouts.ComputeSlots(Group(4), new Vector2(12f, 5f), Formation.Free);

            Assert.Equal(4, slots.Count);
            Assert.All(slots, slot => Assert.Equal(new Vector2(12f, 5f), slot));
        }

        /// <summary>A single unit always goes exactly to the destination.</summary>
        [Theory]
        [InlineData(Formation.Line)]
        [InlineData(Formation.Column)]
        [InlineData(Formation.Free)]
        public void ShouldPlaceLoneUnitAtDestinationForAnyFormation(Formation formation)
        {
            List<Vector2> slots = FormationLayouts.ComputeSlots(Group(1), new Vector2(12f, 5f), formation);

            Assert.Single(slots);
            Assert.Equal(new Vector2(12f, 5f), slots[0]);
        }

        /// <summary>A line spreads units perpendicular to the movement direction around the destination.</summary>
        [Fact]
        public void ShouldSpreadUnitsLaterallyWhenFormationIsLine()
        {
            List<Vector2> slots = FormationLayouts.ComputeSlots(Group(3), new Vector2(12f, 5f), Formation.Line);

            Assert.Equal(3, slots.Count);
            // Movement is towards +X, so lateral offsets are on Y.
            Assert.Equal(12f, slots[0].X, 3);
            Assert.Equal(5f - FormationLayouts.Spacing, slots[0].Y, 3);
            Assert.Equal(5f, slots[1].Y, 3);
            Assert.Equal(5f + FormationLayouts.Spacing, slots[2].Y, 3);
            Assert.Equal(new Vector2(12f, 5f), slots[1]);
        }

        /// <summary>A column stacks units behind the destination along the opposite of the advance direction.</summary>
        [Fact]
        public void ShouldStackUnitsBehindDestinationWhenFormationIsColumn()
        {
            List<Vector2> slots = FormationLayouts.ComputeSlots(Group(3), new Vector2(12f, 5f), Formation.Column);

            Assert.Equal(3, slots.Count);
            Assert.Equal(new Vector2(12f, 5f), slots[0]);
            Assert.Equal(12f - FormationLayouts.Spacing, slots[1].X, 3);
            Assert.Equal(12f - FormationLayouts.Spacing * 2f, slots[2].X, 3);
            Assert.Equal(5f, slots[1].Y, 3);
        }

        /// <summary>Large lines wrap into rows so the formation stays compact.</summary>
        [Fact]
        public void ShouldWrapIntoSecondRowWhenLineExceedsEightUnits()
        {
            List<Vector2> slots = FormationLayouts.ComputeSlots(Group(9), new Vector2(12f, 5f), Formation.Line);

            Assert.Equal(9, slots.Count);
            // Ninth unit starts a row one spacing behind the front row.
            Assert.Equal(12f - FormationLayouts.Spacing, slots[8].X, 3);
            Assert.Equal(5f, slots[8].Y, 3);
            for (int i = 0; i < 8; i++)
            {
                Assert.Equal(12f, slots[i].X, 3);
            }
        }

        /// <summary>Mixed selections place melee and animals in front, then ranged, siege and workers.</summary>
        [Fact]
        public void ShouldArrangeMixedSelectionByLogicalRoleFromFrontToRear()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(30, 20));
            Unit worker = TestWorld.AddUnit(world, "helot", 0, 5.5f, 5.5f);
            Unit archer = TestWorld.AddUnit(world, "persian_archer", 0, 5.5f, 5.5f);
            Unit siege = TestWorld.AddUnit(world, "catapult", 0, 5.5f, 5.5f);
            Unit melee = TestWorld.AddUnit(world, "hoplite", 0, 5.5f, 5.5f);
            Unit animal = TestWorld.AddUnit(world, "elephant", 0, 5.5f, 5.5f);
            List<Unit> units = new List<Unit> { worker, archer, siege, melee, animal };
            Vector2 destination = new Vector2(18f, 10f);

            List<Vector2> slots = FormationLayouts.ComputeSlots(world, units, destination, Formation.Line, new Vector2(1f, 0f));

            Assert.Equal(destination.X, slots[3].X, 3);
            Assert.Equal(destination.X, slots[4].X, 3);
            Assert.Equal(destination.X - FormationLayouts.Spacing, slots[1].X, 3);
            Assert.Equal(destination.X - FormationLayouts.Spacing * 2f, slots[2].X, 3);
            Assert.Equal(destination.X - FormationLayouts.Spacing * 3f, slots[0].X, 3);
            Assert.NotEqual(slots[3].Y, slots[4].Y);
            Assert.Equal(destination.Y, (slots[3].Y + slots[4].Y) * 0.5f, 3);
        }

        /// <summary>Column formation keeps the same logical role order from the front unit to the rear.</summary>
        [Fact]
        public void ShouldOrderColumnByRoleBehindTheFrontSlot()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(30, 20));
            Unit worker = TestWorld.AddUnit(world, "helot", 0, 5.5f, 5.5f);
            Unit archer = TestWorld.AddUnit(world, "persian_archer", 0, 5.5f, 5.5f);
            Unit siege = TestWorld.AddUnit(world, "catapult", 0, 5.5f, 5.5f);
            Unit melee = TestWorld.AddUnit(world, "hoplite", 0, 5.5f, 5.5f);
            List<Unit> units = new List<Unit> { worker, archer, siege, melee };
            Vector2 destination = new Vector2(14f, 9f);

            List<Vector2> slots = FormationLayouts.ComputeSlots(world, units, destination, Formation.Column, new Vector2(0f, 1f));

            Assert.Equal(destination.Y, slots[3].Y, 3);
            Assert.Equal(destination.Y - FormationLayouts.Spacing, slots[1].Y, 3);
            Assert.Equal(destination.Y - FormationLayouts.Spacing * 2f, slots[2].Y, 3);
            Assert.Equal(destination.Y - FormationLayouts.Spacing * 3f, slots[0].Y, 3);
            Assert.Equal(destination.X, slots[0].X, 3);
        }

        /// <summary>An explicit facing vector rotates the line perpendicular to the chosen battle front.</summary>
        [Fact]
        public void ShouldOrientLineUsingExplicitFacingVector()
        {
            Vector2 destination = new Vector2(10f, 10f);
            List<Vector2> facingDown = FormationLayouts.ComputeSlots(Group(2), destination, Formation.Line, new Vector2(0f, 1f));

            Assert.Equal(destination.Y, facingDown[0].Y, 3);
            Assert.Equal(destination.Y, facingDown[1].Y, 3);
            Assert.Equal(destination.X + FormationLayouts.Spacing * 0.5f, facingDown[0].X, 3);
            Assert.Equal(destination.X - FormationLayouts.Spacing * 0.5f, facingDown[1].X, 3);
        }

        /// <summary>An empty group produces no slots.</summary>
        [Fact]
        public void ShouldReturnNoSlotsWhenGroupIsEmpty()
        {
            Assert.Empty(FormationLayouts.ComputeSlots(new List<Unit>(), Vector2.Zero, Formation.Line));
            Assert.Empty(FormationLayouts.ComputeSlots(null, Vector2.Zero, Formation.Line));
        }
    }
}
