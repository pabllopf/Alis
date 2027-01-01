using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using Xunit;

namespace Alis.Core.Aspect.Memory.Test
{
    /// <summary>
    ///     Covers on-demand archive creation of <see cref="AssetRegistry" /> when the cached
    ///     archive pool is empty.
    /// </summary>
    [Collection("AssetRegistryCollection")]
    public class AssetRegistryArchiveRentCoverageTests : IDisposable
    {
        private static readonly PropertyInfo ActiveAssemblyProp = typeof(AssetRegistry).GetProperty("ActiveAssemblyName", BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly FieldInfo LoadersField = typeof(AssetRegistry).GetField("RegisteredAssetLoaders", BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly FieldInfo ZipCacheField = typeof(AssetRegistry).GetField("_zipCache", BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly FieldInfo PathCacheField = typeof(AssetRegistry).GetField("_extractedPathCache", BindingFlags.NonPublic | BindingFlags.Static);
        private readonly string _savedAssembly;
        private readonly Dictionary<object, object> _savedLoaders = new Dictionary<object, object>();
        private readonly Dictionary<object, object> _savedZipCache = new Dictionary<object, object>();
        private readonly Dictionary<object, object> _savedPathCache = new Dictionary<object, object>();

        /// <summary>
        ///     Saves the current registry state before each test.
        /// </summary>
        public AssetRegistryArchiveRentCoverageTests()
        {
            _savedAssembly = (string) ActiveAssemblyProp.GetValue(null);
            Save((IDictionary) LoadersField.GetValue(null), _savedLoaders);
            Save((IDictionary) ZipCacheField.GetValue(null), _savedZipCache);
            Save((IDictionary) PathCacheField.GetValue(null), _savedPathCache);
        }

        /// <summary>
        ///     Restores the saved registry state after each test.
        /// </summary>
        public void Dispose()
        {
            ActiveAssemblyProp.SetValue(null, _savedAssembly);
            Restore((IDictionary) LoadersField.GetValue(null), _savedLoaders);
            Restore((IDictionary) ZipCacheField.GetValue(null), _savedZipCache);
            Restore((IDictionary) PathCacheField.GetValue(null), _savedPathCache);
        }

        private static void Save(IDictionary source, Dictionary<object, object> target)
        {
            foreach (DictionaryEntry entry in source)
            {
                target[entry.Key] = entry.Value;
            }
        }

        private static void Restore(IDictionary target, Dictionary<object, object> saved)
        {
            target.Clear();
            foreach (KeyValuePair<object, object> pair in saved)
            {
                target[pair.Key] = pair.Value;
            }
        }

        private static byte[] CreateZipBytes()
        {
            using MemoryStream stream = new MemoryStream();
            using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                ZipArchiveEntry entry = archive.CreateEntry("data/hello.txt");
                using Stream entryStream = entry.Open();
                byte[] content = Encoding.UTF8.GetBytes("hello archive");
                entryStream.Write(content, 0, content.Length);
            }

            return stream.ToArray();
        }

        /// <summary>
        ///     Verifies reading a cached resource succeeds after the pooled archive has been drained,
        ///     forcing a new read-only archive to be created from the cached pack bytes.
        /// </summary>
        [Fact]
        public void GetResourceMemoryStreamByName_WithEmptyArchivePool_CreatesArchiveOnDemand()
        {
            string assemblyName = "ArchiveRent_" + Guid.NewGuid();
            ActiveAssemblyProp.SetValue(null, null);
            ((IDictionary) LoadersField.GetValue(null)).Clear();
            ((IDictionary) ZipCacheField.GetValue(null)).Clear();
            ((IDictionary) PathCacheField.GetValue(null)).Clear();
            byte[] zipBytes = CreateZipBytes();
            AssetRegistry.RegisterAssembly(assemblyName, () => new MemoryStream(zipBytes, false));

            using (MemoryStream warmup = AssetRegistry.GetResourceMemoryStreamByName("data/hello.txt"))
            {
                Assert.True(warmup.Length > 0);
            }

            IDictionary zipCache = (IDictionary) ZipCacheField.GetValue(null);
            ZipCacheEntry cacheEntry = (ZipCacheEntry) zipCache[assemblyName];
            while (cacheEntry.Archives.TryDequeue(out ZipArchive _))
            {
            }

            using MemoryStream result = AssetRegistry.GetResourceMemoryStreamByName("data/hello.txt");
            using StreamReader reader = new StreamReader(result, Encoding.UTF8, true, 1024, true);
            Assert.Equal("hello archive", reader.ReadToEnd());
        }
    }
}
