// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:RopeJoint.cs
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

using System;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Core.Physic.Dynamics.Joints
{
    /// <summary>
    ///     A rope joint enforces a maximum distance between two points on two bodies. It has no other effect.
    ///     It can be used on ropes that are made up of several connected bodies, and if there is a need to support a heavy
    ///     body.
    ///     This joint is used for stabiliation of heavy objects on soft constraint joints.
    ///     Warning: if you attempt to change the maximum length during the simulation you will get some non-physical behavior.
    ///     Use the DistanceJoint instead if you want to dynamically control the length.
    /// </summary>
    /// <remarks>
    ///     Limit:
    ///     C = norm(pB - pA) - L
    ///     u = (pB - pA) / norm(pB - pA)
    ///     Cdot = dot(u, vB + cross(wB, rB) - vA - cross(wA, rA))
    ///     J = [-u -cross(rA, u) u cross(rB, u)]
    ///     K = J * invM * JT
    ///     = invMassA + invIA * cross(rA, u)^2 + invMassB + invIB * cross(rB, u)^2
    /// </remarks>
    public class RopeJoint : JointWithSolverState
    {
        /// <summary>
        ///     The impulse
        /// </summary>
        internal float _impulse;





        /// <summary>
        ///     The length
        /// </summary>
        internal float _length;



        /// <summary>
        ///     The mass
        /// </summary>
        internal float _mass;


        /// <summary>
        ///     The
        /// </summary>
        private Vector2F _u;



        /// <summary>
        ///     Initializes a new instance of the <see cref="RopeJoint" /> class
        /// </summary>
        internal RopeJoint() => JointType = JointType.Rope;

        /// <summary>
        ///     Constructor for RopeJoint.
        /// </summary>
        /// <param name="bodyA">The first body</param>
        /// <param name="bodyB">The second body</param>
        /// <param name="anchorA">The anchor on the first body</param>
        /// <param name="anchorB">The anchor on the second body</param>
        /// <param name="useWorldCoordinates">Set to true if you are using world coordinates as anchors.</param>
        public RopeJoint(Body bodyA, Body bodyB, Vector2F anchorA, Vector2F anchorB, bool useWorldCoordinates = false)
            : base(bodyA, bodyB)
        {
            JointType = JointType.Rope;

            if (useWorldCoordinates)
            {
                LocalAnchorA = bodyA.GetLocalPoint(anchorA);
                LocalAnchorB = bodyB.GetLocalPoint(anchorB);
            }
            else
            {
                LocalAnchorA = anchorA;
                LocalAnchorB = anchorB;
            }

            Vector2F d = WorldAnchorB - WorldAnchorA;
            MaxLength = d.Length();
        }

        /// <summary>
        ///     The local anchor point on BodyA
        /// </summary>
        public Vector2F LocalAnchorA { get; set; }

        /// <summary>
        ///     The local anchor point on BodyB
        /// </summary>
        public Vector2F LocalAnchorB { get; set; }

        /// <summary>
        ///     Gets or sets the value of the world anchor a
        /// </summary>
        public sealed override Vector2F WorldAnchorA
        {
            get => BodyA.GetWorldPoint(LocalAnchorA);
            set => LocalAnchorA = BodyA.GetLocalPoint(value);
        }

        /// <summary>
        ///     Gets or sets the value of the world anchor b
        /// </summary>
        public sealed override Vector2F WorldAnchorB
        {
            get => BodyB.GetWorldPoint(LocalAnchorB);
            set => LocalAnchorB = BodyB.GetLocalPoint(value);
        }

        /// <summary>
        ///     Get or set the maximum length of the rope.
        ///     By default, it is the distance between the two anchor points.
        /// </summary>
        public float MaxLength { get; set; }

        /// <summary>
        ///     Gets the state of the joint.
        /// </summary>
        public LimitState State { get; private set; }

        /// <summary>
        ///     Gets the reaction force using the specified inv dt
        /// </summary>
        /// <param name="invDt">The inv dt</param>
        /// <returns>The vector</returns>
        public override Vector2F GetReactionForce(float invDt) => invDt * _impulse * _u;

        /// <summary>
        ///     Gets the reaction torque using the specified inv dt
        /// </summary>
        /// <param name="invDt">The inv dt</param>
        /// <returns>The float</returns>
        public override float GetReactionTorque(float invDt) => 0;

        /// <summary>
        ///     Inits the velocity constraints using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        internal override void InitVelocityConstraints(ref SolverData data)
        {
            InitializeConstraintsWithPositions(ref data, LocalAnchorA, LocalAnchorB);
            _u = _cB + _rB - _cA - _rA;

            _length = _u.Length();

            float c = _length - MaxLength;
            if (c > 0.0f)
            {
                State = LimitState.AtUpper;
            }
            else
            {
                State = LimitState.Inactive;
            }

            if (_length > SettingEnv.LinearSlop)
            {
                _u *= 1.0f / _length;
            }
            else
            {
                _u = Vector2F.Zero;
                _mass = 0.0f;
                _impulse = 0.0f;
                return;
            }

            float crA = MathUtils.Cross(ref _rA, ref _u);
            float crB = MathUtils.Cross(ref _rB, ref _u);
            float invMass = _invMassA + invIa * crA * crA + _invMassB + invIb * crB * crB;

            _mass = Math.Abs(invMass) >= float.Epsilon ? 1.0f / invMass : 0.0f;

            WarmStartAxisImpulse(ref data, ref _impulse, _u);
        }

        /// <summary>
        ///     Solves the velocity constraints using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        internal override void SolveVelocityConstraints(ref SolverData data)
        {
            LoadVelocityAtAnchors(ref data, out Vector2F vpA, out Vector2F vpB);
            float c = _length - MaxLength;
            float cdot = Vector2F.Dot(_u, vpB - vpA);

            if (c < 0.0f)
            {
                cdot += data.Step.InvDt * c;
            }

            float impulse = -_mass * cdot;
            float oldImpulse = _impulse;
            _impulse = Math.Min(0.0f, _impulse + impulse);
            impulse = _impulse - oldImpulse;

            Vector2F p = impulse * _u;
            _vA -= _invMassA * p;
            _wA -= invIa * MathUtils.Cross(ref _rA, ref p);
            _vB += _invMassB * p;
            _wB += invIb * MathUtils.Cross(ref _rB, ref p);

            SaveSolverVelocities(ref data, _indexA, _indexB, _vA, _wA, _vB, _wB);
        }

        /// <summary>
        ///     Describes whether this instance solve position constraints
        /// </summary>
        /// <param name="data">The data</param>
        /// <returns>The bool</returns>
        internal override bool SolvePositionConstraints(ref SolverData data)
        {
            LoadPositionAnchors(ref data, LocalAnchorA, LocalAnchorB);
            Vector2F u = _cB + _rB - _cA - _rA;

            float length = u.Length();
            u.Normalize();
            float c = length - MaxLength;

            c = MathUtils.Clamp(c, 0.0f, SettingEnv.MaxLinearCorrection);

            ApplyPositionImpulse(ref data, -_mass * c, u);

            return length - MaxLength < SettingEnv.LinearSlop;
        }
    }
}