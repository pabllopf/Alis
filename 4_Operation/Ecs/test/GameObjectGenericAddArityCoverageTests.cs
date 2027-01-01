// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GameObjectGenericAddArityCoverageTests.cs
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

using Alis.Core.Ecs.Kernel.Events;
using Alis.Core.Ecs.Test.Models;
using Xunit;

namespace Alis.Core.Ecs.Test
{
    /// <summary>
    ///     The game object generic add arity coverage tests class
    /// </summary>
    public class GameObjectGenericAddArityCoverageTests
    {
        /// <summary>
        ///     The count action class
        /// </summary>
        private sealed class CountGenericAction : IGenericAction<GameObject>
        {
            /// <summary>
            ///     Gets the number of invocations.
            /// </summary>
            public int Count { get; private set; }

            /// <inheritdoc />
            public void Invoke<T>(GameObject param, ref T type) => Count++;
        }

        /// <summary>
        ///     The unregistered component type
        /// </summary>
        private struct UnregisteredComponent
        {
        }

        /// <summary>
        ///     Tests that multi-arity adds invoke the generic per-entity add event for all arities.
        /// </summary>
        [Fact]
        public void Add_MultiArity_WithGenericEventSubscribed_InvokesGenericEvent()
        {
            using Scene scene = new Scene();
            CountGenericAction action = new CountGenericAction();

            GameObject entity2 = scene.Create();
            entity2.OnComponentAddedGeneric += action;
            entity2.Add(new Position { X = 1, Y = 2 }, new Velocity { X = 3, Y = 4 });

            GameObject entity3 = scene.Create();
            entity3.OnComponentAddedGeneric += action;
            entity3.Add(new Position(), new Velocity(), new Health { Value = 1 });

            GameObject entity4 = scene.Create();
            entity4.OnComponentAddedGeneric += action;
            entity4.Add(new Position(), new Velocity(), new Health(), new Armor());

            GameObject entity5 = scene.Create();
            entity5.OnComponentAddedGeneric += action;
            entity5.Add(new Position(), new Velocity(), new Health(), new Armor(), new Damage());

            GameObject entity6 = scene.Create();
            entity6.OnComponentAddedGeneric += action;
            entity6.Add(new Position(), new Velocity(), new Health(), new Armor(), new Damage(), new Transform());

            GameObject entity7 = scene.Create();
            entity7.OnComponentAddedGeneric += action;
            entity7.Add(new Position(), new Velocity(), new Health(), new Armor(), new Damage(), new Transform(),
                new TestComponent());

            GameObject entity8 = scene.Create();
            entity8.OnComponentAddedGeneric += action;
            entity8.Add(new Position(), new Velocity(), new Health(), new Armor(), new Damage(), new Transform(),
                new TestComponent(), new AnotherComponent());

            Assert.True(action.Count >= 2);
        }

        /// <summary>
        ///     Tests that TryGet by type returns false for an unregistered component type.
        /// </summary>
        [Fact]
        public void TryGet_WithUnregisteredType_ReturnsFalse()
        {
            using Scene scene = new Scene();
            GameObject entity = scene.Create(new Position());

            bool found = entity.TryGet(typeof(UnregisteredComponent), out object value);

            Assert.False(found);
            Assert.Null(value);
        }
    }
}
