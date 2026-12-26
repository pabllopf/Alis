using System;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Editor composition root adapter: registers compiled optional graphics backend modules and
    ///     delegates generic preference/session resolution to <see cref="Alis.Core.Graphic.Backends.GraphicsBackendSelector" />.
    /// </summary>
    public static class GraphicsBackendSettings
    {
        /// <summary>Environment variable that overrides the saved backend preference.</summary>
        public const string EnvironmentVariable = Alis.Core.Graphic.Backends.GraphicsBackendSelector.EnvironmentVariable;

        /// <summary>Registers every graphics extension compiled into this build.</summary>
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

        /// <summary>Gets the persisted backend id or environment override.</summary>
        public static string GetPreferredBackendId() =>
            Alis.Core.Graphic.Backends.GraphicsBackendSelector.GetPreferredBackendId();

        /// <summary>Persists the preferred backend id.</summary>
        public static void SetPreferredBackendId(string id) =>
            Alis.Core.Graphic.Backends.GraphicsBackendSelector.SetPreferredBackendId(id);

        /// <summary>Registers compiled modules and creates the preferred available graphics session.</summary>
        public static Alis.Core.Graphic.Backends.IGraphicsSession CreatePreferredSession(int width, int height, string title,
            out string message)
        {
            RegisterBackends();
            return Alis.Core.Graphic.Backends.GraphicsBackendSelector.CreatePreferredSession(width, height, title,
                out message);
        }
    }
}
