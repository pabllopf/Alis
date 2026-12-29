// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:BottomMenu.cs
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
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Windows;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

using Alis.Core.Aspect.Data.Localization;

namespace Alis.App.Engine.Menus
{
    /// <summary>
    ///     Compact bottom tool window strip and editor status bar.
    /// </summary>
    public partial class BottomMenu : IMenu
    {
        /// <summary>
        ///     The bottom menu height
        /// </summary>
        internal readonly float bottomMenuHeight = EditorTheme.StatusBarHeight;

        /// <summary>
        /// The background
        /// </summary>
        private static readonly Vector4F BarBackground = EditorTheme.Background;
        /// <summary>
        /// The border
        /// </summary>
        private static readonly Vector4F BarBorder = EditorTheme.Border;
        /// <summary>
        /// The text primary
        /// </summary>
        private static readonly Vector4F TextBright = EditorTheme.TextPrimary;
        /// <summary>
        /// The text muted
        /// </summary>
        private static readonly Vector4F TextDim = EditorTheme.TextMuted;

        /// <summary>
        /// The empty
        /// </summary>
        private string _cachedGitPath = string.Empty;
        /// <summary>
        /// The cached git branch
        /// </summary>
        private string _cachedGitBranch = "No Git";
        /// <summary>
        /// The git refresh frame
        /// </summary>
        private int _gitRefreshFrame;

        /// <summary>
        ///     Initializes a new instance of the <see cref="BottomMenu" /> class
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        public BottomMenu(SpaceWork spaceWork) => SpaceWork = spaceWork;

        /// <summary>
        ///     Gets the value of the space work
        /// </summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>
        ///     Initializes this instance
        /// </summary>
        public void Initialize()
        {
        }

        /// <summary>
        ///     Updates this instance
        /// </summary>
        public void Update()
        {
        }

        /// <summary>
        ///     Renders the bottom status and tool window bar as a regular ImGui window.
        ///     Used by standalone render tests and tools.
        /// </summary>
        public void Render()
        {
            ApplyBottomMenuStyling();
            SetupNextWindowProperties();

            bool open = ImGui.Begin(Loc.T("Bottom Menu"), ImGuiWindowFlags.NoTitleBar |
                                                   ImGuiWindowFlags.NoResize |
                                                   ImGuiWindowFlags.NoMove |
                                                   ImGuiWindowFlags.NoScrollbar |
                                                   ImGuiWindowFlags.NoScrollWithMouse);
            if (open)
            {
                RenderMenuContent();
            }

            ImGui.End();
            ImGui.PopStyleVar(3);
            ImGui.PopStyleColor(3);
        }

