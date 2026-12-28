using System;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.Platforms;
#if browserwasm
using Alis.Core.Graphic.Platforms.Web;
#endif

namespace Alis.Extension.Graphic.OpenGL
{
    /// <summary>
    ///     Owns the native window platform and OpenGL context for an <see cref="OpenGlGraphicsBackend" /> session.
    /// </summary>
    public sealed class OpenGlGraphicsSession : IGraphicsSession
    {
        /// <summary>
        /// The backend
        /// </summary>
        private readonly OpenGlGraphicsBackend _backend;
        /// <summary>
        /// The initialized
        /// </summary>
        private bool _initialized;

        /// <summary>
        ///     Initializes a new instance of the <see cref="OpenGlGraphicsSession" /> class.
        /// </summary>
        public OpenGlGraphicsSession(OpenGlGraphicsBackend backend)
        {
            _backend = backend ?? throw new ArgumentNullException(nameof(backend));
        }

        /// <inheritdoc />
        public IGraphicsBackend Backend => _backend;

        /// <inheritdoc />
        public INativePlatform Platform { get; private set; }

        /// <inheritdoc />
        public IGraphicsDevice Device { get; private set; }

        /// <inheritdoc />
        public bool Initialize(int width, int height, string title)
        {
            if (_initialized)
            {
                return true;
            }

            Platform = CreatePlatform();
            if (Platform == null)
            {
                return false;
            }

            if (!Platform.Initialize(width, height, title))
            {
                Platform.Cleanup();
                Platform = null;
                return false;
            }

            Platform.MakeContextCurrent();
            Gl.Initialize(Platform.GetProcAddress);
            Device = new OpenGlGraphicsDevice();
            _initialized = true;
            return true;
        }

        /// <inheritdoc />
        public void MakeCurrent()
        {
            Platform?.MakeContextCurrent();
        }

        /// <inheritdoc />
        public void SwapBuffers()
        {
            Platform?.SwapBuffers();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (Platform != null)
            {
                try
                {
                    Platform.Cleanup();
                }
                catch
                {
                    // Ignore platform cleanup failures during shutdown.
                }
            }

            Platform = null;
            Device = null;
            _initialized = false;
        }

        /// <summary>
        /// Creates the platform
        /// </summary>
        /// <returns>The native platform</returns>
        private static INativePlatform CreatePlatform()
        {
#if browserwasm
            if (OperatingSystem.IsBrowser())
            {
                return new WebAssemblyPlatform();
            }
#endif
#if osxarm64 || osxarm || osxx64 || osx || osxarm
            return new Alis.Core.Graphic.Platforms.Osx.MacNativePlatform();
#elif winx64 || winx86 || winarm64 || winarm || win
            return new Alis.Core.Graphic.Platforms.Win.WinNativePlatform();
#elif linuxx64 || linuxx86 || linuxarm64 || linuxarm || linux
            return new Alis.Core.Graphic.Platforms.Linux.LinuxNativePlatform();
#elif ANDROID
            return new Alis.Core.Graphic.Platforms.Android.AndroidNativePlatform();
#elif IOS
            return new Alis.Core.Graphic.Platforms.Ios.IosNativePlatform();
#else
            return null;
#endif
        }
    }
}
