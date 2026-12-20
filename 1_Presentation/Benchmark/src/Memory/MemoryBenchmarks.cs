// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:MemoryBenchmarks.cs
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
using Alis.Core.Aspect.Memory;
using BenchmarkDotNet.Attributes;

namespace Alis.Benchmark.Memory
{
    /// <summary>
    ///     Benchmarks for <see cref="AssetRegistry" /> embedded pack lookups.
    ///     Covers exact path, unique file-name index, partial-path fallback, cached
    ///     extracted path validation and registration plus first read.
    /// </summary>
    [Config(typeof(CustomConfig))]
    public class MemoryBenchmarks
    {
        /// <summary>
        ///     The assembly name used by the benchmarks.
        /// </summary>
        private const string AssemblyName = "Alis.Benchmark.MemoryAssets";

        /// <summary>
        ///     The exact path of an entry inside the synthetic pack.
        /// </summary>
        private const string ExistingFullPath = "assets/group_3/item_03.bin";

        /// <summary>
        ///     A unique bare file name present in the synthetic pack.
        /// </summary>
        private const string UniqueFileName = "item_05.bin";

        /// <summary>
        ///     A partial path that only matches through the linear fallback scan.
        /// </summary>
        private const string PartialPath = "group_7/item_63";

        /// <summary>
        ///     The number of entries in the synthetic pack.
        /// </summary>
        private const int EntryCount = 64;

        /// <summary>
        ///     The size in bytes of each uncompressed entry.
        /// </summary>
        private const int EntrySize = 4096;

        /// <summary>
        ///     The synthetic zip archive bytes.
        /// </summary>
        private static readonly byte[] ZipBytes = CreateZipBytes();

        /// <summary>
        ///     The active assembly backing property used to reset state between scenarios.
        /// </summary>
        private static readonly PropertyInfo ActiveAssemblyProperty = typeof(AssetRegistry).GetProperty(
            "ActiveAssemblyName", BindingFlags.NonPublic | BindingFlags.Static);

        /// <summary>
        ///     Registers the synthetic pack and warms both caches.
        /// </summary>
        [GlobalSetup]
        public void Setup()
        {
#pragma warning disable ALIS003
            ActiveAssemblyProperty.SetValue(null, null);
#pragma warning restore ALIS003
            AssetRegistry.RegisterAssembly(AssemblyName, LoadPack);

            using (MemoryStream stream = AssetRegistry.GetResourceMemoryStreamByName(ExistingFullPath))
            {
                GC.KeepAlive(stream.Length);
            }

            AssetRegistry.GetResourcePathByName(ExistingFullPath);
        }

        /// <summary>
        ///     Reads a resource by exact full path through the zip archive.
        /// </summary>
        /// <returns>The resource length.</returns>
        [Benchmark(Baseline = true)]
        public long GetMemoryStream_ExactPath()
        {
            using MemoryStream stream = AssetRegistry.GetResourceMemoryStreamByName(ExistingFullPath);
            return stream.Length;
        }

        /// <summary>
        ///     Reads a resource by bare file name resolved through the file-name index.
        /// </summary>
        /// <returns>The resource length.</returns>
        [Benchmark]
        public long GetMemoryStream_UniqueFileName()
        {
            using MemoryStream stream = AssetRegistry.GetResourceMemoryStreamByName(UniqueFileName);
            return stream.Length;
        }

        /// <summary>
        ///     Reads a resource that requires the partial-path fallback scan.
        /// </summary>
        /// <returns>The resource length.</returns>
        [Benchmark]
        public long GetMemoryStream_PartialPathFallback()
        {
            using MemoryStream stream = AssetRegistry.GetResourceMemoryStreamByName(PartialPath);
            return stream.Length;
        }

        /// <summary>
        ///     Resolves an already extracted resource path from the cache.
        /// </summary>
        /// <returns>The cached path.</returns>
        [Benchmark]
        public string GetResourcePath_CachedHit()
        {
            return AssetRegistry.GetResourcePathByName(ExistingFullPath);
        }

        /// <summary>
        ///     Registers the pack and performs the first decompressed read.
        /// </summary>
        /// <returns>The resource length.</returns>
        [Benchmark]
        public long RegisterAndFirstRead()
        {
#pragma warning disable ALIS003
            ActiveAssemblyProperty.SetValue(null, null);
#pragma warning restore ALIS003
            AssetRegistry.RegisterAssembly(AssemblyName, LoadPack);
            using MemoryStream stream = AssetRegistry.GetResourceMemoryStreamByName(ExistingFullPath);
            return stream.Length;
        }

        /// <summary>
        ///     Opens a fresh read-only stream over the synthetic pack bytes.
        /// </summary>
        /// <returns>A stream over <see cref="ZipBytes" />.</returns>
        private static Stream LoadPack()
        {
            return new MemoryStream(ZipBytes, false);
        }

        /// <summary>
        ///     Creates a deterministic synthetic zip archive.
        /// </summary>
        /// <returns>The zip archive bytes.</returns>
        private static byte[] CreateZipBytes()
        {
            using MemoryStream stream = new MemoryStream();

            using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                for (int index = 0; index < EntryCount; index++)
                {
                    ZipArchiveEntry entry = archive.CreateEntry($"assets/group_{index / 8}/item_{index:D2}.bin");
                    using Stream entryStream = entry.Open();
                    byte[] content = new byte[EntrySize];
                    for (int offset = 0; offset < content.Length; offset++)
                    {
                        content[offset] = (byte) ((index * 31 + offset) % 251);
                    }

                    entryStream.Write(content, 0, content.Length);
                }
            }

            return stream.ToArray();
        }
    }
}
