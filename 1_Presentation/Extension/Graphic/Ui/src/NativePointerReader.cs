using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace Alis.Extension.Graphic.Ui
{
    /// <summary>
    ///     Reads unmanaged values from native pointers without generic reflection metadata,
    ///     keeping the operation compatible with NativeAOT and trimming.
    /// </summary>
    internal static class NativePointerReader
    {
        /// <summary>Copies one unmanaged value from the supplied pointer into a managed instance.</summary>
        public static T Read<T>(IntPtr address) where T : unmanaged
        {
            int size = Marshal.SizeOf<T>();
            byte[] bytes = new byte[size];
            Marshal.Copy(address, bytes, 0, size);
            return Unsafe.ReadUnaligned<T>(ref bytes[0]);
        }

        /// <summary>Reads a null-terminated UTF-8 string from unmanaged memory.</summary>
        public static string ReadNullTerminatedUtf8(IntPtr pointer)
        {
            if (pointer == IntPtr.Zero)
            {
                return string.Empty;
            }

            int length = 0;
            while (Marshal.ReadByte(pointer, length) != 0)
            {
                length++;
            }

            if (length == 0)
            {
                return string.Empty;
            }

            byte[] bytes = new byte[length];
            Marshal.Copy(pointer, bytes, 0, length);
            return Encoding.UTF8.GetString(bytes, 0, bytes.Length);
        }
    }
}
