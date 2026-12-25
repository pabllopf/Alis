// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:HubWindow.cs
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
using Alis.App.Hub.Core;
using Alis.App.Hub.Menus;
using Alis.App.Hub.Windows.Sections;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Hub.Windows
{
    /// <summary>
    ///     The hub menu class
    /// </summary>
    public class HubWindow : AWindow
    {
        /// <summary>
        ///     The community section
        /// </summary>
        public readonly CommunitySection CommunitySection;

        /// <summary>
        ///     The editor installation section
        /// </summary>
        public readonly EditorInstallationSection EditorInstallationSection;

        /// <summary>
        ///     The learn section
        /// </summary>
        public readonly LearnSection LearnSection;

        /// <summary>
        ///     The gamepad
        /// </summary>
        internal readonly string[] menuItems =
        {
            $"{FontAwesome5.Cube} Projects",
            $"{FontAwesome5.Download} Installs",
            $"{FontAwesome5.Book} Learn",
            $"{FontAwesome5.Gamepad} Community"
        };

        /// <summary>
        ///     The projects section
        /// </summary>
        public readonly ProjectsSection ProjectsSection;

        /// <summary>
        ///     The selected menu item
        /// </summary>
        internal int selectedMenuItem;

        private bool _openAboutRequested;
        private bool _openPreferencesRequested;

        //internal string searchQuery = " ";  // Variable para el buscador

        /// <summary>Gets the currently selected Hub section index.</summary>
        public int SelectedSection => selectedMenuItem;

        /// <summary>
        ///     Initializes a new instance of the <see cref="HubWindow" /> class
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        public HubWindow(SpaceWork spaceWork) : base(spaceWork)
        {
            HubMenuAction.SetSpaceWork(spaceWork);
            CommunitySection = new CommunitySection(spaceWork);
            ProjectsSection = new ProjectsSection(spaceWork);
            EditorInstallationSection = new EditorInstallationSection(spaceWork);
            LearnSection = new LearnSection(spaceWork);
        }

        /// <summary>
        ///     Ons the init
        /// </summary>
        public override void OnInit()
        {
            ProjectsSection.OnInit();
            EditorInstallationSection.OnInit();
            LearnSection.OnInit();
            CommunitySection.OnInit();
        }

        /// <summary>
        ///     Ons the start
        /// </summary>
        public override void OnStart()
        {
            ProjectsSection.OnStart();
            EditorInstallationSection.OnStart();
            LearnSection.OnStart();
            CommunitySection.OnStart();
        }

        /// <summary>
        ///     Ons the update
        /// </summary>
        public override void OnUpdate()
        {
            ProjectsSection.OnUpdate();
            EditorInstallationSection.OnUpdate();
            LearnSection.OnUpdate();
            CommunitySection.OnUpdate();
        }

        /// <summary>
        ///     Renders this instance
        /// </summary>
        /// <param name="scale"></param>
        public override void OnRender(float scale)
        {
            Vector2F screenSize = ImGui.GetIo().DisplaySize;

            ImGui.SetNextWindowPos(Vector2F.Zero);
            ImGui.SetNextWindowSize(screenSize);

            ImGui.Begin("##MainWindow",
                ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.MenuBar);

            bool inlineMenu = !HubMenu.IsNativeMenuActive;
            if (inlineMenu && ImGui.BeginMenuBar())
            {
                RenderInlineMenuBar();
                ImGui.EndMenuBar();
            }

            float menuBarHeight = inlineMenu ? ImGui.GetFrameHeight() : 0f;
            RenderSidebar(scale, screenSize, menuBarHeight);
            RenderMainContentArea(scale, screenSize, menuBarHeight);
            RenderHubModals();

            ImGui.End();
        }

        /// <summary>Requests showing the About modal on the next rendered frame.</summary>
        public void RequestAbout()
        {
            _openAboutRequested = true;
        }

        /// <summary>Requests showing the Preferences modal on the next rendered frame.</summary>
        public void RequestPreferences()
        {
            _openPreferencesRequested = true;
        }

        /// <summary>Selects one of the Hub sections (0 Projects, 1 Installs, 2 Learn, 3 Community).</summary>
        public void SelectSection(int index)
        {
            selectedMenuItem = Math.Clamp(index, 0, menuItems.Length - 1);
        }

        /// <summary>Refreshes the currently selected Hub section.</summary>
        public void RefreshActiveSection()
        {
            switch (selectedMenuItem)
            {
                case 0:
                    ProjectsSection.OnStart();
                    break;
                case 1:
                    EditorInstallationSection.OnStart();
                    break;
                case 2:
                    LearnSection.OnStart();
                    break;
                case 3:
                    CommunitySection.OnStart();
                    break;
            }
        }

        private void RenderInlineMenuBar()
        {
            List<AppMenuGroup> groups = HubMenuCatalog.BuildGroups();
            for (int g = 0; g < groups.Count; g++)
            {
                AppMenuGroup group = groups[g];
                if (!ImGui.BeginMenu(group.Title))
                {
                    continue;
                }

                for (int i = 0; i < group.Items.Count; i++)
                {
                    AppMenuItem item = group.Items[i];
                    if (item == null)
                    {
                        continue;
                    }

                    if (item.Separator)
                    {
                        ImGui.Separator();
                        continue;
                    }

                    string shortcut = item.Shortcut ?? string.Empty;
                    if (ImGui.MenuItem(item.Label, shortcut))
                    {
                        HubMenuAction.Execute(item.ActionId);
                    }
                }

                ImGui.EndMenu();
            }
        }

        private void RenderHubModals()
        {
            if (_openAboutRequested)
            {
                _openAboutRequested = false;
                ImGui.OpenPopup("About Alis");
            }

            if (_openPreferencesRequested)
            {
                _openPreferencesRequested = false;
                ImGui.OpenPopup("Preferences");
            }

            if (ImGui.BeginPopupModal("About Alis"))
            {
                ImGui.TextUnformatted("Alis Hub");
                ImGui.TextUnformatted("Version latest");
                ImGui.TextUnformatted("by Pablo Perdomo Falcón");
                ImGui.Separator();
                ImGui.TextUnformatted("Manage projects, editor installations and community resources.");
                ImGui.Spacing();
                if (ImGui.Button("Close##aboutClose"))
                {
                    ImGui.CloseCurrentPopup();
                }

                ImGui.EndPopup();
            }

            if (ImGui.BeginPopupModal("Preferences"))
            {
                ImGui.TextUnformatted("Preferences");
                ImGui.Separator();
                ImGui.TextUnformatted("Hub preferences and default editor paths.");
                ImGui.Spacing();
                if (ImGui.Button("Close##prefsClose"))
                {
                    ImGui.CloseCurrentPopup();
                }

                ImGui.EndPopup();
            }
        }

        /// <summary>
        /// Renders the sidebar using the specified scale
        /// </summary>
        /// <param name="scale">The scale</param>
        /// <param name="screenSize">The screen size</param>
        internal void RenderSidebar(float scale, Vector2F screenSize, float menuBarHeight = 0f)
        {
            float contentHeight = MathF.Max(120f, screenSize.Y - menuBarHeight - 20 * scale);
            ImGui.BeginChild("Sidebar", new Vector2F(220 * scale, contentHeight), true);

            ImGui.Separator();
            ButtonsLeftMenu(scale);

            ImGui.SetCursorPosY(MathF.Max(ImGui.GetCursorPosY(), contentHeight - 70 * scale));
            if (ImGui.Button($"{FontAwesome5.Cog} Preferences", new Vector2F(200 * scale, 40 * scale)))
            {
                _openPreferencesRequested = true;
            }

            ImGui.EndChild();
        }

        /// <summary>
        /// Renders the main content area using the specified scale
        /// </summary>
        /// <param name="scale">The scale</param>
        /// <param name="screenSize">The screen size</param>
        internal void RenderMainContentArea(float scale, Vector2F screenSize, float menuBarHeight = 0f)
        {
            float contentHeight = MathF.Max(120f, screenSize.Y - menuBarHeight - 20 * scale);
            ImGui.SameLine();
            ImGui.BeginChild("MainContent", new Vector2F(screenSize.X - 220 * scale, contentHeight), false);
            RenderMainContent(scale);
            ImGui.EndChild();
        }

        /// <summary>
        ///     Ons the destroy
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        public override void OnDestroy()
        {
            ProjectsSection.OnDestroy();
            EditorInstallationSection.OnDestroy();
            LearnSection.OnDestroy();
            CommunitySection.OnDestroy();
        }

        /// <summary>
        ///     Buttonses the left menu
        /// </summary>
        internal void ButtonsLeftMenu(float scale)
        {
            for (int i = 0; i < menuItems.Length; i++)
            {
                ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 5.0f * scale);
                ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2F(10 * scale, 10 * scale));
                ImGui.PushStyleVar(ImGuiStyleVar.ButtonTextAlign, new Vector2F(0, 0.5f));

                if (ImGui.Button(menuItems[i], new Vector2F(200 * scale, 40 * scale)))
                {
                    selectedMenuItem = i;
                }

                ImGui.PopStyleVar(3);
            }
        }

        /// <summary>
        ///     Renders the main content
        /// </summary>
        internal void RenderMainContent(float scale)
        {
            ImGui.PushStyleColor(ImGuiCol.ChildBg, new Vector4F(0.15f, 0.15f, 0.15f, 1.0f));
            switch (selectedMenuItem)
            {
                case 0:
                    ProjectsSection.OnRender(scale);
                    break;
                case 1:
                    EditorInstallationSection.OnRender(scale);
                    break;
                case 2:
                    LearnSection.OnRender(scale);
                    break;
                case 3:
                    CommunitySection.OnRender(scale);
                    break;
            }

            ImGui.PopStyleColor();
        }
    }
}