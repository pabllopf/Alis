//  --------------------------------------------------------------------------
//  File:SimModelHelpersTests.cs
//  Alis Sample RTS - unit tests for math, RNG, loadouts, train plans and statuses
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Numerics;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Sim
{
    /// <summary>Direct coverage of small simulation value types and helper methods.</summary>
    public class SimModelHelpersTests
    {
        /// <summary>Distance helpers match Vector2 and clamp/move helpers handle both sides of their bounds.</summary>
        [Fact]
        public void SimMath_ShouldComputeDistancesClampAndMoveTowards()
        {
            Vector2 a = new Vector2(1f, 2f);
            Vector2 b = new Vector2(4f, 6f);
            Assert.Equal(5f, SimMath.Distance(a, b), 4);
            Assert.Equal(25f, SimMath.DistanceSquared(a, b), 4);
            Assert.Equal(0f, SimMath.Clamp(-2f, 0f, 1f), 4);
            Assert.Equal(1f, SimMath.Clamp(2f, 0f, 1f), 4);
            Assert.Equal(0.4f, SimMath.Clamp(0.4f, 0f, 1f), 4);
            Assert.Equal(0, SimMath.Clamp(-3, 0, 5));
            Assert.Equal(5, SimMath.Clamp(9, 0, 5));
            Assert.Equal(3, SimMath.Clamp(3, 0, 5));
            Assert.Equal(5f, SimMath.MoveTowards(0f, 10f, 5f), 4);
            Assert.Equal(10f, SimMath.MoveTowards(8f, 10f, 5f), 4);
            Assert.Equal(-5f, SimMath.MoveTowards(0f, -10f, 5f), 4);
            Assert.Equal(-10f, SimMath.MoveTowards(-8f, -10f, 5f), 4);
        }

        /// <summary>Angle normalization wraps both directions and rotation respects maxDelta.</summary>
        [Fact]
        public void SimMath_ShouldNormalizeAndRotateAngles()
        {
            Assert.Equal(MathF.PI, SimMath.NormalizeAngle(MathF.PI), 4);
            Assert.Equal(-MathF.PI + 0.1f, SimMath.NormalizeAngle(3f * MathF.PI + 0.1f), 3);
            Assert.Equal(MathF.PI - 0.1f, SimMath.NormalizeAngle(-3f * MathF.PI - 0.1f), 3);
            Assert.Equal(0.2f, SimMath.RotateTowards(0f, 0.2f, 0.5f), 4);
            Assert.Equal(0.5f, SimMath.RotateTowards(0f, 2f, 0.5f), 4);
            Assert.Equal(-0.5f, SimMath.RotateTowards(0f, -2f, 0.5f), 4);
            Assert.Equal(-MathF.PI + 0.05f, SimMath.RotateTowards(MathF.PI - 0.1f, -MathF.PI + 0.05f, 0.2f), 4);
            Assert.Equal(-MathF.PI, SimMath.RotateTowards(MathF.PI - 0.05f, -MathF.PI, 0.2f), 3);
        }

        /// <summary>The damage triangle applies all nine weapon/armour combinations and defaults to 1.</summary>
        [Theory]
        [InlineData("slash", "light", 1.5f)]
        [InlineData("slash", "medium", 1.0f)]
        [InlineData("slash", "heavy", 0.75f)]
        [InlineData("pierce", "light", 0.75f)]
        [InlineData("pierce", "medium", 1.5f)]
        [InlineData("pierce", "heavy", 1.0f)]
        [InlineData("blunt", "light", 1.0f)]
        [InlineData("blunt", "medium", 0.75f)]
        [InlineData("blunt", "heavy", 1.5f)]
        [InlineData("fire", "light", 1.0f)]
        [InlineData("", "unknown", 1.0f)]
        public void SimMath_ShouldApplyDamageTypeTriangle(string damageType, string armorClass, float expected)
        {
            Assert.Equal(expected, SimMath.DamageTypeMultiplier(damageType, armorClass), 4);
        }

        /// <summary>RNG state round-trips and zero seeds fall back to a non-zero state.</summary>
        [Fact]
        public void Rng_ShouldBeDeterministicAndRestoreFromState()
        {
            Rng first = new Rng(123UL);
            ulong firstValue = first.NextULong();
            ulong state = first.State;

            Rng restored = Rng.FromState(state);
            Assert.Equal(state, restored.State);
            Assert.Equal(first.NextULong(), restored.NextULong());

            Rng zero = new Rng(0UL);
            ulong zeroState = zero.State;
            Assert.NotEqual(0UL, zeroState);
            Assert.NotEqual(0UL, zero.NextULong());
            Rng zeroRestored = Rng.FromState(0UL);
            Assert.Equal(zeroState, zeroRestored.State);

            Rng range = new Rng(456UL);
            for (int i = 0; i < 64; i++)
            {
                float f = range.NextFloat();
                Assert.InRange(f, 0f, 0.99999994f);
                float r = range.Range(-2f, 3f);
                Assert.InRange(r, -2f, 3f);
                int n = range.Range(2, 5);
                Assert.InRange(n, 2, 4);
            }

            Assert.Equal(7, range.Range(7, 7));
            Assert.Equal(7, range.Range(7, 3));
        }

        /// <summary>Loadout normalizes null slots and compares/prints all populated slots.</summary>
        [Fact]
        public void Loadout_ShouldNormalizeCompareAndFormat()
        {
            Loadout empty = new Loadout(null, null, null);
            Assert.Equal(string.Empty, empty.Primary);
            Assert.Equal(string.Empty, empty.Secondary);
            Assert.Equal(string.Empty, empty.Shield);
            Assert.False(empty.HasSecondary);
            Assert.False(empty.HasShield);
            Assert.Equal(string.Empty, empty.ToString());

            Loadout full = new Loadout("long_spear", "short_bow", "aspis");
            Loadout same = new Loadout("long_spear", "short_bow", "aspis");
            Loadout other = new Loadout("sword", "short_bow", "aspis");
            Assert.True(full.HasSecondary);
            Assert.True(full.HasShield);
            Assert.True(full.Equals(same));
            Assert.True(full.Equals((object) same));
            Assert.False(full.Equals(other));
            Assert.False(full.Equals("not a loadout"));
            Assert.Equal(full.GetHashCode(), same.GetHashCode());
            Assert.Equal("long_spear + short_bow + aspis", full.ToString());
            Assert.Equal("sword", new Loadout("sword", null, null).ToString());
            Assert.Equal("sword + aspis", new Loadout("sword", null, "aspis").ToString());
        }

        /// <summary>Invalid train plans carry their error key and default to empty stock pieces.</summary>
        [Fact]
        public void UnitTrainPlan_ShouldReportValidityAndErrorKey()
        {
            UnitTrainPlan invalid = UnitTrainPlan.Invalid("alert.loadout_not_editable");
            Assert.False(invalid.IsValid);
            Assert.Equal("alert.loadout_not_editable", invalid.ErrorKey);
            Assert.NotNull(invalid.StockPieces);
            Assert.Empty(invalid.StockPieces);

            UnitTrainPlan valid = new UnitTrainPlan { Gold = 10, Wood = 2, Food = 3, Seconds = 4f, StockPieces = Array.Empty<string>() };
            Assert.True(valid.IsValid);
        }

        /// <summary>Status parser accepts all supported ids case-sensitively and rejects anything else.</summary>
        [Theory]
        [InlineData("poison", StatusKind.Poison, true)]
        [InlineData("burn", StatusKind.Burn, true)]
        [InlineData("blindness", StatusKind.Blindness, true)]
        [InlineData("slow", StatusKind.Slow, true)]
        [InlineData("armorBreak", StatusKind.ArmorBreak, true)]
        [InlineData("damageBuff", StatusKind.DamageBuff, true)]
        [InlineData("regen", StatusKind.Regen, true)]
        [InlineData("Poison", StatusKind.Poison, false)]
        [InlineData("", StatusKind.Poison, false)]
        [InlineData(null, StatusKind.Poison, false)]
        public void StatusRules_ShouldParseKnownIdsOnly(string id, StatusKind expectedKind, bool expectedValid)
        {
            bool parsed = StatusRules.TryParseStatus(id, out StatusKind kind);
            Assert.Equal(expectedValid, parsed);
            Assert.Equal(expectedKind, kind);
        }

        /// <summary>Status queries ignore null/expired effects and return the strongest active magnitude.</summary>
        [Fact]
        public void StatusQueries_ShouldIgnoreExpiredEffectsAndSelectStrongestMagnitude()
        {
            Unit unit = new Unit();
            Assert.False(StatusQueries.Has(null, StatusKind.Poison));
            Assert.False(StatusQueries.Has(unit, StatusKind.Poison));
            Assert.False(StatusQueries.TryGetMagnitude(null, StatusKind.Poison, out float none));
            Assert.Equal(0f, none);

            unit.Statuses.Add(new StatusEffect { Kind = StatusKind.Poison, TimeLeft = 0f, Magnitude = 99f });
            unit.Statuses.Add(new StatusEffect { Kind = StatusKind.Poison, TimeLeft = 2f, Magnitude = 3f });
            unit.Statuses.Add(new StatusEffect { Kind = StatusKind.Poison, TimeLeft = 4f, Magnitude = 7f });
            unit.Statuses.Add(new StatusEffect { Kind = StatusKind.Burn, TimeLeft = 2f, Magnitude = 1f });

            Assert.True(StatusQueries.Has(unit, StatusKind.Poison));
            Assert.False(StatusQueries.Has(unit, StatusKind.Regen));
            Assert.True(StatusQueries.TryGetMagnitude(unit, StatusKind.Poison, out float magnitude));
            Assert.Equal(7f, magnitude, 3);
            Assert.True(StatusQueries.TryGetMagnitude(unit, StatusKind.Burn, out magnitude));
            Assert.Equal(1f, magnitude, 3);

            Unit expired = new Unit();
            expired.Statuses.Add(new StatusEffect { Kind = StatusKind.Regen, TimeLeft = 0f, Magnitude = 5f });
            Assert.False(StatusQueries.Has(expired, StatusKind.Regen));
            Assert.False(StatusQueries.TryGetMagnitude(expired, StatusKind.Regen, out magnitude));
            Assert.Equal(0f, magnitude);
        }
    }
}
