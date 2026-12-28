// --------------------------------------------------------------------------
//  File:CombatTypes.cs
//  Alis: NEON RAMPAGE - attack definitions, hitboxes, combo and hitstop state
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Shapes.Rectangle;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    ///     Data-driven attack definition. Geometry is expressed relative to the attacker's feet,
    ///     with positive <see cref="HitboxOffsetX" /> in the facing direction and
    ///     <see cref="HitboxOffsetY" /> upward from the floor.
    /// </summary>
    public sealed class AttackDefinition
    {
        /// <summary>Gets or sets the attack identifier.</summary>
        public AttackId Id { get; set; }

        /// <summary>Gets or sets the animation played by the attack.</summary>
        public AnimationId Animation { get; set; }

        /// <summary>Gets or sets the base damage before strength scaling.</summary>
        public int BaseDamage { get; set; }

        /// <summary>Gets or sets the knockback response.</summary>
        public KnockbackType Knockback { get; set; }

        /// <summary>Gets or sets the horizontal knockback speed impulse.</summary>
        public float KnockbackForce { get; set; }

        /// <summary>Gets or sets the vertical launch impulse.</summary>
        public float LaunchForce { get; set; }

        /// <summary>Gets or sets the hitbox center offset in front of the attacker.</summary>
        public float HitboxOffsetX { get; set; }

        /// <summary>Gets or sets the hitbox center height above the attacker feet.</summary>
        public float HitboxOffsetY { get; set; }

        /// <summary>Gets or sets the hitbox width.</summary>
        public float HitboxWidth { get; set; }

        /// <summary>Gets or sets the hitbox height.</summary>
        public float HitboxHeight { get; set; }

        /// <summary>Gets or sets hitstop duration in seconds when the attack connects.</summary>
        public float Hitstop { get; set; } = 0.04f;

        /// <summary>Gets or sets camera shake intensity when the attack connects.</summary>
        public float Shake { get; set; } = 2f;

        /// <summary>Gets or sets score awarded to the player per hit.</summary>
        public int ScoreValue { get; set; } = 10;

        /// <summary>Gets or sets the energy cost for the player (0 for enemies).</summary>
        public float EnergyCost { get; set; }

        /// <summary>Gets or sets energy gained by the player on hit.</summary>
        public float EnergyGain { get; set; }

        /// <summary>Gets or sets whether the attack grabs instead of knocking down.</summary>
        public bool IsGrab { get; set; }

        /// <summary>Gets or sets whether the attack is a heavy hit that interrupts weak actions.</summary>
        public bool IsHeavy { get; set; }

        /// <summary>Gets or sets the telegraph windup duration (used for boss warnings and AI).</summary>
        public float TelegraphTime { get; set; }

        /// <summary>Gets or sets the sound cue emitted by the swing event.</summary>
        public string SwingSound { get; set; } = "sfx_dash";

        /// <summary>Gets or sets the impact sound cue.</summary>
        public string HitSound { get; set; } = "sfx_hit_light";

        /// <summary>Gets the first active frame advertised by the attack (for debug and AI).</summary>
        public int ActiveStartFrame { get; set; }

        /// <summary>Gets or sets the last active frame.</summary>
        public int ActiveEndFrame { get; set; }

        /// <summary>Computes the world-space hitbox rectangle for an attacker.</summary>
        /// <param name="x">Attacker feet X.</param>
        /// <param name="y">Attacker feet Y.</param>
        /// <param name="z">Attacker height above the floor.</param>
        /// <param name="facing">Facing direction (+1 right, -1 left).</param>
        /// <returns>Hitbox rectangle in world coordinates.</returns>
        public RectangleF GetHitbox(float x, float y, float z, int facing)
        {
            float centerX = x + facing * HitboxOffsetX;
            float centerY = y - z - HitboxOffsetY;
            return new RectangleF(centerX - HitboxWidth * 0.5f, centerY - HitboxHeight * 0.5f,
                HitboxWidth, HitboxHeight);
        }
    }

    /// <summary>Mutable combo tracking for the player.</summary>
    public sealed class ComboSystem
    {
        /// <summary>Time window before the hit combo expires.</summary>
        public const float ComboWindow = 2.2f;

        /// <summary>Gets the current number of consecutive hits.</summary>
        public int Hits { get; private set; }

        /// <summary>Gets the highest combo achieved in the run.</summary>
        public int BestHits { get; private set; }

        /// <summary>Gets remaining seconds before the combo resets.</summary>
        public float Timer { get; private set; }

        /// <summary>Gets the animated pop timer used by the HUD.</summary>
        public float Pulse { get; private set; }

        /// <summary>Gets the current score multiplier derived from combo length.</summary>
        public float Multiplier => 1f + Math.Min(20, Hits) * 0.1f;

        /// <summary>Gets whether an active combo should be displayed.</summary>
        public bool IsActive => Hits > 1 && Timer > 0f;

        /// <summary>Registers a successful hit and refreshes the combo window.</summary>
        public void AddHit()
        {
            Hits++;
            if (Hits > BestHits)
            {
                BestHits = Hits;
            }

            Timer = ComboWindow;
            Pulse = 1f;
        }

        /// <summary>Resets the combo after damage or timeout.</summary>
        public void Reset()
        {
            Hits = 0;
            Timer = 0f;
            Pulse = 0f;
        }

        /// <summary>Resets the combo and the best-combo record for a new run.</summary>
        public void ResetRun()
        {
            Hits = 0;
            Timer = 0f;
            Pulse = 0f;
            BestHits = 0;
        }

        /// <summary>Advances timers.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        public void Update(float deltaTime)
        {
            if (Pulse > 0f)
            {
                Pulse = Math.Max(0f, Pulse - deltaTime * 3.5f);
            }

            if (Timer > 0f)
            {
                Timer -= deltaTime;
                if (Timer <= 0f)
                {
                    Timer = 0f;
                    Hits = 0;
                }
            }
        }
    }

    /// <summary>Global hitstop timer that briefly freezes combatants without freezing UI/effects.</summary>
    public sealed class HitstopSystem
    {
        /// <summary>Gets remaining hitstop seconds.</summary>
        public float Remaining { get; private set; }

        /// <summary>Gets whether hitstop is active.</summary>
        public bool IsActive => Remaining > 0f;

        /// <summary>Starts (or extends) hitstop using the strongest pending hit.</summary>
        /// <param name="duration">Duration in seconds.</param>
        public void Trigger(float duration)
        {
            if (duration > Remaining)
            {
                Remaining = duration;
            }
        }

        /// <summary>Advances the timer.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        public void Update(float deltaTime)
        {
            if (Remaining > 0f)
            {
                Remaining = Math.Max(0f, Remaining - deltaTime);
            }
        }

        /// <summary>Clears hitstop immediately.</summary>
        public void Reset()
        {
            Remaining = 0f;
        }
    }

    /// <summary>Result of applying one hit to a fighter.</summary>
    public struct DamageOutcome
    {
        /// <summary>Final damage applied to health.</summary>
        public int Damage;

        /// <summary>True when the defender blocked most of the damage.</summary>
        public bool Blocked;

        /// <summary>True when the hit killed the defender.</summary>
        public bool Killed;

        /// <summary>True when the hit knocked the defender down.</summary>
        public bool KnockedDown;

        /// <summary>True when the hit launched the defender into the air.</summary>
        public bool Launched;
    }

    /// <summary>One recorded hit used by debug overlays and tests.</summary>
    public struct HitRecord
    {
        /// <summary>Attacker identifier.</summary>
        public int AttackerId;

        /// <summary>Defender identifier.</summary>
        public int DefenderId;

        /// <summary>Attack identifier.</summary>
        public AttackId Attack;

        /// <summary>Final damage applied.</summary>
        public int Damage;

        /// <summary>True when the defender blocked most of the damage.</summary>
        public bool Blocked;

        /// <summary>True when the hit killed the defender.</summary>
        public bool Killed;
    }
}
