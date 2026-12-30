using System;
using System.Collections.Generic;
using System.IO;

namespace Alis.App.Engine.Menus
{
    /// <summary>A single documentation match returned by the Help documentation index.</summary>
    internal sealed class DocumentationSearchResult
    {
        /// <summary>Gets the document title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets the repository-relative markdown path.</summary>
        public string RelativePath { get; set; } = string.Empty;

        /// <summary>Gets a short matching line or summary snippet.</summary>
        public string Snippet { get; set; } = string.Empty;

        /// <summary>Gets the one-based matching line number, or zero.</summary>
        public int LineNumber { get; set; }

        /// <summary>Gets the relevance score.</summary>
        public int Score { get; set; }
    }

    /// <summary>
    ///     Indexes every Markdown documentation file in the Alis repository and powers the
    ///     searchable Help menu and documentation modal.
    /// </summary>
    internal static class DocumentationIndex
    {
        /// <summary>
        /// The gate
        /// </summary>
        private static readonly object Gate = new object();
        /// <summary>
        /// The directories to skip while scanning documentation.
        /// </summary>
        private static readonly string[] SkipDirectories =
        {
            ".git", ".vs", ".idea", "bin", "obj", "node_modules", "Builds", "Library", "Temp", "Logs",
            ".test", ".publish", "dist", "artifacts"
        };
        /// <summary>
        /// The indexed documentation entries.
        /// </summary>
        private static List<IndexedDocument> _entries;
        /// <summary>
        /// The root path used for the cached index.
        /// </summary>
        private static string _indexedRoot = "\0";
        /// <summary>
        /// The max indexed file bytes.
        /// </summary>
        private const int MaxIndexedFileBytes = 1024 * 1024;
        /// <summary>
        /// The max indexed documents.
        /// </summary>
        private const int MaxIndexedDocuments = 500;

        /// <summary>Indexed markdown document metadata and lines.</summary>
        private sealed class IndexedDocument
        {
            /// <summary>
            /// The empty
            /// </summary>
            public string Title = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string RelativePath = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string Summary = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string Content = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string[] Lines = Array.Empty<string>();
            /// <summary>
            /// The list
            /// </summary>
            public List<string> Headings = new List<string>();
        }

        /// <summary>Finds the documentation root by walking up from a project or application path.</summary>
        internal static string FindDocumentationRoot(string startPath)
        {
            string candidate = NormalizePath(startPath);
            string root = WalkForRoot(candidate);
            if (root.Length > 0)
            {
                return root;
            }

            root = WalkForRoot(NormalizePath(AppContext.BaseDirectory));
            if (root.Length > 0)
            {
                return root;
            }

            return WalkForRoot(NormalizePath(Environment.CurrentDirectory));
        }

        /// <summary>Finds an ancestor directory that contains the repository docs folder.</summary>
        private static string WalkForRoot(string start)
        {
            if (string.IsNullOrEmpty(start))
            {
                return string.Empty;
            }

            try
            {
                string current = Directory.Exists(start) ? start : Path.GetDirectoryName(start);
                int guard = 0;
                while (!string.IsNullOrEmpty(current) && guard++ < 16)
                {
                    string docs = Path.Combine(current, "docs");
                    if (Directory.Exists(Path.Combine(docs, "implementation")) ||
                        (Directory.Exists(docs) && File.Exists(Path.Combine(current, "readme.md"))) ||
                        (Directory.Exists(docs) && File.Exists(Path.Combine(current, "README.md"))))
                    {
                        return current;
                    }

                    DirectoryInfo parent = Directory.GetParent(current);
                    current = parent?.FullName;
                }
            }
            catch
            {
                // Invalid or inaccessible paths yield an empty index root.
            }

            return string.Empty;
        }

        /// <summary>Searches indexed documentation below the detected repository root.</summary>
        internal static List<DocumentationSearchResult> Search(string startPath, string query, int maxResults = 12)
        {
            string root = FindDocumentationRoot(startPath);
            return SearchInRoot(root, query, maxResults);
        }