        /// <summary>
        ///     Draws the status bar as a foreground overlay inside the main engine frame.
        ///     This avoids dock clipping and keeps the strip above the docked windows.
        /// </summary>
        public void RenderInline()
        {
            if (SpaceWork == null)
            {
                return;
            }

            Vector2F viewportSize = EditorChromeLayout.GetWorkSize(SpaceWork.Viewport);
            Vector2F workPos = EditorChromeLayout.GetWorkPos(SpaceWork.Viewport);
            float x = workPos.X;
            float width = viewportSize.X;
            float y = workPos.Y + viewportSize.Y - bottomMenuHeight - EditorChromeLayout.BottomGap;
            ImDrawListPtr drawList = ImGui.GetForegroundDrawList();

            drawList.AddRectFilled(new Vector2F(x, y), new Vector2F(x + width, y + bottomMenuHeight), ImGui.GetColorU32(BarBackground));
            drawList.AddLine(new Vector2F(x, y), new Vector2F(x + width, y), ImGui.GetColorU32(BarBorder), 1f);

            EditorState editor = SpaceWork.Editor;
            EditorToolWindowManager tools = SpaceWork.ToolWindows;
            float cursor = x + 4f;

            DrawOverlayToolButton(drawList, ref cursor, y, EditorToolWindowId.Console, FontAwesome5.Terminal, Loc.T("Run / Output console"));
            DrawOverlayToolButton(drawList, ref cursor, y, EditorToolWindowId.Assets, FontAwesome5.FolderOpen, Loc.T("Assets / Files"));
            DrawOverlayToolButton(drawList, ref cursor, y, EditorToolWindowId.AudioPlayer, FontAwesome5.Music, Loc.T("Audio Player & Mixer"));
            DrawOverlayToolButton(drawList, ref cursor, y, EditorToolWindowId.Changes, FontAwesome5.FileAlt, Loc.T("Git Changes"));
            DrawOverlayToolButton(drawList, ref cursor, y, EditorToolWindowId.History, FontAwesome5.History, Loc.T("Git History & Branches"));
            DrawOverlayToolButton(drawList, ref cursor, y, EditorToolWindowId.Export, FontAwesome5.FileExport, Loc.T("Export / Build"));

            DrawOverlaySeparator(drawList, ref cursor, y);

            if (editor != null)
            {
                DrawOverlayModeBadge(drawList, ref cursor, y, editor);
                DrawOverlayText(drawList, ref cursor, y, editor.Scene.Name, TextBright, 8f);
                DrawOverlaySeparator(drawList, ref cursor, y);
                DrawOverlayText(drawList, ref cursor, y, Loc.F("{0} objects", editor.Scene.Objects.Count), TextDim, 8f);
                DrawOverlaySeparator(drawList, ref cursor, y);
                DrawOverlayText(drawList, ref cursor, y, Loc.F("{0} joints", editor.Scene.Joints.Count), TextDim, 4f);
            }

            ConsoleMetrics metrics = SpaceWork.ConsoleWindow != null ? SpaceWork.ConsoleWindow.Metrics : default;
            float rightCursor = x + width - 6f;

            string branchText = $"{FontAwesome5.CodeBranch} {ResolveBranch()}";
            Vector2F branchSize = MeasureOverlayText(branchText);
            rightCursor -= branchSize.X;
            Vector2F branchPos = new Vector2F(rightCursor, y + (bottomMenuHeight - branchSize.Y) * 0.5f);
            Vector2F branchMin = new Vector2F(branchPos.X - 3f, branchPos.Y - 2f);
            Vector2F branchMax = new Vector2F(branchPos.X + branchSize.X + 3f, branchPos.Y + branchSize.Y + 2f);
            bool branchHovered = ImGui.IsMouseHoveringRect(branchMin, branchMax);
            drawList.AddText(branchPos, ImGui.GetColorU32(branchHovered ? EditorTheme.AccentHover : EditorTheme.Info), branchText);
            if (branchHovered)
            {
                DrawOverlayTooltip(drawList, branchMin, branchMax, Loc.T("Open Git history and branches"), y);
                if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
                {
                    SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.History);
                }
            }

            rightCursor -= 8f;

            DrawOverlaySeparatorRight(drawList, ref rightCursor, y);

            string fpsText = $"{ImGui.GetIo().Framerate:0} FPS";
            Vector2F fpsSize = MeasureOverlayText(fpsText);
            rightCursor -= fpsSize.X;
            drawList.AddText(new Vector2F(rightCursor, y + (bottomMenuHeight - fpsSize.Y) * 0.5f), ImGui.GetColorU32(TextDim), fpsText);
            rightCursor -= 8f;

            DrawOverlaySeparatorRight(drawList, ref rightCursor, y);

            DrawOverlayStatusButton(drawList, ref rightCursor, y, x, width, $"{FontAwesome5.Terminal} {metrics.Total}",
                EditorTheme.TextSecondary, Loc.T("Open console (all output)"), tools, SpaceWork.ConsoleWindow, ConsoleFilter.All);
            DrawOverlayStatusButton(drawList, ref rightCursor, y, x, width, $"{FontAwesome5.ExclamationTriangle} {metrics.Warnings}",
                EditorTheme.Warning, Loc.T("Open console filtered to warnings"), tools, SpaceWork.ConsoleWindow, ConsoleFilter.Warnings);
            DrawOverlayStatusButton(drawList, ref rightCursor, y, x, width, $"{FontAwesome5.TimesCircle} {metrics.Errors}",
                EditorTheme.Error, Loc.T("Open console filtered to errors"), tools, SpaceWork.ConsoleWindow, ConsoleFilter.Errors);
            LastErrorsButtonMinX = rightCursor + 5f;
            DrawOverlayProcessWidget(drawList, ref rightCursor, y, cursor);
            RenderProcessPopup();
        }


