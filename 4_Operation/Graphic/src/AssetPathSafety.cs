using System;
using System.IO;

namespace Alis.Core.Graphic
{
    /// <summary>
    ///     Shared path-containment helpers for asset and texture lookups. Relative asset paths
    ///     must never escape the project root through traversal segments, rooted paths, drive
    ///     prefixes or platform-specific separators.
    /// </summary>
    public static class AssetPathSafety
    {
        /// <summary>
        ///     Returns whether the supplied asset path is a safe project-relative path. Empty
        ///     segments, dot segments, traversal segments, rooted paths and drive prefixes are
        ///     rejected.
        /// </summary>
        public static bool IsSafeRelativePath(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return false;
            }

            string normalized = relativePath.Trim().Replace('\\', '/');
            if (normalized.Length == 0 || normalized[0] == '/' || normalized.IndexOf(':') >= 0 ||
                Path.IsPathRooted(normalized))
            {
                return false;
            }

            string[] segments = normalized.Split('/');
            for (int i = 0; i < segments.Length; i++)
            {
                string segment = segments[i];
                if (segment.Length == 0 || segment == "." || segment == "..")
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        ///     Resolves a relative asset path under a project root and verifies that the resulting
        ///     full path remains inside that root.
        /// </summary>
        public static bool TryResolveUnderRoot(string projectRoot, string relativePath, out string fullPath)
        {
            fullPath = null;
            if (string.IsNullOrWhiteSpace(projectRoot) || !IsSafeRelativePath(relativePath))
            {
                return false;
            }

            try
            {
                string root = Path.GetFullPath(projectRoot)
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string normalizedRelative = relativePath.Trim().Replace('\\', Path.DirectorySeparatorChar)
                    .Replace('/', Path.DirectorySeparatorChar);
                string candidate = Path.GetFullPath(Path.Combine(root, normalizedRelative));
                string prefix = root + Path.DirectorySeparatorChar;
                if (!candidate.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return false;
                }

                fullPath = candidate;
                return true;
            }
            catch
            {
                fullPath = null;
                return false;
            }
        }
    }
}
