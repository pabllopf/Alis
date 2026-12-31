using System;
using System.IO;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Sfml.Systems;
using Alis.Extension.Graphic.Sfml.Windows;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Windows
{
    /// <summary>
    ///     Covers the desktop mouse wrappers unconditionally with a blocked native window
    ///     library so their managed paths execute even when the native library is installed.
    /// </summary>
    public class MouseDesktopFallbackCoverageTests
    {
        /// <summary>
        ///     Verifies desktop mouse queries and updates surface the missing native library.
        /// </summary>
        [Fact]
        public void DesktopMouseWrappers_WithBlockedNativeLibrary_ThrowDllNotFoundException()
        {
            string assemblyDir = Path.GetDirectoryName(typeof(MouseDesktopFallbackCoverageTests).Assembly.Location) ?? string.Empty;
            string[] libraryNames =
            {
                Path.Combine(assemblyDir, "csfml-window"),
                Path.Combine(assemblyDir, "libcsfml-window"),
                Path.Combine(assemblyDir, "libcsfml-window.dylib")
            };
            foreach (string libraryName in libraryNames)
            {
                if (File.Exists(libraryName))
                {
                    return;
                }
            }

            using (NativeUnavailableScope.Block(Csfml.Window))
            {
                Assert.Throws<DllNotFoundException>(() => Mouse.IsButtonPressed(Mouse.Button.Left));
                Assert.Throws<DllNotFoundException>(() => Mouse.GetPosition());
                Assert.Throws<DllNotFoundException>(() => Mouse.GetPosition(null));
                Assert.Throws<DllNotFoundException>(() => Mouse.SetPosition(new Vector2F(1f, 2f)));
                Assert.Throws<DllNotFoundException>(() => Mouse.SetPosition(new Vector2F(3f, 4f), null));
            }
        }

        /// <summary>
        ///     Verifies relative-to-window overloads route through the window without using the
        ///     native library.
        /// </summary>
        [Fact]
        public void WindowRelativeWrappers_RouteThroughWindow()
        {
            TestWindow window = new TestWindow();
            Mouse.SetPosition(new Vector2F(5f, 6f), window);
            Vector2F position = Mouse.GetPosition(window);

            Assert.True(window.SetCalled);
            Assert.Equal(new Vector2F(5f, 6f), window.LastSetPosition);
            Assert.True(window.GetCalled);
            Assert.Equal(window.PositionToReturn.X, position.X);
            Assert.Equal(window.PositionToReturn.Y, position.Y);
        }

        private sealed class TestWindow : Window
        {
            public TestWindow() : base(IntPtr.Zero, 0)
            {
            }

            public Vector2F PositionToReturn { get; } = new Vector2F(7f, 8f);
            public bool GetCalled { get; private set; }
            public bool SetCalled { get; private set; }
            public Vector2F LastSetPosition { get; private set; }

            public override Vector2F InternalGetMousePosition()
            {
                GetCalled = true;
                return PositionToReturn;
            }

            public override void InternalSetMousePosition(Vector2F position)
            {
                SetCalled = true;
                LastSetPosition = position;
            }
        }
    }
}