        /// <summary>Searches indexed documentation from an explicit repository root.</summary>
        internal static List<DocumentationSearchResult> SearchInRoot(string root, string query, int maxResults = 12)
        {
            List<DocumentationSearchResult> results = new List<DocumentationSearchResult>();
            string normalizedRoot = NormalizePath(root);
            if (normalizedRoot.Length == 0)
            {
                return results;
            }

            List<IndexedDocument> entries = EnsureIndex(normalizedRoot);
            if (entries == null || entries.Count == 0)
            {
                return results;
            }

            string needle = (query ?? string.Empty).Trim();
            string[] tokens = needle.Length == 0
                ? Array.Empty<string>()
                : needle.Split(new[] {' ', '\t'}, StringSplitOptions.RemoveEmptyEntries);
            int limit = Math.Max(1, maxResults);
            for (int i = 0; i < entries.Count; i++)
            {
                IndexedDocument entry = entries[i];
                if (needle.Length == 0)
                {
                    results.Add(new DocumentationSearchResult
                    {
                        Title = entry.Title,
                        RelativePath = entry.RelativePath,
                        Snippet = entry.Summary,
                        LineNumber = 0,
                        Score = 0
                    });
                    continue;
                }

                int score = ScoreEntry(entry, needle, tokens);
                if (score <= 0)
                {
                    continue;
                }

                FindSnippet(entry, needle, tokens, out string snippet, out int lineNumber);
                results.Add(new DocumentationSearchResult
                {
                    Title = entry.Title,
                    RelativePath = entry.RelativePath,
                    Snippet = snippet,
                    LineNumber = lineNumber,
                    Score = score
                });
            }

            results.Sort((left, right) =>
            {
                int score = right.Score.CompareTo(left.Score);
                if (score != 0)
                {
                    return score;
                }

                int title = string.Compare(left.Title, right.Title, StringComparison.OrdinalIgnoreCase);
                return title != 0
                    ? title
                    : string.Compare(left.RelativePath, right.RelativePath, StringComparison.OrdinalIgnoreCase);
            });
            if (results.Count > limit)
            {
                results.RemoveRange(limit, results.Count - limit);
            }

            return results;
        }

        /// <summary>Returns the number of indexed Markdown documents under a root.</summary>
        internal static int IndexedDocumentCount(string startPath)
        {
            string root = NormalizePath(startPath);
            if (root.Length == 0)
            {
                root = FindDocumentationRoot(startPath);
            }

            if (root.Length == 0)
            {
                return 0;
            }

            List<IndexedDocument> entries = EnsureIndex(root);
            return entries != null ? entries.Count : 0;
        }

        /// <summary>Returns the title of a document if it is indexed.</summary>
        internal static string FindTitle(string root, string relativePath)
        {
            string normalizedRoot = NormalizePath(root);
            List<IndexedDocument> entries = normalizedRoot.Length > 0 ? EnsureIndex(normalizedRoot) : null;
            if (entries == null)
            {
                return Path.GetFileNameWithoutExtension(relativePath ?? string.Empty);
            }

            string normalizedRelative = NormalizeRelativePath(relativePath);
            for (int i = 0; i < entries.Count; i++)
            {
                if (string.Equals(entries[i].RelativePath, normalizedRelative, StringComparison.OrdinalIgnoreCase))
                {
                    return entries[i].Title;
                }
            }

            return Path.GetFileNameWithoutExtension(relativePath ?? string.Empty);
        }

