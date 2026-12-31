#if osxarm64 || osxarm || osxx64 || osx
using System;
using Alis.Core.Graphic.Platforms.Osx.Native;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms.Osx.Native
{
    /// <summary>Additional coverage for ObjectiveCInterop screen-frame and cursor helpers.</summary>
    public class ObjectiveCInteropAdditionalCoverageTests
    {
        /// <summary>Verifies requesting the visible frame for a zero screen returns a finite rectangle.</summary>
        [Fact]
        public void GetScreenVisibleFrame_WithZeroScreen_ReturnsFiniteRect()
        {
            NsRect rect = ObjectiveCInterop.GetScreenVisibleFrame(System.IntPtr.Zero);
            Assert.True(double.IsFinite(rect.x));
            Assert.True(double.IsFinite(rect.y));
            Assert.True(double.IsFinite(rect.width));
            Assert.True(double.IsFinite(rect.height));
        }

        /// <summary>Verifies cursor hide and unhide helpers execute both native paths.</summary>
        [Fact]
        public void NSCursorHideAndUnhide_DoNotThrow()
        {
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
