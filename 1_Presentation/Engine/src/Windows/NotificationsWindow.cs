using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     Rider-style Notifications tool window: title header with more/minimize actions, a
    ///     Timeline list with severity icon cards, per-item timestamps and a Clear all link.
    /// </summary>
    public class NotificationsWindow : IWindow
    {
        /// <summary>Window title.</summary>
        public static string WindowName => $"{FontAwesome5.Bell} {Loc.T("Notifications")}###NotificationsWindow";

        /// <summary>
        /// The notifications menu popup id
        /// </summary>
        private const string MenuPopupId = "##NotificationsMenu";

        /// <summary>Initializes the notifications window for a space work.</summary>
        public NotificationsWindow(SpaceWork spaceWork) => SpaceWork = spaceWork;

        /// <summary>Gets the owning space work.</summary>
        public SpaceWork SpaceWork { get; }

        /// <inheritdoc />
        public void Initialize()
        {
        }

        /// <inheritdoc />
        public void Start()
        {
        }

        /// <inheritdoc />
        public void Render()
        {
            ImGui.PushStyleColor(ImGuiCol.WindowBg, EditorTheme.Background);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(14f, 12f));
            bool open = ImGui.Begin(WindowName, ImGuiWindowFlags.NoCollapse);
            EditorUi.ObserveToolWindowBounds(SpaceWork, EditorToolWindowId.Notifications);
            if (open)
            {
                RenderContent();
            }

            ImGui.End();
            ImGui.PopStyleVar();
            ImGui.PopStyleColor();
        }

        /// <summary>Renders the header, timeline subheader and notification list.</summary>
        private void RenderContent()
        {
            NotificationCenter center = SpaceWork?.Notifications;
            IReadOnlyList<EditorNotification> notifications = center != null
                ? center.Snapshot()
                : Array.Empty<EditorNotification>();
            float width = MathF.Max(160f, ImGui.GetContentRegionAvail().X);
            RenderHeader(width, center);
            bool cleared = RenderTimelineHeader(width, center, notifications.Count);
            if (cleared)
            {
                notifications = Array.Empty<EditorNotification>();
            }

            float timelineHeight = MathF.Max(80f, ImGui.GetContentRegionAvail().Y);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(0f, 0f));
            ImGui.BeginChild("##NotificationsTimeline", new Vector2F(0f, timelineHeight), false,
                ImGuiWindowFlags.None);
            if (notifications.Count == 0)
            {
                RenderEmptyState();
            }
            else
            {
                RenderNotificationCards(center, notifications);
            }

            ImGui.EndChild();
            ImGui.PopStyleVar();
        }

        /// <summary>
        /// Draws the "Notifications" title with the more-actions and minimize buttons.
        /// </summary>
        private void RenderHeader(float width, NotificationCenter center)
        {
            float startX = ImGui.GetCursorPosX();
            float startY = ImGui.GetCursorPosY();
            const float rowHeight = 28f;
            ImGui.AlignTextToFramePadding();
            bool pushed = PushTitleFont();
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextPrimary);
            ImGui.TextUnformatted(Loc.T("Notifications"));
            ImGui.PopStyleColor();
            if (pushed)
            {
                ImGui.PopFont();
            }

            ImGui.SameLine();
            ImGui.SetCursorPosX(startX + MathF.Max(0f, width - 54f));
            bool menuClicked = HeaderIconButton("notificationsMenu", FontAwesome5.EllipsisV,
                Loc.T("More actions"));
            ImGui.SameLine();
            ImGui.SetCursorPosX(startX + MathF.Max(0f, width - 28f));
            bool minimizeClicked = HeaderIconButton("notificationsMinimize", FontAwesome5.Minus,
                Loc.T("Hide notifications"));
            if (menuClicked)
            {
                ImGui.OpenPopup(MenuPopupId);
            }

            if (ImGui.BeginPopup(MenuPopupId))
            {
                bool hasItems = center != null && center.Count > 0;
                bool hasUnread = center != null && center.UnreadCount > 0;
                if (ImGui.MenuItem(Loc.T("Mark all as read") + "##notificationsMarkAll", string.Empty, false,
                        hasUnread))
                {
                    center?.MarkAllRead();
                }

                if (ImGui.MenuItem(Loc.T("Clear all") + "##notificationsMenuClear", string.Empty, false, hasItems))
                {
                    center?.ClearAll();
                }

                if (ImGui.MenuItem(Loc.T("Open Console") + "##notificationsOpenConsole"))
                {
                    SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Console);
                }

                ImGui.Separator();
                if (ImGui.MenuItem(Loc.T("Hide notifications") + "##notificationsHide"))
                {
                    SpaceWork?.ToolWindows?.Hide(EditorToolWindowId.Notifications);
                }

                ImGui.EndPopup();
            }

            if (minimizeClicked)
            {
                SpaceWork?.ToolWindows?.Hide(EditorToolWindowId.Notifications);
            }

            ImGui.SetCursorPos(new Vector2F(startX, startY + rowHeight));
        }

        /// <summary>
        /// Draws the "Timeline" caption and the right-aligned Clear all link.
        /// Returns true when Clear all was clicked.
        /// </summary>
        private static bool RenderTimelineHeader(float width, NotificationCenter center, int count)
        {
            float startX = ImGui.GetCursorPosX();
            float startY = ImGui.GetCursorPosY();
            const float rowHeight = 24f;
            ImGui.AlignTextToFramePadding();
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextMuted);
            ImGui.TextUnformatted(Loc.T("Timeline"));
            ImGui.PopStyleColor();

            string linkLabel = Loc.T("Clear all");
            float linkWidth = EditorUi.MeasureText(linkLabel).X + 12f;
            ImGui.SameLine();
            ImGui.SetCursorPosX(startX + MathF.Max(0f, width - linkWidth));
            bool cleared = DrawLinkButton("notificationsClearAll", linkLabel, linkWidth, 22f, count > 0);
            if (cleared)
            {
                center?.ClearAll();
            }

            ImGui.SetCursorPos(new Vector2F(startX, startY + rowHeight + 6f));
            return cleared;
        }

        /// <summary>
        /// Renders clickable notification cards in timeline order.
        /// </summary>
        private void RenderNotificationCards(NotificationCenter center,
            IReadOnlyList<EditorNotification> notifications)
        {
            float cardWidth = MathF.Max(100f, ImGui.GetContentRegionAvail().X);
            for (int i = 0; i < notifications.Count; i++)
            {
                EditorNotification notification = notifications[i];
                if (notification != null)
                {
                    RenderNotificationCard(center, notification, cardWidth);
                }
            }
        }

        /// <summary>
        /// Draws one rounded notification card with severity icon, message and time.
        /// </summary>
        private void RenderNotificationCard(NotificationCenter center, EditorNotification notification,
            float cardWidth)
        {
            const float cardHeight = 50f;
            Vector2F start = ImGui.GetCursorScreenPos();
            bool clicked = ImGui.InvisibleButton("##notificationCard" + notification.Id,
                new Vector2F(cardWidth, cardHeight));
            bool hovered = ImGui.IsItemHovered();
            Vector2F end = new Vector2F(start.X + cardWidth, start.Y + cardHeight);
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            drawList.AddRectFilled(start, end,
                ImGui.GetColorU32(hovered ? EditorTheme.SurfaceHover : EditorTheme.PanelAlt), 6f);

            float centerY = start.Y + (cardHeight * 0.5f);
            DrawSeverityIcon(drawList, notification.Severity, new Vector2F(start.X + 24f, centerY));
            float textY = start.Y + ((cardHeight - ImGui.GetFontSize()) * 0.5f);
            string time = notification.Timestamp.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
            float timeWidth = EditorUi.MeasureText(time).X;
            float timeX = end.X - timeWidth - 14f;
            float messageX = start.X + 42f;
            float messageWidth = MathF.Max(20f, timeX - messageX - 10f);
            EditorUi.DrawTextEllipsized(drawList, notification.Message, new Vector2F(messageX, textY),
                messageWidth, ImGui.GetColorU32(EditorTheme.TextPrimary));
            drawList.AddText(new Vector2F(timeX, textY), ImGui.GetColorU32(EditorTheme.TextMuted), time);
            if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(notification.Message);
                string source = string.IsNullOrEmpty(notification.Source)
                    ? notification.Severity.ToString()
                    : notification.Source + " · " + notification.Severity;
                ImGui.TextDisabled(source + " · " +
                    notification.Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
                ImGui.EndTooltip();
            }

            if (clicked)
            {
                ActivateNotification(center, notification);
            }
        }

        /// <summary>
        /// Draws the circular severity icon matching Rider's colored exclamation badges.
        /// </summary>
        private static void DrawSeverityIcon(ImDrawListPtr drawList, NotificationSeverity severity,
            Vector2F center)
        {
            Vector4F color;
            string glyph;
            switch (severity)
            {
                case NotificationSeverity.Error:
                    color = EditorTheme.Error;
                    glyph = FontAwesome5.Exclamation;
                    break;
                case NotificationSeverity.Warning:
                    color = EditorTheme.Warning;
                    glyph = FontAwesome5.Exclamation;
                    break;
                case NotificationSeverity.Success:
                    color = EditorTheme.Success;
                    glyph = FontAwesome5.Check;
                    break;
                default:
                    color = EditorTheme.AccentHover;
                    glyph = FontAwesome5.Info;
                    break;
            }

            drawList.AddCircleFilled(center, 9f, ImGui.GetColorU32(color));
            Vector2F min = new Vector2F(center.X - 8f, center.Y - 8f);
            Vector2F max = new Vector2F(center.X + 8f, center.Y + 8f);
            EditorUi.DrawTextCentered(drawList, glyph, min, max, ImGui.GetColorU32(EditorTheme.TextPrimary));
        }

        /// <summary>
        /// Marks the notification read and opens its associated tool window.
        /// </summary>
        private void ActivateNotification(NotificationCenter center, EditorNotification notification)
        {
            center?.MarkRead(notification.Id);
            switch (notification.Target)
            {
                case NotificationTarget.Console:
                    SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Console);
                    break;
                case NotificationTarget.Export:
                    SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Export);
                    break;
                case NotificationTarget.ScriptEditor:
                    SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.ScriptEditor);
                    break;
                case NotificationTarget.Changes:
                    SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Changes);
                    break;
                case NotificationTarget.History:
                    SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.History);
                    break;
            }
        }

        /// <summary>
        /// Draws the muted empty timeline state.
        /// </summary>
        private void RenderEmptyState()
        {
            float width = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
            float height = MathF.Max(120f, ImGui.GetContentRegionAvail().Y);
            Vector2F start = ImGui.GetCursorScreenPos();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            float centerX = start.X + (width * 0.5f);
            float iconY = start.Y + MathF.Min(80f, height * 0.28f);
            Vector2F iconMin = new Vector2F(centerX - 18f, iconY - 18f);
            Vector2F iconMax = new Vector2F(centerX + 18f, iconY + 18f);
            drawList.AddCircleFilled(new Vector2F(centerX, iconY), 20f,
                ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.Surface, 0.75f)));
            EditorUi.DrawTextCentered(drawList, FontAwesome5.Bell, iconMin, iconMax,
                ImGui.GetColorU32(EditorTheme.TextMuted));

            string title = Loc.T("No notifications");
            Vector2F titleSize = EditorUi.MeasureText(title);
            drawList.AddText(new Vector2F(centerX - (titleSize.X * 0.5f), iconY + 32f),
                ImGui.GetColorU32(EditorTheme.TextSecondary), title);
            string hint = Loc.T("Build, Git and script events will appear here.");
            float hintWidth = MathF.Max(60f, width - 24f);
            Vector2F hintSize = EditorUi.MeasureText(EditorUi.Ellipsize(hint, hintWidth));
            drawList.AddText(new Vector2F(centerX - (hintSize.X * 0.5f), iconY + 54f),
                ImGui.GetColorU32(EditorTheme.TextMuted), EditorUi.Ellipsize(hint, hintWidth));
        }

        /// <summary>
        /// Draws a compact transparent header icon button.
        /// </summary>
        private static bool HeaderIconButton(string id, string icon, string tooltip)
        {
            ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.WithAlpha(EditorTheme.Background, 0f));
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.SurfaceHover);
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, EditorTheme.SurfacePressed);
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextSecondary);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 4f);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);
            bool clicked = ImGui.Button(icon + "##" + id, new Vector2F(24f, 24f));
            ImGui.PopStyleVar(2);
            ImGui.PopStyleColor(4);
            if (ImGui.IsItemHovered())
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(tooltip);
                ImGui.EndTooltip();
            }

            return clicked;
        }

        /// <summary>
        /// Draws a blue text-link button used by the Clear all action.
        /// </summary>
        private static bool DrawLinkButton(string id, string label, float width, float height, bool enabled)
        {
            if (!enabled)
            {
                ImGui.BeginDisabled();
            }

            Vector2F start = ImGui.GetCursorScreenPos();
            bool clicked = ImGui.InvisibleButton("##" + id, new Vector2F(width, height));
            bool hovered = enabled && ImGui.IsItemHovered();
            if (!enabled)
            {
                ImGui.EndDisabled();
            }

            Vector2F end = new Vector2F(start.X + width, start.Y + height);
            Vector4F color = !enabled
                ? EditorTheme.TextDisabled
                : hovered ? EditorTheme.AccentHover : EditorTheme.Info;
            EditorUi.DrawTextCentered(ImGui.GetWindowDrawList(), label, start, end, ImGui.GetColorU32(color));
            if (hovered)
            {
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }

            return clicked && enabled;
        }

        /// <summary>
        /// Pushes the bold title font when the loaded font atlas provides it.
        /// </summary>
        private bool PushTitleFont()
        {
            SpaceWork spaceWork = SpaceWork;
            if (spaceWork == null || spaceWork.FontLoaded16Solid.NativePtr == IntPtr.Zero)
            {
                return false;
            }

            ImGui.PushFont(spaceWork.FontLoaded16Solid);
            return true;
        }
    }
}
