// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:CollectionEnumerator.cs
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
using System.Collections;
using System.Collections.Generic;

namespace Alis.Core.Physic.Dynamics
{
    /// <summary>
    ///     Shared enumerator implementation that detects collection modifications through a generation stamp.
    /// </summary>
    /// <typeparam name="TItem">The item type.</typeparam>
    /// <typeparam name="TCollection">The collection type.</typeparam>
    public abstract class CollectionEnumerator<TItem, TCollection> : IEnumerator<TItem>
    {
        /// <summary>
        ///     The collection.
        /// </summary>
        private TCollection _collection;

        /// <summary>
        ///     The list.
        /// </summary>
        private IList<TItem> _list;

        /// <summary>
        ///     Reads the current generation stamp from the collection.
        /// </summary>
        private readonly Func<TCollection, int> _getGenerationStamp;

        /// <summary>
        ///     The generation stamp captured when the enumerator was created.
        /// </summary>
        internal readonly int _generationStamp;

        /// <summary>
        ///     The current index.
        /// </summary>
        internal int i;

        /// <summary>
        ///     Initializes a new instance of the <see cref="CollectionEnumerator{TItem,TCollection}" /> class.
        /// </summary>
        /// <param name="collection">The collection.</param>
        /// <param name="list">The list.</param>
        /// <param name="getGenerationStamp">Delegate returning the collection generation stamp.</param>
        protected CollectionEnumerator(TCollection collection, IList<TItem> list, Func<TCollection, int> getGenerationStamp)
        {
            _collection = collection;
            _list = list;
            _getGenerationStamp = getGenerationStamp;
            _generationStamp = getGenerationStamp(collection);
            i = -1;
        }

        /// <summary>
        ///     Gets the current item.
        /// </summary>
        public TItem Current
        {
            get
            {
                if (_generationStamp == _getGenerationStamp(_collection))
                {
                    return _list[i];
                }

                throw new InvalidOperationException("Collection was modified.");
            }
        }

        /// <summary>
        ///     Gets the current item through the generic interface.
        /// </summary>
        TItem IEnumerator<TItem>.Current => Current;

        /// <summary>
        ///     Gets the current item through the non-generic interface.
        /// </summary>
        object IEnumerator.Current
        {
            get
            {
                if (_generationStamp == _getGenerationStamp(_collection))
                {
                    return _list[i];
                }

                throw new InvalidOperationException();
            }
        }

        /// <summary>
        ///     Advances to the next item.
        /// </summary>
        /// <returns>True when there is another item.</returns>
        public bool MoveNext()
        {
            if (_generationStamp != _getGenerationStamp(_collection))
            {
                throw new InvalidOperationException("Collection was modified.");
            }

            return ++i < _list.Count;
        }

        /// <summary>
        ///     Releases the enumerator references.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        ///     Releases the managed resources used by the enumerator.
        /// </summary>
        /// <param name="disposing">Whether to release managed resources.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                _collection = default;
                _list = null;
                i = -1;
            }
        }

        /// <summary>
        ///     Resets the enumerator.
        /// </summary>
        void IEnumerator.Reset()
        {
            i = -1;
        }
    }
}
