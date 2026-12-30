// --------------------------------------------------------------------------
//  File:Rope.cs
//  Alis: ROPEBOUND - Physics Adventure - dynamic rope model and metadata
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Binding between a rope particle and an anchor point.</summary>
    public sealed class RopeAnchorBinding
    {
        /// <summary>Gets or sets anchor binding index within the rope.</summary>
        public int BindingIndex { get; set; }

        /// <summary>Gets or sets bound rope particle.</summary>
        public PhysicsParticle Particle { get; set; }

        /// <summary>Gets or sets rope particle index.</summary>
        public int ParticleIndex { get; set; }

        /// <summary>Gets or sets anchor point.</summary>
        public AnchorPoint Anchor { get; set; }

        /// <summary>Gets or sets pin constraint id in solver.</summary>
        public int PinConstraintId { get; set; }

        /// <summary>Gets or sets whether particle was pinned as a fixed world endpoint.</summary>
        public bool PinnedParticle { get; set; }
    }

    /// <summary>
    ///     Dynamic rope made of Verlet particles and distance constraints. Supports configurable
    ///     length, mass, stiffness, elasticity, damping, segment count, visual style, collisions
    ///     and multiple anchor bindings. Instances are created/removed through <see cref="RopeManager" />.
    /// </summary>
    public sealed class Rope
    {
        /// <summary>
        /// The total length
        /// </summary>
        private float _totalLength;
        /// <summary>
        /// The mass
        /// </summary>
        private float _mass;
        /// <summary>
        /// The stiffness
        /// </summary>
        private float _stiffness;
        /// <summary>
        /// The elasticity
        /// </summary>
        private float _elasticity;
        /// <summary>
        /// The damping
        /// </summary>
        private float _damping;
        /// <summary>
        /// The thickness
        /// </summary>
        private float _thickness;

        /// <summary>
        /// Initializes a new instance of the <see cref="Rope"/> class
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="type">The type</param>
        /// <param name="length">The length</param>
        /// <param name="segmentCount">The segment count</param>
        /// <param name="mass">The mass</param>
        /// <param name="stiffness">The stiffness</param>
        /// <param name="elasticity">The elasticity</param>
        /// <param name="damping">The damping</param>
        /// <param name="thickness">The thickness</param>
        internal Rope(int id, RopeType type, float length, int segmentCount, float mass, float stiffness,
            float elasticity, float damping, float thickness)
        {
            Id = id;
            Type = type;
            _totalLength = Math.Max(RopeConfig.MinRopeLength, length);
            _mass = Vec.Clamp(mass, RopeConfig.MinMass, 30f);
            _stiffness = Vec.Clamp(stiffness, RopeConfig.MinParameter, RopeConfig.MaxParameter);
            _elasticity = Vec.Clamp(elasticity, RopeConfig.MinParameter, 0.95f);
            _damping = Vec.Clamp(damping, RopeConfig.MinParameter, RopeConfig.MaxParameter);
            _thickness = Vec.Clamp(thickness, 1.5f, 8f);
            Particles = new List<PhysicsParticle>(segmentCount + 1);
            Segments = new List<RopeSegment>(segmentCount);
            AnchorPins = new List<PinConstraint>();
            AnchorBindings = new List<RopeAnchorBinding>();
        }

        /// <summary>Gets stable rope id.</summary>
        public int Id { get; }

        /// <summary>Gets or sets display name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets rope behaviour category.</summary>
        public RopeType Type { get; set; }

        /// <summary>Gets or sets runtime state.</summary>
        public RopeState State { get; internal set; } = RopeState.Active;

        /// <summary>Gets or sets visual style.</summary>
        public RopeVisualStyle VisualStyle { get; set; } = RopeVisualStyle.Rope;

        /// <summary>Gets or sets nominal total length (sum of rest segment lengths).</summary>
        public float TotalLength
        {
            get => _totalLength;
            set
            {
                _totalLength = Vec.Clamp(value, RopeConfig.MinRopeLength, RopeConfig.MaxRopeLength);
                RefreshRestLengths();
            }
        }

        /// <summary>Gets nominal segment count.</summary>
        public int SegmentCount => Math.Max(1, Particles.Count - 1);

        /// <summary>Gets nominal segment rest length.</summary>
        public float SegmentLength => Segments.Count > 0 ? _totalLength / Segments.Count : _totalLength;

        /// <summary>Gets rope particle count.</summary>
        public int ParticleCount => Particles.Count;

        /// <summary>Gets or sets total rope mass.</summary>
        public float Mass
        {
            get => _mass;
            set
            {
                _mass = Vec.Clamp(value, RopeConfig.MinMass, 30f);
                ApplyMass();
            }
        }

        /// <summary>Gets or sets stiffness in [0, 1].</summary>
        public float Stiffness
        {
            get => _stiffness;
            set
            {
                _stiffness = Vec.Clamp(value, RopeConfig.MinParameter, RopeConfig.MaxParameter);
                RefreshStiffness();
            }
        }

        /// <summary>Gets or sets elasticity in [0, 0.95].</summary>
        public float Elasticity
        {
            get => _elasticity;
            set
            {
                _elasticity = Vec.Clamp(value, RopeConfig.MinParameter, 0.95f);
                RefreshStiffness();
            }
        }

        /// <summary>Gets or sets particle damping per second.</summary>
        public float Damping
        {
            get => _damping;
            set
            {
                _damping = Vec.Clamp(value, RopeConfig.MinParameter, RopeConfig.MaxParameter);
                ApplyDamping();
            }
        }

        /// <summary>Gets or sets rendered rope thickness in pixels.</summary>
        public float Thickness
        {
            get => _thickness;
            set
            {
                _thickness = Vec.Clamp(value, 1.5f, 8f);
                ApplyCollisionRadius();
            }
        }

        /// <summary>Gets or sets whether rope particles collide with static level geometry.</summary>
        public bool CollidesWithWorld { get; set; } = true;

        /// <summary>Gets or sets whether rope particles collide with dynamic bodies.</summary>
        public bool CollidesWithBodies { get; set; } = true;

        /// <summary>Gets or sets whether rope particles collide with other ropes.</summary>
        public bool CollidesWithRopes { get; set; }

        /// <summary>Gets or sets segment sub-samples used for rope collisions.</summary>
        public int CollisionPrecision { get; set; } = RopeConfig.DefaultCollisionPrecision;

        /// <summary>Gets rope particles in order.</summary>
        public List<PhysicsParticle> Particles { get; }

        /// <summary>Gets rope segments in order.</summary>
        public List<RopeSegment> Segments { get; }

        /// <summary>Gets anchor pin constraints.</summary>
        public List<PinConstraint> AnchorPins { get; }

        /// <summary>Gets anchor bindings.</summary>
        public List<RopeAnchorBinding> AnchorBindings { get; }

        /// <summary>Gets start anchor, or null for a free end.</summary>
        public AnchorPoint StartAnchor { get; internal set; }

        /// <summary>Gets end anchor, or null for a free end.</summary>
        public AnchorPoint EndAnchor { get; internal set; }

        /// <summary>Gets nominal length.</summary>
        public float Length => _totalLength;

        /// <summary>Gets current sum of segment lengths.</summary>
        public float CurrentLength
        {
            get
            {
                float sum = 0f;
                for (int i = 0; i < Segments.Count; i++)
                {
                    sum += Vec.Distance(Segments[i].A.Position, Segments[i].B.Position);
                }

                return sum;
            }
        }

        /// <summary>Gets current length / nominal length ratio.</summary>
        public float StretchRatio => _totalLength > 1e-5f ? CurrentLength / _totalLength : 1f;

        /// <summary>Gets maximum absolute segment length error.</summary>
        public float MaxSegmentError
        {
            get
            {
                float max = 0f;
                for (int i = 0; i < Segments.Count; i++)
                {
                    float err = Math.Abs(Segments[i].Error);
                    if (err > max)
                    {
                        max = err;
                    }
                }

                return max;
            }
        }

        /// <summary>Gets average absolute segment error.</summary>
        public float AverageSegmentError
        {
            get
            {
                if (Segments.Count == 0)
                {
                    return 0f;
                }

                float sum = 0f;
                for (int i = 0; i < Segments.Count; i++)
                {
                    sum += Math.Abs(Segments[i].Error);
                }

                return sum / Segments.Count;
            }
        }

        /// <summary>Gets tension proxy measured in the last step (debug/gameplay).</summary>
        public float Tension { get; internal set; }

        /// <summary>Gets whether the rope is pulled taut.</summary>
        public bool IsTaut { get; internal set; }

        /// <summary>Gets effective positional stiffness after elasticity softening.</summary>
        public float EffectiveStiffness
        {
            get
            {
                float value = _stiffness * (1f - _elasticity * 0.65f);
                return Vec.Clamp(value, 0f, 1f);
            }
        }

        /// <summary>Gets segment direction and position for a segment index.</summary>
        public RopeSegment GetSegment(int index)
        {
            return index >= 0 && index < Segments.Count ? Segments[index] : null;
        }

        /// <summary>Refreshes rest lengths, stiffness, damping, mass and radius after edits.</summary>
        public void RefreshConstraints()
        {
            RefreshRestLengths();
            RefreshStiffness();
            ApplyMass();
            ApplyDamping();
            ApplyCollisionRadius();
        }

        /// <summary>Marks this rope broken and detaches anchor pins while keeping its chain alive.</summary>
        public void MarkBroken()
        {
            if (State != RopeState.Active)
            {
                return;
            }

            State = RopeState.Broken;
            for (int i = 0; i < AnchorPins.Count; i++)
            {
                AnchorPins[i].Enabled = false;
            }

            for (int i = 0; i < AnchorBindings.Count; i++)
            {
                RopeAnchorBinding binding = AnchorBindings[i];
                if (binding.PinnedParticle && binding.Particle != null)
                {
                    binding.Particle.Pinned = false;
                }
            }
        }

        /// <summary>Updates derived tension/length diagnostics.</summary>
        internal void MeasureDiagnostics()
        {
            float maxError = 0f;
            for (int i = 0; i < Segments.Count; i++)
            {
                float err = Math.Abs(Segments[i].Error);
                if (err > maxError)
                {
                    maxError = err;
                }
            }

            Tension = maxError * 140f;
            float ratio = StretchRatio;
            if (Particles.Count >= 2)
            {
                float endDistance = Vec.Distance(Particles[0].Position, Particles[Particles.Count - 1].Position);
                IsTaut = maxError > 0.12f || endDistance > _totalLength * 0.96f;
            }
            else
            {
                IsTaut = false;
            }

            _ = ratio;
        }

        /// <summary>
        /// Refreshes the rest lengths
        /// </summary>
        private void RefreshRestLengths()
        {
            if (Segments.Count == 0)
            {
                return;
            }

            float segment = _totalLength / Segments.Count;
            for (int i = 0; i < Segments.Count; i++)
            {
                Segments[i].Constraint.RestLength = segment;
            }
        }

        /// <summary>
        /// Refreshes the stiffness
        /// </summary>
        private void RefreshStiffness()
        {
            float effective = EffectiveStiffness;
            for (int i = 0; i < Segments.Count; i++)
            {
                Segments[i].Constraint.Stiffness = effective;
            }
        }

        /// <summary>
        /// Applies the mass
        /// </summary>
        private void ApplyMass()
        {
            if (Particles.Count == 0)
            {
                return;
            }

            float particleMass = Math.Max(RopeConfig.MinMass, _mass / Particles.Count);
            for (int i = 0; i < Particles.Count; i++)
            {
                Particles[i].SetMass(particleMass);
            }
        }

        /// <summary>
        /// Applies the damping
        /// </summary>
        private void ApplyDamping()
        {
            for (int i = 0; i < Particles.Count; i++)
            {
                Particles[i].Damping = _damping;
            }
        }

        /// <summary>
        /// Applies the collision radius
        /// </summary>
        private void ApplyCollisionRadius()
        {
            float radius = Math.Max(1.2f, _thickness * 0.48f);
            for (int i = 0; i < Particles.Count; i++)
            {
                Particles[i].CollisionRadius = radius;
            }
        }
    }
}
