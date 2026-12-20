// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:BatchPartitioner.cs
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
using System.ComponentModel;

namespace Alis.Extension.Thread.Scheduling
{
    /// <summary>
    ///     Represents a batch of work
    /// </summary>
    public readonly struct BatchPartition
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="BatchPartition" /> struct
        /// </summary>
        /// <param name="startIndex">The start index</param>
        /// <param name="length">The length</param>
        public BatchPartition(int startIndex, int length)
        {
            StartIndex = startIndex;
            Length = length;
        }

        /// <summary>
        ///     Gets the start index
        /// </summary>
        public int StartIndex { get; }

        /// <summary>
        ///     Gets the length
        /// </summary>
        public int Length { get; }

        /// <summary>
        ///     Gets the end index (exclusive)
        /// </summary>
        public int EndIndex => StartIndex + Length;
    }

    /// <summary>
    ///     Partitioner for dividing work into batches
    /// </summary>
    public static class BatchPartitioner
    {
        /// <summary>
        ///     Creates partitions for the given total count
        /// </summary>
        /// <param name="totalCount">The total number of items</param>
        /// <param name="partitionCount">The desired number of partitions</param>
        /// <returns>A span of batch partitions</returns>
        
        public static BatchPartition[] CreatePartitions(int totalCount, int partitionCount)
        {
            if (totalCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totalCount));
            }

            if (partitionCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(partitionCount));
            }

            int actualPartitions = Math.Min(partitionCount, totalCount);
            BatchPartition[] partitions = new BatchPartition[actualPartitions];
            FillPartitions(totalCount, actualPartitions, partitions);
            return partitions;
        }

        /// <summary>
        ///     Creates partitions for the given total count and writes them into the supplied destination span.
        /// </summary>
        /// <param name="totalCount">The total number of items.</param>
        /// <param name="partitionCount">The desired number of partitions.</param>
        /// <param name="destination">The destination span for batch partitions.</param>
        /// <returns>The total number of partitions that were required.</returns>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public static int CreatePartitions(int totalCount, int partitionCount, Span<BatchPartition> destination)
        {
            if (totalCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totalCount));
            }

            if (partitionCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(partitionCount));
            }

            int actualPartitions = Math.Min(partitionCount, totalCount);
            FillPartitions(totalCount, actualPartitions, destination);
            return actualPartitions;
        }

        /// <summary>
        ///     Computes and writes partition ranges into the supplied destination span.
        /// </summary>
        /// <param name="totalCount">The total number of items.</param>
        /// <param name="actualPartitions">The number of partitions to compute.</param>
        /// <param name="destination">The destination span.</param>
        private static void FillPartitions(int totalCount, int actualPartitions, Span<BatchPartition> destination)
        {
            int itemsPerPartition = totalCount / actualPartitions;
            int remainder = totalCount % actualPartitions;
            int currentIndex = 0;
            int copyCount = Math.Min(actualPartitions, destination.Length);
            for (int i = 0; i < copyCount; i++)
            {
                int length = itemsPerPartition + (i < remainder ? 1 : 0);
                destination[i] = new BatchPartition(currentIndex, length);
                currentIndex += length;
            }
        }

        /// <summary>
        ///     Creates balanced partitions with a minimum size constraint
        /// </summary>
        /// <param name="totalCount">The total number of items</param>
        /// <param name="maxPartitionCount">The maximum number of partitions</param>
        /// <param name="minPartitionSize">The minimum size per partition</param>
        /// <param name="destination">The destination span for batch partitions</param>
        /// <returns>The total number of partitions that were required</returns>
        [EditorBrowsable(EditorBrowsableState.Advanced)]
        public static int CreateBalancedPartitions(int totalCount, int maxPartitionCount, int minPartitionSize, Span<BatchPartition> destination)
        {
            if (totalCount < minPartitionSize)
            {
                if (destination.Length > 0)
                {
                    destination[0] = new BatchPartition(0, totalCount);
                }
                return 1;
            }

            int actualPartitions = Math.Min(maxPartitionCount, totalCount / minPartitionSize);
            actualPartitions = Math.Max(1, actualPartitions);
            return CreatePartitions(totalCount, actualPartitions, destination);
        }

        /// <summary>
        ///     Creates balanced partitions with a minimum size constraint
        /// </summary>
        /// <param name="totalCount">The total number of items</param>
        /// <param name="maxPartitionCount">The maximum number of partitions</param>
        /// <param name="minPartitionSize">The minimum size per partition</param>
        /// <returns>A span of batch partitions</returns>
        public static BatchPartition[] CreateBalancedPartitions(int totalCount, int maxPartitionCount, int minPartitionSize)
        {
            if (totalCount < minPartitionSize)
            {
                return new[] {new BatchPartition(0, totalCount)};
            }

            int actualPartitions = Math.Min(maxPartitionCount, totalCount / minPartitionSize);
            actualPartitions = Math.Max(1, actualPartitions);

            return CreatePartitions(totalCount, actualPartitions);
        }
    }
}