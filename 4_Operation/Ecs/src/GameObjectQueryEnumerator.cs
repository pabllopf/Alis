// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GameObjectQueryEnumerator.cs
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

using System.Runtime.InteropServices;
using Alis.Core.Ecs.Kernel;
using Alis.Core.Ecs.Systems;

namespace Alis.Core.Ecs
{
    /// <summary>
    ///     The gameObject query enumerator
    /// </summary>
    public ref struct GameObjectQueryEnumerator<T1>
    {
        /// <summary>
        /// The query core
        /// </summary>
        private QueryEnumeratorCore _queryCore;

        /// <summary>
        ///     Initializes a new instance of the <see cref="GameObjectQueryEnumerator" /> class
        /// </summary>
        /// <param name="query">The query</param>
        public GameObjectQueryEnumerator(Query query)
        {
            _queryCore = new QueryEnumeratorCore(query);
        }

        /// <summary>
        ///     The current tuple of component references and the <see cref="GameObject" /> instance.
        /// </summary>
        public GameObjectRefTuple<T1> Current => new GameObjectRefTuple<T1>
            {
                GameObject = _queryCore._entityIds[_queryCore._componentIndex].ToEntity(_queryCore._scene),
                Item1 = _queryCore.GetComponentRef<T1>()
            };

        /// <summary>
        ///     Indicates to the scene that this enumeration is finished; the scene might allow structual changes after this.
        /// </summary>
        public void Dispose()
        {
            _queryCore.Dispose();
        }

        /// <summary>
        ///     Moves to the next gameObject and its components in this enumeration.
        /// </summary>
        public bool MoveNext() => _queryCore.MoveNextGameObject<T1>();
    }

    /// <summary>
    ///     The gameObject query enumerator
    /// </summary>
    public ref struct GameObjectQueryEnumerator<T1, T2>
    {
        /// <summary>
        /// The query core
        /// </summary>
        private QueryEnumeratorCore _queryCore;

        /// <summary>
        ///     Initializes a new instance of the <see cref="GameObjectQueryEnumerator" /> class
        /// </summary>
        /// <param name="query">The query</param>
        public GameObjectQueryEnumerator(Query query)
        {
            _queryCore = new QueryEnumeratorCore(query);
        }

        /// <summary>
        ///     The current tuple of component references and the <see cref="GameObject" /> instance.
        /// </summary>
        public GameObjectRefTuple<T1, T2> Current => new GameObjectRefTuple<T1, T2>
            {
                GameObject = _queryCore._entityIds[_queryCore._componentIndex].ToEntity(_queryCore._scene),
                Item1 = _queryCore.GetComponentRef<T1>(),
                Item2 = _queryCore.GetComponentRef<T2>()
            };

        /// <summary>
        ///     Indicates to the scene that this enumeration is finished; the scene might allow structual changes after this.
        /// </summary>
        public void Dispose()
        {
            _queryCore.Dispose();
        }

        /// <summary>
        ///     Moves to the next gameObject and its components in this enumeration.
        /// </summary>
        public bool MoveNext() => _queryCore.MoveNextGameObject<T1>();
    }

    /// <summary>
    ///     The gameObject query enumerator
    /// </summary>
    public ref struct GameObjectQueryEnumerator<T1, T2, T3>
    {
        /// <summary>
        /// The query core
        /// </summary>
        private QueryEnumeratorCore _queryCore;

        /// <summary>
        ///     Initializes a new instance of the <see cref="GameObjectQueryEnumerator" /> class
        /// </summary>
        /// <param name="query">The query</param>
        public GameObjectQueryEnumerator(Query query)
        {
            _queryCore = new QueryEnumeratorCore(query);
        }

        /// <summary>
        ///     The current tuple of component references and the <see cref="GameObject" /> instance.
        /// </summary>
        public GameObjectRefTuple<T1, T2, T3> Current => new GameObjectRefTuple<T1, T2, T3>
            {
                GameObject = _queryCore._entityIds[_queryCore._componentIndex].ToEntity(_queryCore._scene),
                Item1 = _queryCore.GetComponentRef<T1>(),
                Item2 = _queryCore.GetComponentRef<T2>(),
                Item3 = _queryCore.GetComponentRef<T3>()
            };

        /// <summary>
        ///     Indicates to the scene that this enumeration is finished; the scene might allow structual changes after this.
        /// </summary>
        public void Dispose()
        {
            _queryCore.Dispose();
        }

        /// <summary>
        ///     Moves to the next gameObject and its components in this enumeration.
        /// </summary>
        public bool MoveNext() => _queryCore.MoveNextGameObject<T1>();
    }

