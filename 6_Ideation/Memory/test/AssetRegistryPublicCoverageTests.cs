// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AssetRegistryPublicCoverageTests.cs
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
using System.Text;
using Xunit;

namespace Alis.Core.Aspect.Memory.Test
{
    /// <summary>
    ///     Public API coverage tests for AssetRegistry resource enumeration, length lookup,
    ///     cache invalidation, malformed archives and loader stream edge cases.
    /// </summary>
    [Collection("AssetRegistryCollection")]
    public class AssetRegistryPublicCoverageTests : IDisposable
    {
        private readonly string _savedActiveAssembly;

        /// <summary>
        ///     Saves the active assembly so the test leaves shared static state unchanged.
        /// </summary>
        public AssetRegistryPublicCoverageTests()
        {
            _savedActiveAssembly = AssetRegistry.ActiveAssemblyName;
        }

        /// <summary>
        ///     Restores the active assembly after each test.
        /// </summary>
        public void Dispose()
        {
            AssetRegistry.ActiveAssemblyName = _savedActiveAssembly;
        }

        private static string UniqueAssembly(string prefix)
        {
            return prefix + "_" + Guid.NewGuid().ToString("N");
        }

        private static void ActivateAssembly(string assemblyName, Func<Stream> loader)
        {
            AssetRegistry.ActiveAssemblyName = null;
            AssetRegistry.RegisterAssembly(assemblyName, loader);
        }

