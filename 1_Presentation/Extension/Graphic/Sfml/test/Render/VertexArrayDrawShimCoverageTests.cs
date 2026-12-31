using System;
using System.IO;
using System.Runtime.CompilerServices;
using Alis.Extension.Graphic.Sfml.Render;
using Alis.Extension.Graphic.Sfml.Systems;
using Alis.Extension.Graphic.Sfml.Windows;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Covers the render-window and render-texture dispatch branches of
    ///     <see cref="VertexArray.Draw(IRenderTarget, RenderStates)" /> using attached wrappers and
    ///     the test-only draw shim.
    /// </summary>
    public class VertexArrayDrawShimCoverageTests
    {
        private sealed class AttachedVertexArray : VertexArray
        {
            private AttachedVertexArray() : base(PrimitiveType.Points)
            {
            }

            public override void Destroy(bool disposing)
            {
            }

            internal static AttachedVertexArray Attach(IntPtr pointer)
            {
                AttachedVertexArray array =
                    (AttachedVertexArray) RuntimeHelpers.GetUninitializedObject(typeof(AttachedVertexArray));
                array.CPointer = pointer;
                return array;
            }
        }

        private sealed class AttachedRenderWindow : RenderWindow
        {
            private AttachedRenderWindow() : base(IntPtr.Zero, new ContextSettings(0, 0))
            {
            }

            public override void Destroy(bool disposing)
            {
            }

            internal static AttachedRenderWindow Attach(IntPtr pointer)
            {
                AttachedRenderWindow window =
                    (AttachedRenderWindow) RuntimeHelpers.GetUninitializedObject(typeof(AttachedRenderWindow));
                window.CPointer = pointer;
                return window;
            }
        }

        private sealed class AttachedRenderTexture : RenderTexture
        {
            private AttachedRenderTexture() : base(0, 0)
            {
            }

            public override void Destroy(bool disposing)
            {
            }

            internal static AttachedRenderTexture Attach(IntPtr pointer)
            {
                AttachedRenderTexture texture =
                    (AttachedRenderTexture) RuntimeHelpers.GetUninitializedObject(typeof(AttachedRenderTexture));
                texture.CPointer = pointer;
                return texture;
            }
        }

        private static string GetShimPath()
        {
            string directory = Path.GetDirectoryName(typeof(VertexArrayDrawShimCoverageTests).Assembly.Location) ??
                               string.Empty;
            if (OperatingSystem.IsMacOS())
            {
                return Path.Combine(directory, "libalis_sprite_shim.dylib");
            }

            if (OperatingSystem.IsLinux())
            {
                return Path.Combine(directory, "libalis_sprite_shim.so");
            }

            return Path.Combine(directory, "alis_sprite_shim.dll");
        }

        /// <summary>
        ///     Verifies drawing dispatches through both render window and render texture branches.
        /// </summary>
        [Fact]
        public void Draw_WithAttachedTargets_ExecutesBothNativeDispatchBranches()
        {
            SpriteNativeFallbackCoverageTests.EnsureExecuted();
            string shimPath = GetShimPath();
            if (!File.Exists(shimPath))
            {
                return;
            }

            using (NativeUnavailableScope.Redirect(Csfml.Graphics, shimPath))
            {
                AttachedVertexArray array = AttachedVertexArray.Attach(new IntPtr(11));
                AttachedRenderWindow window = AttachedRenderWindow.Attach(new IntPtr(21));
                AttachedRenderTexture texture = AttachedRenderTexture.Attach(new IntPtr(31));

                Exception exception = Record.Exception(() =>
                {
                    array.Draw(window, new RenderStates());
                    array.Draw(texture, new RenderStates());
                });

                Assert.Null(exception);
            }
        }
    }
}
