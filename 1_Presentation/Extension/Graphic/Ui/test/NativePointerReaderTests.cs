using System;
using System.Runtime.InteropServices;
using System.Text;
using Xunit;

namespace Alis.Extension.Graphic.Ui.Test
{
    /// <summary>
    ///     Coverage for the AOT-safe unmanaged pointer reader used by UI bindings.
    /// </summary>
    public class NativePointerReaderTests
    {
        /// <summary>Verifies unmanaged scalar reads use the supplied address.</summary>
        [Fact]
        public void Read_UnmanagedValues_ReadsExpectedData()
        {
            IntPtr pointer = Marshal.AllocHGlobal(sizeof(int));
            try
            {
                Marshal.WriteInt32(pointer, 42);
                Assert.Equal(42, NativePointerReader.Read<int>(pointer));
            }
            finally
            {
                Marshal.FreeHGlobal(pointer);
            }
        }

        /// <summary>Verifies null-terminated UTF-8 strings are decoded.</summary>
        [Fact]
        public void ReadNullTerminatedUtf8_DecodesMultiByteText()
        {
            byte[] encoded = Encoding.UTF8.GetBytes("Añadir");
            IntPtr pointer = Marshal.AllocHGlobal(encoded.Length + 1);
            try
            {
                Marshal.Copy(encoded, 0, pointer, encoded.Length);
                Marshal.WriteByte(pointer, encoded.Length, 0);
                Assert.Equal("Añadir", NativePointerReader.ReadNullTerminatedUtf8(pointer));
            }
            finally
            {
                Marshal.FreeHGlobal(pointer);
            }
        }

        /// <summary>Verifies null and empty native strings map to empty managed strings.</summary>
        [Fact]
        public void ReadNullTerminatedUtf8_HandlesNullAndEmptyPointers()
        {
            IntPtr pointer = Marshal.AllocHGlobal(1);
            try
            {
                Marshal.WriteByte(pointer, 0, 0);
                Assert.Equal(string.Empty, NativePointerReader.ReadNullTerminatedUtf8(IntPtr.Zero));
                Assert.Equal(string.Empty, NativePointerReader.ReadNullTerminatedUtf8(pointer));
            }
            finally
            {
                Marshal.FreeHGlobal(pointer);
            }
        }
    }
}
