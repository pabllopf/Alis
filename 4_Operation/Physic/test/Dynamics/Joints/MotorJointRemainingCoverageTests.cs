// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:MotorJointRemainingCoverageTests.cs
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
using Alis.Core.Physic.Dynamics;
using Alis.Core.Physic.Dynamics.Joints;
using Xunit;

namespace Alis.Core.Physic.Test.Dynamics.Joints
{
    /// <summary>
    ///     The motor joint remaining coverage tests class
    /// </summary>
    public class MotorJointRemainingCoverageTests
    {
        /// <summary>
        ///     Tests that solve angular friction applies bias from the angular error
        /// </summary>
        [Fact]
        public void SolveAngularFriction_WithAngularError_AppliesImpulse()
        {
            Body bodyA = new Body();
            Body bodyB = new Body();
            MotorJoint joint = new MotorJoint(bodyA, bodyB)
            {
                MaxTorque = 1000.0f,
                AngularOffset = 0.5f
            };
            joint._angularError = 1.0f;
            joint._angularMass = 2.0f;

            float wA = 0.0f;
            float wB = 0.0f;
            joint.SolveAngularFriction(ref wA, ref wB, 1.0f, 1.0f, 1.0f / 60.0f, 60.0f);

            Assert.NotEqual(0.0f, joint._angularImpulse);
            Assert.NotEqual(wA, wB);
        }

        /// <summary>
        ///     Tests that solve linear friction applies bias from the linear error
        /// </summary>
        [Fact]
        public void SolveLinearFriction_WithLinearError_AppliesImpulse()
        {
            Body bodyA = new Body();
            Body bodyB = new Body();
            MotorJoint joint = new MotorJoint(bodyA, bodyB)
            {
                MaxForce = 1000.0f
            };
            bodyA.GetIslandIndex = 0;
            bodyB.GetIslandIndex = 1;
            bodyA.Sweep = new Sweep { LocalCenter = Vector2F.Zero };
            bodyB.Sweep = new Sweep { LocalCenter = Vector2F.Zero };
            bodyA.InvMass = 1.0f;
            bodyB.InvMass = 1.0f;
            bodyA.InvI = 1.0f;
            bodyB.InvI = 1.0f;

            SolverData data = new SolverData
            {
                Step = new TimeStep { Dt = 1.0f / 60.0f, DtRatio = 1.0f, InvDt = 60.0f, WarmStarting = false },
                Positions = new SolverPosition[2]
                {
                    new SolverPosition { C = Vector2F.Zero, A = 0.0f },
                    new SolverPosition { C = Vector2F.Zero, A = 0.0f }
                },
                Velocities = new SolverVelocity[2]
                {
                    new SolverVelocity { V = Vector2F.Zero, W = 0.0f },
                    new SolverVelocity { V = Vector2F.Zero, W = 0.0f }
                }
            };
            joint.InitVelocityConstraints(ref data);
            joint.WorldAnchorA = new Vector2F(1.0f, 0.0f);

            Vector2F vA = Vector2F.Zero;
            float wA = 0.0f;
            Vector2F vB = Vector2F.Zero;
            float wB = 0.0f;
            joint.SolveLinearFriction(ref vA, ref wA, ref vB, ref wB, 1.0f, 1.0f, 1.0f, 1.0f,
                1.0f / 60.0f, 60.0f);

            Assert.NotEqual(Vector2F.Zero, joint.GetReactionForce(60.0f));
        }
    }
}
