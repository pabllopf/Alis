//  --------------------------------------------------------------------------
//  File:SimWorldStatusEffectsTests.cs
//  Alis Sample RTS - timed statuses, vision pulses and building aura tests
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Exercises status application/expiry, damage over time, healing auras and enemy slows.</summary>
    public class SimWorldStatusEffectsTests
    {
        /// <summary>Applying a status validates arguments, keeps the stronger effect and emits an event.</summary>
        [Fact]
        public void ApplyStatus_ShouldValidateRefreshAndEmitEvent()
        {
            SimWorld world = TestWorld.Create();
            Unit target = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 8.5f);
            world.DrainEvents();

            world.ApplyStatus(null, StatusKind.Poison, 2f, 1f, 0);
            world.ApplyStatus(target, StatusKind.Poison, 0f, 1f, 0);
            world.ApplyStatus(target, StatusKind.Poison, -1f, 1f, 0);
            Assert.Empty(world.Events);
            Assert.False(world.HasStatus(target, StatusKind.Poison));

            world.ApplyStatus(target, StatusKind.Poison, 2f, 3f, 1);
            Assert.Single(target.Statuses);
            StatusEffect first = target.Statuses.Single();
            Assert.Equal(2f, first.TimeLeft, 3);
            Assert.Equal(3f, first.Magnitude, 3);
            Assert.Equal(1, first.SourceOwnerId);
            StatusAppliedEvent applied = world.DrainEvents().OfType<StatusAppliedEvent>().Single();
            Assert.Equal(target.Id, applied.UnitId);
            Assert.Equal(StatusKind.Poison, applied.Kind);

            world.ApplyStatus(target, StatusKind.Poison, 1f, 1f, 2);
            Assert.Single(target.Statuses);
            StatusEffect refreshed = target.Statuses[0];
            Assert.Equal(2f, refreshed.TimeLeft, 3);
            Assert.Equal(3f, refreshed.Magnitude, 3);
            Assert.Equal(2, refreshed.SourceOwnerId);

            world.ApplyStatus(target, StatusKind.Poison, 5f, 2f, 3);
            Assert.Equal(5f, refreshed.TimeLeft, 3);
            Assert.Equal(3f, refreshed.Magnitude, 3);
            Assert.Equal(3, refreshed.SourceOwnerId);
        }

        /// <summary>Poison and burn tick down health, regeneration heals and expires, and statuses are removed.</summary>
        [Fact]
        public void UpdateStatuses_ShouldDamageHealAndExpire()
        {
            SimWorld world = TestWorld.Create();
            Unit poisoned = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 8.5f);
            Unit regenerating = TestWorld.AddUnit(world, "hoplite", 0, 9.5f, 8.5f);
            poisoned.Hp = 100f;
            regenerating.Hp = regenerating.MaxHp - 20f;
            float initialRegen = regenerating.Hp;
            world.ApplyStatus(poisoned, StatusKind.Poison, 0.5f, 6f, 1);
            world.ApplyStatus(poisoned, StatusKind.Burn, 0.5f, 4f, 1);
            world.ApplyStatus(regenerating, StatusKind.Regen, 0.5f, 12f, 0);
            Assert.True(world.TryGetStatusMagnitude(poisoned, StatusKind.Poison, out float poison));
            Assert.Equal(6f, poison, 3);

            world.StepMany(20);
            Assert.True(poisoned.Hp < 100f);
            Assert.True(regenerating.Hp > initialRegen);
            Assert.InRange(regenerating.Hp, 0f, regenerating.MaxHp);
            Assert.False(world.HasStatus(poisoned, StatusKind.Poison));
            Assert.False(world.HasStatus(poisoned, StatusKind.Burn));
            Assert.False(world.HasStatus(regenerating, StatusKind.Regen));

            Unit fragile = TestWorld.AddUnit(world, "hoplite", 0, 12.5f, 8.5f);
            fragile.Hp = 0.1f;
            world.ApplyStatus(fragile, StatusKind.Poison, 1f, 100f, 1);
            world.Step();
            Assert.False(world.TryGetUnit(fragile.Id, out _));
        }

        /// <summary>Vision pulses reveal an area only for valid owners and expire after their duration.</summary>
        [Fact]
        public void RevealPulse_ShouldRevealAreaForOwnerUntilExpiry()
        {
            SimWorld world = TestWorld.Create();
            MapGrid map = world.Map;
            RevealPulseTests(world, map);
        }

        /// <summary>
        /// Reveals the pulse tests using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="map">The map</param>
        private static void RevealPulseTests(SimWorld world, MapGrid map)
        {
            int hiddenCol = 15;
            int hiddenRow = 10;
            Assert.False(world.IsCellVisibleTo(0, hiddenCol, hiddenRow));

            world.RevealPulse(-1, new Vector2(15.5f, 10.5f), 3f, 1f);
            world.RevealPulse(99, new Vector2(15.5f, 10.5f), 3f, 1f);
            world.RevealPulse(0, new Vector2(15.5f, 10.5f), 0f, 1f);
            world.RevealPulse(0, new Vector2(15.5f, 10.5f), 3f, 0f);
            world.UpdateVisibility();
            Assert.False(world.IsCellVisibleTo(0, hiddenCol, hiddenRow));

            world.RevealPulse(0, new Vector2(15.5f, 10.5f), 3f, 1f);
            world.StepMany(5);
            Assert.True(world.IsCellVisibleTo(0, hiddenCol, hiddenRow));

            world.StepMany(40);
            Assert.False(world.IsCellVisibleTo(0, hiddenCol, hiddenRow));
            Assert.True(world.IsCellExploredTo(0, hiddenCol, hiddenRow));
            Assert.True(map.InBounds(hiddenCol, hiddenRow));
        }

        /// <summary>A completed sanctuary heals nearby damaged allies but not enemies or full-health units.</summary>
        [Fact]
        public void BuildingAura_ShouldHealAlliesOnlyInsideRadius()
        {
            SimWorld world = TestWorld.Create();
            world.SpawnBuilding("sanctuary", 0, 8, 8, true);
            Unit ally = TestWorld.AddUnit(world, "hoplite", 0, 9.5f, 8.5f);
            Unit enemy = TestWorld.AddUnit(world, "hoplite", 1, 10.5f, 8.5f);
            Unit full = TestWorld.AddUnit(world, "hoplite", 0, 8.5f, 9.5f);
            ally.Hp = 40f;
            enemy.Hp = 40f;
            full.Hp = full.MaxHp;
            ally.Stance = Stance.Passive;
            enemy.Stance = Stance.Passive;
            full.Stance = Stance.Passive;
            for (int i = 0; i < 30; i++)
            {
                world.Step();
                enemy.Hp = 40f;
                ally.Stance = Stance.Passive;
                enemy.Stance = Stance.Passive;
                full.Stance = Stance.Passive;
            }

            Assert.True(ally.Hp > 40f);
            Assert.Equal(40f, enemy.Hp, 3);
            Assert.Equal(full.MaxHp, full.Hp, 3);
        }

        /// <summary>The obelisk slows hostile units inside its aura and ignores allies, distant units and dead units.</summary>
        [Fact]
        public void GetEnemyBuildingSlow_ShouldAffectOnlyHostileUnitsInRange()
        {
            SimWorld world = TestWorld.Create();
            world.SpawnBuilding("obelisk", 1, 5, 5, true);
            Unit attacker = TestWorld.AddUnit(world, "hoplite", 0, 6.5f, 6.5f);
            Unit defender = TestWorld.AddUnit(world, "hoplite", 1, 6.5f, 6.5f);
            Unit far = TestWorld.AddUnit(world, "hoplite", 0, 20.5f, 20.5f);

            Assert.Equal(0.25f, world.GetEnemyBuildingSlow(attacker), 4);
            Assert.Equal(0f, world.GetEnemyBuildingSlow(defender), 4);
            Assert.Equal(0f, world.GetEnemyBuildingSlow(far), 4);
            Assert.Equal(0f, world.GetEnemyBuildingSlow(null), 4);

            attacker.IsDead = true;
            Assert.Equal(0f, world.GetEnemyBuildingSlow(attacker), 4);
            Unit distantWithoutDef = new Unit
            {
                IsDead = false,
                OwnerId = 0,
                Pos = new Vector2(100f, 100f),
                Def = null
            };
            Assert.Equal(0f, world.GetEnemyBuildingSlow(distantWithoutDef), 4);
        }
    }
}