        /// <summary>
        /// Measures the overlay text using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The vector</returns>
        private static Vector2F MeasureOverlayText(string text)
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
        /// Draws the overlay tool button using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="cursor">The cursor</param>
        /// <param name="y">The </param>
        /// <param name="id">The id</param>
        /// <param name="icon">The icon</param>
        /// <param name="tooltip">The tooltip</param>
        private void DrawOverlayToolButton(ImDrawListPtr drawList, ref float cursor, float y, EditorToolWindowId id, string icon, string tooltip)
        {
            EditorToolWindowManager tools = SpaceWork?.ToolWindows;
            bool visible = tools == null || tools.IsVisible(id);
            Vector2F min = new Vector2F(cursor, y + 3f);
            Vector2F max = new Vector2F(cursor + 28f, y + 23f);
            bool hovered = ImGui.IsMouseHoveringRect(min, max);
            Vector4F background = hovered
                ? EditorTheme.SurfaceHover
                : visible ? EditorTheme.Surface : EditorTheme.Background;
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(background), 3f);
            Vector2F iconSize = MeasureOverlayText(icon);
            Vector2F iconPos = new Vector2F(min.X + (28f - iconSize.X) * 0.5f, min.Y + (20f - iconSize.Y) * 0.5f);
            drawList.AddText(iconPos, ImGui.GetColorU32(visible ? TextBright : EditorTheme.TextDisabled), icon);

            if (hovered)
            {
                DrawOverlayTooltip(drawList, min, max, tooltip + " " + Loc.T("(Shift+click to hide)"), y);
                if (ImGui.IsMouseClicked(ImGuiMouseButton.Left) && tools != null)
                {
                    if (ImGui.GetIo().KeyShift)
                    {
                        tools.Hide(id);
                    }
                    else
                    {
                        tools.ShowAndFocus(id);
                    }
                }
            }

