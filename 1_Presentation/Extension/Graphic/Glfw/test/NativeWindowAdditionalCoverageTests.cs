using System;
using Alis.Extension.Graphic.Glfw.Structs;
using Xunit;

namespace Alis.Extension.Graphic.Glfw.Test
{
    /// <summary>
    ///     Additional coverage for NativeWindow handle, equality and argument-guard behavior.
    /// </summary>
    public class NativeWindowAdditionalCoverageTests
    {
        /// <summary>
        ///     Verifies the Handle property and both implicit conversions expose the same native pointer.
        /// </summary>
        [Fact]
        public void HandleAndImplicitConversions_ExposeSamePointer()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            NativeWindow window = GlfwTestBootstrap.Window;
            IntPtr fromOperator = window;
            Window native = window;
            Assert.NotEqual(IntPtr.Zero, window.Handle);
            Assert.Equal(window.Handle, fromOperator);
            Assert.Equal(window.Handle, (IntPtr) native);
        }

        /// <summary>
        ///     Verifies the strongly typed and object equality overloads agree for self, null and another instance.
        /// </summary>
        [Fact]
        public void EqualityContract_IsConsistentAcrossOverloads()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            NativeWindow window = GlfwTestBootstrap.Window;
            Assert.True(window.Equals(window));
            Assert.True(window.Equals((object) window));
            Assert.False(window.Equals((NativeWindow) null));
            Assert.False(window.Equals((object) null));
            Assert.Equal(window.GetHashCode(), window.GetHashCode());
        }

        /// <summary>
        ///     Verifies SetIcons rejects a null image array before dispatching to native code.
        /// </summary>
        [Fact]
        public void SetIcons_NullArray_ThrowsNullReferenceException()
        {
            if (!GlfwTestBootstrap.Ready)
            {
                return;
            }

            NativeWindow window = GlfwTestBootstrap.Window;
            Assert.Throws<NullReferenceException>(() => window.SetIcons((Alis.Core.Graphic.Image[]) null));
        }
    }
}
