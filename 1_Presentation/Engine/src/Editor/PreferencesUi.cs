using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Shared modern preferences/settings layout primitives inspired by desktop Unity
    ///     Preferences and Rider Settings: a dark category sidebar, searchable navigation,
    ///     large page headings, two-column property rows and compact toggle switches.
    /// </summary>
    public static class PreferencesUi
    {
        /// <summary>Returns the responsive category sidebar width for the available content width.</summary>
        public static float SidebarWidth(float availableWidth)
        {
            return Math.Clamp(availableWidth * 0.24f, 190f, 290f);
        }

        /// <summary>Starts the dark vertical category sidebar.</summary>
        public static void BeginSidebar(string id, Vector2F size)
        {
            ImGui.PushStyleColor(ImGuiCol.ChildBg, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.Border);
            ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 0f);
            ImGui.PushStyleVar(ImGuiStyleVar.ChildBorderSize, 1f);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(10f, 10f));
            ImGui.BeginChild(id, size, true, ImGuiWindowFlags.None);
        }

        /// <summary>Closes the category sidebar started with <see cref="BeginSidebar" />.</summary>
        public static void EndSidebar()
        {
            ImGui.EndChild();
            ImGui.PopStyleVar(3);
            ImGui.PopStyleColor(2);
        }

        /// <summary>Starts the scrollable main settings content area.</summary>
        public static void BeginContent(string id, Vector2F size)
        {
            ImGui.PushStyleColor(ImGuiCol.ChildBg, EditorTheme.Panel);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(18f, 10f));
            ImGui.BeginChild(id, size, false, ImGuiWindowFlags.None);
        }

        /// <summary>Closes the main settings content area.</summary>
        public static void EndContent()
        {
            ImGui.EndChild();
            ImGui.PopStyleVar();
            ImGui.PopStyleColor();
        }

        /// <summary>Draws a styled search input that filters the settings navigation.</summary>
        public static bool SearchBox(string id, ref string query, string hint)
        {
            ImGui.PushStyleColor(ImGuiCol.FrameBg, EditorTheme.PanelAlt);
            ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, EditorTheme.SurfaceHover);
            ImGui.PushStyleColor(ImGuiCol.FrameBgActive, EditorTheme.SurfacePressed);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.BorderStrong);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 6f);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1f);
            ImGui.SetNextItemWidth(-1f);
            bool changed = ImGui.InputTextWithHint("##" + id, hint ?? string.Empty, ref query, 128);
            ImGui.PopStyleVar(2);
            ImGui.PopStyleColor(4);
            return changed;
        }

        /// <summary>Draws a selectable category row in the preferences sidebar.</summary>
        public static bool CategoryItem(string id, string icon, string label, bool selected, float width,
            float height = 32f)
        {
            Vector2F start = ImGui.GetCursorScreenPos();
            bool clicked = ImGui.InvisibleButton("##PrefCategory_" + id, new Vector2F(width, height));
            bool hovered = ImGui.IsItemHovered();
            Vector2F end = new Vector2F(start.X + width, start.Y + height);
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();

            if (selected)
            {
                drawList.AddRectFilled(start, end, ImGui.GetColorU32(EditorTheme.Selection), 5f);
                drawList.AddRect(start, end,
                    ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.SelectionBorder, 0.55f)), 5f);
                drawList.AddRectFilled(new Vector2F(start.X + 1f, start.Y + 6f),
                    new Vector2F(start.X + 4f, end.Y - 6f), ImGui.GetColorU32(EditorTheme.AccentHover), 2f);
            }
            else if (hovered)
            {
                drawList.AddRectFilled(start, end, ImGui.GetColorU32(EditorTheme.SurfaceHover), 5f);
            }

            uint textColor = ImGui.GetColorU32(selected ? EditorTheme.TextPrimary : EditorTheme.TextSecondary);
            Vector2F iconMin = new Vector2F(start.X + 10f, start.Y + ((height - 16f) * 0.5f));
            EditorUi.DrawTextCentered(drawList, icon ?? string.Empty, iconMin,
                new Vector2F(iconMin.X + 16f, iconMin.Y + 16f),
                ImGui.GetColorU32(selected ? EditorTheme.AccentHover : EditorTheme.TextMuted));
            float labelX = start.X + 32f;
            float labelWidth = MathF.Max(20f, end.X - labelX - 8f);
            float textY = start.Y + ((height - ImGui.GetFontSize()) * 0.5f);
            EditorUi.DrawTextEllipsized(drawList, label ?? string.Empty, new Vector2F(labelX, textY), labelWidth,
                textColor);
            if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }

            return clicked;
        }

        /// <summary>Returns whether a search query matches the supplied category or keyword text.</summary>
        public static bool Matches(string query, string text, string keywords = null)
        {
            string trimmed = (query ?? string.Empty).Trim();
            if (trimmed.Length == 0)
            {
                return true;
            }

            if (!string.IsNullOrEmpty(text) && text.IndexOf(trimmed, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            return !string.IsNullOrEmpty(keywords) &&
                   keywords.IndexOf(trimmed, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Draws the large page heading at the top of the settings content pane.</summary>
        public static void PageTitle(SpaceWork spaceWork, string icon, string title)
        {
            ImGui.Dummy(new Vector2F(0f, 2f));
            Vector2F start = ImGui.GetCursorScreenPos();
            bool pushed = false;
            if (spaceWork != null && spaceWork.FontLoaded30Bold.NativePtr != IntPtr.Zero)
            {
                ImGui.PushFont(spaceWork.FontLoaded30Bold);
                pushed = true;
            }

            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(EditorTheme.AccentHover, icon ?? string.Empty);
            ImGui.SameLine(0f, 10f);
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextPrimary);
            ImGui.TextUnformatted(title ?? string.Empty);
            ImGui.PopStyleColor();
            if (pushed)
            {
                ImGui.PopFont();
            }

            ImGui.Dummy(new Vector2F(0f, 2f));
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            float lineY = ImGui.GetCursorScreenPos().Y;
            drawList.AddLine(new Vector2F(start.X, lineY), new Vector2F(start.X + ImGui.GetContentRegionAvail().X, lineY),
                ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.Accent, 0.25f)), 1f);
            ImGui.Dummy(new Vector2F(0f, 5f));
        }

        /// <summary>Draws a small group heading with a subtle divider.</summary>
        public static void GroupHeader(string title)
        {
            ImGui.Dummy(new Vector2F(0f, 4f));
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextSecondary);
            ImGui.TextUnformatted(title ?? string.Empty);
            ImGui.PopStyleColor();
            ImGui.Separator();
        }

        /// <summary>Draws a muted wrapped hint beneath settings.</summary>
        public static void Hint(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextMuted);
            ImGui.TextWrapped(text);
            ImGui.PopStyleColor();
        }

        /// <summary>Returns the visible label portion before a hidden ImGui id suffix.</summary>
        private static string VisibleLabel(string label)
        {
            if (string.IsNullOrEmpty(label))
            {
                return string.Empty;
            }

            int index = label.IndexOf("##", StringComparison.Ordinal);
            return index >= 0 ? label.Substring(0, index) : label;
        }

        /// <summary>Returns the hidden id suffix for an ImGui control label.</summary>
        private static string HiddenLabel(string label)
        {
            if (string.IsNullOrEmpty(label))
            {
                return "##Preference";
            }

            int index = label.IndexOf("##", StringComparison.Ordinal);
            return index >= 0 ? label.Substring(index) : "##" + label;
        }

        /// <summary>Starts a Unity-style two-column property row and returns the control area width.</summary>
        public static float BeginRow(string label)
        {
            float startX = ImGui.GetCursorPosX();
            float available = MathF.Max(80f, ImGui.GetContentRegionAvail().X);
            string visible = VisibleLabel(label);
            float labelWidth = visible.Length > 0 ? Math.Clamp(available * 0.34f, 120f, 300f) : 0f;
            if (visible.Length > 0)
            {
                ImGui.AlignTextToFramePadding();
                ImGui.TextColored(EditorTheme.TextSecondary, visible);
                ImGui.SameLine(0f, 0f);
                ImGui.SetCursorPosX(startX + labelWidth);
            }

            float controlStart = ImGui.GetCursorPosX();
            float controlWidth = MathF.Max(40f, startX + available - controlStart);
            ImGui.SetNextItemWidth(controlWidth);
            return controlWidth;
        }

        /// <summary>Draws a Rider-style toggle switch at the current cursor position.</summary>
        public static bool ToggleInline(string id, ref bool value, bool enabled = true)
        {
            float height = MathF.Max(18f, ImGui.GetFrameHeight());
            float width = height * 1.85f;
            Vector2F start = ImGui.GetCursorScreenPos();
            if (!enabled)
            {
                ImGui.BeginDisabled();
            }

            bool clicked = ImGui.InvisibleButton("##PrefToggle_" + id, new Vector2F(width, height));
            bool hovered = ImGui.IsItemHovered();
            if (!enabled)
            {
                ImGui.EndDisabled();
            }

            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            Vector2F end = new Vector2F(start.X + width, start.Y + height);
            uint track = ImGui.GetColorU32(!enabled
                ? EditorTheme.Border
                : value ? EditorTheme.Accent : EditorTheme.SurfacePressed);
            drawList.AddRectFilled(start, end, track, height * 0.5f);
            if (hovered && enabled)
            {
                drawList.AddRect(start, end, ImGui.GetColorU32(EditorTheme.AccentHover), height * 0.5f,
                    ImDrawFlags.None, 1f);
            }

            float radius = (height * 0.5f) - 2f;
            float centerY = start.Y + (height * 0.5f);
            float centerX = value ? end.X - radius - 2f : start.X + radius + 2f;
            drawList.AddCircleFilled(new Vector2F(centerX, centerY), radius,
                ImGui.GetColorU32(enabled ? EditorTheme.TextPrimary : EditorTheme.TextDisabled));

            if (clicked && enabled)
            {
                value = !value;
            }

            return clicked && enabled;
        }

        /// <summary>Draws a labeled toggle row.</summary>
        public static bool ToggleRow(string label, ref bool value, bool enabled = true)
        {
            ImGui.PushId(label);
            BeginRow(label);
            bool changed = ToggleInline("value", ref value, enabled);
            ImGui.PopId();
            return changed;
        }

        /// <summary>Draws a read-only label/value row.</summary>
        public static void ValueRow(string label, string value)
        {
            float width = BeginRow(label);
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextPrimary);
            ImGui.TextUnformatted(EditorUi.Ellipsize(value ?? string.Empty, width));
            ImGui.PopStyleColor();
        }

        /// <summary>Draws a labeled combo row and returns whether the popup opened.</summary>
        public static bool BeginComboRow(string label, string preview)
        {
            BeginRow(label);
            return ImGui.BeginCombo(HiddenLabel(label), preview);
        }

        /// <summary>Draws a labeled float slider row.</summary>
        public static bool SliderFloatRow(string label, ref float value, float min, float max, string format = "%.2f")
        {
            ImGui.PushId(label);
            BeginRow(label);
            bool changed = ImGui.SliderFloat(HiddenLabel(label), ref value, min, max, format);
            ImGui.PopId();
            return changed;
        }

        /// <summary>Draws a labeled integer slider row.</summary>
        public static bool SliderIntRow(string label, ref int value, int min, int max, string format = "%d")
        {
            ImGui.PushId(label);
            BeginRow(label);
            bool changed = ImGui.SliderInt(HiddenLabel(label), ref value, min, max, format);
            ImGui.PopId();
            return changed;
        }

        /// <summary>Draws a labeled 2D float drag row.</summary>
        public static bool Vector2Row(string label, ref Vector2F value, float speed, float min, float max,
            string format = "%.2f")
        {
            ImGui.PushId(label);
            BeginRow(label);
            bool changed = ImGui.DragFloat2(HiddenLabel(label), ref value, speed, min, max, format);
            ImGui.PopId();
            return changed;
        }

        /// <summary>Draws a labeled float drag row.</summary>
        public static bool DragFloatRow(string label, ref float value, float speed, float min, float max,
            string format = "%.2f")
        {
            ImGui.PushId(label);
            BeginRow(label);
            bool changed = ImGui.DragFloat(HiddenLabel(label), ref value, speed, min, max, format);
            ImGui.PopId();
            return changed;
        }

        /// <summary>Draws a labeled integer drag row.</summary>
        public static bool DragIntRow(string label, ref int value, float speed, int min, int max,
            string format = "%d")
        {
            ImGui.PushId(label);
            BeginRow(label);
            bool changed = ImGui.DragInt(HiddenLabel(label), ref value, speed, min, max, format);
            ImGui.PopId();
            return changed;
        }

        /// <summary>Draws a labeled text input row.</summary>
        public static bool InputTextRow(string label, ref string value, uint maxLength)
        {
            ImGui.PushId(label);
            BeginRow(label);
            bool changed = ImGui.InputText(HiddenLabel(label), ref value, maxLength);
            ImGui.PopId();
            return changed;
        }

        /// <summary>Draws a labeled RGBA color picker row.</summary>
        public static bool ColorRow(string label, ref Vector4F color)
        {
            ImGui.PushId(label);
            BeginRow(label);
            bool changed = ImGui.ColorEdit4(EditorUi.ColorLabel, ref color,
                ImGuiColorEditFlags.AlphaPreviewHalf | ImGuiColorEditFlags.NoInputs);
            ImGui.PopId();
            return changed;
        }

        /// <summary>Draws a labeled action button row.</summary>
        public static bool RowButton(string label, string buttonLabel, string id, float buttonWidth = 220f)
        {
            float controlWidth = BeginRow(label);
            float width = MathF.Min(controlWidth, buttonWidth);
            return SecondaryButton(buttonLabel, id, width, MathF.Max(22f, ImGui.GetFrameHeight()));
        }

        /// <summary>Draws a labeled pair of action buttons in one row.</summary>
        public static int RowButtons(string label, string firstLabel, string firstId, string secondLabel, string secondId,
            float buttonWidth = 150f)
        {
            float controlWidth = BeginRow(label);
            float width = MathF.Min(buttonWidth, MathF.Max(72f, (controlWidth - 6f) * 0.5f));
            float height = MathF.Max(22f, ImGui.GetFrameHeight());
            int clicked = SecondaryButton(firstLabel, firstId, width, height) ? 1 : 0;
            if (!string.IsNullOrEmpty(secondLabel))
            {
                ImGui.SameLine(0f, 6f);
                if (SecondaryButton(secondLabel, secondId, width, height))
                {
                    clicked = 2;
                }
            }

            return clicked;
        }

        /// <summary>Draws a Rider-style card row with icon, title, description and toggle.</summary>
        public static bool ToggleCardRow(string id, string icon, string title, string description, ref bool value,
            bool enabled = true)
        {
            float width = MathF.Max(180f, ImGui.GetContentRegionAvail().X);
            float height = 54f;
            Vector2F start = ImGui.GetCursorScreenPos();
            bool clicked = ImGui.InvisibleButton("##PrefCard_" + id, new Vector2F(width, height));
            bool hovered = ImGui.IsItemHovered();
            Vector2F end = new Vector2F(start.X + width, start.Y + height);
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            drawList.AddRectFilled(start, end,
                ImGui.GetColorU32(hovered ? EditorTheme.SurfaceHover : EditorTheme.PanelAlt), 7f);
            drawList.AddRect(start, end, ImGui.GetColorU32(EditorTheme.Border), 7f);

            Vector2F iconMin = new Vector2F(start.X + 12f, start.Y + 11f);
            Vector2F iconMax = new Vector2F(iconMin.X + 32f, iconMin.Y + 32f);
            drawList.AddRectFilled(iconMin, iconMax,
                ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.Accent, 0.18f)), 6f);
            EditorUi.DrawTextCentered(drawList, icon ?? string.Empty, iconMin, iconMax,
                ImGui.GetColorU32(EditorTheme.AccentHover));

            float toggleWidth = 40f;
            float textX = iconMax.X + 12f;
            float textWidth = MathF.Max(40f, end.X - textX - toggleWidth - 24f);
            EditorUi.DrawTextEllipsized(drawList, title ?? string.Empty, new Vector2F(textX, start.Y + 10f),
                textWidth, ImGui.GetColorU32(EditorTheme.TextPrimary));
            EditorUi.DrawTextEllipsized(drawList, description ?? string.Empty, new Vector2F(textX, start.Y + 29f),
                textWidth, ImGui.GetColorU32(EditorTheme.TextMuted));

            bool toggleHovered = ImGui.IsMouseHoveringRect(new Vector2F(end.X - toggleWidth - 12f, start.Y + 8f),
                new Vector2F(end.X - 8f, end.Y - 8f));
            float heightToggle = ImGui.GetFrameHeight();
            float widthToggle = heightToggle * 1.85f;
            Vector2F toggleMin = new Vector2F(end.X - widthToggle - 12f, start.Y + ((height - heightToggle) * 0.5f));
            Vector2F toggleMax = new Vector2F(toggleMin.X + widthToggle, toggleMin.Y + heightToggle);
            Vector4F trackColor = !enabled
                ? EditorTheme.WithAlpha(value ? EditorTheme.Accent : EditorTheme.Border, value ? 0.55f : 1f)
                : value ? EditorTheme.Accent : EditorTheme.SurfacePressed;
            drawList.AddRectFilled(toggleMin, toggleMax, ImGui.GetColorU32(trackColor), heightToggle * 0.5f);
            if (toggleHovered && enabled)
            {
                drawList.AddRect(toggleMin, toggleMax, ImGui.GetColorU32(EditorTheme.AccentHover),
                    heightToggle * 0.5f, ImDrawFlags.None, 1f);
            }

            float radius = (heightToggle * 0.5f) - 2f;
            float centerY = toggleMin.Y + (heightToggle * 0.5f);
            float centerX = value ? toggleMax.X - radius - 2f : toggleMin.X + radius + 2f;
            drawList.AddCircleFilled(new Vector2F(centerX, centerY), radius,
                ImGui.GetColorU32(enabled ? EditorTheme.TextPrimary : EditorTheme.TextDisabled));

            bool toggled = clicked && toggleHovered && enabled;
            if (toggled)
            {
                value = !value;
            }

            return toggled;
        }

        /// <summary>Draws a primary accent button.</summary>
        public static bool PrimaryButton(string label, string id, float width, float height)
        {
            ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Accent);
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.AccentHover);
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, EditorTheme.AccentPressed);
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextPrimary);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.WithAlpha(EditorTheme.AccentHover, 0.9f));
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 6f);
            bool clicked = ImGui.Button(label + "##" + id, new Vector2F(width, height));
            ImGui.PopStyleVar();
            ImGui.PopStyleColor(5);
            return clicked;
        }

        /// <summary>Draws a subtle secondary button.</summary>
        public static bool SecondaryButton(string label, string id, float width, float height)
        {
            ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Surface);
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.SurfaceHover);
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, EditorTheme.SurfacePressed);
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextPrimary);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.BorderStrong);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 6f);
            bool clicked = ImGui.Button(label + "##" + id, new Vector2F(width, height));
            ImGui.PopStyleVar();
            ImGui.PopStyleColor(5);
            return clicked;
        }
    }
}
