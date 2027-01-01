// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:WindowEqualityContractCoverageTests.cs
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
using System.Collections.Generic;
using Alis.Extension.Graphic.Glfw.Structs;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test.Structs
{
    /// <summary>
    ///     Verifies the value equality and hash collection contract of <see cref="Window" />.
    /// </summary>
    public class WindowEqualityContractCoverageTests
    {
        /// <summary>
        ///     Verifies windows with different handles compare unequal through every equality surface.
        /// </summary>
        [Fact]
        public void DifferentHandles_ReportUnequalAcrossEqualitySurfaces()
        {
            Window first = new Window(new IntPtr(101));
            Window second = new Window(new IntPtr(202));

            Assert.False(first.Equals(second));
            Assert.False(first.Equals((object) second));
            Assert.False(first == second);
            Assert.True(first != second);
        }

        /// <summary>
        ///     Verifies a hash set collapses equal handles and keeps distinct handles.
        /// </summary>
        [Fact]
        public void HashSet_WithWindowKeys_UsesHandleValueEquality()
        {
            HashSet<Window> windows = new HashSet<Window>();

            Assert.True(windows.Add(new Window(new IntPtr(303))));
            Assert.False(windows.Add(new Window(new IntPtr(303))));
            Assert.True(windows.Add(new Window(new IntPtr(404))));

            Assert.Equal(2, windows.Count);
            Assert.Contains(new Window(new IntPtr(404)), windows);
        }
    }
}
