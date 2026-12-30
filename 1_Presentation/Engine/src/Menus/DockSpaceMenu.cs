// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:DockSpaceMenu.cs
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
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Export;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Logging;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Menus
{
    /// <summary>
    ///     The dock space menu class
    /// </summary>
    /// <seealso cref="IMenu" />
    internal class DockSpaceMenu : IMenu
    {
        /// <summary>Currently selected build/export target id shown in the top bar.</summary>
        private string _selectedTargetId = string.Empty;

        /// <summary>
        ///     Initializes a new instance of the <see cref="DockSpaceMenu" /> class
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        public DockSpaceMenu(SpaceWork spaceWork) => SpaceWork = spaceWork;

        /// <summary>
        ///     Gets the value of the top menu
        /// </summary>
        internal TopMenu TopMenu { get; }

        /// <summary>Gets the currently selected export target, defaulting to the host target.</summary>
        internal EngineExportTarget SelectedTarget => ResolveSelectedTarget();

        /// <summary>Gets the currently selected export target identifier.</summary>
        internal string SelectedTargetId => SelectedTarget?.Id ?? string.Empty;

        /// <summary>Gets the run configuration label shown next to the rocket icon.</summary>
        internal string RunConfigurationLabel => BuildRunConfigurationLabel();

        /// <summary>Selects an export target for toolbar build/run.</summary>
        internal void SelectTarget(string targetId)
        {
            EngineExportTarget target = EngineExportService.FindTarget(targetId);
            if (target != null)
            {
                _selectedTargetId = target.Id;
            }
        }


        /// <summary>
        ///     Gets or sets the value of the top menu mac
        /// </summary>
        public TopMenuMac TopMenuMac { get; set; }

        /// <summary>
        ///     Initializes this instance
        /// </summary>
        public void Initialize()
        {
        }

        /// <summary>Height of the compact full-width play/build toolbar row.</summary>
        internal const float ControlBarHeight = 28f;

        /// <summary>Vertical padding inside the compact control bar window.</summary>
        internal const float ControlBarVerticalPadding = 4f;

        /// <summary>Gets whether the application menus and controls use two in-window rows.</summary>
        internal bool UsesTwoRowTopBar
        {
            get
            {
                TopMenuMac menuMac = SpaceWork?.TopMenuMac;
                return menuMac == null || menuMac.ShouldUseInWindowMenuBar;
            }
        }

        /// <summary>Gets the combined height reserved by the top chrome rows.</summary>
        internal float TopRowsHeight => (UsesTwoRowTopBar
            ? (SpaceWork?.TopMenu?.LastMenuBarHeight ?? TopMenu.MinimumMenuBarHeight)
            : 0f) + ControlBarHeight;

        /// <summary>Gets whether the separate control bar window rendered on the last update.</summary>
        internal bool ControlBarRenderedLastFrame { get; private set; }

        /// <summary>Gets the screen-space position of the control bar rendered on the last update.</summary>
        internal Vector2F LastControlBarPos { get; private set; }

        /// <summary>Gets the size of the control bar rendered on the last update.</summary>
        internal Vector2F LastControlBarSize { get; private set; }

        /// <summary>
        ///     Updates this instance
        /// </summary>
        public void Update()
        {
            if (UsesTwoRowTopBar)
            {
                SpaceWork?.TopMenu?.Render();
                float menuBarHeight = SpaceWork?.TopMenu?.LastMenuBarHeight ?? TopMenu.MinimumMenuBarHeight;
                RenderControlBarWindow(menuBarHeight);
                return;
            }

            // Native macOS windowed mode keeps the system menu bar; only the full-width
            // play/build toolbar is drawn inside the window at the content origin.
            RenderControlBarWindow(0f);
        }

        /// <summary>Renders the play/build toolbar in its own non-docked fixed window.</summary>
        private void RenderControlBarWindow(float topInset)
        {
            ControlBarRenderedLastFrame = false;
            if (SpaceWork?.Viewport == null)
            {
                return;
            }

            Vector2F viewportPos = EditorChromeLayout.GetWorkPos(SpaceWork.Viewport);
            Vector2F viewportSize = EditorChromeLayout.GetWorkSize(SpaceWork.Viewport);
            Vector2F barPos = new Vector2F(viewportPos.X, viewportPos.Y + MathF.Max(0f, topInset));
            Vector2F barSize = new Vector2F(MathF.Max(1f, viewportSize.X), ControlBarHeight);
            LastControlBarPos = barPos;
            LastControlBarSize = barSize;
            if (SpaceWork.Viewport.NativePtr != IntPtr.Zero && SpaceWork.Viewport.Id != 0)
            {
                ImGui.SetNextWindowViewport(SpaceWork.Viewport.Id);
            }

            ImGui.SetNextWindowPos(barPos, ImGuiCond.Always);
            ImGui.SetNextWindowSize(barSize, ImGuiCond.Always);
            ImGui.PushStyleColor(ImGuiCol.WindowBg, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.Border);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1f);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 0f);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(0f, ControlBarVerticalPadding));
            ImGui.PushStyleVar(ImGuiStyleVar.WindowMinSize, new Vector2F(1f, 1f));
            bool open = ImGui.Begin("##EditorTopControlBar", ImGuiWindowFlags.NoTitleBar |
                                                                  ImGuiWindowFlags.NoResize |
                                                                  ImGuiWindowFlags.NoMove |
                                                                  ImGuiWindowFlags.NoCollapse |
                                                                  ImGuiWindowFlags.NoScrollbar |
                                                                  ImGuiWindowFlags.NoScrollWithMouse |
                                                                  ImGuiWindowFlags.NoSavedSettings |
                                                                  ImGuiWindowFlags.NoDocking |
                                                                  ImGuiWindowFlags.NoNavFocus);
            if (open)
            {
                ControlBarRenderedLastFrame = true;
                LastControlBarPos = ImGui.GetWindowPos();
                LastControlBarSize = ImGui.GetWindowSize();
                ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Background);
                ImGui.PushStyleColor(ImGuiCol.FrameBg, EditorTheme.Background);
                ImGui.PushStyleColor(ImGuiCol.WindowBg, EditorTheme.Background);
                ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);
                ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
                ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2F(6f, 3f));
                RenderControlButtons();
                ImGui.PopStyleVar(3);
                ImGui.PopStyleColor(3);
            }

            ImGui.End();
            ImGui.PopStyleVar(4);
            ImGui.PopStyleColor(2);
        }

        /// <summary>
        /// Renders this instance
        /// </summary>
        public void Render()
        {
            
        }

        /// <summary>
        ///     Renders the menu bar content.
        /// </summary>
        private void RenderMenuBarContent()
        {
            RenderControlButtons();
        }

        /// <summary>
        ///     Renders the editor application menus inside the window bar on hosts without a
        ///     native macOS global menu (Windows, Linux and web).
        /// </summary>
        private void RenderTopMenuItems()
        {
            TopMenuMac menuMac = SpaceWork?.TopMenuMac;
            if ((menuMac != null && !menuMac.ShouldUseInWindowMenuBar) || SpaceWork?.TopMenu == null)
            {
                return;
            }

            SpaceWork.TopMenu.RenderMenuBarItems();
            ImGui.Separator();
            ImGui.SameLine();
        }

        /// <summary>
        ///     Draws the same square vector stop glyph used by the audio/video transport controls
        ///     centered inside the top-bar Stop button.
        /// </summary>
        private static void DrawTopBarStopIcon(Vector2F buttonMin, Vector2F buttonMax, Vector4F colorValue)
        {
            const float iconSide = 10f;
            Vector2F center = new Vector2F((buttonMin.X + buttonMax.X) * 0.5f,
                (buttonMin.Y + buttonMax.Y) * 0.5f);
            Vector2F iconMin = new Vector2F(center.X - (iconSide * 0.5f), center.Y - (iconSide * 0.5f));
            Vector2F iconMax = new Vector2F(center.X + (iconSide * 0.5f), center.Y + (iconSide * 0.5f));
            EditorIcons.Draw(ImGui.GetWindowDrawList(), EditorIconKind.Stop, iconMin, iconMax,
                ImGui.GetColorU32(colorValue));
        }

        /// <summary>
        /// Shifts the color using the specified color
        /// </summary>
        /// <param name="color">The color</param>
        /// <param name="delta">The delta</param>
        /// <returns>The vector</returns>
        private static Vector4F ShiftColor(Vector4F color, float delta)
        {
            return new Vector4F(
                Math.Clamp(color.X + delta, 0f, 1f),
                Math.Clamp(color.Y + delta, 0f, 1f),
                Math.Clamp(color.Z + delta, 0f, 1f),
                color.W);
        }

        /// <summary>
        /// Renders the playback button using the specified label
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="size">The size</param>
        /// <param name="background">The background</param>
        /// <param name="hovered">The hovered</param>
        /// <param name="pressed">The pressed</param>
        /// <param name="iconColor">The icon color</param>
        /// <returns>The clicked</returns>
        private static bool RenderPlaybackButton(string label, Vector2F size, Vector4F background,
            Vector4F hovered, Vector4F pressed, Vector4F iconColor)
        {
            ImGui.PushStyleColor(ImGuiCol.Button, background);
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, hovered);
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, pressed);
            ImGui.PushStyleColor(ImGuiCol.Text, iconColor);
            bool clicked = ImGui.Button(label, size);
            ImGui.PopStyleColor(4);
            return clicked;
        }

        /// <summary>
        ///     Renders the centered playback controls and the project/tool toolbar on the right.
        /// </summary>
        private void RenderControlButtons()
        {
            const float buttonWidth = 28f;
            const float buttonHeight = 20f;
            const float spacing = 4f;
            float totalWidth = (buttonWidth * 3f) + (spacing * 2f);
            float controlOffset = MathF.Max(0f, (ImGui.GetWindowWidth() - totalWidth) * 0.5f);
            ImGui.SetCursorPosX(controlOffset);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3f);

            EditorState playbackEditor = SpaceWork?.Editor;
            bool playing = playbackEditor != null && playbackEditor.IsPlaying;
            bool paused = playing && playbackEditor.IsPaused;
            bool running = playing && !paused;
            Vector2F buttonSize = new Vector2F(buttonWidth, buttonHeight);

            Vector4F playBackground = playing ? EditorTheme.Success : EditorTheme.Surface;
            if (RenderPlaybackButton($"{FontAwesome5.Play}##TopBarPlay", buttonSize,
                    playBackground,
                    playing ? ShiftColor(EditorTheme.Success, 0.08f) : EditorTheme.SurfaceHover,
                    playing ? ShiftColor(EditorTheme.Success, -0.08f) : EditorTheme.SurfacePressed,
                    playing ? EditorTheme.TextPrimary : EditorTheme.Success))
            {
                SpaceWork?.PlayAndFocusGame();
                Logger.Info("Playing...");
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T("Play"));
            }

            ImGui.SameLine(0f, spacing);
            Vector4F stopStateColor = running ? EditorTheme.Error : paused ? EditorTheme.Warning : EditorTheme.Surface;
            bool stopStateActive = running || paused;
            if (RenderPlaybackButton("##TopBarStop", buttonSize,
                    stopStateColor,
                    stopStateActive ? ShiftColor(stopStateColor, 0.08f) : EditorTheme.SurfaceHover,
                    stopStateActive ? ShiftColor(stopStateColor, -0.08f) : EditorTheme.SurfacePressed,
                    stopStateActive ? EditorTheme.TextPrimary : EditorTheme.Error))
            {
                SpaceWork?.Editor?.StopAtCurrentFrame();
                Logger.Info("Stopped at current frame.");
            }

            bool stopHovered = ImGui.IsItemHovered();
            bool stopHeld = ImGui.IsItemActive();
            DrawTopBarStopIcon(ImGui.GetItemRectMin(), ImGui.GetItemRectMax(),
                stopStateActive || stopHovered || stopHeld ? EditorTheme.TextPrimary : EditorTheme.Error);

            if (stopHovered)
            {
                ImGui.SetTooltip(Loc.T("Stop"));
            }

            ImGui.SameLine(0f, spacing);
            Vector4F resetBackground = playing ? EditorTheme.Accent : EditorTheme.Surface;
            if (RenderPlaybackButton($"{FontAwesome5.RedoAlt}##TopBarReset", buttonSize,
                    resetBackground,
                    playing ? ShiftColor(EditorTheme.Accent, 0.08f) : EditorTheme.SurfaceHover,
                    playing ? ShiftColor(EditorTheme.Accent, -0.08f) : EditorTheme.SurfacePressed,
                    playing ? EditorTheme.TextPrimary : EditorTheme.Accent))
            {
                SpaceWork?.ResetPlayAndFocusGame();
                Logger.Info("Play mode reset.");
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T("Reset Play"));
            }

            ImGui.PopStyleVar();

            EngineExportTarget target = ResolveSelectedTarget();
            string targetLabel = FormatTargetLabel(target);
            string runLabel = BuildRunConfigurationLabel();
            float iconWidth = 18f;
            float targetWidth = MathF.Max(70f, MathF.Min(130f, EditorUi.MeasureText(targetLabel).X + 16f));
            float runWidth = MathF.Max(90f, MathF.Min(170f, EditorUi.MeasureText(" " + runLabel).X + 26f));
            const float separatorWidth = 4f;
            float rightWidth = (iconWidth * 7f) + separatorWidth + targetWidth + runWidth + (spacing * 9f);
            float centerEndX = controlOffset + totalWidth;
            float rightStart = MathF.Max(centerEndX + 14f, ImGui.GetWindowWidth() - rightWidth - 12f);
            ImGui.SameLine(rightStart);
            RenderRightToolbar(target, targetLabel, runLabel, iconWidth, targetWidth, runWidth, separatorWidth, buttonHeight, spacing);
        }

        /// <summary>Renders the Rider-style build, target, run, debug, search and settings toolbar group.</summary>
        private void RenderRightToolbar(EngineExportTarget target, string targetLabel, string runLabel, float iconWidth,
            float targetWidth, float runWidth, float separatorWidth, float iconHeight, float spacing)
        {
            ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.SurfaceHover);
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, EditorTheme.SurfacePressed);
            ImGui.PushStyleColor(ImGuiCol.FrameBg, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, EditorTheme.SurfaceHover);
            ImGui.PushStyleColor(ImGuiCol.FrameBgActive, EditorTheme.SurfacePressed);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3f);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);

            if (ImGui.Button($"{FontAwesome5.Hammer}##TopBarBuild", new Vector2F(iconWidth, iconHeight)))
            {
                TopMenuAction.ExecuteMenuAction("Build Profiles");
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T("Build Profiles"));
            }

            ImGui.SameLine(0f, spacing);
            ImGui.SetNextItemWidth(targetWidth);
            if (ImGui.BeginCombo("##TopBarTarget", targetLabel))
            {
                IReadOnlyList<EngineExportTarget> targets = EngineExportService.GetTargets();
                for (int i = 0; i < targets.Count; i++)
                {
                    EngineExportTarget candidate = targets[i];
                    string label = FormatTargetLabel(candidate);
                    if (ImGui.Selectable(label + "##TopBarTargetItem" + candidate.Id,
                            string.Equals(candidate.Id, target.Id, StringComparison.OrdinalIgnoreCase)))
                    {
                        SelectTarget(candidate.Id);
                        Logger.Info("Target: " + label);
                    }
                }

                ImGui.EndCombo();
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(target.Description);
            }

            ImGui.SameLine(0f, spacing);
            ImGui.SetNextItemWidth(runWidth);
            if (ImGui.BeginCombo("##TopBarRunConfiguration", $"{FontAwesome5.Rocket} {runLabel}"))
            {
                _ = ImGui.Selectable($"{FontAwesome5.Rocket} {runLabel}##TopBarRunConfigurationCurrent", true);
                ImGui.Separator();
                string sceneName = SpaceWork?.Editor?.Scene?.Name ?? string.Empty;
                ImGui.TextDisabled(Loc.T("Scene") + ": " + sceneName);
                ImGui.EndCombo();
            }

            ImGui.SameLine(0f, spacing);
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Success);
            if (ImGui.Button($"{FontAwesome5.Play}##TopBarRun", new Vector2F(iconWidth, iconHeight)))
            {
                TopMenuAction.ExecuteMenuAction("Build And Run");
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T("Build And Run"));
            }

            ImGui.SameLine(0f, spacing);
            if (ImGui.Button($"{FontAwesome5.Bug}##TopBarDebug", new Vector2F(iconWidth, iconHeight)))
            {
                TopMenuAction.ExecuteMenuAction("Build And Run");
                TopMenuAction.ExecuteMenuAction("Console");
                Logger.Info("Debugging...");
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T("Debug"));
            }

            ImGui.PopStyleColor();
            ImGui.SameLine(0f, spacing);
            if (ImGui.Button($"{FontAwesome5.EllipsisV}##TopBarMore", new Vector2F(iconWidth, iconHeight)))
            {
                ImGui.OpenPopup("##TopBarMoreMenu");
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T("More"));
            }

            if (ImGui.BeginPopup("##TopBarMoreMenu"))
            {
                if (ImGui.Selectable(Loc.T("Save") + "##TopBarMoreSave"))
                {
                    TopMenuAction.ExecuteMenuAction("Save");
                }

                if (ImGui.Selectable(Loc.T("Build Profiles") + "##TopBarMoreBuild"))
                {
                    TopMenuAction.ExecuteMenuAction("Build Profiles");
                }

                if (ImGui.Selectable(Loc.T("Reset Layout") + "##TopBarMoreLayout"))
                {
                    TopMenuAction.ExecuteMenuAction("Reset Layout");
                }

                if (ImGui.Selectable(Loc.T("Open Settings") + "##TopBarMoreSettings"))
                {
                    TopMenuAction.ExecuteMenuAction("Open Settings");
                }

                ImGui.EndPopup();
            }

            ImGui.SameLine(0f, spacing);
            if (ImGui.Button($"{FontAwesome5.ThLarge}##TopBarLayout", new Vector2F(iconWidth, iconHeight)))
            {
                ImGui.OpenPopup("##TopBarLayoutMenu");
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T("Layout"));
            }

            if (ImGui.BeginPopup("##TopBarLayoutMenu"))
            {
                ImGui.TextDisabled(Loc.T("Layout"));
                ImGui.Separator();
                EditorWorkspaceLayout active = SpaceWork?.ToolWindows?.ActiveLayout ?? EditorWorkspaceLayout.Default;
                for (int i = 0; i < EditorWorkspaceLayouts.MenuOrder.Length; i++)
                {
                    EditorWorkspaceLayout layout = EditorWorkspaceLayouts.MenuOrder[i];
                    bool selected = layout == active;
                    if (ImGui.Selectable(Loc.T(EditorWorkspaceLayouts.GetLabelKey(layout)) +
                                         "##TopBarLayoutItem" + (int) layout, selected))
                    {
                        SpaceWork?.ToolWindows?.RequestLayout(layout);
                        Logger.Info("Layout: " + EditorWorkspaceLayouts.GetLabelKey(layout));
                    }
                }

                ImGui.EndPopup();
            }

            ImGui.SameLine(0f, spacing);
            ImGui.Dummy(new Vector2F(separatorWidth, iconHeight));
            Vector2F separatorMin = ImGui.GetItemRectMin();
            Vector2F separatorMax = ImGui.GetItemRectMax();
            float separatorX = (separatorMin.X + separatorMax.X) * 0.5f;
            ImGui.GetWindowDrawList().AddLine(new Vector2F(separatorX, separatorMin.Y + 3f),
                new Vector2F(separatorX, separatorMax.Y - 3f), ImGui.GetColorU32(EditorTheme.BorderStrong), 1f);

            ImGui.SameLine(0f, spacing);
            if (ImGui.Button($"{FontAwesome5.Search}##TopBarSearch", new Vector2F(iconWidth, iconHeight)))
            {
                TopMenuAction.ExecuteMenuAction("Search");
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T("Search"));
            }

            ImGui.SameLine(0f, spacing);
            if (ImGui.Button($"{FontAwesome5.Cog}##TopBarSettings", new Vector2F(iconWidth, iconHeight)))
            {
                TopMenuAction.ExecuteMenuAction("Open Settings");
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T("Open Settings"));
            }

            ImGui.PopStyleVar(2);
            ImGui.PopStyleColor(6);
        }

        /// <summary>Resolves the selected export target, defaulting to the current host target.</summary>
        private EngineExportTarget ResolveSelectedTarget()
        {
            EngineExportTarget selected = EngineExportService.FindTarget(_selectedTargetId);
            if (selected != null)
            {
                return selected;
            }

            selected = EngineExportService.FindTarget(EngineExportService.GetHostRid());
            if (selected != null)
            {
                _selectedTargetId = selected.Id;
                return selected;
            }

            IReadOnlyList<EngineExportTarget> targets = EngineExportService.GetTargets();
            selected = targets.Count > 0 ? targets[0] : null;
            if (selected != null)
            {
                _selectedTargetId = selected.Id;
            }

            return selected;
        }

        /// <summary>Formats an export target as the compact Platform | architecture label.</summary>
        private static string FormatTargetLabel(EngineExportTarget target)
        {
            if (target == null)
            {
                return string.Empty;
            }

            string platform;
            switch (target.Platform)
            {
                case EngineExportPlatform.MacOS:
                    platform = "macOS";
                    break;
                case EngineExportPlatform.Ios:
                    platform = "iOS";
                    break;
                default:
                    platform = target.Platform.ToString();
                    break;
            }

            string architecture = (target.Architecture ?? string.Empty).ToLowerInvariant();
            return platform + " | " + architecture;
        }

        /// <summary>Builds the run configuration label shown in the toolbar.</summary>
        private string BuildRunConfigurationLabel()
        {
            string projectName = SpaceWork?.Project.Name?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(projectName) || string.Equals(projectName, "Not Set", StringComparison.Ordinal) ||
                projectName.StartsWith("MacOS Project", StringComparison.Ordinal) ||
                projectName.StartsWith("Browser Project", StringComparison.Ordinal) ||
                string.Equals(projectName, "Alis Project", StringComparison.Ordinal))
            {
                projectName = "Alis";
            }

            return projectName;
        }

        /// <summary>
        ///     Renders this instance
        /// </summary>
        void IRuntime.Render()
        {
        }

        /// <summary>
        ///     Starts this instance
        /// </summary>
        public void Start()
        {
        }

        /// <summary>
        ///     Renders this instance
        /// </summary>
        void IRenderable.Render()
        {
        }

        /// <summary>
        ///     Gets the value of the space work
        /// </summary>
        public SpaceWork SpaceWork { get; }
    }
}