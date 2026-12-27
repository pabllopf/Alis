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
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using Xunit;

namespace Alis.Core.Aspect.Memory.Test
{
    /// <summary>
    ///     Performance regression guards for <see cref="AssetRegistry" /> hot helpers.
    /// </summary>
    [Collection("AssetRegistryCollection")]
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
        ///     Delegate matching the internal resource key normalizer.
        /// </summary>
        private delegate string NormalizeResourceKeyDelegate(string resourceName);

        /// <summary>
        ///     Resolves and binds the internal resource key normalizer once for the class.
        /// </summary>
        private static readonly NormalizeResourceKeyDelegate NormalizeResourceKey = CreateNormalizeDelegate();

        /// <summary>
        ///     Creates the delegate for the internal resource key normalizer.
        /// </summary>
        /// <returns>The bound normalizer delegate.</returns>
        private static NormalizeResourceKeyDelegate CreateNormalizeDelegate()
        {
            MethodInfo method = typeof(AssetRegistry).GetMethod("NormalizeResourceKey",
                BindingFlags.NonPublic | BindingFlags.Static,
                null,
                new[] {typeof(string)},
                null);

            Assert.NotNull(method);
            return (NormalizeResourceKeyDelegate) method.CreateDelegate(typeof(NormalizeResourceKeyDelegate));
        }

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
        ///     Guards the cached extracted-path lookup against per-call cache-key and temporary
        ///     path allocations. The cache hit must stay below a tight allocation budget.
        /// </summary>
        [Fact]
        public void GetResourcePath_CachedHit_AllocationBudget()
        {
            string assemblyName = "PerfCached_" + Guid.NewGuid().ToString("N");
            string tempFile = null;
            PropertyInfo activeAssembly = typeof(AssetRegistry).GetProperty("ActiveAssemblyName",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(activeAssembly);
            string previousAssembly = (string) activeAssembly.GetValue(null);
            try
            {
                activeAssembly.SetValue(null, null);
                using (MemoryStream zipStream = new MemoryStream())
                {
                    using (ZipArchive archive = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
                    {
                        ZipArchiveEntry entry = archive.CreateEntry("assets/group_3/item_03.bin");
                        using Stream entryStream = entry.Open();
                        byte[] payload = Encoding.UTF8.GetBytes("performance-payload");
                        entryStream.Write(payload, 0, payload.Length);
                    }

                    byte[] zipBytes = zipStream.ToArray();
                    AssetRegistry.RegisterAssembly(assemblyName, () => new MemoryStream(zipBytes, false));
                }

                tempFile = AssetRegistry.GetResourcePathByName("assets/group_3/item_03.bin");
                for (int i = 0; i < 64; i++)
                {
                    Assert.Equal(tempFile, AssetRegistry.GetResourcePathByName("assets/group_3/item_03.bin"));
                }

                const int iterations = 500;
                long lengthSum = 0;
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < iterations; i++)
                {
                    lengthSum += AssetRegistry.GetResourcePathByName("assets/group_3/item_03.bin").Length;
                }

                long allocatedPerCall = (GC.GetAllocatedBytesForCurrentThread() - before) / iterations;
                Assert.Equal(iterations * (long) tempFile.Length, lengthSum);
                Assert.True(allocatedPerCall <= 300,
                    $"Expected at most 300 bytes allocated per cached-path hit, but measured {allocatedPerCall} bytes.");
            }
            finally
            {
                activeAssembly.SetValue(null, previousAssembly);
                if (!string.IsNullOrEmpty(tempFile) && File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }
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
        ///     Verifies normalized keys preserve separator, leading-slash and casing semantics.
        /// </summary>
        [Fact]
        public void NormalizeResourceKey_PreservesNormalizationSemantics()
        {
            Assert.Equal("dir/file.txt", NormalizeResourceKey("dir\\file.txt"));
            Assert.Equal("dir/file.txt", NormalizeResourceKey("/dir/file.TXT"));
            Assert.Equal("dir/file.txt", NormalizeResourceKey("///Dir\\File.TXT"));
            Assert.Equal("assets/group_3/item_03.bin", NormalizeResourceKey("assets/group_3/item_03.bin"));
        }

        /// <summary>
        ///     Guards the common already-normalized lookup path: it must reuse the input string and
        ///     avoid allocating replacement/lowercase copies for every embedded resource lookup.
        /// </summary>
        [Fact]
        public void NormalizeResourceKey_AlreadyNormalized_AllocatesNothing()
        {
            string input = "assets/group_3/item_03.bin";
            for (int i = 0; i < 512; i++)
            {
                Assert.Same(input, NormalizeResourceKey(input));
            }

            const int iterations = 1000;
            long lengthSum = 0;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < iterations; i++)
            {
                lengthSum += NormalizeResourceKey(input).Length;
            }

            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Equal(iterations * (long) input.Length, lengthSum);
            Assert.Equal(0, allocated);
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
