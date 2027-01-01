using System;
using Alis.Extension.Graphic.Ui.Extras.Node;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.Node
{
    /// <summary>
    ///     Covers null and empty data handling branches for current editor state loading in <see cref="ImNodes" />.
    /// </summary>
    public class ImNodesNullAndLifecycleCoverageTests
    {
        /// <summary>
        ///     Determines whether the native ImNodes library can create and destroy a context.
        /// </summary>
        private static bool IsNativeAvailable()
        {
            try
            {
                ImNodes.CreateContext();
                ImNodes.DestroyContext();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        ///     Creates and activates a native ImGui context.
        /// </summary>
        private static IntPtr CreateImGuiContext()
        {
            IntPtr context = ImGuiNative.igCreateContext(IntPtr.Zero);
            ImGuiNative.igSetCurrentContext(context);
            return context;
        }

        /// <summary>
        ///     Verifies the current-context load handles a null data branch.
        /// </summary>
        [Fact]
        public void ShouldHandleNullDataWhenLoadingCurrentEditorStateFromIniString()
        {
            if (!IsNativeAvailable())
            {
                Assert.ThrowsAny<Exception>(() => ImNodes.LoadCurrentEditorStateFromIniString(null, 0));
                return;
            }

            IntPtr imgui = CreateImGuiContext();
            try
            {
                ImNodes.CreateContext();
                ImNodes.LoadCurrentEditorStateFromIniString(null, 0);
            }
            finally
            {
                ImNodes.DestroyContext();
                ImGuiNative.igDestroyContext(imgui);
            }
        }

        /// <summary>
        ///     Verifies the current-context load handles an empty non-null data string.
        /// </summary>
        [Fact]
        public void ShouldHandleEmptyDataWhenLoadingCurrentEditorStateFromIniString()
        {
            if (!IsNativeAvailable())
            {
                Assert.ThrowsAny<Exception>(() => ImNodes.LoadCurrentEditorStateFromIniString(string.Empty, 0));
                return;
            }

            IntPtr imgui = CreateImGuiContext();
            try
            {
                ImNodes.CreateContext();
                ImNodes.LoadCurrentEditorStateFromIniString(string.Empty, 0);
            }
            finally
            {
                ImNodes.DestroyContext();
                ImGuiNative.igDestroyContext(imgui);
            }
        }
    }
}
