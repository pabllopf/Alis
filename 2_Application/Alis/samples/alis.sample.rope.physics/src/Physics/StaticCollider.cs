// --------------------------------------------------------------------------
//  File:StaticCollider.cs
//  Alis: ROPEBOUND - Physics Adventure - static world collision geometry
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Immutable-style static AABB collider used by platforms, walls, floors and barriers.</summary>
    public sealed class StaticCollider
    {
        /// <summary>Initializes a collider.</summary>
        public StaticCollider(int id, Aabb bounds)
        {
            Id = id;
            Bounds = bounds;
        }

        /// <summary>Gets stable collider id.</summary>
        public int Id { get; }

        /// <summary>Gets or sets world bounds.</summary>
        public Aabb Bounds { get; set; }

        /// <summary>Gets or sets optional owner id used by gates/breakables.</summary>
        public string OwnerId { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the collider blocks movement.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Gets or sets whether the collider belongs to a barrier/breakable object.</summary>
        public bool IsBreakable { get; set; }

        /// <summary>Gets or sets optional tag.</summary>
        public string Tag { get; set; } = string.Empty;

        /// <summary>Gets or sets visual placement style (not used by physics).</summary>
        public PlatformStyle Style { get; set; } = PlatformStyle.Stone;

        /// <summary>Returns closest point on this AABB.</summary>
        public Vector2F Clamp(Vector2F p)
        {
            return Bounds.ClampPoint(p);
        }
    }
}
