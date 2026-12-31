using System;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Exercises the remaining ImGuiP5 wrapper overloads through a test-only cimgui shim so
    ///     managed argument-conversion paths execute without relying on incompatible native ABIs.
    /// </summary>
    public class ImGuiP5RemainingExecutionTests
    {
        /// <summary>
        ///     Calls payload, color editor/picker, checkbox flags and collapsing header overloads
        ///     against the test-only native shim.
        /// </summary>
        [Fact]
        public void RemainingWidgets_WithShim_ExecuteManagedWrappers()
        {
            using IDisposable shimScope = ImGuiTestNativeShim.RedirectToShim();
            if (shimScope == null)
            {
                return;
            }

            _ = ImGui.AcceptDragDropPayload("p5-payload");
            _ = ImGui.AcceptDragDropPayload("p5-payload-flags", ImGuiDragDropFlags.AcceptBeforeDelivery);

            Vector3F color3 = new Vector3F(0.2f, 0.4f, 0.6f);
            _ = ImGui.ColorEdit3("p5-color-edit3", ref color3);
            _ = ImGui.ColorEdit3("p5-color-edit3-flags", ref color3, ImGuiColorEditFlags.None);
            _ = ImGui.ColorPicker3("p5-color-picker3", ref color3);
            _ = ImGui.ColorPicker3("p5-color-picker3-flags", ref color3, ImGuiColorEditFlags.None);

            Vector4F color4 = new Vector4F(0.2f, 0.4f, 0.6f, 1.0f);
            _ = ImGui.ColorPicker4("p5-color-picker4", ref color4);
            _ = ImGui.ColorPicker4("p5-color-picker4-flags", ref color4, ImGuiColorEditFlags.None);
            float refCol = 0.5f;
            _ = ImGui.ColorPicker4("p5-color-picker4-ref", ref color4, ImGuiColorEditFlags.None, ref refCol);

            int intFlags = 0;
            _ = ImGui.CheckboxFlags("p5-checkbox-flags-int", ref intFlags, 1);
            uint uintFlags = 0;
            _ = ImGui.CheckboxFlags("p5-checkbox-flags-uint", ref uintFlags, 1u);

            bool visible = true;
            _ = ImGui.CollapsingHeader("p5-collapsing-ref", ref visible);
            _ = ImGui.CollapsingHeader("p5-collapsing-ref-flags", ref visible,
                ImGuiTreeNodeFlags.DefaultOpen);
        }
    }
}
