// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:QueryEnumerator.cs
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

namespace Alis.Core.Ecs.Systems
{
    /// <summary>
    ///     The query enumerator
    /// </summary>
    public ref struct QueryEnumerator<T1>
    {
        /// <summary>
        /// The core
        /// </summary>
        private QueryEnumeratorCore _core;

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryEnumerator"/> class
        /// </summary>
        /// <param name="query">The query</param>
        private QueryEnumerator(Query query)
        {
            _core = new QueryEnumeratorCore(query);
        }

        /// <summary>
        ///     The current tuple of component references.
        /// </summary>
        public RefTuple<T1> Current => new RefTuple<T1>
            {
                Item1 = _core.GetComponentRef<T1>()
            };

        /// <summary>
        ///     Indicates to the scene that this enumeration is finished; the scene might allow structual changes after this.
        /// </summary>
        public void Dispose()
        {
            _core.Dispose();
        }

        /// <summary>
        ///     Moves to the next gameObject set of gameObject references.
        /// </summary>
        public bool MoveNext() => _core.MoveNextQuery<T1>();

        /// <summary>
        ///     Proxy type for foreach syntax
        /// </summary>
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public readonly struct QueryEnumerable(Query query)
        {
            /// <summary>
            ///     Gets the enumerator over a query.
            /// </summary>
            public QueryEnumerator<T1> GetEnumerator() => new QueryEnumerator<T1>(query);
        }
    }

    /// <summary>
    ///     The query enumerator
    /// </summary>
    public ref struct QueryEnumerator<T1, T2>
    {
        /// <summary>
        /// The core
        /// </summary>
        private QueryEnumeratorCore _core;

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryEnumerator"/> class
        /// </summary>
        /// <param name="query">The query</param>
        private QueryEnumerator(Query query)
        {
            _core = new QueryEnumeratorCore(query);
        }

        /// <summary>
        ///     The current tuple of component references.
        /// </summary>
        public RefTuple<T1, T2> Current => new RefTuple<T1, T2>
            {
                Item1 = _core.GetComponentRef<T1>(),
                Item2 = _core.GetComponentRef<T2>()
            };

        /// <summary>
        ///     Indicates to the scene that this enumeration is finished; the scene might allow structual changes after this.
        /// </summary>
        public void Dispose()
        {
            _core.Dispose();
        }

        /// <summary>
        ///     Moves to the next gameObject set of gameObject references.
        /// </summary>
        public bool MoveNext() => _core.MoveNextQuery<T1>();

        /// <summary>
        ///     Proxy type for foreach syntax
        /// </summary>
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public readonly struct QueryEnumerable(Query query)
        {
            /// <summary>
            ///     Gets the enumerator over a query.
            /// </summary>
            public QueryEnumerator<T1, T2> GetEnumerator() => new QueryEnumerator<T1, T2>(query);
        }
    }

    /// <summary>
    ///     The query enumerator
    /// </summary>
    public ref struct QueryEnumerator<T1, T2, T3>
    {
        /// <summary>
        /// The core
        /// </summary>
        private QueryEnumeratorCore _core;

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryEnumerator"/> class
        /// </summary>
        /// <param name="query">The query</param>
        private QueryEnumerator(Query query)
        {
            _core = new QueryEnumeratorCore(query);
        }

        /// <summary>
        ///     The current tuple of component references.
        /// </summary>
        public RefTuple<T1, T2, T3> Current => new RefTuple<T1, T2, T3>
            {
                Item1 = _core.GetComponentRef<T1>(),
                Item2 = _core.GetComponentRef<T2>(),
                Item3 = _core.GetComponentRef<T3>()
            };

        /// <summary>
        ///     Indicates to the scene that this enumeration is finished; the scene might allow structual changes after this.
        /// </summary>
        public void Dispose()
        {
            _core.Dispose();
        }

        /// <summary>
        ///     Moves to the next gameObject set of gameObject references.
        /// </summary>
        public bool MoveNext() => _core.MoveNextQuery<T1>();

        /// <summary>
        ///     Proxy type for foreach syntax
        /// </summary>
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public readonly struct QueryEnumerable(Query query)
        {
            /// <summary>
            ///     Gets the enumerator over a query.
            /// </summary>
            public QueryEnumerator<T1, T2, T3> GetEnumerator() => new QueryEnumerator<T1, T2, T3>(query);
        }
    }

