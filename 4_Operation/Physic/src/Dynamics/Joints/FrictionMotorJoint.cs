// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:FrictionMotorJoint.cs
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
    ///     Base class for joints that solve a two-dimensional linear and angular friction constraint.
    /// </summary>
    public abstract class FrictionMotorJoint : JointWithSolverState
    {
        /// <summary>
        ///     The angular impulse.
        /// </summary>
        internal float _angularImpulse;

        /// <summary>
        ///     The angular mass.
        /// </summary>
        internal float _angularMass;

        /// <summary>
        ///     The linear impulse.
        /// </summary>
        private Vector2F _linearImpulse;

        /// <summary>
        ///     The linear mass.
        /// </summary>
        private Mat22 _linearMass;

        /// <summary>
        ///     Initializes a new instance of the <see cref="FrictionMotorJoint" /> class.
        /// </summary>
        protected FrictionMotorJoint()
        {
        }

        /// <summary>
        ///     Initializes a new instance of the <see cref="FrictionMotorJoint" /> class.
        /// </summary>
        /// <param name="bodyA">The first body.</param>
        /// <param name="bodyB">The second body.</param>
        protected FrictionMotorJoint(Body bodyA, Body bodyB) : base(bodyA, bodyB)
        {
        }

        /// <summary>
        ///     The maximum friction force.
        /// </summary>
        public float MaxForce { get; set; }

        /// <summary>
        ///     The maximum friction torque.
        /// </summary>
        public float MaxTorque { get; set; }

        /// <summary>
        ///     Gets the reaction force using the specified inverse time step.
        /// </summary>
        /// <param name="invDt">The inverse delta time.</param>
        /// <returns>The reaction force.</returns>
        public override Vector2F GetReactionForce(float invDt) => invDt * _linearImpulse;

        /// <summary>
        ///     Gets the reaction torque using the specified inverse time step.
        /// </summary>
        /// <param name="invDt">The inverse delta time.</param>
        /// <returns>The reaction torque.</returns>
        public override float GetReactionTorque(float invDt) => invDt * _angularImpulse;

        /// <summary>
        ///     Computes the linear and angular effective mass from the current body state.
        /// </summary>
        protected void InitializeLinearAndAngularMass()
        {
            float mA = _invMassA, mB = _invMassB;
            float iA = invIa, iB = invIb;

            Mat22 k = new Mat22();
            k.Ex.X = mA + mB + iA * _rA.Y * _rA.Y + iB * _rB.Y * _rB.Y;
            k.Ex.Y = -iA * _rA.X * _rA.Y - iB * _rB.X * _rB.Y;
            k.Ey.X = k.Ex.Y;
            k.Ey.Y = mA + mB + iA * _rA.X * _rA.X + iB * _rB.X * _rB.X;

            _linearMass = k.Inverse;

            _angularMass = iA + iB;
            if (_angularMass > 0.0f)
            {
                _angularMass = 1.0f / _angularMass;
            }
        }

        /// <summary>
        ///     Applies the warm-start impulses and stores the solver velocities.
        /// </summary>
        /// <param name="data">The solver data.</param>
        internal void WarmStartFrictionImpulses(ref SolverData data)
        {
            if (data.Step.WarmStarting)
            {
                _linearImpulse *= data.Step.DtRatio;
                _angularImpulse *= data.Step.DtRatio;

                Vector2F p = new Vector2F(_linearImpulse.X, _linearImpulse.Y);
                _vA -= _invMassA * p;
                _wA -= invIa * (MathUtils.Cross(ref _rA, ref p) + _angularImpulse);
                _vB += _invMassB * p;
                _wB += invIb * (MathUtils.Cross(ref _rB, ref p) + _angularImpulse);
            }
            else
            {
                _linearImpulse = Vector2F.Zero;
                _angularImpulse = 0.0f;
            }

            SaveSolverVelocities(ref data, _indexA, _indexB, _vA, _wA, _vB, _wB);
        }

        /// <summary>
        ///     Solves the velocity constraints using the specified data.
        /// </summary>
        /// <param name="data">The data.</param>
        internal override void SolveVelocityConstraints(ref SolverData data)
        {
            LoadSolverVelocities(ref data, _indexA, _indexB, out _vA, out _wA, out _vB, out _wB);

            float mA = _invMassA, mB = _invMassB;
            float iA = invIa, iB = invIb;

            float h = data.Step.Dt;
            float invH = data.Step.InvDt;

            SolveAngularFrictionCore(ref _wA, ref _wB, iA, iB, h, GetAngularBias(invH));
            SolveLinearFrictionCore(ref _vA, ref _wA, ref _vB, ref _wB, mA, mB, iA, iB, h, GetLinearBias(invH));

            SaveSolverVelocities(ref data, _indexA, _indexB, _vA, _wA, _vB, _wB);
        }

        /// <summary>
        ///     Describes whether this instance solves position constraints.
        /// </summary>
        /// <param name="data">The data.</param>
        /// <returns>The bool.</returns>
        internal override bool SolvePositionConstraints(ref SolverData data) => true;

        /// <summary>
        ///     Gets the angular error bias for the current velocity solve.
        /// </summary>
        /// <param name="invH">The inverse delta time.</param>
        /// <returns>The angular bias.</returns>
        protected virtual float GetAngularBias(float invH) => 0.0f;

        /// <summary>
        ///     Gets the linear error bias for the current velocity solve.
        /// </summary>
        /// <param name="invH">The inverse delta time.</param>
        /// <returns>The linear bias.</returns>
        protected virtual Vector2F GetLinearBias(float invH) => Vector2F.Zero;

        /// <summary>
        ///     Solves a single angular friction constraint.
        /// </summary>
        /// <param name="wA">The angular velocity of body A.</param>
        /// <param name="wB">The angular velocity of body B.</param>
        /// <param name="iA">The inverse inertia of body A.</param>
        /// <param name="iB">The inverse inertia of body B.</param>
        /// <param name="h">The time step.</param>
        /// <param name="bias">The angular error bias.</param>
        protected void SolveAngularFrictionCore(ref float wA, ref float wB, float iA, float iB, float h, float bias)
        {
            float cdot = wB - wA + bias;
            float impulse = -_angularMass * cdot;

            float oldImpulse = _angularImpulse;
            float maxImpulse = h * MaxTorque;
            _angularImpulse = MathUtils.Clamp(_angularImpulse + impulse, -maxImpulse, maxImpulse);
            impulse = _angularImpulse - oldImpulse;

            wA -= iA * impulse;
            wB += iB * impulse;
        }

        /// <summary>
        ///     Solves a single two-dimensional linear friction constraint.
        /// </summary>
        /// <param name="vA">The linear velocity of body A.</param>
        /// <param name="wA">The angular velocity of body A.</param>
        /// <param name="vB">The linear velocity of body B.</param>
        /// <param name="wB">The angular velocity of body B.</param>
        /// <param name="mA">The inverse mass of body A.</param>
        /// <param name="mB">The inverse mass of body B.</param>
        /// <param name="iA">The inverse inertia of body A.</param>
        /// <param name="iB">The inverse inertia of body B.</param>
        /// <param name="h">The time step.</param>
        /// <param name="bias">The linear error bias.</param>
        protected void SolveLinearFrictionCore(ref Vector2F vA, ref float wA, ref Vector2F vB, ref float wB,
            float mA, float mB, float iA, float iB, float h, Vector2F bias)
        {
            Vector2F cdot = vB + MathUtils.Cross(wB, ref _rB) - vA - MathUtils.Cross(wA, ref _rA) + bias;

            Vector2F impulse = -MathUtils.Mul(ref _linearMass, ref cdot);
            Vector2F oldImpulse = _linearImpulse;
            _linearImpulse += impulse;

            float maxImpulse = h * MaxForce;

            if (_linearImpulse.LengthSquared() > maxImpulse * maxImpulse)
            {
                _linearImpulse.Normalize();
                _linearImpulse *= maxImpulse;
            }

            impulse = _linearImpulse - oldImpulse;

            vA -= mA * impulse;
            wA -= iA * MathUtils.Cross(ref _rA, ref impulse);

            vB += mB * impulse;
            wB += iB * MathUtils.Cross(ref _rB, ref impulse);
        }
    }
}
