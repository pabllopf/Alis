#if ALIS_EXTENSION_AI_AGENT
using System;
using System.IO;
using System.Text;
using Alis.App.Engine.Engine2D;
using Alis.Extension.Ai.Agent;

namespace Alis.App.Engine.Agent
{
    /// <summary>
    ///     Reads and writes project-scoped agent settings (<c>project.agent.json</c>). Desktop
    ///     projects use the project folder; browser hosts use the Engine2D storage bridge.
    /// </summary>
    public static class AgentProjectSettingsStore
    {
        /// <summary>Project-relative agent configuration file name.</summary>
        public const string FileName = "project.agent.json";

        private const string BrowserPrefix = "project.agent.";
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        /// <summary>Resolves the settings file path on disk.</summary>
        public static string GetSettingsPath(string projectRoot)
        {
            return Path.Combine(ResolveProjectRoot(projectRoot), FileName);
        }

        /// <summary>Loads settings or returns normalized defaults when missing or invalid.</summary>
        public static AgentSettings Load(string projectRoot)
        {
            return TryLoad(projectRoot, out AgentSettings settings, out _) ? settings : new AgentSettings();
        }

        /// <summary>Loads settings from disk or browser storage.</summary>
        public static bool TryLoad(string projectRoot, out AgentSettings settings, out string error)
        {
            settings = new AgentSettings();
            settings.Normalize();
            error = string.Empty;
            string json;
            if (Engine2DPlatform.IsBrowser())
            {
                json = Engine2DPlatform.StorageGet(GetBrowserKey(projectRoot));
                if (json == null)
                {
                    error = "Agent settings not found in browser storage.";
                    return false;
                }
            }
            else
            {
                try
                {
                    string path = GetSettingsPath(projectRoot);
                    if (!File.Exists(path))
                    {
                        error = "Agent settings not found: " + path;
                        return false;
                    }

                    json = File.ReadAllText(path, Encoding.UTF8);
                }
                catch (Exception exception)
                {
                    error = "Could not read agent settings: " + exception.Message;
                    return false;
                }
            }

            if (!AgentSettingsCodec.TryDeserialize(json, out AgentSettings parsed, out error))
            {
                return false;
            }

            settings = parsed;
            return true;
        }

        /// <summary>Persists agent settings to disk or browser storage.</summary>
        public static bool Save(string projectRoot, AgentSettings settings, out string error)
        {
            error = string.Empty;
            if (settings == null)
            {
                error = "Agent settings are null.";
                return false;
            }

            string json = AgentSettingsCodec.Serialize(settings);
            if (Engine2DPlatform.IsBrowser())
            {
                if (!Engine2DPlatform.StorageSet(GetBrowserKey(projectRoot), json))
                {
                    error = "Browser storage is unavailable.";
                    return false;
                }

                return true;
            }

            try
            {
                string path = GetSettingsPath(projectRoot);
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                Alis.App.Engine.Core.AtomicFile.WriteAllText(path, json, Utf8NoBom);
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not save agent settings: " + exception.Message;
                return false;
            }
        }

        private static string GetBrowserKey(string projectRoot)
        {
            string scope = string.IsNullOrWhiteSpace(projectRoot)
                ? "default"
                : projectRoot.Trim().Trim('/').Replace('\\', '/').Replace('/', '_');
            if (scope.Length > 120)
            {
                scope = scope.Substring(scope.Length - 120);
            }

            return BrowserPrefix + scope;
        }

        private static string ResolveProjectRoot(string projectRoot)
        {
            if (string.IsNullOrWhiteSpace(projectRoot) ||
                projectRoot.StartsWith("/alis/", StringComparison.Ordinal))
            {
                return Path.Combine(Path.GetTempPath(), "AlisEngine", "Project");
            }

            return projectRoot;
        }
    }
}
#endif
