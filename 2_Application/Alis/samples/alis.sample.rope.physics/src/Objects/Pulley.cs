// --------------------------------------------------------------------------
//  File:Pulley.cs
//  Alis: ROPEBOUND - Physics Adventure - fixed/movable/multi-sheave pulley system
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Functional pulley mechanism. A path of endpoints and sheaves (static or movable bodies)
    ///     is linked by a <see cref="PulleyConstraint" /> so moving one load reacts on the others
    ///     through inverse-mass weighted length conservation.
    /// </summary>
    public sealed class Pulley
    {
        /// <summary>
        /// The solver
        /// </summary>
        private readonly ConstraintSolver _solver;

        /// <summary>Initializes a pulley with ordered path points.</summary>
        /// <param name="id">Stable id.</param>
        /// <param name="solver">Solver receiving the constraint.</param>
        /// <param name="points">Ordered path: endpoint A, wheels, endpoint B.</param>
        /// <param name="totalLength">Constant length, or negative to use current geometry.</param>
        /// <param name="stiffness">Constraint stiffness.</param>
        /// <param name="name">Display name.</param>
        public Pulley(int id, ConstraintSolver solver, IReadOnlyList<PhysicsEndpoint> points, float totalLength = -1f,
            float stiffness = 1f, string name = "")
        {
            Id = id;
            _solver = solver ?? throw new ArgumentNullException(nameof(solver));
            Constraint = new PulleyConstraint(points, totalLength, stiffness);
            Constraint.Label = "pulley" + id;
            ConstraintId = solver.Add(Constraint);
            WheelRadii = new List<float>();
            for (int i = 0; i < points.Count; i++)
            {
                WheelRadii.Add(i == 0 || i == points.Count - 1 ? 0f : 9f);
            }

            Name = name ?? string.Empty;
        }

        /// <summary>Gets stable pulley id.</summary>
        public int Id { get; }

        /// <summary>Gets or sets name.</summary>
        public string Name { get; set; }

        /// <summary>Gets pulley constraint.</summary>
        public PulleyConstraint Constraint { get; }

        /// <summary>Gets constraint id assigned by solver.</summary>
        public int ConstraintId { get; }

        /// <summary>Gets ordered path endpoints.</summary>
        public IReadOnlyList<PhysicsEndpoint> Points => Constraint.Points;

        /// <summary>Gets per-path-point wheel radius (0 for load endpoints).</summary>
        public List<float> WheelRadii { get; }

        /// <summary>Gets current path length.</summary>
        public float CurrentPathLength => Constraint.CurrentPathLength;

        /// <summary>Gets total constant rope path length.</summary>
        public float TotalLength
        {
            get => Constraint.TotalLength;
            set => Constraint.TotalLength = value;
        }

        /// <summary>Gets signed path error.</summary>
        public float PathError => Constraint.PathError;

        /// <summary>Gets whether constraint is enabled and valid.</summary>
        public bool IsActive => Constraint.Enabled && Constraint.IsValid();

        /// <summary>Gets or sets whether path is enabled.</summary>
        public bool Enabled
        {
            get => Constraint.Enabled;
            set => Constraint.Enabled = value;
        }

        /// <summary>Gets whether pulley has at least one movable wheel body.</summary>
        public bool HasMovableWheel
        {
            get
            {
                for (int i = 1; i < Points.Count - 1; i++)
                {
                    if (Points[i].Body != null && Points[i].Body.State == BodyState.Active)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>Creates a fixed single-sheave pulley between two body anchors.</summary>
        public static Pulley CreateFixed(int id, ConstraintSolver solver, Vector2F wheelPosition, PhysicsBody bodyA,
            Vector2F localAnchorA, PhysicsBody bodyB, Vector2F localAnchorB, float totalLength = -1f,
            float stiffness = 1f, string name = "")
        {
            List<PhysicsEndpoint> points = new List<PhysicsEndpoint>
            {
                PhysicsEndpoint.ForBody(bodyA, localAnchorA, "pulley" + id + "A"),
                PhysicsEndpoint.ForStatic(wheelPosition, "pulley" + id + "W"),
                PhysicsEndpoint.ForBody(bodyB, localAnchorB, "pulley" + id + "B")
            };
            return new Pulley(id, solver, points, totalLength, stiffness, name);
        }

        /// <summary>Creates a pulley from arbitrary endpoint path (supports multiple/movable sheaves).</summary>
        public static Pulley Create(int id, ConstraintSolver solver, IReadOnlyList<PhysicsEndpoint> points,
            float totalLength = -1f, float stiffness = 1f, string name = "")
        {
            return new Pulley(id, solver, points, totalLength, stiffness, name);
        }

        /// <summary>Sets total length to current geometry.</summary>
        public void SetLengthToCurrent()
        {
            Constraint.SetLengthToCurrent();
        }

        /// <summary>Removes the pulley constraint from its solver.</summary>
        public bool Remove()
        {
            Constraint.Enabled = false;
            return _solver.Remove(ConstraintId);
        }
    }
}
