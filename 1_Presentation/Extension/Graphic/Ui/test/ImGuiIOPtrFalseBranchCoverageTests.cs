using System;
using System.Runtime.InteropServices;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Covers the false branch of the boolean IO setters that convert managed booleans into
    ///     native byte flags.
    /// </summary>
    public class ImGuiIOPtrFalseBranchCoverageTests
    {
        /// <summary>
        ///     Verifies every affected boolean setter writes both true and false values into an
        ///     unmanaged IO structure and reads them back.
        /// </summary>
        [Fact]
        public void BooleanSetters_WithTrueAndFalse_ClearAndSetFlags()
        {
            IntPtr buffer = Marshal.AllocHGlobal(Marshal.SizeOf<ImGuiIo>());
            try
            {
                ImGuiIo io = new ImGuiIo();
                Marshal.StructureToPtr(io, buffer, false);
                ImGuiIoPtr pointer = new ImGuiIoPtr(buffer);

                pointer.ConfigDockingWithShift = true;
                Assert.True(pointer.ConfigDockingWithShift);
                pointer.ConfigDockingWithShift = false;
                Assert.False(pointer.ConfigDockingWithShift);

                pointer.WantCaptureMouse = true;
                Assert.True(pointer.WantCaptureMouse);
                pointer.WantCaptureMouse = false;
                Assert.False(pointer.WantCaptureMouse);

                pointer.WantCaptureKeyboard = true;
                Assert.True(pointer.WantCaptureKeyboard);
                pointer.WantCaptureKeyboard = false;
                Assert.False(pointer.WantCaptureKeyboard);

                pointer.AppFocusLost = true;
                Assert.True(pointer.AppFocusLost);
                pointer.AppFocusLost = false;
                Assert.False(pointer.AppFocusLost);

                pointer.AppAcceptingEvents = true;
                Assert.True(pointer.AppAcceptingEvents);
                pointer.AppAcceptingEvents = false;
                Assert.False(pointer.AppAcceptingEvents);

                pointer.BackendUsingLegacyNavInputArray = true;
                Assert.True(pointer.BackendUsingLegacyNavInputArray);
                pointer.BackendUsingLegacyNavInputArray = false;
                Assert.False(pointer.BackendUsingLegacyNavInputArray);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
    }
}
