// --------------------------------------------------------------------------
//  File:Prop.cs
//  Alis: NEON RAMPAGE - destructible and throwable street props, pickups
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Shapes.Rectangle;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    ///     Destructible street object that can be hit, broken and picked up/thrown as a weapon.
    /// </summary>
    public sealed class Prop
    {
        /// <summary>
        /// The next id
        /// </summary>
        private static int _nextId = 1;

        /// <summary>Initializes a prop of the given type.</summary>
        /// <param name="type">Prop type.</param>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y (feet/depth).</param>
        public Prop(PropType type, float x, float y)
        {
            Id = _nextId++;
            Type = type;
            X = x;
            Y = y;
            switch (type)
            {
                case PropType.Barrel:
                    SpriteResource = "prop_barrel.bmp";
                    Width = 42f; Height = 50f; MaxHealth = 14f;
                    break;
                case PropType.TrashCan:
                    SpriteResource = "prop_trashcan.bmp";
                    Width = 36f; Height = 46f; MaxHealth = 12f;
                    break;
                case PropType.Cone:
                    SpriteResource = "prop_cone.bmp";
                    Width = 28f; Height = 36f; MaxHealth = 6f;
                    break;
                default:
                    SpriteResource = "prop_crate.bmp";
                    Width = 46f; Height = 46f; MaxHealth = 18f;
                    break;
            }

            Health = MaxHealth;
        }

        /// <summary>Gets the unique runtime id.</summary>
        public int Id { get; }

        /// <summary>Gets the prop type.</summary>
        public PropType Type { get; }

        /// <summary>Gets the sprite resource name.</summary>
        public string SpriteResource { get; }

        /// <summary>Gets the draw width in pixels.</summary>
        public float Width { get; }

        /// <summary>Gets the draw height in pixels.</summary>
        public float Height { get; }

        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y (depth).</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets height above the floor.</summary>
        public float Z { get; set; }

        /// <summary>Gets or sets horizontal throw velocity.</summary>
        public float VelocityX { get; set; }

        /// <summary>Gets or sets depth throw velocity.</summary>
        public float VelocityY { get; set; }

        /// <summary>Gets or sets vertical throw velocity.</summary>
        public float VelocityZ { get; set; }

        /// <summary>Gets or sets maximum health.</summary>
        public float MaxHealth { get; }

        /// <summary>Gets or sets remaining health.</summary>
        public float Health { get; set; }

        /// <summary>Gets whether the prop is alive.</summary>
        public bool Alive { get; set; } = true;

        /// <summary>Gets or sets whether break rewards/particles were already processed.</summary>
        public bool DeathHandled { get; set; }

        /// <summary>Gets or sets whether the prop is currently held by the player.</summary>
        public bool Held { get; set; }

        /// <summary>Gets or sets whether the prop is flying after being thrown.</summary>
        public bool Thrown { get; set; }

        /// <summary>Gets or sets remaining throw lifetime.</summary>
        public float ThrowLife { get; set; }

        /// <summary>Gets or sets whether the prop damages enemies while thrown.</summary>
        public bool ThrownHitboxActive { get; set; }

        /// <summary>Gets the set of enemy ids already hit by this throw.</summary>
        public HashSet<int> ThrownHitTargets { get; } = new HashSet<int>();

        /// <summary>Gets or sets whether this prop drops a pickup when broken.</summary>
        public PickupKind? DropPickup { get; set; }

        /// <summary>Gets or sets the score awarded for destroying the prop.</summary>
        public int ScoreValue { get; set; } = 50;

        /// <summary>Gets the world-space hurtbox while standing or flying.</summary>
        public RectangleF Hurtbox => new RectangleF(X - Width * 0.5f, Y - Height - Z, Width, Height);

        /// <summary>Gets the world-space thrown hitbox.</summary>
        public RectangleF ThrowHitbox => new RectangleF(X - Width * 0.5f - 4f, Y - Height * 0.8f - Z,
            Width + 8f, Height * 0.8f + 8f);

        /// <summary>Gets health ratio for debug overlays.</summary>
        public float HealthRatio => MaxHealth <= 0f ? 0f : Math.Max(0f, Math.Min(1f, Health / MaxHealth));

        /// <summary>Applies damage to the prop.</summary>
        /// <param name="damage">Damage amount.</param>
        /// <returns>True when the prop broke.</returns>
        public bool ApplyDamage(int damage)
        {
            if (!Alive)
            {
                return false;
            }

            Health -= Math.Max(1, damage);
            if (Health <= 0f)
            {
                Health = 0f;
                Alive = false;
                Held = false;
                Thrown = false;
                ThrownHitboxActive = false;
                return true;
            }

            return false;
        }

        /// <summary>Throws the prop in a direction.</summary>
        /// <param name="direction">Horizontal direction (+1/-1).</param>
        /// <param name="speed">Horizontal speed.</param>
        /// <param name="depthVelocity">Optional depth correction velocity.</param>
        public void Launch(int direction, float speed, float depthVelocity)
        {
            Held = false;
            Thrown = true;
            ThrownHitboxActive = true;
            ThrowLife = 1.5f;
            VelocityX = direction * speed;
            VelocityY = depthVelocity;
            VelocityZ = 190f;
            Z = Math.Max(Z, 24f);
            ThrownHitTargets.Clear();
        }
    }

    /// <summary>Collectible reward dropped by props.</summary>
    public sealed class Pickup
    {
        /// <summary>
        /// The next id
        /// </summary>
        private static int _nextId = 1;

        /// <summary>Initializes a pickup.</summary>
        /// <param name="kind">Pickup kind.</param>
        /// <param name="x">World X.</param>
        /// <param name="y">World Y.</param>
        public Pickup(PickupKind kind, float x, float y)
        {
            Id = _nextId++;
            Kind = kind;
            X = x;
            Y = y;
            SpriteResource = kind == PickupKind.Health ? "pickup_health.bmp" :
                kind == PickupKind.Energy ? "pickup_energy.bmp" : "pickup_score.bmp";
        }

        /// <summary>Gets the unique id.</summary>
        public int Id { get; }

        /// <summary>Gets the pickup kind.</summary>
        public PickupKind Kind { get; }

        /// <summary>Gets the sprite resource.</summary>
        public string SpriteResource { get; }

        /// <summary>Gets or sets world X.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets world Y.</summary>
        public float Y { get; set; }

        /// <summary>Gets or sets elapsed lifetime.</summary>
        public float Age { get; set; }

        /// <summary>Gets or sets total lifetime before expiring.</summary>
        public float Life { get; set; } = 20f;

        /// <summary>Gets or sets whether the pickup was collected.</summary>
        public bool Collected { get; set; }

        /// <summary>Gets whether the pickup is still active.</summary>
        public bool IsActive => !Collected && Age < Life;
    }
}
