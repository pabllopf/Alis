// --------------------------------------------------------------------------
//  File:Bridge.cs
//  Alis: ROPEBOUND - Physics Adventure - deforming suspended plank bridge
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Suspended bridge made of dynamic plank bodies linked by distance and angular
    ///     constraints. It deforms, oscillates and transmits weight physically; the player and
    ///     bodies can walk/rest on the planks through normal body collisions.
    /// </summary>
    public sealed class Bridge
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
        /// The physics constraint
        /// </summary>
        private readonly List<IPhysicsConstraint> _constraints = new List<IPhysicsConstraint>();

        /// <summary>
        /// Initializes a new instance of the <see cref="Bridge"/> class
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="world">The world</param>
        /// <param name="solver">The solver</param>
        /// <param name="leftAnchor">The left anchor</param>
        /// <param name="rightAnchor">The right anchor</param>
        /// <param name="name">The name</param>
        private Bridge(int id, PhysicsWorld world, ConstraintSolver solver, AnchorPoint leftAnchor,
            AnchorPoint rightAnchor, string name)
        {
            Id = id;
            _world = world;
            _solver = solver;
            LeftAnchor = leftAnchor;
            RightAnchor = rightAnchor;
            Name = name ?? "BRIDGE";
        }

        /// <summary>Gets stable bridge id.</summary>
        public int Id { get; }

        /// <summary>Gets or sets display name.</summary>
        public string Name { get; set; }

        /// <summary>Gets left anchor.</summary>
        public AnchorPoint LeftAnchor { get; private set; }

        /// <summary>Gets right anchor.</summary>
        public AnchorPoint RightAnchor { get; private set; }

        /// <summary>Gets plank bodies from left to right.</summary>
        public List<PhysicsBody> Planks { get; } = new List<PhysicsBody>();

        /// <summary>Gets all constraints belonging to the bridge.</summary>
        public IReadOnlyList<IPhysicsConstraint> Constraints => _constraints;

        /// <summary>Gets nominal bridge length between anchors.</summary>
        public float Length { get; private set; }

        /// <summary>Gets configured segment count.</summary>
        public int SegmentCount { get; private set; }

        /// <summary>Gets configured stiffness in [0, 1].</summary>
        public float Stiffness { get; private set; }

        /// <summary>Gets configured damping.</summary>
        public float Damping { get; private set; }

        /// <summary>Gets configured maximum supported weight.</summary>
        public float MaxWeight { get; private set; }

        /// <summary>Gets initial center Y coordinate (straight line at creation).</summary>
        public float InitialCenterY { get; private set; }

        /// <summary>Gets current center plank Y coordinate.</summary>
        public float CenterY => Planks.Count > 0 ? Planks[Planks.Count / 2].Position.Y : InitialCenterY;

        /// <summary>Gets center downward deflection in pixels.</summary>
        public float CenterDeflection => CenterY - InitialCenterY;

        /// <summary>Gets maximum plank downward offset from initial center line.</summary>
        public float MaxDeflection
        {
            get
            {
                float max = 0f;
                for (int i = 0; i < Planks.Count; i++)
                {
                    float d = Planks[i].Position.Y - InitialCenterY;
                    if (d > max)
                    {
                        max = d;
                    }
                }

                return max;
            }
        }

        /// <summary>Creates a bridge between two anchors.</summary>
        public static Bridge Create(PhysicsWorld world, ConstraintSolver solver, int id, AnchorPoint leftAnchor,
            AnchorPoint rightAnchor, int segments, float plankThickness = 5f, float plankMass = 0.32f,
            float stiffness = 0.9f, float damping = 0.35f, float maxWeight = 120f, string name = "BRIDGE")
        {
            if (world == null || solver == null || leftAnchor == null || rightAnchor == null)
            {
                return null;
            }

            segments = Vec.ClampInt(segments, 3, 32);
            Vector2F leftPos = leftAnchor.GetWorldPosition();
            Vector2F rightPos = rightAnchor.GetWorldPosition();
            float length = Vec.Distance(leftPos, rightPos);
            if (length < 12f)
            {
                return null;
            }

            Bridge bridge = new Bridge(id, world, solver, leftAnchor, rightAnchor, name)
            {
                Length = length,
                SegmentCount = segments,
                Stiffness = Vec.Clamp(stiffness, 0.05f, 1f),
                Damping = Vec.Clamp(damping, 0f, 1f),
                MaxWeight = Math.Max(1f, maxWeight),
                InitialCenterY = (leftPos.Y + rightPos.Y) * 0.5f
            };

            float spacing = length / segments;
            float plankWidth = spacing + 0.8f;
            float thickness = Math.Max(3f, plankThickness);
            for (int i = 0; i < segments; i++)
            {
                float t = (i + 0.5f) / segments;
                Vector2F pos = Vec.Lerp(leftPos, rightPos, t);
                PhysicsBody plank = world.CreateBody(BodyKind.BridgePlank, BodyShape.Box, pos, plankWidth, thickness,
                    Math.Max(RopeConfig.MinMass, plankMass));
                if (plank == null)
                {
                    break;
                }

                plank.Name = name + " plank " + i;
                plank.Tag = "bridge";
                plank.Friction = 0.86f;
                plank.Restitution = 0f;
                plank.LinearDamping = bridge.Damping;
                plank.AngularDamping = Math.Max(0.2f, bridge.Damping * 2.5f);
                plank.Pushable = false;
                plank.Angle = 0f;
                bridge.Planks.Add(plank);
            }

            if (bridge.Planks.Count != segments)
            {
                bridge.Remove();
                return null;
            }

            // Chain distance constraints: left anchor -> plank centers -> right anchor.
            PhysicsEndpoint leftEndpoint = leftAnchor.Endpoint;
            PhysicsEndpoint rightEndpoint = rightAnchor.Endpoint;
            PhysicsEndpoint prevEndpoint = leftEndpoint;
            float previousRest = spacing * 0.5f;
            for (int i = 0; i < segments; i++)
            {
                PhysicsEndpoint current = PhysicsEndpoint.ForBody(bridge.Planks[i], Vec.Zero,
                    "bridge" + id + "p" + i);
                DistanceConstraint link = new DistanceConstraint(prevEndpoint, current, previousRest, bridge.Stiffness)
                {
                    Label = "bridge" + id + " link" + i
                };
                bridge.AddConstraint(link);
                prevEndpoint = current;
                previousRest = spacing;
            }

            DistanceConstraint lastLink = new DistanceConstraint(prevEndpoint, rightEndpoint, spacing * 0.5f,
                bridge.Stiffness) { Label = "bridge" + id + " end" };
            bridge.AddConstraint(lastLink);

            // Angular limits keep planks stable/walkable while allowing catenary slope and oscillation.
            for (int i = 0; i < segments; i++)
            {
                AngularConstraint limit = new AngularConstraint(bridge.Planks[i], null, 0f, -0.62f, 0.62f, 0.85f)
                {
                    Label = "bridge" + id + " abs" + i
                };
                bridge.AddConstraint(limit);
            }

            for (int i = 0; i < segments - 1; i++)
            {
                AngularConstraint relative = new AngularConstraint(bridge.Planks[i], bridge.Planks[i + 1], 0f, -0.48f,
                    0.48f, 0.85f)
                {
                    Label = "bridge" + id + " rel" + i
                };
                bridge.AddConstraint(relative);
            }

            return bridge;
        }

        /// <summary>Creates a bridge using two static anchors at world positions.</summary>
        public static Bridge CreateAt(PhysicsWorld world, ConstraintSolver solver, int id, Vector2F left,
            Vector2F right, int segments, float plankThickness = 5f, float plankMass = 0.32f,
            float stiffness = 0.9f, float damping = 0.35f, float maxWeight = 120f, string name = "BRIDGE")
        {
            AnchorPoint leftAnchor = AnchorPoint.CreateStatic(left);
            AnchorPoint rightAnchor = AnchorPoint.CreateStatic(right);
            leftAnchor.Id = id * 10 + 1;
            rightAnchor.Id = id * 10 + 2;
            leftAnchor.Label = name + " left";
            rightAnchor.Label = name + " right";
            return Create(world, solver, id, leftAnchor, rightAnchor, segments, plankThickness, plankMass, stiffness,
                damping, maxWeight, name);
        }

        /// <summary>Updates bridge constraint parameters.</summary>
        public void SetParameters(float stiffness, float damping)
        {
            Stiffness = Vec.Clamp(stiffness, 0.05f, 1f);
            Damping = Vec.Clamp(damping, 0f, 1f);
            for (int i = 0; i < _constraints.Count; i++)
            {
                if (_constraints[i] is DistanceConstraint distance)
                {
                    distance.Stiffness = Stiffness;
                }
            }

            for (int i = 0; i < Planks.Count; i++)
            {
                Planks[i].LinearDamping = Damping;
                Planks[i].AngularDamping = Math.Max(0.2f, Damping * 2.5f);
            }
        }

        /// <summary>Gets plank at normalized bridge coordinate in [0, 1].</summary>
        public PhysicsBody GetPlankAt(float t)
        {
            if (Planks.Count == 0)
            {
                return null;
            }

            int index = Vec.ClampInt((int) Math.Floor(t * Planks.Count), 0, Planks.Count - 1);
            return Planks[index];
        }

        /// <summary>Removes bridge plank bodies and constraints from simulation.</summary>
        public void Remove()
        {
            for (int i = 0; i < _constraints.Count; i++)
            {
                _solver.Remove(_constraints[i].Id);
            }

            _constraints.Clear();
            for (int i = 0; i < Planks.Count; i++)
            {
                _world.RemoveBody(Planks[i]);
            }

            Planks.Clear();
        }

        /// <summary>
        /// Adds the constraint using the specified constraint
        /// </summary>
        /// <param name="constraint">The constraint</param>
        private void AddConstraint(IPhysicsConstraint constraint)
        {
            int id = _solver.Add(constraint);
            if (id > 0)
            {
                _constraints.Add(constraint);
            }
        }
    }
}
