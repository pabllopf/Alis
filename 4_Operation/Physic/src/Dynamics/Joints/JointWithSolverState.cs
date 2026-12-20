// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:JointWithSolverState.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Physic.Common;

namespace Alis.Core.Physic.Dynamics.Joints
{
    /// <summary>
    ///     Base class for two-body joints sharing solver state and initialization helpers.
    /// </summary>
    public abstract class JointWithSolverState : Joint
    {
        /// <summary>
        ///     The index of body A in the solver.
        /// </summary>
        internal int _indexA;

        /// <summary>
        ///     The index of body B in the solver.
        /// </summary>
        internal int _indexB;

        /// <summary>
        ///     The inverse mass of body A.
        /// </summary>
        internal float _invMassA;

        /// <summary>
        ///     The inverse mass of body B.
        /// </summary>
        internal float _invMassB;

        /// <summary>
        ///     The local center of body A.
        /// </summary>
        internal Vector2F _localCenterA;

        /// <summary>
        ///     The local center of body B.
        /// </summary>
        internal Vector2F _localCenterB;

        /// <summary>
        ///     The anchor offset of body A.
        /// </summary>
        internal Vector2F _rA;

        /// <summary>
        ///     The anchor offset of body B.
        /// </summary>
        internal Vector2F _rB;

        /// <summary>
        ///     The inverse inertia of body A.
        /// </summary>
        internal float invIa;

        /// <summary>
        ///     The inverse inertia of body B.
        /// </summary>
        internal float invIb;

        /// <summary>
        ///     The center position of body A.
        /// </summary>
        internal Vector2F _cA;

        /// <summary>
        ///     The center position of body B.
        /// </summary>
        internal Vector2F _cB;

        /// <summary>
        ///     The angle of body A.
        /// </summary>
        internal float _aA;

        /// <summary>
        ///     The angle of body B.
        /// </summary>
        internal float _aB;

        /// <summary>
        ///     The linear velocity of body A.
        /// </summary>
        internal Vector2F _vA;

        /// <summary>
        ///     The linear velocity of body B.
        /// </summary>
        internal Vector2F _vB;

        /// <summary>
        ///     The angular velocity of body A.
        /// </summary>
        internal float _wA;

        /// <summary>
        ///     The angular velocity of body B.
        /// </summary>
        internal float _wB;

        /// <summary>
        ///     Initializes a new instance of the <see cref="JointWithSolverState" /> class.
        /// </summary>
        protected JointWithSolverState()
        {
        }

        /// <summary>
        ///     Initializes a new instance of the <see cref="JointWithSolverState" /> class.
        /// </summary>
        /// <param name="bodyA">The first body.</param>
        /// <param name="bodyB">The second body.</param>
        protected JointWithSolverState(Body bodyA, Body bodyB) : base(bodyA, bodyB)
        {
        }

        /// <summary>
        ///     Initializes body data and loads the full solver state for both bodies.
        /// </summary>
        /// <param name="data">The solver data.</param>
        internal void InitializeSolverState(ref SolverData data)
        {
            InitSolverBodyData(BodyA, BodyB, out _indexA, out _indexB, out _localCenterA, out _localCenterB,
                out _invMassA, out _invMassB, out invIa, out invIb);
            LoadSolverState(ref data, _indexA, _indexB, out _cA, out _aA, out _vA, out _wA, out _cB, out _aB,
                out _vB, out _wB);
        }

        /// <summary>
        ///     Initializes body data and loads angles and velocities for both bodies.
        /// </summary>
        /// <param name="data">The solver data.</param>
        internal void InitializeSolverAngles(ref SolverData data)
        {
            InitSolverBodyData(BodyA, BodyB, out _indexA, out _indexB, out _localCenterA, out _localCenterB,
                out _invMassA, out _invMassB, out invIa, out invIb);
            LoadSolverAnglesAndVelocities(ref data, _indexA, _indexB, out _aA, out _vA, out _wA, out _aB, out _vB,
                out _wB);
        }

