// --------------------------------------------------------------------------
//  File:GameObjectCommitExceptionCoverageTest.cs
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Xunit;

namespace Alis.Core.Ecs.Test
{
    /// <summary>
    ///     Exception contract coverage for GameObject helpers.
    /// </summary>
    public class GameObjectCommitExceptionCoverageTest
    {
        /// <summary>
        ///     Tests that Throw_EntityIsDead throws the documented invalid operation exception.
        /// </summary>
        [Fact]
        public void Throw_EntityIsDead_ShouldThrowInvalidOperationException()
        {
            InvalidOperationException exception =
                Assert.Throws<InvalidOperationException>(() => GameObject.Throw_EntityIsDead());

            Assert.Equal("GameObject is dead.", exception.Message);
        }
    }
}
