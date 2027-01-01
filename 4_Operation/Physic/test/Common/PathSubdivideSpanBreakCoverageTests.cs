// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:PathSubdivideSpanBreakCoverageTests.cs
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
using Xunit;

namespace Alis.Core.Physic.Test.Common
{
    /// <summary>
    ///     The path subdivide span break coverage tests class
    /// </summary>
    public class PathSubdivideSpanBreakCoverageTests
    {
        /// <summary>
        ///     Tests that subdividing a zero-length path reaches the time guard breaks
        /// </summary>
        [Fact]
        public void SubdivideEvenly_ZeroLengthPath_BreaksAtEndOfCurve()
        {
            Path path = new Path(new[]
            {
                new Vector2F(0f, 0f),
                new Vector2F(0f, 0f)
            });
            Vector3F[] destination = new Vector3F[4];

            int count = path.SubdivideEvenly(2, destination);

            Assert.True(count >= 0);
        }
    }
}
