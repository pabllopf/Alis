using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Shortcut;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Graphic.Platforms;

namespace Alis.App.Engine.Menus
{
    /// <summary>
    ///     Single source of truth for the editor application menus. The same groups feed the
    ///     native macOS menu bar and the in-window ImGui menu bar on Windows, Linux and web.
    /// </summary>
    public static class EditorMenuCatalog
    {
        /// <summary>Builds a fresh list of top-level menu groups with their items and shortcuts.</summary>
        /// <param name="includeAiAgent">
        ///     Whether commands for the optional AI Agents &amp; MCP extension should be included.
        /// </param>
        public static List<AppMenuGroup> BuildGroups(bool includeAiAgent = true)
        {
            List<AppMenuGroup> groups = new List<AppMenuGroup>();

            AppMenuGroup alis = Group("Alis");
            Add(alis, "About Alis", "About Alis", Shortcuts.AboutAlis);
            Add(alis, "Preferences...", "Preferences", Shortcuts.Preferences);
            Add(alis, "Shortcuts...", "Shortcuts...", ShortcutManager.GetShortcut("Shortcuts..."));
            Separator(alis);
            Add(alis, "Open Hub", "Open Hub", "Cmd+0");
            Add(alis, "Open Editor", "Open Editor");
            Separator(alis);
            Add(alis, "Quit Alis", "Quit Alis", Shortcuts.QuitAlis);
            groups.Add(alis);

            AppMenuGroup file = Group("File");
            Add(file, "New Scene", "New Scene", Shortcuts.NewScene);
            Add(file, "Open Scene...", "Open Scene", Shortcuts.OpenScene);
            if (EngineBuildInfo.IsDebugBuild)
            {
                Add(file, "Load Sample Scene", "Load Sample Scene");
            }

            Add(file, "Revert Scene", "Revert Scene");
            Separator(file);
            Add(file, "Save", "Save", Shortcuts.Save);
            Add(file, "Save As...", "Save As", Shortcuts.SaveAs);
            Separator(file);
            Add(file, "New Project", "New Project");
            Add(file, "Open Project", "Open Project");
            Add(file, "Save Project", "Save Project");
            Add(file, "New Script", "New Script");
            Add(file, "Save Script", "Save Script");
            Add(file, "Save All Scripts", "Save All Scripts");
            Separator(file);
            Add(file, "Export...", "Export...");
            Add(file, "Build Profiles", "Build Profiles");
            Add(file, "Build And Run", "Build And Run");
            Separator(file);
            Add(file, "Close", "Close");
            groups.Add(file);

            AppMenuGroup edit = Group("Edit");
            Add(edit, "Undo", "Undo", Shortcuts.Undo);
            Add(edit, "Redo", "Redo", Shortcuts.Redo);
            Add(edit, "Undo History", "Undo History");
            Separator(edit);
            Add(edit, "Select All", "Select All", "Cmd+A");
            Add(edit, "Deselect All", "Deselect All");
            Add(edit, "Invert Selection", "Invert Selection");
            Add(edit, "Select Same Layer", "Select Same Layer");
            Add(edit, "Select Same Tag", "Select Same Tag");
            Add(edit, "Select Next Object", "Select Next Object");
            Add(edit, "Select Previous Object", "Select Previous Object");
            Separator(edit);
            Add(edit, "Cut", "Cut", Shortcuts.Cut);
            Add(edit, "Copy", "Copy", Shortcuts.Copy);
            Add(edit, "Paste", "Paste", Shortcuts.Paste);
            Add(edit, "Paste at View Center", "Paste at View Center");
            Add(edit, "Duplicate", "Duplicate", Shortcuts.Duplicate);
            Add(edit, "Rename", "Rename");
            Add(edit, "Delete", "Delete", Shortcuts.Delete);
            Separator(edit);
            Add(edit, "Frame Selected in Scene", "Frame Selected in Scene");
            Add(edit, "Frame Selected in Window under Cursor", "Frame Selected in Window under Cursor");
            Add(edit, "Lock View to Selected", "Lock View to Selected");
            Separator(edit);
            Add(edit, "Search...", "Search", Shortcuts.Search);
            Separator(edit);
            Add(edit, "Play", "Play", Shortcuts.Play);
            Add(edit, "Pause", "Pause", Shortcuts.Pause);
            Add(edit, "Step", "Step");
            Add(edit, "Stop", "Stop");
            Add(edit, "Reset Play", "Reset Play");
            Separator(edit);
            Add(edit, "Project Settings...", "Project Settings...");
            Add(edit, "Clear All PlayerPrefs", "Clear All PlayerPrefs");
            Separator(edit);
            Add(edit, "Graphics Settings...", "Graphics Settings...");
            Add(edit, "Cycle Graphics Tier", "Graphics Tier");
            Add(edit, "Toggle Color Grading", "Rendering");
            groups.Add(edit);

            AppMenuGroup view = Group("View");
            Add(view, "Toggle Grid", "Toggle Grid");
            Add(view, "Toggle Snap", "Toggle Snap");
            Separator(view);
            Add(view, "Zoom In", "Zoom In");
            Add(view, "Zoom Out", "Zoom Out");
            Add(view, "Reset Zoom", "Reset Zoom");
            Separator(view);
            Add(view, "Frame Scene", "Frame Scene");
            Add(view, "Frame Selected", "Frame Selected");
            Add(view, "Reset View", "Reset View");
            Separator(view);
            Add(view, "Toggle Fullscreen", "Toggle Fullscreen");
            Add(view, "Toggle VSync", "Toggle VSync");
            Separator(view);
            Add(view, "Show All Tool Windows", "Show All Tool Windows");
            Add(view, "Reset Layout", "Reset Layout");
            Separator(view);
            Add(view, "Scene View", "Scene View");
            Add(view, "Game View", "Game View");
            Separator(view);
            Add(view, "Projects", "Hub Projects", "Cmd+1");
            Add(view, "Installs", "Hub Installs", "Cmd+2");
            Add(view, "Learn", "Hub Learn", "Cmd+3");
            Add(view, "Community", "Hub Community", "Cmd+4");
            Add(view, "Refresh Hub", "Hub Refresh");
            Add(view, "Install Editor", "Install Editor");
            groups.Add(view);

            AppMenuGroup assets = Group("Assets");
            Add(assets, "Create", "Create");
            Add(assets, "Import New Asset...", "Import New Asset...", "Cmd+I");
            Add(assets, "Import Package...", "Import Package...");
            Add(assets, "Export Package...", "Export Package...");
            Separator(assets);
            Add(assets, "Find References In Scene", "Find References In Scene");
            Add(assets, "Open Asset...", "Open Asset...");
            Separator(assets);
            Add(assets, "Reimport", "Reimport");
            Add(assets, "Reimport All", "Reimport All");
            Add(assets, "Refresh", "Refresh");
            Add(assets, "Remove Unused Assets", "Remove Unused Assets");
            Separator(assets);
            Add(assets, "Show Assets Window", "Show Assets Window");
            groups.Add(assets);

            AppMenuGroup gameObject = Group("GameObject");
            Add(gameObject, "Create Empty", "Create Empty", "Cmd+Shift+N");
            Add(gameObject, "Create Empty Child", "Create Empty Child");
            Separator(gameObject);
            Add(gameObject, "2D Object", "2D Object");
            Add(gameObject, "Rectangle", "Rectangle");
            Add(gameObject, "Circle", "Circle");
            Add(gameObject, "Triangle", "Triangle");
            Add(gameObject, "Capsule", "Capsule");
            Add(gameObject, "Line", "Line");
            Add(gameObject, "Polygon", "Polygon");
            Add(gameObject, "Text", "Text");
            Add(gameObject, "UI Text", "UI Text");
            Separator(gameObject);
            Add(gameObject, "Audio Source", "Audio Source");
            Add(gameObject, "Audio", "Audio");
            Separator(gameObject);
            Add(gameObject, "Bring Forward", "Bring Forward");
            Add(gameObject, "Send Backward", "Send Backward");
            Separator(gameObject);
            Add(gameObject, "Align With View", "Align With View");
            Add(gameObject, "Align View to Selected", "Align View to Selected");
            Add(gameObject, "Move to View", "Move to View");
            Add(gameObject, "Rename", "Rename");
            Add(gameObject, "Duplicate", "Duplicate");
            Add(gameObject, "Delete", "Delete");
            groups.Add(gameObject);

            AppMenuGroup component = Group("Component");
            Add(component, "Add Component", "Add Component");
            Separator(component);
            Add(component, "Physics 2D", "Physics 2D");
            Add(component, "Rendering 2D", "Rendering 2D");
            Add(component, "Audio", "Add Audio Clip");
            Add(component, "UI", "UI");
            Add(component, "Scripts", "Scripts");
            Separator(component);
            Add(component, "Player Controller", "Player Controller");
            Add(component, "Patrol", "Patrol");
            Add(component, "Rotator", "Rotator");
            Add(component, "Follow Target", "Follow Target");
            Add(component, "Oscillator", "Oscillator");
            Add(component, "Trigger Actions", "Trigger Actions");
            groups.Add(component);

            AppMenuGroup tools = Group("Tools");
            Add(tools, "Sprite Editor", "Sprite Editor");
            Add(tools, "Animation Editor", "Animation Editor");
            Add(tools, "Scene Summary", "Scene Summary");
            Separator(tools);
            Add(tools, "Open Node Graph Editor", "Open Node Graph Editor");
            Add(tools, "Open Script Editor", "Open Script Editor");
            Add(tools, "Extensions...", "Extensions...");
            if (includeAiAgent)
            {
                Add(tools, "Agents...", "Agents...");
                Add(tools, "AI Assistant...", "AI Assistant...");
            }

            Add(tools, "Open Console", "Open Console");
            Add(tools, "Open Asset Browser", "Open Asset Browser");
            Add(tools, "Open Settings", "Open Settings");
            Separator(tools);
            Add(tools, "Console Command Help", "Console Command Help");
            groups.Add(tools);

            AppMenuGroup window = Group("Window");
            Add(window, "General", "General");
            Add(window, "Scene View", "Scene View");
            Add(window, "Game View", "Game View");
            Add(window, "Inspector", "Inspector");
            Add(window, "Hierarchy", "Hierarchy");
            Add(window, "Console", "Console");
            Add(window, "Node Graph", "Node Graph");
            Add(window, "Script Editor", "Script Editor");
            Add(window, "Extensions", "Extensions");
            if (includeAiAgent)
            {
                Add(window, "Agents", "Agents");
                Add(window, "AI Assistant", "AI Assistant");
            }

            Add(window, "Assets", "Assets");
            Add(window, "Project", "Project");
            Add(window, "Audio Player", "Audio Player");
            Add(window, "Preview", "Preview");
            Add(window, "Video Player", "Video Player");
            Add(window, "Runtime Metrics", "Runtime Metrics");
            Add(window, "Changes", "Changes");
            Add(window, "History", "History");
            Add(window, "Export", "Export");
            Add(window, "Settings", "Settings");
            Add(window, "Notifications", "Notifications");
            Separator(window);
            AppMenuItem demos = AppMenuItem.Submenu(Loc.T("Demos"), "Demos");
            demos.AddChild(AppMenuItem.Command(Loc.T("Icon Demo"), "Open Icon Demo"));
            demos.AddChild(AppMenuItem.Command(Loc.T("Dear ImGui Demo"), "Open Dear ImGui Demo"));
            demos.AddChild(AppMenuItem.Command(Loc.T("ImPlot Demo"), "Open ImPlot Demo"));
            demos.AddChild(AppMenuItem.Command(Loc.T("Node Editor Demo"), "Open Node Editor Demo"));
            demos.AddChild(AppMenuItem.Command(Loc.T("ImGuizmo Demo"), "Open ImGuizmo Demo"));
            demos.AddChild(AppMenuItem.SeparatorItem());
            demos.AddChild(AppMenuItem.Command(Loc.T("Close All Demos"), "Close All Demos"));
            window.Items.Add(demos);
            Separator(window);
            Add(window, "Show All Tool Windows", "Show All Tool Windows");
            Add(window, "Reset Layout", "Reset Layout");
            groups.Add(window);

            AppMenuGroup git = Group("Git");
            Add(git, "Show Changes", "Show Changes");
            Add(git, "Show History & Branches", "Show History");
            Add(git, "Initialize Repository", "Git Init");
            Separator(git);
            Add(git, "Refresh", "Git Refresh");
            Add(git, "Stage All Changes", "Git Stage All");
            Add(git, "Unstage All Changes", "Git Unstage All");
            Separator(git);
            Add(git, "Fetch", "Git Fetch");
            Add(git, "Pull", "Git Pull");
            Add(git, "Push", "Git Push");
            Add(git, "Sync", "Git Sync");
            Separator(git);
            Add(git, "Create Pull Request", "Create Pull Request");
            Add(git, "Open on GitHub", "Open on GitHub");
            groups.Add(git);

            AppMenuGroup help = Group("Help");
            Add(help, "Search Documentation...", "Search Documentation...");
            Add(help, "Documentation", "Documentation");
            Add(help, "Tutorials", "Tutorials");
            Add(help, "Support", "Support");
            Add(help, "Discussions", "Discussions");
            Add(help, "Release Notes", "Release Notes");
            Add(help, "Roadmap", "Roadmap");
            Add(help, "Download Beta...", "Download Beta...");
            AppMenuItem licenses = AppMenuItem.Submenu(Loc.T("Licenses"), "Licenses");
            licenses.AddChild(AppMenuItem.Command(Loc.T("Alis License"), "Alis License"));
            licenses.AddChild(AppMenuItem.Command(Loc.T("Third-Party Licenses"), "Third-Party Licenses"));
            licenses.AddChild(AppMenuItem.Command(Loc.T("Code of Conduct"), "Code of Conduct"));
            help.Items.Add(licenses);
            Separator(help);
            Add(help, "Report a Bug...", "Report Bug");
            groups.Add(help);

            ApplyShortcutOverrides(groups);
            return groups;
        }

