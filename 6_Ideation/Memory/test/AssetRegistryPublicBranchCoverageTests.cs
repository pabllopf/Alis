using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Xunit;

namespace Alis.Core.Aspect.Memory.Test
{
    /// <summary>
    ///     Covers extracted temp-file validation, cache invalidation and fallback entry lookup
    ///     branches of <see cref="AssetRegistry" /> through its public API.
    /// </summary>
    [Collection("AssetRegistryCollection")]
    public class AssetRegistryPublicBranchCoverageTests : IDisposable
    {
        private readonly string _savedActiveAssembly = AssetRegistry.ActiveAssemblyName;
        private readonly List<string> _tempPaths = new List<string>();

        /// <summary>
        ///     Restores active assembly state and removes temporary files produced by the tests.
        /// </summary>
        public void Dispose()
        {
            AssetRegistry.ActiveAssemblyName = _savedActiveAssembly;
            foreach (string path in _tempPaths)
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }

        private static byte[] CreateZip(params (string Name, string Content)[] entries)
        {
            using MemoryStream stream = new MemoryStream();
            using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                foreach ((string name, string content) in entries)
                {
                    ZipArchiveEntry entry = archive.CreateEntry(name);
                    using Stream entryStream = entry.Open();
                    byte[] bytes = Encoding.UTF8.GetBytes(content);
                    entryStream.Write(bytes, 0, bytes.Length);
                }
            }

            return stream.ToArray();
        }

        private static string ReadAllText(string path)
        {
            using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using StreamReader reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd();
        }

        private string Register(string assemblyName, byte[] zipBytes)
        {
            AssetRegistry.ActiveAssemblyName = null;
            AssetRegistry.RegisterAssembly(assemblyName, () => new MemoryStream(zipBytes, false));
            return assemblyName;
        }

        /// <summary>
        ///     Verifies cached paths are invalidated when the file disappears, changes length or changes time.
        /// </summary>
        [Fact]
        public void GetResourcePathByName_CachedFileChanges_ReextractsResource()
        {
            Register("AlisRegistryBranch1", CreateZip(("data/file.txt", "hello")));

            string first = AssetRegistry.GetResourcePathByName("data/file.txt");
            _tempPaths.Add(first);
            Assert.Equal("hello", ReadAllText(first));

            string cached = AssetRegistry.GetResourcePathByName("data/file.txt");
            Assert.Equal(first, cached);

            File.Delete(first);
            string afterDelete = AssetRegistry.GetResourcePathByName("data/file.txt");
            Assert.Equal(first, afterDelete);
            Assert.Equal("hello", ReadAllText(afterDelete));

            File.WriteAllBytes(afterDelete, Encoding.UTF8.GetBytes("different-length"));
            string afterLengthChange = AssetRegistry.GetResourcePathByName("data/file.txt");
            Assert.Equal("hello", ReadAllText(afterLengthChange));

            File.SetLastWriteTimeUtc(afterLengthChange, new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            string afterTimeChange = AssetRegistry.GetResourcePathByName("data/file.txt");
            Assert.Equal("hello", ReadAllText(afterTimeChange));
            Assert.NotEqual(new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc), File.GetLastWriteTimeUtc(afterTimeChange));
        }

        /// <summary>
        ///     Verifies an existing validated temp file is reused after path-cache invalidation,
        ///     while a timestamp mismatch forces extraction.
        /// </summary>
        [Fact]
        public void GetResourcePathByName_ValidatedTempPathReuseAndTimestampMismatch()
        {
            byte[] zip = CreateZip(("docs/readme.txt", "validated"));
            Register("AlisRegistryBranch2", zip);
            string first = AssetRegistry.GetResourcePathByName("docs/readme.txt");
            _tempPaths.Add(first);
            DateTime extractedTime = File.GetLastWriteTimeUtc(first);

            Register("AlisRegistryBranch2", zip);
            string reused = AssetRegistry.GetResourcePathByName("docs/readme.txt");
            Assert.Equal(first, reused);
            Assert.Equal("validated", ReadAllText(reused));
            Assert.Equal(extractedTime, File.GetLastWriteTimeUtc(reused));

            Register("AlisRegistryBranch2", zip);
            File.SetLastWriteTimeUtc(first, new DateTime(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc));
            string reextracted = AssetRegistry.GetResourcePathByName("docs/readme.txt");
            Assert.Equal("validated", ReadAllText(reextracted));
            Assert.Equal(extractedTime, File.GetLastWriteTimeUtc(reextracted));
        }

        /// <summary>
        ///     Verifies ambiguous filename entries fall back to suffix matching and listing filters directories.
        /// </summary>
        [Fact]
        public void LookupFallbacksAndResourceNames_HandleAmbiguityAndDirectories()
        {
            Register("AlisRegistryBranch3", CreateZip(
                ("alpha/folder/file.txt", "alpha"),
                ("beta/folder/file.txt", "beta-body"),
                ("folder/", string.Empty),
                ("other/last.bin", "last")));

            using (MemoryStream stream = AssetRegistry.GetResourceMemoryStreamByName("folder/file.txt"))
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
            {
                Assert.Equal("alpha", reader.ReadToEnd());
            }

            Assert.Equal(5, AssetRegistry.GetResourceLength("folder/file.txt"));
            Assert.Throws<FileNotFoundException>(() => AssetRegistry.GetResourceMemoryStreamByName("missing/folder/file.txt"));

            string[] all = AssetRegistry.GetResourceNames();
            Assert.Equal(new[] { "alpha/folder/file.txt", "beta/folder/file.txt", "other/last.bin" }, all);

            string[] filtered = AssetRegistry.GetResourceNames("\\ALPHA/");
            Assert.Equal(new[] { "alpha/folder/file.txt" }, filtered);

            string[] blankPrefix = AssetRegistry.GetResourceNames("   ");
            Assert.Equal(3, blankPrefix.Length);
        }
    }
}
