#if osxarm64 || osxarm || osxx64 || osx
using System;
using System.Runtime.CompilerServices;
using Alis.Core.Graphic.Platforms.Osx.Native;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms.Osx.Native
{
    /// <summary>
    ///     Covers <see cref="MacOpenGLContext.SetSwapInterval" /> when no native context handle exists.
    /// </summary>
    public class MacOpenGLContextZeroContextCoverageTests
    {
        /// <summary>
        ///     Verifies an empty context handle short-circuits before allocating native memory or
        ///     sending the setValues message.
        /// </summary>
        [Fact]
        public void SetSwapInterval_WithZeroContext_ReturnsWithoutNativeCall()
        {
            Func<string, IntPtr> originalClass = MacOpenGLContext.ClassLookup;
            Func<string, IntPtr> originalSelector = MacOpenGLContext.SelectorLookup;
            Func<IntPtr, IntPtr, IntPtr> originalMessage = MacOpenGLContext.SendMessage;
            Func<IntPtr, IntPtr, IntPtr, IntPtr> originalPointer = MacOpenGLContext.SendMessageWithPointer;
            Func<IntPtr, IntPtr, double, double, double, double, IntPtr, IntPtr> originalRect =
                MacOpenGLContext.SendMessageWithRectAndPointer;
            Action<IntPtr, IntPtr, bool> originalBoolean = MacOpenGLContext.SendMessageWithBoolean;
            Action<IntPtr, IntPtr, IntPtr> originalPointerNoReturn = MacOpenGLContext.SendMessageWithPointerNoReturn;
            Action<IntPtr, IntPtr> originalNoReturn = MacOpenGLContext.SendMessageNoReturn;
            Action<IntPtr, IntPtr, IntPtr, long> originalPointerLong = MacOpenGLContext.SendMessageWithPointerAndLong;
            int nativeCalls = 0;
            try
            {
                MacOpenGLContext.ClassLookup = _ => new IntPtr(1);
                MacOpenGLContext.SelectorLookup = _ => new IntPtr(2);
                MacOpenGLContext.SendMessage = (receiver, selector) => IntPtr.Zero;
                MacOpenGLContext.SendMessageWithPointer = (receiver, selector, argument) => IntPtr.Zero;
                MacOpenGLContext.SendMessageWithRectAndPointer = (receiver, selector, x, y, width, height, argument) =>
                    IntPtr.Zero;
                MacOpenGLContext.SendMessageWithBoolean = (receiver, selector, value) => { };
                MacOpenGLContext.SendMessageWithPointerNoReturn = (receiver, selector, argument) => { };
                MacOpenGLContext.SendMessageNoReturn = (receiver, selector) => { };
                MacOpenGLContext.SendMessageWithPointerAndLong = (receiver, selector, pointer, parameter) =>
                {
                    nativeCalls++;
                };

                MacWindow window = (MacWindow) RuntimeHelpers.GetUninitializedObject(typeof(MacWindow));
                MacOpenGLContext context = new MacOpenGLContext(window);
                Assert.Equal(IntPtr.Zero, context.Context);

                context.SetSwapInterval(1);

                Assert.Equal(0, nativeCalls);
            }
            finally
            {
                MacOpenGLContext.ClassLookup = originalClass;
                MacOpenGLContext.SelectorLookup = originalSelector;
                MacOpenGLContext.SendMessage = originalMessage;
                MacOpenGLContext.SendMessageWithPointer = originalPointer;
                MacOpenGLContext.SendMessageWithRectAndPointer = originalRect;
                MacOpenGLContext.SendMessageWithBoolean = originalBoolean;
                MacOpenGLContext.SendMessageWithPointerNoReturn = originalPointerNoReturn;
                MacOpenGLContext.SendMessageNoReturn = originalNoReturn;
                MacOpenGLContext.SendMessageWithPointerAndLong = originalPointerLong;
            }
        }
    }
}
#endif
