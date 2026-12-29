using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Alis.App.Engine.Engine2D;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Loads, saves, creates and lists C# script files for the active project. Desktop
    ///     projects use the project folder on disk; browser hosts persist scripts in local storage.
    /// </summary>
    public static class ScriptStorage
    {
        /// <summary>Folder name used for newly created project scripts.</summary>
        public const string ScriptsFolder = "Scripts";

        /// <summary>
        /// The browser prefix
        /// </summary>
        private const string BrowserPrefix = "script.";
        /// <summary>
        /// The utf encoding
        /// </summary>
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        /// <summary>Resolves the project script directory on disk.</summary>
        public static string GetScriptsDirectory(string projectRoot)
        {
            return Path.Combine(ResolveProjectRoot(projectRoot), "Assets", ScriptsFolder);
        }

        /// <summary>Lists project-relative C# script files sorted by path.</summary>
        public static List<string> ListScripts(string projectRoot)
        {
            List<string> scripts = new List<string>();
            if (Engine2DPlatform.IsBrowser())
            {
                string[] keys = Engine2DPlatform.StorageKeys(BrowserPrefix);
                for (int i = 0; i < keys.Length; i++)
                {
                    if (keys[i].StartsWith(BrowserPrefix, StringComparison.Ordinal))
                    {
                        scripts.Add(keys[i].Substring(BrowserPrefix.Length));
                    }
                }

                scripts.Sort(StringComparer.OrdinalIgnoreCase);
                return scripts;
            }

            string root = ResolveProjectRoot(projectRoot);
            if (Directory.Exists(root))
            {
                CollectScripts(root, root, scripts, 0);
            }

            scripts.Sort(StringComparer.OrdinalIgnoreCase);
            return scripts;
        }

        /// <summary>Reads a script by project-relative path.</summary>
        public static bool LoadScript(string projectRoot, string relativePath, out string content, out string error)
        {
            content = null;
            error = string.Empty;
            if (!TryNormalizeRelativePath(relativePath, out string normalized))
            {
                error = "Invalid script path.";
                return false;
            }

            if (Engine2DPlatform.IsBrowser())
            {
                content = Engine2DPlatform.StorageGet(BrowserPrefix + normalized);
                if (content == null)
                {
                    error = "Script not found in browser storage: " + normalized;
                    return false;
                }

                return true;
            }

            try
            {
                string fullPath = ResolveFullPath(projectRoot, normalized, out string pathError);
                if (fullPath == null)
                {
                    error = pathError;
                    return false;
                }

                if (!File.Exists(fullPath))
                {
                    error = "Script not found: " + normalized;
                    return false;
                }

                content = File.ReadAllText(fullPath, Encoding.UTF8);
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        /// <summary>Writes a script by project-relative path.</summary>
        public static bool SaveScript(string projectRoot, string relativePath, string content, out string error)
        {
            error = string.Empty;
            if (!TryNormalizeRelativePath(relativePath, out string normalized))
            {
                error = "Invalid script path.";
                return false;
            }

            if (!normalized.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                error = "Script files must use the .cs extension.";
                return false;
            }

            if (Engine2DPlatform.IsBrowser())
            {
                if (!Engine2DPlatform.StorageSet(BrowserPrefix + normalized, content ?? string.Empty))
                {
                    error = "Browser storage is unavailable.";
                    return false;
                }

                return true;
            }

            try
            {
                string fullPath = ResolveFullPath(projectRoot, normalized, out string pathError);
                if (fullPath == null)
                {
                    error = pathError;
                    return false;
                }

                string directory = Path.GetDirectoryName(fullPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string normalizedContent = CodeEditorDocument.NormalizeNewlines(content ?? string.Empty);
                bool preserveCrlf = false;
                bool preserveBom = false;
                if (File.Exists(fullPath))
                {
                    byte[] existing = File.ReadAllBytes(fullPath);
                    preserveBom = existing.Length >= 3 && existing[0] == 0xEF && existing[1] == 0xBB &&
                                  existing[2] == 0xBF;
                    string existingText = Encoding.UTF8.GetString(existing, preserveBom ? 3 : 0,
                        existing.Length - (preserveBom ? 3 : 0));
                    preserveCrlf = existingText.Contains("\r\n", StringComparison.Ordinal);
                }

                string output = preserveCrlf ? normalizedContent.Replace("\n", "\r\n") : normalizedContent;
                UTF8Encoding encoding = preserveBom ? new UTF8Encoding(true) : Utf8NoBom;
                Alis.App.Engine.Core.AtomicFile.WriteAllText(fullPath, output, encoding);
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        /// <summary>Creates a new C# script under Assets/Scripts without overwriting an existing file.</summary>
        public static bool CreateScript(string projectRoot, string desiredName, string content, out string relativePath,
            out string error)
        {
            relativePath = string.Empty;
            error = string.Empty;
            string fileName = SanitizeScriptFileName(desiredName);
            string candidate = "Assets/" + ScriptsFolder + "/" + fileName;
            if (!Engine2DPlatform.IsBrowser())
            {
                string fullPath = ResolveFullPath(projectRoot, candidate, out string pathError);
                if (fullPath == null)
                {
                    error = pathError;
                    return false;
                }

                if (File.Exists(fullPath))
                {
                    error = "A script named '" + fileName + "' already exists.";
                    return false;
                }
            }
            else if (Engine2DPlatform.StorageGet(BrowserPrefix + candidate) != null)
            {
                error = "A script named '" + fileName + "' already exists.";
                return false;
            }

            if (!SaveScript(projectRoot, candidate, content ?? CreateDefaultScriptContent(GetClassName(fileName)), out error))
            {
                return false;
            }

            relativePath = candidate;
            return true;
        }

        /// <summary>Deletes a script by project-relative path.</summary>
        public static bool DeleteScript(string projectRoot, string relativePath, out string error)
        {
            error = string.Empty;
            if (!TryNormalizeRelativePath(relativePath, out string normalized))
            {
                error = "Invalid script path.";
                return false;
            }

            if (Engine2DPlatform.IsBrowser())
            {
                if (Engine2DPlatform.StorageGet(BrowserPrefix + normalized) == null)
                {
                    error = "Script not found.";
                    return false;
                }

                Engine2DPlatform.StorageRemove(BrowserPrefix + normalized);
                return true;
            }

            try
            {
                string fullPath = ResolveFullPath(projectRoot, normalized, out string pathError);
                if (fullPath == null)
                {
                    error = pathError;
                    return false;
                }

                if (!File.Exists(fullPath))
                {
                    error = "Script not found.";
                    return false;
                }

                File.Delete(fullPath);
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        /// <summary>Converts an absolute or project-relative asset path into a normalized script path.</summary>
        public static bool TryResolveScriptPath(string projectRoot, string path, out string relativePath)
        {
            relativePath = string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            string normalizedInput = path.Replace('\\', '/');
            if (!Engine2DPlatform.IsBrowser() && Path.IsPathRooted(path))
            {
                string root = Path.GetFullPath(ResolveProjectRoot(projectRoot)).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string full = Path.GetFullPath(path);
                string prefix = root + Path.DirectorySeparatorChar;
                if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                normalizedInput = full.Substring(prefix.Length).Replace('\\', '/');
            }

            return TryNormalizeRelativePath(normalizedInput, out relativePath);
        }

        /// <summary>Gets whether a path refers to a C# source file.</summary>
        public static bool IsCSharpScriptPath(string path)
        {
            return !string.IsNullOrEmpty(path) && path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Sanitizes a script name into a safe C# file name ending in .cs.</summary>
        public static string SanitizeScriptFileName(string desiredName)
        {
            string name = Path.GetFileName((desiredName ?? string.Empty).Trim());
            if (name.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring(0, name.Length - 3);
            }

            StringBuilder builder = new StringBuilder(name.Length);
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == ' ')
                {
                    builder.Append(c == ' ' || c == '-' ? '_' : c);
                }
            }

            string clean = builder.ToString().Trim('_');
            if (clean.Length == 0)
            {
                clean = "NewScript";
            }

            if (char.IsDigit(clean[0]))
            {
                clean = "Script_" + clean;
            }

            return clean + ".cs";
        }

        /// <summary>Derives a valid C# class name from a script file name.</summary>
        public static string GetClassName(string fileName)
        {
            string name = Path.GetFileName((fileName ?? string.Empty).Trim());
            if (name.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring(0, name.Length - 3);
            }

            StringBuilder builder = new StringBuilder(name.Length);
            bool upperNext = true;
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (char.IsLetterOrDigit(c))
                {
                    builder.Append(upperNext ? char.ToUpperInvariant(c) : c);
                    upperNext = false;
                }
                else
                {
                    upperNext = true;
                }
            }

            string result = builder.ToString();
            if (result.Length == 0 || char.IsDigit(result[0]))
            {
                result = "Script" + result;
            }

            return result;
        }

        /// <summary>Builds the default compilable C# script template for the project.</summary>
        public static string CreateDefaultScriptContent(string className)
        {
            string typeName = string.IsNullOrWhiteSpace(className) ? "NewScript" : className;
            return "using System;\n" +
                   "using Alis.App.Engine.Engine2D;\n\n" +
                   "namespace Alis.Game.Scripts\n{\n" +
                   "    /// <summary>\n" +
                   "    ///     Project C# script behaviour. Register it in the script registry to attach it to scene objects.\n" +
                   "    /// </summary>\n" +
                   "    public sealed class " + typeName + " : SceneScriptBehaviour\n" +
                   "    {\n" +
                   "        /// <summary>Gets or sets the movement speed in world units per second.</summary>\n" +
                   "        public float Speed { get; set; } = 120f;\n\n" +
                   "        /// <summary>Called once when the script instance starts.</summary>\n" +
                   "        public override void OnStart()\n" +
                   "        {\n" +
                   "            base.OnStart();\n" +
                   "        }\n\n" +
                   "        /// <summary>Called once per simulation step.</summary>\n" +
                   "        public override void OnUpdate(float deltaTime)\n" +
                   "        {\n" +
                   "            Owner.Position = new Alis.Core.Aspect.Math.Vector.Vector2F(\n" +
                   "                Owner.Position.X + (Speed * deltaTime), Owner.Position.Y);\n" +
                   "        }\n" +
                   "    }\n" +
                   "}\n";
        }

        /// <summary>
        /// Collects the scripts using the specified root
        /// </summary>
        /// <param name="root">The root</param>
        /// <param name="directory">The directory</param>
        /// <param name="scripts">The scripts</param>
        /// <param name="depth">The depth</param>
        private static void CollectScripts(string root, string directory, List<string> scripts, int depth)
        {
            if (depth > 24 || scripts.Count >= 2048)
            {
                return;
            }

            try
            {
                string[] files = Directory.GetFiles(directory, "*.cs", SearchOption.TopDirectoryOnly);
                for (int i = 0; i < files.Length; i++)
                {
                    string relative = Path.GetRelativePath(root, files[i]).Replace('\\', '/');
                    if (relative.StartsWith("bin/", StringComparison.OrdinalIgnoreCase) ||
                        relative.StartsWith("obj/", StringComparison.OrdinalIgnoreCase) ||
                        relative.Contains("/bin/", StringComparison.OrdinalIgnoreCase) ||
                        relative.Contains("/obj/", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    scripts.Add(relative);
                }

                string[] directories = Directory.GetDirectories(directory);
                for (int i = 0; i < directories.Length; i++)
                {
                    string name = Path.GetFileName(directories[i]);
                    if (name.Equals("bin", StringComparison.OrdinalIgnoreCase) ||
                        name.Equals("obj", StringComparison.OrdinalIgnoreCase) ||
                        name.Equals(".git", StringComparison.OrdinalIgnoreCase) ||
                        name.Equals("node_modules", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    CollectScripts(root, directories[i], scripts, depth + 1);
                }
            }
            catch
            {
                // Ignore unreadable project folders.
            }
        }

        /// <summary>
        /// Resolves the project root using the specified project root
        /// </summary>
        /// <param name="projectRoot">The project root</param>
        /// <returns>The project root</returns>
        private static string ResolveProjectRoot(string projectRoot)
        {
            if (string.IsNullOrWhiteSpace(projectRoot) ||
                projectRoot.StartsWith("/alis/", StringComparison.Ordinal))
            {
                return Path.Combine(Path.GetTempPath(), "AlisEngine", "Project");
            }

            return projectRoot;
        }

        /// <summary>
        /// Resolves the full path using the specified project root
        /// </summary>
        /// <param name="projectRoot">The project root</param>
        /// <param name="relativePath">The relative path</param>
        /// <param name="error">The error</param>
        /// <returns>The string</returns>
        private static string ResolveFullPath(string projectRoot, string relativePath, out string error)
        {
            error = string.Empty;
            try
            {
                string root = Path.GetFullPath(ResolveProjectRoot(projectRoot));
                string full = Path.GetFullPath(Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar)));
                string prefix = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    error = "Script path escapes the project directory.";
                    return null;
                }

                return full;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return null;
            }
        }

        /// <summary>
        /// Tries the normalize relative path using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="normalized">The normalized</param>
        /// <returns>The bool</returns>
        private static bool TryNormalizeRelativePath(string path, out string normalized)
        {
            normalized = string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            string candidate = path.Replace('\\', '/').Trim();
            if (candidate.StartsWith("/", StringComparison.Ordinal) || Path.IsPathRooted(candidate))
            {
                return false;
            }

            string[] parts = candidate.Split(new[] {'/'}, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                return false;
            }

            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part == "." || part == ".." || part.IndexOf(':') >= 0)
                {
                    return false;
                }

                if (builder.Length > 0)
                {
                    builder.Append('/');
                }

                builder.Append(part);
            }

            normalized = builder.ToString();
            return normalized.Length > 0;
        }
    }
}
