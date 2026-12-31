using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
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
        private const string CImguiLibrary = "cimgui";
        private static readonly AsyncLocal<IntPtr> RedirectedHandle = new AsyncLocal<IntPtr>();
        private static readonly object RegistrationGate = new object();
        private static bool _registered;

        private static void EnsureRegistered()
        {
            lock (RegistrationGate)
            {
                if (_registered)
                {
                    return;
                }

                NativeLibrary.SetDllImportResolver(typeof(ImGui).Assembly, Resolve);
                _registered = true;
            }
        }

        private static IntPtr Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
        {
            if (string.Equals(libraryName, CImguiLibrary, StringComparison.Ordinal) &&
                RedirectedHandle.Value != IntPtr.Zero)
            {
                return RedirectedHandle.Value;
            }

            return IntPtr.Zero;
        }

        private static string GetShimPath()
        {
            string directory = Path.GetDirectoryName(typeof(ImGuiP5RemainingExecutionTests).Assembly.Location) ??
                               string.Empty;
            if (OperatingSystem.IsMacOS())
            {
                return Path.Combine(directory, "libalis_imgui_p5_shim.dylib");
            }

            if (OperatingSystem.IsLinux())
            {
                return Path.Combine(directory, "libalis_imgui_p5_shim.so");
            }

            return Path.Combine(directory, "alis_imgui_p5_shim.dll");
        }

        /// <summary>
        ///     Calls payload, color editor/picker, checkbox flags and collapsing header overloads
        ///     against the test-only native shim.
        /// </summary>
        [Fact]
        public void RemainingWidgets_WithShim_ExecuteManagedWrappers()
        {
            string shimPath = GetShimPath();
            if (!File.Exists(shimPath))
            {
                return;
            }

            EnsureRegistered();
            IntPtr handle = NativeLibrary.Load(shimPath);
            IntPtr previous = RedirectedHandle.Value;
            RedirectedHandle.Value = handle;
            try
            {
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
            finally
            {
                RedirectedHandle.Value = previous;
            }
        }
    }
}
