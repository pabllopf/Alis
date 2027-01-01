// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:UpdateLoopZeroLengthCoverageTests.cs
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

using Alis.Core.Aspect.Fluent.Components;
using Alis.Core.Ecs.Kernel;
using Alis.Core.Ecs.Updating.Runners;
using Xunit;

namespace Alis.Core.Ecs.Test.Updating.Runners
{
    /// <summary>
    ///     The five argument update component.
    /// </summary>
    internal struct FiveArgUpdateZeroLength : IOnUpdate<int, int, int, int, int>
    {
        /// <inheritdoc />
        public void Update(IGameObject gameObject, ref int arg1, ref int arg2, ref int arg3, ref int arg4, ref int arg5)
        {
        }
    }

    /// <summary>
    ///     The update loop zero length coverage tests class
    /// </summary>
    public class UpdateLoopZeroLengthCoverageTests
    {
        /// <summary>
        ///     Tests that the five-argument update loop returns early for non-positive lengths.
        /// </summary>
        [Fact]
        public void Run_FiveArguments_WithZeroLength_ReturnsWithoutUpdating()
        {
            GameObjectIdOnly ids = default;
            FiveArgUpdateZeroLength component = default;
            int arg1 = 0;
            int arg2 = 0;
            int arg3 = 0;
            int arg4 = 0;
            int arg5 = 0;
            GameObject gameObject = default;

            UpdateLoop.Run<FiveArgUpdateZeroLength, int, int, int, int, int>(
                ref ids, ref component, ref arg1, ref arg2, ref arg3, ref arg4, ref arg5, 0, gameObject);

            Assert.Equal(0, ids.ID);
        }
    }
}
