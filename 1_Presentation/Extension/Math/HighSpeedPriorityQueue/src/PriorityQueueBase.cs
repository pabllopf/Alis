// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:PriorityQueueBase.cs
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

namespace Alis.Extension.Math.HighSpeedPriorityQueue
{
    /// <summary>
    ///     Shared binary heap implementation used by the fixed-size priority queues.
    /// </summary>
    /// <typeparam name="TItem">The node type.</typeparam>
    /// <typeparam name="TPriority">The priority type.</typeparam>
    public abstract class PriorityQueueBase<TItem, TPriority> : IEnumerable<TItem>
        where TItem : class, IPriorityQueueNode<TPriority>
    {
        /// <summary>
        ///     The nodes.
        /// </summary>
        internal TItem[] _nodes;

        /// <summary>
        ///     The number of nodes in the queue.
        /// </summary>
        internal int _numNodes;

        /// <summary>
        ///     The number of nodes ever enqueued.
        /// </summary>
        protected long _numNodesEverEnqueued;

        /// <summary>
        ///     Initializes a new instance of the <see cref="PriorityQueueBase{TItem,TPriority}" /> class.
        /// </summary>
        /// <param name="maxNodes">The maximum number of nodes.</param>
        protected PriorityQueueBase(int maxNodes)
        {
            _numNodes = 0;
            _nodes = new TItem[maxNodes + 1];
            _numNodesEverEnqueued = 0;
        }

        /// <summary>
        ///     Gets the number of nodes in the queue.
        /// </summary>
        public int Count => _numNodes;

        /// <summary>
        ///     Gets the maximum number of items that can be enqueued at once.
        /// </summary>
        public int MaxSize => _nodes.Length - 1;

        /// <summary>
        ///     Gets the head of the queue without removing it.
        /// </summary>
        public TItem First => _nodes[1];

        /// <summary>
        ///     Removes every node from the queue.
        /// </summary>
        public void Clear()
        {
            Array.Clear(_nodes, 1, _numNodes);
            _numNodes = 0;
        }

        /// <summary>
        ///     Returns whether the given node is in the queue.
        /// </summary>
        /// <param name="item">The node.</param>
        /// <returns>True when the node is in the queue.</returns>
        public bool Contains(TItem item) => _nodes[item.QueueIndex] == item;

        /// <summary>
        ///     Enqueues a node with the given priority.
        /// </summary>
        /// <param name="item">The node.</param>
        /// <param name="priority">The node priority.</param>
        public void Enqueue(TItem item, TPriority priority)
        {
            item.Priority = priority;
            _numNodes++;
            _nodes[_numNodes] = item;
            item.QueueIndex = _numNodes;
            OnEnqueue(item);
            CascadeUp(item);
        }

        /// <summary>
        ///     Removes and returns the head of the queue.
        /// </summary>
        /// <returns>The node with the highest priority.</returns>
        public TItem Dequeue()
        {
            TItem returnMe = _nodes[1];
            if (_numNodes == 1)
            {
                _nodes[1] = null;
                _numNodes = 0;
                return returnMe;
            }

            TItem formerLastNode = _nodes[_numNodes];
            _nodes[1] = formerLastNode;
            formerLastNode.QueueIndex = 1;
            _nodes[_numNodes] = null;
            _numNodes--;

            CascadeDown(formerLastNode);
            return returnMe;
        }

        /// <summary>
        ///     Resizes the queue to accept at most the given number of nodes.
        /// </summary>
        /// <param name="maxNodes">The new maximum number of nodes.</param>
        public void Resize(int maxNodes)
        {
            TItem[] newArray = new TItem[maxNodes + 1];
            int highestIndexToCopy = System.Math.Min(maxNodes, _numNodes);
            Array.Copy(_nodes, newArray, highestIndexToCopy + 1);
            _nodes = newArray;
        }

        /// <summary>
        ///     Updates the priority of a node already in the queue.
        /// </summary>
        /// <param name="item">The node.</param>
        /// <param name="priority">The new priority.</param>
        public void UpdatePriority(TItem item, TPriority priority)
        {
            item.Priority = priority;
            OnNodeUpdated(item);
        }

        /// <summary>
        ///     Removes a node from the queue.
        /// </summary>
        /// <param name="item">The node to remove.</param>
        public void Remove(TItem item)
        {
            if (item.QueueIndex == _numNodes)
            {
                _nodes[_numNodes] = null;
                _numNodes--;
                return;
            }

            TItem formerLastNode = _nodes[_numNodes];
            _nodes[item.QueueIndex] = formerLastNode;
            formerLastNode.QueueIndex = item.QueueIndex;
            _nodes[_numNodes] = null;
            _numNodes--;

            OnNodeUpdated(formerLastNode);
        }

        /// <summary>
        ///     Resets a node so it can be added to another queue.
        /// </summary>
        /// <param name="node">The node.</param>
        public void ResetNode(TItem node)
        {
            node.QueueIndex = 0;
        }

        /// <summary>
        ///     Gets the enumerator.
        /// </summary>
        /// <returns>An enumerator over the queued items.</returns>
        public IEnumerator<TItem> GetEnumerator()
        {
            for (int i = 1; i <= _numNodes; i++)
            {
                yield return _nodes[i];
            }
        }

        /// <summary>
        ///     Gets the non-generic enumerator.
        /// </summary>
        /// <returns>The enumerator.</returns>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <summary>
        ///     Checks whether the internal heap invariant currently holds.
        /// </summary>
        /// <returns>True when the queue is valid.</returns>
        public bool IsValidQueue()
        {
            for (int i = 1; i < _nodes.Length; i++)
            {
                if (_nodes[i] != null)
                {
                    int childLeftIndex = 2 * i;
                    if (childLeftIndex < _nodes.Length && _nodes[childLeftIndex] != null &&
                        HasHigherPriority(_nodes[childLeftIndex], _nodes[i]))
                    {
                        return false;
                    }

                    int childRightIndex = childLeftIndex + 1;
                    if (childRightIndex < _nodes.Length && _nodes[childRightIndex] != null &&
                        HasHigherPriority(_nodes[childRightIndex], _nodes[i]))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        ///     Returns whether the first node has higher priority than the second.
        /// </summary>
        /// <param name="higher">The candidate higher priority node.</param>
        /// <param name="lower">The candidate lower priority node.</param>
        /// <returns>True when <paramref name="higher" /> has higher priority.</returns>
        protected abstract bool HasHigherPriority(TItem higher, TItem lower);

        /// <summary>
        ///     Hook invoked after a node is inserted into the heap array and before it is bubbled up.
        /// </summary>
        /// <param name="item">The inserted node.</param>
        protected virtual void OnEnqueue(TItem item)
        {
        }

        /// <summary>
        ///     Bubbles a node up the heap.
        /// </summary>
        /// <param name="node">The node.</param>
        internal void CascadeUp(TItem node)
        {
            int parent;
            if (node.QueueIndex > 1)
            {
                parent = node.QueueIndex >> 1;
                TItem parentNode = _nodes[parent];
                if (HasHigherOrEqualPriority(parentNode, node))
                {
                    return;
                }

                _nodes[node.QueueIndex] = parentNode;
                parentNode.QueueIndex = node.QueueIndex;
                node.QueueIndex = parent;
            }
            else
            {
                return;
            }

            while (parent > 1)
            {
                parent >>= 1;
                TItem parentNode = _nodes[parent];
                if (HasHigherOrEqualPriority(parentNode, node))
                {
                    break;
                }

                _nodes[node.QueueIndex] = parentNode;
                parentNode.QueueIndex = node.QueueIndex;
                node.QueueIndex = parent;
            }

            _nodes[node.QueueIndex] = node;
        }

        /// <summary>
        ///     Bubbles a node down the heap.
        /// </summary>
        /// <param name="node">The node.</param>
        internal void CascadeDown(TItem node)
        {
            int finalQueueIndex = node.QueueIndex;
            while (true)
            {
                int childLeftIndex = 2 * finalQueueIndex;
                if (childLeftIndex > _numNodes)
                {
                    break;
                }

                int childRightIndex = childLeftIndex + 1;
                TItem childLeft = _nodes[childLeftIndex];
                TItem childRight = childRightIndex <= _numNodes ? _nodes[childRightIndex] : null;

                int swapIndex = GetSwapIndex(finalQueueIndex, childLeftIndex, childRightIndex, childLeft, childRight);
                if (swapIndex == finalQueueIndex)
                {
                    break;
                }

                Swap(finalQueueIndex, swapIndex);
                finalQueueIndex = swapIndex;
            }

            node.QueueIndex = finalQueueIndex;
            _nodes[finalQueueIndex] = node;
        }

        /// <summary>
        ///     Gets the index the current node should be swapped with.
        /// </summary>
        internal int GetSwapIndex(int finalQueueIndex, int childLeftIndex, int childRightIndex, TItem childLeft,
            TItem childRight)
        {
            bool isLeftHigherPriority = HasHigherPriority(childLeft, _nodes[finalQueueIndex]);
            bool isRightHigherPriority = childRight != null && HasHigherPriority(childRight, _nodes[finalQueueIndex]);

            if (isLeftHigherPriority || isRightHigherPriority)
            {
                if (isLeftHigherPriority && isRightHigherPriority)
                {
                    return HasHigherPriority(childLeft, childRight) ? childLeftIndex : childRightIndex;
                }

                return isLeftHigherPriority ? childLeftIndex : childRightIndex;
            }

            return finalQueueIndex;
        }

        /// <summary>
        ///     Swaps two nodes at the given indices.
        /// </summary>
        internal void Swap(int index1, int index2)
        {
            (_nodes[index1], _nodes[index2]) = (_nodes[index2], _nodes[index1]);
            _nodes[index1].QueueIndex = index1;
            _nodes[index2].QueueIndex = index2;
        }

        /// <summary>
        ///     Restores heap ordering after a node priority changed.
        /// </summary>
        /// <param name="node">The updated node.</param>
        internal void OnNodeUpdated(TItem node)
        {
            int parentIndex = node.QueueIndex >> 1;
            if (parentIndex > 0 && HasHigherPriority(node, _nodes[parentIndex]))
            {
                CascadeUp(node);
            }
            else
            {
                CascadeDown(node);
            }
        }

        /// <summary>
        ///     Returns whether the first node has higher or equal priority than the second.
        /// </summary>
        private bool HasHigherOrEqualPriority(TItem higher, TItem lower) =>
            !HasHigherPriority(higher: lower, lower: higher);
    }
}
