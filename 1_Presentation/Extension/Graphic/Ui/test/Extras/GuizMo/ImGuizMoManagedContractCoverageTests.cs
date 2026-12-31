using System;
using System.IO;
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui.Extras.GuizMo;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test.Extras.GuizMo
{
    /// <summary>
    ///     Covers managed argument validation and native-unavailable fallback behavior of the
    ///     <see cref="ImGuizMo" /> facade without requiring native ImGuizmo exports.
    /// </summary>
    public class ImGuizMoManagedContractCoverageTests
    {
        private static bool CanLoadCimgui(out IntPtr handle)
        {
            if (NativeLibrary.TryLoad("cimgui", out handle))
            {
                return true;
            }

            string assemblyDir = Path.GetDirectoryName(typeof(ImGuizMoManagedContractCoverageTests).Assembly.Location);
            if (assemblyDir != null)
            {
                string[] candidates =
                {
                    Path.Combine(assemblyDir, "cimgui"),
                    Path.Combine(assemblyDir, "libcimgui"),
                    Path.Combine(assemblyDir, "cimgui.dylib"),
                    Path.Combine(assemblyDir, "libcimgui.dylib")
                };

                foreach (string candidate in candidates)
                {
                    if (File.Exists(candidate) && NativeLibrary.TryLoad(candidate, out handle))
                    {
                        return true;
                    }
                }
            }

            handle = IntPtr.Zero;
            return false;
        }

        private static bool IsImGuizmoAvailable()
        {
            if (!CanLoadCimgui(out IntPtr handle))
            {
                return false;
            }

            return NativeLibrary.TryGetExport(handle, "ImGuizmo_SetImGuiContext", out _);
        }

        private static void AssertLoaderFailure(Action action)
        {
            Exception exception = Record.Exception(action);
            Assert.NotNull(exception);
            Assert.True(exception is DllNotFoundException || exception is EntryPointNotFoundException,
                exception.GetType().Name);
        }

        /// <summary>
        ///     Verifies boolean converters execute or surface the missing native exports.
        /// </summary>
        [Fact]
        public void BooleanWrappers_ExecuteOrSurfaceMissingNative()
        {
            if (!IsImGuizmoAvailable())
            {
                AssertLoaderFailure(() => ImGuizMo.AllowAxisFlip(true));
                AssertLoaderFailure(() => ImGuizMo.AllowAxisFlip(false));
                AssertLoaderFailure(() => ImGuizMo.Enable(true));
                AssertLoaderFailure(() => ImGuizMo.Enable(false));
                AssertLoaderFailure(() => ImGuizMo.SetOrthographic(true));
                AssertLoaderFailure(() => ImGuizMo.SetOrthographic(false));
                return;
            }

            Assert.Null(Record.Exception(() => ImGuizMo.AllowAxisFlip(false)));
            Assert.Null(Record.Exception(() => ImGuizMo.Enable(false)));
            Assert.Null(Record.Exception(() => ImGuizMo.SetOrthographic(false)));
        }

        /// <summary>
        ///     Verifies remaining scalar and draw-list wrappers execute or surface the missing
        ///     native exports.
        /// </summary>
        [Fact]
        public void ScalarAndDrawListWrappers_ExecuteOrSurfaceMissingNative()
        {
            float[] view = new float[16];
            float[] projection = new float[16];
            float[] matrix = new float[16];
            float[] translation = new float[3];
            float[] rotation = new float[3];
            float[] scale = new float[3];
            if (!IsImGuizmoAvailable())
            {
                AssertLoaderFailure(() => ImGuizMo.BeginFrame());
                AssertLoaderFailure(() => ImGuizMo.SetRect(0f, 0f, 10f, 10f));
                AssertLoaderFailure(() => ImGuizMo.SetGizmoSizeClipSpace(0.5f));
                AssertLoaderFailure(() => ImGuizMo.SetId(7));
                AssertLoaderFailure(() => ImGuizMo.SetImGuiContext(IntPtr.Zero));
                AssertLoaderFailure(() => ImGuizMo.SetDrawList());
                AssertLoaderFailure(() => ImGuizMo.SetDrawList(new ImDrawList()));
                AssertLoaderFailure(() => _ = ImGuizMo.IsOver());
                AssertLoaderFailure(() => _ = ImGuizMo.IsOver(Operations.Scale));
                AssertLoaderFailure(() => _ = ImGuizMo.IsUsing());
                AssertLoaderFailure(() => ImGuizMo.DecomposeMatrixToComponents(ref matrix, ref translation, ref rotation, ref scale));
                AssertLoaderFailure(() => ImGuizmoRec(ref translation, ref rotation, ref scale, ref matrix));
                AssertLoaderFailure(() => ImGuizMo.DrawGrid(ref view, ref projection, ref matrix, 5f));
                AssertLoaderFailure(() => ImGuizmoView(ref view));
                float scalarView = 0f;
                float scalarProjection = 0f;
                float scalarMatrix = 0f;
                AssertLoaderFailure(() => ImGuizmoScalarDraw(ref scalarView, ref scalarProjection, ref scalarMatrix));
                return;
            }

            Assert.Null(Record.Exception(() => ImGuizMo.SetRect(0f, 0f, 10f, 10f)));
            Assert.Null(Record.Exception(() => ImGuizMo.SetGizmoSizeClipSpace(0.5f)));
            Assert.Null(Record.Exception(() => ImGuizMo.SetId(7)));
            Assert.Null(Record.Exception(() => ImGuizMo.SetImGuiContext(IntPtr.Zero)));
        }

        private static void ImGuizmoRec(ref float[] translation, ref float[] rotation, ref float[] scale, ref float[] matrix)
        {
            ImGuizMo.RecomposeMatrixFromComponents(ref translation, ref rotation, ref scale, ref matrix);
        }

        private static void ImGuizmoView(ref float[] view)
        {
            ImGuizMo.ViewManipulate(ref view, 1f, new Vector2F(0f, 0f), new Vector2F(10f, 10f), 0xFFFFFFFFu);
        }

        private static void ImGuizmoScalarDraw(ref float view, ref float projection, ref float matrices)
        {
            ImGuizMo.DrawCubes(ref view, ref projection, ref matrices, 1);
        }
    }
}
