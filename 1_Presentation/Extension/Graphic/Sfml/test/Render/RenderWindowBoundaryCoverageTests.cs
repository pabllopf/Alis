using System;
using Alis.Extension.Graphic.Sfml.Render;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Render
{
    /// <summary>
    ///     Covers unicode/empty title, icon and alternate setter boundary values for <see cref="RenderWindow" />.
    /// </summary>
    public class RenderWindowBoundaryCoverageTests
    {
        private const string GraphicsLibrary = "csfml-graphics";

        /// <summary>
        ///     Verifies title and icon encoding handles empty, unicode and zero-sized boundary inputs.
        /// </summary>
        [Fact]
        public void ShouldEncodeEmptyAndUnicodeTitleAndIconBoundaries()
        {
            RenderWindow window = NativeUnavailableScope.CreateWithoutConstructor<RenderWindow>();
            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Assert.Throws<DllNotFoundException>(() => window.SetTitle(string.Empty));
                Assert.Throws<DllNotFoundException>(() => window.SetTitle("título-ñ"));
                Assert.Throws<DllNotFoundException>(() => window.SetIcon(0, 0, Array.Empty<byte>()));
                Assert.Throws<DllNotFoundException>(() => window.SetIcon(2, 2, new byte[16]));
            }
        }

        /// <summary>
        ///     Verifies alternate boolean and numeric setter boundary values reach the missing native library.
        /// </summary>
        [Fact]
        public void ShouldForwardAlternateSetterBoundaries()
        {
            RenderWindow window = NativeUnavailableScope.CreateWithoutConstructor<RenderWindow>();
            using (NativeUnavailableScope.Block(GraphicsLibrary))
            {
                Assert.Throws<DllNotFoundException>(() => window.SetVisible(false));
                Assert.Throws<DllNotFoundException>(() => window.SetVerticalSyncEnabled(true));
                Assert.Throws<DllNotFoundException>(() => window.SetMouseCursorVisible(false));
                Assert.Throws<DllNotFoundException>(() => window.SetMouseCursorGrabbed(true));
                Assert.Throws<DllNotFoundException>(() => window.SetKeyRepeatEnabled(false));
                Assert.Throws<DllNotFoundException>(() => window.SetFramerateLimit(uint.MaxValue));
                Assert.Throws<DllNotFoundException>(() => window.SetJoystickThreshold(0f));
                Assert.Throws<DllNotFoundException>(() => window.SetJoystickThreshold(100f));
                Assert.Throws<DllNotFoundException>(() => window.SetActive(false));
                Assert.Throws<DllNotFoundException>(() => _ = window.WaitEvent(out _));
                Assert.Throws<DllNotFoundException>(() => window.InternalSetMousePosition(new Alis.Core.Aspect.Math.Vector.Vector2F(-1f, -2f)));
            }
        }
    }
}
