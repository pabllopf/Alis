using System;
using System.IO;
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Exercises every ImGuiP4 wrapper on platforms where the native cimgui library is
    ///     unavailable so the managed argument-conversion paths remain covered.
    /// </summary>
    public class ImGuiP4UnavailablePlatformCoverageTests
    {
        private static bool IsCImguiAvailable()
        {
            if (NativeLibrary.TryLoad("cimgui", out _))
            {
                return true;
            }

            string assemblyDir = Path.GetDirectoryName(typeof(ImGuiP4UnavailablePlatformCoverageTests).Assembly.Location) ?? string.Empty;
            string[] candidates =
            {
                Path.Combine(assemblyDir, "cimgui"),
                Path.Combine(assemblyDir, "libcimgui"),
                Path.Combine(assemblyDir, "cimgui.dylib"),
                Path.Combine(assemblyDir, "libcimgui.dylib")
            };
            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate) && NativeLibrary.TryLoad(candidate, out _))
                {
                    return true;
                }
            }

            return false;
        }

        [Fact]
        public void Wrappers_WhenNativeUnavailable_Throw()
        {
            if (IsCImguiAvailable())
            {
                return;
            }

            float floatRef = 0f;
            int intRef = 0;
            string inputRef = "value";
            Assert.ThrowsAny<Exception>(() => ImGui.TableSetupColumn("label", default(ImGuiTableColumnFlags)));
            Assert.ThrowsAny<Exception>(() => ImGui.TableSetupColumn("label", default(ImGuiTableColumnFlags), 1f));
            Assert.ThrowsAny<Exception>(() => ImGui.TableSetupColumn("label", default(ImGuiTableColumnFlags), 1f, 1u));
            Assert.ThrowsAny<Exception>(() => ImGui.TableSetupScrollFreeze(1, 1));
            Assert.ThrowsAny<Exception>(() => ImGui.Text("label"));
            Assert.ThrowsAny<Exception>(() => ImGui.TextColored(default(Vector4F), "label"));
            Assert.ThrowsAny<Exception>(() => ImGui.TextDisabled("label"));
            Assert.ThrowsAny<Exception>(() => ImGui.TextUnformatted("label"));
            Assert.ThrowsAny<Exception>(() => ImGui.TextWrapped("label"));
            Assert.ThrowsAny<Exception>(() => ImGui.TreeNode("label"));
            Assert.ThrowsAny<Exception>(() => ImGui.TreeNode("label", "label"));
            Assert.ThrowsAny<Exception>(() => ImGui.TreeNode(IntPtr.Zero, "label"));
            Assert.ThrowsAny<Exception>(() => ImGui.TreeNodeEx("label"));
            Assert.ThrowsAny<Exception>(() => ImGui.TreeNodeEx("label", default(ImGuiTreeNodeFlags)));
            Assert.ThrowsAny<Exception>(() => ImGui.TreeNodeEx("label", default(ImGuiTreeNodeFlags), "label"));
            Assert.ThrowsAny<Exception>(() => ImGui.TreeNodeEx(IntPtr.Zero, default(ImGuiTreeNodeFlags), "label"));
            Assert.ThrowsAny<Exception>(() => ImGui.TreePop());
            Assert.ThrowsAny<Exception>(() => ImGui.TreePush("label"));
            Assert.ThrowsAny<Exception>(() => ImGui.TreePush(IntPtr.Zero));
            Assert.ThrowsAny<Exception>(() => ImGui.Unindent());
            Assert.ThrowsAny<Exception>(() => ImGui.Unindent(1f));
            Assert.ThrowsAny<Exception>(() => ImGui.UpdatePlatformWindows());
            Assert.ThrowsAny<Exception>(() => ImGui.Value("label", true));
            Assert.ThrowsAny<Exception>(() => ImGui.Value("label", 1));
            Assert.ThrowsAny<Exception>(() => ImGui.Value("label", 1u));
            Assert.ThrowsAny<Exception>(() => ImGui.Value("label", 1f));
            Assert.ThrowsAny<Exception>(() => ImGui.Value("label", 1f, "label"));
            Assert.ThrowsAny<Exception>(() => ImGui.VSliderFloat("label", default(Vector2F), ref floatRef, 1f, 1f));
            Assert.ThrowsAny<Exception>(() => ImGui.VSliderFloat("label", default(Vector2F), ref floatRef, 1f, 1f, "label"));
            Assert.ThrowsAny<Exception>(() => ImGui.VSliderFloat("label", default(Vector2F), ref floatRef, 1f, 1f, "label", default(ImGuiSliderFlags)));
            Assert.ThrowsAny<Exception>(() => ImGui.VSliderInt("label", default(Vector2F), ref intRef, 1, 1));
            Assert.ThrowsAny<Exception>(() => ImGui.VSliderInt("label", default(Vector2F), ref intRef, 1, 1, "label"));
            Assert.ThrowsAny<Exception>(() => ImGui.VSliderInt("label", default(Vector2F), ref intRef, 1, 1, "label", default(ImGuiSliderFlags)));
            Assert.ThrowsAny<Exception>(() => ImGui.VSliderScalar("label", default(Vector2F), default(ImGuiDataType), IntPtr.Zero, IntPtr.Zero, IntPtr.Zero));
            Assert.ThrowsAny<Exception>(() => ImGui.VSliderScalar("label", default(Vector2F), default(ImGuiDataType), IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, "label"));
            Assert.ThrowsAny<Exception>(() => ImGui.VSliderScalar("label", default(Vector2F), default(ImGuiDataType), IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, "label", default(ImGuiSliderFlags)));
            Assert.ThrowsAny<Exception>(() => ImGui.InputText("label", new byte[16], 1u));
            Assert.ThrowsAny<Exception>(() => ImGui.InputText("label", new byte[16], 1u, default(ImGuiInputTextFlags)));
            Assert.ThrowsAny<Exception>(() => ImGui.InputText("label", new byte[16], 1u, default(ImGuiInputTextFlags), null));
            Assert.ThrowsAny<Exception>(() => ImGui.InputText("label", new byte[16], 1u, default(ImGuiInputTextFlags), null, IntPtr.Zero));
            Assert.ThrowsAny<Exception>(() => ImGui.InputText("label", ref inputRef, 1u));
            Assert.ThrowsAny<Exception>(() => ImGui.InputText("label", ref inputRef, 1u, default(ImGuiInputTextFlags)));
            Assert.ThrowsAny<Exception>(() => ImGui.InputText("label", ref inputRef, 1u, default(ImGuiInputTextFlags), null));
            Assert.ThrowsAny<Exception>(() => ImGui.InputText("label", ref inputRef, 1u, default(ImGuiInputTextFlags), null, IntPtr.Zero));
            Assert.ThrowsAny<Exception>(() => ImGui.InputTextMultiline("label", ref inputRef, 1u, default(Vector2F)));
            Assert.ThrowsAny<Exception>(() => ImGui.InputTextMultiline("label", ref inputRef, 1u, default(Vector2F), default(ImGuiInputTextFlags)));
            Assert.ThrowsAny<Exception>(() => ImGui.InputTextMultiline("label", ref inputRef, 1u, default(Vector2F), default(ImGuiInputTextFlags), null));
            Assert.ThrowsAny<Exception>(() => ImGui.InputTextMultiline("label", ref inputRef, 1u, default(Vector2F), default(ImGuiInputTextFlags), null, IntPtr.Zero));
            Assert.ThrowsAny<Exception>(() => ImGui.InputTextWithHint("label", "label", ref inputRef, 1u));
            Assert.ThrowsAny<Exception>(() => ImGui.InputTextWithHint("label", "label", ref inputRef, 1u, default(ImGuiInputTextFlags)));
            Assert.ThrowsAny<Exception>(() => ImGui.InputTextWithHint("label", "label", ref inputRef, 1u, default(ImGuiInputTextFlags), null));
            Assert.ThrowsAny<Exception>(() => ImGui.InputTextWithHint("label", "label", ref inputRef, 1u, default(ImGuiInputTextFlags), null, IntPtr.Zero));
            Assert.ThrowsAny<Exception>(() => ImGui.InputTextWithHint("label", "label", "label", 1u));
            Assert.ThrowsAny<Exception>(() => ImGui.InputTextWithHint("label", "label", "label", 1u, default(ImGuiInputTextFlags)));
            Assert.ThrowsAny<Exception>(() => ImGui.InputTextWithHint("label", "label", "label", 1u, default(ImGuiInputTextFlags), null));
            Assert.ThrowsAny<Exception>(() => ImGui.InputTextWithHint("label", "label", "label", 1u, default(ImGuiInputTextFlags), null, IntPtr.Zero));
            Assert.ThrowsAny<Exception>(() => ImGui.CalcTextSize("label"));
            Assert.ThrowsAny<Exception>(() => ImGui.CalcTextSize("label", 1));
            Assert.ThrowsAny<Exception>(() => ImGui.CalcTextSize("label", 1f));
            Assert.ThrowsAny<Exception>(() => ImGui.CalcTextSize("label", true));
            Assert.ThrowsAny<Exception>(() => ImGui.CalcTextSize("label", 1, 1));
            Assert.ThrowsAny<Exception>(() => ImGui.CalcTextSize("label", 1, true));
            Assert.ThrowsAny<Exception>(() => ImGui.CalcTextSize("label", 1, 1f));
            Assert.ThrowsAny<Exception>(() => ImGui.CalcTextSize("label", true, 1f));
            Assert.ThrowsAny<Exception>(() => ImGui.CalcTextSize("label", 1, 1, true));
            Assert.ThrowsAny<Exception>(() => ImGui.CalcTextSize("label", 1, 1, 1f));
            Assert.ThrowsAny<Exception>(() => ImGui.CalcTextSize("label", 1, 1, true, 1f));
            Assert.ThrowsAny<Exception>(() => ImGui.InputText("label", IntPtr.Zero, 1u));
            Assert.ThrowsAny<Exception>(() => ImGui.InputText("label", IntPtr.Zero, 1u, default(ImGuiInputTextFlags)));
            Assert.ThrowsAny<Exception>(() => ImGui.InputText("label", IntPtr.Zero, 1u, default(ImGuiInputTextFlags), null));
            Assert.ThrowsAny<Exception>(() => ImGui.InputText("label", IntPtr.Zero, 1u, default(ImGuiInputTextFlags), null, IntPtr.Zero));
            Assert.ThrowsAny<Exception>(() => ImGui.Begin("label", default(ImGuiWindowFlags)));
        }
    }
}
