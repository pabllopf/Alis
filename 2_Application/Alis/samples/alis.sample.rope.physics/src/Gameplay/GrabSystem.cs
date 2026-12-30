// --------------------------------------------------------------------------
//  File:GrabSystem.cs
//  Alis: ROPEBOUND - Physics Adventure - rope grabbing, climbing and release
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Handles nearest-rope selection, attachment of a <see cref="GripConstraint" /> to the
    ///     player body, climbing along the rope length and releasing without changing inertia.
    /// </summary>
    public sealed class GrabSystem
    {
        /// <summary>
        /// The world
        /// </summary>
        private readonly PhysicsWorld _world;
        /// <summary>
        /// The ropes
        /// </summary>
        private readonly RopeManager _ropes;
        /// <summary>
        /// The solver
        /// </summary>
        private readonly ConstraintSolver _solver;
        /// <summary>
        /// The body
        /// </summary>
        private PhysicsBody _body;
        /// <summary>
        /// The constraint
        /// </summary>
        private GripConstraint _constraint;
        /// <summary>
        /// The constraint id
        /// </summary>
        private int _constraintId;
        /// <summary>
        /// The restore ignore collisions
        /// </summary>
        private bool _restoreIgnoreCollisions;
        /// <summary>
        /// The ignore body
        /// </summary>
        private PhysicsBody _ignoreBody;

        /// <summary>Initializes the grab system.</summary>
        public GrabSystem(PhysicsWorld world, RopeManager ropes, PhysicsBody body)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _ropes = ropes ?? throw new ArgumentNullException(nameof(ropes));
            _solver = world.Constraints;
            _body = body;
        }

        /// <summary>Gets grabbed rope, or null.</summary>
        public Rope CurrentRope => _constraint != null && _constraint.IsValid() ? _constraint.Rope : null;

        /// <summary>Gets active grip constraint, or null.</summary>
        public GripConstraint CurrentConstraint => _constraint;

        /// <summary>Gets whether currently grabbing a valid rope.</summary>
        public bool IsGrabbing => _constraint != null && _constraint.IsValid() && _constraint.Enabled;

        /// <summary>Gets current grip segment index, or -1.</summary>
        public int GripSegment => _constraint != null ? _constraint.SegmentIndex : -1;

        /// <summary>Gets current grip t in [0, 1].</summary>
        public float GripT => _constraint != null ? _constraint.T : 0f;

        /// <summary>Gets whether climb moved the grip last step.</summary>
        public bool ClimbedThisStep { get; private set; }

        /// <summary>Gets total climbed distance in last step.</summary>
        public float LastClimbDelta { get; private set; }

        /// <summary>Gets player body assigned to this grab system.</summary>
        public PhysicsBody Body => _body;

        /// <summary>Sets/replaces target player body.</summary>
        public void SetBody(PhysicsBody body)
        {
            if (_constraint != null)
            {
                Release();
            }

            _body = body;
        }

        /// <summary>Attempts to grab the best rope segment within range of the player hands.</summary>
        /// <param name="localAnchor">Player local hand offset.</param>
        /// <param name="maxRange">Maximum grab distance in pixels.</param>
        /// <param name="excludeRopeId">Optional rope id to ignore (0 = none).</param>
        public bool TryGrabNearest(Vector2F localAnchor, float maxRange, int excludeRopeId = 0)
        {
            if (_body == null || _body.IsBroken || IsGrabbing)
            {
                return false;
            }

            Vector2F query = _body.LocalToWorld(localAnchor);
            if (!TryFindGrip(query, maxRange, excludeRopeId, out RopeGrip grip))
            {
                return false;
            }

            return Attach(_body, grip.Rope, grip.SegmentIndex, grip.T, localAnchor);
        }

        /// <summary>Searches nearest rope segment without attaching.</summary>
        public bool TryFindGrip(Vector2F query, float maxRange, int excludeRopeId, out RopeGrip grip)
        {
            RopeGrip best = default;
            float bestDist = maxRange;
            bool found = false;
            for (int r = 0; r < _ropes.Ropes.Count; r++)
            {
                Rope rope = _ropes.Ropes[r];
                if (rope.State != RopeState.Active || rope.Particles.Count < 2 || rope.Id == excludeRopeId)
                {
                    continue;
                }

                for (int s = 0; s < rope.Particles.Count - 1; s++)
                {
                    Vector2F a = rope.Particles[s].Position;
                    Vector2F b = rope.Particles[s + 1].Position;
                    Vector2F ab = Vec.Sub(b, a);
                    float lenSq = Vec.LengthSquared(ab);
                    float t = lenSq > 1e-8f ? Vec.Clamp(Vec.Dot(Vec.Sub(query, a), ab) / lenSq, 0f, 1f) : 0f;
                    Vector2F point = Vec.Add(a, Vec.Mul(ab, t));
                    float dist = Vec.Distance(query, point);
                    if (dist <= bestDist)
                    {
                        bestDist = dist;
                        best = new RopeGrip(rope, s, t, point, dist);
                        found = true;
                    }
                }
            }

            grip = best;
            return found;
        }

        /// <summary>Attaches the body to a specific rope segment (also used by tests/tools).</summary>
        public bool Attach(PhysicsBody body, Rope rope, int segmentIndex, float t, Vector2F localAnchor)
        {
            if (body == null || body.IsBroken || rope == null || rope.State != RopeState.Active ||
                rope.Particles.Count < 2 || _constraint != null)
            {
                return false;
            }

            _body = body;
            GripConstraint constraint = new GripConstraint(body, rope, segmentIndex, t, localAnchor, 1f)
            {
                Label = "grip rope" + rope.Id
            };
            int id = _solver.Add(constraint);
            if (id <= 0)
            {
                return false;
            }

            _constraint = constraint;
            _constraintId = id;
            _ignoreBody = body;
            _restoreIgnoreCollisions = !body.IgnoreRopeCollisions;
            body.IgnoreRopeCollisions = true;
            return true;
        }

        /// <summary>Releases the current rope without altering velocity.</summary>
        /// <returns>True when a rope was released.</returns>
        public bool Release()
        {
            if (_constraint == null)
            {
                return false;
            }

            if (_constraintId > 0)
            {
                _solver.Remove(_constraintId);
            }

            _constraint.Enabled = false;
            _constraint = null;
            _constraintId = 0;
            ClimbedThisStep = false;
            LastClimbDelta = 0f;
            RestoreBodyCollisionFlag();
            return true;
        }

        /// <summary>Climbs along the rope. inputY follows screen coordinates (negative = up).</summary>
        /// <param name="inputY">Vertical input in [-1, 1].</param>
        /// <param name="dt">Fixed step seconds.</param>
        /// <returns>True when grip point moved.</returns>
        public bool Climb(float inputY, float dt)
        {
            ClimbedThisStep = false;
            LastClimbDelta = 0f;
            if (!IsGrabbing || Math.Abs(inputY) < 0.05f || dt <= 0f)
            {
                return false;
            }

            Rope rope = _constraint.Rope;
            float segmentLength = Math.Max(1f, rope.SegmentLength);
            float coordinate = _constraint.SegmentIndex + _constraint.T;
            float maxCoordinate = rope.Particles.Count - 1;
            float delta = inputY * RopeConfig.ClimbSpeed * dt / segmentLength;
            float next = Vec.Clamp(coordinate + delta, 0f, maxCoordinate);
            if (Math.Abs(next - coordinate) < 1e-5f)
            {
                return false;
            }

            int segment = Vec.ClampInt((int) Math.Floor(next), 0, Math.Max(0, rope.Particles.Count - 2));
            float t = next - segment;
            _constraint.SetGrip(segment, t);
            ClimbedThisStep = true;
            LastClimbDelta = (next - coordinate) * segmentLength;
            return true;
        }

        /// <summary>Validates the current grip; releases if rope broke or was removed.</summary>
        public bool Validate()
        {
            if (_constraint == null)
            {
                ClimbedThisStep = false;
                return false;
            }

            if (!_constraint.IsValid() || _constraint.Rope == null || _constraint.Rope.State != RopeState.Active)
            {
                if (_constraintId > 0)
                {
                    _solver.Remove(_constraintId);
                }

                _constraint.Enabled = false;
                _constraint = null;
                _constraintId = 0;
                ClimbedThisStep = false;
                RestoreBodyCollisionFlag();
                return false;
            }

            return true;
        }

        /// <summary>
        /// Restores the body collision flag
        /// </summary>
        private void RestoreBodyCollisionFlag()
        {
            if (_ignoreBody != null && _restoreIgnoreCollisions)
            {
                _ignoreBody.IgnoreRopeCollisions = false;
            }

            _ignoreBody = null;
            _restoreIgnoreCollisions = false;
        }

        /// <summary>Gets current grip world point or body hand if not grabbing.</summary>
        public Vector2F GetCurrentGripPoint()
        {
            if (IsGrabbing)
            {
                return _constraint.GripPoint;
            }

            return _body != null ? _body.LocalToWorld(new Vector2F(0f, -6f)) : Vec.Zero;
        }

        /// <summary>Gets remaining distance to upper/lower rope ends in pixels.</summary>
        public float GetRemainingRopePixels(bool upward)
        {
            if (!IsGrabbing)
            {
                return 0f;
            }

            Rope rope = _constraint.Rope;
            float segLen = rope.SegmentLength;
            float coordinate = _constraint.SegmentIndex + _constraint.T;
            return upward ? coordinate * segLen : (rope.Particles.Count - 1 - coordinate) * segLen;
        }
    }
}