        private static byte[] CreateZipBytes(params (string Name, string Content)[] entries)
        {
            using MemoryStream ms = new MemoryStream();
            using (ZipArchive zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
            {
                foreach ((string name, string content) in entries)
                {
                    ZipArchiveEntry entry = zip.CreateEntry(name);
                    using Stream stream = entry.Open();
                    byte[] bytes = Encoding.UTF8.GetBytes(content);
                    if (bytes.Length > 0)
                    {
                        stream.Write(bytes, 0, bytes.Length);
                    }
                }
            }

            return ms.ToArray();
        }

        private static byte[] CorruptCentralDirectorySignature(byte[] zipBytes)
        {
            byte[] corrupted = (byte[])zipBytes.Clone();
            int eocd = -1;
            for (int i = corrupted.Length - 22; i >= 0; i--)
            {
                if (corrupted[i] == 0x50 && corrupted[i + 1] == 0x4B &&
                    corrupted[i + 2] == 0x05 && corrupted[i + 3] == 0x06)
                {
                    eocd = i;
                    break;
                }
            }

            Assert.True(eocd >= 0, "End of central directory signature was not found.");
            int centralDirectoryOffset = corrupted[eocd + 16] |
                                         (corrupted[eocd + 17] << 8) |
                                         (corrupted[eocd + 18] << 16) |
                                         (corrupted[eocd + 19] << 24);
            corrupted[centralDirectoryOffset] = 0;
            return corrupted;
        }

        [Fact]
        public void RegisterAssembly_WhenReRegisteringSameAssembly_ResetsPathAndFileInfoCaches()
        {
            string assemblyName = UniqueAssembly("ReRegister");
            byte[] firstZip = CreateZipBytes(("docs/readme.txt", "first"), ("keep.txt", "keep"));
            ActivateAssembly(assemblyName, () => new MemoryStream(firstZip, false));

            string firstPath = AssetRegistry.GetResourcePathByName("docs/readme.txt");
            Assert.Equal("first", File.ReadAllText(firstPath));

            string secondPath = AssetRegistry.GetResourcePathByName("docs/readme.txt");
            string thirdPath = AssetRegistry.GetResourcePathByName("docs/readme.txt");
            string fourthPath = AssetRegistry.GetResourcePathByName("docs/readme.txt");
            Assert.Equal(firstPath, secondPath);
            Assert.Equal(firstPath, thirdPath);
            Assert.Equal(firstPath, fourthPath);

            byte[] secondZip = CreateZipBytes(("docs/readme.txt", "second version"), ("keep.txt", "keep"));
            AssetRegistry.RegisterAssembly(assemblyName, () => new MemoryStream(secondZip, false));

            string refreshedPath = AssetRegistry.GetResourcePathByName("docs/readme.txt");
            Assert.Equal(firstPath, refreshedPath);
            Assert.Equal("second version", File.ReadAllText(refreshedPath));
        }

        [Fact]
        public void RegisterAssembly_WhenRegisteringAnotherAssembly_PreservesExistingAssemblyCache()
        {
            string firstAssembly = UniqueAssembly("FirstAssembly");
            string secondAssembly = UniqueAssembly("SecondAssembly");
            byte[] firstZip = CreateZipBytes(("first.txt", "first content"));
            ActivateAssembly(firstAssembly, () => new MemoryStream(firstZip, false));

            string firstPath = AssetRegistry.GetResourcePathByName("first.txt");
            Assert.Equal("first content", File.ReadAllText(firstPath));

            AssetRegistry.GetResourcePathByName("first.txt");
            AssetRegistry.GetResourcePathByName("first.txt");

            byte[] secondZip = CreateZipBytes(("second.txt", "second content"));
            AssetRegistry.RegisterAssembly(secondAssembly, () => new MemoryStream(secondZip, false));

            string preservedPath = AssetRegistry.GetResourcePathByName("first.txt");
            Assert.Equal(firstPath, preservedPath);
            Assert.Equal("first content", File.ReadAllText(preservedPath));

            AssetRegistry.ActiveAssemblyName = secondAssembly;
            string secondPath = AssetRegistry.GetResourcePathByName("second.txt");
            Assert.Equal("second content", File.ReadAllText(secondPath));
        }

        [Fact]
        public void GetResourceNames_WhenArchiveHasFilesAndDirectoryEntries_ReturnsSortedFileNames()
        {
            string assemblyName = UniqueAssembly("NamesSorted");
            byte[] zipBytes = CreateZipBytes(
                ("zeta/last.txt", "last"),
                ("folder/", string.Empty),
                ("alpha/first.txt", "first"),
                ("alpha/Deep.txt", "deep"));
            ActivateAssembly(assemblyName, () => new MemoryStream(zipBytes, false));

            string[] names = AssetRegistry.GetResourceNames();

            Assert.Equal(new[] {"alpha/Deep.txt", "alpha/first.txt", "zeta/last.txt"}, names);
        }

        [Fact]
        public void GetResourceNames_WhenPrefixProvided_FiltersCaseInsensitivelyAndNormalizesSeparators()
        {
            string assemblyName = UniqueAssembly("NamesPrefix");
            byte[] zipBytes = CreateZipBytes(
                ("alpha/a.txt", "a"),
                ("beta/b.txt", "b"),
                ("alpha/nested/c.txt", "c"));
            ActivateAssembly(assemblyName, () => new MemoryStream(zipBytes, false));

            string[] names = AssetRegistry.GetResourceNames("\\ALPHA\\");

            Assert.Equal(new[] {"alpha/a.txt", "alpha/nested/c.txt"}, names);
            Assert.Empty(AssetRegistry.GetResourceNames("missing"));
        }

        [Fact]
        public void GetResourceNames_WhenArchiveIsEmpty_ReturnsEmptyArray()
        {
            string assemblyName = UniqueAssembly("NamesEmpty");
            byte[] zipBytes = CreateZipBytes();
            ActivateAssembly(assemblyName, () => new MemoryStream(zipBytes, false));

            string[] names = AssetRegistry.GetResourceNames();

            Assert.Empty(names);
        }

        [Fact]
        public void GetResourceNames_WhenActiveAssemblyIsNull_ThrowsInvalidOperationException()
        {
            AssetRegistry.ActiveAssemblyName = null;

            InvalidOperationException exception =
                Assert.Throws<InvalidOperationException>(() => AssetRegistry.GetResourceNames());

            Assert.Contains("No active assembly is configured", exception.Message);
        }

        [Fact]
        public void GetResourceNames_WhenActiveAssemblyHasNoLoader_ThrowsInvalidOperationException()
        {
            string missingAssembly = UniqueAssembly("MissingLoader");
            AssetRegistry.ActiveAssemblyName = missingAssembly;

            InvalidOperationException exception =
                Assert.Throws<InvalidOperationException>(() => AssetRegistry.GetResourceNames());

            Assert.Contains(missingAssembly, exception.Message);
        }

        [Fact]
        public void GetResourceLength_WhenResourceExists_ReturnsUtf8ByteLength()
        {
            string assemblyName = UniqueAssembly("LengthExisting");
            byte[] zipBytes = CreateZipBytes(("data/file.txt", "héllo"));
            ActivateAssembly(assemblyName, () => new MemoryStream(zipBytes, false));

            long length = AssetRegistry.GetResourceLength("data/file.txt");

            Assert.Equal(6, length);
            Assert.Equal(6, AssetRegistry.GetResourceLength("DATA\\FILE.TXT"));
        }

        [Fact]
        public void GetResourceLength_WhenOnlyFileNameIsProvided_FindsUniqueEntry()
        {
            string assemblyName = UniqueAssembly("LengthFileName");
            byte[] zipBytes = CreateZipBytes(("folder/unique.bin", "12345"));
            ActivateAssembly(assemblyName, () => new MemoryStream(zipBytes, false));

            long length = AssetRegistry.GetResourceLength("unique.bin");

            Assert.Equal(5, length);
        }

        [Fact]
        public void GetResourceLength_WhenResourceDoesNotExist_ThrowsFileNotFoundException()
        {
            string assemblyName = UniqueAssembly("LengthMissing");
            byte[] zipBytes = CreateZipBytes(("file.txt", "content"));
            ActivateAssembly(assemblyName, () => new MemoryStream(zipBytes, false));

            FileNotFoundException exception =
                Assert.Throws<FileNotFoundException>(() => AssetRegistry.GetResourceLength("missing.txt"));

            Assert.Contains("missing.txt", exception.Message);
        }

        [Fact]
        public void GetResourceLength_WhenResourceNameIsWhitespace_ThrowsArgumentException()
        {
            string assemblyName = UniqueAssembly("LengthWhitespace");
            byte[] zipBytes = CreateZipBytes(("file.txt", "content"));
            ActivateAssembly(assemblyName, () => new MemoryStream(zipBytes, false));

            ArgumentException exception =
                Assert.Throws<ArgumentException>(() => AssetRegistry.GetResourceLength("   "));

            Assert.Contains("resourceName cannot be empty", exception.Message);
        }

        [Fact]
        public void GetResourceLength_WhenActiveAssemblyIsNull_ThrowsInvalidOperationException()
        {
            AssetRegistry.ActiveAssemblyName = null;

            InvalidOperationException exception =
                Assert.Throws<InvalidOperationException>(() => AssetRegistry.GetResourceLength("file.txt"));

            Assert.Contains("No active assembly is configured", exception.Message);
        }

        [Fact]
        public void GetResourceLength_WhenActiveAssemblyHasNoLoader_ThrowsInvalidOperationException()
        {
            string missingAssembly = UniqueAssembly("LengthMissingLoader");
            AssetRegistry.ActiveAssemblyName = missingAssembly;

            InvalidOperationException exception =
                Assert.Throws<InvalidOperationException>(() => AssetRegistry.GetResourceLength("file.txt"));

            Assert.Contains(missingAssembly, exception.Message);
        }

        [Fact]
        public void GetResourceNames_WhenArchiveIsInvalid_ThrowsInvalidDataExceptionAndDisposesLoaderStream()
        {
            string assemblyName = UniqueAssembly("InvalidZip");
            byte[] invalidBytes = Encoding.UTF8.GetBytes("not a valid zip archive");
            ControlledStream stream = new ControlledStream(invalidBytes, true, false, invalidBytes.Length, 0);
            ActivateAssembly(assemblyName, () => stream);

            Assert.Throws<InvalidDataException>(() => AssetRegistry.GetResourceNames());

            Assert.True(stream.IsDisposed);
        }

        [Fact]
        public void GetResourceNames_WhenCentralDirectoryIsCorrupted_ThrowsAndRecoversAfterReRegistration()
        {
            string assemblyName = UniqueAssembly("CorruptCentralDirectory");
            byte[] validZip = CreateZipBytes(("file.txt", "content"));
            byte[] corruptedZip = CorruptCentralDirectorySignature(validZip);
            ActivateAssembly(assemblyName, () => new MemoryStream(corruptedZip, false));

            Assert.Throws<InvalidDataException>(() => AssetRegistry.GetResourceNames());

            AssetRegistry.RegisterAssembly(assemblyName, () => new MemoryStream(validZip, false));
            Assert.Equal(new[] {"file.txt"}, AssetRegistry.GetResourceNames());
        }

        [Fact]
        public void GetResourceNames_WhenLoaderStreamIsNonSeekable_ReturnsResourceNames()
        {
            string assemblyName = UniqueAssembly("NonSeekable");
            byte[] zipBytes = CreateZipBytes(("file.txt", "content"));
            ControlledStream stream = new ControlledStream(zipBytes, false, false, zipBytes.Length, 0);
            ActivateAssembly(assemblyName, () => stream);

            string[] names = AssetRegistry.GetResourceNames();

            Assert.Equal(new[] {"file.txt"}, names);
            Assert.True(stream.IsDisposed);
        }

        [Fact]
        public void GetResourceNames_WhenLoaderStreamThrowsOnLength_PropagatesNotSupportedException()
        {
            string assemblyName = UniqueAssembly("LengthThrows");
            byte[] zipBytes = CreateZipBytes(("file.txt", "content"));
            ControlledStream stream = new ControlledStream(zipBytes, true, true, 0, 0);
            ActivateAssembly(assemblyName, () => stream);

            Assert.Throws<NotSupportedException>(() => AssetRegistry.GetResourceNames());
        }

        [Fact]
        public void GetResourceNames_WhenLoaderStreamPositionExceedsLength_ReturnsResourceNames()
        {
            string assemblyName = UniqueAssembly("PositionAfterLength");
            byte[] zipBytes = CreateZipBytes(("file.txt", "content"));
            ControlledStream stream = new ControlledStream(zipBytes, true, false, 0, 10);
            ActivateAssembly(assemblyName, () => stream);

            string[] names = AssetRegistry.GetResourceNames();

            Assert.Equal(new[] {"file.txt"}, names);
        }

        [Fact]
        public void GetResourceNames_WhenLoaderStreamLengthExceedsIntMax_ReturnsResourceNames()
        {
            string assemblyName = UniqueAssembly("HugeLength");
            byte[] zipBytes = CreateZipBytes(("file.txt", "content"));
            ControlledStream stream = new ControlledStream(zipBytes, true, false, (long)int.MaxValue + 1, 0);
            ActivateAssembly(assemblyName, () => stream);

            string[] names = AssetRegistry.GetResourceNames();

            Assert.Equal(new[] {"file.txt"}, names);
        }

        [Fact]
        public void GetResourceNames_WhenLoaderStreamOverReportsLength_ReturnsResourceNames()
        {
            string assemblyName = UniqueAssembly("OverReportedLength");
            byte[] zipBytes = CreateZipBytes(("file.txt", "content"));
            ControlledStream stream = new ControlledStream(zipBytes, true, false, zipBytes.Length + 8, 0);
            ActivateAssembly(assemblyName, () => stream);

            string[] names = AssetRegistry.GetResourceNames();

            Assert.Equal(new[] {"file.txt"}, names);
            using MemoryStream memory = AssetRegistry.GetResourceMemoryStreamByName("file.txt");
            using StreamReader reader = new StreamReader(memory);
            Assert.Equal("content", reader.ReadToEnd());
        }

        private sealed class ControlledStream : Stream
        {
            private readonly byte[] _data;
            private readonly bool _canSeek;
            private readonly bool _throwOnLength;
            private readonly long _reportedLength;
            private readonly long _reportedPosition;
            private int _offset;
            private bool _disposed;

            public ControlledStream(byte[] data, bool canSeek, bool throwOnLength, long reportedLength,
                long reportedPosition)
            {
                _data = data;
                _canSeek = canSeek;
                _throwOnLength = throwOnLength;
                _reportedLength = reportedLength;
                _reportedPosition = reportedPosition;
            }

            public bool IsDisposed => _disposed;

            public override bool CanRead => true;

            public override bool CanSeek => _canSeek;

            public override bool CanWrite => false;

            public override long Length
            {
                get
                {
                    if (_throwOnLength)
                    {
                        throw new NotSupportedException();
                    }

                    return _reportedLength;
                }
            }

            public override long Position
            {
                get => _reportedPosition;
                set => throw new NotSupportedException();
            }

            public override void Flush()
            {
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                int remaining = _data.Length - _offset;
                if (remaining <= 0)
                {
                    return 0;
                }

                int toCopy = Math.Min(remaining, count);
                Array.Copy(_data, _offset, buffer, offset, toCopy);
                _offset += toCopy;
                return toCopy;
            }

            public override long Seek(long offset, SeekOrigin origin)
            {
                throw new NotSupportedException();
            }

            public override void SetLength(long value)
            {
                throw new NotSupportedException();
            }

            public override void Write(byte[] buffer, int offset, int count)
            {
                throw new NotSupportedException();
            }

            protected override void Dispose(bool disposing)
            {
                _disposed = true;
                base.Dispose(disposing);
            }
        }
    }
}