        /// <summary>
        ///     Initializes body state and anchor offsets using the full solver state.
        /// </summary>
        /// <param name="data">The solver data.</param>
        /// <param name="anchorA">The local anchor on body A.</param>
        /// <param name="anchorB">The local anchor on body B.</param>
        internal void InitializeConstraintsWithPositions(ref SolverData data, Vector2F anchorA, Vector2F anchorB)
        {
            InitializeSolverState(ref data);
            ComputeAnchorOffsets(anchorA, _localCenterA, anchorB, _localCenterB, _aA, _aB, out _rA, out _rB);
        }

        /// <summary>
        ///     Initializes body angles, velocities and anchor offsets.
        /// </summary>
        /// <param name="data">The solver data.</param>
        /// <param name="anchorA">The local anchor on body A.</param>
        /// <param name="anchorB">The local anchor on body B.</param>
        internal void InitializeConstraintsFromAngles(ref SolverData data, Vector2F anchorA, Vector2F anchorB)
        {
            InitializeSolverAngles(ref data);
            ComputeAnchorOffsets(anchorA, _localCenterA, anchorB, _localCenterB, _aA, _aB, out _rA, out _rB);
        }

        /// <summary>
        ///     Applies the warm-start impulse along a single axis and stores the solver velocities.
        /// </summary>
        /// <param name="data">The solver data.</param>
        /// <param name="impulse">The accumulated impulse.</param>
        /// <param name="axis">The constraint axis.</param>
        internal void WarmStartAxisImpulse(ref SolverData data, ref float impulse, Vector2F axis)
        {
            if (data.Step.WarmStarting)
            {
                impulse *= data.Step.DtRatio;

                Vector2F p = impulse * axis;
                _vA -= _invMassA * p;
                _wA -= invIa * MathUtils.Cross(ref _rA, ref p);
                _vB += _invMassB * p;
                _wB += invIb * MathUtils.Cross(ref _rB, ref p);
            }
            else
            {
                impulse = 0.0f;
            }

            SaveSolverVelocities(ref data, _indexA, _indexB, _vA, _wA, _vB, _wB);
        }

        /// <summary>
        ///     Loads solver positions and computes the position anchors.
        /// </summary>
        /// <param name="data">The solver data.</param>
        /// <param name="anchorA">The local anchor on body A.</param>
        /// <param name="anchorB">The local anchor on body B.</param>
        internal void LoadPositionAnchors(ref SolverData data, Vector2F anchorA, Vector2F anchorB)
        {
            LoadSolverPositions(ref data, _indexA, _indexB, out _cA, out _aA, out _cB, out _aB);
            ComputeAnchorOffsets(anchorA, _localCenterA, anchorB, _localCenterB, _aA, _aB, out _rA, out _rB);
        }

        /// <summary>
        ///     Applies a position impulse and stores the updated solver positions.
        /// </summary>
        /// <param name="data">The solver data.</param>
        /// <param name="impulse">The scalar impulse.</param>
        /// <param name="direction">The constraint direction.</param>
        internal void ApplyPositionImpulse(ref SolverData data, float impulse, Vector2F direction)
        {
            Vector2F p = impulse * direction;
            _cA -= _invMassA * p;
            _aA -= invIa * MathUtils.Cross(ref _rA, ref p);
            _cB += _invMassB * p;
            _aB += invIb * MathUtils.Cross(ref _rB, ref p);
            SaveSolverPositions(ref data, _indexA, _indexB, _cA, _aA, _cB, _aB);
        }

        /// <summary>
        ///     Loads solver velocities and computes the velocity at both anchors.
        /// </summary>
        /// <param name="data">The solver data.</param>
        /// <param name="vpA">The velocity at anchor A.</param>
        /// <param name="vpB">The velocity at anchor B.</param>
        internal void LoadVelocityAtAnchors(ref SolverData data, out Vector2F vpA, out Vector2F vpB)
        {
            LoadSolverVelocities(ref data, _indexA, _indexB, out _vA, out _wA, out _vB, out _wB);
            vpA = _vA + MathUtils.Cross(_wA, ref _rA);
            vpB = _vB + MathUtils.Cross(_wB, ref _rB);
        }
    }
}