        /// <summary>
        /// Applies the shortcut overrides using the specified groups
        /// </summary>
        /// <param name="groups">The groups</param>
        private static void ApplyShortcutOverrides(List<AppMenuGroup> groups)
        {
            for (int g = 0; g < groups.Count; g++)
            {
                ApplyShortcutOverrides(groups[g].Items);
            }
        }

        /// <summary>
        /// Applies the shortcut overrides using the specified items
        /// </summary>
        /// <param name="items">The items</param>
        private static void ApplyShortcutOverrides(List<AppMenuItem> items)
        {
            for (int i = 0; i < items.Count; i++)
            {
                AppMenuItem item = items[i];
                if (item == null || item.Separator)
                {
                    continue;
                }

                if (item.HasChildren)
                {
                    ApplyShortcutOverrides(item.Children);
                    continue;
                }

                ShortcutDefinition definition = ShortcutManager.FindByAction(item.ActionId);
                if (definition != null)
                {
                    item.Shortcut = ShortcutManager.GetShortcut(definition.Id);
                }
            }
        }

        /// <summary>
        /// Groups the title
        /// </summary>
        /// <param name="title">The title</param>
        /// <returns>The app menu group</returns>
        private static AppMenuGroup Group(string title) => new AppMenuGroup {Title = Loc.T(title)};

        /// <summary>
        /// Adds the group
        /// </summary>
        /// <param name="group">The group</param>
        /// <param name="label">The label</param>
        /// <param name="action">The action</param>
        /// <param name="shortcut">The shortcut</param>
        private static void Add(AppMenuGroup group, string label, string action, string shortcut = "")
        {
            group.Items.Add(AppMenuItem.Command(Loc.T(label), action, shortcut));
        }

        /// <summary>
        /// Separators the group
        /// </summary>
        /// <param name="group">The group</param>
        private static void Separator(AppMenuGroup group) => group.Items.Add(AppMenuItem.SeparatorItem());
    }
}
