using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Menus
{
    /// <summary>
    ///     Background processes status-bar widget and anchored Processes popup.
    /// </summary>
    public partial class BottomMenu
    {
        /// <summary>
        /// The process popup open
        /// </summary>
        private bool _processPopupOpen;
        /// <summary>
        /// The process popup focus pending
        /// </summary>
        private bool _processPopupFocusPending;

        /// <summary>Gets whether the Processes popup is open.</summary>
        internal bool IsProcessPopupOpen => _processPopupOpen;

        /// <summary>Gets the screen-space top-left of the last rendered process widget.</summary>
        internal Vector2F LastProcessWidgetMin { get; private set; }

        /// <summary>Gets the screen-space bottom-right of the last rendered process widget.</summary>
        internal Vector2F LastProcessWidgetMax { get; private set; }

        /// <summary>Gets the left edge of the error status button rendered in the last frame.</summary>
        internal float LastErrorsButtonMinX { get; private set; }

        /// <summary>Opens or closes the Processes popup for focused rendering tests.</summary>
        internal void SetProcessPopupOpenForTests(bool open)
        {
            _processPopupOpen = open;
            _processPopupFocusPending = open;
        }

        /// <summary>
        /// Draws the compact background process indicator on the bottom bar, right-aligned
        /// immediately to the left of the error/warning status buttons. Clicking the
        /// title/progress area opens the Processes popup; the round button pauses/resumes.
        /// </summary>
        private void DrawOverlayProcessWidget(ImDrawListPtr drawList, ref float rightCursor, float y, float leftLimit)
        {
            LastProcessWidgetMin = default;
            LastProcessWidgetMax = default;
            BackgroundProcessCenter center = SpaceWork?.BackgroundProcesses;
            if (center == null)
            {
                _processPopupOpen = false;
                return;
            }

            int activeCount = center.ActiveCount;
            if (activeCount <= 0)
            {
                _processPopupOpen = false;
                return;
            }

            BackgroundProcess current = center.CurrentActive;
            if (current == null)
            {
                _processPopupOpen = false;
                return;
            }

            float rightEdge = rightCursor - 3f;
            float available = rightEdge - leftLimit - 8f;
            if (available < 130f)
            {
                return;
            }

            float widgetWidth = MathF.Min(320f, available);
            if (_processPopupOpen)
            {
                string hideText = Loc.F("Hide processes ({0})", activeCount);
                Vector2F hideSize = MeasureOverlayText(hideText);
                float hideWidth = MathF.Min(widgetWidth, hideSize.X + 10f);
                Vector2F hideMin = new Vector2F(rightEdge - hideWidth, y + 3f);
                Vector2F hideMax = new Vector2F(rightEdge, y + 23f);
                bool hideHovered = ImGui.IsMouseHoveringRect(hideMin, hideMax);
                if (hideHovered)
                {
                    drawList.AddRectFilled(hideMin, hideMax,
                        ImGui.GetColorU32(EditorTheme.SurfaceHover), 3f);
                    if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
                    {
                        _processPopupOpen = false;
                    }
                }

                drawList.AddText(
                    new Vector2F(hideMin.X + 5f, y + ((bottomMenuHeight - hideSize.Y) * 0.5f)),
                    ImGui.GetColorU32(hideHovered ? TextBright : EditorTheme.TextSecondary), hideText);
                LastProcessWidgetMin = hideMin;
                LastProcessWidgetMax = hideMax;
                rightCursor = hideMin.X - 8f;
                return;
            }

            Vector2F start = new Vector2F(rightEdge - widgetWidth, y + 2f);
            Vector2F end = new Vector2F(rightEdge, y + 24f);
            bool hovered = ImGui.IsMouseHoveringRect(start, end);
            bool canPause = current.CanPause;
            Vector2F pauseCenter = new Vector2F(end.X - 14f, start.Y + 11f);
            Vector2F pauseMin = new Vector2F(pauseCenter.X - 11f, pauseCenter.Y - 11f);
            Vector2F pauseMax = new Vector2F(pauseCenter.X + 11f, pauseCenter.Y + 11f);
            bool pauseHovered = canPause && ImGui.IsMouseHoveringRect(pauseMin, pauseMax);
            if (hovered)
            {
                drawList.AddRectFilled(start, end,
                    ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.SurfaceHover, 0.75f)), 4f);
                if (!pauseHovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
                {
                    _processPopupOpen = true;
                    _processPopupFocusPending = true;
                }
            }

            if (pauseHovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
            {
                center.TogglePause(current.Id);
            }

            float contentWidth = widgetWidth - (canPause ? 28f : 8f);
            float progressWidth = Math.Clamp(contentWidth * 0.34f, 54f, 108f);
            float titleWidth = MathF.Max(36f, contentWidth - progressWidth - 12f);
            float textY = y + ((bottomMenuHeight - ImGui.GetFontSize()) * 0.5f) - 1f;
            EditorUi.DrawTextEllipsized(drawList, current.Title, new Vector2F(start.X + 5f, textY), titleWidth,
                ImGui.GetColorU32(hovered ? TextBright : EditorTheme.TextSecondary));

            Vector2F trackMin = new Vector2F(start.X + 5f + titleWidth + 8f, start.Y + 9f);
            Vector2F trackMax = new Vector2F(trackMin.X + progressWidth, trackMin.Y + 4f);
            DrawOverlayProcessProgress(drawList, current, trackMin, trackMax);

            if (canPause)
            {
                float radius = 9f;
                Vector4F buttonColor = pauseHovered ? EditorTheme.Selection : EditorTheme.SurfacePressed;
                drawList.AddCircleFilled(pauseCenter, radius, ImGui.GetColorU32(buttonColor));
                string icon = current.IsPaused ? FontAwesome5.Play : FontAwesome5.Pause;
                Vector4F iconColor = current.IsPaused ? EditorTheme.Warning : EditorTheme.TextPrimary;
                EditorUi.DrawTextCentered(drawList, icon,
                    new Vector2F(pauseCenter.X - 8f, pauseCenter.Y - 8f),
                    new Vector2F(pauseCenter.X + 8f, pauseCenter.Y + 8f),
                    ImGui.GetColorU32(iconColor));
            }

            LastProcessWidgetMin = start;
            LastProcessWidgetMax = end;
            rightCursor = start.X - 8f;
        }

        /// <summary>Draws the shared thin progress bar used by the status widget and popup.</summary>
        private static void DrawOverlayProcessProgress(ImDrawListPtr drawList, BackgroundProcess process,
            Vector2F min, Vector2F max)
        {
            float height = max.Y - min.Y;
            float radius = height * 0.5f;
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.SurfacePressed), radius);
            float width = max.X - min.X;
            if (width <= 2f)
            {
                return;
            }

            Vector4F fillColor = process.State == BackgroundProcessState.Paused
                ? EditorTheme.Warning
                : process.State == BackgroundProcessState.Failed
                    ? EditorTheme.Error
                    : process.State == BackgroundProcessState.Completed
                        ? EditorTheme.Success
                        : EditorTheme.AccentHover;
            float fillWidth;
            float offset = 0f;
            if (process.State == BackgroundProcessState.Completed)
            {
                fillWidth = width;
            }
            else if (process.Indeterminate && process.IsActive)
            {
                fillWidth = MathF.Max(6f, width * 0.14f);
                if (process.IsPaused)
                {
                    offset = width * 0.08f;
                }
                else
                {
                    float phase = (float) ((ImGui.GetTime() * 0.38) % 1.0);
                    offset = MathF.Max(0f, (width - fillWidth) * phase);
                }
            }
            else
            {
                fillWidth = MathF.Max(3f, width * Math.Clamp(process.Progress, 0f, 1f));
            }

            offset = Math.Clamp(offset, 0f, MathF.Max(0f, width - fillWidth));
            Vector2F fillMin = new Vector2F(min.X + offset, min.Y);
            Vector2F fillMax = new Vector2F(min.X + offset + fillWidth, max.Y);
            drawList.AddRectFilled(fillMin, fillMax, ImGui.GetColorU32(fillColor), radius);
        }

        /// <summary>Renders the anchored Processes popup listing every active process.</summary>
        private void RenderProcessPopup()
        {
            BackgroundProcessCenter center = SpaceWork?.BackgroundProcesses;
            if (center == null || !_processPopupOpen)
            {
                if (center == null)
                {
                    _processPopupOpen = false;
                }

                return;
            }

            List<BackgroundProcess> active = center.GetActive();
            if (active.Count == 0)
            {
                _processPopupOpen = false;
                return;
            }

            Vector2F viewportSize = EditorChromeLayout.GetWorkSize(SpaceWork.Viewport);
            Vector2F workPos = EditorChromeLayout.GetWorkPos(SpaceWork.Viewport);
            float width = Math.Clamp(viewportSize.X - 24f, 420f, 940f);
            float maxHeight = MathF.Max(190f, viewportSize.Y * 0.6f);
            float desiredHeight = 58f + (active.Count * 102f) + 10f;
            float height = MathF.Min(maxHeight, desiredHeight);
            float barTop = workPos.Y + viewportSize.Y - bottomMenuHeight - EditorChromeLayout.BottomGap;
            float x = workPos.X + ((viewportSize.X - width) * 0.5f);
            float y = MathF.Max(workPos.Y + 8f, barTop - height - 8f);

            ImGui.SetNextWindowPos(new Vector2F(x, y), ImGuiCond.Always);
            ImGui.SetNextWindowSize(new Vector2F(width, height), ImGuiCond.Always);
            if (_processPopupFocusPending)
            {
                ImGui.SetNextWindowFocus();
                _processPopupFocusPending = false;
            }

            ImGui.PushStyleColor(ImGuiCol.WindowBg, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.PopupBg, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.BorderStrong);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 12f);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1f);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(20f, 12f));
            ImGuiWindowFlags flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize |
                                     ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoCollapse |
                                     ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoScrollbar |
                                     ImGuiWindowFlags.NoScrollWithMouse;
            bool open = ImGui.Begin("##AlisProcessesPopup", flags);
            if (open)
            {
                RenderProcessPopupContent(center, active, width);
                if (ImGui.IsKeyPressed(ImGuiKey.Escape))
                {
                    _processPopupOpen = false;
                }
            }

            ImGui.End();
            ImGui.PopStyleVar(3);
            ImGui.PopStyleColor(3);
        }

        /// <summary>Draws the popup title, minimize button and scrollable process rows.</summary>
        private void RenderProcessPopupContent(BackgroundProcessCenter center, List<BackgroundProcess> active,
            float width)
        {
            float innerWidth = MathF.Max(120f, ImGui.GetContentRegionAvail().X);
            Vector2F contentStart = ImGui.GetCursorScreenPos();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            bool pushedFont = PushProcessesFont();
            Vector2F titleSize = EditorUi.MeasureText(Loc.T("Processes"));
            drawList.AddText(new Vector2F(contentStart.X + ((innerWidth - titleSize.X) * 0.5f), contentStart.Y),
                ImGui.GetColorU32(EditorTheme.TextSecondary), Loc.T("Processes"));
            if (pushedFont)
            {
                ImGui.PopFont();
            }

            Vector2F buttonMin = new Vector2F(contentStart.X + innerWidth - 22f, contentStart.Y - 1f);
            Vector2F buttonMax = new Vector2F(buttonMin.X + 22f, buttonMin.Y + 22f);
            ImGui.SetCursorScreenPos(buttonMin);
            bool minimizeClicked = ImGui.InvisibleButton("##ProcessesMinimize", new Vector2F(22f, 22f));
            bool minimizeHovered = ImGui.IsItemHovered();
            if (minimizeHovered)
            {
                drawList.AddRectFilled(buttonMin, buttonMax,
                    ImGui.GetColorU32(EditorTheme.SurfaceHover), 4f);
            }

            Vector2F minusCenter = new Vector2F(buttonMin.X + 11f, buttonMin.Y + 11f);
            drawList.AddLine(new Vector2F(minusCenter.X - 5f, minusCenter.Y),
                new Vector2F(minusCenter.X + 5f, minusCenter.Y),
                ImGui.GetColorU32(minimizeHovered ? TextBright : EditorTheme.TextSecondary), 1.5f);
            if (minimizeClicked)
            {
                _processPopupOpen = false;
            }

            ImGui.SetCursorScreenPos(new Vector2F(contentStart.X, contentStart.Y + 36f));
            float listHeight = MathF.Max(40f, ImGui.GetContentRegionAvail().Y);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(0f, 0f));
            ImGui.BeginChild("##ProcessesList", new Vector2F(innerWidth, listHeight), false,
                ImGuiWindowFlags.None);
            for (int i = 0; i < active.Count; i++)
            {
                RenderProcessRow(center, active[i], innerWidth);
            }

            ImGui.EndChild();
            ImGui.PopStyleVar();
            _ = width;
        }

        /// <summary>Draws one background process row with progress bar, pause control and detail lines.</summary>
        private void RenderProcessRow(BackgroundProcessCenter center, BackgroundProcess process, float width)
        {
            float rowWidth = MathF.Max(160f, width - 16f);
            Vector2F start = ImGui.GetCursorScreenPos();
            const float rowHeight = 98f;
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();

            bool pushedFont = PushProcessesFont();
            EditorUi.DrawTextEllipsized(drawList, process.Title, new Vector2F(start.X, start.Y + 1f),
                rowWidth - 36f, ImGui.GetColorU32(EditorTheme.TextPrimary));
            if (pushedFont)
            {
                ImGui.PopFont();
            }

            Vector2F trackMin = new Vector2F(start.X, start.Y + 34f);
            Vector2F trackMax = new Vector2F(start.X + MathF.Max(80f, rowWidth - 42f), trackMin.Y + 5f);
            DrawOverlayProcessProgress(drawList, process, trackMin, trackMax);

            if (process.CanPause && process.IsActive)
            {
                Vector2F pauseMin = new Vector2F(start.X + rowWidth - 26f, trackMin.Y - 10f);
                ImGui.SetCursorScreenPos(pauseMin);
                bool pauseClicked = ImGui.InvisibleButton("##ProcessPause" + process.Id, new Vector2F(24f, 24f));
                bool pauseHovered = ImGui.IsItemHovered();
                Vector2F centerPoint = new Vector2F(pauseMin.X + 12f, pauseMin.Y + 12f);
                drawList.AddCircleFilled(centerPoint, 12f,
                    ImGui.GetColorU32(pauseHovered ? EditorTheme.Selection : EditorTheme.SurfacePressed));
                string icon = process.IsPaused ? FontAwesome5.Play : FontAwesome5.Pause;
                EditorUi.DrawTextCentered(drawList, icon,
                    new Vector2F(centerPoint.X - 8f, centerPoint.Y - 8f),
                    new Vector2F(centerPoint.X + 8f, centerPoint.Y + 8f),
                    ImGui.GetColorU32(process.IsPaused ? EditorTheme.Warning : EditorTheme.TextPrimary));
                if (pauseHovered)
                {
                    ImGui.BeginTooltip();
                    ImGui.TextUnformatted(process.IsPaused ? Loc.T("Resume process") : Loc.T("Pause process"));
                    ImGui.EndTooltip();
                }

                if (pauseClicked)
                {
                    center.TogglePause(process.Id);
                }
            }
            else if (!process.IsActive)
            {
                Vector2F statusCenter = new Vector2F(start.X + rowWidth - 12f, start.Y + 26f);
                Vector4F statusColor = process.State == BackgroundProcessState.Completed
                    ? EditorTheme.Success
                    : process.State == BackgroundProcessState.Failed ? EditorTheme.Error : EditorTheme.TextMuted;
                string icon = process.State == BackgroundProcessState.Completed
                    ? FontAwesome5.Check
                    : process.State == BackgroundProcessState.Failed ? FontAwesome5.Times : FontAwesome5.Minus;
                EditorUi.DrawTextCentered(drawList, icon,
                    new Vector2F(statusCenter.X - 8f, statusCenter.Y - 8f),
                    new Vector2F(statusCenter.X + 8f, statusCenter.Y + 8f),
                    ImGui.GetColorU32(statusColor));
            }

            float statusY = trackMin.Y + 19f;
            if (!string.IsNullOrEmpty(process.Status))
            {
                EditorUi.DrawTextEllipsized(drawList, process.Status, new Vector2F(start.X, statusY),
                    rowWidth, ImGui.GetColorU32(process.IsPaused ? EditorTheme.Warning : EditorTheme.TextSecondary));
            }

            if (!string.IsNullOrEmpty(process.Detail))
            {
                EditorUi.DrawTextEllipsized(drawList, process.Detail, new Vector2F(start.X, statusY + 20f),
                    rowWidth, ImGui.GetColorU32(EditorTheme.TextMuted));
            }

            ImGui.SetCursorScreenPos(new Vector2F(start.X, start.Y + rowHeight));
            ImGui.Dummy(new Vector2F(1f, 1f));
        }

        /// <summary>Pushes the loaded 16px title font when available.</summary>
        private bool PushProcessesFont()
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
