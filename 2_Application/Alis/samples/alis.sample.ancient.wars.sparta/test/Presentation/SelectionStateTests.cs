//  --------------------------------------------------------------------------
//  File:SelectionStateTests.cs
//  Alis Sample RTS - direct tests for unit/building selection helpers
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Exercises additive selection, toggling, ownership filtering and pruning.</summary>
    public class SelectionStateTests
    {
        /// <summary>Selection operations keep unit ids unique and clear the building selection when needed.</summary>
        [Fact]
        public void ShouldSetToggleAndClearSelection()
        {
            SelectionState selection = new SelectionState();
            Assert.True(selection.IsEmpty);

            selection.SetUnits(new[] { 1, 2, 2, 3 }, false);
            Assert.Equal(new[] { 1, 2, 3 }, selection.UnitIds);
            Assert.Equal(-1, selection.BuildingId);
            Assert.False(selection.IsEmpty);

            selection.SetUnits(new[] { 4, 1 }, true);
            Assert.Equal(new[] { 1, 2, 3, 4 }, selection.UnitIds);

            selection.SetUnits(new[] { 9 }, false);
            Assert.Equal(new[] { 9 }, selection.UnitIds);

            selection.SelectBuilding(42);
            Assert.True(selection.UnitIds.Count == 0);
            Assert.Equal(42, selection.BuildingId);

            selection.ToggleUnit(7);
            Assert.Equal(-1, selection.BuildingId);
            Assert.Equal(new[] { 7 }, selection.UnitIds);
            selection.ToggleUnit(7);
            Assert.Empty(selection.UnitIds);
            selection.Clear();
            Assert.True(selection.IsEmpty);
        }

        /// <summary>Pruning drops dead/missing units and destroyed buildings while keeping valid selections.</summary>
        [Fact]
        public void ShouldPruneDeadUnitsAndDestroyedBuildings()
        {
            SimWorld world = TestWorld.Create();
            Unit alive = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 8.5f);
            Unit dead = TestWorld.AddUnit(world, "hoplite", 0, 9.5f, 8.5f);
            Building building = TestWorld.FindBuilding(world, 0, "acropolis");
            dead.IsDead = true;
            SelectionState selection = new SelectionState();
            selection.SetUnits(new[] { alive.Id, dead.Id, 12345 }, false);
            selection.Prune(world, 0);
            Assert.Equal(new[] { alive.Id }, selection.UnitIds);

            selection.SelectBuilding(building.Id);
            selection.Prune(world, 0);
            Assert.Equal(building.Id, selection.BuildingId);
            building.IsDead = true;
            selection.Prune(world, 0);
            Assert.Equal(-1, selection.BuildingId);
        }

        /// <summary>Ownership and role filters only return alive units owned by the requested player.</summary>
        [Fact]
        public void ShouldFilterOwnedUnitsAndBuildingsByOwnerAndRole()
        {
            SimWorld world = TestWorld.Create();
            Unit worker = TestWorld.AddUnit(world, "helot", 0, 7.5f, 8.5f);
            Unit soldier = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 8.5f);
            Unit ally = TestWorld.AddUnit(world, "hoplite", 1, 12.5f, 8.5f);
            Building own = TestWorld.FindBuilding(world, 0, "acropolis");
            Building enemy = TestWorld.FindBuilding(world, 1, "tachara");
            SelectionState selection = new SelectionState();
            selection.SetUnits(new[] { worker.Id, soldier.Id, ally.Id }, false);

            Assert.Equal(new[] { worker, soldier }, selection.OwnUnits(world, 0));
            Assert.Equal(new[] { ally }, selection.OwnUnits(world, 1));
            Assert.Empty(selection.OwnUnits(world, 2));
            Assert.Equal(new[] { worker.Id }, selection.OwnUnitIds(world, 0, true, false));
            Assert.Equal(new[] { soldier.Id }, selection.OwnUnitIds(world, 0, false, true));
            Assert.Empty(selection.OwnUnitIds(world, 0, true, true));
            Assert.Equal(new[] { worker.Id, soldier.Id }, selection.OwnUnitIds(world, 0));
            Assert.Null(selection.OwnBuilding(world, 0));

            selection.SelectBuilding(own.Id);
            Assert.Same(own, selection.OwnBuilding(world, 0));
            Assert.Null(selection.OwnBuilding(world, 1));
            selection.SelectBuilding(enemy.Id);
            Assert.Null(selection.OwnBuilding(world, 0));
            Assert.Same(enemy, selection.OwnBuilding(world, 1));
            selection.SelectBuilding(99999);
            Assert.Null(selection.OwnBuilding(world, 0));
        }
    }
}
