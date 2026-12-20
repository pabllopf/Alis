// --------------------------------------------------------------------------
//  File:CollectionEnumeratorCoverageTest.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Physic.Controllers;
using Alis.Core.Physic.Dynamics;
using Xunit;

namespace Alis.Core.Physic.Test.Dynamics
{
    /// <summary>
    ///     Direct tests for the shared collection enumerator base class.
    /// </summary>
    public class CollectionEnumeratorCoverageTest
    {
        /// <summary>
        ///     Tests that the base enumerator advances, exposes current and disposes.
        /// </summary>
        [Fact]
        public void MoveNext_Dispose_WithBaseReference_ShouldEnumerateAndDispose()
        {
            WorldPhysic world = new WorldPhysic(Vector2F.Zero);
            GravityController controller = new GravityController(1.0f);
            world.Add(controller);

            CollectionEnumerator<Controller, ControllerCollection> enumerator = world.ControllerList.GetEnumerator();

            Assert.True(enumerator.MoveNext());
            Assert.Same(controller, enumerator.Current);
            Assert.False(enumerator.MoveNext());

            enumerator.Dispose();
        }

        /// <summary>
        ///     Tests that MoveNext throws when the underlying collection changes.
        /// </summary>
        [Fact]
        public void MoveNext_WhenCollectionModified_ShouldThrowInvalidOperationException()
        {
            WorldPhysic world = new WorldPhysic(Vector2F.Zero);
            world.Add(new GravityController(1.0f));
            CollectionEnumerator<Controller, ControllerCollection> enumerator = world.ControllerList.GetEnumerator();

            world.Add(new GravityController(2.0f));

            Assert.Throws<InvalidOperationException>(() => enumerator.MoveNext());
            enumerator.Dispose();
        }
    }
}
