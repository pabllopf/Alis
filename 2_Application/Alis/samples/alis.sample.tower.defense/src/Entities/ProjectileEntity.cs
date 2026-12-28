// --------------------------------------------------------------------------
//  File:ProjectileEntity.cs
//  Alis: Tower Defense - Last Bastion - tower projectile entity
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.TowerDefense
{
    /// <summary>
    ///     Tower projectile with stable target id (never a raw reference to a dead enemy), damage
    ///     payload, splash/slow/chain metadata and visual trail timers.
    /// </summary>
    public sealed class ProjectileEntity
    {
        /// <summary>Gets or sets unique runtime id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets projectile kind.</summary>
        public ProjectileKind Kind { get; set; }

        /// <summary>Gets or sets owning tower kind.</summary>
        public TowerKind SourceTowerKind { get; set; }

        /// <summary>Gets or sets owning tower id.</summary>
        public int SourceTowerId { get; set; }

        /// <summary>Gets or sets current world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets current world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets previous world X (trail rendering).</summary>
        public float PrevX { get; set; }

        /// <summary>Gets or sets previous world Y.</summary>
        public float PrevY { get; set; }

        /// <summary>Gets or sets movement velocity X.</summary>
        public float Vx { get; set; }

        /// <summary>Gets or sets movement velocity Y.</summary>
        public float Vy { get; set; }

        /// <summary>Gets or sets target enemy runtime id, or 0 for visual-only projectiles.</summary>
        public int TargetId { get; set; }

        /// <summary>Gets or sets last known target X.</summary>
        public float TargetX { get; set; }

        /// <summary>Gets or sets last known target Y.</summary>
        public float TargetY { get; set; }

        /// <summary>Gets or sets travel speed in pixels/second.</summary>
        public float Speed { get; set; }

        /// <summary>Gets or sets base damage.</summary>
        public float Damage { get; set; }

        /// <summary>Gets or sets damage category.</summary>
        public DamageType DamageType { get; set; }

        /// <summary>Gets or sets collision radius.</summary>
        public float Radius { get; set; } = 4f;

        /// <summary>Gets or sets remaining lifetime seconds.</summary>
        public float Life { get; set; } = 2.5f;

        /// <summary>Gets or sets initial lifetime seconds.</summary>
        public float MaxLife { get; set; } = 2.5f;

        /// <summary>Gets or sets explosion radius for cannonballs.</summary>
        public float SplashRadius { get; set; }

        /// <summary>Gets or sets slow strength for ice shards.</summary>
        public float SlowFactor { get; set; }

        /// <summary>Gets or sets slow duration for ice shards.</summary>
        public float SlowDuration { get; set; }

        /// <summary>Gets or sets chain target count for lightning.</summary>
        public int ChainTargets { get; set; } = 1;

        /// <summary>Gets or sets chain jump radius for lightning.</summary>
        public float ChainRange { get; set; }

        /// <summary>Gets or sets visual rotation in radians.</summary>
        public float Rotation { get; set; }

        /// <summary>Gets or sets particle trail emission timer.</summary>
        public float TrailTimer { get; set; }

        /// <summary>Gets or sets lightning polyline points (null for other projectiles).</summary>
        public List<Vector2F> LightningPoints { get; set; }

        /// <summary>Gets whether the projectile is a visual-only lightning discharge.</summary>
        public bool IsLightningVisual => Kind == ProjectileKind.Lightning;

        /// <summary>Gets normalized lifetime progress in [0, 1].</summary>
        public float LifeProgress => MaxLife <= 0f ? 1f : 1f - Life / MaxLife;
    }
}
