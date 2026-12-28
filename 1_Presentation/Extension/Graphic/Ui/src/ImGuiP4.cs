// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImGuiP4.cs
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

//  File:ImGuiP4.cs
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


using System;
using System.Runtime.InteropServices;
using System.Text;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Extension.Graphic.Ui
{
    /// <summary>
    ///     The im gui class
    /// </summary>
    public static partial class ImGui
    {
        /// <summary>
        ///     Tables the setup column using the specified label
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="flags">The flags</param>
        public static void TableSetupColumn(string label, ImGuiTableColumnFlags flags)
        {
            ImGuiNative.igTableSetupColumn(Encoding.UTF8.GetBytes(label), flags, 0.0f, 0);
        }

        /// <summary>
        ///     Tables the setup column using the specified label
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="flags">The flags</param>
        /// <param name="initWidthOrWeight">The init width or weight</param>
        public static void TableSetupColumn(string label, ImGuiTableColumnFlags flags, float initWidthOrWeight)
        {
            ImGuiNative.igTableSetupColumn(Encoding.UTF8.GetBytes(label), flags, initWidthOrWeight, 0);
        }

        /// <summary>
        ///     Tables the setup column using the specified label
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="flags">The flags</param>
        /// <param name="initWidthOrWeight">The init width or weight</param>
        /// <param name="userId">The user id</param>
        public static void TableSetupColumn(string label, ImGuiTableColumnFlags flags, float initWidthOrWeight, uint userId)
        {
            ImGuiNative.igTableSetupColumn(Encoding.UTF8.GetBytes(label), flags, initWidthOrWeight, userId);
        }

        /// <summary>
        ///     Tables the setup scroll freeze using the specified cols
        /// </summary>
        /// <param name="cols">The cols</param>
        /// <param name="rows">The rows</param>
        public static void TableSetupScrollFreeze(int cols, int rows)
        {
            ImGuiNative.igTableSetupScrollFreeze(cols, rows);
        }

        /// <summary>
        ///     Texts the fmt
        /// </summary>
        /// <param name="fmt">The fmt</param>
        public static void Text(string fmt)
        {
            ImGuiNative.igText(Encoding.UTF8.GetBytes(fmt));
        }

        /// <summary>
        ///     Texts the colored using the specified col
        /// </summary>
        /// <param name="col">The col</param>
        /// <param name="fmt">The fmt</param>
        public static void TextColored(Vector4F col, string fmt)
        {
            ImGuiNative.igTextColored(col, Encoding.UTF8.GetBytes(fmt));
        }

        /// <summary>
        ///     Texts the disabled using the specified fmt
        /// </summary>
        /// <param name="fmt">The fmt</param>
        public static void TextDisabled(string fmt)
        {
            ImGuiNative.igTextDisabled(Encoding.UTF8.GetBytes(fmt));
        }

        /// <summary>
        ///     Texts the unformatted using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        public static void TextUnformatted(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            byte[] nativeText = Encoding.UTF8.GetBytes(text + "\0");
            ImGuiNative.igTextUnformatted(nativeText, IntPtr.Zero);
        }

        /// <summary>
        ///     Texts the wrapped using the specified fmt
        /// </summary>
        /// <param name="fmt">The fmt</param>
        public static void TextWrapped(string fmt)
        {
            ImGuiNative.igTextWrapped(Encoding.UTF8.GetBytes(fmt));
        }

        /// <summary>
        ///     Describes whether tree node
        /// </summary>
        /// <param name="label">The label</param>
        /// <returns>The bool</returns>
        public static bool TreeNode(string label)
        {
            byte ret = ImGuiNative.igTreeNode_Str(Encoding.UTF8.GetBytes(label));
            return ret != 0;
        }

        /// <summary>
        ///     Describes whether tree node
        /// </summary>
        /// <param name="strId">The str id</param>
        /// <param name="fmt">The fmt</param>
        /// <returns>The bool</returns>
        public static bool TreeNode(string strId, string fmt)
        {
            byte ret = ImGuiNative.igTreeNode_StrStr(Encoding.UTF8.GetBytes(strId), Encoding.UTF8.GetBytes(fmt));
            return ret != 0;
        }

        /// <summary>
        ///     Describes whether tree node
        /// </summary>
        /// <param name="ptrId">The ptr id</param>
        /// <param name="fmt">The fmt</param>
        /// <returns>The bool</returns>
        public static bool TreeNode(IntPtr ptrId, string fmt)
        {
            byte ret = ImGuiNative.igTreeNode_Ptr(ptrId, Encoding.UTF8.GetBytes(fmt));
            return ret != 0;
        }

        /// <summary>
        ///     Describes whether tree node ex
        /// </summary>
        /// <param name="label">The label</param>
        /// <returns>The bool</returns>
        public static bool TreeNodeEx(string label)
        {
            byte ret = ImGuiNative.igTreeNodeEx_Str(Encoding.UTF8.GetBytes(label), 0);
            return ret != 0;
        }

        /// <summary>
        ///     Describes whether tree node ex
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="flags">The flags</param>
        /// <returns>The bool</returns>
        public static bool TreeNodeEx(string label, ImGuiTreeNodeFlags flags)
        {
            byte ret = ImGuiNative.igTreeNodeEx_Str(Encoding.UTF8.GetBytes(label), flags);
            return ret != 0;
        }

        /// <summary>
        ///     Describes whether tree node ex
        /// </summary>
        /// <param name="strId">The str id</param>
        /// <param name="flags">The flags</param>
        /// <param name="fmt">The fmt</param>
        /// <returns>The bool</returns>
        public static bool TreeNodeEx(string strId, ImGuiTreeNodeFlags flags, string fmt)
        {
            byte ret = ImGuiNative.igTreeNodeEx_StrStr(Encoding.UTF8.GetBytes(strId), flags, Encoding.UTF8.GetBytes(fmt));
            return ret != 0;
        }

        /// <summary>
        ///     Describes whether tree node ex
        /// </summary>
        /// <param name="ptrId">The ptr id</param>
        /// <param name="flags">The flags</param>
        /// <param name="fmt">The fmt</param>
        /// <returns>The bool</returns>
        public static bool TreeNodeEx(IntPtr ptrId, ImGuiTreeNodeFlags flags, string fmt)
        {
            byte ret = ImGuiNative.igTreeNodeEx_Ptr(ptrId, flags, Encoding.UTF8.GetBytes(fmt));
            return ret != 0;
        }

        /// <summary>
        ///     Trees the pop
        /// </summary>
        public static void TreePop()
        {
            ImGuiNative.igTreePop();
        }

        /// <summary>
        ///     Trees the push using the specified str id
        /// </summary>
        /// <param name="strId">The str id</param>
        public static void TreePush(string strId)
        {
            ImGuiNative.igTreePush_Str(Encoding.UTF8.GetBytes(strId));
        }

        /// <summary>
        ///     Trees the push using the specified ptr id
        /// </summary>
        /// <param name="ptrId">The ptr id</param>
        public static void TreePush(IntPtr ptrId)
        {
            IntPtr nativePtrId = ptrId;
            ImGuiNative.igTreePush_Ptr(nativePtrId);
        }

        /// <summary>
        ///     Unindents
        /// </summary>
        public static void Unindent()
        {
            float indentW = 0.0f;
            ImGuiNative.igUnindent(indentW);
        }

        /// <summary>
        ///     Unindents the indent w
        /// </summary>
        /// <param name="indentW">The indent</param>
        public static void Unindent(float indentW)
        {
            ImGuiNative.igUnindent(indentW);
        }

        /// <summary>
        ///     Updates the platform windows
        /// </summary>
        public static void UpdatePlatformWindows()
        {
            ImGuiNative.igUpdatePlatformWindows();
        }

        /// <summary>
        ///     Values the prefix
        /// </summary>
        /// <param name="prefix">The prefix</param>
        /// <param name="b">The </param>
        public static void Value(string prefix, bool b)
        {
            ImGuiNative.igValue_Bool(Encoding.UTF8.GetBytes(prefix), b);
        }

        /// <summary>
        ///     Values the prefix
        /// </summary>
        /// <param name="prefix">The prefix</param>
        /// <param name="v">The </param>
        public static void Value(string prefix, int v)
        {
            ImGuiNative.igValue_Int(Encoding.UTF8.GetBytes(prefix), v);
        }

        /// <summary>
        ///     Values the prefix
        /// </summary>
        /// <param name="prefix">The prefix</param>
        /// <param name="v">The </param>
        public static void Value(string prefix, uint v)
        {
            ImGuiNative.igValue_Uint(Encoding.UTF8.GetBytes(prefix), v);
        }

        /// <summary>
        ///     Values the prefix
        /// </summary>
        /// <param name="prefix">The prefix</param>
        /// <param name="v">The </param>
        public static void Value(string prefix, float v)
        {
            ImGuiNative.igValue_Float(Encoding.UTF8.GetBytes(prefix), v, null);
        }

        /// <summary>
        ///     Values the prefix
        /// </summary>
        /// <param name="prefix">The prefix</param>
        /// <param name="v">The </param>
        /// <param name="floatFormat">The float format</param>
        public static void Value(string prefix, float v, string floatFormat)
        {
            ImGuiNative.igValue_Float(Encoding.UTF8.GetBytes(prefix), v, Encoding.UTF8.GetBytes(floatFormat));
        }

        /// <summary>
        ///     Describes whether v slider float
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="size">The size</param>
        /// <param name="v">The </param>
        /// <param name="vMin">The min</param>
        /// <param name="vMax">The max</param>
        /// <returns>The bool</returns>
        public static bool VSliderFloat(string label, Vector2F size, ref float v, float vMin, float vMax)
        {
            byte ret = ImGuiNative.igVSliderFloat(Encoding.UTF8.GetBytes(label), size, ref v, vMin, vMax, null, 0);
            return ret != 0;
        }

        /// <summary>
        ///     Describes whether v slider float
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="size">The size</param>
        /// <param name="v">The </param>
        /// <param name="vMin">The min</param>
        /// <param name="vMax">The max</param>
        /// <param name="format">The format</param>
        /// <returns>The bool</returns>
        public static bool VSliderFloat(string label, Vector2F size, ref float v, float vMin, float vMax, string format)
        {
            byte ret = ImGuiNative.igVSliderFloat(Encoding.UTF8.GetBytes(label), size, ref v, vMin, vMax, Encoding.UTF8.GetBytes(format), 0);

            return ret != 0;
        }

        /// <summary>
        ///     Describes whether v slider float
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="size">The size</param>
        /// <param name="v">The </param>
        /// <param name="vMin">The min</param>
        /// <param name="vMax">The max</param>
        /// <param name="format">The format</param>
        /// <param name="flags">The flags</param>
        /// <returns>The bool</returns>
        public static bool VSliderFloat(string label, Vector2F size, ref float v, float vMin, float vMax, string format, ImGuiSliderFlags flags)
        {
            byte ret = ImGuiNative.igVSliderFloat(Encoding.UTF8.GetBytes(label), size, ref v, vMin, vMax, Encoding.UTF8.GetBytes(format), flags);

            return ret != 0;
        }

        /// <summary>
        ///     Describes whether v slider int
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="size">The size</param>
        /// <param name="v">The </param>
        /// <param name="vMin">The min</param>
        /// <param name="vMax">The max</param>
        /// <returns>The bool</returns>
        public static bool VSliderInt(string label, Vector2F size, ref int v, int vMin, int vMax)
        {
            byte ret = ImGuiNative.igVSliderInt(Encoding.UTF8.GetBytes(label), size, ref v, vMin, vMax, null, 0);

            return ret != 0;
        }

        /// <summary>
        ///     Describes whether v slider int
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="size">The size</param>
        /// <param name="v">The </param>
        /// <param name="vMin">The min</param>
        /// <param name="vMax">The max</param>
        /// <param name="format">The format</param>
        /// <returns>The bool</returns>
        public static bool VSliderInt(string label, Vector2F size, ref int v, int vMin, int vMax, string format)
        {
            byte ret = ImGuiNative.igVSliderInt(Encoding.UTF8.GetBytes(label), size, ref v, vMin, vMax, Encoding.UTF8.GetBytes(format), 0);
            return ret != 0;
        }

        /// <summary>
        ///     Describes whether v slider int
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="size">The size</param>
        /// <param name="v">The </param>
        /// <param name="vMin">The min</param>
        /// <param name="vMax">The max</param>
        /// <param name="format">The format</param>
        /// <param name="flags">The flags</param>
        /// <returns>The bool</returns>
        public static bool VSliderInt(string label, Vector2F size, ref int v, int vMin, int vMax, string format, ImGuiSliderFlags flags)
        {
            byte ret = ImGuiNative.igVSliderInt(Encoding.UTF8.GetBytes(label), size, ref v, vMin, vMax, Encoding.UTF8.GetBytes(format), flags);
            return ret != 0;
        }

        /// <summary>
        ///     Describes whether v slider scalar
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="size">The size</param>
        /// <param name="dataType">The data type</param>
        /// <param name="pData">The data</param>
        /// <param name="pMin">The min</param>
        /// <param name="pMax">The max</param>
        /// <returns>The bool</returns>
        public static bool VSliderScalar(string label, Vector2F size, ImGuiDataType dataType, IntPtr pData, IntPtr pMin, IntPtr pMax)
        {
            byte ret = ImGuiNative.igVSliderScalar(Encoding.UTF8.GetBytes(label), size, dataType, pData, pMin, pMax, null, 0);
            return ret != 0;
        }

        /// <summary>
        ///     Describes whether v slider scalar
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="size">The size</param>
        /// <param name="dataType">The data type</param>
        /// <param name="pData">The data</param>
        /// <param name="pMin">The min</param>
        /// <param name="pMax">The max</param>
        /// <param name="format">The format</param>
        /// <returns>The bool</returns>
        public static bool VSliderScalar(string label, Vector2F size, ImGuiDataType dataType, IntPtr pData, IntPtr pMin, IntPtr pMax, string format)
        {
            byte ret = ImGuiNative.igVSliderScalar(Encoding.UTF8.GetBytes(label), size, dataType, pData, pMin, pMax, Encoding.UTF8.GetBytes(format), 0);
            return ret != 0;
        }

        /// <summary>
        ///     Describes whether v slider scalar
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="size">The size</param>
        /// <param name="dataType">The data type</param>
        /// <param name="pData">The data</param>
        /// <param name="pMin">The min</param>
        /// <param name="pMax">The max</param>
        /// <param name="format">The format</param>
        /// <param name="flags">The flags</param>
        /// <returns>The bool</returns>
        public static bool VSliderScalar(string label, Vector2F size, ImGuiDataType dataType, IntPtr pData, IntPtr pMin, IntPtr pMax, string format, ImGuiSliderFlags flags)
        {
            byte ret = ImGuiNative.igVSliderScalar(Encoding.UTF8.GetBytes(label), size, dataType, pData, pMin, pMax, Encoding.UTF8.GetBytes(format), flags);
            return ret != 0;
        }

        /// <summary>
        ///     Converts a managed string into a null-terminated UTF-8 byte array.
        /// </summary>
        /// <param name="text">The text to encode.</param>
        /// <returns>The encoded bytes with a trailing zero.</returns>
        private static byte[] ToNullTerminatedUtf8(string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            byte[] terminated = new byte[bytes.Length + 1];
            Buffer.BlockCopy(bytes, 0, terminated, 0, bytes.Length);
            return terminated;
        }

        /// <summary>
        ///     Allocates a native UTF-8 buffer initialized with the supplied text.
        /// </summary>
        /// <param name="text">Initial buffer contents.</param>
        /// <param name="bufferSize">Requested capacity in bytes.</param>
        /// <param name="capacity">Actual allocated capacity.</param>
        /// <returns>The unmanaged buffer pointer.</returns>
        private static IntPtr AllocateTextBuffer(string text, uint bufferSize, out int capacity)
        {
            capacity = (int)Math.Max(2u, Math.Min(bufferSize, (uint)int.MaxValue));
            IntPtr buffer = Marshal.AllocHGlobal(capacity);
            Marshal.Copy(new byte[capacity], 0, buffer, capacity);
            WriteNullTerminatedUtf8(buffer, capacity, text);
            return buffer;
        }

        /// <summary>
        ///     Writes a managed string into a fixed-size native UTF-8 buffer.
        /// </summary>
        /// <param name="buffer">Destination native buffer.</param>
        /// <param name="capacity">Destination capacity in bytes.</param>
        /// <param name="text">Text to write.</param>
        private static void WriteNullTerminatedUtf8(IntPtr buffer, int capacity, string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text ?? string.Empty);
            int count = Math.Min(bytes.Length, Math.Max(capacity - 1, 0));
            if (count > 0)
            {
                Marshal.Copy(bytes, 0, buffer, count);
            }

            Marshal.WriteByte(buffer, count, 0);
        }

        /// <summary>
        ///     Describes whether input text
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="buf">The buf</param>
        /// <param name="bufSize">The buf size</param>
        /// <returns>The bool</returns>
        public static bool InputText(
            string label,
            byte[] buf,
            uint bufSize)
            => InputText(label, buf, bufSize, 0, null, IntPtr.Zero);

        /// <summary>
        ///     Describes whether input text
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="buf">The buf</param>
        /// <param name="bufSize">The buf size</param>
        /// <param name="flags">The flags</param>
        /// <returns>The bool</returns>
        public static bool InputText(
            string label,
            byte[] buf,
            uint bufSize,
            ImGuiInputTextFlags flags)
            => InputText(label, buf, bufSize, flags, null, IntPtr.Zero);

        /// <summary>
        ///     Describes whether input text
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="buf">The buf</param>
        /// <param name="bufSize">The buf size</param>
        /// <param name="flags">The flags</param>
        /// <param name="callback">The callback</param>
        /// <returns>The bool</returns>
        public static bool InputText(
            string label,
            byte[] buf,
            uint bufSize,
            ImGuiInputTextFlags flags,
            ImGuiInputTextCallback callback)
            => InputText(label, buf, bufSize, flags, callback, IntPtr.Zero);

        /// <summary>
        ///     Describes whether input text
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="buf">The buf</param>
        /// <param name="bufSize">The buf size</param>
        /// <param name="flags">The flags</param>
        /// <param name="callback">The callback</param>
        /// <param name="userData">The user data</param>
        /// <returns>The ret</returns>
        public static bool InputText(
            string label,
            byte[] buf,
            uint bufSize,
            ImGuiInputTextFlags flags,
            ImGuiInputTextCallback callback,
            IntPtr userData)
        {
            if (label == null)
            {
                throw new ArgumentNullException(nameof(label));
            }

            int length = buf == null ? 2 : Math.Max(2, buf.Length);
            int capacity = Math.Max(2, Math.Min(length, (int)Math.Min(bufSize, (uint)int.MaxValue)));
            IntPtr buffer = Marshal.AllocHGlobal(capacity);
            try
            {
                Marshal.Copy(new byte[capacity], 0, buffer, capacity);
                if (buf != null && buf.Length > 0)
                {
                    Marshal.Copy(buf, 0, buffer, Math.Min(buf.Length, capacity));
                }

                bool ret = ImGuiNative.igInputText(
                    ToNullTerminatedUtf8(label),
                    buffer,
                    (uint)capacity,
                    flags,
                    callback,
                    userData) != 0;

                if (buf != null && buf.Length > 0)
                {
                    Marshal.Copy(buffer, buf, 0, Math.Min(buf.Length, capacity));
                }

                return ret;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        ///     Describes whether input text
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="input">The input</param>
        /// <param name="maxLength">The max length</param>
        /// <returns>The bool</returns>
        public static bool InputText(
            string label,
            ref string input,
            uint maxLength) => InputText(label, ref input, maxLength, 0, null, IntPtr.Zero);

        /// <summary>
        ///     Describes whether input text
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="input">The input</param>
        /// <param name="maxLength">The max length</param>
        /// <param name="flags">The flags</param>
        /// <returns>The bool</returns>
        public static bool InputText(
            string label,
            ref string input,
            uint maxLength,
            ImGuiInputTextFlags flags) => InputText(label, ref input, maxLength, flags, null, IntPtr.Zero);

        /// <summary>
        ///     Describes whether input text
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="input">The input</param>
        /// <param name="maxLength">The max length</param>
        /// <param name="flags">The flags</param>
        /// <param name="callback">The callback</param>
        /// <returns>The bool</returns>
        public static bool InputText(
            string label,
            ref string input,
            uint maxLength,
            ImGuiInputTextFlags flags,
            ImGuiInputTextCallback callback) => InputText(label, ref input, maxLength, flags, callback, IntPtr.Zero);

        /// <summary>
        ///     Determines whether the input text.
        /// </summary>
        /// <param name="label">The label.</param>
        /// <param name="input">The input.</param>
        /// <param name="maxLength">The maximum length.</param>
        /// <param name="flag">The flags.</param>
        /// <param name="callback">The callback.</param>
        /// <param name="userData">The user data.</param>
        /// <returns><c>true</c> if the input text; otherwise, <c>false</c>.</returns>
        public static bool InputText(
            string label,
            ref string input,
            uint maxLength,
            ImGuiInputTextFlags flag,
            ImGuiInputTextCallback callback,
            IntPtr userData)
        {
            if (label == null)
            {
                throw new ArgumentNullException(nameof(label));
            }

            uint requestedSize = Math.Max(maxLength, 1u);
            IntPtr buffer = AllocateTextBuffer(input, requestedSize, out int capacity);
            try
            {
                bool result = ImGuiNative.igInputText(
                    ToNullTerminatedUtf8(label),
                    buffer,
                    (uint)capacity,
                    flag,
                    callback,
                    userData) != 0;
                input = NativePointerReader.ReadNullTerminatedUtf8(buffer);
                return result;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }


        /// <summary>
        ///     Describes whether input text multiline
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="input">The input</param>
        /// <param name="maxLength">The max length</param>
        /// <param name="size">The size</param>
        /// <returns>The bool</returns>
        public static bool InputTextMultiline(
            string label,
            ref string input,
            uint maxLength,
            Vector2F size) => InputTextMultiline(label, ref input, maxLength, size, 0, null, IntPtr.Zero);

        /// <summary>
        ///     Describes whether input text multiline
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="input">The input</param>
        /// <param name="maxLength">The max length</param>
        /// <param name="size">The size</param>
        /// <param name="flags">The flags</param>
        /// <returns>The bool</returns>
        public static bool InputTextMultiline(
            string label,
            ref string input,
            uint maxLength,
            Vector2F size,
            ImGuiInputTextFlags flags) => InputTextMultiline(label, ref input, maxLength, size, flags, null, IntPtr.Zero);

        /// <summary>
        ///     Describes whether input text multiline
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="input">The input</param>
        /// <param name="maxLength">The max length</param>
        /// <param name="size">The size</param>
        /// <param name="flags">The flags</param>
        /// <param name="callback">The callback</param>
        /// <returns>The bool</returns>
        public static bool InputTextMultiline(
            string label,
            ref string input,
            uint maxLength,
            Vector2F size,
            ImGuiInputTextFlags flags,
            ImGuiInputTextCallback callback) => InputTextMultiline(label, ref input, maxLength, size, flags, callback, IntPtr.Zero);

        /// <summary>
        ///     Determines whether the input text is multiline.
        /// </summary>
        /// <param name="label">The label.</param>
        /// <param name="input">The input.</param>
        /// <param name="maxLength">The maximum length.</param>
        /// <param name="size">The size.</param>
        /// <param name="flag">The flags.</param>
        /// <param name="callback">The callback.</param>
        /// <param name="userData">The user data.</param>
        /// <returns><c>true</c> if the input text is multiline; otherwise, <c>false</c>.</returns>
        public static bool InputTextMultiline(
            string label,
            ref string input,
            uint maxLength,
            Vector2F size,
            ImGuiInputTextFlags flag,
            ImGuiInputTextCallback callback,
            IntPtr userData)
        {
            if (label == null)
            {
                throw new ArgumentNullException(nameof(label));
            }

            uint requestedSize = Math.Max(maxLength, 1u);
            IntPtr buffer = AllocateTextBuffer(input, requestedSize, out int capacity);
            try
            {
                bool result = ImGuiNative.igInputTextMultiline(
                    ToNullTerminatedUtf8(label),
                    buffer,
                    (uint)capacity,
                    size,
                    flag,
                    callback,
                    userData) != 0;
                input = NativePointerReader.ReadNullTerminatedUtf8(buffer);
                return result;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }


        /// <summary>
        ///     Draws a text field with a hint and persists edits into the supplied string.
        /// </summary>
        public static bool InputTextWithHint(
            string label,
            string hint,
            ref string input,
            uint maxLength) => InputTextWithHint(label, hint, ref input, maxLength, 0, null, IntPtr.Zero);

        /// <summary>
        ///     Draws a text field with a hint and persists edits into the supplied string.
        /// </summary>
        public static bool InputTextWithHint(
            string label,
            string hint,
            ref string input,
            uint maxLength,
            ImGuiInputTextFlags flags) => InputTextWithHint(label, hint, ref input, maxLength, flags, null, IntPtr.Zero);

        /// <summary>
        ///     Draws a text field with a hint and persists edits into the supplied string.
        /// </summary>
        public static bool InputTextWithHint(
            string label,
            string hint,
            ref string input,
            uint maxLength,
            ImGuiInputTextFlags flags,
            ImGuiInputTextCallback callback) => InputTextWithHint(label, hint, ref input, maxLength, flags, callback, IntPtr.Zero);

        /// <summary>
        ///     Draws a text field with a hint and persists edits into the supplied string.
        /// </summary>
        public static bool InputTextWithHint(
            string label,
            string hint,
            ref string input,
            uint maxLength,
            ImGuiInputTextFlags flag,
            ImGuiInputTextCallback callback,
            IntPtr userData)
        {
            if (label == null)
            {
                throw new ArgumentNullException(nameof(label));
            }

            if (hint == null)
            {
                throw new ArgumentNullException(nameof(hint));
            }

            uint requestedSize = Math.Max(maxLength, 1u);
            IntPtr buffer = AllocateTextBuffer(input, requestedSize, out int capacity);
            try
            {
                bool result = ImGuiNative.igInputTextWithHint(
                    ToNullTerminatedUtf8(label),
                    ToNullTerminatedUtf8(hint),
                    buffer,
                    (uint) capacity,
                    flag,
                    callback,
                    userData) != 0;
                input = NativePointerReader.ReadNullTerminatedUtf8(buffer);
                return result;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        ///     Describes whether input text with hint
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="hint">The hint</param>
        /// <param name="input">The input</param>
        /// <param name="maxLength">The max length</param>
        /// <returns>The bool</returns>
        public static bool InputTextWithHint(
            string label,
            string hint,
            string input,
            uint maxLength) => InputTextWithHint(label, hint, input, maxLength, 0, null, IntPtr.Zero);

        /// <summary>
        ///     Describes whether input text with hint
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="hint">The hint</param>
        /// <param name="input">The input</param>
        /// <param name="maxLength">The max length</param>
        /// <param name="flags">The flags</param>
        /// <returns>The bool</returns>
        public static bool InputTextWithHint(
            string label,
            string hint,
            string input,
            uint maxLength,
            ImGuiInputTextFlags flags) => InputTextWithHint(label, hint, input, maxLength, flags, null, IntPtr.Zero);

        /// <summary>
        ///     Describes whether input text with hint
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="hint">The hint</param>
        /// <param name="input">The input</param>
        /// <param name="maxLength">The max length</param>
        /// <param name="flags">The flags</param>
        /// <param name="callback">The callback</param>
        /// <returns>The bool</returns>
        public static bool InputTextWithHint(
            string label,
            string hint,
            string input,
            uint maxLength,
            ImGuiInputTextFlags flags,
            ImGuiInputTextCallback callback) => InputTextWithHint(label, hint, input, maxLength, flags, callback, IntPtr.Zero);

        /// <summary>
        ///     Describes whether input text with hint
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="hint">The hint</param>
        /// <param name="input">The input</param>
        /// <param name="maxLength">The max length</param>
        /// <param name="flag">The flags</param>
        /// <param name="callback">The callback</param>
        /// <param name="userData">The user data</param>
        /// <returns>The bool</returns>
        public static bool InputTextWithHint(
            string label,
            string hint,
            string input,
            uint maxLength,
            ImGuiInputTextFlags flag,
            ImGuiInputTextCallback callback,
            IntPtr userData)
        {
            if (label == null)
            {
                throw new ArgumentNullException(nameof(label));
            }

            if (hint == null)
            {
                throw new ArgumentNullException(nameof(hint));
            }

            uint requestedSize = Math.Max(maxLength, 1u);
            IntPtr buffer = AllocateTextBuffer(input, requestedSize, out int capacity);
            try
            {
                bool result = ImGuiNative.igInputTextWithHint(
                    ToNullTerminatedUtf8(label),
                    ToNullTerminatedUtf8(hint),
                    buffer,
                    (uint)capacity,
                    flag,
                    callback,
                    userData) != 0;
                input = NativePointerReader.ReadNullTerminatedUtf8(buffer);
                return result;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        ///     Calcs the text size using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The vector</returns>
        public static Vector2F CalcTextSize(string text)
            => CalcTextSizeImpl(text);

        /// <summary>
        ///     Calcs the text size using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="start">The start</param>
        /// <returns>The vector</returns>
        public static Vector2F CalcTextSize(string text, int start)
            => CalcTextSizeImpl(text);

        /// <summary>
        ///     Calcs the text size using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="wrapWidth">The wrap width</param>
        /// <returns>The vector</returns>
        public static Vector2F CalcTextSize(string text, float wrapWidth)
            => CalcTextSizeImpl(text, wrapWidth: wrapWidth);

        /// <summary>
        ///     Calcs the text size using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="hideTextAfterDoubleHash">The hide text after double hash</param>
        /// <returns>The vector</returns>
        public static Vector2F CalcTextSize(string text, bool hideTextAfterDoubleHash)
            => CalcTextSizeImpl(text, hideTextAfterDoubleHash);

        /// <summary>
        ///     Calcs the text size using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="start">The start</param>
        /// <param name="length">The length</param>
        /// <returns>The vector</returns>
        public static Vector2F CalcTextSize(string text, int start, int length)
            => CalcTextSizeImpl(text);

        /// <summary>
        ///     Calcs the text size using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="start">The start</param>
        /// <param name="hideTextAfterDoubleHash">The hide text after double hash</param>
        /// <returns>The vector</returns>
        public static Vector2F CalcTextSize(string text, int start, bool hideTextAfterDoubleHash)
            => CalcTextSizeImpl(text, hideTextAfterDoubleHash);

        /// <summary>
        ///     Calcs the text size using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="start">The start</param>
        /// <param name="wrapWidth">The wrap width</param>
        /// <returns>The vector</returns>
        public static Vector2F CalcTextSize(string text, int start, float wrapWidth)
            => CalcTextSizeImpl(text, wrapWidth: wrapWidth);

        /// <summary>
        ///     Calcs the text size using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="hideTextAfterDoubleHash">The hide text after double hash</param>
        /// <param name="wrapWidth">The wrap width</param>
        /// <returns>The vector</returns>
        public static Vector2F CalcTextSize(string text, bool hideTextAfterDoubleHash, float wrapWidth)
            => CalcTextSizeImpl(text, hideTextAfterDoubleHash, wrapWidth);

        /// <summary>
        ///     Calcs the text size using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="start">The start</param>
        /// <param name="length">The length</param>
        /// <param name="hideTextAfterDoubleHash">The hide text after double hash</param>
        /// <returns>The vector</returns>
        public static Vector2F CalcTextSize(string text, int start, int length, bool hideTextAfterDoubleHash)
            => CalcTextSizeImpl(text, hideTextAfterDoubleHash);

        /// <summary>
        ///     Calcs the text size using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="start">The start</param>
        /// <param name="length">The length</param>
        /// <param name="wrapWidth">The wrap width</param>
        /// <returns>The vector</returns>
        public static Vector2F CalcTextSize(string text, int start, int length, float wrapWidth)
            => CalcTextSizeImpl(text, wrapWidth: wrapWidth);

        /// <summary>
        ///     Calcs the text size using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="start">The start</param>
        /// <param name="length">The length</param>
        /// <param name="hideTextAfterDoubleHash">The hide text after double hash</param>
        /// <param name="wrapWidth">The wrap width</param>
        /// <returns>The vector</returns>
        public static Vector2F CalcTextSize(string text, int start, int length, bool hideTextAfterDoubleHash, float wrapWidth)
            => CalcTextSizeImpl(text, hideTextAfterDoubleHash, wrapWidth);

        /// <summary>
        ///     Calcs the text size impl using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="hideTextAfterDoubleHash">The hide text after double hash</param>
        /// <param name="wrapWidth">The wrap width</param>
        /// <returns>The ret</returns>
        private static Vector2F CalcTextSizeImpl(
            string text,
            bool hideTextAfterDoubleHash = false,
            float wrapWidth = -1.0f)
        {
            ImGuiNative.igCalcTextSize(out Vector2F ret, Encoding.UTF8.GetBytes(text), (byte) text.Length, hideTextAfterDoubleHash, wrapWidth);
            return ret;
        }

        /// <summary>
        ///     Describes whether input text
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="buf">The buf</param>
        /// <param name="bufSize">The buf size</param>
        /// <returns>The bool</returns>
        public static bool InputText(
            string label,
            IntPtr buf,
            uint bufSize)
            => InputText(label, buf, bufSize, 0, null, IntPtr.Zero);

        /// <summary>
        ///     Describes whether input text
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="buf">The buf</param>
        /// <param name="bufSize">The buf size</param>
        /// <param name="flags">The flags</param>
        /// <returns>The bool</returns>
        public static bool InputText(
            string label,
            IntPtr buf,
            uint bufSize,
            ImGuiInputTextFlags flags)
            => InputText(label, buf, bufSize, flags, null, IntPtr.Zero);

        /// <summary>
        ///     Describes whether input text
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="buf">The buf</param>
        /// <param name="bufSize">The buf size</param>
        /// <param name="flags">The flags</param>
        /// <param name="callback">The callback</param>
        /// <returns>The bool</returns>
        public static bool InputText(
            string label,
            IntPtr buf,
            uint bufSize,
            ImGuiInputTextFlags flags,
            ImGuiInputTextCallback callback)
            => InputText(label, buf, bufSize, flags, callback, IntPtr.Zero);

        /// <summary>
        ///     Describes whether input text
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="buf">The buf</param>
        /// <param name="bufSize">The buf size</param>
        /// <param name="flags">The flags</param>
        /// <param name="callback">The callback</param>
        /// <param name="userData">The user data</param>
        /// <returns>The ret</returns>
        public static bool InputText(
            string label,
            IntPtr buf,
            uint bufSize,
            ImGuiInputTextFlags flags,
            ImGuiInputTextCallback callback,
            IntPtr userData)
        {
            if (label == null)
            {
                throw new ArgumentNullException(nameof(label));
            }

            bool ret = ImGuiNative.igInputText(
                ToNullTerminatedUtf8(label),
                buf,
                bufSize,
                flags,
                callback,
                userData) != 0;

            return ret;
        }

        /// <summary>
        ///     Describes whether begin
        /// </summary>
        /// <param name="name">The name</param>
        /// <param name="flags">The flags</param>
        /// <returns>The bool</returns>
        public static bool Begin(string name, ImGuiWindowFlags flags)
        {
            bool isOpen = true;
            byte ret = ImGuiNative.igBegin(Encoding.UTF8.GetBytes(name), ref isOpen, flags);
            return ret != 0;
        }
    }
}