// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:VerticesRemainingCoverageTests.cs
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
    ///     The vertices remaining coverage tests class
    /// </summary>
    public class VerticesRemainingCoverageTests
    {
#if !NETSTANDARD2_0
        /// <summary>
        ///     Tests that as span returns vertex data
        /// </summary>
        [Fact]
        public void AsSpan_ReturnsVertexData()
        {
            Vertices vertices = new Vertices();
            vertices.Add(new Vector2F(1, 2));
            vertices.Add(new Vector2F(3, 4));

            System.Span<Vector2F> span = vertices.AsSpan();

            Assert.Equal(2, span.Length);
            Assert.Equal(1, span[0].X);
            Assert.Equal(3, span[1].X);
        }

        /// <summary>
        ///     Tests that as read only span returns vertex data
        /// </summary>
        [Fact]
        public void AsReadOnlySpan_ReturnsVertexData()
        {
            Vertices vertices = new Vertices();
            vertices.Add(new Vector2F(1, 2));
            vertices.Add(new Vector2F(3, 4));

            System.ReadOnlySpan<Vector2F> span = vertices.AsReadOnlySpan();

            Assert.Equal(2, span.Length);
            Assert.Equal(1, span[0].X);
            Assert.Equal(3, span[1].X);
        }
#endif
    }
}
