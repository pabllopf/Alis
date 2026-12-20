// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:KeyEventInfoTest.cs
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
using Xunit;

namespace Alis.Core.Aspect.Fluent.Test
{
    /// <summary>
    ///     Unit tests for the KeyEventInfo struct.
    ///     Covers construction, field assignment, and edge cases.
    /// </summary>
    public class KeyEventInfoTest
    {
        /// <summary>
        ///     Tests that the struct is constructed with the correct values.
        /// </summary>
        [Fact]
        public void Constructor_AssignsFieldsCorrectly()
        {
            ConsoleKey key = ConsoleKey.A;
            DateTime timestamp = new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            TimeSpan duration = TimeSpan.FromSeconds(2);
            KeyEventInfo info = new KeyEventInfo(key, timestamp, duration);
            Assert.Equal(key, info.Key);
            Assert.Equal(timestamp, info.Timestamp);
            Assert.Equal(duration, info.HoldDuration);
        }

        /// <summary>
        ///     Tests edge cases for the struct fields.
        /// </summary>
        [Fact]
        public void Constructor_AllowsExtremeValues()
        {
            KeyEventInfo info = new KeyEventInfo(ConsoleKey.Z, DateTime.MinValue, TimeSpan.Zero);
            Assert.Equal(ConsoleKey.Z, info.Key);
            Assert.Equal(DateTime.MinValue, info.Timestamp);
            Assert.Equal(TimeSpan.Zero, info.HoldDuration);
            Assert.Equal(KeyModifiers.None, info.Modifiers);
            Assert.False(info.Shift);
            Assert.False(info.Control);
            Assert.False(info.Alt);
        }

        /// <summary>
        ///     Tests that keyboard modifiers are stored and exposed through the convenience flags.
        /// </summary>
        [Fact]
        public void Constructor_WithModifiers_ExposesFlags()
        {
            KeyEventInfo info = new KeyEventInfo(ConsoleKey.A, DateTime.MinValue, TimeSpan.Zero, KeyModifiers.Shift | KeyModifiers.Control);
            Assert.Equal(KeyModifiers.Shift | KeyModifiers.Control, info.Modifiers);
            Assert.True(info.Shift);
            Assert.True(info.Control);
            Assert.False(info.Alt);
        }
    }
}