// --------------------------------------------------------------------------
//  File:PulleyConstraint.cs
//  Alis: ROPEBOUND - Physics Adventure - multi-segment pulley length constraint
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    ///     Position-based pulley constraint preserving the total rope path length through any
    ///     number of static or movable sheaves. Applies inverse-mass weighted corrections to
    ///     endpoints and movable wheels, producing real counterweight/platform motion relations.
    /// </summary>
    public sealed class PulleyConstraint : PhysicsConstraintBase
    {
        /// <summary>
        /// The points
        /// </summary>
        private readonly List<PhysicsEndpoint> _points;
        /// <summary>
        /// The directions
        /// </summary>
        private readonly List<Vector2F> _directions;

        /// <summary>Initializes a pulley path constraint.</summary>
        /// <param name="points">Ordered path: load A, wheels..., load B. Must contain at least 3 points.</param>
        /// <param name="totalLength">Constant total rope path length; pass negative to use current length.</param>
        /// <param name="stiffness">Constraint stiffness in [0, 1].</param>
        public PulleyConstraint(IReadOnlyList<PhysicsEndpoint> points, float totalLength = -1f, float stiffness = 1f)
        {
            if (points == null || points.Count < 3)
            {
                throw new ArgumentException("PulleyConstraint requires at least three path points (endpoint, wheel, endpoint).", nameof(points));
            }

            _points = new List<PhysicsEndpoint>(points.Count);
            for (int i = 0; i < points.Count; i++)
            {
                _points.Add(points[i] ?? throw new ArgumentException("Pulley path cannot contain null points.", nameof(points)));
            }

            _directions = new List<Vector2F>(_points.Count - 1);
            for (int i = 0; i < _points.Count - 1; i++)
            {
                _directions.Add(Vec.Zero);
            }

            Stiffness = Vec.Clamp(stiffness, 0f, 1f);
            TotalLength = totalLength > 0f ? totalLength : CurrentPathLength;
            MaxCorrection = 24f;
        }

        /// <summary>Gets ordered path endpoints.</summary>
        public IReadOnlyList<PhysicsEndpoint> Points => _points;

        /// <summary>Gets or sets constant total rope path length.</summary>
        public float TotalLength { get; set; }

        /// <summary>Gets or sets stiffness.</summary>
        public float Stiffness { get; set; }

        /// <summary>Gets or sets maximum correction per solve.</summary>
        public float MaxCorrection { get; set; }

        /// <summary>Gets current path length.</summary>
        public float CurrentPathLength
        {
            get
            {
                float sum = 0f;
                for (int i = 0; i < _points.Count - 1; i++)
                {
                    sum += Vec.Distance(_points[i].Position, _points[i + 1].Position);
                }

                return sum;
            }
        }

        /// <summary>Gets signed path length error.</summary>
        public float PathError => CurrentPathLength - TotalLength;

        /// <summary>Gets constraint kind.</summary>
        public override string Kind => "Pulley";

        /// <summary>Gets validity.</summary>
        public override bool IsValid()
        {
            for (int i = 0; i < _points.Count; i++)
            {
                if (!_points[i].IsValid)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Sets constant total length to the current geometry.</summary>
        public void SetLengthToCurrent()
        {
            TotalLength = CurrentPathLength;
        }

        /// <summary>Solves one PBD iteration of the path-length conservation law.</summary>
        public override void Solve(float dt)
        {
            DebugPointA = _points[0].Position;
            DebugPointB = _points[_points.Count - 1].Position;
            int count = _points.Count;
            float currentLength = 0f;
            for (int i = 0; i < count - 1; i++)
            {
                Vector2F delta = Vec.Sub(_points[i + 1].Position, _points[i].Position);
                float len = Vec.Length(delta);
                _directions[i] = len > 1e-6f ? Vec.Div(delta, len) : new Vector2F(((i & 1) == 0) ? 1f : 0f, ((i & 1) == 0) ? 0f : 1f);
                currentLength += len;
            }

            float error = currentLength - TotalLength;
            if (Math.Abs(error) < 1e-6f || Stiffness <= 0f)
            {
                LastError = 0f;
                return;
            }

            float denom = 0f;
            // Compute denominator sum(invMass_i * |gradient_i|^2).
            for (int i = 0; i < count; i++)
            {
                Vector2F gradient = ComputeGradient(i);
                float invMass = _points[i].InverseMass;
                denom += invMass * Vec.LengthSquared(gradient);
            }

            if (denom <= 1e-12f)
            {
                LastError = Math.Abs(error);
                return;
            }

            float lambda = error * Stiffness / denom;
            float maxCorrection = Math.Max(0.1f, MaxCorrection);
            for (int i = 0; i < count; i++)
            {
                float invMass = _points[i].InverseMass;
                if (invMass <= 0f)
                {
                    continue;
                }

                Vector2F gradient = ComputeGradient(i);
                Vector2F delta = Vec.Mul(gradient, -lambda * invMass);
                delta = Vec.ClampLength(delta, maxCorrection);
                _points[i].ApplyPositionDelta(delta);
            }

            LastError = Math.Abs(error) * Stiffness;
        }

        /// <summary>
        /// Computes the gradient using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The gradient</returns>
        private Vector2F ComputeGradient(int index)
        {
            Vector2F gradient = Vec.Zero;
            if (index > 0)
            {
                gradient = Vec.Add(gradient, _directions[index - 1]);
            }

            if (index < _points.Count - 1)
            {
                gradient = Vec.Sub(gradient, _directions[index]);
            }

            return gradient;
        }
    }
}
