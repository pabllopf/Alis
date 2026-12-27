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
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Hub.Sections;
using Alis.App.Engine.Localization;
using Alis.App.Engine.Menus;
using Alis.Core.Aspect.Data.Localization;

using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Hub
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
        internal string[] menuItems => new[]
        {
            $"{FontAwesome5.Cube} {Loc.T("Projects")}",
            $"{FontAwesome5.Download} {Loc.T("Installs")}",
            $"{FontAwesome5.Book} {Loc.T("Learn")}",
            $"{FontAwesome5.Gamepad} {Loc.T("Community")}"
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
            TopMenuAction.SetSpaceWork(spaceWork);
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

            bool inlineMenu = SpaceWork?.TopMenuMac == null || SpaceWork.TopMenuMac.ShouldUseInWindowMenuBar;
            if (inlineMenu && ImGui.BeginMenuBar())
            {
                RenderInlineMenuBar();
                ImGui.EndMenuBar();
            }

            float menuBarHeight = inlineMenu ? ImGui.GetFrameHeight() : 0f;
            RenderSidebar(scale, screenSize, menuBarHeight);
            RenderMainContentArea(scale, screenSize, menuBarHeight);
            TopMenuAction.RenderModals();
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
            selectedMenuItem = Math.Clamp(index, 0, 3);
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
            List<AppMenuGroup> groups = EditorMenuCatalog.BuildGroups();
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
                        TopMenuAction.ExecuteMenuAction(item.ActionId);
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
                ImGui.OpenPopup(Loc.T("About Alis"));
            }

            if (_openPreferencesRequested)
            {
                _openPreferencesRequested = false;
                ImGui.OpenPopup(Loc.T("Preferences"));
            }

            if (ImGui.BeginPopupModal(Loc.T("About Alis")))
            {
                ImGui.TextUnformatted(Loc.T("Alis Hub"));
                ImGui.TextUnformatted(Loc.T("Version latest"));
                ImGui.TextUnformatted(Loc.T("by Pablo Perdomo Falcón"));
                ImGui.Separator();
                ImGui.TextUnformatted(Loc.T("Manage projects, editor installations and community resources."));
                ImGui.Spacing();
                if (ImGui.Button(Loc.T("Close") + "##aboutClose"))
                {
                    ImGui.CloseCurrentPopup();
                }

                ImGui.EndPopup();
            }

            if (ImGui.BeginPopupModal(Loc.T("Preferences")))
            {
                ImGui.TextUnformatted(Loc.T("Preferences"));
                ImGui.Separator();
                ImGui.TextUnformatted(Loc.T("Hub preferences and default editor paths."));
                ImGui.Spacing();
                ImGui.TextUnformatted(Loc.T("Language"));
                LanguageInfo current = null;
                IReadOnlyList<LanguageInfo> languages = Loc.Languages;
                for (int i = 0; i < languages.Count; i++)
                {
                    if (languages[i].Code == Loc.CurrentLanguage)
                    {
                        current = languages[i];
                        break;
                    }
                }

                ImGui.SetNextItemWidth(220f);
                if (ImGui.BeginCombo("##HubLanguage", current != null ? current.NativeName : Loc.CurrentLanguage))
                {
                    for (int i = 0; i < languages.Count; i++)
                    {
                        LanguageInfo info = languages[i];
                        if (ImGui.Selectable(info.NativeName, info.Code == Loc.CurrentLanguage))
                        {
                            EngineLocalization.SetLanguage(info.Code);
                        }
                    }

                    ImGui.EndCombo();
                }

                ImGui.Spacing();
                if (ImGui.Button(Loc.T("Close") + "##prefsClose"))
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

            ImGui.SetCursorPosY(MathF.Max(ImGui.GetCursorPosY(), contentHeight - 120 * scale));
            if (ImGui.Button($"{FontAwesome5.Terminal} {Loc.T("Open Editor")}", new Vector2F(200 * scale, 40 * scale)))
            {
                SpaceWork?.OpenEditor();
            }

            if (ImGui.Button($"{FontAwesome5.Cog} {Loc.T("Preferences")}", new Vector2F(200 * scale, 40 * scale)))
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
                ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 4.0f * scale);
                ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2F(8 * scale, 8 * scale));
                ImGui.PushStyleVar(ImGuiStyleVar.ButtonTextAlign, new Vector2F(0, 0.5f));
                bool selected = selectedMenuItem == i;
                if (selected)
                {
                    ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Selection);
                    ImGui.PushStyleColor(ImGuiCol.ButtonHovered, EditorTheme.WithAlpha(EditorTheme.Accent, 0.55f));
                    ImGui.PushStyleColor(ImGuiCol.ButtonActive, EditorTheme.AccentPressed);
                    ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextPrimary);
                }

                if (ImGui.Button(menuItems[i], new Vector2F(200 * scale, 40 * scale)))
                {
                    selectedMenuItem = i;
                }

                if (selected)
                {
                    ImGui.PopStyleColor(4);
                }

                ImGui.PopStyleVar(3);
            }
        }

        /// <summary>
        ///     Renders the main content
        /// </summary>
        internal void RenderMainContent(float scale)
        {
            ImGui.PushStyleColor(ImGuiCol.ChildBg, EditorTheme.Panel);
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