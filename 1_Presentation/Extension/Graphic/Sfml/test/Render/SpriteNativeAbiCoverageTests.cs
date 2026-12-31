// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SpriteNativeAbiCoverageTests.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Sfml.Render;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Exercises the <see cref="Sprite" /> instance pipeline against real native objects created
    ///     through the installed CSFML 3.0 ABI. The wrapper's legacy creation signatures cannot allocate
    ///     a sprite or render texture directly, so the test helper creates native handles using the
    ///     current ABI and attaches them to the managed wrappers to verify copy, property, draw and
    ///     destruction behavior.
    /// </summary>
    public class SpriteNativeAbiCoverageTests
    {
        /// <summary>
        ///     The native graphics library name.
        /// </summary>
        private const string GraphicsLibrary = "csfml-graphics";

        /// <summary>
        ///     Creates a native sprite using the installed CSFML 3.0 signature.
        /// </summary>
        /// <param name="texture">The native texture handle assigned to the sprite.</param>
        /// <returns>The native sprite handle.</returns>
        private static IntPtr CreateNativeSprite(IntPtr texture)
            => sfSprite_create(texture);

        /// <summary>
        ///     Creates a native render texture using the installed CSFML 3.0 signature.
        /// </summary>
        /// <param name="width">The render texture width.</param>
        /// <param name="height">The render texture height.</param>
        /// <returns>The native render texture handle.</returns>
        private static IntPtr CreateNativeRenderTexture(uint width, uint height)
            => sfRenderTexture_create(new Vector2U { X = width, Y = height }, IntPtr.Zero);

        /// <summary>
        ///     Resolves the path of a bundled texture asset.
        /// </summary>
        /// <param name="name">The asset file name.</param>
        /// <returns>The absolute asset path.</returns>
        private static string AssetPath(string name)
        {
            string assemblyDir = Path.GetDirectoryName(typeof(SpriteNativeAbiCoverageTests).Assembly.Location);
            return Path.Combine(assemblyDir, "..", "..", "..", "..", "Assets", name);
        }

        /// <summary>
        ///     Tests that the copy constructor copies the managed transform state and texture while
        ///     allocating an independent native sprite handle.
        /// </summary>
        [Fact]
        public void CopyConstructor_WhenSourceHasTransformAndTexture_CopiesSpriteState()
        {
            SpriteNativeFallbackCoverageTests.EnsureExecuted();

            using Texture texture = new Texture(AssetPath("tile000.bmp"));
            IntPtr nativeHandle = CreateNativeSprite(texture.CPointer);
            Assert.NotEqual(IntPtr.Zero, nativeHandle);
            Sprite source = AttachedSprite.Attach(nativeHandle);

            try
            {
                source.Origin = new Vector2F(4.0f, 5.0f);
                source.Position = new Vector2F(10.0f, 20.0f);
                source.Rotation = 45.0f;
                source.Scale = new Vector2F(2.0f, 3.0f);
                source.Texture = texture;

                using Sprite copy = new Sprite(source);

                Assert.NotEqual(IntPtr.Zero, copy.CPointer);
                Assert.NotEqual(source.CPointer, copy.CPointer);
                Assert.Equal(source.Origin, copy.Origin);
                Assert.Equal(source.Position, copy.Position);
                Assert.Equal(source.Rotation, copy.Rotation);
                Assert.Equal(source.Scale, copy.Scale);
                Assert.Same(texture, copy.Texture);
            }
            finally
            {
                source.Destroy(false);
            }

            Assert.Equal(IntPtr.Zero, source.CPointer);
        }

        /// <summary>
        ///     Tests that clearing the texture stores null, clears the native texture reference and
        ///     leaves the native sprite handle alive.
        /// </summary>
        [Fact]
        public void TextureSetter_WhenSetToNull_ClearsTextureAndKeepsNativeHandle()
        {
            SpriteNativeFallbackCoverageTests.EnsureExecuted();

            using Texture texture = new Texture(AssetPath("tile000.bmp"));
            IntPtr nativeHandle = CreateNativeSprite(texture.CPointer);
            Assert.NotEqual(IntPtr.Zero, nativeHandle);
            Sprite sprite = AttachedSprite.Attach(nativeHandle);

            try
            {
                sprite.Texture = texture;
                Assert.Same(texture, sprite.Texture);

                sprite.Texture = null;

                Assert.Null(sprite.Texture);
                Assert.Equal(nativeHandle, sprite.CPointer);
            }
            finally
            {
                sprite.Destroy(false);
            }

            Assert.Equal(IntPtr.Zero, sprite.CPointer);
        }

        /// <summary>
        ///     Tests that drawing to a native render texture completes the managed draw dispatch
        ///     without throwing and keeps the render target handle valid.
        /// </summary>
        [Fact]
        public void Draw_WhenTargetIsRenderTexture_CompletesNativeDraw()
        {
            SpriteNativeFallbackCoverageTests.EnsureExecuted();

            using Texture texture = new Texture(AssetPath("tile000.bmp"));
            IntPtr nativeSprite = CreateNativeSprite(texture.CPointer);
            Assert.NotEqual(IntPtr.Zero, nativeSprite);
            Sprite sprite = AttachedSprite.Attach(nativeSprite);
            IntPtr nativeTarget = CreateNativeRenderTexture(64, 64);
            Assert.NotEqual(IntPtr.Zero, nativeTarget);
            RenderTexture target = AttachedRenderTexture.Attach(nativeTarget);

            try
            {
                sprite.Position = new Vector2F(10.0f, 20.0f);

                Exception exception = Record.Exception(() => sprite.Draw(target, new RenderStates()));

                Assert.Null(exception);
                Assert.NotEqual(IntPtr.Zero, target.CPointer);
            }
            finally
            {
                sprite.Destroy(false);
                target.Destroy(false);
            }

            Assert.Equal(IntPtr.Zero, target.CPointer);
        }

        /// <summary>
        ///     Managed <see cref="Sprite" /> subclass used to attach a valid native sprite handle
        ///     without invoking the legacy constructor ABI.
        /// </summary>
        private sealed class AttachedSprite : Sprite
        {
            /// <summary>
            ///     Attaches a native handle to an uninitialized wrapper instance.
            /// </summary>
            /// <param name="nativeHandle">The native sprite handle.</param>
            /// <returns>The wrapper exposing the native handle.</returns>
            internal static AttachedSprite Attach(IntPtr nativeHandle)
            {
                AttachedSprite sprite = (AttachedSprite) RuntimeHelpers.GetUninitializedObject(typeof(AttachedSprite));
                sprite.CPointer = nativeHandle;
                return sprite;
            }
        }

        /// <summary>
        ///     Managed <see cref="RenderTexture" /> subclass used to attach a valid native render
        ///     texture handle without invoking the legacy constructor ABI.
        /// </summary>
        private sealed class AttachedRenderTexture : RenderTexture
        {
            /// <summary>
            ///     Initializes the subclass shape; native construction is bypassed by the attach helper.
            /// </summary>
            private AttachedRenderTexture() : base(0, 0)
            {
            }

            /// <summary>
            ///     Attaches a native handle to an uninitialized wrapper instance.
            /// </summary>
            /// <param name="nativeHandle">The native render texture handle.</param>
            /// <returns>The wrapper exposing the native handle.</returns>
            internal static AttachedRenderTexture Attach(IntPtr nativeHandle)
            {
                AttachedRenderTexture target = (AttachedRenderTexture) RuntimeHelpers.GetUninitializedObject(typeof(AttachedRenderTexture));
                target.CPointer = nativeHandle;
                return target;
            }
        }

        /// <summary>
        ///     The two-dimensional unsigned integer vector used by the CSFML 3.0 render texture ABI.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct Vector2U
        {
            /// <summary>
            ///     The horizontal component.
            /// </summary>
            public uint X;

            /// <summary>
            ///     The vertical component.
            /// </summary>
            public uint Y;
        }

        /// <summary>
        ///     Creates a native sprite using the CSFML 3.0 texture parameter.
        /// </summary>
        /// <param name="texture">The native texture handle.</param>
        /// <returns>The native sprite handle.</returns>
        [DllImport(GraphicsLibrary, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr sfSprite_create(IntPtr texture);

        /// <summary>
        ///     Creates a native render texture using the CSFML 3.0 size vector.
        /// </summary>
        /// <param name="size">The render texture dimensions.</param>
        /// <param name="settings">The optional native context settings handle.</param>
        /// <returns>The native render texture handle.</returns>
        [DllImport(GraphicsLibrary, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr sfRenderTexture_create(Vector2U size, IntPtr settings);
    }
}
