// --------------------------------------------------------------------------
//  File:TowerEntity.cs
//  Alis: Tower Defense - Last Bastion - defensive tower entity
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.TowerDefense
{
    /// <summary>
    ///     Runtime defensive structure placed on one buildable grid cell. Stats are computed from
    ///     <see cref="TowerCatalog" /> for the current level; the entity tracks targeting, firing
    ///     animation windup, upgrade flash and boss stun timers.
    /// </summary>
    public sealed class TowerEntity
    {
        /// <summary>Gets or sets unique runtime id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets tower archetype.</summary>
        public TowerKind Kind { get; set; }

        /// <summary>Gets or sets occupied cell X.</summary>
        public int CellX { get; set; }

        /// <summary>Gets or sets occupied cell Y.</summary>
        public int CellY { get; set; }

        /// <summary>Gets or sets center world X.</summary>
        public float WorldX { get; set; }

        /// <summary>Gets or sets center world Y.</summary>
        public float WorldY { get; set; }

        /// <summary>Gets or sets current level (1..3).</summary>
        public int Level { get; set; } = 1;

        /// <summary>Gets or sets total spent gold (build + upgrades) used for sell refunds.</summary>
        public int TotalInvested { get; set; }

        /// <summary>Gets or sets target priority mode.</summary>
        public TargetingMode Targeting { get; set; } = TargetingMode.First;

        /// <summary>Gets or sets remaining attack cooldown seconds.</summary>
        public float Cooldown { get; set; }

        /// <summary>Gets or sets current animation state.</summary>
        public TowerState State { get; set; } = TowerState.Idle;

        /// <summary>Gets or sets whether an attack windup is pending release.</summary>
        public bool AttackPending { get; set; }

        /// <summary>Gets or sets remaining windup before shot release.</summary>
        public float AttackReleaseTimer { get; set; }

        /// <summary>Gets or sets visual recoil timer after firing.</summary>
        public float RecoilTimer { get; set; }

        /// <summary>Gets or sets remaining upgrade celebration pulse.</summary>
        public float UpgradeFlashTimer { get; set; }

        /// <summary>Gets or sets boss-roar disable timer.</summary>
        public float StunTimer { get; set; }

        /// <summary>Gets or sets animation clock seconds.</summary>
        public float AnimationTime { get; set; }

        /// <summary>Gets or sets current target enemy id, or 0.</summary>
        public int CurrentTargetId { get; set; }

        /// <summary>Gets or sets last aim angle in radians.</summary>
        public float AimAngleRadians { get; set; }

        /// <summary>Gets or sets number of attacks released.</summary>
        public int ShotsFired { get; set; }

        /// <summary>Gets or sets total damage dealt by this tower (statistics).</summary>
        public float DamageDealt { get; set; }

        /// <summary>Gets or sets enemies killed by this tower (statistics).</summary>
        public int Kills { get; set; }

        /// <summary>Gets the static tower definition.</summary>
        public TowerDef Def => TowerCatalog.Get(Kind);

        /// <summary>Gets the stats computed for the current level.</summary>
        public TowerStats Stats => TowerCatalog.GetStats(Kind, Level);

        /// <summary>Gets whether the tower is at maximum upgrade level.</summary>
        public bool IsMaxLevel => Level >= 3;

        /// <summary>Gets whether the tower is disabled by a boss roar.</summary>
        public bool IsStunned => StunTimer > 0f;

        /// <summary>Gets whether the tower is in an attack animation/recoil window.</summary>
        public bool IsAttackingVisual => State == TowerState.Attack || AttackPending || RecoilTimer > 0f;

        /// <summary>Gets the cost to upgrade this tower, or 0 at max level.</summary>
        public int UpgradeCost => TowerCatalog.GetUpgradeCost(Kind, Level);

        /// <summary>Gets the refund value for a given refund ratio.</summary>
        /// <param name="ratio">Refund fraction in [0, 1].</param>
        /// <returns>Gold returned when sold.</returns>
        public int GetSellRefund(float ratio)
        {
            float clamped = Math.Max(0f, Math.Min(1f, ratio));
            return (int) Math.Floor(TotalInvested * clamped);
        }
    }
}
