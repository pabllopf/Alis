// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:StablePriorityQueue.cs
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

namespace Alis.Extension.Math.HighSpeedPriorityQueue
{
    /// <summary>
    ///     A copy of FastPriorityQueue which is also stable - that is, when two nodes are enqueued with the same priority,
    ///     they are always dequeued in the same order.
    /// </summary>
    /// <typeparam name="T">The values in the queue.  Must extend the StablePriorityQueueNode class</typeparam>
    public sealed class StablePriorityQueue<T> : PriorityQueueBase<T, float>, IFixedSizePriorityQueue<T, float>
        where T : StablePriorityQueueNode
    {
        /// <summary>
        ///     Instantiate a new Priority Queue
        /// </summary>
        /// <param name="maxNodes">The max nodes ever allowed to be enqueued (going over this will cause undefined behavior)</param>
        public StablePriorityQueue(int maxNodes) : base(maxNodes)
        {
        }

        /// <summary>
        ///     Records the insertion order for a newly enqueued node.
        /// </summary>
        /// <param name="item">The inserted node.</param>
        protected override void OnEnqueue(T item)
        {
            item.InsertionIndex = _numNodesEverEnqueued++;
        }

        /// <summary>
        ///     Returns true if 'higher' has higher priority than 'lower', false otherwise.
        /// </summary>
        /// <param name="higher">The candidate higher priority node.</param>
        /// <param name="lower">The candidate lower priority node.</param>
        /// <returns>True when <paramref name="higher" /> has higher priority.</returns>
        protected override bool HasHigherPriority(T higher, T lower) =>
            higher.Priority < lower.Priority ||
            (System.Math.Abs(higher.Priority - lower.Priority) < 0.01F && higher.InsertionIndex < lower.InsertionIndex);
    }
}
