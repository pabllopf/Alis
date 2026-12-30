// --------------------------------------------------------------------------
//  File:AttackCatalog.cs
//  Alis: NEON RAMPAGE - player, enemy and boss attack definitions
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>Static catalog of every attack in the game.</summary>
    public static class AttackCatalog
    {
        /// <summary>
        /// The build
        /// </summary>
        private static readonly Dictionary<AttackId, AttackDefinition> Attacks = Build();

        /// <summary>Gets an attack definition by identifier.</summary>
        /// <param name="id">Attack identifier.</param>
        /// <returns>Attack definition.</returns>
        public static AttackDefinition Get(AttackId id)
        {
            return Attacks[id];
        }

        /// <summary>Gets every attack definition.</summary>
        public static IEnumerable<AttackDefinition> All => Attacks.Values;

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>The map</returns>
        private static Dictionary<AttackId, AttackDefinition> Build()
        {
            Dictionary<AttackId, AttackDefinition> map = new Dictionary<AttackId, AttackDefinition>();

            Add(map, new AttackDefinition
            {
                Id = AttackId.PlayerLight1, Animation = AnimationId.LightAttack1, BaseDamage = 7,
                Knockback = KnockbackType.Light, KnockbackForce = 130f,
                HitboxOffsetX = 58f, HitboxOffsetY = 88f, HitboxWidth = 62f, HitboxHeight = 72f,
                Hitstop = 0.035f, Shake = 2.2f, ScoreValue = 10, EnergyGain = 8f,
                ActiveStartFrame = 1, ActiveEndFrame = 2, SwingSound = "sfx_dash", HitSound = "sfx_hit_light"
            });
            Add(map, new AttackDefinition
            {
                Id = AttackId.PlayerLight2, Animation = AnimationId.LightAttack2, BaseDamage = 10,
                Knockback = KnockbackType.Medium, KnockbackForce = 220f,
                HitboxOffsetX = 64f, HitboxOffsetY = 86f, HitboxWidth = 68f, HitboxHeight = 74f,
                Hitstop = 0.045f, Shake = 3.0f, ScoreValue = 15, EnergyGain = 9f,
                ActiveStartFrame = 1, ActiveEndFrame = 2, SwingSound = "sfx_dash", HitSound = "sfx_hit_light"
            });
            Add(map, new AttackDefinition
            {
                Id = AttackId.PlayerLight3, Animation = AnimationId.LightAttack3, BaseDamage = 16,
                Knockback = KnockbackType.Heavy, KnockbackForce = 360f,
                HitboxOffsetX = 70f, HitboxOffsetY = 82f, HitboxWidth = 80f, HitboxHeight = 82f,
                Hitstop = 0.07f, Shake = 5.5f, ScoreValue = 25, EnergyGain = 12f, IsHeavy = true,
                ActiveStartFrame = 2, ActiveEndFrame = 4, SwingSound = "sfx_dash", HitSound = "sfx_hit_heavy"
            });
            Add(map, new AttackDefinition
            {
                Id = AttackId.PlayerHeavy, Animation = AnimationId.HeavyAttack, BaseDamage = 24,
                Knockback = KnockbackType.Heavy, KnockbackForce = 440f,
                HitboxOffsetX = 78f, HitboxOffsetY = 90f, HitboxWidth = 92f, HitboxHeight = 88f,
                Hitstop = 0.095f, Shake = 7.5f, ScoreValue = 35, EnergyGain = 14f, IsHeavy = true,
                TelegraphTime = 0.12f, ActiveStartFrame = 3, ActiveEndFrame = 5,
                SwingSound = "sfx_dash", HitSound = "sfx_hit_heavy"
            });
            Add(map, new AttackDefinition
            {
                Id = AttackId.PlayerUppercut, Animation = AnimationId.Uppercut, BaseDamage = 18,
                Knockback = KnockbackType.Launch, KnockbackForce = 160f, LaunchForce = 520f,
                HitboxOffsetX = 52f, HitboxOffsetY = 96f, HitboxWidth = 64f, HitboxHeight = 100f,
                Hitstop = 0.08f, Shake = 5.0f, ScoreValue = 30, EnergyCost = 20f, EnergyGain = 10f, IsHeavy = true,
                ActiveStartFrame = 2, ActiveEndFrame = 4, SwingSound = "sfx_dash", HitSound = "sfx_hit_heavy"
            });
            Add(map, new AttackDefinition
            {
                Id = AttackId.PlayerDashAttack, Animation = AnimationId.DashAttack, BaseDamage = 15,
                Knockback = KnockbackType.Medium, KnockbackForce = 300f,
                HitboxOffsetX = 50f, HitboxOffsetY = 82f, HitboxWidth = 76f, HitboxHeight = 76f,
                Hitstop = 0.06f, Shake = 4.5f, ScoreValue = 25, EnergyGain = 10f,
                ActiveStartFrame = 1, ActiveEndFrame = 3, SwingSound = "sfx_dash", HitSound = "sfx_hit_light"
            });
            Add(map, new AttackDefinition
            {
                Id = AttackId.PlayerJumpAttack, Animation = AnimationId.JumpAttack, BaseDamage = 16,
                Knockback = KnockbackType.Medium, KnockbackForce = 250f,
                HitboxOffsetX = 48f, HitboxOffsetY = 62f, HitboxWidth = 74f, HitboxHeight = 86f,
                Hitstop = 0.06f, Shake = 4.5f, ScoreValue = 25, EnergyGain = 10f,
                ActiveStartFrame = 1, ActiveEndFrame = 3, SwingSound = "sfx_dash", HitSound = "sfx_hit_light"
            });

            Add(map, new AttackDefinition
            {
                Id = AttackId.EnemyLight, Animation = AnimationId.EnemyAttackLight, BaseDamage = 6,
                Knockback = KnockbackType.Light, KnockbackForce = 180f,
                HitboxOffsetX = 46f, HitboxOffsetY = 82f, HitboxWidth = 56f, HitboxHeight = 66f,
                Hitstop = 0.03f, Shake = 2.0f, TelegraphTime = 0.16f,
                ActiveStartFrame = 1, ActiveEndFrame = 2, HitSound = "sfx_hit_light"
            });
            Add(map, new AttackDefinition
            {
                Id = AttackId.EnemyHeavy, Animation = AnimationId.EnemyAttackHeavy, BaseDamage = 14,
                Knockback = KnockbackType.Heavy, KnockbackForce = 340f,
                HitboxOffsetX = 58f, HitboxOffsetY = 88f, HitboxWidth = 76f, HitboxHeight = 84f,
                Hitstop = 0.075f, Shake = 6.0f, IsHeavy = true, TelegraphTime = 0.42f,
                ActiveStartFrame = 2, ActiveEndFrame = 4, HitSound = "sfx_hit_heavy"
            });
            Add(map, new AttackDefinition
            {
                Id = AttackId.EnemyGrab, Animation = AnimationId.EnemyGrab, BaseDamage = 8,
                Knockback = KnockbackType.Medium, KnockbackForce = 150f, IsGrab = true,
                HitboxOffsetX = 38f, HitboxOffsetY = 84f, HitboxWidth = 44f, HitboxHeight = 82f,
                Hitstop = 0.03f, Shake = 2.0f, TelegraphTime = 0.32f,
                ActiveStartFrame = 2, ActiveEndFrame = 4, HitSound = "sfx_grab"
            });

            Add(map, new AttackDefinition
            {
                Id = AttackId.BossHeavyPunch, Animation = AnimationId.BossPunch, BaseDamage = 16,
                Knockback = KnockbackType.Heavy, KnockbackForce = 380f,
                HitboxOffsetX = 78f, HitboxOffsetY = 96f, HitboxWidth = 94f, HitboxHeight = 96f,
                Hitstop = 0.08f, Shake = 7.0f, IsHeavy = true, TelegraphTime = 0.45f,
                ActiveStartFrame = 3, ActiveEndFrame = 4, HitSound = "sfx_hit_heavy"
            });
            Add(map, new AttackDefinition
            {
                Id = AttackId.BossGroundSlam, Animation = AnimationId.BossSlam, BaseDamage = 20,
                Knockback = KnockbackType.Heavy, KnockbackForce = 430f,
                HitboxOffsetX = 40f, HitboxOffsetY = 60f, HitboxWidth = 220f, HitboxHeight = 140f,
                Hitstop = 0.1f, Shake = 10.0f, IsHeavy = true, TelegraphTime = 0.62f,
                ActiveStartFrame = 7, ActiveEndFrame = 8, HitSound = "sfx_hit_heavy"
            });
            Add(map, new AttackDefinition
            {
                Id = AttackId.BossChargeAttack, Animation = AnimationId.BossCharge, BaseDamage = 18,
                Knockback = KnockbackType.Heavy, KnockbackForce = 420f,
                HitboxOffsetX = 70f, HitboxOffsetY = 88f, HitboxWidth = 96f, HitboxHeight = 94f,
                Hitstop = 0.085f, Shake = 8.0f, IsHeavy = true, TelegraphTime = 0.58f,
                ActiveStartFrame = 3, ActiveEndFrame = 7, HitSound = "sfx_hit_heavy"
            });
            Add(map, new AttackDefinition
            {
                Id = AttackId.BossDoubleStrike, Animation = AnimationId.BossDouble, BaseDamage = 10,
                Knockback = KnockbackType.Medium, KnockbackForce = 260f,
                HitboxOffsetX = 72f, HitboxOffsetY = 90f, HitboxWidth = 74f, HitboxHeight = 86f,
                Hitstop = 0.045f, Shake = 4.0f, TelegraphTime = 0.34f,
                ActiveStartFrame = 2, ActiveEndFrame = 5, HitSound = "sfx_hit_light"
            });
            Add(map, new AttackDefinition
            {
                Id = AttackId.BossRageShockwave, Animation = AnimationId.BossRage, BaseDamage = 14,
                Knockback = KnockbackType.Medium, KnockbackForce = 300f,
                HitboxOffsetX = 0f, HitboxOffsetY = 60f, HitboxWidth = 280f, HitboxHeight = 150f,
                Hitstop = 0.06f, Shake = 10.0f, IsHeavy = true, TelegraphTime = 0.5f,
                ActiveStartFrame = 3, ActiveEndFrame = 4, HitSound = "sfx_hit_heavy"
            });

            return map;
        }

        /// <summary>
        /// Adds the map
        /// </summary>
        /// <param name="map">The map</param>
        /// <param name="definition">The definition</param>
        private static void Add(Dictionary<AttackId, AttackDefinition> map, AttackDefinition definition)
        {
            map[definition.Id] = definition;
        }
    }
}
