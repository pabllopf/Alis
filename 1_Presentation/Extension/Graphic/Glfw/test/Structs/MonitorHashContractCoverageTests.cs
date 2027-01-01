// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:MonitorHashContractCoverageTests.cs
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

using System.Collections.Generic;
using Alis.Extension.Graphic.Glfw.Structs;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test.Structs
{
    /// <summary>
    ///     Verifies the value equality and hash-set contract of <see cref="Monitor" />.
    /// </summary>
    public class MonitorHashContractCoverageTests
    {
        /// <summary>
        ///     Verifies default, None and explicitly constructed monitors collapse to a single hash-set entry.
        /// </summary>
        [Fact]
        public void ShouldTreatDefaultAndNoneMonitorsAsSingleHashSetEntry()
        {
            HashSet<Monitor> set = new HashSet<Monitor>();

            Assert.True(set.Add(Monitor.None));
            Assert.False(set.Add(default(Monitor)));
            Assert.False(set.Add(new Monitor()));

            Assert.Single(set);
            Assert.Contains(new Monitor(), set);
        }

        /// <summary>
        ///     Verifies object equality, typed equality and hash codes stay consistent across default monitors.
        /// </summary>
        [Fact]
        public void ShouldKeepEqualitySurfacesConsistentForDefaultMonitors()
        {
            Monitor left = default;
            Monitor right = new Monitor();

            Assert.True(left.Equals(right));
            Assert.True(left.Equals((object) right));
            Assert.True(object.Equals(left, right));
            Assert.Equal(left.GetHashCode(), right.GetHashCode());
            Assert.Equal(left.ToString(), right.ToString());
        }
    }
}
