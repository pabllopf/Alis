using System;
using System.Runtime.InteropServices;
using System.Text;
using Alis.App.Engine.Core;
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
                ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Selection);
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.WithAlpha(EditorTheme.Accent, 0.55f));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, EditorTheme.AccentPressed);
            }

            bool clicked = ImGui.Button(icon, new Vector2F(EditorTheme.ToolbarButtonWidth, EditorTheme.ToolbarButtonHeight));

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
        ///     Returns the press-feedback color used by scene toolbar buttons. Toggle/selection
        ///     buttons use the pressed accent tone while ordinary action buttons use the brighter
        ///     interaction accent so a mouse press is immediately visible.
        /// </summary>
        internal static Vector4F GetSceneToolbarPressedColor(bool active)
        {
            return active ? EditorTheme.AccentPressed : EditorTheme.Accent;
        }

        /// <summary>
        ///     Observes the current tool window bounds from inside its Begin/End block so the
        ///     sidebar buttons can follow the real dock position after a user drags/docks a window.
        /// </summary>
        internal static void ObserveToolWindowBounds(SpaceWork spaceWork, EditorToolWindowId id)
        {
            if (spaceWork?.ToolWindows == null)
            {
                return;
            }

            Vector2F pos = ImGui.GetWindowPos();
            Vector2F size = ImGui.GetWindowSize();
            bool docked = ImGui.IsWindowDocked();
            if (docked)
            {
                uint dockId = ImGui.GetWindowDockId();
                if (dockId != 0)
                {
                    spaceWork.ToolWindows.RegisterDock(id, dockId);
                }
            }

            spaceWork.ToolWindows.ObserveWindowBounds(id, pos, size, docked);
            if (ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows))
            {
                spaceWork.ToolWindows.SetFocusedWindow(id);
            }
        }

        /// <summary>
        ///     Draws a scene toolbar button. Idle buttons keep the active engine ImGui style
        ///     untouched; a hovered/pressed button changes to the accent pressed state, and
        ///     toggled-on buttons remain highlighted with the engine selection color.
        /// </summary>
        public static bool SceneToolbarButton(string icon, string tooltip, bool active = false, bool enabled = true)
        {
            if (!enabled)
            {
                ImGui.BeginDisabled();
            }

            if (active)
            {
                ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Selection);
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.WithAlpha(EditorTheme.Accent, 0.55f));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, GetSceneToolbarPressedColor(true));
            }
            else
            {
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, GetSceneToolbarPressedColor(false));
            }

            bool clicked = ImGui.Button(icon, new Vector2F(EditorTheme.ToolbarButtonWidth, EditorTheme.ToolbarButtonHeight));

            ImGui.PopStyleColor(active ? 3 : 1);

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
            ImGui.TextColored(EditorTheme.TextSecondary, title);
            ImGui.Separator();
        }

        /// <summary>
        ///     Measures text using the current ImGui font without the broken native CalcTextSize wrapper.
        /// </summary>
        public static Vector2F MeasureText(string text)
        {
            float fontSize = MathF.Max(8f, ImGui.GetFontSize());
            if (string.IsNullOrEmpty(text))
            {
                return new Vector2F(0f, fontSize);
            }

            ImFontPtr font = ImGui.GetFont();
            if (font.NativePtr == IntPtr.Zero)
            {
                return new Vector2F(text.Length * fontSize * 0.55f, fontSize);
            }

            float scale = font.FontSize > 0.001f ? fontSize / font.FontSize : 1f;
            float width = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                width += font.GetCharAdvance(text[i]) * scale;
            }

            return new Vector2F(width, fontSize);
        }

        /// <summary>
        ///     Truncates text with an ellipsis so it fits the supplied width.
        /// </summary>
        public static string Ellipsize(string text, float maxWidth)
        {
            if (string.IsNullOrEmpty(text) || MeasureText(text).X <= maxWidth)
            {
                return text ?? string.Empty;
            }

            const string ellipsis = "...";
            float ellipsisWidth = MeasureText(ellipsis).X;
            int length = text.Length;
            while (length > 0 && MeasureText(text.Substring(0, length)).X + ellipsisWidth > maxWidth)
            {
                length--;
                if (length > 0 && length < text.Length && char.IsHighSurrogate(text[length - 1]) &&
                    char.IsLowSurrogate(text[length]))
                {
                    length--;
                }
            }

            return length <= 0 ? ellipsis : text.Substring(0, length) + ellipsis;
        }

        /// <summary>
        ///     Draws text centered inside a rectangle using the current font.
        /// </summary>
        public static void DrawTextCentered(ImDrawListPtr drawList, string text, Vector2F min, Vector2F max, uint color)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            Vector2F size = MeasureText(text);
            Vector2F position = new Vector2F(min.X + ((max.X - min.X - size.X) * 0.5f), min.Y + ((max.Y - min.Y - size.Y) * 0.5f));
            drawList.AddText(position, color, text);
        }

        /// <summary>
        ///     Draws left-aligned single-line text clipped with an ellipsis.
        /// </summary>
        public static void DrawTextEllipsized(ImDrawListPtr drawList, string text, Vector2F position, float maxWidth, uint color)
        {
            if (string.IsNullOrEmpty(text) || maxWidth <= 2f)
            {
                return;
            }

            drawList.AddText(position, color, Ellipsize(text, maxWidth));
        }
    }

    /// <summary>
    ///     A reusable native UTF-8 input buffer for ImGui text fields.
    /// </summary>
    public sealed class UiTextBuffer : IDisposable
    {
        /// <summary>
        /// The buffer
        /// </summary>
        private readonly IntPtr _buffer;
        /// <summary>
        /// The capacity
        /// </summary>
        private readonly int _capacity;
        /// <summary>
        /// The disposed
        /// </summary>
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
            // Never cut in the middle of a multi-byte UTF-8 sequence when truncating.
            while (count > 0 && count < bytes.Length && (bytes[count] & 0xC0) == 0x80)
            {
                count--;
            }

            if (count > 0)
            {
                Marshal.Copy(bytes, 0, _buffer, count);
            }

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
