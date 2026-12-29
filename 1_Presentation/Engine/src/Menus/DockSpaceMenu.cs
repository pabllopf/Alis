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
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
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
        /// <summary>
        ///     Initializes a new instance of the <see cref="DockSpaceMenu" /> class
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        public DockSpaceMenu(SpaceWork spaceWork) => SpaceWork = spaceWork;

        /// <summary>
        ///     Gets the value of the top menu
        /// </summary>
        internal TopMenu TopMenu { get; }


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

        /// <summary>
        ///     Updates this instance
        /// </summary>
        public void Update()
        {
            ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.FrameBg, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.WindowBg, EditorTheme.Background);
            
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0);

            if (ImGui.BeginMenuBar())
            {
                RenderTopMenuItems();
                RenderMenuBarContent();
                ImGui.EndMenuBar();
            }

            ImGui.PopStyleColor(3);
            ImGui.PopStyleVar(2);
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
        ///     Renders the control buttons
        /// </summary>
        private void RenderControlButtons()
        {
            const float buttonWidth = 44f;
            const float buttonHeight = 24f;
            const float spacing = 6f;
            float totalWidth = (buttonWidth * 3f) + (spacing * 2f);
            float controlOffset = MathF.Max(0f, (ImGui.GetWindowWidth() - totalWidth) * 0.5f);
            ImGui.SetCursorPosX(controlOffset);
            ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Surface);
            ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.SurfaceHover);
            ImGui.PushStyleColor(ImGuiCol.ButtonActive, EditorTheme.SurfacePressed);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 4f);

            if (ImGui.Button($"{FontAwesome5.Play}##TopBarPlay", new Vector2F(buttonWidth, buttonHeight)))
            {
                SpaceWork?.Editor?.Play();
                Logger.Info("Iniciando...");
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T("Play"));
            }

            ImGui.SameLine(0f, spacing);
            if (ImGui.Button($"{FontAwesome5.Pause}##TopBarPause", new Vector2F(buttonWidth, buttonHeight)))
            {
                SpaceWork?.Editor?.TogglePause();
                Logger.Info("Pausando...");
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T("Pause"));
            }

            ImGui.SameLine(0f, spacing);
            if (ImGui.Button($"{FontAwesome5.StepForward}##TopBarStep", new Vector2F(buttonWidth, buttonHeight)))
            {
                SpaceWork?.Editor?.Step();
                Logger.Info("Paso...");
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T("Step"));
            }

            ImGui.PopStyleVar();
            ImGui.PopStyleColor(3);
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