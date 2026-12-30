// --------------------------------------------------------------------------
//  File:AnchorPoint.cs
//  Alis: ROPEBOUND - Physics Adventure - reusable rope anchor point
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Physical and logical anchor for ropes, pendulums, pulleys, bridges and interactive
    ///     rope creation. Supports static, moving (body-local), rotating, interactive and
    ///     destructible anchor behaviours.
    /// </summary>
    public sealed class AnchorPoint
    {
        /// <summary>
        /// The static position
        /// </summary>
        private Vector2F _staticPosition;

        /// <summary>
        /// Initializes a new instance of the <see cref="AnchorPoint"/> class
        /// </summary>
        private AnchorPoint()
        {
            Endpoint = PhysicsEndpoint.ForStatic(Vec.Zero, "anchor");
        }

        /// <summary>Gets or sets unique anchor id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets display label.</summary>
        public string Label { get; set; } = "ANCHOR";

        /// <summary>Gets or sets anchor category.</summary>
        public AnchorKind Kind { get; set; } = AnchorKind.Static;

        /// <summary>Gets or sets radius used for drawing/interaction.</summary>
        public float Radius { get; set; } = 10f;

        /// <summary>Gets attached body for moving/rotating anchors, or null.</summary>
        public PhysicsBody Body { get; private set; }

        /// <summary>Gets local offset when attached to a body.</summary>
        public Vector2F LocalOffset { get; private set; }

        /// <summary>Gets unified constraint endpoint for this anchor.</summary>
        public PhysicsEndpoint Endpoint { get; private set; }

        /// <summary>Gets or sets whether interactive anchor is active/enabled.</summary>
        public bool IsActive { get; set; } = true;

        /// <summary>Gets or sets whether anchor broke.</summary>
        public bool IsBroken { get; private set; }

        /// <summary>Gets whether anchor is available for simulation.</summary>
        public bool IsEnabled => IsActive && !IsBroken;

        /// <summary>Gets whether anchor is fixed to world space (no body).</summary>
        public bool IsStaticAnchor => Body == null;

        /// <summary>Gets or sets health for destructible anchors.</summary>
        public float Health { get; private set; } = 1f;

        /// <summary>Gets or sets maximum health.</summary>
        public float MaxHealth { get; set; } = 1f;

        /// <summary>Gets or sets tension threshold for destructible anchors.</summary>
        public float TensionLimit { get; set; } = 999999f;

        /// <summary>Gets or sets partner anchor id for interactive rope routes.</summary>
        public int PartnerId { get; set; }

        /// <summary>Gets or sets rope id created/linked by an interactive anchor, or 0.</summary>
        public int LinkedRopeId { get; set; }

        /// <summary>Gets or sets optional visual variant.</summary>
        public int Variant { get; set; }

        /// <summary>Gets world position of the anchor.</summary>
        public Vector2F Position
        {
            get => Body != null ? Body.LocalToWorld(LocalOffset) : _staticPosition;
            set
            {
                if (Body != null)
                {
                    Body.Position = Vec.Sub(value, Vec.Rotate(LocalOffset, Body.Angle));
                }
                else
                {
                    _staticPosition = value;
                    Endpoint?.SetStaticPosition(value);
                }
            }
        }

        /// <summary>Creates a static/world anchor.</summary>
        public static AnchorPoint CreateStatic(Vector2F position, AnchorKind kind = AnchorKind.Static,
            float radius = 10f)
        {
            AnchorPoint anchor = new AnchorPoint
            {
                Kind = kind,
                Radius = radius,
                _staticPosition = position,
                Health = 1f,
                MaxHealth = 1f
            };
            anchor.Endpoint = PhysicsEndpoint.ForStatic(position, "anchor" + anchor.Id);
            return anchor;
        }

        /// <summary>Creates an anchor attached to a moving/rotating body.</summary>
        public static AnchorPoint CreateOnBody(PhysicsBody body, Vector2F localOffset,
            AnchorKind kind = AnchorKind.Moving, float radius = 9f)
        {
            AnchorPoint anchor = new AnchorPoint
            {
                Kind = kind,
                Radius = radius,
                Body = body,
                LocalOffset = localOffset,
                Health = 1f,
                MaxHealth = 1f
            };
            anchor.Endpoint = PhysicsEndpoint.ForBody(body, localOffset, "anchor" + anchor.Id);
            return anchor;
        }

        /// <summary>Creates an interactive anchor.</summary>
        public static AnchorPoint CreateInteractive(Vector2F position, int partnerId = 0, float radius = 11f)
        {
            AnchorPoint anchor = CreateStatic(position, AnchorKind.Interactive, radius);
            anchor.PartnerId = partnerId;
            anchor.IsActive = true;
            return anchor;
        }

        /// <summary>Creates a destructible anchor.</summary>
        public static AnchorPoint CreateDestructible(Vector2F position, float health = 1f, float tensionLimit = 999999f)
        {
            AnchorPoint anchor = CreateStatic(position, AnchorKind.Destructible);
            anchor.MaxHealth = health;
            anchor.Health = health;
            anchor.TensionLimit = tensionLimit;
            return anchor;
        }

        /// <summary>Gets current world position.</summary>
        public Vector2F GetWorldPosition()
        {
            return Position;
        }

        /// <summary>Gets velocity in pixels per second for a physics step.</summary>
        public Vector2F GetVelocity(float dt)
        {
            return Endpoint.GetVelocity(dt);
        }

        /// <summary>Gets inverse mass (zero for static anchors or frozen bodies).</summary>
        public float InverseMass => Endpoint.InverseMass;

        /// <summary>Applies damage to a destructible anchor.</summary>
        public void TakeDamage(float damage)
        {
            if (Kind != AnchorKind.Destructible || IsBroken || damage <= 0f)
            {
                return;
            }

            Health = System.Math.Max(0f, Health - damage);
            if (Health <= 0f)
            {
                Break();
            }
        }

        /// <summary>Breaks the anchor, marking it unavailable for attached ropes.</summary>
        public void Break()
        {
            if (IsBroken)
            {
                return;
            }

            IsBroken = true;
            IsActive = false;
            Health = 0f;
        }

        /// <summary>Restores a broken anchor for level reset (not used during play).</summary>
        public void Repair()
        {
            IsBroken = false;
            IsActive = true;
            Health = MaxHealth;
        }

        /// <summary>Validates/syncs the anchor after physics steps.</summary>
        public void Refresh()
        {
            if (Body != null && Body.IsBroken)
            {
                Break();
            }
        }
    }
}
