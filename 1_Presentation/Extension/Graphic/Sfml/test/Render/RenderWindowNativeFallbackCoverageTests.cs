// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:RenderWindowNativeFallbackCoverageTests.cs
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
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Sfml.Render;
using Alis.Extension.Graphic.Sfml.Windows;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Verifies every managed entry point of <see cref="RenderWindow" /> when the native
    ///     graphics library cannot be resolved, exercising each wrapper safely without requiring
    ///     a main-thread window or the ABI-changed native constructors.
    /// </summary>
    public class RenderWindowNativeFallbackCoverageTests
    {
        /// <summary>
        ///     The name of the native graphics library used by RenderWindow.
        /// </summary>
        private const string GraphicsLibrary = "csfml-graphics";

        /// <summary>
        ///     Tests that the RenderWindow constructors surface the missing native graphics library.
        /// </summary>
        [Fact]
        public void Constructors_WhenNativeGraphicsUnavailable_ThrowDllNotFoundException()
        {
            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                VideoMode mode = new VideoMode(320, 200);
                ContextSettings settings = new ContextSettings(0, 0);
                Assert.Throws<DllNotFoundException>(() => new RenderWindow(mode, "fallback"));
                Assert.Throws<DllNotFoundException>(() => new RenderWindow(mode, "fallback", Alis.Extension.Graphic.Sfml.Windows.Styles.Default));
                Assert.Throws<DllNotFoundException>(() => new RenderWindow(mode, "fallback", Alis.Extension.Graphic.Sfml.Windows.Styles.Default, settings));
                Assert.Throws<DllNotFoundException>(() => new RenderWindow(IntPtr.Zero));
                Assert.Throws<DllNotFoundException>(() => new RenderWindow(IntPtr.Zero, settings));
            }
        }

        /// <summary>
        ///     Tests that the RenderWindow property and state wrappers surface the missing native
        ///     graphics library.
        /// </summary>
        [Fact]
        public void PropertiesAndState_WhenNativeGraphicsUnavailable_ThrowDllNotFoundException()
        {
            RenderWindow window = NativeUnavailableScope.CreateWithoutConstructor<RenderWindow>();

            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Assert.Throws<DllNotFoundException>(() => _ = window.IsOpen);
                Assert.Throws<DllNotFoundException>(() => _ = window.Settings);
                Assert.Throws<DllNotFoundException>(() => _ = window.Position);
                Assert.Throws<DllNotFoundException>(() => window.Position = new Vector2F(1, 2));
                Assert.Throws<DllNotFoundException>(() => _ = window.SystemHandle);
                Assert.Throws<DllNotFoundException>(() => _ = window.Size);
                Assert.Throws<DllNotFoundException>(() => window.Size = new Vector2F(3, 4));
                Assert.Throws<DllNotFoundException>(() => window.Clear());
                Assert.Throws<DllNotFoundException>(() => window.Clear(new Color(1, 2, 3, 4)));
                Assert.Throws<DllNotFoundException>(() => window.SetTitle("fallback"));
                Assert.Throws<DllNotFoundException>(() => window.SetIcon(1, 1, new byte[4]));
                Assert.Throws<DllNotFoundException>(() => window.SetVisible(true));
                Assert.Throws<DllNotFoundException>(() => window.SetVerticalSyncEnabled(true));
                Assert.Throws<DllNotFoundException>(() => window.SetMouseCursorVisible(true));
                Assert.Throws<DllNotFoundException>(() => window.SetMouseCursorGrabbed(false));
                Assert.Throws<DllNotFoundException>(() => window.SetKeyRepeatEnabled(true));
                Assert.Throws<DllNotFoundException>(() => window.SetFramerateLimit(60));
                Assert.Throws<DllNotFoundException>(() => window.SetJoystickThreshold(0.1f));
                Assert.Throws<DllNotFoundException>(() => _ = window.SetActive(true));
                Assert.Throws<DllNotFoundException>(() => window.RequestFocus());
                Assert.Throws<DllNotFoundException>(() => _ = window.HasFocus());
                Assert.Throws<DllNotFoundException>(() => window.Display());
                Assert.Throws<DllNotFoundException>(() => window.Close());
                Assert.Throws<DllNotFoundException>(() => _ = window.ToString());
            }
        }

        /// <summary>
        ///     Tests that the RenderWindow view and mapping wrappers surface the missing native
        ///     graphics library.
        /// </summary>
        [Fact]
        public void ViewsAndMapping_WhenNativeGraphicsUnavailable_ThrowDllNotFoundException()
        {
            RenderWindow window = NativeUnavailableScope.CreateWithoutConstructor<RenderWindow>();
            View view = NativeUnavailableScope.CreateWithoutConstructor<View>();

            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Assert.Throws<DllNotFoundException>(() => window.SetView(view));
                Assert.Throws<DllNotFoundException>(() => _ = window.GetView());
                Assert.Throws<NullReferenceException>(() => _ = window.DefaultView);
                Assert.Throws<DllNotFoundException>(() => _ = window.GetViewport(view));
                Assert.Throws<DllNotFoundException>(() => _ = window.MapPixelToCoords(new Vector2F(1, 2)));
                Assert.Throws<DllNotFoundException>(() => _ = window.MapPixelToCoords(new Vector2F(1, 2), view));
                Assert.Throws<DllNotFoundException>(() => _ = window.MapCoordsToPixel(new Vector2F(1, 2)));
                Assert.Throws<DllNotFoundException>(() => _ = window.MapCoordsToPixel(new Vector2F(1, 2), view));
                Assert.Throws<DllNotFoundException>(() => window.PushGlStates());
                Assert.Throws<DllNotFoundException>(() => window.PopGlStates());
                Assert.Throws<DllNotFoundException>(() => window.ResetGlStates());
            }
        }

        /// <summary>
        ///     Tests that the RenderWindow drawing, event, input and lifecycle wrappers surface the
        ///     missing native graphics library.
        /// </summary>
        [Fact]
        public void DrawingEventsAndLifecycle_WhenNativeGraphicsUnavailable_ThrowDllNotFoundException()
        {
            RenderWindow window = NativeUnavailableScope.CreateWithoutConstructor<RenderWindow>();
            RecordingDrawable drawable = new RecordingDrawable();
            Vertex[] vertices = { new Vertex(new Vector2F(0, 0)) };

            window.Draw(drawable);
            Assert.Same(window, drawable.Target);
            Assert.Equal(1, drawable.Calls);

            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Cursor cursor = NativeUnavailableScope.CreateWithoutConstructor<Cursor>();
                Event eventToFill = default;
                Assert.Throws<DllNotFoundException>(() => window.SetMouseCursor(cursor));
                Assert.Throws<DllNotFoundException>(() => window.Draw(vertices, PrimitiveType.Triangles));
                Assert.Throws<DllNotFoundException>(() => window.Draw(vertices, 0, 1, PrimitiveType.Triangles));
                Assert.Throws<DllNotFoundException>(() => _ = window.Capture());
                Assert.Throws<DllNotFoundException>(() => window.PollEvent(out eventToFill));
                Assert.Throws<DllNotFoundException>(() => window.WaitEvent(out eventToFill));
                Assert.Throws<DllNotFoundException>(() => _ = window.InternalGetMousePosition());
                Assert.Throws<DllNotFoundException>(() => window.InternalSetMousePosition(new Vector2F(5, 6)));
                Assert.Throws<DllNotFoundException>(() => _ = window.InternalGetTouchPosition(0));
                Assert.Throws<DllNotFoundException>(() => window.Destroy(false));
                Assert.Throws<DllNotFoundException>(() => window.Initialize());
            }
        }

        /// <summary>
        ///     Records the draw request sent by <see cref="RenderWindow" /> to prove the managed
        ///     draw delegation works without touching native code.
        /// </summary>
        private sealed class RecordingDrawable : IDrawable
        {
            /// <summary>
            ///     The target passed to Draw.
            /// </summary>
            internal IRenderTarget Target { get; private set; }

            /// <summary>
            ///     The number of Draw calls received.
            /// </summary>
            internal int Calls { get; private set; }

            /// <summary>
            ///     Records the draw call.
            /// </summary>
            /// <param name="target">The render target.</param>
            /// <param name="states">The render states.</param>
            public void Draw(IRenderTarget target, RenderStates states)
            {
                Target = target;
                Calls++;
            }
        }
    }
}
