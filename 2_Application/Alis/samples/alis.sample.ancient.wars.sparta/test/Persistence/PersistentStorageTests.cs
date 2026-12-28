//  --------------------------------------------------------------------------
//  File:PersistentStorageTests.cs
//  Tests for the filesystem implementation of the browser-safe persistence layer
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.IO;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Persistence
{
    /// <summary>Verifies the desktop branch of <see cref="PersistentStorage" />.</summary>
    public class PersistentStorageTests
    {
        /// <summary>
        /// News the temp folder
        /// </summary>
        /// <returns>The string</returns>
        private static string NewTempFolder()
        {
            return Path.Combine(Path.GetTempPath(), "alis_storage_" + Guid.NewGuid().ToString("N"));
        }

        /// <summary>Desktop mode reports filesystem use.</summary>
        [Fact]
        public void IsBrowser_IsFalseOnDesktopTestHost()
        {
            Assert.False(PersistentStorage.IsBrowser);
        }

        /// <summary>Read/write, length and wildcard listing follow normal filesystem semantics.</summary>
        [Fact]
        public void FileOperations_PreserveDesktopFilesystemSemantics()
        {
            string folder = NewTempFolder();
            try
            {
                PersistentStorage.CreateDirectory(folder);
                Assert.True(PersistentStorage.DirectoryExists(folder));

                string profilePath = Path.Combine(folder, "profile_player.json");
                string otherPath = Path.Combine(folder, "profile_beta.json");
                PersistentStorage.WriteAllText(profilePath, "{\"ProfileName\":\"Player\"}");
                PersistentStorage.WriteAllText(otherPath, "{\"ProfileName\":\"Beta\"}");

                Assert.True(PersistentStorage.FileExists(profilePath));
                Assert.Equal("{\"ProfileName\":\"Player\"}", PersistentStorage.ReadAllText(profilePath));
                Assert.True(PersistentStorage.GetLength(profilePath) > 0);
                Assert.NotEqual(DateTime.MinValue, PersistentStorage.GetLastWriteTimeUtc(profilePath));

                string[] matches = PersistentStorage.GetFiles(folder, "profile_*.json");
                Assert.Equal(2, matches.Length);
                Assert.Contains(profilePath, matches);

                PersistentStorage.DeleteFile(profilePath);
                Assert.False(PersistentStorage.FileExists(profilePath));
                Assert.Single(PersistentStorage.GetFiles(folder, "profile_*.json"));
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
        }

        /// <summary>Missing files behave like File.Exists and File.ReadAllText.</summary>
        [Fact]
        public void MissingFile_ReportsMissingAndThrowsOnRead()
        {
            string path = Path.Combine(NewTempFolder(), "missing.json");

            Assert.False(PersistentStorage.FileExists(path));
            Assert.ThrowsAny<IOException>(() => PersistentStorage.ReadAllText(path));
        }
    }
}
