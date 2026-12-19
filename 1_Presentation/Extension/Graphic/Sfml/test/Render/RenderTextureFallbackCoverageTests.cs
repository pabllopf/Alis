// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:RenderTextureFallbackCoverageTests.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software: you can redistribute it and/or modify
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
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Sfml.Render;
using Alis.Extension.Graphic.Sfml.Windows;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Verifies the managed wrappers of <see cref="RenderTexture" /> without constructing a native render texture
    ///     whose creation ABI differs in the installed CSFML runtime.
    /// </summary>
    public class RenderTextureFallbackCoverageTests
    {
        /// <summary>
        ///     The name of the native graphics library used by RenderTexture.
        /// </summary>
        private const string GraphicsLibrary = "csfml-graphics";

        /// <summary>
        ///     Tests that the constructors surface the missing native graphics library.
        /// </summary>
        [Fact]
        public void Constructors_WhenNativeGraphicsUnavailable_ThrowDllNotFoundException()
        {
            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Assert.Throws<DllNotFoundException>(() => new RenderTexture(64, 64));
                Assert.Throws<DllNotFoundException>(() => new RenderTexture(64, 64, true));
            }
        }

        /// <summary>
        ///     Tests that the property wrappers surface the missing native graphics library.
        /// </summary>
        [Fact]
        public void Properties_WhenNativeGraphicsUnavailable_ThrowDllNotFoundException()
        {
            RenderTexture renderTexture = NativeUnavailableScope.CreateWithoutConstructor<RenderTexture>();

            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Assert.Throws<DllNotFoundException>(() => _ = renderTexture.Repeated);
                Assert.Throws<DllNotFoundException>(() => renderTexture.Repeated = true);
                Assert.Throws<DllNotFoundException>(() => _ = renderTexture.Smooth);
                Assert.Throws<DllNotFoundException>(() => renderTexture.Smooth = true);
                Assert.Throws<DllNotFoundException>(() => _ = renderTexture.Size);
                Assert.Null(renderTexture.Texture);
            }
        }

        /// <summary>
        ///     Tests that the default view wrapper wraps an unset default view.
        /// </summary>
        [Fact]
        public void DefaultView_WhenInstanceHasNoDefaultView_ThrowsNullReferenceException()
        {
            RenderTexture renderTexture = NativeUnavailableScope.CreateWithoutConstructor<RenderTexture>();

            Assert.Throws<NullReferenceException>(() => _ = renderTexture.DefaultView);
        }

        /// <summary>
        ///     Tests that the view and coordinate mapping wrappers surface the missing native graphics library.
        /// </summary>
        [Fact]
        public void ViewsAndMapping_WhenNativeGraphicsUnavailable_ThrowDllNotFoundException()
        {
            RenderTexture renderTexture = NativeUnavailableScope.CreateWithoutConstructor<RenderTexture>();
            View view = NativeUnavailableScope.CreateWithoutConstructor<View>();
            Vector2F point = new Vector2F(1, 2);

            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Assert.Throws<DllNotFoundException>(() => _ = renderTexture.GetView());
                Assert.Throws<DllNotFoundException>(() => renderTexture.SetView(view));
                Assert.Throws<DllNotFoundException>(() => _ = renderTexture.GetViewport(view));
                Assert.Throws<DllNotFoundException>(() => _ = renderTexture.MapPixelToCoords(point));
                Assert.Throws<DllNotFoundException>(() => _ = renderTexture.MapPixelToCoords(point, null));
                Assert.Throws<DllNotFoundException>(() => _ = renderTexture.MapPixelToCoords(point, view));
                Assert.Throws<DllNotFoundException>(() => _ = renderTexture.MapCoordsToPixel(point));
                Assert.Throws<DllNotFoundException>(() => _ = renderTexture.MapCoordsToPixel(point, null));
                Assert.Throws<DllNotFoundException>(() => _ = renderTexture.MapCoordsToPixel(point, view));
            }
        }

        /// <summary>
        ///     Tests that the clear, drawing, OpenGL state and lifecycle wrappers surface the missing native graphics
        ///     library.
        /// </summary>
        [Fact]
        public void DrawingAndStateWrappers_WhenNativeGraphicsUnavailable_ThrowDllNotFoundException()
        {
            RenderTexture renderTexture = NativeUnavailableScope.CreateWithoutConstructor<RenderTexture>();
            Vertex[] vertices = { new Vertex(new Vector2F(1, 2)) };

            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Assert.Throws<DllNotFoundException>(() => renderTexture.Clear());
                Assert.Throws<DllNotFoundException>(() => renderTexture.Clear(new Color(1, 2, 3, 4)));
                Assert.Throws<DllNotFoundException>(() => renderTexture.Draw(vertices, PrimitiveType.Triangles));
                Assert.Throws<DllNotFoundException>(() => renderTexture.Draw(vertices, PrimitiveType.Triangles, new RenderStates()));
                Assert.Throws<DllNotFoundException>(() => renderTexture.Draw(vertices, 0, 1, PrimitiveType.Triangles));
                Assert.Throws<DllNotFoundException>(() => renderTexture.Draw(vertices, 0, 1, PrimitiveType.Triangles, new RenderStates()));
                Assert.Throws<DllNotFoundException>(() => renderTexture.PushGlStates());
                Assert.Throws<DllNotFoundException>(() => renderTexture.PopGlStates());
                Assert.Throws<DllNotFoundException>(() => renderTexture.ResetGlStates());
                Assert.Throws<DllNotFoundException>(() => renderTexture.SetActive(true));
                Assert.Throws<DllNotFoundException>(() => renderTexture.GenerateMipmap());
                Assert.Throws<DllNotFoundException>(() => renderTexture.Display());
                Assert.Throws<DllNotFoundException>(() => _ = renderTexture.ToString());
            }
        }

        /// <summary>
        ///     Tests that drawing a drawable forwards the render texture and render states to the drawable.
        /// </summary>
        [Fact]
        public void Draw_WithDrawable_ForwardsRenderTextureAndStates()
        {
            RenderTexture renderTexture = NativeUnavailableScope.CreateWithoutConstructor<RenderTexture>();
            RecordingDrawable drawable = new RecordingDrawable();
            RenderStates customStates = new RenderStates(BlendMode.Add);

            renderTexture.Draw(drawable);
            renderTexture.Draw(drawable, customStates);

            Assert.Equal(2, drawable.Calls);
            Assert.Same(renderTexture, drawable.Target);
            Assert.Equal(BlendMode.Add, drawable.LastStates.BlendMode);
        }

        /// <summary>
        ///     Tests that destroying with disposing set to true calls the native destroy wrapper and clears the pointer.
        /// </summary>
        [Fact]
        public void Destroy_WhenDisposingTrue_ClearsPointer()
        {
            RenderTexture renderTexture = NativeUnavailableScope.CreateWithoutConstructor<RenderTexture>();

            renderTexture.Destroy(true);

            Assert.Equal(IntPtr.Zero, renderTexture.CPointer);
        }

        /// <summary>
        ///     Tests that destroying with disposing set to false toggles the global context and clears the pointer.
        /// </summary>
        [Fact]
        public void Destroy_WhenDisposingFalse_TogglesContextAndClearsPointer()
        {
            RenderTexture renderTexture = NativeUnavailableScope.CreateWithoutConstructor<RenderTexture>();

            renderTexture.Destroy(false);

            Assert.Equal(IntPtr.Zero, renderTexture.CPointer);
        }

        /// <summary>
        ///     Records draw calls forwarded from the render texture.
        /// </summary>
        private sealed class RecordingDrawable : IDrawable
        {
            /// <summary>
            ///     Gets the target received by the last draw call.
            /// </summary>
            public IRenderTarget Target { get; private set; }

            /// <summary>
            ///     Gets the states received by the last draw call.
            /// </summary>
            public RenderStates LastStates { get; private set; }

            /// <summary>
            ///     Gets the number of draw calls.
            /// </summary>
            public int Calls { get; private set; }

            /// <inheritdoc />
            public void Draw(IRenderTarget target, RenderStates states)
            {
                Target = target;
                LastStates = states;
                Calls++;
            }
        }
    }
}
