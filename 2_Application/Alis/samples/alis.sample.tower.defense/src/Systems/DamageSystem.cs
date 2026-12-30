// --------------------------------------------------------------------------
//  File:DamageSystem.cs
//  Alis: Tower Defense - Last Bastion - centralized damage and resistance rules
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.TowerDefense
{
    /// <summary>Description of one incoming damage event.</summary>
    public struct DamageRequest
    {
        /// <summary>Gets or sets unmodified base damage.</summary>
        public float BaseDamage;

        /// <summary>Gets or sets damage category.</summary>
        public DamageType Type;

        /// <summary>Gets or sets attacking tower kind when applicable.</summary>
        public TowerKind? SourceTower;

        /// <summary>Gets or sets projectile kind when applicable (Arrow marks light projectiles).</summary>
        public ProjectileKind? Projectile;

        /// <summary>Gets or sets attacker tower runtime id, or 0.</summary>
        public int SourceTowerId;

        /// <summary>Gets or sets extra multiplicative modifier (1 = none).</summary>
        public float Modifier;

        /// <summary>Gets or sets hit direction angle in degrees for visual feedback.</summary>
        public float HitAngle;

        /// <summary>Gets or sets optional combat text label.</summary>
        public string Label;
    }

    /// <summary>Outcome of one damage calculation/application.</summary>
    public readonly struct DamageResult
    {
        /// <summary>Initializes the result.</summary>
        /// <param name="targetId">Target enemy id.</param>
        /// <param name="damage">Final applied damage.</param>
        /// <param name="resistance">Effective resistance in [0, 0.95].</param>
        /// <param name="killed">Whether health reached zero.</param>
        /// <param name="healthRemaining">Remaining health.</param>
        public DamageResult(int targetId, int damage, float resistance, bool killed, float healthRemaining)
        {
            TargetId = targetId;
            Damage = damage;
            Resistance = resistance;
            Killed = killed;
            HealthRemaining = healthRemaining;
        }

        /// <summary>Gets target enemy id.</summary>
        public int TargetId { get; }

        /// <summary>Gets final applied damage.</summary>
        public int Damage { get; }

        /// <summary>Gets effective resistance.</summary>
        public float Resistance { get; }

        /// <summary>Gets whether the target was killed.</summary>
        public bool Killed { get; }

        /// <summary>Gets remaining health after damage.</summary>
        public float HealthRemaining { get; }
    }

    /// <summary>
    ///     Centralized damage calculator independent of tower visuals. It resolves physical,
    ///     magical, explosive, electric and ice resistances, applies light-projectile resistance
    ///     (tank armor) and guarantees at least 1 damage for any positive attack.
    /// </summary>
    public static class DamageSystem
    {
        /// <summary>Computes the damage multiplier after all resistances and modifiers.</summary>
        /// <param name="target">Target enemy.</param>
        /// <param name="request">Damage event.</param>
        /// <returns>Damage multiplier in (0, 10].</returns>
        public static float CalculateMultiplier(EnemyEntity target, in DamageRequest request)
        {
            if (target == null)
            {
                return 0f;
            }

            EnemyDef def = target.Def;
            float factor = 1f;
            switch (request.Type)
            {
                case DamageType.Physical:
                    factor *= 1f - ClampResistance(def.PhysicalArmor);
                    if (request.Projectile == ProjectileKind.Arrow ||
                        request.SourceTower == TowerKind.Archer && !request.Projectile.HasValue)
                    {
                        factor *= 1f - ClampResistance(def.LightProjectileResist);
                    }

                    break;
                case DamageType.Magical:
                    factor *= 1f - ClampResistance(def.MagicResist);
                    break;
                case DamageType.Explosive:
                    factor *= 1f - ClampResistance(def.ExplosiveResist);
                    break;
                case DamageType.Electric:
                    factor *= 1f - ClampResistance(def.ElectricResist);
                    break;
                case DamageType.Ice:
                    factor *= 1f - ClampResistance(def.IceResist);
                    break;
            }

            float modifier = request.Modifier <= 0f ? 1f : request.Modifier;
            factor *= Math.Max(0f, Math.Min(10f, modifier));
            return Math.Max(0.05f, factor);
        }

        /// <summary>Returns effective resistance in [0, 0.95] for UI/debug/tests.</summary>
        /// <param name="target">Target enemy.</param>
        /// <param name="type">Damage type.</param>
        /// <param name="projectile">Optional projectile kind.</param>
        /// <returns>Resistance fraction.</returns>
        public static float GetResistance(EnemyEntity target, DamageType type, ProjectileKind? projectile = null)
        {
            if (target == null)
            {
                return 0f;
            }

            DamageRequest request = new DamageRequest
            {
                BaseDamage = 1f,
                Type = type,
                Projectile = projectile,
                Modifier = 1f
            };
            return 1f - CalculateMultiplier(target, request);
        }

        /// <summary>Computes final integer damage without modifying the target.</summary>
        /// <param name="target">Target enemy.</param>
        /// <param name="request">Damage event.</param>
        /// <param name="resistance">Receives effective resistance.</param>
        /// <returns>Final damage (0 if target invalid, else at least 1).</returns>
        public static int CalculateDamage(EnemyEntity target, in DamageRequest request, out float resistance)
        {
            if (target == null || !target.IsAlive || request.BaseDamage <= 0f)
            {
                resistance = 0f;
                return 0;
            }

            float multiplier = CalculateMultiplier(target, request);
            resistance = 1f - multiplier;
            int damage = (int) Math.Round(request.BaseDamage * multiplier, MidpointRounding.AwayFromZero);
            return Math.Max(1, damage);
        }

        /// <summary>Applies resisted damage to an enemy and updates hit feedback timers.</summary>
        /// <param name="target">Target enemy.</param>
        /// <param name="request">Damage event.</param>
        /// <returns>Damage result.</returns>
        public static DamageResult Apply(EnemyEntity target, in DamageRequest request)
        {
            if (target == null || !target.IsAlive)
            {
                return new DamageResult(target != null ? target.Id : 0, 0, 0f, false,
                    target != null ? target.Health : 0f);
            }

            int damage = CalculateDamage(target, request, out float resistance);
            if (damage <= 0)
            {
                return new DamageResult(target.Id, 0, resistance, false, target.Health);
            }

            target.Health = Math.Max(0f, target.Health - damage);
            target.LastDamageTaken = damage;
            target.LastHitAngle = request.HitAngle;
            target.HitFlashTimer = Math.Max(target.HitFlashTimer, 0.12f);
            if (!target.Def.IsBoss)
            {
                target.HurtTimer = Math.Max(target.HurtTimer, 0.055f);
            }

            bool killed = target.Health <= 0f;
            if (killed)
            {
                target.Health = 0f;
            }

            return new DamageResult(target.Id, damage, resistance, killed, target.Health);
        }

        /// <summary>
        /// Clamps the resistance using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        private static float ClampResistance(float value)
        {
            return Math.Max(0f, Math.Min(0.9f, value));
        }
    }
}
