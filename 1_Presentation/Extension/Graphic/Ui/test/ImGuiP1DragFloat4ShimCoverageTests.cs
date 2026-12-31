using System;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Covers every DragFloat4 wrapper overload of ImGuiP1 through the test-only native
    ///     shim, avoiding the legacy vector-by-value native ABI.
    /// </summary>
    public class ImGuiP1DragFloat4ShimCoverageTests
    {
        /// <summary>
        ///     Verifies all DragFloat4 overloads execute, return the native result and leave the
        ///     shim-supplied value unchanged.
        /// </summary>
        [Fact]
        public void DragFloat4_AllOverloads_ExecuteThroughShim()
        {
            using IDisposable shimScope = ImGuiTestNativeShim.RedirectToShim();
            if (shimScope == null)
            {
                return;
            }

            Vector4F value = new Vector4F(1f, 2f, 3f, 4f);

            Assert.False(ImGui.DragFloat4("drag4", ref value));
            Assert.False(ImGui.DragFloat4("drag4-speed", ref value, 0.1f));
            Assert.False(ImGui.DragFloat4("drag4-min", ref value, 0.1f, 0f));
            Assert.False(ImGui.DragFloat4("drag4-range", ref value, 0.1f, 0f, 100f));
            Assert.False(ImGui.DragFloat4("drag4-format", ref value, 0.1f, 0f, 100f, "%.2f"));
            Assert.False(ImGui.DragFloat4("drag4-flags", ref value, 0.1f, 0f, 100f, "%.2f",
                ImGuiSliderFlags.AlwaysClamp));
            Assert.Equal(new Vector4F(1f, 2f, 3f, 4f), value);
        }
    }
}
