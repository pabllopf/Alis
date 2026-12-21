//  --------------------------------------------------------------------------
//  File:SelectionGroupsTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Tests control groups and additive/toggle selection logic.</summary>
    public class SelectionGroupsTests
    {
        /// <summary>Assigning units to a group and recalling it selects the alive owned units.</summary>
        [Fact]
        public void ShouldAssignAndSelectAliveOwnedUnitsWhenRecallingGroup()
        {
            SimWorld world = TestWorld.Create();
            Unit first = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 8.5f);
            Unit second = TestWorld.AddUnit(world, "hoplite", 0, 9.5f, 8.5f);
            Unit enemy = TestWorld.AddUnit(world, "immortal", 1, 12.5f, 8.5f);
            SelectionGroups groups = new SelectionGroups();
            SelectionState selection = new SelectionState();

            groups.Assign(2, new[] { first.Id, second.Id, enemy.Id, first.Id });
            int selected = groups.Select(selection, world, 0, 2, false);

            Assert.Equal(2, selected);
            Assert.Equal(2, selection.UnitIds.Count);
            Assert.Contains(first.Id, selection.UnitIds);
            Assert.Contains(second.Id, selection.UnitIds);
            Assert.DoesNotContain(enemy.Id, selection.UnitIds);
            Assert.Equal(2, groups.CountFor(world, 0, 2));
        }

        /// <summary>Additive group selection keeps previously selected units.</summary>
        [Fact]
        public void ShouldKeepExistingSelectionWhenSelectingGroupAdditively()
        {
            SimWorld world = TestWorld.Create();
            Unit first = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 8.5f);
            Unit second = TestWorld.AddUnit(world, "hoplite", 0, 9.5f, 8.5f);
            SelectionGroups groups = new SelectionGroups();
            SelectionState selection = new SelectionState();
            selection.SetUnits(new[] { first.Id }, false);
            groups.Assign(1, new[] { second.Id });

            groups.Select(selection, world, 0, 1, true);

            Assert.Contains(second.Id, selection.UnitIds);
            Assert.Contains(first.Id, selection.UnitIds);
        }

        /// <summary>Pruning removes dead, missing and enemy units from groups.</summary>
        [Fact]
        public void ShouldPruneDeadAndEnemyUnitsFromGroups()
        {
            SimWorld world = TestWorld.Create();
            Unit alive = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 8.5f);
            Unit dead = TestWorld.AddUnit(world, "hoplite", 0, 9.5f, 8.5f);
            Unit enemy = TestWorld.AddUnit(world, "immortal", 1, 12.5f, 8.5f);
            dead.IsDead = true;
            SelectionGroups groups = new SelectionGroups();
            groups.Assign(3, new[] { alive.Id, dead.Id, enemy.Id, 99999 });

            groups.Prune(world, 0);

            Assert.Equal(new[] { alive.Id }, groups.Get(3));
            Assert.Equal(1, groups.CountFor(world, 0, 3));
        }

        /// <summary>Shift-clicking toggles one unit in and out of the selection; empty groups clear non-additive selection.</summary>
        [Fact]
        public void ShouldToggleUnitsAndHandleEmptyGroups()
        {
            SimWorld world = TestWorld.Create();
            Unit first = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 8.5f);
            SelectionState selection = new SelectionState();
            SelectionGroups groups = new SelectionGroups();

            selection.ToggleUnit(first.Id);
            Assert.Contains(first.Id, selection.UnitIds);
            selection.ToggleUnit(first.Id);
            Assert.Empty(selection.UnitIds);

            selection.SetUnits(new[] { first.Id }, false);
            groups.Select(selection, world, 0, 5, false);
            Assert.True(selection.IsEmpty);
            selection.SetUnits(new[] { first.Id }, false);
            groups.Select(selection, world, 0, 5, true);
            Assert.Contains(first.Id, selection.UnitIds);
        }
    }
}