    /// <summary>
    ///     The gameObject query enumerator
    /// </summary>
    public ref struct GameObjectQueryEnumerator<T1, T2, T3, T4>
    {
        /// <summary>
        /// The query core
        /// </summary>
        private QueryEnumeratorCore _queryCore;

        /// <summary>
        ///     Initializes a new instance of the <see cref="GameObjectQueryEnumerator" /> class
        /// </summary>
        /// <param name="query">The query</param>
        public GameObjectQueryEnumerator(Query query)
        {
            _queryCore = new QueryEnumeratorCore(query);
        }

        /// <summary>
        ///     The current tuple of component references and the <see cref="GameObject" /> instance.
        /// </summary>
        public GameObjectRefTuple<T1, T2, T3, T4> Current => new GameObjectRefTuple<T1, T2, T3, T4>
            {
                GameObject = _queryCore._entityIds[_queryCore._componentIndex].ToEntity(_queryCore._scene),
                Item1 = _queryCore.GetComponentRef<T1>(),
                Item2 = _queryCore.GetComponentRef<T2>(),
                Item3 = _queryCore.GetComponentRef<T3>(),
                Item4 = _queryCore.GetComponentRef<T4>()
            };

        /// <summary>
        ///     Indicates to the scene that this enumeration is finished; the scene might allow structual changes after this.
        /// </summary>
        public void Dispose()
        {
            _queryCore.Dispose();
        }

        /// <summary>
        ///     Moves to the next gameObject and its components in this enumeration.
        /// </summary>
        public bool MoveNext() => _queryCore.MoveNextGameObject<T1>();
    }

    /// <summary>
    ///     The gameObject query enumerator
    /// </summary>
    public ref struct GameObjectQueryEnumerator<T1, T2, T3, T4, T5>
    {
        /// <summary>
        /// The query core
        /// </summary>
        private QueryEnumeratorCore _queryCore;

        /// <summary>
        ///     Initializes a new instance of the <see cref="GameObjectQueryEnumerator" /> class
        /// </summary>
        /// <param name="query">The query</param>
        public GameObjectQueryEnumerator(Query query)
        {
            _queryCore = new QueryEnumeratorCore(query);
        }

        /// <summary>
        ///     The current tuple of component references and the <see cref="GameObject" /> instance.
        /// </summary>
        public GameObjectRefTuple<T1, T2, T3, T4, T5> Current => new GameObjectRefTuple<T1, T2, T3, T4, T5>
            {
                GameObject = _queryCore._entityIds[_queryCore._componentIndex].ToEntity(_queryCore._scene),
                Item1 = _queryCore.GetComponentRef<T1>(),
                Item2 = _queryCore.GetComponentRef<T2>(),
                Item3 = _queryCore.GetComponentRef<T3>(),
                Item4 = _queryCore.GetComponentRef<T4>(),
                Item5 = _queryCore.GetComponentRef<T5>()
            };

        /// <summary>
        ///     Indicates to the scene that this enumeration is finished; the scene might allow structual changes after this.
        /// </summary>
        public void Dispose()
        {
            _queryCore.Dispose();
        }

        /// <summary>
        ///     Moves to the next gameObject and its components in this enumeration.
        /// </summary>
        public bool MoveNext() => _queryCore.MoveNextGameObject<T1>();
    }

    /// <summary>
    ///     The gameObject query enumerator
    /// </summary>
    public ref struct GameObjectQueryEnumerator<T1, T2, T3, T4, T5, T6>
    {
        /// <summary>
        /// The query core
        /// </summary>
        private QueryEnumeratorCore _queryCore;

        /// <summary>
        ///     Initializes a new instance of the <see cref="GameObjectQueryEnumerator" /> class
        /// </summary>
        /// <param name="query">The query</param>
        public GameObjectQueryEnumerator(Query query)
        {
            _queryCore = new QueryEnumeratorCore(query);
        }

        /// <summary>
        ///     The current tuple of component references and the <see cref="GameObject" /> instance.
        /// </summary>
        public GameObjectRefTuple<T1, T2, T3, T4, T5, T6> Current => new GameObjectRefTuple<T1, T2, T3, T4, T5, T6>
            {
                GameObject = _queryCore._entityIds[_queryCore._componentIndex].ToEntity(_queryCore._scene),
                Item1 = _queryCore.GetComponentRef<T1>(),
                Item2 = _queryCore.GetComponentRef<T2>(),
                Item3 = _queryCore.GetComponentRef<T3>(),
                Item4 = _queryCore.GetComponentRef<T4>(),
                Item5 = _queryCore.GetComponentRef<T5>(),
                Item6 = _queryCore.GetComponentRef<T6>()
            };

        /// <summary>
        ///     Indicates to the scene that this enumeration is finished; the scene might allow structual changes after this.
        /// </summary>
        public void Dispose()
        {
            _queryCore.Dispose();
        }

        /// <summary>
        ///     Moves to the next gameObject and its components in this enumeration.
        /// </summary>
        public bool MoveNext() => _queryCore.MoveNextGameObject<T1>();
    }

