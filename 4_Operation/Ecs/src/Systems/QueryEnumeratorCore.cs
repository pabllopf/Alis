// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:QueryEnumeratorCore.cs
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
using Alis.Core.Ecs.Kernel;
using Alis.Core.Ecs.Kernel.Archetypes;

namespace Alis.Core.Ecs.Systems
{
    /// <summary>
    ///     Shared state and iteration logic for query enumerators.
    /// </summary>
    internal ref struct QueryEnumeratorCore
    {
        /// <summary>
        ///     The archetype index.
        /// </summary>
        internal int _archetypeIndex;

        /// <summary>
        ///     The component index.
        /// </summary>
        internal int _componentIndex;

        /// <summary>
        ///     The scene.
        /// </summary>
        internal readonly Scene _scene;

        /// <summary>
        ///     The archetypes.
        /// </summary>
        internal readonly Span<Archetype> _archetypes;

        /// <summary>
        ///     The current entity ids span.
        /// </summary>
        internal Span<GameObjectIdOnly> _entityIds;

        /// <summary>
        ///     The current archetype.
        /// </summary>
        internal Archetype _currentArchetype;

        /// <summary>
        ///     The length of the first component span in the current archetype.
        /// </summary>
        private int _firstSpanLength;

        /// <summary>
        ///     Initializes a new instance of the <see cref="QueryEnumeratorCore" /> struct.
        /// </summary>
        internal QueryEnumeratorCore(Query query)
        {
            _scene = query.Scene;
            _scene.EnterDisallowState();
            _archetypes = query.AsSpan();
            _archetypeIndex = -1;
            _componentIndex = 0;
            _entityIds = default;
            _currentArchetype = null;
            _firstSpanLength = 0;
        }

        /// <summary>
        ///     Creates a component reference for the current entity index.
        /// </summary>
        /// <typeparam name="T">The component type.</typeparam>
        /// <returns>The component reference.</returns>
        internal Ref<T> GetComponentRef<T>() => new Ref<T>(_currentArchetype.GetComponentSpan<T>(), _componentIndex);

        /// <summary>
        ///     Exits the disallow state.
        /// </summary>
        internal void Dispose()
        {
            _scene.ExitDisallowState(null);
        }

        /// <summary>
        ///     Advances a component-only query enumeration.
        /// </summary>
        internal bool MoveNextQuery<T1>()
        {
            if (++_componentIndex < _firstSpanLength)
            {
                return true;
            }

            _componentIndex = 0;
            _archetypeIndex++;

            while ((uint) _archetypeIndex < (uint) _archetypes.Length)
            {
                Archetype cur = _archetypes[_archetypeIndex];
                _firstSpanLength = cur.GetComponentSpan<T1>().Length;
                if (_firstSpanLength != 0)
                {
                    _currentArchetype = cur;
                    return true;
                }

                _archetypeIndex++;
            }

            return false;
        }

        /// <summary>
        ///     Advances an entity query enumeration.
        /// </summary>
        internal bool MoveNextGameObject<T1>()
        {
            if (++_componentIndex < _firstSpanLength)
            {
                return true;
            }

            do
            {
                _componentIndex = 0;
                _archetypeIndex++;

                if ((uint) _archetypeIndex < (uint) _archetypes.Length)
                {
                    Archetype cur = _archetypes[_archetypeIndex];
                    _currentArchetype = cur;
                    _entityIds = cur.GetEntitySpan();
                    _firstSpanLength = cur.GetComponentSpan<T1>().Length;
                }
                else
                {
                    return false;
                }
            } while (_componentIndex >= _firstSpanLength);

            return true;
        }
    }
}
