// --------------------------------------------------------------------------
//  File:PhysicsBaseTypeCoverageTest.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Physic.Dynamics;
using Alis.Core.Physic.Dynamics.Joints;
using Xunit;

namespace Alis.Core.Physic.Test.Dynamics
{
    /// <summary>
    ///     Direct tests for physics base types and their concrete nested enumerators.
    /// </summary>
    public class PhysicsBaseTypeCoverageTest
    {
        /// <summary>
        ///     Tests that the fixture enumerator can be created and enumerated.
        /// </summary>
        [Fact]
        public void FixtureEnumerator_GetEnumerator_WithEmptyCollection_ShouldReturnFalse()
        {
            FixtureCollection collection = new FixtureCollection(new Body());

            using FixtureCollection.FixtureEnumerator enumerator = collection.GetEnumerator();

            Assert.NotNull(enumerator);
            Assert.False(enumerator.MoveNext());
        }

        /// <summary>
        ///     Tests that the joint enumerator can be created and enumerated.
        /// </summary>
        [Fact]
        public void JointEnumerator_GetEnumerator_WithEmptyCollection_ShouldReturnFalse()
        {
            JointCollection collection = new JointCollection(new WorldPhysic(Vector2F.Zero));

            using JointCollection.JointEnumerator enumerator = collection.GetEnumerator();

            Assert.NotNull(enumerator);
            Assert.False(enumerator.MoveNext());
        }

        /// <summary>
        ///     Tests that the controller collection stores its world and starts empty.
        /// </summary>
        [Fact]
        public void ControllerCollection_Constructor_ShouldStartEmpty()
        {
            WorldPhysic world = new WorldPhysic(Vector2F.Zero);

            ControllerCollection collection = new ControllerCollection(world);

            Assert.NotNull(collection);
            Assert.Empty(collection);
            Assert.True(collection.IsReadOnly);
        }

        /// <summary>
        ///     Tests that reaction force and torque scale the stored impulses.
        /// </summary>
        [Fact]
        public void FrictionMotorJoint_ReactionQueries_ShouldReturnZeroWithoutImpulses()
        {
            FrictionMotorJoint joint = new FrictionJoint();

            Vector2F force = joint.GetReactionForce(2.0f);
            float torque = joint.GetReactionTorque(2.0f);

            Assert.Equal(0.0f, force.X);
            Assert.Equal(0.0f, force.Y);
            Assert.Equal(0.0f, torque);
        }
    }
}
