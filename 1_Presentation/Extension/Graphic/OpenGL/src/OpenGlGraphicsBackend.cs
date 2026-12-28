using System.Runtime.CompilerServices;
using Alis.Core.Graphic.Backends;

namespace Alis.Extension.Graphic.OpenGL
{
    /// <summary>
    ///     Optional graphics backend module for OpenGL 3.3 Core on desktop and WebGL2/OpenGL ES on the browser.
    /// </summary>
    public sealed class OpenGlGraphicsBackend : IGraphicsBackend
    {
        /// <summary>Stable backend identifier.</summary>
        public const string BackendId = "opengl";

        /// <summary>
        /// The open gl graphics backend
        /// </summary>
        private static readonly OpenGlGraphicsBackend Instance = new OpenGlGraphicsBackend();

        /// <summary>
        ///     Registers this backend in the process-wide registry. Safe to call more than once.
        /// </summary>
        public static OpenGlGraphicsBackend EnsureRegistered()
        {
            GraphicsBackendRegistry.Register(Instance);
            return Instance;
        }

        /// <summary>
        ///     Allows hosts that simply reference the module assembly to auto-register it.
        /// </summary>
#pragma warning disable CA2255 // Graphics backend modules intentionally auto-register when their assembly is loaded.
        [ModuleInitializer]
        internal static void AutoRegister()
        {
            EnsureRegistered();
        }
#pragma warning restore CA2255

        /// <inheritdoc />
        public string Id => BackendId;

        /// <inheritdoc />
        public string DisplayName => "OpenGL";

        /// <inheritdoc />
        public GraphicsBackendKind Kind => GraphicsBackendKind.OpenGl;

        /// <inheritdoc />
        public string Description => "OpenGL 3.3 Core / WebGL2 renderer through the native platform window.";

        /// <inheritdoc />
        public bool IsAvailable => true;

        /// <inheritdoc />
        public string StatusMessage => "OpenGL context and ImGui renderer ready.";

        /// <inheritdoc />
        public int Priority => 100;

        /// <inheritdoc />
        public IGraphicsSession CreateSession()
        {
            return new OpenGlGraphicsSession(this);
        }
    }
}
