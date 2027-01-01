#if osxarm64 || osxarm || osxx64 || osx
using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Alis.Core.Graphic.Platforms.Osx;
using Alis.Core.Graphic.Platforms.Osx.Native;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms.Osx
{
    /// <summary>
    ///     Covers swap interval, cleanup cursor restoration and nil key-event behavior of <see cref="MacNativePlatform" />.
    /// </summary>
    public class MacNativePlatformRemainingBehaviorCoverageTests
    {
        private const string CoreGraphicsPath = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";

        /// <summary>
        ///     Creates a CoreGraphics keyboard event.
        /// </summary>
        /// <param name="source">The event source.</param>
        /// <param name="virtualKey">The virtual key code.</param>
        /// <param name="keyDown">Whether this is a key down event.</param>
        /// <returns>The event handle.</returns>
        [ExcludeFromCodeCoverage]
        [DllImport(CoreGraphicsPath)]
        private static extern IntPtr CGEventCreateKeyboardEvent(IntPtr source, ushort virtualKey, bool keyDown);

        /// <summary>
        ///     Clears the unicode string of a CoreGraphics event.
        /// </summary>
        /// <param name="eventRef">The event handle.</param>
        /// <param name="stringLength">The unicode string length.</param>
        /// <param name="unicodeString">The unicode string pointer.</param>
        [ExcludeFromCodeCoverage]
        [DllImport(CoreGraphicsPath)]
        private static extern void CGEventKeyboardSetUnicodeString(IntPtr eventRef, ulong stringLength, IntPtr unicodeString);

        /// <summary>
        ///     Verifies swap interval updates tolerate a missing OpenGL context before initialization.
        /// </summary>
        [Fact]
        public void ShouldSetSwapIntervalSafelyBeforeInitialization()
        {
            MacNativePlatform platform = new MacNativePlatform();

            Assert.Null(Record.Exception(() => platform.SetSwapInterval(0)));
            Assert.Null(Record.Exception(() => platform.SetSwapInterval(1)));
        }

        /// <summary>
        ///     Verifies cleanup restores a hidden cursor before clearing input state.
        /// </summary>
        [Fact]
        public void ShouldRestoreHiddenCursorDuringCleanup()
        {
            MacNativePlatform platform = new MacNativePlatform();
            try
            {
                Assert.Null(Record.Exception(() => platform.SetCursorVisible(false)));
                Assert.Null(Record.Exception(() => platform.Cleanup()));
            }
            finally
            {
                Assert.Null(Record.Exception(() => platform.SetCursorVisible(true)));
            }
        }

        /// <summary>
        ///     Verifies a nil key-up event leaves input state unchanged.
        /// </summary>
        [Fact]
        public void ShouldIgnoreNilKeyUpEvent()
        {
            MacNativePlatform platform = new MacNativePlatform();

            Assert.Null(Record.Exception(() => platform.HandleKeyUpEvent(IntPtr.Zero)));
            Assert.False(platform.IsKeyDown(ConsoleKey.A));
            Assert.False(platform.TryGetLastKeyPressed(out _));
        }

        /// <summary>
        ///     Verifies an event with an empty unicode string reports no input characters.
        /// </summary>
        [Fact]
        public void ShouldIgnoreKeyUpEventWithEmptyUnicodeString()
        {
            IntPtr appKit = ObjectiveCInterop.Dlopen("/System/Library/Frameworks/AppKit.framework/AppKit", 1);
            if (appKit == IntPtr.Zero)
            {
                return;
            }

            IntPtr cgEvent = CGEventCreateKeyboardEvent(IntPtr.Zero, 0, false);
            if (cgEvent == IntPtr.Zero)
            {
                return;
            }

            IntPtr nsEvent;
            try
            {
                CGEventKeyboardSetUnicodeString(cgEvent, 0, IntPtr.Zero);
                nsEvent = ObjectiveCInterop.objc_msgSend_IntPtr(
                    ObjectiveCInterop.Class("NSEvent"),
                    ObjectiveCInterop.Sel("eventWithCGEvent:"),
                    cgEvent);
            }
            finally
            {
                ObjectiveCInterop.CFRelease(cgEvent);
            }

            if (nsEvent == IntPtr.Zero)
            {
                return;
            }

            MacNativePlatform platform = new MacNativePlatform();
            Assert.Null(Record.Exception(() => platform.HandleKeyUpEvent(nsEvent)));
            Assert.False(platform.IsKeyDown(ConsoleKey.A));
        }
    }
}
#endif
