// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GenericPriorityQueueNode.cs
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

namespace Alis.Extension.Math.HighSpeedPriorityQueue
{
    /// <summary>
    ///     The generic priority queue node class
    /// </summary>
    public class GenericPriorityQueueNode<TPriority> : IPriorityQueueNode<TPriority>
    {
        /// <summary>
        ///     The Priority to insert this node at.
        ///     Cannot be manually edited - see queue.Enqueue() and queue.UpdatePriority() instead
        /// </summary>
        public TPriority Priority { get; protected internal set; }

        /// <summary>
        ///     Represents the current position in the queue
        /// </summary>
        public int QueueIndex { get; internal set; }

        /// <summary>
        ///     Represents the order the node was inserted in
        /// </summary>
        public long InsertionIndex { get; internal set; }

        /// <summary>
        ///     Explicit interface implementation used by the shared heap base class.
        /// </summary>
        TPriority IPriorityQueueNode<TPriority>.Priority
        {
            get => Priority;
            set => Priority = value;
        }

        /// <summary>
        ///     Explicit interface implementation used by the shared heap base class.
        /// </summary>
        int IPriorityQueueNode<TPriority>.QueueIndex
        {
            get => QueueIndex;
            set => QueueIndex = value;
        }
    }
}