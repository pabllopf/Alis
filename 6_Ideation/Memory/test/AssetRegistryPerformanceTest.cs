// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AssetRegistryPerformanceTest.cs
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
using System.Reflection;
using Xunit;

namespace Alis.Core.Aspect.Memory.Test
{
    /// <summary>
    ///     Performance regression guards for <see cref="AssetRegistry" /> hot helpers.
    /// </summary>
    public class AssetRegistryPerformanceTest
    {
        /// <summary>
        ///     Delegate matching the internal span-based hex formatter.
        /// </summary>
        private delegate string ToLowerHexSpanDelegate(ReadOnlySpan<byte> bytes);

        /// <summary>
        ///     Resolves and binds the internal span-based hex formatter once for the class.
        /// </summary>
        private static readonly ToLowerHexSpanDelegate ToLowerHex = CreateToLowerHexDelegate();

        /// <summary>
        ///     Creates the delegate for the internal hex formatter.
        /// </summary>
        /// <returns>The bound formatter delegate.</returns>
        private static ToLowerHexSpanDelegate CreateToLowerHexDelegate()
        {
            MethodInfo method = typeof(AssetRegistry).GetMethod("ToLowerHex",
                BindingFlags.NonPublic | BindingFlags.Static,
                null,
                new[] {typeof(ReadOnlySpan<byte>)},
                null);

            Assert.NotNull(method);
            return (ToLowerHexSpanDelegate) method.CreateDelegate(typeof(ToLowerHexSpanDelegate));
        }

        /// <summary>
        ///     Verifies the formatter emits lower-case two-digit hex pairs.
        /// </summary>
        [Fact]
        public void ToLowerHex_FormatsBytesAsLowercaseHex()
        {
            byte[] input = {0x00, 0x0F, 0xA5, 0xFF, 0x10};

            Assert.Equal("000fa5ff10", ToLowerHex(input));
        }

        /// <summary>
        ///     Verifies the heap-buffer branch for inputs longer than the stack threshold.
        /// </summary>
        [Fact]
        public void ToLowerHex_LargeInput_UsesHeapBufferAndFormatsEveryByte()
        {
            byte[] input = new byte[150];
            for (int i = 0; i < input.Length; i++)
            {
                input[i] = (byte) i;
            }

            string result = ToLowerHex(input);

            Assert.Equal(input.Length * 2, result.Length);
            Assert.StartsWith("000102", result);
            Assert.EndsWith("939495", result);
        }

        /// <summary>
        ///     Guards against per-byte string allocations in the hex formatter:
        ///     the optimized implementation only allocates the resulting string.
        /// </summary>
        [Fact]
        public void ToLowerHex_AllocationBudget_AllocatesOnlyResultingString()
        {
            byte[] input = new byte[32];
            for (int i = 0; i < input.Length; i++)
            {
                input[i] = (byte) (i * 7 + 1);
            }

            long warmupLength = 0;
            for (int i = 0; i < 512; i++)
            {
                warmupLength += ToLowerHex(input).Length;
            }

            Assert.Equal(512 * 64L, warmupLength);

            const int iterations = 1000;
            long totalLength = 0;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < iterations; i++)
            {
                totalLength += ToLowerHex(input).Length;
            }

            long allocatedPerCall = (GC.GetAllocatedBytesForCurrentThread() - before) / iterations;

            Assert.Equal(iterations * 64L, totalLength);
            Assert.True(allocatedPerCall <= 400,
                $"Expected at most 400 bytes allocated per 32-byte hex conversion, but measured {allocatedPerCall} bytes.");
        }
    }
}
