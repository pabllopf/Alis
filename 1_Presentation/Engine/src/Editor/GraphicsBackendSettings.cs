using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.Platforms.Web;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Resolves and persists the preferred optional graphics backend module.
    /// </summary>
    public static class GraphicsBackendSettings
    {
        /// <summary>Environment variable that overrides the saved backend preference.</summary>
        public const string EnvironmentVariable = "ALIS_GRAPHICS_BACKEND";

        private const string PreferenceKey = "graphics.backend";
        private const string PreferenceFile = "alis_graphics_backend.txt";

        /// <summary>
        ///     Registers every graphics extension compiled into this build.
        ///     Optional modules can be removed from the project without touching the engine sources.
        /// </summary>
        public static void RegisterBackends()
        {
#if ALIS_GRAPHICS_OPENGL
            Alis.Extension.Graphic.OpenGL.OpenGlGraphicsBackend.EnsureRegistered();
#endif
#if ALIS_GRAPHICS_VULKAN
            Alis.Extension.Graphic.Vulkan.VulkanGraphicsBackend.EnsureRegistered();
#endif
#if ALIS_GRAPHICS_DIRECT3D
            Alis.Extension.Graphic.Direct3D.Direct3DGraphicsBackend.EnsureRegistered();
#endif
#if ALIS_GRAPHICS_METAL
            Alis.Extension.Graphic.Metal.MetalGraphicsBackend.EnsureRegistered();
#endif
        }

        /// <summary>
        ///     Gets the persisted backend id, or the environment override when present.
        /// </summary>
        public static string GetPreferredBackendId()
        {
            string fromEnvironment = Environment.GetEnvironmentVariable(EnvironmentVariable);
            if (!string.IsNullOrWhiteSpace(fromEnvironment))
            {
                return fromEnvironment.Trim();
            }

            try
            {
                if (OperatingSystem.IsBrowser())
                {
                    return EmscriptenWeb.StorageGet(PreferenceKey) ?? string.Empty;
                }

                string path = Path.Combine(Path.GetTempPath(), PreferenceFile);
                return File.Exists(path) ? File.ReadAllText(path).Trim() : string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        /// <summary>
        ///     Persists the preferred backend id. An empty value clears the preference.
        /// </summary>
        public static void SetPreferredBackendId(string id)
        {
            string value = string.IsNullOrWhiteSpace(id) ? string.Empty : id.Trim();
            try
            {
                if (OperatingSystem.IsBrowser())
                {
                    if (value.Length == 0)
                    {
                        EmscriptenWeb.StorageRemove(PreferenceKey);
                    }
                    else
                    {
                        EmscriptenWeb.StorageSet(PreferenceKey, value);
                    }

                    return;
                }

                string path = Path.Combine(Path.GetTempPath(), PreferenceFile);
                if (value.Length == 0)
                {
                    if (File.Exists(path))
                    {
                        File.Delete(path);
                    }
                }
                else
                {
                    File.WriteAllText(path, value, Encoding.UTF8);
                }
            }
            catch
            {
                // Preference persistence is best-effort.
            }
        }

        /// <summary>
        ///     Creates and initializes a session for the preferred available backend, falling back
        ///     through other registered modules when initialization fails.
        /// </summary>
        public static IGraphicsSession CreatePreferredSession(int width, int height, string title, out string message)
        {
            RegisterBackends();
            string preferredId = GetPreferredBackendId();
            IGraphicsBackend preferred = GraphicsBackendRegistry.Resolve(preferredId, out string resolveMessage);
            StringBuilder log = new StringBuilder(resolveMessage);
            List<IGraphicsBackend> candidates = new List<IGraphicsBackend>();
            if (preferred != null)
            {
                candidates.Add(preferred);
            }

            IReadOnlyList<IGraphicsBackend> registered = GraphicsBackendRegistry.GetBackends();
            List<IGraphicsBackend> ordered = new List<IGraphicsBackend>(registered);
            ordered.Sort((left, right) => right.Priority.CompareTo(left.Priority));
            for (int i = 0; i < ordered.Count; i++)
            {
                IGraphicsBackend candidate = ordered[i];
                if (!candidate.IsAvailable || ContainsBackend(candidates, candidate.Id))
                {
                    continue;
                }

                candidates.Add(candidate);
            }

            for (int i = 0; i < candidates.Count; i++)
            {
                IGraphicsBackend candidate = candidates[i];
                IGraphicsSession session = null;
                try
                {
                    session = candidate.CreateSession();
                    if (session != null && session.Initialize(width, height, title))
                    {
                        log.Append(" Active backend: ").Append(candidate.DisplayName).Append(" (").Append(candidate.Id).Append(").");
                        message = log.ToString();
                        return session;
                    }

                    log.Append(" Backend '").Append(candidate.Id).Append("' failed to initialize.");
                }
                catch (Exception exception)
                {
                    log.Append(" Backend '").Append(candidate.Id).Append("' failed: ").Append(exception.Message).Append('.');
                }

                try
                {
                    session?.Dispose();
                }
                catch
                {
                    // Ignore cleanup failures while trying fallbacks.
                }
            }

            message = log.ToString();
            return null;
        }

        private static bool ContainsBackend(List<IGraphicsBackend> backends, string id)
        {
            for (int i = 0; i < backends.Count; i++)
            {
                if (string.Equals(backends[i].Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