    /// <summary>
    ///     The query enumerator
    /// </summary>
    public ref struct QueryEnumerator<T1, T2, T3, T4>
    {
        /// <summary>
        /// The core
        /// </summary>
        private QueryEnumeratorCore _core;

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryEnumerator"/> class
        /// </summary>
        /// <param name="query">The query</param>
        private QueryEnumerator(Query query)
        {
            _core = new QueryEnumeratorCore(query);
        }

        /// <summary>
        ///     The current tuple of component references.
        /// </summary>
        public RefTuple<T1, T2, T3, T4> Current => new RefTuple<T1, T2, T3, T4>
            {
                Item1 = _core.GetComponentRef<T1>(),
                Item2 = _core.GetComponentRef<T2>(),
                Item3 = _core.GetComponentRef<T3>(),
                Item4 = _core.GetComponentRef<T4>()
            };

        /// <summary>
        ///     Indicates to the scene that this enumeration is finished; the scene might allow structual changes after this.
        /// </summary>
        public void Dispose()
        {
            _core.Dispose();
        }

        /// <summary>
        ///     Moves to the next gameObject set of gameObject references.
        /// </summary>
        public bool MoveNext() => _core.MoveNextQuery<T1>();

        /// <summary>
        ///     Proxy type for foreach syntax
        /// </summary>
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public readonly struct QueryEnumerable(Query query)
        {
            /// <summary>
            ///     Gets the enumerator over a query.
            /// </summary>
            public QueryEnumerator<T1, T2, T3, T4> GetEnumerator() => new QueryEnumerator<T1, T2, T3, T4>(query);
        }
    }

    /// <summary>
    ///     The query enumerator
    /// </summary>
    public ref struct QueryEnumerator<T1, T2, T3, T4, T5>
    {
        /// <summary>
        /// The core
        /// </summary>
        private QueryEnumeratorCore _core;

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryEnumerator"/> class
        /// </summary>
        /// <param name="query">The query</param>
        private QueryEnumerator(Query query)
        {
            _core = new QueryEnumeratorCore(query);
        }

        /// <summary>
        ///     The current tuple of component references.
        /// </summary>
        public RefTuple<T1, T2, T3, T4, T5> Current => new RefTuple<T1, T2, T3, T4, T5>
            {
                Item1 = _core.GetComponentRef<T1>(),
                Item2 = _core.GetComponentRef<T2>(),
                Item3 = _core.GetComponentRef<T3>(),
                Item4 = _core.GetComponentRef<T4>(),
                Item5 = _core.GetComponentRef<T5>()
            };

        /// <summary>
        ///     Indicates to the scene that this enumeration is finished; the scene might allow structual changes after this.
        /// </summary>
        public void Dispose()
        {
            _core.Dispose();
        }

        /// <summary>
        ///     Moves to the next gameObject set of gameObject references.
        /// </summary>
        public bool MoveNext() => _core.MoveNextQuery<T1>();

        /// <summary>
        ///     Proxy type for foreach syntax
        /// </summary>
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public readonly struct QueryEnumerable(Query query)
        {
            /// <summary>
            ///     Gets the enumerator over a query.
            /// </summary>
            public QueryEnumerator<T1, T2, T3, T4, T5> GetEnumerator() => new QueryEnumerator<T1, T2, T3, T4, T5>(query);
        }
    }

    /// <summary>
    ///     The query enumerator
    /// </summary>
    public ref struct QueryEnumerator<T1, T2, T3, T4, T5, T6>
    {
        /// <summary>
        /// The core
        /// </summary>
        private QueryEnumeratorCore _core;

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryEnumerator"/> class
        /// </summary>
        /// <param name="query">The query</param>
        private QueryEnumerator(Query query)
        {
            _core = new QueryEnumeratorCore(query);
        }

        /// <summary>
        ///     The current tuple of component references.
        /// </summary>
        public RefTuple<T1, T2, T3, T4, T5, T6> Current => new RefTuple<T1, T2, T3, T4, T5, T6>
            {
                Item1 = _core.GetComponentRef<T1>(),
                Item2 = _core.GetComponentRef<T2>(),
                Item3 = _core.GetComponentRef<T3>(),
                Item4 = _core.GetComponentRef<T4>(),
                Item5 = _core.GetComponentRef<T5>(),
                Item6 = _core.GetComponentRef<T6>()
            };

        /// <summary>
        ///     Indicates to the scene that this enumeration is finished; the scene might allow structual changes after this.
        /// </summary>
        public void Dispose()
        {
            _core.Dispose();
        }

        /// <summary>
        ///     Moves to the next gameObject set of gameObject references.
        /// </summary>
        public bool MoveNext() => _core.MoveNextQuery<T1>();

        /// <summary>
        ///     Proxy type for foreach syntax
        /// </summary>
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public readonly struct QueryEnumerable(Query query)
        {
            /// <summary>
            ///     Gets the enumerator over a query.
            /// </summary>
            public QueryEnumerator<T1, T2, T3, T4, T5, T6> GetEnumerator() => new QueryEnumerator<T1, T2, T3, T4, T5, T6>(query);
        }
    }

