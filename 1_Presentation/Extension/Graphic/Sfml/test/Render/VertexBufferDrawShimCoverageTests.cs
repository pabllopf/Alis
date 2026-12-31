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
    ///     <see cref="VertexBuffer.Draw(IRenderTarget, RenderStates)" /> using attached wrappers and
    ///     the test-only draw shim.
    /// </summary>
    public class VertexBufferDrawShimCoverageTests
    {
        private sealed class AttachedVertexBuffer : VertexBuffer
        {
            private AttachedVertexBuffer() : base(0, PrimitiveType.Points, UsageSpecifier.Static)
            {
            }

            public override void Destroy(bool disposing)
            {
            }

            internal static AttachedVertexBuffer Attach(IntPtr pointer)
            {
                AttachedVertexBuffer buffer =
                    (AttachedVertexBuffer) RuntimeHelpers.GetUninitializedObject(typeof(AttachedVertexBuffer));
                buffer.CPointer = pointer;
                return buffer;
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
            string directory = Path.GetDirectoryName(typeof(VertexBufferDrawShimCoverageTests).Assembly.Location) ??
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
                AttachedVertexBuffer buffer = AttachedVertexBuffer.Attach(new IntPtr(10));
                AttachedRenderWindow window = AttachedRenderWindow.Attach(new IntPtr(20));
                AttachedRenderTexture texture = AttachedRenderTexture.Attach(new IntPtr(30));

                Exception exception = Record.Exception(() =>
                {
                    buffer.Draw(window, new RenderStates());
                    buffer.Draw(texture, new RenderStates());
                });

                Assert.Null(exception);
            }
        }
    }
}
