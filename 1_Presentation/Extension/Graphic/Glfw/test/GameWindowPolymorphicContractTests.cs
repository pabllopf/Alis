using System;
using Alis.Extension.Graphic.Glfw.Structs;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>
    ///     Verifies that each <see cref="GameWindow" /> constructor produces a usable
    ///     <see cref="NativeWindow" /> instance with the expected identity and state.
    /// </summary>
    public class GameWindowPolymorphicContractTests
    {
        /// <summary>
        ///     Verifies the default constructor window exposes the inherited native-window contract.
        /// </summary>
        [Fact]
        public void DefaultConstructorInstance_ExposesNativeWindowContract()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            GameWindow window = GlfwTestBootstrap.GameWindowInstance;
            NativeWindow baseReference = window;

            Assert.Same(window, baseReference);
            Assert.False(window.IsInvalid);
            Assert.False(window.IsClosed);
            Assert.NotEqual(IntPtr.Zero, window.Handle);
            Assert.Equal(string.Empty, window.Title);
        }

        /// <summary>
        ///     Verifies sized and shared constructors preserve their titles, identities and handles.
        /// </summary>
        [Fact]
        public void SizedAndFullConstructorInstances_KeepIndependentIdentity()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            GameWindow sized = GlfwTestBootstrap.GameWindowSizedInstance;
            GameWindow full = GlfwTestBootstrap.GameWindowFullInstance;
            Window sizedNative = sized;
            Window fullNative = full;

            Assert.Equal("alis-sized", sized.Title);
            Assert.Equal("alis-full", full.Title);
            Assert.NotEqual(sized.Handle, full.Handle);
            Assert.NotEqual(sizedNative, fullNative);
            Assert.False(sized.Equals(full));
            Assert.False(sized.Equals((object) full));
        }

        /// <summary>
        ///     Verifies implicit conversions and hash codes use the inherited native window handle.
        /// </summary>
        [Fact]
        public void FullConstructorInstance_ImplicitConversionsMatchHandle()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            GameWindow full = GlfwTestBootstrap.GameWindowFullInstance;
            IntPtr handle = full;
            Window native = full;

            Assert.Equal(full.Handle, handle);
            Assert.Equal(handle, (IntPtr) native);
            Assert.Equal(full.Handle, (IntPtr) native);
            Assert.Equal(full.GetHashCode(), full.GetHashCode());
            Assert.True(full.Equals((NativeWindow) full));
        }
    }
}
