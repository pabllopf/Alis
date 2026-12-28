#if ANDROID
using System;
using System.Runtime.InteropServices;
using Alis.Core.Graphic.OpenGL;

namespace Alis.Core.Graphic.Platforms.Android
{
    /// <summary>
    ///     Android OpenGL ES 3 platform. The Android GLSurfaceView owns the EGL surface and
    ///     current context; this class bridges function lookup, size and touch input.
    /// </summary>
    public sealed class AndroidNativePlatform : Mobile.MobileNativePlatformBase
    {
        /// <summary>Most recently initialized platform instance.</summary>
        public static AndroidNativePlatform Current { get; private set; }

        /// <summary>Initializes the platform for the current Android GLSurfaceView.</summary>
        public override bool Initialize(int width, int height, string title)
        {
            Current = this;
            bool result = base.Initialize(width, height, title);
            Gl.WebGLMode = true;
            return result;
        }

        /// <inheritdoc />
        public override IntPtr GetProcAddress(string procName)
        {
            IntPtr address = EglDroid.GetProcAddress(procName);
            if (address != IntPtr.Zero)
            {
                return address;
            }

            if (_glesHandle == IntPtr.Zero)
            {
                _glesHandle = dlopen("libGLESv3.so", RtldLazy);
                if (_glesHandle == IntPtr.Zero)
                {
                    _glesHandle = dlopen("libGLESv2.so", RtldLazy);
                }
            }

            return _glesHandle != IntPtr.Zero ? dlsym(_glesHandle, procName) : IntPtr.Zero;
        }

        private const int RtldLazy = 2;
        private static IntPtr _glesHandle;

        [DllImport("libdl.so", EntryPoint = "dlopen")]
        private static extern IntPtr dlopen(string filename, int flag);

        [DllImport("libdl.so", EntryPoint = "dlsym")]
        private static extern IntPtr dlsym(IntPtr handle, string symbol);

        /// <inheritdoc />
        public override void Cleanup()
        {
            base.Cleanup();
            if (ReferenceEquals(Current, this))
            {
                Current = null;
            }
        }
    }
}
#endif
