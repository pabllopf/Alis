using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Hub
{
    /// <summary>
    ///     Shared visual components for the Hub shell: rounded cards, page headers, action tiles,
    ///     compact pills, status badges and empty states built on the engine theme.
    /// </summary>
    internal static class HubUi
    {
        /// <summary>Draws a rounded card container. Always pair with <see cref="EndCard" />.</summary>
        public static void BeginCard(string id, Vector2F size, bool selected = false, Vector4F? background = null)
        {
            ImGui.PushStyleColor(ImGuiCol.ChildBg, background ?? (selected ? EditorTheme.Selection : EditorTheme.PanelAlt));
            ImGui.PushStyleColor(ImGuiCol.Border, selected ? EditorTheme.SelectionBorder : EditorTheme.Border);
            ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 9f);
            ImGui.PushStyleVar(ImGuiStyleVar.ChildBorderSize, 1f);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(12f, 10f));
            ImGui.BeginChild(id, size, true, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        }

        /// <summary>Closes a card started with <see cref="BeginCard" />.</summary>
        public static void EndCard()
        {
            ImGui.EndChild();
            ImGui.PopStyleVar(3);
            ImGui.PopStyleColor(2);
        }

        /// <summary>Pushes the heading font when the loaded font atlas provides it.</summary>
        public static bool PushTitleFont(SpaceWork spaceWork, bool display = false)
        {
            if (spaceWork == null)
            {
                return false;
            }

            ImFontPtr font = display ? spaceWork.FontLoaded45Bold : spaceWork.FontLoaded30Bold;
            if (font.NativePtr == IntPtr.Zero)
            {
                return false;
            }

            ImGui.PushFont(font);
            return true;
        }

        /// <summary>Pops a font pushed with <see cref="PushTitleFont" />.</summary>
        public static void PopTitleFont(bool pushed)
        {
            if (pushed)
            {
                ImGui.PopFont();
            }
        }

        /// <summary>Renders the large section header with an accent icon tile and optional badge.</summary>
        public static void PageHeader(SpaceWork spaceWork, string icon, string title, string badge, float scale)
        {
            float height = 88f * scale;
            ImGui.PushStyleColor(ImGuiCol.ChildBg, EditorTheme.PanelAlt);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.Border);
            ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 10f * scale);
            ImGui.PushStyleVar(ImGuiStyleVar.ChildBorderSize, 1f);
            ImGui.BeginChild("##HubPageHeader", new Vector2F(0f, height), true,
                ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);

            Vector2F origin = ImGui.GetWindowPos();
            Vector2F size = ImGui.GetWindowSize();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            float iconSize = 46f * scale;
            Vector2F iconMin = new Vector2F(origin.X + 18f * scale, origin.Y + (size.Y - iconSize) * 0.5f);
            Vector2F iconMax = new Vector2F(iconMin.X + iconSize, iconMin.Y + iconSize);
            drawList.AddRectFilled(iconMin, iconMax, ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.Accent, 0.20f)),
                12f * scale);
            drawList.AddRect(iconMin, iconMax, ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.AccentHover, 0.65f)),
                12f * scale);
            EditorUi.DrawTextCentered(drawList, icon, iconMin, iconMax, ImGui.GetColorU32(EditorTheme.AccentHover));

            float badgeWidth = MeasureBadge(badge);
            if (badgeWidth > 0f)
            {
                Vector2F badgeSize = new Vector2F(badgeWidth, 24f * scale);
                Vector2F badgePos = new Vector2F(origin.X + size.X - badgeWidth - 18f * scale,
                    origin.Y + (size.Y - badgeSize.Y) * 0.5f);
                DrawBadge(drawList, badge, badgePos, EditorTheme.Info, scale);
            }

            bool pushed = PushTitleFont(spaceWork);
            Vector2F titleSize = EditorUi.MeasureText(title);
            float maxWidth = MathF.Max(80f, size.X - (18f * scale + iconSize + 16f * scale) -
                                           (badgeWidth > 0f ? badgeWidth + 34f * scale : 18f * scale));
            Vector2F titlePos = new Vector2F(iconMax.X + 16f * scale, origin.Y + (size.Y - titleSize.Y) * 0.5f);
            EditorUi.DrawTextEllipsized(drawList, title, titlePos, maxWidth, ImGui.GetColorU32(EditorTheme.TextPrimary));
            PopTitleFont(pushed);

            // Subtle bottom accent line anchors the header without adding visual weight.
            drawList.AddLine(new Vector2F(origin.X + 18f * scale, origin.Y + size.Y - 1f),
                new Vector2F(origin.X + size.X - 18f * scale, origin.Y + size.Y - 1f),
                ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.Accent, 0.25f)), 1f);

            ImGui.EndChild();
            ImGui.PopStyleVar(2);
            ImGui.PopStyleColor(2);
        }

        /// <summary>Renders a clickable navigation item in the Hub sidebar.</summary>
        public static bool SidebarItem(string id, string icon, string label, string badge, bool selected, float width,
            float height)
        {
            Vector2F start = ImGui.GetCursorScreenPos();
            Vector2F size = new Vector2F(width, height);
            bool clicked = ImGui.InvisibleButton("##HubNav_" + id, size);
            bool hovered = ImGui.IsItemHovered();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            Vector2F end = new Vector2F(start.X + size.X, start.Y + size.Y);

            if (selected)
            {
                drawList.AddRectFilled(start, end, ImGui.GetColorU32(EditorTheme.Selection), 8f);
                drawList.AddRect(start, end, ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.SelectionBorder, 0.55f)),
                    8f);
                drawList.AddRectFilled(new Vector2F(start.X + 1f, start.Y + 8f), new Vector2F(start.X + 4f, end.Y - 8f),
                    ImGui.GetColorU32(EditorTheme.AccentHover), 2f);
            }
            else if (hovered)
            {
                drawList.AddRectFilled(start, end, ImGui.GetColorU32(EditorTheme.SurfaceHover), 8f);
            }

            Vector4F accent = selected ? EditorTheme.AccentHover : EditorTheme.TextSecondary;
            float box = 28f;
            Vector2F iconMin = new Vector2F(start.X + 12f, start.Y + (size.Y - box) * 0.5f);
            Vector2F iconMax = new Vector2F(iconMin.X + box, iconMin.Y + box);
            drawList.AddRectFilled(iconMin, iconMax,
                ImGui.GetColorU32(EditorTheme.WithAlpha(selected ? EditorTheme.Accent : EditorTheme.Surface, selected ? 0.22f : 0.55f)),
                7f);
            EditorUi.DrawTextCentered(drawList, icon, iconMin, iconMax, ImGui.GetColorU32(accent));

            Vector2F labelPos = new Vector2F(iconMax.X + 12f, start.Y + (size.Y - EditorUi.MeasureText(label).Y) * 0.5f);
            float badgeWidth = MeasureBadge(badge);
            float labelMax = MathF.Max(20f, size.X - (labelPos.X - start.X) - 12f - (badgeWidth > 0f ? badgeWidth + 8f : 0f));
            EditorUi.DrawTextEllipsized(drawList, label, labelPos, labelMax,
                ImGui.GetColorU32(selected ? EditorTheme.TextPrimary : EditorTheme.TextSecondary));

            if (badgeWidth > 0f)
            {
                Vector2F badgeSize = new Vector2F(badgeWidth, 20f);
                Vector2F badgePos = new Vector2F(end.X - badgeWidth - 10f, start.Y + (size.Y - badgeSize.Y) * 0.5f);
                DrawBadge(drawList, badge, badgePos, selected ? EditorTheme.AccentHover : EditorTheme.TextMuted, 1f);
            }

            if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }

            return clicked;
        }

        /// <summary>Renders a large clickable action tile with icon, title and chevron.</summary>
        public static bool ActionCard(string id, string icon, string title, string badge, Vector4F accent, Vector2F size,
            float scale)
        {
            Vector2F start = ImGui.GetCursorScreenPos();
            bool clicked = ImGui.InvisibleButton("##HubAction_" + id, size);
            bool hovered = ImGui.IsItemHovered();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            Vector2F end = new Vector2F(start.X + size.X, start.Y + size.Y);
            Vector4F baseColor = hovered ? EditorTheme.SurfaceHover : EditorTheme.PanelAlt;
            Vector4F borderColor = hovered ? EditorTheme.WithAlpha(accent, 0.85f) : EditorTheme.Border;

            drawList.AddRectFilled(start, end, ImGui.GetColorU32(baseColor), 9f * scale);
            drawList.AddRect(start, end, ImGui.GetColorU32(borderColor), 9f * scale);
            drawList.AddRectFilled(start, new Vector2F(start.X + 4f * scale, end.Y),
                ImGui.GetColorU32(EditorTheme.WithAlpha(accent, hovered ? 0.95f : 0.55f)), 2f * scale);

            float box = 36f * scale;
            Vector2F iconMin = new Vector2F(start.X + 14f * scale, start.Y + (size.Y - box) * 0.5f);
            Vector2F iconMax = new Vector2F(iconMin.X + box, iconMin.Y + box);
            drawList.AddRectFilled(iconMin, iconMax, ImGui.GetColorU32(EditorTheme.WithAlpha(accent, 0.20f)), 9f * scale);
            EditorUi.DrawTextCentered(drawList, icon, iconMin, iconMax, ImGui.GetColorU32(accent));

            Vector2F titleSize = EditorUi.MeasureText(title);
            Vector2F titlePos = new Vector2F(iconMax.X + 12f * scale, start.Y + (size.Y - titleSize.Y) * 0.5f);
            float badgeWidth = MeasureBadge(badge);
            float maxWidth = MathF.Max(20f, size.X - (titlePos.X - start.X) - 18f * scale - (badgeWidth > 0f ? badgeWidth + 10f : 0f));
            EditorUi.DrawTextEllipsized(drawList, title, titlePos, maxWidth,
                ImGui.GetColorU32(hovered ? EditorTheme.TextPrimary : EditorTheme.TextSecondary));

            if (badgeWidth > 0f)
            {
                Vector2F badgePos = new Vector2F(end.X - badgeWidth - 12f * scale, start.Y + 10f * scale);
                DrawBadge(drawList, badge, badgePos, accent, scale);
            }

            if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }

            return clicked;
        }

        /// <summary>Renders a compact stat card with icon, value and caption.</summary>
        public static void StatCard(string icon, string value, string caption, Vector4F accent, Vector2F size, float scale)
        {
            Vector2F start = ImGui.GetCursorScreenPos();
            ImGui.Dummy(size);
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            Vector2F end = new Vector2F(start.X + size.X, start.Y + size.Y);
            drawList.AddRectFilled(start, end, ImGui.GetColorU32(EditorTheme.PanelAlt), 9f * scale);
            drawList.AddRect(start, end, ImGui.GetColorU32(EditorTheme.Border), 9f * scale);
            float box = 32f * scale;
            Vector2F iconMin = new Vector2F(start.X + 12f * scale, start.Y + (size.Y - box) * 0.5f);
            Vector2F iconMax = new Vector2F(iconMin.X + box, iconMin.Y + box);
            drawList.AddRectFilled(iconMin, iconMax, ImGui.GetColorU32(EditorTheme.WithAlpha(accent, 0.18f)), 8f * scale);
            EditorUi.DrawTextCentered(drawList, icon, iconMin, iconMax, ImGui.GetColorU32(accent));
            Vector2F valuePos = new Vector2F(iconMax.X + 10f * scale, start.Y + 11f * scale);
            EditorUi.DrawTextEllipsized(drawList, value, valuePos, size.X - (valuePos.X - start.X) - 10f * scale,
                ImGui.GetColorU32(EditorTheme.TextPrimary));
            Vector2F captionPos = new Vector2F(iconMax.X + 10f * scale, start.Y + 31f * scale);
            EditorUi.DrawTextEllipsized(drawList, caption, captionPos, size.X - (captionPos.X - start.X) - 10f * scale,
                ImGui.GetColorU32(EditorTheme.TextMuted));
        }

        /// <summary>Renders a pill-style tab button.</summary>
        public static bool PillButton(string id, string label, bool selected, float height = 30f, float minWidth = 0f)
        {
            float width = MathF.Max(minWidth, EditorUi.MeasureText(label).X + 26f);
            if (selected)
            {
                ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Selection);
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.WithAlpha(EditorTheme.Accent, 0.55f));
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, EditorTheme.AccentPressed);
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextPrimary);
                ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.SelectionBorder);
            }
            else
            {
                ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.PanelAlt);
                ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.SurfaceHover);
                ImGui.PushStyleColor(ImGuiCol.ButtonActive, EditorTheme.SurfacePressed);
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextSecondary);
                ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.Border);
            }

            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, height * 0.5f);
            bool clicked = ImGui.Button(label + "##" + id, new Vector2F(width, height));
            ImGui.PopStyleVar();
            ImGui.PopStyleColor(5);
            return clicked;
        }

        /// <summary>Renders a primary accent button.</summary>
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

        /// <summary>Renders a subtle secondary button.</summary>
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

        /// <summary>Renders a destructive action button.</summary>
        public static bool DangerButton(string label, string id, float width, float height)
        {
            ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.WithAlpha(EditorTheme.Error, 0.20f));
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.WithAlpha(EditorTheme.Error, 0.32f));
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, EditorTheme.WithAlpha(EditorTheme.Error, 0.45f));
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextPrimary);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.WithAlpha(EditorTheme.Error, 0.65f));
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 6f);
            bool clicked = ImGui.Button(label + "##" + id, new Vector2F(width, height));
            ImGui.PopStyleVar();
            ImGui.PopStyleColor(5);
            return clicked;
        }

        /// <summary>Renders a compact card heading with an accent icon and optional trailing text.</summary>
        public static void CardHeading(string icon, string title, string trailing = null)
        {
            ImGui.TextColored(EditorTheme.AccentHover, icon + "  " + title);
            if (!string.IsNullOrEmpty(trailing))
            {
                ImGui.SameLine();
                ImGui.TextDisabled(trailing);
            }
        }

        /// <summary>Renders an empty-state card with a short message and optional primary action.</summary>
        public static void EmptyState(string id, string icon, string title, string subtitle, Vector2F size, string actionLabel,
            Action action, float scale)
        {
            BeginCard(id, size, false, EditorTheme.PanelAlt);
            Vector2F origin = ImGui.GetWindowPos();
            Vector2F windowSize = ImGui.GetWindowSize();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            float box = 42f * scale;
            Vector2F iconMin = new Vector2F(origin.X + (windowSize.X - box) * 0.5f, origin.Y + 20f * scale);
            Vector2F iconMax = new Vector2F(iconMin.X + box, iconMin.Y + box);
            drawList.AddRectFilled(iconMin, iconMax, ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.Accent, 0.18f)),
                12f * scale);
            EditorUi.DrawTextCentered(drawList, icon, iconMin, iconMax, ImGui.GetColorU32(EditorTheme.AccentHover));

            Vector2F titleSize = EditorUi.MeasureText(title);
            Vector2F titlePos = new Vector2F(origin.X + (windowSize.X - titleSize.X) * 0.5f, iconMax.Y + 12f * scale);
            EditorUi.DrawTextEllipsized(drawList, title, titlePos, windowSize.X - 28f * scale,
                ImGui.GetColorU32(EditorTheme.TextPrimary));
            if (!string.IsNullOrEmpty(subtitle))
            {
                Vector2F subSize = EditorUi.MeasureText(subtitle);
                Vector2F subPos = new Vector2F(origin.X + (windowSize.X - subSize.X) * 0.5f, titlePos.Y + titleSize.Y + 4f * scale);
                EditorUi.DrawTextEllipsized(drawList, subtitle, subPos, windowSize.X - 28f * scale,
                    ImGui.GetColorU32(EditorTheme.TextMuted));
            }

            if (action != null && !string.IsNullOrEmpty(actionLabel))
            {
                float buttonWidth = MathF.Max(140f * scale, EditorUi.MeasureText(actionLabel).X + 30f * scale);
                ImGui.SetCursorPos(new Vector2F(MathF.Max(0f, (windowSize.X - buttonWidth) * 0.5f - 14f * scale),
                    MathF.Max(0f, windowSize.Y - 48f * scale)));
                if (PrimaryButton(actionLabel, id + "Action", buttonWidth, 30f * scale))
                {
                    action();
                }
            }

            EndCard();
        }

        /// <summary>Renders a dismissible notification banner. Returns true when dismissed.</summary>
        public static bool NotificationBanner(string message, bool isError, float scale)
        {
            bool dismissed = false;
            Vector4F accent = isError ? EditorTheme.Error : EditorTheme.Success;
            ImGui.PushStyleColor(ImGuiCol.ChildBg, EditorTheme.WithAlpha(accent, 0.12f));
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.WithAlpha(accent, 0.55f));
            ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 8f * scale);
            ImGui.PushStyleVar(ImGuiStyleVar.ChildBorderSize, 1f);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(10f * scale, 7f * scale));
            ImGui.BeginChild("##HubNotificationBanner", new Vector2F(0f, 44f * scale), true,
                ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);

            Vector2F origin = ImGui.GetWindowPos();
            Vector2F size = ImGui.GetWindowSize();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            float stripe = 4f * scale;
            drawList.AddRectFilled(origin, new Vector2F(origin.X + stripe, origin.Y + size.Y),
                ImGui.GetColorU32(accent), 2f);

            string icon = isError ? FontAwesome5.TimesCircle : FontAwesome5.CheckCircle;
            Vector2F iconPos = new Vector2F(origin.X + 14f * scale, origin.Y + (size.Y - EditorUi.MeasureText(icon).Y) * 0.5f);
            drawList.AddText(iconPos, ImGui.GetColorU32(accent), icon);
            Vector2F textPos = new Vector2F(iconPos.X + 22f * scale, origin.Y + (size.Y - EditorUi.MeasureText(message).Y) * 0.5f);
            EditorUi.DrawTextEllipsized(drawList, message, textPos, MathF.Max(40f, size.X - 134f * scale),
                ImGui.GetColorU32(EditorTheme.TextPrimary));

            float buttonWidth = 76f * scale;
            ImGui.SetCursorPos(new Vector2F(MathF.Max(0f, size.X - buttonWidth - 22f * scale),
                MathF.Max(0f, (size.Y - 26f * scale) * 0.5f - 10f * scale)));
            if (SecondaryButton(Loc.T("Dismiss"), "HubNotificationDismiss", buttonWidth, 26f * scale))
            {
                dismissed = true;
            }

            ImGui.EndChild();
            ImGui.PopStyleVar(3);
            ImGui.PopStyleColor(2);
            return dismissed;
        }

        /// <summary>Measures the width of a badge label including horizontal padding.</summary>
        private static float MeasureBadge(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0f;
            }

            return EditorUi.MeasureText(text).X + 16f;
        }

        /// <summary>Draws a small rounded status badge and returns its width.</summary>
        public static float DrawBadge(ImDrawListPtr drawList, string text, Vector2F pos, Vector4F color, float scale)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0f;
            }

            Vector2F textSize = EditorUi.MeasureText(text);
            float height = MathF.Max(20f * scale, textSize.Y + 6f * scale);
            float width = textSize.X + 14f * scale;
            Vector2F end = new Vector2F(pos.X + width, pos.Y + height);
            drawList.AddRectFilled(pos, end, ImGui.GetColorU32(EditorTheme.WithAlpha(color, 0.16f)), height * 0.5f);
            drawList.AddRect(pos, end, ImGui.GetColorU32(EditorTheme.WithAlpha(color, 0.55f)), height * 0.5f);
            drawList.AddText(new Vector2F(pos.X + 7f * scale, pos.Y + (height - textSize.Y) * 0.5f),
                ImGui.GetColorU32(EditorTheme.WithAlpha(color, 0.95f)), text);
            return width;
        }

        /// <summary>Draws a rounded colored icon tile used inside compact list rows.</summary>
        public static void DrawIconTile(ImDrawListPtr drawList, string icon, Vector2F pos, float size, Vector4F accent, float scale)
        {
            Vector2F max = new Vector2F(pos.X + size, pos.Y + size);
            drawList.AddRectFilled(pos, max, ImGui.GetColorU32(EditorTheme.WithAlpha(accent, 0.18f)), 8f * scale);
            drawList.AddRect(pos, max, ImGui.GetColorU32(EditorTheme.WithAlpha(accent, 0.42f)), 8f * scale);
            EditorUi.DrawTextCentered(drawList, icon, pos, max, ImGui.GetColorU32(accent));
        }

        /// <summary>Returns the Font Awesome icon associated with a content resource kind.</summary>
        public static string ContentIcon(HubContentKind kind)
        {
            switch (kind)
            {
                case HubContentKind.Tutorial: return FontAwesome5.BookOpen;
                case HubContentKind.Video: return FontAwesome5.PlayCircle;
                case HubContentKind.Tip: return FontAwesome5.Lightbulb;
                case HubContentKind.Community: return FontAwesome5.Users;
                default: return FontAwesome5.Book;
            }
        }

        /// <summary>Returns the semantic accent colour for a content resource kind.</summary>
        public static Vector4F ContentAccent(HubContentKind kind)
        {
            switch (kind)
            {
                case HubContentKind.Tutorial: return EditorTheme.Cyan;
                case HubContentKind.Video: return EditorTheme.Purple;
                case HubContentKind.Tip: return EditorTheme.Gold;
                case HubContentKind.Community: return EditorTheme.Green;
                default: return EditorTheme.AccentHover;
            }
        }

        /// <summary>Renders a responsive two-column grid of interactive content cards.</summary>
        public static void ContentCardGrid(string tableId, IReadOnlyList<HubContentResource> resources,
            ref HubContentResource selected, float scale, Action<HubContentResource> openAction)
        {
            if (resources == null || resources.Count == 0)
            {
                return;
            }

            if (!ImGui.BeginTable(tableId, 2, ImGuiTableFlags.SizingStretchSame | ImGuiTableFlags.PadOuterX))
            {
                return;
            }

            for (int i = 0; i < resources.Count; i++)
            {
                ImGui.TableNextColumn();
                HubContentResource resource = resources[i];
                bool isSelected = selected != null &&
                                  string.Equals(selected.Id, resource.Id, StringComparison.OrdinalIgnoreCase);
                string cardId = "##HubContentCard_" + tableId + "_" + resource.Id;
                BeginCard(cardId, new Vector2F(0f, 114f * scale), isSelected);
                Vector4F accent = ContentAccent(resource.Kind);
                string icon = ContentIcon(resource.Kind);
                float width = MathF.Max(80f, ImGui.GetContentRegionAvail().X);
                string displayTitle = icon + "  " + resource.Title;
                if (ImGui.Selectable(displayTitle + "##HubContentTitle_" + tableId + "_" + resource.Id, isSelected,
                        ImGuiSelectableFlags.AllowDoubleClick))
                {
                    selected = resource;
                    if (ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left) && openAction != null)
                    {
                        openAction(resource);
                    }
                }

                if (ImGui.IsItemHovered())
                {
                    ImGui.SetTooltip(resource.Description);
                }

                string meta = Loc.T(resource.Category);
                if (resource.DurationMinutes > 0)
                {
                    meta += "  ·  " + Loc.F("{0} min", resource.DurationMinutes);
                }

                ImGui.TextColored(WithAlpha(accent, 0.95f), meta);
                ImGui.TextDisabled(EditorUi.Ellipsize(resource.Description, width));
                if (SecondaryButton(Loc.T("Open"), "HubContentOpen_" + tableId + "_" + resource.Id, 64f * scale,
                        24f * scale) && openAction != null)
                {
                    selected = resource;
                    openAction(resource);
                }

                ImGui.SameLine();
                if (SecondaryButton(Loc.T("Details"), "HubContentDetails_" + tableId + "_" + resource.Id, 72f * scale,
                        24f * scale))
                {
                    selected = resource;
                }

                EndCard();
            }

            ImGui.EndTable();
        }

        /// <summary>Returns a copy of a colour with the requested alpha channel.</summary>
        private static Vector4F WithAlpha(Vector4F color, float alpha)
        {
            return new Vector4F(color.X, color.Y, color.Z, alpha);
        }

    }
}
