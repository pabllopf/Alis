//  --------------------------------------------------------------------------
//  File:FogOfWarTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Tests per-player fog of war: vision, explored memory, hidden enemies and acquisition.</summary>
    public class FogOfWarTests
    {
        /// <summary>Vision reveals cells around own units and buildings while distant cells stay unknown.</summary>
        [Fact]
        public void ShouldRevealAroundOwnEntitiesAndKeepFarCellsUnknown()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            Unit scout = TestWorld.AddUnit(world, "hoplita", 0, 25.5f, 20.5f);
            world.UpdateVisibility();
            VisibilityGrid human = world.VisibilityFor(0);

            Assert.Equal(VisibilityState.Visible, human.StateAt(2, 2));
            Assert.Equal(VisibilityState.Visible, human.StateAt(25, 20));
            Assert.Equal(VisibilityState.Visible, human.StateAt(31, 20));
            Assert.Equal(VisibilityState.Unknown, human.StateAt(38, 28));
            Assert.Equal(VisibilityState.Unknown, human.StateAt(16, 20));
            Assert.True(world.IsUnitVisibleTo(scout, 0));
        }

        /// <summary>Cells seen once become explored and remain remembered when the unit moves away.</summary>
        [Fact]
        public void ShouldRememberExploredCellsAfterUnitsLeave()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            Unit scout = TestWorld.AddUnit(world, "hoplita", 0, 25.5f, 20.5f);
            world.UpdateVisibility();
            Assert.True(world.IsCellVisibleTo(0, 25, 20));

            scout.Pos = new Vector2(3.5f, 12.5f);
            world.UpdateVisibility();

            Assert.False(world.IsCellVisibleTo(0, 25, 20));
            Assert.True(world.IsCellExploredTo(0, 25, 20));
            Assert.Equal(VisibilityState.Explored, world.VisibilityFor(0).StateAt(25, 20));
            Assert.True(world.IsCellVisibleTo(0, 3, 12));
            Assert.Equal(VisibilityState.Unknown, world.VisibilityFor(0).StateAt(16, 20));
        }

        /// <summary>Enemy units and buildings are hidden outside vision and become visible when scouted.</summary>
        [Fact]
        public void ShouldHideEnemyEntitiesUntilScoutedAndKeepPerPlayerVisibility()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            Unit watcher = TestWorld.AddUnit(world, "ilota", 0, 22.5f, 10.5f);
            Unit enemy = TestWorld.AddUnit(world, "hoplita", 1, 35.5f, 15.5f);
            Building enemyPalace = TestWorld.FindBuilding(world, 1, "tachara");
            world.UpdateVisibility();

            Assert.False(world.IsUnitVisibleTo(enemy, 0));
            Assert.False(world.IsBuildingVisibleTo(enemyPalace, 0));
            Assert.True(world.IsUnitVisibleTo(enemy, 1));
            Assert.True(world.IsBuildingVisibleTo(enemyPalace, 1));
            Assert.True(world.IsBuildingVisibleTo(TestWorld.FindBuilding(world, 0, "acropolis"), 0));

            enemy.Pos = new Vector2(24.5f, 10.5f);
            world.UpdateVisibility();
            Assert.True(world.IsUnitVisibleTo(enemy, 0));

            watcher.Pos = new Vector2(33.5f, 3.5f);
            world.UpdateVisibility();
            Assert.True(world.IsBuildingVisibleTo(enemyPalace, 0));
        }

        /// <summary>Automatic target acquisition ignores hidden enemies and engages once they enter vision.</summary>
        [Fact]
        public void ShouldIgnoreHiddenEnemyUntilItBecomesVisible()
        {
            SimWorld world = TestWorld.Create(TestWorld.FlatMission(40, 30));
            Unit hunter = TestWorld.AddUnit(world, "hoplita", 0, 22.5f, 10.5f);
            Unit prey = TestWorld.AddUnit(world, "hoplita", 1, 32.5f, 10.5f);
            world.UpdateVisibility();

            TestWorld.Run(world, 2f);
            Assert.Equal(-1, hunter.TargetId);
            Assert.Equal(-1, prey.TargetId);
            Assert.Equal(prey.MaxHp, prey.Hp);

            prey.Pos = new Vector2(26.5f, 10.5f);
            prey.Anchor = prey.Pos;
            prey.HasAnchor = true;
            world.UpdateVisibility();
            bool damaged = TestWorld.RunUntil(world, () => prey.Hp < prey.MaxHp - 0.5f || hunter.Hp < hunter.MaxHp - 0.5f, 15f);

            Assert.True(damaged, "Visible enemies must be acquired and attacked.");
        }

        /// <summary>The visibility grid reports out-of-bounds cells as unknown and clamps reveal discs.</summary>
        [Fact]
        public void ShouldReportUnknownOutsideBoundsAndRevealDiscs()
        {
            VisibilityGrid grid = new VisibilityGrid(10, 8);

            grid.Reveal(new Vector2(0.2f, 0.2f), 3f);

            Assert.Equal(VisibilityState.Visible, grid.StateAt(0, 0));
            Assert.Equal(VisibilityState.Visible, grid.StateAt(2, 0));
            Assert.Equal(VisibilityState.Unknown, grid.StateAt(3, 3));
            Assert.Equal(VisibilityState.Unknown, grid.StateAt(-1, 0));
            Assert.Equal(VisibilityState.Unknown, grid.StateAt(10, 8));

            grid.ClearVisible();
            Assert.Equal(VisibilityState.Explored, grid.StateAt(0, 0));
            Assert.False(grid.IsVisible(0, 0));
            Assert.True(grid.IsExplored(0, 0));
        }
    }
}
