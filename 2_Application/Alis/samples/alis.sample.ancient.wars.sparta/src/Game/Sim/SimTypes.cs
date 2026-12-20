//  --------------------------------------------------------------------------
//  File:SimTypes.cs
//  Alis Sample RTS - shared enums, constants, loadout and deterministic RNG
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Numerics;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
    /// <summary>The three economic resources.</summary>
    public enum ResourceKind
    {
        /// <summary>
        /// The gold resource kind
        /// </summary>
        Gold,
        /// <summary>
        /// The wood resource kind
        /// </summary>
        Wood,
        /// <summary>
        /// The food resource kind
        /// </summary>
        Food
    }

    /// <summary>Combat stance selected by the player for a military unit.</summary>
    public enum Stance
    {
        /// <summary>
        /// The aggressive stance
        /// </summary>
        Aggressive,
        /// <summary>
        /// The defensive stance
        /// </summary>
        Defensive,
        /// <summary>
        /// The hold ground stance
        /// </summary>
        HoldGround,
        /// <summary>
        /// The passive stance
        /// </summary>
        Passive
    }

    /// <summary>Manual weapon preference for a unit: automatic by range/damage, primary or secondary.</summary>
    public enum WeaponPreference
    {
        /// <summary>Automatic selection by range and damage.</summary>
        Auto,
        /// <summary>Prefer the primary weapon when it can reach the target.</summary>
        Primary,
        /// <summary>Prefer the secondary weapon when it can reach the target.</summary>
        Secondary
    }

    /// <summary>Group formation order for selected units.</summary>
    public enum Formation
    {
        /// <summary>
        /// The line formation
        /// </summary>
        Line,
        /// <summary>
        /// The column formation
        /// </summary>
        Column,
        /// <summary>
        /// The free formation
        /// </summary>
        Free
    }

    /// <summary>High level state of a unit in the simulation.</summary>
    public enum UnitState
    {
        /// <summary>
        /// The idle unit state
        /// </summary>
        Idle,
        /// <summary>
        /// The moving unit state
        /// </summary>
        Moving,
        /// <summary>
        /// The attacking unit state
        /// </summary>
        Attacking,
        /// <summary>
        /// The gathering unit state
        /// </summary>
        Gathering,
        /// <summary>
        /// The returning unit state
        /// </summary>
        Returning,
        /// <summary>
        /// The building unit state
        /// </summary>
        Building,
        /// <summary>
        /// The working unit state
        /// </summary>
        Working,
        /// <summary>
        /// The salvaging unit state
        /// </summary>
        Salvaging,
        /// <summary>
        /// The dead unit state
        /// </summary>
        Dead
    }

    /// <summary>The current high level order of a unit.</summary>
    public enum UnitOrder
    {
        /// <summary>
        /// The none unit order
        /// </summary>
        None,
        /// <summary>
        /// The move unit order
        /// </summary>
        Move,
        /// <summary>
        /// The attack move unit order
        /// </summary>
        AttackMove,
        /// <summary>
        /// The attack unit order
        /// </summary>
        Attack,
        /// <summary>
        /// The gather unit order
        /// </summary>
        Gather,
        /// <summary>
        /// The build unit order
        /// </summary>
        Build,
        /// <summary>
        /// The salvage unit order
        /// </summary>
        Salvage,
        /// <summary>
        /// The work unit order
        /// </summary>
        Work,
        /// <summary>Worker repairs a damaged building.</summary>
        Repair,
        /// <summary>Worker hunts animals for food.</summary>
        Hunt,
        /// <summary>Unit patrols between its current position and a destination.</summary>
        Patrol
    }

    /// <summary>Visual and logical severity of an alert sent to the HUD.</summary>
    public enum AlertKind
    {
        /// <summary>
        /// The info alert kind
        /// </summary>
        Info,
        /// <summary>
        /// The success alert kind
        /// </summary>
        Success,
        /// <summary>
        /// The warning alert kind
        /// </summary>
        Warning,
        /// <summary>
        /// The danger alert kind
        /// </summary>
        Danger
    }

    /// <summary>Lifecycle state of a mission objective.</summary>
    public enum ObjectiveState
    {
        /// <summary>
        /// The pending objective state
        /// </summary>
        Pending,
        /// <summary>
        /// The completed objective state
        /// </summary>
        Completed,
        /// <summary>
        /// The failed objective state
        /// </summary>
        Failed
    }

    /// <summary>Reason why a building cannot be placed on the map grid.</summary>
    public enum PlacementError
    {
        /// <summary>The area can be built on.</summary>
        None,

        /// <summary>The footprint leaves the map.</summary>
        OutOfBounds,

        /// <summary>Some cell is water or rock.</summary>
        BlockedTerrain,

        /// <summary>Some cell already belongs to another building.</summary>
        Occupied,

        /// <summary>Some cell holds a wood tree or a non-allowed gold deposit.</summary>
        ResourcesOnTerrain
    }

    /// <summary>Global tuning constants of the simulation.</summary>
    public static class SimConstants
    {
        /// <summary>Simulation ticks per second.</summary>
        public const float TickRate = 30f;

        /// <summary>Seconds per simulation tick.</summary>
        public const float TickSeconds = 1f / TickRate;

        /// <summary>Collision radius of a regular unit.</summary>
        public const float UnitRadius = 0.32f;

        /// <summary>Base storage capacity per resource before buildings add bonuses.</summary>
        public const float BaseStorage = 200f;

        /// <summary>Food below this threshold while starving is not lost further.</summary>
        public const float StarvationMinHealthFraction = 0.1f;

        /// <summary>Seconds without food before starvation starts damaging units.</summary>
        public const float StarvationGraceSeconds = 6f;

        /// <summary>Fraction of max health lost per second while starving.</summary>
        public const float StarvationDamagePerSecond = 0.02f;

        /// <summary>Attack range tolerance added to weapon range checks.</summary>
        public const float RangeTolerance = 0.05f;

        /// <summary>Seconds before a corpse decays and can no longer be salvaged.</summary>
        public const float CorpseDecaySeconds = 90f;

        /// <summary>Distance at which a unit is considered to have arrived at its destination.</summary>
        public const float ArriveDistance = 0.14f;

        /// <summary>Maximum chase distance for defensive stance.</summary>
        public const float DefensiveLeash = 6f;
    }

    /// <summary>Equipment currently carried by a unit. Empty strings mean an empty slot.</summary>
    public struct Loadout : IEquatable<Loadout>
    {
        /// <summary>Weapon id used as primary attack.</summary>
        public string Primary;

        /// <summary>Weapon id used as secondary attack (optional).</summary>
        public string Secondary;

        /// <summary>Shield id (optional).</summary>
        public string Shield;

        /// <summary>Creates a loadout with the given slot values.</summary>
        public Loadout(string primary, string secondary, string shield)
        {
            Primary = primary ?? string.Empty;
            Secondary = secondary ?? string.Empty;
            Shield = shield ?? string.Empty;
        }

        /// <summary>True when a secondary weapon is equipped.</summary>
        public bool HasSecondary => !string.IsNullOrEmpty(Secondary);

        /// <summary>True when a shield is equipped.</summary>
        public bool HasShield => !string.IsNullOrEmpty(Shield);

        /// <inheritdoc />
        public bool Equals(Loadout other) => Primary == other.Primary && Secondary == other.Secondary && Shield == other.Shield;

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is Loadout other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => HashCode.Combine(Primary, Secondary, Shield);

        /// <summary>Returns a readable summary such as "lanza + arco + aspis".</summary>
        public override string ToString()
        {
            string text = Primary ?? string.Empty;
            if (HasSecondary) text += " + " + Secondary;
            if (HasShield) text += " + " + Shield;
            return text;
        }
    }

    /// <summary>Small deterministic xorshift64* generator stored by value.</summary>
    public struct Rng
    {
        /// <summary>
        /// The state
        /// </summary>
        private ulong _state;

        /// <summary>Initializes the generator with a non-zero seed.</summary>
        /// <param name="seed">Seed value.</param>
        public Rng(ulong seed)
        {
            _state = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
        }

        /// <summary>Gets the current state so it can be persisted or restored.</summary>
        public ulong State => _state;

        /// <summary>Returns a non-negative random integer.</summary>
        public ulong NextULong()
        {
            ulong x = _state;
            x ^= x >> 12;
            x ^= x << 25;
            x ^= x >> 27;
            _state = x;
            return x * 2685821657736338717UL;
        }

        /// <summary>Returns a random float in [0, 1).</summary>
        public float NextFloat() => (NextULong() >> 40) / (float) (1UL << 24);

        /// <summary>Returns a random float in [min, max).</summary>
        /// <param name="min">Inclusive minimum.</param>
        /// <param name="max">Exclusive maximum.</param>
        public float Range(float min, float max) => min + (max - min) * NextFloat();

        /// <summary>Returns a random integer in [min, maxExclusive).</summary>
        /// <param name="min">Inclusive minimum.</param>
        /// <param name="maxExclusive">Exclusive maximum.</param>
        public int Range(int min, int maxExclusive)
        {
            if (maxExclusive <= min)
            {
                return min;
            }

            return min + (int) (NextULong() % (ulong) (maxExclusive - min));
        }
    }

    /// <summary>Geometry and numeric helpers shared by the simulation systems.</summary>
    public static class SimMath
    {
        /// <summary>Distance between two points.</summary>
        public static float Distance(Vector2 a, Vector2 b) => Vector2.Distance(a, b);

        /// <summary>Squared distance between two points.</summary>
        public static float DistanceSquared(Vector2 a, Vector2 b) => Vector2.DistanceSquared(a, b);

        /// <summary>Clamps a value to the [min, max] range.</summary>
        public static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;

        /// <summary>Clamps an integer to the [min, max] range.</summary>
        public static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;

        /// <summary>Moves a value towards a target by at most a delta.</summary>
        public static float MoveTowards(float current, float target, float delta)
        {
            if (MathF.Abs(target - current) <= delta) return target;
            return current + MathF.Sign(target - current) * delta;
        }

        /// <summary>Normalizes an angle to the [-PI, PI] range.</summary>
        public static float NormalizeAngle(float radians)
        {
            while (radians > MathF.PI) radians -= MathF.PI * 2f;
            while (radians < -MathF.PI) radians += MathF.PI * 2f;
            return radians;
        }

        /// <summary>Rotates the current angle towards the desired one by at most maxDelta radians.</summary>
        public static float RotateTowards(float current, float desired, float maxDelta)
        {
            float delta = NormalizeAngle(desired - current);
            if (MathF.Abs(delta) <= maxDelta) return desired;
            return NormalizeAngle(current + MathF.Sign(delta) * maxDelta);
        }

        /// <summary>Returns the damage multiplier of a damage type against an armour class.</summary>
        /// <param name="damageType">slash, pierce or blunt.</param>
        /// <param name="armorClass">light, medium or heavy.</param>
        public static float DamageTypeMultiplier(string damageType, string armorClass)
        {
            switch (damageType)
            {
                case "slash":
                    return armorClass == "light" ? 1.5f : armorClass == "medium" ? 1.0f : 0.75f;
                case "pierce":
                    return armorClass == "light" ? 0.75f : armorClass == "medium" ? 1.5f : 1.0f;
                case "blunt":
                    return armorClass == "light" ? 1.0f : armorClass == "medium" ? 0.75f : 1.5f;
                default:
                    return 1f;
            }
        }
    }
}
