// --------------------------------------------------------------------------
//  File:Constraints.cs
//  Alis: ROPEBOUND - Physics Adventure - generic constraint interface and solver
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Common contract for all positional/distance/rigid constraints.</summary>
    public interface IPhysicsConstraint
    {
        /// <summary>Gets unique constraint id.</summary>
        int Id { get; }

        /// <summary>Gets constraint kind/name for debug.</summary>
        string Kind { get; }

        /// <summary>Gets or sets whether this constraint is solved.</summary>
        bool Enabled { get; set; }

        /// <summary>Gets error measured during last solve (debug/tests).</summary>
        float LastError { get; }

        /// <summary>Gets first debug anchor position.</summary>
        Vector2F DebugPointA { get; }

        /// <summary>Gets second debug anchor position.</summary>
        Vector2F DebugPointB { get; }

        /// <summary>Returns false when backing particles/bodies became invalid.</summary>
        bool IsValid();

        /// <summary>Applies one PBD constraint iteration.</summary>
        /// <param name="dt">Fixed step seconds.</param>
        void Solve(float dt);

        /// <summary>Updates cached data when a dynamic target changed.</summary>
        /// <param name="dt">Fixed step seconds.</param>
        void Update(float dt);
    }

    /// <summary>Base class for constraints with ids, enable state and error tracking.</summary>
    public abstract class PhysicsConstraintBase : IPhysicsConstraint
    {
        /// <summary>Gets or sets unique constraint id assigned by the solver.</summary>
        public int Id { get; internal set; }

        /// <summary>Gets constraint kind name.</summary>
        public abstract string Kind { get; }

        /// <summary>Gets or sets whether enabled.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Gets last position correction error magnitude.</summary>
        public float LastError { get; protected set; }

        /// <summary>Gets first debug point.</summary>
        public virtual Vector2F DebugPointA { get; protected set; }

        /// <summary>Gets second debug point.</summary>
        public virtual Vector2F DebugPointB { get; protected set; }

        /// <summary>Gets or sets optional name/label.</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Returns whether backing endpoints remain valid.</summary>
        public abstract bool IsValid();

        /// <summary>Solves one PBD iteration.</summary>
        public abstract void Solve(float dt);

        /// <summary>Updates cached data (default no-op).</summary>
        public virtual void Update(float dt)
        {
        }
    }

    /// <summary>
    ///     Owns constraints, assigns ids, supports create/activate/deactivate/update/remove and
    ///     skips constraints whose backing bodies/particles were removed.
    /// </summary>
    public sealed class ConstraintSolver
    {
        /// <summary>
        /// The physics constraint
        /// </summary>
        private readonly List<IPhysicsConstraint> _constraints = new List<IPhysicsConstraint>();
        /// <summary>
        /// The physics constraint
        /// </summary>
        private readonly Dictionary<int, IPhysicsConstraint> _byId = new Dictionary<int, IPhysicsConstraint>();
        /// <summary>
        /// The next id
        /// </summary>
        private int _nextId = 1;

        /// <summary>Gets all constraints in solve order.</summary>
        public IReadOnlyList<IPhysicsConstraint> Constraints => _constraints;

        /// <summary>Gets number of registered constraints.</summary>
        public int Count => _constraints.Count;

        /// <summary>Gets number of enabled valid constraints.</summary>
        public int EnabledCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _constraints.Count; i++)
                {
                    if (_constraints[i].Enabled && _constraints[i].IsValid())
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Registers a constraint and assigns its id.</summary>
        /// <param name="constraint">Constraint instance.</param>
        /// <returns>Assigned id, or 0 when rejected.</returns>
        public int Add(IPhysicsConstraint constraint)
        {
            if (constraint == null || _constraints.Count >= RopeConfig.MaxConstraints)
            {
                return 0;
            }

            if (constraint.Id <= 0)
            {
                if (constraint is PhysicsConstraintBase b)
                {
                    b.Id = _nextId++;
                }
                else
                {
                    return 0;
                }
            }

            if (_byId.ContainsKey(constraint.Id))
            {
                return 0;
            }

            _byId[constraint.Id] = constraint;
            _constraints.Add(constraint);
            return constraint.Id;
        }

        /// <summary>Gets a constraint by id.</summary>
        public IPhysicsConstraint Get(int id)
        {
            return _byId.TryGetValue(id, out IPhysicsConstraint c) ? c : null;
        }

        /// <summary>Activates a constraint by id.</summary>
        public bool Activate(int id)
        {
            IPhysicsConstraint c = Get(id);
            if (c == null || !c.IsValid())
            {
                return false;
            }

            c.Enabled = true;
            return true;
        }

        /// <summary>Deactivates a constraint by id.</summary>
        public bool Deactivate(int id)
        {
            IPhysicsConstraint c = Get(id);
            if (c == null)
            {
                return false;
            }

            c.Enabled = false;
            return true;
        }

        /// <summary>Enables or disables a constraint by id.</summary>
        public bool SetEnabled(int id, bool enabled)
        {
            return enabled ? Activate(id) : Deactivate(id);
        }

        /// <summary>Removes a constraint by id.</summary>
        public bool Remove(int id)
        {
            if (!_byId.TryGetValue(id, out IPhysicsConstraint constraint))
            {
                return false;
            }

            _byId.Remove(id);
            _constraints.Remove(constraint);
            return true;
        }

        /// <summary>Removes a specific constraint instance.</summary>
        public bool Remove(IPhysicsConstraint constraint)
        {
            if (constraint == null)
            {
                return false;
            }

            bool removed = _constraints.Remove(constraint);
            if (removed)
            {
                _byId.Remove(constraint.Id);
            }

            return removed;
        }

        /// <summary>Removes constraints whose backing endpoints became invalid.</summary>
        /// <returns>Removed count.</returns>
        public int RemoveInvalid()
        {
            int removed = 0;
            for (int i = _constraints.Count - 1; i >= 0; i--)
            {
                IPhysicsConstraint c = _constraints[i];
                if (!c.IsValid())
                {
                    _constraints.RemoveAt(i);
                    _byId.Remove(c.Id);
                    removed++;
                }
            }

            return removed;
        }

        /// <summary>Clears every constraint.</summary>
        public void Clear()
        {
            _constraints.Clear();
            _byId.Clear();
        }

        /// <summary>Solves every enabled valid constraint once.</summary>
        /// <param name="dt">Fixed step seconds.</param>
        public void Solve(float dt)
        {
            for (int i = 0; i < _constraints.Count; i++)
            {
                IPhysicsConstraint c = _constraints[i];
                if (!c.Enabled || !c.IsValid())
                {
                    continue;
                }

                c.Update(dt);
                c.Solve(dt);
            }
        }

        /// <summary>Runs several constraint solver iterations.</summary>
        /// <param name="dt">Fixed step seconds.</param>
        /// <param name="iterations">Solver iterations.</param>
        public void Update(float dt, int iterations = 1)
        {
            int count = Vec.ClampInt(iterations, 1, RopeConfig.MaxSolverIterations);
            for (int i = 0; i < count; i++)
            {
                Solve(dt);
            }
        }
    }
}