            cursor += 32f;
        }

        /// <summary>
        /// Draws the overlay status button using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="rightCursor">The right cursor</param>
        /// <param name="y">The </param>
        /// <param name="barStart">The bar start</param>
        /// <param name="barWidth">The bar width</param>
        /// <param name="text">The text</param>
        /// <param name="color">The color</param>
        /// <param name="tooltip">The tooltip</param>
        /// <param name="tools">The tools</param>
        /// <param name="consoleWindow">The console window</param>
        /// <param name="filter">The filter</param>
        private static void DrawOverlayStatusButton(ImDrawListPtr drawList, ref float rightCursor, float y, float barStart, float barWidth,
            string text, Vector4F color, string tooltip, EditorToolWindowManager tools, ConsoleWindow consoleWindow, ConsoleFilter filter)
        {
            Vector2F size = MeasureOverlayText(text);
            float width = size.X + 12f;
            Vector2F min = new Vector2F(rightCursor - width, y + 3f);
            Vector2F max = new Vector2F(rightCursor, y + 23f);
            bool hovered = ImGui.IsMouseHoveringRect(min, max);
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.WithAlpha(color, hovered ? 0.30f : 0.12f)), 3f);
            drawList.AddText(new Vector2F(min.X + 6f, min.Y + (20f - size.Y) * 0.5f), ImGui.GetColorU32(color), text);

            if (hovered)
            {
                DrawOverlayTooltip(drawList, min, max, tooltip, y);
                if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
                {
                    if (consoleWindow != null)
                    {
                        consoleWindow.SetFilter(filter);
                    }

                    tools?.ShowAndFocus(EditorToolWindowId.Console);
                }
            }

            rightCursor -= width + 5f;
            _ = barStart;
            _ = barWidth;
        }

        /// <summary>
        /// Draws the overlay mode badge using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="cursor">The cursor</param>
        /// <param name="y">The </param>
        /// <param name="editor">The editor</param>
        private static void DrawOverlayModeBadge(ImDrawListPtr drawList, ref float cursor, float y, EditorState editor)
        {
            string mode;
            Vector4F color;
            if (!editor.IsPlaying)
            {
                mode = Loc.T("EDIT");
                color = EditorTheme.TextSecondary;
            }
            else if (editor.IsPaused)
            {
                mode = Loc.T("PAUSED");
                color = EditorTheme.Warning;
            }
            else
            {
                mode = Loc.T("PLAYING");
                color = EditorTheme.Success;
            }

            string text = $"{FontAwesome5.Circle} {mode}";
            Vector2F size = MeasureOverlayText(text);
            float width = size.X + 12f;
            Vector2F min = new Vector2F(cursor, y + 3f);
            Vector2F max = new Vector2F(cursor + width, y + 23f);
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.WithAlpha(color, 0.18f)), 3f);
            drawList.AddText(new Vector2F(min.X + 6f, min.Y + (20f - size.Y) * 0.5f), ImGui.GetColorU32(color), text);
            cursor += width + 6f;
        }

        /// <summary>
        /// Draws the overlay text using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="cursor">The cursor</param>
        /// <param name="y">The </param>
        /// <param name="text">The text</param>
        /// <param name="color">The color</param>
        /// <param name="pad">The pad</param>
        private static void DrawOverlayText(ImDrawListPtr drawList, ref float cursor, float y, string text, Vector4F color, float pad)
        {
            Vector2F size = MeasureOverlayText(text);
            drawList.AddText(new Vector2F(cursor, y + (26f - size.Y) * 0.5f), ImGui.GetColorU32(color), text);
            cursor += size.X + pad;
        }

        /// <summary>
        /// Draws the overlay separator using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="cursor">The cursor</param>
        /// <param name="y">The </param>
        private static void DrawOverlaySeparator(ImDrawListPtr drawList, ref float cursor, float y)
        {
            cursor += 4f;
            drawList.AddLine(new Vector2F(cursor, y + 6f), new Vector2F(cursor, y + 20f), ImGui.GetColorU32(BarBorder), 1f);
            cursor += 8f;
        }

        /// <summary>
        /// Draws the overlay separator right using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="rightCursor">The right cursor</param>
        /// <param name="y">The </param>
        private static void DrawOverlaySeparatorRight(ImDrawListPtr drawList, ref float rightCursor, float y)
        {
            rightCursor -= 4f;
            drawList.AddLine(new Vector2F(rightCursor, y + 6f), new Vector2F(rightCursor, y + 20f), ImGui.GetColorU32(BarBorder), 1f);
            rightCursor -= 8f;
        }

        /// <summary>
        /// Draws the overlay tooltip using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="text">The text</param>
        /// <param name="barY">The bar</param>
        private static void DrawOverlayTooltip(ImDrawListPtr drawList, Vector2F min, Vector2F max, string text, float barY)
        {
            Vector2F size = MeasureOverlayText(text);
            float boxWidth = size.X + 12f;
            float boxHeight = size.Y + 8f;
            float tipX = Math.Clamp(min.X, 4f, MathF.Max(4f, ImGui.GetIo().DisplaySize.X - boxWidth - 4f));
            float tipY = MathF.Max(4f, barY - boxHeight - 4f);
            Vector2F boxMin = new Vector2F(tipX, tipY);
            Vector2F boxMax = new Vector2F(tipX + boxWidth, tipY + boxHeight);
            drawList.AddRectFilled(boxMin, boxMax, ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.Background, 0.96f)), 3f);
            drawList.AddRect(boxMin, boxMax, ImGui.GetColorU32(BarBorder), 3f, ImDrawFlags.None, 1f);
            drawList.AddText(new Vector2F(boxMin.X + 6f, boxMin.Y + 4f), ImGui.GetColorU32(TextBright), text);
            _ = max;
        }

        /// <summary>
        /// Draws the mode badge widget using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        private static void DrawModeBadgeWidget(EditorState editor)
        {
            string mode;
            Vector4F color;
            if (!editor.IsPlaying)
            {
                mode = Loc.T("EDIT");
                color = EditorTheme.TextSecondary;
            }
            else if (editor.IsPaused)
            {
                mode = Loc.T("PAUSED");
                color = EditorTheme.Warning;
            }
            else
            {
                mode = Loc.T("PLAYING");
                color = EditorTheme.Success;
            }

            ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.WithAlpha(color, 0.20f));
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.WithAlpha(color, 0.30f));
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, EditorTheme.WithAlpha(color, 0.40f));
            ImGui.PushStyleColor(ImGuiCol.Text, color);
            ImGui.Button($"{FontAwesome5.Circle} {mode}##bottomMode", new Vector2F(72f, 20f));
            ImGui.PopStyleColor(4);
        }

        /// <summary>
        /// Pushes the status button style using the specified color
        /// </summary>
        /// <param name="color">The color</param>
        private static void PushStatusButtonStyle(Vector4F color)
        {
            ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.WithAlpha(color, 0.10f));
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.WithAlpha(color, 0.22f));
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, EditorTheme.WithAlpha(color, 0.30f));
        }

        /// <summary>
        /// Renders the menu content
        /// </summary>
        private void RenderMenuContent()
        {
            EditorState editor = SpaceWork?.Editor;
            EditorToolWindowManager tools = SpaceWork?.ToolWindows;

            DrawToolButton(EditorToolWindowId.Console, FontAwesome5.Terminal, Loc.T("Run / Output console"));
            DrawToolButton(EditorToolWindowId.Assets, FontAwesome5.FolderOpen, Loc.T("Assets / Files"));
            DrawToolButton(EditorToolWindowId.AudioPlayer, FontAwesome5.Music, Loc.T("Audio Player & Mixer"));
            DrawToolButton(EditorToolWindowId.Changes, FontAwesome5.FileAlt, Loc.T("Git Changes"));
            DrawToolButton(EditorToolWindowId.History, FontAwesome5.History, Loc.T("Git History & Branches"));
            DrawToolButton(EditorToolWindowId.Export, FontAwesome5.FileExport, Loc.T("Export / Build"));

            if (editor != null)
            {
                ImGui.SameLine();
                ImGui.TextDisabled("|");
                ImGui.SameLine();
                DrawModeBadgeWidget(editor);
                ImGui.SameLine();
                ImGui.TextUnformatted($"{editor.Scene.Name}");
                ImGui.SameLine();
                ImGui.TextDisabled("|");
                ImGui.SameLine();
                ImGui.TextUnformatted(Loc.F("{0} objects", editor.Scene.Objects.Count));
                ImGui.SameLine();
                ImGui.TextDisabled("|");
                ImGui.SameLine();
                ImGui.TextUnformatted(Loc.F("{0} joints", editor.Scene.Joints.Count));
            }

            ConsoleWindow consoleWindow = SpaceWork?.ConsoleWindow;
            ConsoleMetrics metrics = consoleWindow != null ? consoleWindow.Metrics : default;
            float rightStart = ImGui.GetWindowWidth() - 330f;
            ImGui.SameLine(MathF.Max(ImGui.GetCursorPosX() + 8f, rightStart));

            PushStatusButtonStyle(EditorTheme.Error);
            if (ImGui.SmallButton($"{FontAwesome5.TimesCircle} {metrics.Errors}##bottomErrors"))
            {
                OpenConsoleFilter(tools, consoleWindow, ConsoleFilter.Errors);
            }

            ImGui.PopStyleColor(3);
            ImGui.SameLine();
            PushStatusButtonStyle(EditorTheme.Warning);
            if (ImGui.SmallButton($"{FontAwesome5.ExclamationTriangle} {metrics.Warnings}##bottomWarnings"))
            {
                OpenConsoleFilter(tools, consoleWindow, ConsoleFilter.Warnings);
            }

            ImGui.PopStyleColor(3);
            ImGui.SameLine();
            PushStatusButtonStyle(EditorTheme.TextSecondary);
            if (ImGui.SmallButton($"{FontAwesome5.Terminal} {metrics.Total}##bottomLogCount"))
            {
                OpenConsoleFilter(tools, consoleWindow, ConsoleFilter.All);
            }

            ImGui.PopStyleColor(3);
            ImGui.SameLine();
            ImGui.TextDisabled("|");
            ImGui.SameLine();
            ImGui.TextUnformatted($"{ImGui.GetIo().Framerate:0} FPS");
            ImGui.SameLine();
            ImGui.TextDisabled("|");
            ImGui.SameLine();
            ImGui.TextColored(EditorTheme.Info, $"{FontAwesome5.CodeBranch} {ResolveBranch()}");
        }

        /// <summary>
        /// Draws the tool button using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="icon">The icon</param>
        /// <param name="label">The label</param>
        private void DrawToolButton(EditorToolWindowId id, string icon, string label)
        {
            EditorToolWindowManager tools = SpaceWork?.ToolWindows;
            bool visible = tools == null || tools.IsVisible(id);
            ImGui.PushStyleColor(ImGuiCol.Button, visible ? EditorTheme.Surface : EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.SurfaceHover);
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, EditorTheme.Selection);
            ImGui.PushStyleColor(ImGuiCol.Text, visible ? TextBright : EditorTheme.TextDisabled);
            bool clicked = ImGui.Button($"{icon}##bottomTool{id}", new Vector2F(28f, 20f));
            bool hovered = ImGui.IsItemHovered();
            ImGui.PopStyleColor(4);

            if (clicked && tools != null)
            {
                if (ImGui.GetIo().KeyShift)
                {
                    tools.Hide(id);
                }
                else
                {
                    tools.ShowAndFocus(id);
                }
            }

            if (hovered)
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(label + " " + Loc.T("(Shift+click to hide)"));
                ImGui.EndTooltip();
            }

            ImGui.SameLine();
        }

        /// <summary>
        /// Opens the console filter using the specified tools
        /// </summary>
        /// <param name="tools">The tools</param>
        /// <param name="consoleWindow">The console window</param>
        /// <param name="filter">The filter</param>
        private static void OpenConsoleFilter(EditorToolWindowManager tools, ConsoleWindow consoleWindow, ConsoleFilter filter)
        {
            if (consoleWindow != null)
            {
                consoleWindow.SetFilter(filter);
            }

            tools?.ShowAndFocus(EditorToolWindowId.Console);
        }

        /// <summary>
        /// Resolves the branch
        /// </summary>
        /// <returns>The cached git branch</returns>
        private string ResolveBranch()
        {
            string path = SpaceWork != null ? SpaceWork.Project.Path ?? string.Empty : string.Empty;
            int frame = ImGui.GetFrameCount();
            if (!string.Equals(path, _cachedGitPath, StringComparison.Ordinal) || frame - _gitRefreshFrame > 120)
            {
                _cachedGitPath = path;
                _cachedGitBranch = EditorProjectInfo.ResolveGitBranch(path);
                _gitRefreshFrame = frame;
            }

            return _cachedGitBranch;
        }

        /// <summary>
        /// Applies the bottom menu styling
        /// </summary>
        private static void ApplyBottomMenuStyling()
        {
            ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.FrameBg, EditorTheme.Panel);
            ImGui.PushStyleColor(ImGuiCol.WindowBg, EditorTheme.Background);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0.0f);
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2F(4, 3));
            ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0.0f);
        }

        /// <summary>
        /// Setup the next window properties
        /// </summary>
        internal void SetupNextWindowProperties()
        {
            Vector2F viewportSize = EditorChromeLayout.GetWorkSize(SpaceWork.Viewport);
            Vector2F workPos = EditorChromeLayout.GetWorkPos(SpaceWork.Viewport);
            Vector2F menuSize = new Vector2F(viewportSize.X, bottomMenuHeight);
            float y = workPos.Y + viewportSize.Y - bottomMenuHeight - EditorChromeLayout.BottomGap;
            ImGui.SetNextWindowPos(new Vector2F(workPos.X, y));
            ImGui.SetNextWindowSize(menuSize);
        }

        /// <summary>
        ///     Starts this instance
        /// </summary>
        public void Start()
        {
        }
    }
}
