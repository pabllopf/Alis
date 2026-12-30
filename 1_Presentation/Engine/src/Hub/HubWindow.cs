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
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Extensions;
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
    ///     The Hub shell: unified project launcher, editor installs, learning, community and
    ///     preferences workspace with compact navigation, notifications and keyboard shortcuts.
    /// </summary>
    public class HubWindow : AWindow
    {
        /// <summary>
        /// The sidebar width
        /// </summary>
        private const float SidebarWidth = 252f;

        /// <summary>Gets the community section.</summary>
        public readonly CommunitySection CommunitySection;

        /// <summary>Gets the editor installation section.</summary>
        public readonly EditorInstallationSection EditorInstallationSection;

        /// <summary>Gets the learning section.</summary>
        public readonly LearnSection LearnSection;

        /// <summary>Gets the full preferences section.</summary>
        public readonly PreferencesSection PreferencesSection;

        /// <summary>Gets the projects section.</summary>
        public readonly ProjectsSection ProjectsSection;

        /// <summary>
        /// Gets the value of the menu items
        /// </summary>
        internal string[] menuItems => new[]
        {
            $"{FontAwesome5.Cube} {Loc.T("Projects")}",
            $"{FontAwesome5.Download} {Loc.T("Installs")}",
            $"{FontAwesome5.BookOpen} {Loc.T("Learn")}",
            $"{FontAwesome5.Users} {Loc.T("Community")}",
            $"{FontAwesome5.Cog} {Loc.T("Preferences")}"
        };

        /// <summary>
        /// The selected menu item
        /// </summary>
        internal int selectedMenuItem;
        /// <summary>
        /// The open about requested
        /// </summary>
        private bool _openAboutRequested;
        /// <summary>
        /// The show about modal
        /// </summary>
        private bool _showAboutModal;
        /// <summary>
        /// The empty
        /// </summary>
        private string _notification = string.Empty;
        /// <summary>
        /// The notification is error
        /// </summary>
        private bool _notificationIsError;

        /// <summary>Gets the currently selected Hub section index (0 Projects, 1 Installs, 2 Learn, 3 Community, 4 Preferences).</summary>
        public int SelectedSection => selectedMenuItem;

        /// <summary>Gets the current global Hub notification message.</summary>
        public string Notification => _notification;

        /// <summary>Gets whether the current notification represents an error.</summary>
        public bool NotificationIsError => _notificationIsError;

        /// <summary>Initializes a new instance of the <see cref="HubWindow" /> class.</summary>
        public HubWindow(SpaceWork spaceWork) : base(spaceWork)
        {
            TopMenuAction.SetSpaceWork(spaceWork);
            CommunitySection = new CommunitySection(spaceWork);
            ProjectsSection = new ProjectsSection(spaceWork);
            EditorInstallationSection = new EditorInstallationSection(spaceWork);
            LearnSection = new LearnSection(spaceWork);
            PreferencesSection = new PreferencesSection(spaceWork);
        }

        /// <summary>Shows a global Hub notification banner.</summary>
        public void Notify(string message, bool isError = false)
        {
            _notification = message ?? string.Empty;
            _notificationIsError = isError;
        }

        /// <summary>Dismisses the global Hub notification banner.</summary>
        public void DismissNotification()
        {
            _notification = string.Empty;
            _notificationIsError = false;
        }

        /// <inheritdoc />
        public override void OnInit()
        {
            ProjectsSection.OnInit();
            EditorInstallationSection.OnInit();
            LearnSection.OnInit();
            CommunitySection.OnInit();
            PreferencesSection.OnInit();
        }

        /// <inheritdoc />
        public override void OnStart()
        {
            ProjectsSection.OnStart();
            EditorInstallationSection.OnStart();
            LearnSection.OnStart();
            CommunitySection.OnStart();
            PreferencesSection.OnStart();
        }

        /// <inheritdoc />
        public override void OnUpdate()
        {
            ProjectsSection.OnUpdate();
            EditorInstallationSection.OnUpdate();
            LearnSection.OnUpdate();
            CommunitySection.OnUpdate();
            PreferencesSection.OnUpdate();
        }

        /// <inheritdoc />
        public override void OnRender(float scale)
        {
            bool inlineMenu = SpaceWork?.TopMenuMac == null || SpaceWork.TopMenuMac.ShouldUseInWindowMenuBar;
            Vector2F screenSize = ImGui.GetIo().DisplaySize;
            ImGui.SetNextWindowPos(Vector2F.Zero);
            ImGui.SetNextWindowSize(screenSize);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2F.Zero);

            ImGuiWindowFlags hubWindowFlags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize |
                                              ImGuiWindowFlags.NoMove;
            if (inlineMenu)
            {
                hubWindowFlags |= ImGuiWindowFlags.MenuBar;
            }

            ImGui.Begin("##MainWindow", hubWindowFlags);

            if (inlineMenu && ImGui.BeginMenuBar())
            {
                RenderInlineMenuBar();
                ImGui.EndMenuBar();
            }

            HandleShortcuts();
            float menuBarHeight = inlineMenu ? ImGui.GetFrameHeight() : 0f;
            RenderSidebar(scale, screenSize, menuBarHeight);
            RenderMainContentArea(scale, screenSize, menuBarHeight);
            TopMenuAction.RenderModals();
            RenderHubModals();
            ImGui.End();
            ImGui.PopStyleVar();
        }

        /// <summary>Requests showing the About modal on the next rendered frame.</summary>
        public void RequestAbout()
        {
            _openAboutRequested = true;
        }

        /// <summary>Requests showing the Preferences section on the next rendered frame.</summary>
        public void RequestPreferences()
        {
            selectedMenuItem = 4;
        }

        /// <summary>Selects one of the Hub sections (0 Projects, 1 Installs, 2 Learn, 3 Community, 4 Preferences).</summary>
        public void SelectSection(int index)
        {
            selectedMenuItem = Math.Clamp(index, 0, 4);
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
                case 4:
                    PreferencesSection.OnStart();
                    break;
            }
        }

        /// <summary>
        /// Handles the shortcuts
        /// </summary>
        private void HandleShortcuts()
        {
            if (ImGui.GetIo().WantTextInput)
            {
                return;
            }

            bool modifier = ImGui.GetIo().KeyCtrl || ImGui.GetIo().KeySuper;
            if (modifier && ImGui.IsKeyPressed(ImGuiKey._1))
            {
                selectedMenuItem = 0;
            }
            else if (modifier && ImGui.IsKeyPressed(ImGuiKey._2))
            {
                selectedMenuItem = 1;
            }
            else if (modifier && ImGui.IsKeyPressed(ImGuiKey._3))
            {
                selectedMenuItem = 2;
            }
            else if (modifier && ImGui.IsKeyPressed(ImGuiKey._4))
            {
                selectedMenuItem = 3;
            }
            else if (modifier && ImGui.IsKeyPressed(ImGuiKey._5))
            {
                selectedMenuItem = 4;
            }
            else if ((modifier && ImGui.IsKeyPressed(ImGuiKey.R)) || ImGui.IsKeyPressed(ImGuiKey.F5))
            {
                RefreshActiveSection();
                Notify(Loc.T("Hub section refreshed."));
            }
            else if (modifier && ImGui.IsKeyPressed(ImGuiKey.Comma))
            {
                selectedMenuItem = 4;
            }
            else if (ImGui.IsKeyPressed(ImGuiKey.F1))
            {
                selectedMenuItem = 2;
            }
        }

        /// <summary>
        /// Renders the inline menu bar
        /// </summary>
        private void RenderInlineMenuBar()
        {
            List<AppMenuGroup> groups = EditorMenuCatalog.BuildGroups(AiAgentExtension.IsAvailable(SpaceWork));
            for (int g = 0; g < groups.Count; g++)
            {
                AppMenuGroup group = groups[g];
                if (!ImGui.BeginMenu(group.Title))
                {
                    continue;
                }

                RenderInlineMenuItems(group.Items);
                ImGui.EndMenu();
            }
        }

        /// <summary>Renders flat or nested application menu items in the inline Hub menu bar.</summary>
        private static void RenderInlineMenuItems(List<AppMenuItem> items)
        {
            for (int i = 0; i < items.Count; i++)
            {
                AppMenuItem item = items[i];
                if (item == null)
                {
                    continue;
                }

                if (item.Separator)
                {
                    ImGui.Separator();
                    continue;
                }

                if (item.HasChildren)
                {
                    if (ImGui.BeginMenu(item.Label))
                    {
                        RenderInlineMenuItems(item.Children);
                        ImGui.EndMenu();
                    }

                    continue;
                }

                string shortcut = item.Shortcut ?? string.Empty;
                if (ImGui.MenuItem(item.Label, shortcut))
                {
                    TopMenuAction.ExecuteMenuAction(item.ActionId);
                }
            }
        }

        /// <summary>
        /// Renders the hub modals
        /// </summary>
        private void RenderHubModals()
        {
            if (_openAboutRequested)
            {
                _openAboutRequested = false;
                _showAboutModal = true;
                ImGui.OpenPopup(Loc.T("About Alis"));
            }

            if (_showAboutModal)
            {
                ImGui.SetNextWindowSize(new Vector2F(440f, 230f));
            }

            if (_showAboutModal && ImGui.BeginPopupModal(Loc.T("About Alis"), ref _showAboutModal,
                    ImGuiWindowFlags.NoResize))
            {
                ImGui.TextColored(EditorTheme.AccentHover, FontAwesome5.Cube + "  " + Loc.T("Alis Hub"));
                ImGui.TextDisabled("v" + EngineCli.Version);
                ImGui.Separator();
                ImGui.TextUnformatted(Loc.T("by Pablo Perdomo Falcón"));
                ImGui.Spacing();
                if (HubUi.SecondaryButton(FontAwesome5.Globe + " " + Loc.T("Open Website"), "aboutWebsite", 150f, 30f))
                {
                    ReportUrlOpen(HubContentCatalog.WebsiteUrl, Loc.T("Opened the Alis website."));
                }

                ImGui.SameLine();
                if (HubUi.SecondaryButton(FontAwesome5.Book + " " + Loc.T("Documentation"), "aboutDocs", 170f, 30f))
                {
                    ReportUrlOpen(HubContentCatalog.RepositoryUrl + "/blob/master/docs/implementation/engine-ui-style.md",
                        Loc.T("Opened documentation."));
                }

                ImGui.SameLine();
                if (HubUi.SecondaryButton(Loc.T("Close"), "aboutClose", 80f, 30f))
                {
                    _showAboutModal = false;
                    ImGui.CloseCurrentPopup();
                }

                ImGui.EndPopup();
            }
        }

        /// <summary>
        /// Reports the url open using the specified url
        /// </summary>
        /// <param name="url">The url</param>
        /// <param name="successMessage">The success message</param>
        private void ReportUrlOpen(string url, string successMessage)
        {
            if (HubShellLauncher.TryOpenUrl(url, out string error))
            {
                Notify(successMessage);
            }
            else
            {
                Notify(error, true);
            }
        }

        /// <summary>Renders the sidebar using the specified scale.</summary>
        internal void RenderSidebar(float scale, Vector2F screenSize, float menuBarHeight = 0f)
        {
            float width = SidebarWidth * scale;
            float contentHeight = MathF.Max(120f, screenSize.Y - menuBarHeight);
            ImGui.PushStyleColor(ImGuiCol.ChildBg, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.Border);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(14f * scale, 16f * scale));
            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2F(8f * scale, 5f * scale));
            ImGui.BeginChild("Sidebar", new Vector2F(width, contentHeight), true,
                ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
            RenderBrand(scale);
            ImGui.Spacing();
            ButtonsLeftMenu(scale);

            float bottomHeight = 140f * scale;
            float targetY = MathF.Max(ImGui.GetCursorPosY(), contentHeight - bottomHeight - 12f * scale);
            ImGui.SetCursorPosY(targetY);
            float cardWidth = MathF.Max(80f, ImGui.GetContentRegionAvail().X);
            HubUi.BeginCard("##SidebarEditorCard", new Vector2F(cardWidth, 82f * scale));
            ImGui.TextColored(EditorTheme.Success,
                FontAwesome5.CheckCircle + "  " + Loc.T("Editor") + "  " + EngineCli.Version);
            ImGui.Spacing();
            if (HubUi.PrimaryButton(FontAwesome5.Terminal + " " + Loc.T("Open Editor"), "sidebarOpenEditor",
                    MathF.Max(60f, ImGui.GetContentRegionAvail().X), 30f * scale))
            {
                SpaceWork?.OpenEditor();
            }

            HubUi.EndCard();
            if (HubUi.SecondaryButton(FontAwesome5.InfoCircle + " " + Loc.T("About Alis"), "sidebarAbout",
                    cardWidth, 28f * scale))
            {
                RequestAbout();
            }

            ImGui.EndChild();
            ImGui.PopStyleVar(2);
            ImGui.PopStyleColor(2);
        }

        /// <summary>
        /// Renders the brand using the specified scale
        /// </summary>
        /// <param name="scale">The scale</param>
        private void RenderBrand(float scale)
        {
            Vector2F start = ImGui.GetCursorScreenPos();
            Vector2F size = new Vector2F(ImGui.GetContentRegionAvail().X, 58f * scale);
            ImGui.Dummy(size);
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            float box = 36f * scale;
            Vector2F boxMin = new Vector2F(start.X, start.Y + (size.Y - box) * 0.5f);
            Vector2F boxMax = new Vector2F(boxMin.X + box, boxMin.Y + box);
            drawList.AddRectFilled(boxMin, boxMax, ImGui.GetColorU32(EditorTheme.Accent), 9f * scale);
            EditorUi.DrawTextCentered(drawList, FontAwesome5.Cube, boxMin, boxMax, ImGui.GetColorU32(EditorTheme.TextPrimary));
            Vector2F titlePos = new Vector2F(boxMax.X + 10f * scale, start.Y + 10f * scale);
            drawList.AddText(titlePos, ImGui.GetColorU32(EditorTheme.TextPrimary), "ALIS HUB");
            drawList.AddText(new Vector2F(titlePos.X, titlePos.Y + 19f * scale),
                ImGui.GetColorU32(EditorTheme.TextMuted), "v" + EngineCli.Version);
        }

        /// <summary>Renders the main content area using the specified scale.</summary>
        internal void RenderMainContentArea(float scale, Vector2F screenSize, float menuBarHeight = 0f)
        {
            float sidebarWidth = SidebarWidth * scale;
            float contentHeight = MathF.Max(120f, screenSize.Y - menuBarHeight);
            ImGui.SameLine();
            ImGui.PushStyleColor(ImGuiCol.ChildBg, EditorTheme.Background);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(22f * scale, 16f * scale));
            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2F(8f * scale, 7f * scale));
            ImGui.BeginChild("MainContent", new Vector2F(MathF.Max(200f, screenSize.X - sidebarWidth), contentHeight),
                false, ImGuiWindowFlags.None);
            RenderMainContentHeader(scale);

            if (!string.IsNullOrEmpty(_notification))
            {
                ImGui.Spacing();
                if (HubUi.NotificationBanner(_notification, _notificationIsError, scale))
                {
                    DismissNotification();
                }
            }

            ImGui.Spacing();
            float remaining = MathF.Max(120f, ImGui.GetContentRegionAvail().Y);
            ImGui.PushStyleColor(ImGuiCol.ChildBg, new Vector4F(0f, 0f, 0f, 0f));
            ImGui.BeginChild("##HubMainBody", new Vector2F(0f, remaining), false, ImGuiWindowFlags.None);
            RenderMainContent(scale);
            ImGui.EndChild();
            ImGui.PopStyleColor();

            ImGui.EndChild();
            ImGui.PopStyleVar(2);
            ImGui.PopStyleColor();
        }

        /// <summary>
        /// Renders the main content header using the specified scale
        /// </summary>
        /// <param name="scale">The scale</param>
        private void RenderMainContentHeader(float scale)
        {
            string title;
            string icon;
            string badge;
            switch (selectedMenuItem)
            {
                case 1:
                    title = Loc.T("Installs");
                    icon = FontAwesome5.Download;
                    badge = EditorInstallationSection.InstalledVersions.Count.ToString();
                    break;
                case 2:
                    title = Loc.T("Learn");
                    icon = FontAwesome5.BookOpen;
                    badge = LearnSection.Resources.Count.ToString();
                    break;
                case 3:
                    title = Loc.T("Community");
                    icon = FontAwesome5.Users;
                    badge = CommunitySection.Resources.Count.ToString();
                    break;
                case 4:
                    title = Loc.T("Preferences");
                    icon = FontAwesome5.Cog;
                    badge = EngineCli.Version;
                    break;
                default:
                    title = Loc.T("Projects");
                    icon = FontAwesome5.Cube;
                    badge = ProjectsSection.Catalog.GetRecords().Count.ToString();
                    break;
            }

            HubUi.PageHeader(SpaceWork, icon, title, badge, scale);
        }

        /// <inheritdoc />
        public override void OnDestroy()
        {
            ProjectsSection.OnDestroy();
            EditorInstallationSection.OnDestroy();
            LearnSection.OnDestroy();
            CommunitySection.OnDestroy();
            PreferencesSection.OnDestroy();
        }

        /// <summary>Renders the sidebar navigation entries.</summary>
        internal void ButtonsLeftMenu(float scale)
        {
            string[] icons =
            {
                FontAwesome5.Cube, FontAwesome5.Download, FontAwesome5.BookOpen, FontAwesome5.Users, FontAwesome5.Cog
            };
            string[] labels =
            {
                Loc.T("Projects"), Loc.T("Installs"), Loc.T("Learn"), Loc.T("Community"), Loc.T("Preferences")
            };
            string[] badges =
            {
                ProjectsSection.Catalog.GetRecords().Count > 0 ? ProjectsSection.Catalog.GetRecords().Count.ToString() : string.Empty,
                EditorInstallationSection.InstalledVersions.Count > 0 ? EditorInstallationSection.InstalledVersions.Count.ToString() : string.Empty,
                LearnSection.Resources.Count > 0 ? LearnSection.Resources.Count.ToString() : string.Empty,
                CommunitySection.Resources.Count > 0 ? CommunitySection.Resources.Count.ToString() : string.Empty,
                string.Empty
            };

            float width = MathF.Max(80f, ImGui.GetContentRegionAvail().X);
            float height = 40f * scale;
            for (int i = 0; i < icons.Length; i++)
            {
                if (HubUi.SidebarItem("section" + i, icons[i], labels[i], badges[i], selectedMenuItem == i, width,
                        height))
                {
                    selectedMenuItem = i;
                }
            }
        }

        /// <summary>Renders the active section content.</summary>
        internal void RenderMainContent(float scale)
        {
            switch (selectedMenuItem)
            {
                case 1:
                    EditorInstallationSection.OnRender(scale);
                    break;
                case 2:
                    LearnSection.OnRender(scale);
                    break;
                case 3:
                    CommunitySection.OnRender(scale);
                    break;
                case 4:
                    PreferencesSection.OnRender(scale);
                    break;
                default:
                    ProjectsSection.OnRender(scale);
                    break;
            }
        }
    }
}