    /// <summary>
    ///     The query enumerator
    /// </summary>
    public ref struct QueryEnumerator<T1, T2, T3, T4, T5, T6, T7>
    {
        /// <summary>
        /// The core
        /// </summary>
        private QueryEnumeratorCore _core;

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryEnumerator"/> class
        /// </summary>
        /// <param name="query">The query</param>
        private QueryEnumerator(Query query)
        {
            _core = new QueryEnumeratorCore(query);
        }

        /// <summary>
        ///     The current tuple of component references.
        /// </summary>
        public RefTuple<T1, T2, T3, T4, T5, T6, T7> Current => new RefTuple<T1, T2, T3, T4, T5, T6, T7>
            {
                Item1 = _core.GetComponentRef<T1>(),
                Item2 = _core.GetComponentRef<T2>(),
                Item3 = _core.GetComponentRef<T3>(),
                Item4 = _core.GetComponentRef<T4>(),
                Item5 = _core.GetComponentRef<T5>(),
                Item6 = _core.GetComponentRef<T6>(),
                Item7 = _core.GetComponentRef<T7>()
            };

        /// <summary>
        ///     Indicates to the scene that this enumeration is finished; the scene might allow structual changes after this.
        /// </summary>
        public void Dispose()
        {
            _core.Dispose();
        }

        /// <summary>
        ///     Moves to the next gameObject set of gameObject references.
        /// </summary>
        public bool MoveNext() => _core.MoveNextQuery<T1>();

        /// <summary>
        ///     Proxy type for foreach syntax
        /// </summary>
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public readonly struct QueryEnumerable(Query query)
        {
            /// <summary>
            ///     Gets the enumerator over a query.
            /// </summary>
            public QueryEnumerator<T1, T2, T3, T4, T5, T6, T7> GetEnumerator() => new QueryEnumerator<T1, T2, T3, T4, T5, T6, T7>(query);
        }
    }

    /// <summary>
    ///     The query enumerator
    /// </summary>
    public ref struct QueryEnumerator<T1, T2, T3, T4, T5, T6, T7, T8>
    {
        /// <summary>
        /// The core
        /// </summary>
        private QueryEnumeratorCore _core;

        /// <summary>
        /// Initializes a new instance of the <see cref="QueryEnumerator"/> class
        /// </summary>
        /// <param name="query">The query</param>
        private QueryEnumerator(Query query)
        {
            _core = new QueryEnumeratorCore(query);
        }

        /// <summary>
        ///     The current tuple of component references.
        /// </summary>
        public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8> Current => new RefTuple<T1, T2, T3, T4, T5, T6, T7, T8>
            {
                Item1 = _core.GetComponentRef<T1>(),
                Item2 = _core.GetComponentRef<T2>(),
                Item3 = _core.GetComponentRef<T3>(),
                Item4 = _core.GetComponentRef<T4>(),
                Item5 = _core.GetComponentRef<T5>(),
                Item6 = _core.GetComponentRef<T6>(),
                Item7 = _core.GetComponentRef<T7>(),
                Item8 = _core.GetComponentRef<T8>()
            };

        /// <summary>
        ///     Indicates to the scene that this enumeration is finished; the scene might allow structual changes after this.
        /// </summary>
        public void Dispose()
        {
            _core.Dispose();
        }

        /// <summary>
        ///     Moves to the next gameObject set of gameObject references.
        /// </summary>
        public bool MoveNext() => _core.MoveNextQuery<T1>();

        /// <summary>
        ///     Proxy type for foreach syntax
        /// </summary>
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public readonly struct QueryEnumerable(Query query)
        {
            /// <summary>
            ///     Gets the enumerator over a query.
            /// </summary>
            public QueryEnumerator<T1, T2, T3, T4, T5, T6, T7, T8> GetEnumerator() => new QueryEnumerator<T1, T2, T3, T4, T5, T6, T7, T8>(query);
        }
    }
}
