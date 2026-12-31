using System;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Covers the remaining SliderFloat4 wrapper overloads of ImGuiP8 through the
    ///     test-only native shim without touching incompatible native ABIs.
    /// </summary>
    public class ImGuiP8BranchCoverageTests
    {
        /// <summary>
        ///     Verifies both SliderFloat4 overloads execute and propagate the native result.
        /// </summary>
        [Fact]
        public void SliderFloat4_AllOverloads_ExecuteThroughShim()
        {
            using IDisposable shimScope = ImGuiTestNativeShim.RedirectToShim();
            if (shimScope == null)
            {
                return;
            }

            Vector4F value = new Vector4F(0.1f, 0.2f, 0.3f, 0.4f);

            Assert.False(ImGui.SliderFloat4("float4", ref value, 0f, 1f));
            Assert.False(ImGui.SliderFloat4("float4-format", ref value, 0f, 1f, "%.2f"));
            Assert.Equal(new Vector4F(0.1f, 0.2f, 0.3f, 0.4f), value);
        }
    }
}
