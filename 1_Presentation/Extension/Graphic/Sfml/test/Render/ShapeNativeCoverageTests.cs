// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ShapeNativeCoverageTests.cs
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
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Sfml.Render;
using Alis.Extension.Graphic.Sfml.Windows;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Captures the <see cref="Shape" /> behavior when the native graphics library is unavailable.
    ///     DllImport entry points bind on first use, so the scenario runs from a module initializer to
    ///     guarantee that <c>sfShape_create</c> is exercised while the library is blocked.
    /// </summary>
    internal static class ShapeNativeFallbackScenario
    {
        /// <summary>
        ///     The name of the native graphics library used by Shape.
        /// </summary>
        private const string GraphicsLibrary = "csfml-graphics";

        /// <summary>
        ///     Guards the single execution of the blocked-library scenario.
        /// </summary>
        private static readonly object ExecutionGate = new object();

        /// <summary>
        ///     Indicates whether the scenario already ran.
        /// </summary>
        private static bool myExecuted;

        /// <summary>The shape native pointer after construction.</summary>
        internal static IntPtr PointerAfterConstruction;

        /// <summary>The pinned callback count after construction.</summary>
        internal static int PinnedCallbacksAfterConstruction;

        /// <summary>The texture read before any assignment.</summary>
        internal static Texture InitialTexture;

        /// <summary>The texture read after assigning null.</summary>
        internal static Texture TextureAfterNull;

        /// <summary>The texture instance assigned while the pointer is unavailable.</summary>
        internal static Texture AssignedTexture;

        /// <summary>The texture read after assigning a non-null instance.</summary>
        internal static Texture TextureAfterNonNull;

        /// <summary>The texture rectangle read after a write attempt.</summary>
        internal static IntRect TextureRectAfterWrite;

        /// <summary>The fill color read after a write attempt.</summary>
        internal static Color FillColorAfterWrite;

        /// <summary>The outline color read after a write attempt.</summary>
        internal static Color OutlineColorAfterWrite;

        /// <summary>The outline thickness read after a write attempt.</summary>
        internal static float OutlineThicknessAfterWrite;

        /// <summary>The local bounds read while the pointer is unavailable.</summary>
        internal static FloatRect LocalBounds;

        /// <summary>Exception recorded while drawing with an unavailable pointer.</summary>
        internal static Exception DrawException;

        /// <summary>Exception recorded while updating with an unavailable pointer.</summary>
        internal static Exception UpdateException;

        /// <summary>The managed point count after the update request.</summary>
        internal static uint PointCountAfterUpdate;

        /// <summary>Exception recorded while destroying with an unavailable pointer.</summary>
        internal static Exception DestroyException;

        /// <summary>The shape pointer read after destruction.</summary>
        internal static IntPtr PointerAfterDestroy;

        /// <summary>The pinned callback count read after destruction.</summary>
        internal static int PinnedCallbacksAfterDestroy;

        /// <summary>
        ///     Runs the blocked-library scenario before any test can bind the native shape entry points,
        ///     then runs the main-thread render-window draw when the process main thread is available.
        /// </summary>
        [ModuleInitializer]
        internal static void InitializeBeforeNativeBinding()
        {
            EnsureExecuted();
            ShapeMainThreadDrawScenario.TryRunOnMainThread();
        }

        /// <summary>
        ///     Executes the blocked-library scenario once.
        /// </summary>
        internal static void EnsureExecuted()
        {
            lock (ExecutionGate)
            {
                if (myExecuted)
                {
                    return;
                }

                RunScenario();
                myExecuted = true;
            }
        }

        /// <summary>
        ///     Runs every fallback path while resolving csfml-graphics fails.
        /// </summary>
        private static void RunScenario()
        {
            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                TestShape shape = new TestShape();
                PointerAfterConstruction = shape.CPointer;
                PinnedCallbacksAfterConstruction = shape._pinnedCallbacks.Count;

                InitialTexture = shape.Texture;
                shape.Texture = null;
                TextureAfterNull = shape.Texture;

                AssignedTexture = NativeUnavailableScope.CreateWithoutConstructor<Texture>();
                shape.Texture = AssignedTexture;
                TextureAfterNonNull = shape.Texture;

                shape.TextureRect = new IntRect(1, 2, 3, 4);
                TextureRectAfterWrite = shape.TextureRect;

                shape.FillColor = new Color(1, 2, 3, 4);
                FillColorAfterWrite = shape.FillColor;

                shape.OutlineColor = new Color(5, 6, 7, 8);
                OutlineColorAfterWrite = shape.OutlineColor;

                shape.OutlineThickness = 5.5f;
                OutlineThicknessAfterWrite = shape.OutlineThickness;

                LocalBounds = shape.GetLocalBounds();

                RenderWindow target = NativeUnavailableScope.CreateWithoutConstructor<RenderWindow>();
                DrawException = Record.Exception(() => shape.Draw(target, new RenderStates()));

                UpdateException = Record.Exception(() => shape.SetTestPointCount(7u));
                PointCountAfterUpdate = shape.GetPointCount();

                DestroyException = Record.Exception(() => shape.Destroy(true));
                PointerAfterDestroy = shape.CPointer;
                PinnedCallbacksAfterDestroy = shape._pinnedCallbacks.Count;
            }
        }
    }

    /// <summary>
    ///     Executes the real render-window draw on the process main thread when a startup hook loads
    ///     the test assembly before the entry point, mirroring the native main-thread requirement of SFML.
    /// </summary>
    internal static class ShapeMainThreadDrawScenario
    {
        /// <summary>Guards the single execution of the main-thread draw scenario.</summary>
        private static readonly object ExecutionGate = new object();

        /// <summary>Indicates whether the scenario already ran.</summary>
        private static bool myExecuted;

        /// <summary>Indicates whether the scenario was attempted on the process main thread.</summary>
        internal static bool Attempted;

        /// <summary>The shape native pointer used while drawing.</summary>
        internal static IntPtr ShapePointer;

        /// <summary>The native render window pointer used as the draw target.</summary>
        internal static IntPtr WindowPointer;

        /// <summary>Exception recorded while drawing to the native render window.</summary>
        internal static Exception DrawException;

        /// <summary>
        ///     Runs the scenario only when the current thread is the process main thread.
        /// </summary>
        internal static void TryRunOnMainThread()
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.OSX) || pthread_main_np() != 1)
            {
                return;
            }

            EnsureExecuted();
        }

        /// <summary>
        ///     Executes the native draw scenario once on the current (main) thread.
        /// </summary>
        internal static void EnsureExecuted()
        {
            lock (ExecutionGate)
            {
                if (myExecuted)
                {
                    return;
                }

                myExecuted = true;
                Attempted = true;

                IntPtr nativeWindow = IntPtr.Zero;
                AttachedRenderWindow target = null;
                TestShape shape = null;
                try
                {
                    nativeWindow = NativeWindowFactory.Create(160u, 90u, "alis-shape-render-window");
                    WindowPointer = nativeWindow;
                    if (nativeWindow == IntPtr.Zero)
                    {
                        DrawException = new InvalidOperationException("Native render window creation returned a null pointer.");
                        return;
                    }

                    target = AttachedRenderWindow.Attach(nativeWindow);
                    shape = new TestShape();
                    ShapePointer = shape.CPointer;
                    if (shape.CPointer == IntPtr.Zero)
                    {
                        DrawException = new InvalidOperationException("Native shape creation returned a null pointer.");
                        return;
                    }

                    shape.Position = new Vector2F(4.0f, 5.0f);
                    RenderStates states = new RenderStates(Transform.Identity);
                    DrawException = Record.Exception(() => shape.Draw(target, states));
                }
                catch (Exception exception)
                {
                    DrawException = exception;
                }
                finally
                {
                    if (shape != null)
                    {
                        shape.Destroy(false);
                    }

                    if (target != null)
                    {
                        target.ClearPointer();
                    }

                    if (nativeWindow != IntPtr.Zero)
                    {
                        NativeWindowFactory.Destroy(nativeWindow);
                    }
                }
            }
        }

        /// <summary>
        ///     The platform main-thread query.
        /// </summary>
        /// <returns>Non-zero when called on the process main thread.</returns>
        [DllImport("libSystem.dylib")]
        private static extern int pthread_main_np();
    }

    /// <summary>
    ///     Managed <see cref="RenderWindow" /> subclass used to attach a valid native render window handle.
    /// </summary>
    internal sealed class AttachedRenderWindow : RenderWindow
    {
        /// <summary>
        ///     Initializes the subclass; native construction is bypassed by the attach helper.
        /// </summary>
        private AttachedRenderWindow() : base(IntPtr.Zero)
        {
        }

        /// <summary>
        ///     Attaches a native handle to an uninitialized wrapper instance.
        /// </summary>
        /// <param name="nativeHandle">The native render window handle.</param>
        /// <returns>The wrapper exposing the native handle.</returns>
        internal static AttachedRenderWindow Attach(IntPtr nativeHandle)
        {
            AttachedRenderWindow window =
                (AttachedRenderWindow) RuntimeHelpers.GetUninitializedObject(typeof(AttachedRenderWindow));
            window.CPointer = nativeHandle;
            return window;
        }

        /// <summary>
        ///     Clears the attached pointer after its native handle has been destroyed.
        /// </summary>
        internal void ClearPointer() => CPointer = IntPtr.Zero;
    }

    /// <summary>
    ///     Covers the native fallback branches and the render-texture draw dispatch of <see cref="Shape" />.
    /// </summary>
    public class ShapeNativeCoverageTests
    {
        /// <summary>
        ///     Tests that construction catches the missing native library and leaves a null pointer.
        /// </summary>
        [Fact]
        public void Constructor_WhenNativeGraphicsUnavailable_CatchesDllNotFoundAndLeavesNullPointer()
        {
            // Arrange & Act
            ShapeNativeFallbackScenario.EnsureExecuted();

            // Assert
            Assert.Equal(IntPtr.Zero, ShapeNativeFallbackScenario.PointerAfterConstruction);
            Assert.Equal(2, ShapeNativeFallbackScenario.PinnedCallbacksAfterConstruction);
        }

        /// <summary>
        ///     Tests that property accessors keep default values and ignore writes without a native pointer.
        /// </summary>
        [Fact]
        public void Properties_WhenNativePointerUnavailable_ReturnDefaultsAndIgnoreWrites()
        {
            // Arrange & Act
            ShapeNativeFallbackScenario.EnsureExecuted();

            // Assert
            Assert.Null(ShapeNativeFallbackScenario.InitialTexture);
            Assert.Null(ShapeNativeFallbackScenario.TextureAfterNull);
            Assert.Same(ShapeNativeFallbackScenario.AssignedTexture, ShapeNativeFallbackScenario.TextureAfterNonNull);
            Assert.Equal(default, ShapeNativeFallbackScenario.TextureRectAfterWrite);
            Assert.Equal(default, ShapeNativeFallbackScenario.FillColorAfterWrite);
            Assert.Equal(default, ShapeNativeFallbackScenario.OutlineColorAfterWrite);
            Assert.Equal(0f, ShapeNativeFallbackScenario.OutlineThicknessAfterWrite);
            Assert.Equal(default, ShapeNativeFallbackScenario.LocalBounds);
        }

        /// <summary>
        ///     Tests that drawing with no native pointer returns before touching the target.
        /// </summary>
        [Fact]
        public void Draw_WhenNativePointerUnavailable_ReturnsWithoutDispatching()
        {
            // Arrange & Act
            ShapeNativeFallbackScenario.EnsureExecuted();

            // Assert
            Assert.Null(ShapeNativeFallbackScenario.DrawException);
        }

        /// <summary>
        ///     Tests that updating geometry with no native pointer keeps the managed point count.
        /// </summary>
        [Fact]
        public void Update_WhenNativePointerUnavailable_KeepsManagedPointCount()
        {
            // Arrange & Act
            ShapeNativeFallbackScenario.EnsureExecuted();

            // Assert
            Assert.Null(ShapeNativeFallbackScenario.UpdateException);
            Assert.Equal(7u, ShapeNativeFallbackScenario.PointCountAfterUpdate);
        }

        /// <summary>
        ///     Tests that destroying with no native pointer clears the pinned callbacks and pointer.
        /// </summary>
        [Fact]
        public void Destroy_WhenNativePointerUnavailable_ClearsCallbacksAndPointer()
        {
            // Arrange & Act
            ShapeNativeFallbackScenario.EnsureExecuted();

            // Assert
            Assert.Null(ShapeNativeFallbackScenario.DestroyException);
            Assert.Equal(IntPtr.Zero, ShapeNativeFallbackScenario.PointerAfterDestroy);
            Assert.Equal(0, ShapeNativeFallbackScenario.PinnedCallbacksAfterDestroy);
        }

        /// <summary>
        ///     Tests that drawing to a real native render texture executes the render texture branch.
        /// </summary>
        [Fact]
        public void Draw_WhenTargetIsRenderTexture_ExecutesNativeDraw()
        {
            // Arrange
            IntPtr nativeTarget = sfRenderTexture_create(new Vector2U { X = 64, Y = 64 }, IntPtr.Zero);
            Assert.NotEqual(IntPtr.Zero, nativeTarget);
            AttachedRenderTexture target = AttachedRenderTexture.Attach(nativeTarget);
            TestShape shape = new TestShape();
            RenderStates states = new RenderStates(Transform.Identity);

            try
            {
                Assert.NotEqual(IntPtr.Zero, shape.CPointer);
                shape.Position = new Vector2F(10.0f, 20.0f);

                // Act
                Exception exception = Record.Exception(() => shape.Draw(target, states));

                // Assert
                Assert.Null(exception);
                Assert.Equal(nativeTarget, target.CPointer);
            }
            finally
            {
                shape.Destroy(false);
                target.Destroy(false);
            }

            Assert.Equal(IntPtr.Zero, shape.CPointer);
            Assert.Equal(IntPtr.Zero, target.CPointer);
        }

        /// <summary>
        ///     Tests that drawing to a render window executes the native draw on the main thread when the
        ///     startup hook is installed, or surfaces the missing native library when it is not.
        /// </summary>
        [Fact]
        public void Draw_WhenTargetIsRenderWindow_ExecutesNativeDrawOrSurfacesUnavailable()
        {
            // Arrange
            if (ShapeMainThreadDrawScenario.Attempted)
            {
                // Act & Assert
                Assert.NotEqual(IntPtr.Zero, ShapeMainThreadDrawScenario.WindowPointer);
                Assert.NotEqual(IntPtr.Zero, ShapeMainThreadDrawScenario.ShapePointer);
                Assert.Null(ShapeMainThreadDrawScenario.DrawException);
                return;
            }

            Transform transform = Transform.Identity;
            transform.Combine(Transform.Identity);
            TestShape shape = new TestShape();
            RenderWindow target = NativeUnavailableScope.CreateWithoutConstructor<RenderWindow>();

            try
            {
                Assert.NotEqual(IntPtr.Zero, shape.CPointer);

                // Act
                Exception exception;
                using (NativeUnavailableScope.Block("csfml-graphics"))
                {
                    exception = Record.Exception(() => shape.Draw(target, new RenderStates()));
                }

                // Assert
                Assert.IsType<DllNotFoundException>(exception);
            }
            finally
            {
                shape.Destroy(false);
            }
        }

        /// <summary>
        ///     The two-dimensional unsigned integer vector used by the CSFML 3.0 render texture ABI.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct Vector2U
        {
            /// <summary>The horizontal component.</summary>
            public uint X;

            /// <summary>The vertical component.</summary>
            public uint Y;
        }

        /// <summary>
        ///     Managed <see cref="RenderTexture" /> subclass used to attach a valid native render texture handle.
        /// </summary>
        private sealed class AttachedRenderTexture : RenderTexture
        {
            /// <summary>
            ///     Initializes the subclass; native construction is bypassed by the attach helper.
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
                AttachedRenderTexture target =
                    (AttachedRenderTexture) RuntimeHelpers.GetUninitializedObject(typeof(AttachedRenderTexture));
                target.CPointer = nativeHandle;
                return target;
            }
        }

        /// <summary>
        ///     Creates a native render texture using the installed CSFML 3.0 signature.
        /// </summary>
        /// <param name="size">The render texture dimensions.</param>
        /// <param name="settings">The optional native context settings handle.</param>
        /// <returns>The native render texture handle.</returns>
        [DllImport("csfml-graphics", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr sfRenderTexture_create(Vector2U size, IntPtr settings);
    }
}
