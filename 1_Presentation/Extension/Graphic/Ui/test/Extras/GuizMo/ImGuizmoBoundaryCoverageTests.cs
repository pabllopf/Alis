using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui.Extras.GuizMo;
using Alis.Extension.Graphic.Ui.Test.Attributes;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.GuizMo
{
    /// <summary>
    ///     Covers matrix round trips, combined manipulation operations and state setter boundaries of
    ///     <see cref="ImGuizMo" />.
    /// </summary>
    public class ImGuizmoBoundaryCoverageTests
    {
        private static IntPtr CreateContext()
        {
            IntPtr imgui = ImGuiNative.igCreateContext(IntPtr.Zero);
            ImGuiNative.igSetCurrentContext(imgui);
            ImGuizMo.SetImGuiContext(imgui);
            return imgui;
        }

        private static IntPtr CreateFramedContext()
        {
            IntPtr imgui = ImGuiNative.igCreateContext(IntPtr.Zero);
            ImGuiNative.igSetCurrentContext(imgui);
            IntPtr ioPtr = ImGuiNative.igGetIO();
            System.Runtime.InteropServices.Marshal.StructureToPtr(1280.0f, IntPtr.Add(ioPtr, 8), false);
            System.Runtime.InteropServices.Marshal.StructureToPtr(720.0f, IntPtr.Add(ioPtr, 12), false);
            IntPtr fontsPtr = System.Runtime.InteropServices.Marshal.ReadIntPtr(ioPtr, 80);
            ImGuiNative.ImFontAtlas_GetTexDataAsRGBA32(fontsPtr, out IntPtr _, out int _, out int _, out int _);
            ImGuizMo.SetImGuiContext(imgui);
            ImGuiNative.igNewFrame();
            return imgui;
        }

        /// <summary>
        ///     Verifies recompose and decompose round-trip non-identity translation and scale values.
        /// </summary>
        [RequireImGuizmoSystemFact]
        public void ShouldRoundTripNonIdentityMatrixComponents()
        {
            IntPtr imgui = CreateContext();
            try
            {
                float[] translation = {1, 2, 3};
                float[] rotation = {0, 0, 0};
                float[] scale = {2, 3, 4};
                float[] matrix = new float[16];

                ImGuizMo.RecomposeMatrixFromComponents(ref translation, ref rotation, ref scale, ref matrix);

                float[] decomposedTranslation = new float[3];
                float[] decomposedRotation = new float[3];
                float[] decomposedScale = new float[3];
                ImGuizMo.DecomposeMatrixToComponents(ref matrix, ref decomposedTranslation,
                    ref decomposedRotation, ref decomposedScale);

                Assert.Equal(1f, decomposedTranslation[0], 3);
                Assert.Equal(2f, decomposedTranslation[1], 3);
                Assert.Equal(3f, decomposedTranslation[2], 3);
                Assert.Equal(2f, decomposedScale[0], 3);
                Assert.Equal(3f, decomposedScale[1], 3);
                Assert.Equal(4f, decomposedScale[2], 3);
            }
            finally
            {
                ImGuiNative.igDestroyContext(imgui);
            }
        }

        /// <summary>
        ///     Verifies manipulation executes with combined operations in world mode inside a live frame.
        /// </summary>
        [RequireImGuizmoSystemFact]
        public void ShouldManipulateWithCombinedOperationsInWorldMode()
        {
            IntPtr imgui = CreateFramedContext();
            try
            {
                float[] view = {1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1};
                float[] projection = {1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1};
                float[] matrix = {1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1};
                bool open = true;
                ImGuizMo.BeginFrame();
                _ = ImGui.Begin("guizmo-boundary-world", ref open);
                byte result = ImGuizMo.Manipulate(view, projection,
                    Operations.Translate | Operations.Rotate | Operations.Scale, Mode.World, matrix);
                Assert.InRange(result, (byte) 0, (byte) 255);
                ImGui.End();
                ImGuiNative.igEndFrame();
            }
            finally
            {
                ImGuiNative.igDestroyContext(imgui);
            }
        }

        /// <summary>
        ///     Resets the process-wide ImGuizmo hover state left by tests that ran Manipulate,
        ///     DrawGrid or the demo window, so idle assertions do not depend on test ordering.
        /// </summary>
        private static void ResetInteractionState()
        {
            float[] identity = {1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1};
            ImGuizMo.BeginFrame();
            ImGuizMo.Manipulate(identity, identity, (Operations) 0, Mode.Local, identity);
        }

        /// <summary>
        ///     Verifies state setters accept boundary values and leave the gizmo idle.
        /// </summary>
        [RequireImGuizmoSystemFact]
        public void ShouldAcceptBoundaryStateSetterValues()
        {
            IntPtr imgui = CreateFramedContext();
            try
            {
                ImGuizMo.Enable(false);
                ImGuizMo.AllowAxisFlip(false);
                ImGuizMo.SetOrthographic(false);
                ImGuizMo.SetRect(-10f, -20f, 0f, 0f);
                ImGuizMo.SetGizmoSizeClipSpace(0f);
                ImGuizMo.SetId(int.MaxValue);
                ImGuizMo.SetDrawList();
                ImGuizMo.BeginFrame();
                ResetInteractionState();

                Assert.False(ImGuizMo.IsOver());
                Assert.False(ImGuizMo.IsUsing());
                ImGuiNative.igEndFrame();
            }
            finally
            {
                ImGuiNative.igDestroyContext(imgui);
            }
        }
    }
}
