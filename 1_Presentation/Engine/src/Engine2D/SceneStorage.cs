using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Stores scene files on disk or in browser localStorage.
    /// </summary>
    public static class SceneStorage
    {
        /// <summary>
        /// The browser prefix
        /// </summary>
        private const string BrowserPrefix = "scene.";

        /// <summary>
        ///     Saves a scene JSON document.
        /// </summary>
        public static bool Save(string projectRoot, string sceneName, string json, out string location)
        {
            location = string.Empty;
            if (string.IsNullOrEmpty(json))
            {
                return false;
            }

            string safeName = SanitizeName(sceneName);
            if (Engine2DPlatform.IsBrowser())
            {
                string key = BrowserPrefix + safeName;
                bool saved = Engine2DPlatform.StorageSet(key, json);
                location = saved ? $"browser storage: alis:{key}" : "browser storage unavailable";
                return saved;
            }

            try
            {
                string directory = ResolveDirectory(projectRoot);
                Directory.CreateDirectory(directory);
                string path = Path.Combine(directory, safeName + ".scene.json");
                Alis.App.Engine.Core.AtomicFile.WriteAllText(path, json, Encoding.UTF8);
                location = path;
                return true;
            }
            catch (Exception exception)
            {
                location = exception.Message;
                EngineDiagnostics.Error("Storage", "SCENE_SAVE_FAILED", exception.Message, exception, "scene=" + safeName);
                return false;
            }
        }

        /// <summary>
        ///     Loads a scene JSON document.
        /// </summary>
        public static bool TryLoad(string projectRoot, string sceneName, out string json, out string location)
        {
            json = null;
            location = string.Empty;
            string safeName = SanitizeName(sceneName);

            if (Engine2DPlatform.IsBrowser())
            {
                string key = BrowserPrefix + safeName;
                json = Engine2DPlatform.StorageGet(key);
                location = json != null ? $"browser storage: alis:{key}" : "browser storage: not found";
                return !string.IsNullOrEmpty(json);
            }

            try
            {
                string path = Path.Combine(ResolveDirectory(projectRoot), safeName + ".scene.json");
                if (!File.Exists(path))
                {
                    json = null;
                    location = $"not found: {path}";
                    return false;
                }

                json = File.ReadAllText(path, Encoding.UTF8);
                location = path;
                return true;
            }
            catch (Exception exception)
            {
                location = exception.Message;
                EngineDiagnostics.Error("Storage", "SCENE_LOAD_FAILED", exception.Message, exception, "scene=" + safeName);
                return false;
            }
        }

        /// <summary>
        ///     Deletes a stored scene by name.
        /// </summary>
        public static bool Delete(string projectRoot, string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                return false;
            }

            string safeName = SanitizeName(sceneName);
            if (Engine2DPlatform.IsBrowser())
            {
                string key = BrowserPrefix + safeName;
                if (Engine2DPlatform.StorageGet(key) == null)
                {
                    return false;
                }

                Engine2DPlatform.StorageRemove(key);
                return true;
            }

            try
            {
                string path = Path.Combine(ResolveDirectory(projectRoot), safeName + ".scene.json");
                if (!File.Exists(path))
                {
                    return false;
                }

                File.Delete(path);
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Resolves the directory using the specified project root
        /// </summary>
        /// <param name="projectRoot">The project root</param>
        /// <returns>The string</returns>
        private static string ResolveDirectory(string projectRoot)
        {
            if (!string.IsNullOrWhiteSpace(projectRoot) &&
                !projectRoot.StartsWith("/alis/", StringComparison.Ordinal))
            {
                return Path.Combine(projectRoot, "Assets", "Scenes");
            }

            return Path.Combine(Path.GetTempPath(), "AlisEngine", "Scenes");
        }

        /// <summary>
        ///     Lists the stored scene names for a project.
        /// </summary>
        public static List<string> ListScenes(string projectRoot)
        {
            List<string> scenes = new List<string>();
            if (Engine2DPlatform.IsBrowser())
            {
                string[] keys = Engine2DPlatform.StorageKeys("scene.");
                for (int i = 0; i < keys.Length; i++)
                {
                    string key = keys[i];
                    if (key.StartsWith(BrowserPrefix, StringComparison.Ordinal))
                    {
                        string name = key.Substring(BrowserPrefix.Length);
                        if (!string.IsNullOrEmpty(name) && !scenes.Contains(name))
                        {
                            scenes.Add(name);
                        }
                    }
                }

                scenes.Sort(StringComparer.OrdinalIgnoreCase);
                return scenes;
            }

            try
            {
                string directory = ResolveDirectory(projectRoot);
                if (Directory.Exists(directory))
                {
                    string[] files = Directory.GetFiles(directory, "*.scene.json");
                    for (int i = 0; i < files.Length; i++)
                    {
                        string fileName = Path.GetFileName(files[i]);
                        string name = fileName.Substring(0, fileName.Length - ".scene.json".Length);
                        if (!string.IsNullOrEmpty(name))
                        {
                            scenes.Add(name);
                        }
                    }
                }
            }
            catch
            {
                // Ignore inaccessible folders.
            }

            scenes.Sort(StringComparer.OrdinalIgnoreCase);
            return scenes;
        }

        /// <summary>
        /// Sanitizes the name using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The string</returns>
        private static string SanitizeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "scene";
            }

            char[] invalid = Path.GetInvalidFileNameChars();
            StringBuilder builder = new StringBuilder(name.Length);
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                bool isInvalid = false;
                for (int j = 0; j < invalid.Length; j++)
                {
                    if (c == invalid[j])
                    {
                        isInvalid = true;
                        break;
                    }
                }

                if (isInvalid || c == '/' || c == '\\' || c == ':')
                {
                    builder.Append('_');
                }
                else
                {
                    builder.Append(c);
                }
            }

            return builder.ToString().Trim();
        }
    }
}
