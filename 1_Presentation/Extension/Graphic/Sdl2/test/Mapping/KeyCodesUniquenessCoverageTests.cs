// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:KeyCodesUniquenessCoverageTests.cs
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
using Alis.Extension.Graphic.Sdl2.Mapping;
using Xunit;

namespace Alis.Extension.Graphic.Sdl2.Test.Mapping
{
    /// <summary>
    ///     Verifies the consistency of every defined <see cref="KeyCodes" /> member.
    /// </summary>
    public class KeyCodesUniquenessCoverageTests
    {
        /// <summary>
        ///     Verifies every declared key code maps to a unique underlying integer value.
        /// </summary>
        [Fact]
        public void ShouldDefineUniqueIntegerValuesForAllMembers()
        {
            KeyCodes[] values = Enum.GetValues<KeyCodes>();
            HashSet<int> seen = new HashSet<int>();

            foreach (KeyCodes value in values)
            {
                Assert.True(seen.Add((int) value), $"Duplicate key code value {(int) value}.");
            }

            Assert.NotEmpty(values);
        }

        /// <summary>
        ///     Verifies every declared key code round-trips through its integer representation.
        /// </summary>
        [Fact]
        public void ShouldRoundTripEveryMemberThroughIntegerCast()
        {
            foreach (KeyCodes value in Enum.GetValues<KeyCodes>())
            {
                Assert.Equal(value, (KeyCodes) (int) value);
                Assert.True(Enum.IsDefined(value));
            }
        }
    }
}
