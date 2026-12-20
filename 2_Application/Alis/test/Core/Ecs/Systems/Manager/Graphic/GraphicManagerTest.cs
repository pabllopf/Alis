// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GraphicManagerTest.cs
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
using Alis.Core.Ecs.Systems.Configuration;
using Alis.Core.Ecs.Systems.Manager.Graphic;
using Alis.Core.Ecs.Systems.Scope;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Manager.Graphic
{
    /// <summary>
    ///     Tests for the <see cref="GraphicManager" /> key-state computation methods.
    /// </summary>
    public class GraphicManagerTest
    {
        /// <summary>
        ///     Tests that ComputePressedKeys returns keys in newKeys but not in currentKeys.
        /// </summary>
        [Fact]
        public void ComputePressedKeys_NewKeysOnly_ReturnsAll()
        {
            HashSet<ConsoleKey> newKeys = new HashSet<ConsoleKey> { ConsoleKey.A, ConsoleKey.B };
            HashSet<ConsoleKey> currentKeys = new HashSet<ConsoleKey>();
            HashSet<ConsoleKey> result = new HashSet<ConsoleKey>();

            GraphicManager.ComputePressedKeys(newKeys, currentKeys, result);

            Assert.Equal(2, result.Count);
            Assert.Contains(ConsoleKey.A, result);
            Assert.Contains(ConsoleKey.B, result);
        }

        /// <summary>
        ///     Tests that ComputePressedKeys excludes keys already in currentKeys.
        /// </summary>
        [Fact]
        public void ComputePressedKeys_KeysAlreadyHeld_NotIncluded()
        {
            HashSet<ConsoleKey> newKeys = new HashSet<ConsoleKey> { ConsoleKey.A, ConsoleKey.B };
            HashSet<ConsoleKey> currentKeys = new HashSet<ConsoleKey> { ConsoleKey.A };
            HashSet<ConsoleKey> result = new HashSet<ConsoleKey>();

            GraphicManager.ComputePressedKeys(newKeys, currentKeys, result);

            Assert.Single(result);
            Assert.Contains(ConsoleKey.B, result);
            Assert.DoesNotContain(ConsoleKey.A, result);
        }

        /// <summary>
        ///     Tests that ComputePressedKeys returns empty when no new keys.
        /// </summary>
        [Fact]
        public void ComputePressedKeys_NoNewKeys_ReturnsEmpty()
        {
            HashSet<ConsoleKey> newKeys = new HashSet<ConsoleKey>();
            HashSet<ConsoleKey> currentKeys = new HashSet<ConsoleKey> { ConsoleKey.A };
            HashSet<ConsoleKey> result = new HashSet<ConsoleKey>();

            GraphicManager.ComputePressedKeys(newKeys, currentKeys, result);

            Assert.Empty(result);
        }

        /// <summary>
        ///     Tests that ComputeHeldKeys returns keys present in both sets.
        /// </summary>
        [Fact]
        public void ComputeHeldKeys_OverlappingKeys_ReturnsIntersection()
        {
            HashSet<ConsoleKey> newKeys = new HashSet<ConsoleKey> { ConsoleKey.A, ConsoleKey.B, ConsoleKey.C };
            HashSet<ConsoleKey> currentKeys = new HashSet<ConsoleKey> { ConsoleKey.A, ConsoleKey.B };
            HashSet<ConsoleKey> result = new HashSet<ConsoleKey>();

            GraphicManager.ComputeHeldKeys(newKeys, currentKeys, result);

            Assert.Equal(2, result.Count);
            Assert.Contains(ConsoleKey.A, result);
            Assert.Contains(ConsoleKey.B, result);
        }

        /// <summary>
        ///     Tests that ComputeHeldKeys returns empty when no overlap.
        /// </summary>
        [Fact]
        public void ComputeHeldKeys_NoOverlap_ReturnsEmpty()
        {
            HashSet<ConsoleKey> newKeys = new HashSet<ConsoleKey> { ConsoleKey.A };
            HashSet<ConsoleKey> currentKeys = new HashSet<ConsoleKey> { ConsoleKey.B };
            HashSet<ConsoleKey> result = new HashSet<ConsoleKey>();

            GraphicManager.ComputeHeldKeys(newKeys, currentKeys, result);

            Assert.Empty(result);
        }

        /// <summary>
        ///     Tests that ComputeHeldKeys returns empty when both sets empty.
        /// </summary>
        [Fact]
        public void ComputeHeldKeys_BothEmpty_ReturnsEmpty()
        {
            HashSet<ConsoleKey> newKeys = new HashSet<ConsoleKey>();
            HashSet<ConsoleKey> currentKeys = new HashSet<ConsoleKey>();
            HashSet<ConsoleKey> result = new HashSet<ConsoleKey>();

            GraphicManager.ComputeHeldKeys(newKeys, currentKeys, result);

            Assert.Empty(result);
        }

        /// <summary>
        ///     Tests that ComputeReleasedKeys returns keys released since last frame.
        /// </summary>
        [Fact]
        public void ComputeReleasedKeys_KeysNoLongerPressed_ReturnsReleased()
        {
            HashSet<ConsoleKey> currentKeys = new HashSet<ConsoleKey> { ConsoleKey.A, ConsoleKey.B };
            HashSet<ConsoleKey> newKeys = new HashSet<ConsoleKey> { ConsoleKey.A };
            HashSet<ConsoleKey> result = new HashSet<ConsoleKey>();

            GraphicManager.ComputeReleasedKeys(currentKeys, newKeys, result);

            Assert.Single(result);
            Assert.Contains(ConsoleKey.B, result);
        }

        /// <summary>
        ///     Tests that ComputeReleasedKeys returns empty when no keys released.
        /// </summary>
        [Fact]
        public void ComputeReleasedKeys_AllKeysStillHeld_ReturnsEmpty()
        {
            HashSet<ConsoleKey> currentKeys = new HashSet<ConsoleKey> { ConsoleKey.A, ConsoleKey.B };
            HashSet<ConsoleKey> newKeys = new HashSet<ConsoleKey> { ConsoleKey.A, ConsoleKey.B };
            HashSet<ConsoleKey> result = new HashSet<ConsoleKey>();

            GraphicManager.ComputeReleasedKeys(currentKeys, newKeys, result);

            Assert.Empty(result);
        }

        /// <summary>
        ///     Tests that ComputeReleasedKeys returns all current keys when newKeys is empty.
        /// </summary>
        [Fact]
        public void ComputeReleasedKeys_NoNewKeys_ReturnsAll()
        {
            HashSet<ConsoleKey> currentKeys = new HashSet<ConsoleKey> { ConsoleKey.A, ConsoleKey.B };
            HashSet<ConsoleKey> newKeys = new HashSet<ConsoleKey>();
            HashSet<ConsoleKey> result = new HashSet<ConsoleKey>();

            GraphicManager.ComputeReleasedKeys(currentKeys, newKeys, result);

            Assert.Equal(2, result.Count);
            Assert.Contains(ConsoleKey.A, result);
            Assert.Contains(ConsoleKey.B, result);
        }

        /// <summary>
        ///     Tests that all three methods work together correctly.
        /// </summary>
        [Fact]
        public void KeyStateComputation_EndToEnd_Consistent()
        {
            HashSet<ConsoleKey> prevKeys = new HashSet<ConsoleKey> { ConsoleKey.A, ConsoleKey.B };
            HashSet<ConsoleKey> newKeys = new HashSet<ConsoleKey> { ConsoleKey.B, ConsoleKey.C };
            HashSet<ConsoleKey> pressed = new HashSet<ConsoleKey>();
            HashSet<ConsoleKey> held = new HashSet<ConsoleKey>();
            HashSet<ConsoleKey> released = new HashSet<ConsoleKey>();

            GraphicManager.ComputePressedKeys(newKeys, prevKeys, pressed);
            GraphicManager.ComputeHeldKeys(newKeys, prevKeys, held);
            GraphicManager.ComputeReleasedKeys(prevKeys, newKeys, released);

            Assert.Single(pressed);
            Assert.Contains(ConsoleKey.C, pressed);

            Assert.Single(held);
            Assert.Contains(ConsoleKey.B, held);

            Assert.Single(released);
            Assert.Contains(ConsoleKey.A, released);
        }

        /// <summary>
        ///     Tests that UpdateKeyTimestamps does not throw with empty key sets.
        /// </summary>
        [Fact]
        public void UpdateKeyTimestamps_EmptySets_DoesNotThrow()
        {
            Context context = new Context(new Setting());
            GraphicManager manager = new GraphicManager(context);
            HashSet<ConsoleKey> empty = new HashSet<ConsoleKey>();
            DateTime now = new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc);

            Exception ex = Record.Exception(() => manager.UpdateKeyTimestamps(empty, empty, now));

            Assert.Null(ex);
        }

        /// <summary>
        ///     Tests that UpdateKeyTimestamps does not throw with pressed keys.
        /// </summary>
        [Fact]
        public void UpdateKeyTimestamps_PressedKeys_DoesNotThrow()
        {
            Context context = new Context(new Setting());
            GraphicManager manager = new GraphicManager(context);
            HashSet<ConsoleKey> pressed = new HashSet<ConsoleKey> { ConsoleKey.A, ConsoleKey.B };
            HashSet<ConsoleKey> released = new HashSet<ConsoleKey>();
            DateTime now = new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc);

            Exception ex = Record.Exception(() => manager.UpdateKeyTimestamps(pressed, released, now));

            Assert.Null(ex);
        }

        /// <summary>
        ///     Tests that UpdateKeyTimestamps does not throw with released keys.
        /// </summary>
        [Fact]
        public void UpdateKeyTimestamps_ReleasedKeys_DoesNotThrow()
        {
            Context context = new Context(new Setting());
            GraphicManager manager = new GraphicManager(context);
            HashSet<ConsoleKey> pressed = new HashSet<ConsoleKey>();
            HashSet<ConsoleKey> released = new HashSet<ConsoleKey> { ConsoleKey.C, ConsoleKey.D };
            DateTime now = new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc);

            Exception ex = Record.Exception(() => manager.UpdateKeyTimestamps(pressed, released, now));

            Assert.Null(ex);
        }

        /// <summary>
        ///     Tests that UpdateKeyTimestamps does not throw with both pressed and released keys.
        /// </summary>
        [Fact]
        public void UpdateKeyTimestamps_PressedAndReleased_DoesNotThrow()
        {
            Context context = new Context(new Setting());
            GraphicManager manager = new GraphicManager(context);
            HashSet<ConsoleKey> pressed = new HashSet<ConsoleKey> { ConsoleKey.A, ConsoleKey.B };
            HashSet<ConsoleKey> released = new HashSet<ConsoleKey> { ConsoleKey.C, ConsoleKey.D };
            DateTime now = new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc);

            Exception ex = Record.Exception(() => manager.UpdateKeyTimestamps(pressed, released, now));

            Assert.Null(ex);
        }

        /// <summary>
        ///     Tests that ProcessKeyEventForComponent does not throw when the type does not implement any key interface.
        /// </summary>
        [Fact]
        public void ProcessKeyEventForComponent_NoMatchingInterface_DoesNotThrow()
        {
            Context context = new Context(new Setting());
            GraphicManager manager = new GraphicManager(context);
            HashSet<ConsoleKey> empty = new HashSet<ConsoleKey>();
            DateTime now = new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc);

            Exception ex = Record.Exception(() =>
                manager.ProcessKeyEventForComponent(typeof(object), default, empty, empty, empty, now));

            Assert.Null(ex);
        }

        /// <summary>
        ///     Tests that ProcessKeyEventForComponent does not throw with empty key sets.
        /// </summary>
        [Fact]
        public void ProcessKeyEventForComponent_EmptyKeys_DoesNotThrow()
        {
            Context context = new Context(new Setting());
            GraphicManager manager = new GraphicManager(context);
            HashSet<ConsoleKey> empty = new HashSet<ConsoleKey>();
            DateTime now = new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc);

            Exception ex = Record.Exception(() =>
                manager.ProcessKeyEventForComponent(typeof(object), default, empty, empty, empty, now));

            Assert.Null(ex);
        }

        /// <summary>
        ///     Tests that ProcessKeyEventForComponent does not throw with non-empty key sets but no matching interface.
        /// </summary>
        [Fact]
        public void ProcessKeyEventForComponent_KeysProvidedNoInterface_DoesNotThrow()
        {
            Context context = new Context(new Setting());
            GraphicManager manager = new GraphicManager(context);
            HashSet<ConsoleKey> pressed = new HashSet<ConsoleKey> { ConsoleKey.A };
            HashSet<ConsoleKey> held = new HashSet<ConsoleKey> { ConsoleKey.B };
            HashSet<ConsoleKey> released = new HashSet<ConsoleKey> { ConsoleKey.C };
            DateTime now = new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc);

            Exception ex = Record.Exception(() =>
                manager.ProcessKeyEventForComponent(typeof(string), default, pressed, held, released, now));

            Assert.Null(ex);
        }
    }
}
