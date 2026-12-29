using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Extensions;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Menus
{
    /// <summary>
    ///     The top menu class. Builds the editor menu bar from <see cref="EditorMenuCatalog" />
    ///     and works both as a standalone ImGui main menu bar and embedded in a tool bar.
    /// </summary>
    /// <seealso cref="IMenu" />
    public class TopMenu : IMenu
    {
        /// <summary>
        /// The help search query
        /// </summary>
        private string _helpSearchQuery = string.Empty;
        /// <summary>
        /// The help search focus pending
        /// </summary>
        private bool _helpSearchFocusPending;
        /// <summary>
        /// The help menu was open
        /// </summary>
        private bool _helpMenuWasOpen;

        /// <summary>
        ///     Initializes a new instance of the <see cref="TopMenu" /> class.
        /// </summary>
        /// <param name="spaceWork">The space work.</param>
        public TopMenu(SpaceWork spaceWork) => SpaceWork = spaceWork;

        /// <summary>Gets the owning space work.</summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>Initializes this instance.</summary>
        public void Initialize()
        {
            TopMenuAction.SetSpaceWork(SpaceWork);
        }

        /// <summary>Updates this instance.</summary>
        public void Update()
        {
        }

        /// <summary>Starts this instance.</summary>
        public void Start()
        {
        }

        /// <summary>Gets the rendered height of the standalone main menu bar row.</summary>
        internal float LastMenuBarHeight { get; private set; } = 36f;

        /// <summary>
        ///     Renders the full standalone ImGui main menu bar. Used on Windows, Linux, web and tests.
        /// </summary>
        public void Render()
        {
            ApplyTopMenuStyling();
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2F(10f, 11f));
            float estimatedHeight = ImGui.GetFontSize() + 22f;
            LastMenuBarHeight = estimatedHeight;
            if (ImGui.BeginMainMenuBar())
            {
                RenderMenuBarItems();
                float renderedHeight = ImGui.GetWindowSize().Y;
                LastMenuBarHeight = renderedHeight > 0f ? renderedHeight : estimatedHeight;
                ImGui.EndMainMenuBar();
            }

            ImGui.PopStyleVar(3);
            ImGui.PopStyleColor(3);
        }

        /// <summary>
        ///     Renders the menu groups inside an existing ImGui menu bar. This allows Windows,
        ///     Linux and web hosts to place the editor menus in the window below the title bar.
        /// </summary>
        public void RenderMenuBarItems()
        {
            List<AppMenuGroup> groups = EditorMenuCatalog.BuildGroups(AiAgentExtension.IsAvailable(SpaceWork));
            for (int g = 0; g < groups.Count; g++)
            {
                AppMenuGroup group = groups[g];
                if (string.Equals(group.Title, Loc.T("Help"), StringComparison.Ordinal))
                {
                    RenderHelpMenu(group);
                    continue;
                }

                if (!ImGui.BeginMenu(group.Title))
                {
                    continue;
                }

                RenderMenuItems(group.Items, false);
                ImGui.EndMenu();
            }
        }

        /// <summary>Renders a plain menu or submenu item list.</summary>
        private static void RenderMenuItems(List<AppMenuItem> items, bool skipSearchItem)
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

                if (skipSearchItem && string.Equals(item.ActionId, "Search Documentation...",
                        StringComparison.Ordinal))
                {
                    continue;
                }

                if (item.HasChildren)
                {
                    if (ImGui.BeginMenu(item.Label))
                    {
                        RenderMenuItems(item.Children, false);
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
        ///     Renders the Help menu with an embedded search field, filtered documentation
        ///     results and the full help command list.
        /// </summary>
        private void RenderHelpMenu(AppMenuGroup group)
        {
            if (!ImGui.BeginMenu(group.Title))
            {
                _helpMenuWasOpen = false;
                return;
            }

            if (!_helpMenuWasOpen)
            {
                _helpMenuWasOpen = true;
                _helpSearchQuery = string.Empty;
                _helpSearchFocusPending = true;
            }

            RenderHelpSearchField();
            string query = (_helpSearchQuery ?? string.Empty).Trim();
            if (query.Length == 0)
            {
                RenderMenuItems(group.Items, true);
            }
            else
            {
                RenderHelpSearchResults(group, query);
            }

            ImGui.EndMenu();
        }

        /// <summary>Draws the search input at the top of the Help menu.</summary>
        private void RenderHelpSearchField()
        {
            if (_helpSearchFocusPending)
            {
                ImGui.SetKeyboardFocusHere();
                _helpSearchFocusPending = false;
            }

            ImGui.PushStyleColor(ImGuiCol.FrameBg, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, EditorTheme.Surface);
            ImGui.PushStyleColor(ImGuiCol.FrameBgActive, EditorTheme.Surface);
            ImGui.PushStyleColor(ImGuiCol.Border, EditorTheme.BorderStrong);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 6f);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1f);
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2F(8f, 5f));
            ImGui.SetNextItemWidth(360f);
            string hint = FontAwesome5.Search + "  " + Loc.T("Search");
            ImGui.InputTextWithHint("##HelpMenuSearch", hint, ref _helpSearchQuery, 128);
            ImGui.PopStyleVar(3);
            ImGui.PopStyleColor(4);
            ImGui.Dummy(new Vector2F(0f, 2f));
        }

        /// <summary>Renders filtered documentation entries and matching Help actions.</summary>
        private void RenderHelpSearchResults(AppMenuGroup group, string query)
        {
            List<DocumentationSearchResult> docs = DocumentationIndex.Search(SpaceWork?.Project.Path, query, 8);
            List<AppMenuItem> actions = new List<AppMenuItem>();
            CollectMatchingHelpItems(group.Items, query, false, actions);
            if (docs.Count > 0)
            {
                ImGui.TextDisabled(Loc.T("Documentation"));
                for (int i = 0; i < docs.Count; i++)
                {
                    DocumentationSearchResult doc = docs[i];
                    if (ImGui.MenuItem(doc.Title + "##HelpDoc" + i, string.Empty))
                    {
                        ImGui.CloseCurrentPopup();
                        HelpDocumentationPopup.OpenDocument(SpaceWork, doc.RelativePath);
                    }

                    if (ImGui.IsItemHovered())
                    {
                        ImGui.BeginTooltip();
                        ImGui.TextUnformatted(doc.RelativePath);
                        if (!string.IsNullOrEmpty(doc.Snippet))
                        {
                            ImGui.PushTextWrapPos(360f);
                            ImGui.TextWrapped(doc.Snippet);
                            ImGui.PopTextWrapPos();
                        }

                        ImGui.EndTooltip();
                    }
                }
            }

            if (actions.Count > 0)
            {
                if (docs.Count > 0)
                {
                    ImGui.Separator();
                }

                ImGui.TextDisabled(Loc.T("Help"));
                for (int i = 0; i < actions.Count; i++)
                {
                    AppMenuItem item = actions[i];
                    if (ImGui.MenuItem(item.Label, item.Shortcut ?? string.Empty))
                    {
                        TopMenuAction.ExecuteMenuAction(item.ActionId);
                    }
                }
            }

            if (docs.Count == 0 && actions.Count == 0)
            {
                ImGui.MenuItem(Loc.T("No results found."), string.Empty, false, false);
            }
        }

        /// <summary>Collects Help actions whose label or action id matches the query.</summary>
        private static void CollectMatchingHelpItems(List<AppMenuItem> items, string query, bool parentMatches,
            List<AppMenuItem> destination)
        {
            for (int i = 0; i < items.Count; i++)
            {
                AppMenuItem item = items[i];
                if (item == null || item.Separator ||
                    string.Equals(item.ActionId, "Search Documentation...", StringComparison.Ordinal))
                {
                    continue;
                }

                bool matches = parentMatches || Contains(item.Label, query) || Contains(item.ActionId, query);
                if (item.HasChildren)
                {
                    CollectMatchingHelpItems(item.Children, query, matches, destination);
                }
                else if (matches)
                {
                    destination.Add(item);
                }
            }
        }

        /// <summary>Checks for a case-insensitive substring match.</summary>
        private static bool Contains(string value, string query)
        {
            return !string.IsNullOrEmpty(value) &&
                   value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Applies the top menu styling
        /// </summary>
        private static void ApplyTopMenuStyling()
        {
            ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.FrameBg, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.WindowBg, EditorTheme.Background);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0);
        }
    }
}
