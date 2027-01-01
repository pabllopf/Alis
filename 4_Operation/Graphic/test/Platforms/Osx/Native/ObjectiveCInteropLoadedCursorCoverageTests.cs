#if osxarm64 || osxarm || osxx64 || osx
using System;
using Alis.Core.Graphic.Platforms.Osx.Native;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms.Osx.Native
{
    /// <summary>
    ///     Covers the native cursor helpers of <see cref="ObjectiveCInterop" /> once AppKit is loaded.
    /// </summary>
    public class ObjectiveCInteropLoadedCursorCoverageTests
    {
        /// <summary>
        ///     Verifies hiding and restoring the cursor executes after AppKit registers NSCursor.
        /// </summary>
        [Fact]
        public void ShouldExecuteCursorHelpersWhenAppKitIsLoaded()
        {
            ObjectiveCInterop.NSApplicationLoad();
            Assert.NotEqual(IntPtr.Zero, ObjectiveCInterop.Class("NSCursor"));

            Exception exception = Record.Exception(() =>
            {
                ObjectiveCInterop.NSCursorHide();
                ObjectiveCInterop.NSCursorUnhide();
            });

            Assert.Null(exception);
        }
    }
}
#endif