        /// <summary>Reads a documentation markdown file safely below a repository root.</summary>
        internal static bool TryReadDocument(string root, string relativePath, out string content, out string error)
        {
            content = string.Empty;
            error = string.Empty;
            string normalizedRoot = NormalizePath(root);
            string normalizedRelative = NormalizeRelativePath(relativePath);
            if (normalizedRoot.Length == 0 || normalizedRelative.Length == 0)
            {
                error = "Documentation path is empty.";
                return false;
            }

            try
            {
                string fullPath = Path.GetFullPath(Path.Combine(normalizedRoot,
                    normalizedRelative.Replace('/', Path.DirectorySeparatorChar)));
                string prefix = normalizedRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (!fullPath.StartsWith(prefix, StringComparison.Ordinal) || !File.Exists(fullPath))
                {
                    error = "Documentation file was not found.";
                    return false;
                }

                content = File.ReadAllText(fullPath);
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        /// <summary>Clears the cached index, primarily for tests.</summary>
        internal static void ResetCacheForTests()
        {
            lock (Gate)
            {
                _entries = null;
                _indexedRoot = "\0";
            }
        }

        /// <summary>Builds or returns the cached index for a normalized repository root.</summary>
        private static List<IndexedDocument> EnsureIndex(string normalizedRoot)
        {
            lock (Gate)
            {
                if (_entries != null && string.Equals(_indexedRoot, normalizedRoot, StringComparison.Ordinal))
                {
                    return _entries;
                }

                List<IndexedDocument> entries = BuildIndex(normalizedRoot);
                _entries = entries;
                _indexedRoot = normalizedRoot;
                return entries;
            }
        }

        /// <summary>Recursively scans Markdown files and parses their searchable metadata.</summary>
        private static List<IndexedDocument> BuildIndex(string root)
        {
            List<IndexedDocument> entries = new List<IndexedDocument>();
            Stack<string> pending = new Stack<string>();
            pending.Push(root);
            while (pending.Count > 0 && entries.Count < MaxIndexedDocuments)
            {
                string directory = pending.Pop();
                string[] files;
                try
                {
                    files = Directory.GetFiles(directory, "*.md");
                }
                catch
                {
                    continue;
                }

                for (int i = 0; i < files.Length && entries.Count < MaxIndexedDocuments; i++)
                {
                    IndexedDocument document = ReadDocument(root, files[i]);
                    if (document != null)
                    {
                        entries.Add(document);
                    }
                }

                string[] directories;
                try
                {
                    directories = Directory.GetDirectories(directory);
                }
                catch
                {
                    continue;
                }

                for (int i = 0; i < directories.Length; i++)
                {
                    string name = Path.GetFileName(directories[i]);
                    if (!ShouldSkipDirectory(name))
                    {
                        pending.Push(directories[i]);
                    }
                }
            }

            entries.Sort((left, right) =>
                string.Compare(left.RelativePath, right.RelativePath, StringComparison.OrdinalIgnoreCase));
            return entries;
        }

        /// <summary>Reads and parses one markdown document.</summary>
        private static IndexedDocument ReadDocument(string root, string fullPath)
        {
            try
            {
                FileInfo info = new FileInfo(fullPath);
                if (!info.Exists || info.Length <= 0 || info.Length > MaxIndexedFileBytes)
                {
                    return null;
                }

                string[] lines = File.ReadAllLines(fullPath);
                if (lines.Length == 0)
                {
                    return null;
                }

                string relative = MakeRelativePath(root, fullPath);
                string title = string.Empty;
                string summary = string.Empty;
                List<string> headings = new List<string>();
                for (int i = 0; i < lines.Length; i++)
                {
                    string trimmed = lines[i].Trim();
                    if (trimmed.Length == 0)
                    {
                        continue;
                    }

                    if (trimmed.StartsWith("#", StringComparison.Ordinal))
                    {
                        string heading = trimmed.TrimStart('#', ' ').Trim();
                        if (heading.Length > 0)
                        {
                            headings.Add(heading);
                            if (title.Length == 0 && trimmed.StartsWith("# ", StringComparison.Ordinal))
                            {
                                title = heading;
                            }
                        }
                    }
                    else if (summary.Length == 0 &&
                             !trimmed.StartsWith("```", StringComparison.Ordinal) &&
                             !trimmed.StartsWith("|", StringComparison.Ordinal) &&
                             !trimmed.StartsWith("<!--", StringComparison.Ordinal))
                    {
                        summary = TrimSnippet(trimmed, 150);
                    }
                }

                if (title.Length == 0 && headings.Count > 0)
                {
                    title = headings[0];
                }

                if (title.Length == 0)
                {
                    title = Path.GetFileNameWithoutExtension(fullPath);
                }

                if (summary.Length == 0)
                {
                    summary = relative;
                }

                return new IndexedDocument
                {
                    Title = title,
                    RelativePath = relative,
                    Summary = summary,
                    Content = string.Join("\n", lines),
                    Lines = lines,
                    Headings = headings
                };
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Scores one document against the full query and its tokens.</summary>
        private static int ScoreEntry(IndexedDocument entry, string needle, string[] tokens)
        {
            int score = 0;
            for (int i = 0; i < tokens.Length; i++)
            {
                string token = tokens[i];
                bool title = Contains(entry.Title, token);
                bool path = Contains(entry.RelativePath, token);
                bool headings = ContainsAny(entry.Headings, token);
                bool content = entry.Content.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
                if (!title && !path && !headings && !content)
                {
                    return 0;
                }

                if (title)
                {
                    score += 70;
                }
                else if (path)
                {
                    score += 45;
                }
                else if (headings)
                {
                    score += 30;
                }
                else
                {
                    score += 12;
                }
            }

            if (string.Equals(entry.Title, needle, StringComparison.OrdinalIgnoreCase))
            {
                score += 120;
            }
            else if (entry.Title.StartsWith(needle, StringComparison.OrdinalIgnoreCase))
            {
                score += 60;
            }
            else if (Contains(entry.Title, needle))
            {
                score += 45;
            }

            if (Contains(entry.RelativePath, needle))
            {
                score += 25;
            }

            if (ContainsAny(entry.Headings, needle))
            {
                score += 25;
            }

            if (entry.Content.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                score += 18;
            }

            return score;
        }

        /// <summary>Finds the best matching content line for a documentation snippet.</summary>
        private static void FindSnippet(IndexedDocument entry, string needle, string[] tokens, out string snippet,
            out int lineNumber)
        {
            snippet = entry.Summary;
            lineNumber = 0;
            for (int i = 0; i < entry.Lines.Length; i++)
            {
                string line = entry.Lines[i];
                if (Contains(line, needle))
                {
                    snippet = TrimSnippet(line.Trim(), 150);
                    lineNumber = i + 1;
                    return;
                }
            }

            for (int i = 0; i < entry.Lines.Length; i++)
            {
                string line = entry.Lines[i];
                for (int t = 0; t < tokens.Length; t++)
                {
                    if (Contains(line, tokens[t]))
                    {
                        snippet = TrimSnippet(line.Trim(), 150);
                        lineNumber = i + 1;
                        return;
                    }
                }
            }
        }

        /// <summary>Normalizes a path to an absolute path without trailing separators.</summary>
        private static string NormalizePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }

            try
            {
                return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
            catch
            {
                return path.Trim().TrimEnd('/', '\\');
            }
        }

        /// <summary>Normalizes a repository-relative path to forward slashes.</summary>
        private static string NormalizeRelativePath(string relativePath)
        {
            return (relativePath ?? string.Empty).Trim().Replace('\\', '/').TrimStart('/');
        }

        /// <summary>Builds a forward-slash relative path from a root.</summary>
        private static string MakeRelativePath(string root, string fullPath)
        {
            try
            {
                return Path.GetRelativePath(root, fullPath).Replace('\\', '/');
            }
            catch
            {
                return fullPath.Replace('\\', '/');
            }
        }

        /// <summary>Checks whether a directory name belongs to a skipped build/tooling folder.</summary>
        private static bool ShouldSkipDirectory(string name)
        {
            for (int i = 0; i < SkipDirectories.Length; i++)
            {
                if (string.Equals(name, SkipDirectories[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Checks for a case-insensitive substring.</summary>
        private static bool Contains(string value, string needle)
        {
            return !string.IsNullOrEmpty(value) && !string.IsNullOrEmpty(needle) &&
                   value.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Checks whether any heading contains a case-insensitive substring.</summary>
        private static bool ContainsAny(List<string> values, string needle)
        {
            if (values == null)
            {
                return false;
            }

            for (int i = 0; i < values.Count; i++)
            {
                if (Contains(values[i], needle))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Truncates snippet text with an ellipsis.</summary>
        private static string TrimSnippet(string text, int maxLength)
        {
            string value = (text ?? string.Empty).Trim();
            if (value.Length <= maxLength)
            {
                return value;
            }

            return value.Substring(0, Math.Max(1, maxLength - 3)) + "...";
        }
    }
}
