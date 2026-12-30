// --------------------------------------------------------------------------
//  File:RopeManager.cs
//  Alis: ROPEBOUND - Physics Adventure - rope creation, queries and lifecycle
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Result of a rope grip query: closest segment point and distance.</summary>
    public readonly struct RopeGrip
    {
        /// <summary>Initializes a grip query result.</summary>
        public RopeGrip(Rope rope, int segmentIndex, float t, Vector2F point, float distance)
        {
            Rope = rope;
            SegmentIndex = segmentIndex;
            T = t;
            Point = point;
            Distance = distance;
        }

        /// <summary>Gets target rope.</summary>
        public Rope Rope { get; }

        /// <summary>Gets segment index.</summary>
        public int SegmentIndex { get; }

        /// <summary>Gets normalized position along segment in [0, 1].</summary>
        public float T { get; }

        /// <summary>Gets world point on segment.</summary>
        public Vector2F Point { get; }

        /// <summary>Gets distance from query point.</summary>
        public float Distance { get; }
    }

    /// <summary>
    ///     Creates and destroys dynamic ropes, binds anchors, queries nearest grip points and
    ///     updates rope diagnostics after each physics step.
    /// </summary>
    public sealed class RopeManager
    {
        /// <summary>
        /// The world
        /// </summary>
        private readonly PhysicsWorld _world;
        /// <summary>
        /// The solver
        /// </summary>
        private readonly ConstraintSolver _solver;
        /// <summary>
        /// The rope
        /// </summary>
        private readonly Dictionary<int, Rope> _byId = new Dictionary<int, Rope>();
        /// <summary>
        /// The next rope id
        /// </summary>
        private int _nextRopeId = 1;

        /// <summary>Initializes rope manager attached to a world and solver.</summary>
        public RopeManager(PhysicsWorld world, ConstraintSolver solver)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _solver = solver ?? throw new ArgumentNullException(nameof(solver));
            world.Ropes = this;
        }

        /// <summary>Gets active and broken ropes.</summary>
        public List<Rope> Ropes { get; } = new List<Rope>();

        /// <summary>Gets or sets whether rope-rope collisions are solved.</summary>
        public bool EnableRopeRopeCollisions { get; set; }

        /// <summary>Gets total rope particle count.</summary>
        public int TotalParticles
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Ropes.Count; i++)
                {
                    count += Ropes[i].ParticleCount;
                }

                return count;
            }
        }

        /// <summary>Gets rope by id, or null.</summary>
        public Rope GetRope(int id)
        {
            return _byId.TryGetValue(id, out Rope rope) ? rope : null;
        }

        /// <summary>Creates a rope between two anchors (either may be null for a free end).</summary>
        public Rope CreateRope(RopeType type, AnchorPoint startAnchor, AnchorPoint endAnchor, float length,
            int segments, RopeVisualStyle style = RopeVisualStyle.Rope, float mass = -1f, float stiffness = -1f,
            float elasticity = -1f, float damping = -1f, float thickness = -1f, string name = "")
        {
            Vector2F startPos = Vec.Zero;
            Vector2F endPos = Vec.Zero;
            bool hasStart = startAnchor != null;
            bool hasEnd = endAnchor != null;
            if (hasStart)
            {
                startPos = startAnchor.GetWorldPosition();
            }

            if (hasEnd)
            {
                endPos = endAnchor.GetWorldPosition();
            }

            return CreateInternal(type, startAnchor, endAnchor, startPos, hasStart, endPos, hasEnd, length, segments,
                style, mass, stiffness, elasticity, damping, thickness, name, null);
        }

        /// <summary>Creates a free rope between two world positions with no anchors.</summary>
        public Rope CreateFreeRope(Vector2F startPos, Vector2F endPos, float length, int segments,
            RopeVisualStyle style = RopeVisualStyle.Rope, float mass = -1f, float stiffness = -1f,
            float elasticity = -1f, float damping = -1f, float thickness = -1f, string name = "")
        {
            return CreateInternal(RopeType.FreeEnds, null, null, startPos, true, endPos, true, length, segments,
                style, mass, stiffness, elasticity, damping, thickness, name, null);
        }

        /// <summary>Creates a hanging rope anchored at the start with a free lower end.</summary>
        public Rope CreateHangingRope(AnchorPoint startAnchor, float length, int segments,
            RopeVisualStyle style = RopeVisualStyle.Rope, float mass = -1f, float stiffness = -1f,
            float elasticity = -1f, float damping = -1f, float thickness = -1f, string name = "")
        {
            if (startAnchor == null)
            {
                return null;
            }

            return CreateInternal(RopeType.Hanging, startAnchor, null, startAnchor.GetWorldPosition(), true,
                Vec.Zero, false, length, segments, style, mass, stiffness, elasticity, damping, thickness, name, null);
        }

        /// <summary>Creates a rope with an explicit free-end position and an anchored body end.</summary>
        public Rope CreateRopeFromPosition(Vector2F freePosition, AnchorPoint endAnchor, float length, int segments,
            RopeType type = RopeType.AttachedObject, RopeVisualStyle style = RopeVisualStyle.Rope, float mass = -1f,
            float stiffness = -1f, float elasticity = -1f, float damping = -1f, float thickness = -1f,
            string name = "")
        {
            if (endAnchor == null)
            {
                return null;
            }

            return CreateInternal(type, null, endAnchor, freePosition, true, endAnchor.GetWorldPosition(), true,
                length, segments, style, mass, stiffness, elasticity, damping, thickness, name, null);
        }

        /// <summary>Creates a rope with an anchored start and an explicit free-end position.</summary>
        public Rope CreateRopeToPosition(AnchorPoint startAnchor, Vector2F freePosition, float length, int segments,
            RopeType type = RopeType.Fixed, RopeVisualStyle style = RopeVisualStyle.Rope, float mass = -1f,
            float stiffness = -1f, float elasticity = -1f, float damping = -1f, float thickness = -1f,
            string name = "")
        {
            if (startAnchor == null)
            {
                return null;
            }

            return CreateInternal(type, startAnchor, null, startAnchor.GetWorldPosition(), true, freePosition, true,
                length, segments, style, mass, stiffness, elasticity, damping, thickness, name, null);
        }

        /// <summary>Creates a rope between two world points using automatically created static anchors.</summary>
        public Rope CreateRopeBetween(Vector2F startPos, Vector2F endPos, float length, int segments,
            RopeType type = RopeType.Fixed, RopeVisualStyle style = RopeVisualStyle.Rope, float mass = -1f,
            float stiffness = -1f, float elasticity = -1f, float damping = -1f, float thickness = -1f,
            string name = "")
        {
            AnchorPoint a = AnchorPoint.CreateStatic(startPos);
            AnchorPoint b = AnchorPoint.CreateStatic(endPos);
            return CreateRope(type, a, b, length, segments, style, mass, stiffness, elasticity, damping, thickness, name);
        }

        /// <summary>Creates a multi-anchor rope pinned at each supplied anchor.</summary>
        public Rope CreateMultiAnchorRope(IReadOnlyList<AnchorPoint> anchors, float length, int segments,
            RopeVisualStyle style = RopeVisualStyle.Rope, float mass = -1f, float stiffness = -1f,
            float elasticity = -1f, float damping = -1f, float thickness = -1f, string name = "")
        {
            if (anchors == null || anchors.Count < 2)
            {
                return null;
            }

            for (int i = 0; i < anchors.Count; i++)
            {
                if (anchors[i] == null)
                {
                    return null;
                }
            }

            segments = Vec.ClampInt(segments, RopeConfig.MinRopeSegments, RopeConfig.MaxRopeSegments);
            StartPositions positions = BuildPolylinePositions(anchors, length, segments, out int[] anchorIndices);
            Rope rope = CreateInternal(RopeType.MultiAnchor, anchors[0], anchors[anchors.Count - 1], positions.Start,
                true, positions.End, true, length, segments, style, mass, stiffness, elasticity, damping, thickness,
                name, positions.Points);
            if (rope == null)
            {
                return null;
            }

            for (int i = 1; i < anchors.Count - 1; i++)
            {
                int particleIndex = anchorIndices[i];
                AddAnchorBinding(rope.Id, particleIndex, anchors[i]);
            }

            return rope;
        }

        /// <summary>Adds an additional anchor pin at a rope particle index.</summary>
        public bool AddAnchorBinding(int ropeId, int particleIndex, AnchorPoint anchor)
        {
            Rope rope = GetRope(ropeId);
            if (rope == null || anchor == null || particleIndex < 0 || particleIndex >= rope.Particles.Count)
            {
                return false;
            }

            return AddAnchorBindingInternal(rope, particleIndex, anchor) != null;
        }

        /// <summary>Removes an anchor binding by binding index.</summary>
        public bool RemoveAnchorBinding(int ropeId, int bindingIndex)
        {
            Rope rope = GetRope(ropeId);
            if (rope == null || bindingIndex < 0 || bindingIndex >= rope.AnchorBindings.Count)
            {
                return false;
            }

            RopeAnchorBinding binding = rope.AnchorBindings[bindingIndex];
            RopeAnchorBinding last = rope.AnchorBindings[rope.AnchorBindings.Count - 1];
            if (binding.PinConstraintId > 0)
            {
                _solver.Remove(binding.PinConstraintId);
                rope.AnchorPins.RemoveAll(p => p.Id == binding.PinConstraintId);
            }

            if (binding.PinnedParticle && binding.Particle != null)
            {
                bool stillPinned = false;
                for (int i = 0; i < rope.AnchorBindings.Count; i++)
                {
                    if (i != bindingIndex && rope.AnchorBindings[i].Particle == binding.Particle &&
                        rope.AnchorBindings[i].PinnedParticle)
                    {
                        stillPinned = true;
                        break;
                    }
                }

                if (!stillPinned)
                {
                    binding.Particle.Pinned = false;
                }
            }

            rope.AnchorBindings.RemoveAt(bindingIndex);
            if (bindingIndex != rope.AnchorBindings.Count)
            {
                rope.AnchorBindings[bindingIndex] = last;
                rope.AnchorBindings.RemoveAt(rope.AnchorBindings.Count - 1);
            }

            for (int i = 0; i < rope.AnchorBindings.Count; i++)
            {
                rope.AnchorBindings[i].BindingIndex = i;
            }

            return true;
        }

        /// <summary>Marks a rope broken/detached, or removes it when requested.</summary>
        public bool BreakRope(int ropeId, bool remove = false)
        {
            Rope rope = GetRope(ropeId);
            if (rope == null)
            {
                return false;
            }

            if (remove)
            {
                return RemoveRope(ropeId);
            }

            rope.MarkBroken();
            return true;
        }

        /// <summary>Removes a rope and all its particles/constraints from the world.</summary>
        public bool RemoveRope(int ropeId)
        {
            Rope rope = GetRope(ropeId);
            if (rope == null)
            {
                return false;
            }

            for (int i = 0; i < rope.Segments.Count; i++)
            {
                _solver.Remove(rope.Segments[i].Constraint.Id);
            }

            for (int i = 0; i < rope.AnchorPins.Count; i++)
            {
                _solver.Remove(rope.AnchorPins[i].Id);
            }

            for (int i = 0; i < rope.Particles.Count; i++)
            {
                rope.Particles[i].Pinned = false;
                _world.RemoveParticle(rope.Particles[i]);
            }

            rope.State = RopeState.Cut;
            rope.Segments.Clear();
            rope.AnchorPins.Clear();
            rope.AnchorBindings.Clear();
            Ropes.Remove(rope);
            _byId.Remove(ropeId);
            return true;
        }

        /// <summary>Removes ropes whose anchors/body became invalid, breaking them by default.</summary>
        public int RemoveInvalid(bool removeBroken = false)
        {
            int count = 0;
            for (int i = Ropes.Count - 1; i >= 0; i--)
            {
                Rope rope = Ropes[i];
                if (rope.State == RopeState.Broken && removeBroken)
                {
                    RemoveRope(rope.Id);
                    count++;
                }
            }

            return count;
        }

        /// <summary>Clears every rope and resets ids.</summary>
        public void Clear()
        {
            for (int i = Ropes.Count - 1; i >= 0; i--)
            {
                RemoveRope(Ropes[i].Id);
            }

            Ropes.Clear();
            _byId.Clear();
            _nextRopeId = 1;
            EnableRopeRopeCollisions = false;
        }

        /// <summary>Handles cleanup when a body is removed from the world.</summary>
        public void OnBodyRemoved(PhysicsBody body)
        {
            if (body == null)
            {
                return;
            }

            for (int i = 0; i < Ropes.Count; i++)
            {
                Rope rope = Ropes[i];
                if (rope.State != RopeState.Active)
                {
                    continue;
                }

                for (int b = 0; b < rope.AnchorBindings.Count; b++)
                {
                    AnchorPoint anchor = rope.AnchorBindings[b].Anchor;
                    if (anchor != null && anchor.Body == body)
                    {
                        anchor.Break();
                        rope.MarkBroken();
                        break;
                    }
                }
            }
        }

        /// <summary>Finds the nearest rope segment point within range.</summary>
        public bool TryFindBestGrip(Vector2F point, float maxDistance, out RopeGrip grip)
        {
            Rope bestRope = null;
            int bestSegment = -1;
            float bestT = 0f;
            Vector2F bestPoint = Vec.Zero;
            float bestDistanceSq = maxDistance * maxDistance;
            for (int r = 0; r < Ropes.Count; r++)
            {
                Rope rope = Ropes[r];
                if (rope.State != RopeState.Active || rope.Particles.Count < 2)
                {
                    continue;
                }

                for (int s = 0; s < rope.Particles.Count - 1; s++)
                {
                    Vector2F a = rope.Particles[s].Position;
                    Vector2F b = rope.Particles[s + 1].Position;
                    Vector2F ab = Vec.Sub(b, a);
                    float lenSq = Vec.LengthSquared(ab);
                    float t = lenSq > 1e-8f ? Vec.Clamp(Vec.Dot(Vec.Sub(point, a), ab) / lenSq, 0f, 1f) : 0f;
                    Vector2F closest = Vec.Add(a, Vec.Mul(ab, t));
                    float distSq = Vec.DistanceSquared(point, closest);
                    if (distSq <= bestDistanceSq)
                    {
                        bestDistanceSq = distSq;
                        bestRope = rope;
                        bestSegment = s;
                        bestT = t;
                        bestPoint = closest;
                    }
                }
            }

            if (bestRope == null)
            {
                grip = default;
                return false;
            }

            grip = new RopeGrip(bestRope, bestSegment, bestT, bestPoint, (float) Math.Sqrt(bestDistanceSq));
            return true;
        }

        /// <summary>Gets interpolated point on a rope segment.</summary>
        public static Vector2F GetGripPoint(Rope rope, int segmentIndex, float t)
        {
            if (rope == null || segmentIndex < 0 || segmentIndex >= rope.Particles.Count - 1)
            {
                return Vec.Zero;
            }

            return Vec.Lerp(rope.Particles[segmentIndex].Position, rope.Particles[segmentIndex + 1].Position,
                Vec.Clamp(t, 0f, 1f));
        }

        /// <summary>Called by the physics world after each fixed step.</summary>
        public void AfterPhysicsStep(float dt)
        {
            for (int i = 0; i < Ropes.Count; i++)
            {
                Rope rope = Ropes[i];
                rope.MeasureDiagnostics();
                if (rope.State != RopeState.Active)
                {
                    continue;
                }

                for (int b = 0; b < rope.AnchorBindings.Count; b++)
                {
                    RopeAnchorBinding binding = rope.AnchorBindings[b];
                    AnchorPoint anchor = binding.Anchor;
                    if (anchor == null)
                    {
                        continue;
                    }

                    anchor.Refresh();
                    if (anchor.IsBroken)
                    {
                        rope.MarkBroken();
                        break;
                    }

                    if (anchor.Kind == AnchorKind.Destructible && rope.Tension > anchor.TensionLimit)
                    {
                        anchor.Break();
                        rope.MarkBroken();
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Adds the anchor binding internal using the specified rope
        /// </summary>
        /// <param name="rope">The rope</param>
        /// <param name="particleIndex">The particle index</param>
        /// <param name="anchor">The anchor</param>
        /// <returns>The binding</returns>
        private RopeAnchorBinding AddAnchorBindingInternal(Rope rope, int particleIndex, AnchorPoint anchor)
        {
            PhysicsParticle particle = rope.Particles[particleIndex];
            PhysicsEndpoint particleEndpoint = PhysicsEndpoint.ForParticle(particle, "rope" + rope.Id + ":" + particleIndex);
            PinConstraint pin = new PinConstraint(particleEndpoint, anchor.Endpoint, 1f)
            {
                Label = "anchor " + rope.Id + ":" + particleIndex
            };
            int pinId = _solver.Add(pin);
            if (pinId <= 0)
            {
                return null;
            }

            bool pinnedParticle = anchor.IsStaticAnchor;
            if (pinnedParticle)
            {
                particle.Pinned = true;
            }

            if (particle is RopeParticle rp)
            {
                rp.Anchored = pinnedParticle || rp.Anchored;
            }

            RopeAnchorBinding binding = new RopeAnchorBinding
            {
                BindingIndex = rope.AnchorBindings.Count,
                Particle = particle,
                ParticleIndex = particleIndex,
                Anchor = anchor,
                PinConstraintId = pinId,
                PinnedParticle = pinnedParticle
            };
            rope.AnchorBindings.Add(binding);
            rope.AnchorPins.Add(pin);
            return binding;
        }

        /// <summary>
        /// Creates the internal using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="startAnchor">The start anchor</param>
        /// <param name="endAnchor">The end anchor</param>
        /// <param name="startPos">The start pos</param>
        /// <param name="hasStart">The has start</param>
        /// <param name="endPos">The end pos</param>
        /// <param name="hasEnd">The has end</param>
        /// <param name="length">The length</param>
        /// <param name="segments">The segments</param>
        /// <param name="style">The style</param>
        /// <param name="mass">The mass</param>
        /// <param name="stiffness">The stiffness</param>
        /// <param name="elasticity">The elasticity</param>
        /// <param name="damping">The damping</param>
        /// <param name="thickness">The thickness</param>
        /// <param name="name">The name</param>
        /// <param name="customPoints">The custom points</param>
        /// <returns>The rope</returns>
        private Rope CreateInternal(RopeType type, AnchorPoint startAnchor, AnchorPoint endAnchor, Vector2F startPos,
            bool hasStart, Vector2F endPos, bool hasEnd, float length, int segments, RopeVisualStyle style,
            float mass, float stiffness, float elasticity, float damping, float thickness, string name,
            List<Vector2F> customPoints)
        {
            if (Ropes.Count >= 256)
            {
                return null;
            }

            length = Vec.Clamp(length, RopeConfig.MinRopeLength, RopeConfig.MaxRopeLength);
            segments = Vec.ClampInt(segments, RopeConfig.MinRopeSegments, RopeConfig.MaxRopeSegments);
            ApplyDefaults(type, ref mass, ref stiffness, ref elasticity, ref damping, ref thickness);

            List<Vector2F> points = customPoints ?? BuildInitialPoints(startPos, hasStart, endPos, hasEnd, length,
                segments, type);
            if (points == null || points.Count != segments + 1)
            {
                return null;
            }

            float initialRadius = Math.Max(1.2f, thickness * 0.48f);
            if (customPoints == null && _world.Colliders.Count > 0)
            {
                ProjectInitialPoints(points, initialRadius, length / segments);
            }

            int id = _nextRopeId++;
            Rope rope = new Rope(id, type, length, segments, mass, stiffness, elasticity, damping, thickness)
            {
                Name = name ?? string.Empty,
                VisualStyle = style,
                StartAnchor = startAnchor,
                EndAnchor = endAnchor
            };

            float particleMass = Math.Max(RopeConfig.MinMass, rope.Mass / (segments + 1));
            float radius = Math.Max(1.2f, rope.Thickness * 0.48f);
            for (int i = 0; i <= segments; i++)
            {
                Vector2F pos = Vec.Safe(points[i], Vec.Zero);
                RopeParticle p = _world.AddRopeParticle(pos, particleMass, id, i, radius);
                if (p == null)
                {
                    // Capacity reached: roll back partial construction.
                    for (int k = 0; k < rope.Particles.Count; k++)
                    {
                        _world.RemoveParticle(rope.Particles[k]);
                    }

                    return null;
                }

                if (i > 0)
                {
                    p.PreviousPosition = points[i];
                }

                rope.Particles.Add(p);
            }

            float segmentLength = length / segments;
            for (int i = 0; i < segments; i++)
            {
                PhysicsEndpoint a = PhysicsEndpoint.ForParticle(rope.Particles[i], "r" + id + ":" + i);
                PhysicsEndpoint b = PhysicsEndpoint.ForParticle(rope.Particles[i + 1], "r" + id + ":" + (i + 1));
                DistanceConstraint constraint = new DistanceConstraint(a, b, segmentLength, rope.EffectiveStiffness)
                {
                    IsRopeSegment = true,
                    RopeId = id,
                    Label = "rope" + id + " seg" + i
                };
                _solver.Add(constraint);
                rope.Segments.Add(new RopeSegment(i, rope.Particles[i], rope.Particles[i + 1], constraint));
                if (rope.Particles[i] is RopeParticle rpa)
                {
                    rpa.SegmentB = i;
                }

                if (rope.Particles[i + 1] is RopeParticle rpb)
                {
                    rpb.SegmentA = i;
                }
            }

            rope.RefreshConstraints();
            Ropes.Add(rope);
            _byId[id] = rope;

            if (startAnchor != null)
            {
                AddAnchorBindingInternal(rope, 0, startAnchor);
            }

            if (endAnchor != null && segments > 0)
            {
                AddAnchorBindingInternal(rope, rope.Particles.Count - 1, endAnchor);
            }

            rope.MeasureDiagnostics();
            return rope;
        }

        /// <summary>
        /// Applies the defaults using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="mass">The mass</param>
        /// <param name="stiffness">The stiffness</param>
        /// <param name="elasticity">The elasticity</param>
        /// <param name="damping">The damping</param>
        /// <param name="thickness">The thickness</param>
        private static void ApplyDefaults(RopeType type, ref float mass, ref float stiffness, ref float elasticity,
            ref float damping, ref float thickness)
        {
            bool stiffnessSet = stiffness >= 0f;
            bool elasticitySet = elasticity >= 0f;
            if (mass < 0f)
            {
                mass = RopeConfig.DefaultRopeMass;
            }

            if (!stiffnessSet)
            {
                stiffness = RopeConfig.DefaultRopeStiffness;
            }

            if (!elasticitySet)
            {
                elasticity = RopeConfig.DefaultRopeElasticity;
            }

            if (damping < 0f)
            {
                damping = RopeConfig.DefaultRopeDamping;
            }

            if (thickness < 0f)
            {
                thickness = RopeConfig.DefaultRopeThickness;
            }

            if (type == RopeType.Elastic)
            {
                if (!elasticitySet)
                {
                    elasticity = 0.75f;
                }

                if (!stiffnessSet)
                {
                    stiffness = 0.58f;
                }
            }
            else if (type == RopeType.Rigid)
            {
                elasticity = 0f;
                stiffness = 1f;
            }
        }

        /// <summary>
        /// Projects the initial points using the specified points
        /// </summary>
        /// <param name="points">The points</param>
        /// <param name="radius">The radius</param>
        /// <param name="spacing">The spacing</param>
        private void ProjectInitialPoints(List<Vector2F> points, float radius, float spacing)
        {
            float margin = radius + 0.05f;
            for (int i = 1; i < points.Count; i++)
            {
                Vector2F previous = points[i - 1];
                Vector2F point = points[i];
                for (int pass = 0; pass < 4; pass++)
                {
                    bool moved = false;
                    for (int c = 0; c < _world.Colliders.Count; c++)
                    {
                        StaticCollider collider = _world.Colliders[c];
                        if (!collider.Enabled)
                        {
                            continue;
                        }

                        Aabb expanded = collider.Bounds.Expand(margin);
                        if (!TrySegmentExpandedEntry(previous, point, expanded, out Vector2F entry))
                        {
                            continue;
                        }

                        // Keep the rope outside the obstacle, laying slack along the surface it landed on
                        // instead of spawning particles inside or beyond the collider.
                        Vector2F resolved = entry;
                        if (previous.Y <= expanded.MinY + 0.01f && previous.X >= expanded.MinX - spacing &&
                            previous.X <= expanded.MaxX + spacing)
                        {
                            if (previous.Y >= expanded.MinY - 0.5f)
                            {
                                float direction = previous.X <= (expanded.MinX + expanded.MaxX) * 0.5f ? 1f : -1f;
                                float nextX = previous.X + direction * spacing;
                                if (nextX > expanded.MaxX - 0.05f || nextX < expanded.MinX + 0.05f)
                                {
                                    direction = -direction;
                                    nextX = previous.X + direction * spacing;
                                }

                                resolved = new Vector2F(nextX, expanded.MinY);
                            }
                            else
                            {
                                resolved = new Vector2F(Math.Max(expanded.MinX, Math.Min(expanded.MaxX, entry.X)),
                                    expanded.MinY);
                            }
                        }
                        else if (previous.Y >= expanded.MaxY - 0.01f && previous.X >= expanded.MinX - spacing &&
                                 previous.X <= expanded.MaxX + spacing)
                        {
                            if (previous.Y <= expanded.MaxY + 0.5f)
                            {
                                float direction = previous.X <= (expanded.MinX + expanded.MaxX) * 0.5f ? 1f : -1f;
                                float nextX = previous.X + direction * spacing;
                                if (nextX > expanded.MaxX - 0.05f || nextX < expanded.MinX + 0.05f)
                                {
                                    direction = -direction;
                                    nextX = previous.X + direction * spacing;
                                }

                                resolved = new Vector2F(nextX, expanded.MaxY);
                            }
                            else
                            {
                                resolved = new Vector2F(Math.Max(expanded.MinX, Math.Min(expanded.MaxX, entry.X)),
                                    expanded.MaxY);
                            }
                        }
                        else if (previous.X <= expanded.MinX + 0.01f && previous.Y >= expanded.MinY - spacing &&
                                 previous.Y <= expanded.MaxY + spacing)
                        {
                            if (previous.X >= expanded.MinX - 0.5f)
                            {
                                float direction = previous.Y <= (expanded.MinY + expanded.MaxY) * 0.5f ? 1f : -1f;
                                float nextY = previous.Y + direction * spacing;
                                resolved = new Vector2F(expanded.MinX, nextY);
                            }
                            else
                            {
                                resolved = new Vector2F(expanded.MinX,
                                    Math.Max(expanded.MinY, Math.Min(expanded.MaxY, entry.Y)));
                            }
                        }
                        else if (previous.X >= expanded.MaxX - 0.01f && previous.Y >= expanded.MinY - spacing &&
                                 previous.Y <= expanded.MaxY + spacing)
                        {
                            if (previous.X <= expanded.MaxX + 0.5f)
                            {
                                float direction = previous.Y <= (expanded.MinY + expanded.MaxY) * 0.5f ? 1f : -1f;
                                float nextY = previous.Y + direction * spacing;
                                resolved = new Vector2F(expanded.MaxX, nextY);
                            }
                            else
                            {
                                resolved = new Vector2F(expanded.MaxX,
                                    Math.Max(expanded.MinY, Math.Min(expanded.MaxY, entry.Y)));
                            }
                        }
                        else if (expanded.Contains(point))
                        {
                            Vector2F top = new Vector2F(Math.Max(expanded.MinX, Math.Min(expanded.MaxX, point.X)), expanded.MinY);
                            Vector2F bottom = new Vector2F(Math.Max(expanded.MinX, Math.Min(expanded.MaxX, point.X)), expanded.MaxY);
                            Vector2F left = new Vector2F(expanded.MinX, Math.Max(expanded.MinY, Math.Min(expanded.MaxY, point.Y)));
                            Vector2F right = new Vector2F(expanded.MaxX, Math.Max(expanded.MinY, Math.Min(expanded.MaxY, point.Y)));
                            float best = Vec.DistanceSquared(top, previous);
                            resolved = top;
                            float d = Vec.DistanceSquared(bottom, previous);
                            if (d < best) { best = d; resolved = bottom; }
                            d = Vec.DistanceSquared(left, previous);
                            if (d < best) { best = d; resolved = left; }
                            d = Vec.DistanceSquared(right, previous);
                            if (d < best) { resolved = right; }
                        }

                        if (Vec.DistanceSquared(resolved, point) > 1e-8f)
                        {
                            point = resolved;
                            moved = true;
                        }
                    }

                    if (!moved)
                    {
                        break;
                    }
                }

                points[i] = point;
            }
        }

        /// <summary>
        /// Tries the segment expanded entry using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="box">The box</param>
        /// <param name="entry">The entry</param>
        /// <returns>The bool</returns>
        private static bool TrySegmentExpandedEntry(Vector2F a, Vector2F b, Aabb box, out Vector2F entry)
        {
            entry = a;
            if (box.Contains(a) && box.Contains(b))
            {
                return box.Contains(b);
            }

            if (box.Contains(b) || box.Contains(a))
            {
                entry = a;
                return true;
            }

            Vector2F d = Vec.Sub(b, a);
            float tMin = 0f;
            float tMax = 1f;
            if (!ClipAxis(a.X, d.X, box.MinX, box.MaxX, ref tMin, ref tMax) ||
                !ClipAxis(a.Y, d.Y, box.MinY, box.MaxY, ref tMin, ref tMax) || tMin > tMax)
            {
                return false;
            }

            entry = Vec.Add(a, Vec.Mul(d, tMin));
            return true;
        }

        /// <summary>
        /// Clips the axis using the specified start
        /// </summary>
        /// <param name="start">The start</param>
        /// <param name="delta">The delta</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="tMin">The min</param>
        /// <param name="tMax">The max</param>
        /// <returns>The bool</returns>
        private static bool ClipAxis(float start, float delta, float min, float max, ref float tMin, ref float tMax)
        {
            if (Math.Abs(delta) < 1e-8f)
            {
                return start >= min && start <= max;
            }

            float t1 = (min - start) / delta;
            float t2 = (max - start) / delta;
            if (t1 > t2)
            {
                float tmp = t1;
                t1 = t2;
                t2 = tmp;
            }

            if (t1 > tMin) tMin = t1;
            if (t2 < tMax) tMax = t2;
            return tMin <= tMax;
        }

        /// <summary>
        /// Builds the initial points using the specified start pos
        /// </summary>
        /// <param name="startPos">The start pos</param>
        /// <param name="hasStart">The has start</param>
        /// <param name="endPos">The end pos</param>
        /// <param name="hasEnd">The has end</param>
        /// <param name="length">The length</param>
        /// <param name="segments">The segments</param>
        /// <param name="type">The type</param>
        /// <returns>The points</returns>
        private static List<Vector2F> BuildInitialPoints(Vector2F startPos, bool hasStart, Vector2F endPos,
            bool hasEnd, float length, int segments, RopeType type)
        {
            List<Vector2F> points = new List<Vector2F>(segments + 1);
            if (!hasStart && !hasEnd)
            {
                return null;
            }

            if (hasStart && !hasEnd)
            {
                float seg = length / segments;
                for (int i = 0; i <= segments; i++)
                {
                    points.Add(Vec.Add(startPos, new Vector2F(0f, seg * i)));
                }

                return points;
            }

            if (!hasStart && hasEnd)
            {
                float seg = length / segments;
                for (int i = 0; i <= segments; i++)
                {
                    points.Add(Vec.Add(endPos, new Vector2F(0f, -seg * (segments - i))));
                }

                return points;
            }

            Vector2F delta = Vec.Sub(endPos, startPos);
            float distance = Vec.Length(delta);
            if (distance < 1e-3f)
            {
                delta = new Vector2F(length, 0f);
                distance = length;
            }

            float sag = 0f;
            if (length > distance)
            {
                float halfL = length * 0.5f;
                float halfD = distance * 0.5f;
                sag = (float) Math.Sqrt(Math.Max(0f, halfL * halfL - halfD * halfD));
                sag = Math.Min(sag, length * 0.45f);
            }

            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float) segments;
                Vector2F p = Vec.Lerp(startPos, endPos, t);
                if (sag > 0.001f)
                {
                    p = Vec.Add(p, new Vector2F(0f, 4f * sag * t * (1f - t)));
                }

                points.Add(p);
            }

            return points;
        }

        /// <summary>
        /// The start positions
        /// </summary>
        private readonly struct StartPositions
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="StartPositions"/> class
            /// </summary>
            /// <param name="start">The start</param>
            /// <param name="end">The end</param>
            /// <param name="points">The points</param>
            public StartPositions(Vector2F start, Vector2F end, List<Vector2F> points)
            {
                Start = start;
                End = end;
                Points = points;
            }

            /// <summary>
            /// Gets the value of the start
            /// </summary>
            public Vector2F Start { get; }
            /// <summary>
            /// Gets the value of the end
            /// </summary>
            public Vector2F End { get; }
            /// <summary>
            /// Gets the value of the points
            /// </summary>
            public List<Vector2F> Points { get; }
        }

        /// <summary>
        /// Builds the polyline positions using the specified anchors
        /// </summary>
        /// <param name="anchors">The anchors</param>
        /// <param name="length">The length</param>
        /// <param name="segments">The segments</param>
        /// <param name="anchorIndices">The anchor indices</param>
        /// <returns>The start positions</returns>
        private static StartPositions BuildPolylinePositions(IReadOnlyList<AnchorPoint> anchors, float length,
            int segments, out int[] anchorIndices)
        {
            Vector2F[] anchorPositions = new Vector2F[anchors.Count];
            for (int i = 0; i < anchors.Count; i++)
            {
                anchorPositions[i] = anchors[i].GetWorldPosition();
            }

            anchorIndices = new int[anchors.Count];
            anchorIndices[0] = 0;
            anchorIndices[anchors.Count - 1] = segments;
            for (int i = 1; i < anchors.Count - 1; i++)
            {
                float f = i / (float) (anchors.Count - 1);
                anchorIndices[i] = Vec.ClampInt((int) Math.Round(f * segments), 1, segments - 1);
            }

            for (int i = 1; i < anchors.Count - 1; i++)
            {
                if (anchorIndices[i] <= anchorIndices[i - 1])
                {
                    anchorIndices[i] = anchorIndices[i - 1] + 1;
                }
            }

            anchorIndices[anchors.Count - 1] = segments;
            for (int i = anchors.Count - 2; i >= 0; i--)
            {
                if (anchorIndices[i] >= segments)
                {
                    anchorIndices[i] = Math.Max(0, segments - 1);
                }
            }

            Vector2F[] positions = new Vector2F[segments + 1];
            int anchorCursor = 0;
            for (int i = 0; i <= segments; i++)
            {
                while (anchorCursor < anchors.Count - 2 && i > anchorIndices[anchorCursor + 1])
                {
                    anchorCursor++;
                }

                int startIndex = anchorIndices[anchorCursor];
                int endIndex = anchorIndices[anchorCursor + 1];
                float local = endIndex > startIndex ? (i - startIndex) / (float) (endIndex - startIndex) : 0f;
                local = Vec.Clamp(local, 0f, 1f);
                positions[i] = Vec.Lerp(anchorPositions[anchorCursor], anchorPositions[anchorCursor + 1], local);
            }

            List<Vector2F> list = new List<Vector2F>(positions);
            return new StartPositions(positions[0], positions[segments], list);
        }
    }
}
