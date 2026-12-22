//  --------------------------------------------------------------------------
//  File:SimTypes.cs
//  Alis Sample RTS - shared enums, constants, loadout and deterministic RNG
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Sim
{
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

        /// <summary>Seconds a structure keeps burning after being struck by a thrown fire torch.</summary>
        public const float TorchBurnSeconds = 120f;

        /// <summary>Health lost per second by a burning structure.</summary>
        public const float BuildingFireDamagePerSecond = 1f;

        /// <summary>Extra burn damage multiplier for fire-vulnerable structures.</summary>
        public const float FireVulnerableBurnMultiplier = 1.6f;
    }
}
