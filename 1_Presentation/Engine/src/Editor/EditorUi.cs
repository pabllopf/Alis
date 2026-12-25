using System;
using System.Runtime.InteropServices;
using System.Text;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Shared immediate-mode helpers for editor windows.
    /// </summary>
    public static class EditorUi
    {
        /// <summary>
        ///     Native label used by ColorEdit4.
        /// </summary>
        public static readonly IntPtr ColorLabel = Marshal.StringToHGlobalAnsi("Color");

        /// <summary>
        ///     Draws a compact icon button with a tooltip.
        /// </summary>
        public static bool ToolbarButton(string icon, string tooltip, bool active = false, bool enabled = true)
        {
            if (!enabled)
            {
                ImGui.BeginDisabled();
            }

            if (active)
            {
                ImGui.PushStyleColor(ImGuiCol.Button, new Vector4F(0.18f, 0.48f, 0.72f, 1f));
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4F(0.22f, 0.56f, 0.82f, 1f));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4F(0.16f, 0.42f, 0.64f, 1f));
            }

            bool clicked = ImGui.Button(icon, new Vector2F(30f, 26f));

            if (active)
            {
                ImGui.PopStyleColor(3);
            }

            if (!string.IsNullOrEmpty(tooltip) && ImGui.IsItemHovered())
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(tooltip);
                ImGui.EndTooltip();
            }

            if (!enabled)
            {
                ImGui.EndDisabled();
            }

            return clicked;
        }

        /// <summary>
        ///     Draws a small separator between toolbar groups.
        /// </summary>
        public static void ToolbarSeparator()
        {
            ImGui.SameLine();
            ImGui.TextDisabled("|");
            ImGui.SameLine();
        }

        /// <summary>
        ///     Draws a color editor with alpha.
        /// </summary>
        public static bool ColorEdit(string label, ref Vector4F color)
        {
            _ = label;
            bool changed = ImGui.ColorEdit4(ColorLabel, ref color, ImGuiColorEditFlags.AlphaPreviewHalf | ImGuiColorEditFlags.NoInputs);
            return changed;
        }

        /// <summary>
        ///     Draws a section header.
        /// </summary>
        public static void Section(string title)
        {
            ImGui.Spacing();
            ImGui.TextDisabled(title);
            ImGui.Separator();
        }
    }

    /// <summary>
    ///     A reusable native UTF-8 input buffer for ImGui text fields.
    /// </summary>
    public sealed class UiTextBuffer : IDisposable
    {
        private readonly IntPtr _buffer;
        private readonly int _capacity;
        private bool _disposed;

        /// <summary>
        ///     Initializes a new instance of the <see cref="UiTextBuffer" /> class.
        /// </summary>
        public UiTextBuffer(int capacity = 256)
        {
            _capacity = Math.Max(16, capacity);
            _buffer = Marshal.AllocHGlobal(_capacity);
            Write(string.Empty);
        }

        /// <summary>
        ///     Gets the current text.
        /// </summary>
        public string Text => _disposed || _buffer == IntPtr.Zero ? string.Empty : Marshal.PtrToStringUTF8(_buffer) ?? string.Empty;

        /// <summary>
        ///     Writes a string into the buffer, truncating when needed.
        /// </summary>
        public void Write(string value)
        {
            if (_disposed || _buffer == IntPtr.Zero)
            {
                return;
            }

            string text = value ?? string.Empty;
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            int count = Math.Min(bytes.Length, _capacity - 1);
            Marshal.Copy(bytes, 0, _buffer, count);
            Marshal.WriteByte(_buffer, count, 0);
        }

        /// <summary>
        ///     Draws a text field backed by this buffer.
        /// </summary>
        public bool InputText(string label, uint maxLength = 256, ImGuiInputTextFlags flags = ImGuiInputTextFlags.None)
        {
            if (_disposed || _buffer == IntPtr.Zero)
            {
                return false;
            }

            uint size = Math.Min(maxLength, (uint) _capacity);
            return ImGui.InputText(label, _buffer, size, flags);
        }

        /// <summary>
        ///     Releases the native buffer.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_buffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(_buffer);
            }
        }

        /// <summary>
        ///     Finalizes the buffer.
        /// </summary>
        ~UiTextBuffer()
        {
            Dispose();
        }
    }
}
