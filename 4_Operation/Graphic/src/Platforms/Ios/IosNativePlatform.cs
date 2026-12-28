#if IOS
using System;
using System.Runtime.InteropServices;
using Alis.Core.Graphic.OpenGL;

namespace Alis.Core.Graphic.Platforms.Ios
{
    /// <summary>
    ///     iOS OpenGL ES 3 platform. The UIKit GLKView owns the EAGL context and drawable;
    ///     this class resolves GLES entry points and shares mobile input handling.
    /// </summary>
    public sealed class IosNativePlatform : Mobile.MobileNativePlatformBase
    {
        private const int RtldLazy = 2;
        private static readonly IntPtr RtldDefault = new IntPtr(-2);
        private static IntPtr _frameworkHandle;
        private static OpenGLES.EAGLContext _context;

        /// <summary>Most recently initialized platform instance.</summary>
        public static IosNativePlatform Current { get; private set; }

        /// <summary>Sets the EAGL context owned by the active iOS view.</summary>
        public static void SetCurrentContext(OpenGLES.EAGLContext context)
        {
            _context = context;
        }

        /// <inheritdoc />
        public override bool Initialize(int width, int height, string title)
        {
            Current = this;
            bool result = base.Initialize(width, height, title);
            Gl.WebGLMode = true;
            return result;
        }

        /// <inheritdoc />
        public override void MakeContextCurrent()
        {
            if (_context != null)
            {
                OpenGLES.EAGLContext.SetCurrentContext(_context);
            }
        }

        /// <inheritdoc />
        public override IntPtr GetProcAddress(string procName)
        {
            if (string.IsNullOrEmpty(procName))
            {
                return IntPtr.Zero;
            }

            IntPtr address = dlsym(RtldDefault, procName);
            if (address != IntPtr.Zero)
            {
                return address;
            }

            if (_frameworkHandle == IntPtr.Zero)
            {
                _frameworkHandle = dlopen("/System/Library/Frameworks/OpenGLES.framework/OpenGLES", RtldLazy);
            }

            return _frameworkHandle != IntPtr.Zero ? dlsym(_frameworkHandle, procName) : IntPtr.Zero;
        }

        /// <inheritdoc />
        public override void Cleanup()
        {
            base.Cleanup();
            if (ReferenceEquals(Current, this))
            {
                Current = null;
            }
        }

        [DllImport("libSystem.dylib", EntryPoint = "dlopen")]
        private static extern IntPtr dlopen(string filename, int flag);

        [DllImport("libSystem.dylib", EntryPoint = "dlsym")]
        private static extern IntPtr dlsym(IntPtr handle, string symbol);
    }
}
#endif
