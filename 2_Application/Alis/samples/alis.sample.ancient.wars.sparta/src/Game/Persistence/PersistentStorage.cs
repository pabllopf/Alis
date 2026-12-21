//  --------------------------------------------------------------------------
//  File:PersistentStorage.cs
//  Browser-safe persistent text storage: localStorage on WebAssembly, files on desktop
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Persistence
{
    /// <summary>
    ///     Stores profile and save text files. Desktop builds keep using the normal filesystem;
    ///     browser builds map paths onto window.localStorage so progress survives page reloads.
    /// </summary>
    internal static class PersistentStorage
    {
        [DllImport("emscripten", EntryPoint = "alisStorageGet", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr StorageGet(string key);

        [DllImport("emscripten", EntryPoint = "alisStorageSet", CallingConvention = CallingConvention.Cdecl)]
        private static extern int StorageSet(string key, string value);

        [DllImport("emscripten", EntryPoint = "alisStorageRemove", CallingConvention = CallingConvention.Cdecl)]
        private static extern void StorageRemove(string key);

        [DllImport("emscripten", EntryPoint = "alisStorageKeys", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr StorageKeys(string prefix);

        [DllImport("emscripten", EntryPoint = "alisStorageFree", CallingConvention = CallingConvention.Cdecl)]
        private static extern void StorageFree(IntPtr pointer);

        /// <summary>True when running inside a browser WebAssembly runtime.</summary>
        internal static bool IsBrowser => OperatingSystem.IsBrowser();

        /// <summary>Checks whether a stored text file exists.</summary>
        /// <param name="path">Logical file path.</param>
        /// <returns>True when the file exists.</returns>
        internal static bool FileExists(string path)
        {
            if (!IsBrowser)
            {
                return File.Exists(path);
            }

            IntPtr value = StorageGet(path);
            if (value == IntPtr.Zero)
            {
                return false;
            }

            StorageFree(value);
            return true;
        }

        /// <summary>Reads a text file.</summary>
        /// <param name="path">Logical file path.</param>
        /// <returns>The file content.</returns>
        internal static string ReadAllText(string path)
        {
            if (!IsBrowser)
            {
                return File.ReadAllText(path);
            }

            IntPtr value = StorageGet(path);
            if (value == IntPtr.Zero)
            {
                throw new FileNotFoundException("Stored browser file not found.", path);
            }

            try
            {
                return Marshal.PtrToStringUTF8(value) ?? string.Empty;
            }
            finally
            {
                StorageFree(value);
            }
        }

        /// <summary>Writes a text file, replacing any previous content.</summary>
        /// <param name="path">Logical file path.</param>
        /// <param name="content">Text to persist.</param>
        internal static void WriteAllText(string path, string content)
        {
            if (!IsBrowser)
            {
                File.WriteAllText(path, content);
                return;
            }

            if (StorageSet(path, content ?? string.Empty) == 0)
            {
                throw new IOException("Browser localStorage write failed.");
            }
        }

        /// <summary>Deletes a file if it exists.</summary>
        /// <param name="path">Logical file path.</param>
        internal static void DeleteFile(string path)
        {
            if (!IsBrowser)
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                return;
            }

            StorageRemove(path);
        }

        /// <summary>Ensures a directory exists.</summary>
        /// <param name="path">Logical directory path.</param>
        internal static void CreateDirectory(string path)
        {
            if (!IsBrowser && !string.IsNullOrEmpty(path))
            {
                Directory.CreateDirectory(path);
            }
        }

        /// <summary>Checks whether a directory contains any stored file.</summary>
        /// <param name="folder">Logical directory path.</param>
        /// <returns>True when any stored file starts with the folder prefix.</returns>
        internal static bool DirectoryExists(string folder)
        {
            if (!IsBrowser)
            {
                return Directory.Exists(folder);
            }

            return GetFiles(folder, "*").Length > 0;
        }

        /// <summary>Enumerates files inside a logical folder matching a simple wildcard pattern.</summary>
        /// <param name="folder">Logical directory path.</param>
        /// <param name="searchPattern">Search pattern such as <c>profile_*.json</c>.</param>
        /// <returns>Matching logical file paths.</returns>
        internal static string[] GetFiles(string folder, string searchPattern)
        {
            string pattern = string.IsNullOrEmpty(searchPattern) ? "*" : searchPattern;
            if (!IsBrowser)
            {
                return Directory.GetFiles(folder, pattern);
            }

            string prefix = folder.TrimEnd('/') + "/";
            List<string> results = new List<string>();
            IntPtr pointer = StorageKeys(prefix);
            if (pointer == IntPtr.Zero)
            {
                return results.ToArray();
            }

            try
            {
                string text = Marshal.PtrToStringUTF8(pointer) ?? string.Empty;
                if (text.Length == 0)
                {
                    return results.ToArray();
                }

                string[] keys = text.Split('\n');
                foreach (string key in keys)
                {
                    if (key.Length == 0 || !key.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    string fileName = key.Substring(prefix.Length);
                    if (fileName.IndexOf('/') >= 0 || !MatchesSimplePattern(fileName, pattern))
                    {
                        continue;
                    }

                    results.Add(key);
                }
            }
            finally
            {
                StorageFree(pointer);
            }

            return results.ToArray();
        }

        /// <summary>Gets the stored text length in bytes (used by save metadata caching).</summary>
        /// <param name="path">Logical file path.</param>
        /// <returns>Content length in bytes.</returns>
        internal static long GetLength(string path)
        {
            if (!IsBrowser)
            {
                return new FileInfo(path).Length;
            }

            return Encoding.UTF8.GetByteCount(ReadAllText(path));
        }

        /// <summary>Gets the last modification timestamp (browser storage has no timestamp).</summary>
        /// <param name="path">Logical file path.</param>
        /// <returns>UTC timestamp.</returns>
        internal static DateTime GetLastWriteTimeUtc(string path)
        {
            if (!IsBrowser)
            {
                return new FileInfo(path).LastWriteTimeUtc;
            }

            return DateTime.MinValue;
        }

        private static bool MatchesSimplePattern(string fileName, string pattern)
        {
            if (string.IsNullOrEmpty(pattern) || pattern == "*")
            {
                return true;
            }

            int star = pattern.IndexOf('*');
            if (star < 0)
            {
                return string.Equals(fileName, pattern, StringComparison.OrdinalIgnoreCase);
            }

            string prefix = pattern.Substring(0, star);
            string suffix = pattern.Substring(star + 1);
            return fileName.Length >= prefix.Length + suffix.Length &&
                   fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                   fileName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase);
        }
    }
}