    /// <summary>
    ///     The gameObject query enumerator
    /// </summary>
    public ref struct GameObjectQueryEnumerator<T1, T2, T3, T4, T5, T6, T7>
    {
        /// <summary>
        /// The query core
        /// </summary>
        private QueryEnumeratorCore _queryCore;

        /// <summary>
        ///     Initializes a new instance of the <see cref="GameObjectQueryEnumerator" /> class
        /// </summary>
        /// <param name="query">The query</param>
        public GameObjectQueryEnumerator(Query query)
        {
            _queryCore = new QueryEnumeratorCore(query);
        }

        /// <summary>
        ///     The current tuple of component references and the <see cref="GameObject" /> instance.
        /// </summary>
        public GameObjectRefTuple<T1, T2, T3, T4, T5, T6, T7> Current => new GameObjectRefTuple<T1, T2, T3, T4, T5, T6, T7>
            {
                GameObject = _queryCore._entityIds[_queryCore._componentIndex].ToEntity(_queryCore._scene),
                Item1 = _queryCore.GetComponentRef<T1>(),
                Item2 = _queryCore.GetComponentRef<T2>(),
                Item3 = _queryCore.GetComponentRef<T3>(),
                Item4 = _queryCore.GetComponentRef<T4>(),
                Item5 = _queryCore.GetComponentRef<T5>(),
                Item6 = _queryCore.GetComponentRef<T6>(),
                Item7 = _queryCore.GetComponentRef<T7>()
            };

        /// <summary>
        ///     Indicates to the scene that this enumeration is finished; the scene might allow structual changes after this.
        /// </summary>
        public void Dispose()
        {
            _queryCore.Dispose();
        }

        /// <summary>
        ///     Moves to the next gameObject and its components in this enumeration.
        /// </summary>
        public bool MoveNext() => _queryCore.MoveNextGameObject<T1>();
    }

    /// <summary>
    ///     The gameObject query enumerator
    /// </summary>
    public ref struct GameObjectQueryEnumerator<T1, T2, T3, T4, T5, T6, T7, T8>
    {
        /// <summary>
        /// The query core
        /// </summary>
        private QueryEnumeratorCore _queryCore;

        /// <summary>
        ///     Initializes a new instance of the <see cref="GameObjectQueryEnumerator" /> class
        /// </summary>
        /// <param name="query">The query</param>
        public GameObjectQueryEnumerator(Query query)
        {
            _queryCore = new QueryEnumeratorCore(query);
        }

        /// <summary>
        ///     The current tuple of component references and the <see cref="GameObject" /> instance.
        /// </summary>
        public GameObjectRefTuple<T1, T2, T3, T4, T5, T6, T7, T8> Current => new GameObjectRefTuple<T1, T2, T3, T4, T5, T6, T7, T8>
            {
                GameObject = _queryCore._entityIds[_queryCore._componentIndex].ToEntity(_queryCore._scene),
                Item1 = _queryCore.GetComponentRef<T1>(),
                Item2 = _queryCore.GetComponentRef<T2>(),
                Item3 = _queryCore.GetComponentRef<T3>(),
                Item4 = _queryCore.GetComponentRef<T4>(),
                Item5 = _queryCore.GetComponentRef<T5>(),
                Item6 = _queryCore.GetComponentRef<T6>(),
                Item7 = _queryCore.GetComponentRef<T7>(),
                Item8 = _queryCore.GetComponentRef<T8>()
            };

        /// <summary>
        ///     Indicates to the scene that this enumeration is finished; the scene might allow structual changes after this.
        /// </summary>
        public void Dispose()
        {
            _queryCore.Dispose();
        }

        /// <summary>
        ///     Moves to the next gameObject and its components in this enumeration.
        /// </summary>
        public bool MoveNext() => _queryCore.MoveNextGameObject<T1>();
    }
}
