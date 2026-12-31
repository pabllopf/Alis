#if osxarm64 || osxarm || osxx64 || osx
using System;
using System.Runtime.InteropServices;
using Alis.Core.Graphic.Platforms.Osx.Native;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms.Osx.Native
{
    /// <summary>
    ///     Covers the Objective-C cursor visibility and string conversion helpers against the
    ///     native runtime.
    /// </summary>
    public class ObjectiveCInteropCursorAndStringCoverageTests
    {
        /// <summary>
        ///     Verifies hiding and restoring the native cursor completes without throwing.
        /// </summary>
        [Fact]
        public void CursorVisibilityHelpers_InvokeNativePathsWithoutThrowing()
        {
            Exception exception = Record.Exception(() =>
            {
                ObjectiveCInterop.NSCursorHide();
                ObjectiveCInterop.NSCursorUnhide();
            });

            Assert.Null(exception);
        }

        /// <summary>
        ///     Verifies managed UTF-8 text round-trips through an NSString instance.
        /// </summary>
        [Fact]
        public void NsString_RoundTripsUtf8TextThroughNativeRuntime()
        {
            const string expected = "alis-日本語-interop";
            IntPtr handle = ObjectiveCInterop.NsString(expected);

            Assert.NotEqual(IntPtr.Zero, handle);

            IntPtr utf8 = ObjectiveCInterop.objc_msgSend(handle, ObjectiveCInterop.Sel("UTF8String"));
            Assert.NotEqual(IntPtr.Zero, utf8);
            Assert.Equal(expected, Marshal.PtrToStringUTF8(utf8));
        }

        /// <summary>
        ///     Verifies frame helpers return finite rectangles for null receivers.
        /// </summary>
        [Fact]
        public void FrameHelpers_WithNullReceivers_ReturnFiniteRects()
        {
            NsRect viewFrame = ObjectiveCInterop.NSViewGetFrame(IntPtr.Zero);
            NsRect windowFrame = ObjectiveCInterop.GetWindowFrame(IntPtr.Zero);
            NsRect screenFrame = ObjectiveCInterop.GetScreenVisibleFrame(IntPtr.Zero);

            Assert.True(double.IsFinite(viewFrame.x));
            Assert.True(double.IsFinite(viewFrame.y));
            Assert.True(double.IsFinite(viewFrame.width));
            Assert.True(double.IsFinite(viewFrame.height));
            Assert.True(double.IsFinite(windowFrame.x));
            Assert.True(double.IsFinite(windowFrame.y));
            Assert.True(double.IsFinite(windowFrame.width));
            Assert.True(double.IsFinite(windowFrame.height));
            Assert.True(double.IsFinite(screenFrame.x));
            Assert.True(double.IsFinite(screenFrame.y));
            Assert.True(double.IsFinite(screenFrame.width));
            Assert.True(double.IsFinite(screenFrame.height));
        }
    }
}

#endif
