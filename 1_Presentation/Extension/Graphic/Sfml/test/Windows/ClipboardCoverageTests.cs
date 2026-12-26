// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ClipboardCoverageTests.cs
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
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Alis.Extension.Graphic.Sfml.Windows;
using Xunit;

namespace Alis.Extension.Graphic.Sfml.Test.Windows
{
    /// <summary>
    ///     Native-independent unit tests that exercise the full <see cref="Clipboard" /> implementation.
    /// </summary>
    public class ClipboardCoverageTests
    {
        /// <summary>
        ///     Tests that the getter decodes UTF-32 contents until the null terminator.
        /// </summary>
        [Fact]
        public void Contents_Get_DecodesNullTerminatedUtf32String()
        {
            IntPtr buffer = AllocateUtf32("Hello, Clipboard!");

            try
            {
                using (InstallClipboardStubs(() => buffer, _ => { }))
                {
                    Assert.Equal("Hello, Clipboard!", Clipboard.Contents);
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        ///     Tests that the getter returns an empty string when the clipboard contains only the terminator.
        /// </summary>
        [Fact]
        public void Contents_Get_EmptyClipboard_ReturnsEmptyString()
        {
            IntPtr buffer = AllocateUtf32(string.Empty);

            try
            {
                using (InstallClipboardStubs(() => buffer, _ => { }))
                {
                    Assert.Equal(string.Empty, Clipboard.Contents);
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        ///     Tests that the getter preserves unicode characters.
        /// </summary>
        [Fact]
        public void Contents_Get_UnicodeText_ReturnsSameText()
        {
            const string expected = "Hello! üñîçødé 中文 𝄞";
            IntPtr buffer = AllocateUtf32(expected);

            try
            {
                using (InstallClipboardStubs(() => buffer, _ => { }))
                {
                    Assert.Equal(expected, Clipboard.Contents);
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        ///     Tests that the setter encodes the value as null-terminated UTF-32.
        /// </summary>
        [Fact]
        public void Contents_Set_SendsNullTerminatedUtf32String()
        {
            const string expected = "Hello! üñîçødé 中文 𝄞";
            string captured = null;
            bool hasNullTerminator = false;
            int expectedByteLength = Encoding.UTF32.GetByteCount(expected);

            using (InstallClipboardStubs(
                       () => IntPtr.Zero,
                       ptr =>
                       {
                           captured = ReadUtf32(ptr);
                           hasNullTerminator = Marshal.ReadInt32(ptr, expectedByteLength) == 0;
                       }))
            {
                Clipboard.Contents = expected;
            }

            Assert.Equal(expected, captured);
            Assert.True(hasNullTerminator);
        }

        /// <summary>
        ///     Tests that the setter sends a single null terminator for an empty string.
        /// </summary>
        [Fact]
        public void Contents_Set_EmptyString_SendsOnlyNullTerminator()
        {
            string captured = null;
            bool hasNullTerminator = false;

            using (InstallClipboardStubs(
                       () => IntPtr.Zero,
                       ptr =>
                       {
                           captured = ReadUtf32(ptr);
                           hasNullTerminator = Marshal.ReadInt32(ptr, 0) == 0;
                       }))
            {
                Clipboard.Contents = string.Empty;
            }

            Assert.Equal(string.Empty, captured);
            Assert.True(hasNullTerminator);
        }

        /// <summary>
        ///     Tests that values set and read through the native delegates round trip.
        /// </summary>
        [Fact]
        public void Contents_SetThenGet_RoundTripsThroughNativeStubs()
        {
            const string expected = "alis-clipboard-roundtrip";
            IntPtr clipboardBuffer = AllocateUtf32("initial");

            try
            {
                using (InstallClipboardStubs(
                           () => clipboardBuffer,
                           ptr =>
                           {
                               string value = ReadUtf32(ptr);
                               IntPtr nextBuffer = AllocateUtf32(value);
                               Marshal.FreeHGlobal(clipboardBuffer);
                               clipboardBuffer = nextBuffer;
                           }))
                {
                    Clipboard.Contents = expected;
                    Assert.Equal(expected, Clipboard.Contents);
                }
            }
            finally
            {
                Marshal.FreeHGlobal(clipboardBuffer);
            }
        }

        /// <summary>
        ///     Tests that exceptions from the native setter propagate and the pinned handle is released.
        /// </summary>
        [Fact]
        public void Contents_Set_WhenNativeSetterThrows_PropagatesException()
        {
            bool setterCalled = false;

            using (InstallClipboardStubs(
                       () => IntPtr.Zero,
                       _ =>
                       {
                           setterCalled = true;
                           throw new InvalidOperationException("native setter failure");
                       }))
            {
                InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Clipboard.Contents = "value");
                Assert.Equal("native setter failure", exception.Message);
            }

            Assert.True(setterCalled);
        }

        /// <summary>
        ///     Allocates a native UTF-32 null-terminated copy of the supplied value.
        /// </summary>
        private static IntPtr AllocateUtf32(string value)
        {
            byte[] bytes = Encoding.UTF32.GetBytes(value + '\0');
            IntPtr pointer = Marshal.AllocHGlobal(bytes.Length);
            Marshal.Copy(bytes, 0, pointer, bytes.Length);
            return pointer;
        }

        /// <summary>
        ///     Reads a native UTF-32 null-terminated string.
        /// </summary>
        private static string ReadUtf32(IntPtr pointer)
        {
            int offset = 0;
            while (Marshal.ReadInt32(pointer, offset) != 0)
            {
                offset += 4;
            }

            byte[] bytes = new byte[offset];
            if (offset > 0)
            {
                Marshal.Copy(pointer, bytes, 0, offset);
            }

            return Encoding.UTF32.GetString(bytes);
        }

        /// <summary>
        ///     Replaces the clipboard native delegates with test stubs and restores them on dispose.
        /// </summary>
        private static StubScope InstallClipboardStubs(Func<IntPtr> get, Action<IntPtr> set)
        {
            FieldInfo getField = typeof(Clipboard).GetField("getUnicodeString", BindingFlags.Static | BindingFlags.NonPublic);
            FieldInfo setField = typeof(Clipboard).GetField("setUnicodeString", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(getField);
            Assert.NotNull(setField);

            object originalGet = getField.GetValue(null);
            object originalSet = setField.GetValue(null);
            getField.SetValue(null, get);
            setField.SetValue(null, set);

            return new StubScope(getField, originalGet, setField, originalSet);
        }

        /// <summary>
        ///     Restores the original clipboard delegates.
        /// </summary>
        private sealed class StubScope : IDisposable
        {
            /// <summary>
            ///     The get delegate field.
            /// </summary>
            private readonly FieldInfo getField;

            /// <summary>
            ///     The original get delegate.
            /// </summary>
            private readonly object originalGet;

            /// <summary>
            ///     The set delegate field.
            /// </summary>
            private readonly FieldInfo setField;

            /// <summary>
            ///     The original set delegate.
            /// </summary>
            private readonly object originalSet;

            /// <summary>
            ///     Initializes a new instance of the <see cref="StubScope" /> class.
            /// </summary>
            public StubScope(FieldInfo getField, object originalGet, FieldInfo setField, object originalSet)
            {
                this.getField = getField;
                this.originalGet = originalGet;
                this.setField = setField;
                this.originalSet = originalSet;
            }

            /// <summary>
            ///     Restores the original delegates.
            /// </summary>
            public void Dispose()
            {
                getField.SetValue(null, originalGet);
                setField.SetValue(null, originalSet);
            }
        }
    }
}
