using System;
using System.IO;
using System.Text;

namespace Alis.App.Engine.Core
{
    /// <summary>
    ///     Crash-safe file writes: content is written and flushed to a unique temporary sibling
    ///     file and then atomically moved over the destination. A failed write leaves the previous
    ///     destination intact and removes the temporary file.
    /// </summary>
    public static class AtomicFile
    {
        /// <summary>Writes text atomically using the supplied encoding.</summary>
        public static void WriteAllText(string path, string contents, Encoding encoding = null)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A destination path is required.", nameof(path));
            }

            byte[] bytes;
            Encoding effective = encoding ?? new UTF8Encoding(false);
            byte[] preamble = effective.GetPreamble();
            byte[] payload = effective.GetBytes(contents ?? string.Empty);
            if (preamble != null && preamble.Length > 0)
            {
                bytes = new byte[preamble.Length + payload.Length];
                Buffer.BlockCopy(preamble, 0, bytes, 0, preamble.Length);
                Buffer.BlockCopy(payload, 0, bytes, preamble.Length, payload.Length);
            }
            else
            {
                bytes = payload;
            }

            WriteAllBytes(path, bytes);
        }

        /// <summary>Writes bytes atomically to the destination path.</summary>
        public static void WriteAllBytes(string path, byte[] contents)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A destination path is required.", nameof(path));
            }

            string fullPath = Path.GetFullPath(path);
            string directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string tempPath = fullPath + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                using (FileStream stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write,
                           FileShare.None))
                {
                    byte[] data = contents ?? Array.Empty<byte>();
                    if (data.Length > 0)
                    {
                        stream.Write(data, 0, data.Length);
                    }

                    stream.Flush(true);
                }

                File.Move(tempPath, fullPath, true);
            }
            catch
            {
                try
                {
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }
                }
                catch
                {
                    // Best-effort temporary cleanup.
                }

                throw;
            }
        }
    }
}
