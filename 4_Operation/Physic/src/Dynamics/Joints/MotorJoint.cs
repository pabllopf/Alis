// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:MotorJoint.cs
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
using Alis.Core.Physic.Common;

namespace Alis.Core.Physic.Dynamics.Joints
{
    /// <summary>
    ///     A motor joint is used to control the relative motion
    ///     between two bodies. A typical usage is to control the movement
    ///     of a dynamic body with respect to the ground.
    /// </summary>
    public class MotorJoint : FrictionMotorJoint
    {
        /// <summary>
        ///     The angular error
        /// </summary>
        internal float _angularError;

        /// <summary>
        ///     The angular offset
        /// </summary>
        internal float _angularOffset;

        /// <summary>
        ///     The linear error
        /// </summary>
        private Vector2F _linearError;

        /// <summary>
        ///     The linear offset
        /// </summary>
        private Vector2F _linearOffset;

        /// <summary>
        ///     Initializes a new instance of the <see cref="MotorJoint" /> class
        /// </summary>
        internal MotorJoint() => JointType = JointType.Motor;

        /// <summary>
        ///     Constructor for MotorJoint.
        /// </summary>
        /// <param name="bodyA">The first body</param>
        /// <param name="bodyB">The second body</param>
        /// <param name="useWorldCoordinates">Set to true if you are using world coordinates as anchors.</param>
        public MotorJoint(Body bodyA, Body bodyB, bool useWorldCoordinates = false)
            : base(bodyA, bodyB)
        {
            JointType = JointType.Motor;

            Vector2F xB = BodyB.Position;

            _linearOffset = useWorldCoordinates ? BodyA.GetLocalPoint(xB) : xB;

            _angularOffset = 0.0f;
            MaxForce = 1.0f;
            MaxTorque = 1.0f;
            CorrectionFactor = 0.3f;

            _angularOffset = BodyB.Rotation - BodyA.Rotation;
        }

        /// <summary>
        ///     Gets or sets the value of the world anchor a
        /// </summary>
        public override Vector2F WorldAnchorA
        {
            get => BodyA.Position;
            set => _linearError = value;
        }

        /// <summary>
        ///     Gets or sets the value of the world anchor b
        /// </summary>
        public override Vector2F WorldAnchorB
        {
            get => BodyB.Position;
            set => _linearError = value;
        }

        /// <summary>
        ///     The linear (translation) offset.
        /// </summary>
        public Vector2F LinearOffset
        {
            set
            {
                if (Math.Abs(_linearOffset.X - value.X) > float.Epsilon || Math.Abs(_linearOffset.Y - value.Y) > float.Epsilon)
                {
                    WakeBodies();
                    _linearOffset = value;
                }
            }
            get => _linearOffset;
        }

        /// <summary>
        ///     Get or set the angular offset.
        /// </summary>
        public float AngularOffset
        {
            set
            {
                if (Math.Abs(_angularOffset - value) > float.Epsilon)
                {
                    WakeBodies();
                    _angularOffset = value;
                }
            }
            get => _angularOffset;
        }

        /// <summary>
        ///     Gets or sets the value of the correction factor
        /// </summary>
        internal float CorrectionFactor { get; set; }

        /// <summary>
        ///     Inits the velocity constraints using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        internal override void InitVelocityConstraints(ref SolverData data)
        {
            InitializeSolverState(ref data);

            Complex qA = Complex.FromAngle(_aA);
            Complex qB = Complex.FromAngle(_aB);

            _rA = -Complex.Multiply(ref _localCenterA, ref qA);
            _rB = -Complex.Multiply(ref _localCenterB, ref qB);

            InitializeLinearAndAngularMass();

            _linearError = _cB + _rB - _cA - _rA - Complex.Multiply(ref _linearOffset, ref qA);
            _angularError = _aB - _aA - _angularOffset;

            WarmStartFrictionImpulses(ref data);
        }

        /// <summary>
        ///     Gets the angular error bias for the current velocity solve.
        /// </summary>
        /// <param name="invH">The inverse delta time.</param>
        /// <returns>The angular bias.</returns>
        protected override float GetAngularBias(float invH) => invH * CorrectionFactor * _angularError;

        /// <summary>
        ///     Gets the linear error bias for the current velocity solve.
        /// </summary>
        /// <param name="invH">The inverse delta time.</param>
        /// <returns>The linear bias.</returns>
        protected override Vector2F GetLinearBias(float invH) => invH * CorrectionFactor * _linearError;

        /// <summary>
        /// Solves the angular friction using the specified w a
        /// </summary>
        /// <param name="wA">The </param>
        /// <param name="wB">The </param>
        /// <param name="iA">The </param>
        /// <param name="iB">The </param>
        /// <param name="h">The </param>
        /// <param name="invH">The inv</param>
        internal void SolveAngularFriction(ref float wA, ref float wB, float iA, float iB, float h, float invH)
            => SolveAngularFrictionCore(ref wA, ref wB, iA, iB, h, invH * CorrectionFactor * _angularError);

        /// <summary>
        /// Solves the linear friction using the specified v a
        /// </summary>
        /// <param name="vA">The </param>
        /// <param name="wA">The </param>
        /// <param name="vB">The </param>
        /// <param name="wB">The </param>
        /// <param name="mA">The </param>
        /// <param name="mB">The </param>
        /// <param name="iA">The </param>
        /// <param name="iB">The </param>
        /// <param name="h">The </param>
        /// <param name="invH">The inv</param>
        internal void SolveLinearFriction(ref Vector2F vA, ref float wA, ref Vector2F vB, ref float wB, float mA,
            float mB, float iA, float iB, float h, float invH)
            => SolveLinearFrictionCore(ref vA, ref wA, ref vB, ref wB, mA, mB, iA, iB, h,
                invH * CorrectionFactor * _linearError);
    }
}
