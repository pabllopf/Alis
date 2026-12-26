using System;
using System.IO;

using Alis.Core.Aspect.Data.Localization;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Safe project metadata helpers used by the editor status bars.
    /// </summary>
    public static class EditorProjectInfo
    {
        /// <summary>
        ///     Resolves the current Git branch by reading the nearest <c>.git/HEAD</c> file from a starting path.
        ///     Returns <c>No Git</c> when no repository metadata is available.
        /// </summary>
        public static string ResolveGitBranch(string startPath)
        {
            if (string.IsNullOrWhiteSpace(startPath))
            {
                return Loc.T("No Git");
            }

            try
            {
                string directory = Directory.Exists(startPath) ? startPath : Path.GetDirectoryName(startPath);
                for (int depth = 0; depth < 12 && !string.IsNullOrEmpty(directory); depth++)
                {
                    string gitPath = Path.Combine(directory, ".git");
                    if (File.Exists(gitPath))
                    {
                        string gitFile = File.ReadAllText(gitPath).Trim();
                        const string gitDirPrefix = "gitdir:";
                        if (gitFile.StartsWith(gitDirPrefix, StringComparison.OrdinalIgnoreCase))
                        {
                            string gitDir = gitFile.Substring(gitDirPrefix.Length).Trim();
                            gitPath = Path.IsPathRooted(gitDir)
                                ? gitDir
                                : Path.GetFullPath(Path.Combine(directory, gitDir));
                        }
                    }

                    string headPath = Path.Combine(gitPath, "HEAD");
                    if (File.Exists(headPath))
                    {
                        string head = File.ReadAllText(headPath).Trim();
                        const string prefix = "ref: refs/heads/";
                        if (head.StartsWith(prefix, StringComparison.Ordinal))
                        {
                            string branch = head.Substring(prefix.Length).Trim();
                            return string.IsNullOrEmpty(branch) ? "detached" : branch;
                        }

                        if (head.Length >= 7)
                        {
                            return head.Substring(0, 7);
                        }

                        return "detached";
                    }

                    DirectoryInfo parent = Directory.GetParent(directory);
                    directory = parent != null ? parent.FullName : null;
                }
            }
            catch
            {
                // Filesystem unavailable or unreadable.
            }

            return Loc.T("No Git");
        }
    }
}
