// --------------------------------------------------------------------------
//  File:GripConstraint.cs
//  Alis: ROPEBOUND - Physics Adventure - player-rope grip constraint
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Position-based constraint binding a player body local anchor to a point on a rope
    ///     segment. Corrections are shared between player, rope particles and the rest of the
    ///     rope chain through inverse mass, so swinging transmits real weight and inertia.
    /// </summary>
    public sealed class GripConstraint : PhysicsConstraintBase
    {
        /// <summary>
        /// The segment index
        /// </summary>
        private int _segmentIndex;
        /// <summary>
        /// The 
        /// </summary>
        private float _t;

        /// <summary>Initializes a rope grip constraint.</summary>
        public GripConstraint(PhysicsBody body, Rope rope, int segmentIndex, float t, Vector2F localAnchor,
            float stiffness = 1f)
        {
            Body = body;
            Rope = rope;
            LocalAnchor = localAnchor;
            Stiffness = Vec.Clamp(stiffness, 0.05f, 1f);
            SetGrip(segmentIndex, t);
        }

        /// <summary>Gets gripped body.</summary>
        public PhysicsBody Body { get; }

        /// <summary>Gets gripped rope.</summary>
        public Rope Rope { get; private set; }

        /// <summary>Gets body-local hand anchor.</summary>
        public Vector2F LocalAnchor { get; set; }

        /// <summary>Gets stiffness.</summary>
        public float Stiffness { get; set; }

        /// <summary>Gets current segment index.</summary>
        public int SegmentIndex => _segmentIndex;

        /// <summary>Gets normalized position along segment.</summary>
        public float T => _t;

        /// <summary>Gets constraint kind.</summary>
        public override string Kind => "Grip";

        /// <summary>Gets current rope grip world point.</summary>
        public Vector2F GripPoint =>
            RopeManager.GetGripPoint(Rope, _segmentIndex, _t);

        /// <summary>Gets player hand world point.</summary>
        public Vector2F HandPoint => Body != null ? Body.LocalToWorld(LocalAnchor) : Vec.Zero;

        /// <summary>Checks whether rope/body are still valid.</summary>
        public override bool IsValid()
        {
            return Body != null && !Body.IsBroken && Rope != null && Rope.State == RopeState.Active &&
                   Rope.Particles.Count >= 2;
        }

        /// <summary>Updates segment/t along rope, clamped to rope particle range.</summary>
        public void SetGrip(int segmentIndex, float t)
        {
            if (Rope == null || Rope.Particles.Count < 2)
            {
                _segmentIndex = 0;
                _t = 0f;
                return;
            }

            int maxSeg = Rope.Particles.Count - 2;
            if (maxSeg <= 0)
            {
                _segmentIndex = 0;
                _t = 0f;
                return;
            }

            if (t >= 1f)
            {
                if (segmentIndex < maxSeg)
                {
                    segmentIndex += 1;
                    t -= 1f;
                }
                else
                {
                    segmentIndex = maxSeg;
                    t = 1f;
                }
            }
            else if (t < 0f)
            {
                if (segmentIndex > 0)
                {
                    segmentIndex -= 1;
                    t += 1f;
                }
                else
                {
                    segmentIndex = 0;
                    t = 0f;
                }
            }

            _segmentIndex = Vec.ClampInt(segmentIndex, 0, maxSeg);
            _t = Vec.Clamp(t, 0f, 1f);
        }

        /// <summary>Replaces the rope (unused normally; supports dynamic reattach).</summary>
        public void SetRope(Rope rope)
        {
            Rope = rope;
            SetGrip(0, 0f);
        }

        /// <summary>Solves one grip constraint iteration.</summary>
        public override void Solve(float dt)
        {
            if (!IsValid())
            {
                LastError = 0f;
                return;
            }

            int maxSeg = Rope.Particles.Count - 2;
            _segmentIndex = Vec.ClampInt(_segmentIndex, 0, maxSeg);
            _t = Vec.Clamp(_t, 0f, 1f);
            PhysicsParticle pa = Rope.Particles[_segmentIndex];
            PhysicsParticle pb = Rope.Particles[_segmentIndex + 1];
            Vector2F ropePoint = Vec.Lerp(pa.Position, pb.Position, _t);
            Vector2F handPoint = Body.LocalToWorld(LocalAnchor);
            Vector2F error = Vec.Sub(ropePoint, handPoint);
            DebugPointA = handPoint;
            DebugPointB = ropePoint;
            LastError = Vec.Length(error) * Stiffness;
            float invBody = Body.InverseMass;
            float invA = pa.InverseMass;
            float invB = pb.InverseMass;
            float wA = 1f - _t;
            float wB = _t;
            float denom = invBody + wA * wA * invA + wB * wB * invB;
            if (denom <= 1e-9f)
            {
                return;
            }

            float lambda = Stiffness / denom;
            Body.ApplyPositionDelta(Vec.Mul(error, invBody * lambda));
            pa.ApplyPositionDelta(Vec.Mul(error, -wA * invA * lambda));
            pb.ApplyPositionDelta(Vec.Mul(error, -wB * invB * lambda));
        }
    }
}
