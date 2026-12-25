using System.Collections.Generic;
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
        public static List<AppMenuGroup> BuildGroups()
        {
            List<AppMenuGroup> groups = new List<AppMenuGroup>();

            AppMenuGroup alis = Group("Alis");
            Add(alis, "About Alis", "About Alis", Shortcuts.AboutAlis);
            Add(alis, "Preferences...", "Preferences", Shortcuts.Preferences);
            Separator(alis);
            Add(alis, "Quit Alis", "Quit Alis", Shortcuts.QuitAlis);
            groups.Add(alis);

            AppMenuGroup file = Group("File");
            Add(file, "New Scene", "New Scene", Shortcuts.NewScene);
            Add(file, "Open Scene...", "Open Scene", Shortcuts.OpenScene);
            Separator(file);
            Add(file, "Save", "Save", Shortcuts.Save);
            Add(file, "Save As...", "Save As", Shortcuts.SaveAs);
            Separator(file);
            Add(file, "New Project", "New Project");
            Add(file, "Open Project", "Open Project");
            Add(file, "Save Project", "Save Project");
            Separator(file);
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
            Add(edit, "Select All", "Select All");
            Add(edit, "Deselect All", "Deselect All");
            Add(edit, "Select Children", "Select Children");
            Add(edit, "Select Prefab Root", "Select Prefab Root");
            Add(edit, "Invert Selection", "Invert Selection");
            Add(edit, "Selection Groups", "Selection Groups");
            Separator(edit);
            Add(edit, "Cut", "Cut", Shortcuts.Cut);
            Add(edit, "Copy", "Copy", Shortcuts.Copy);
            Add(edit, "Paste", "Paste", Shortcuts.Paste);
            Add(edit, "Paste Special", "Paste Special");
            Add(edit, "Duplicate", "Duplicate", Shortcuts.Duplicate);
            Add(edit, "Rename", "Rename");
            Add(edit, "Delete", "Delete", Shortcuts.Delete);
            Separator(edit);
            Add(edit, "Frame Selected in Scene", "Frame Selected in Scene");
            Add(edit, "Frame Selected in Window under Cursor", "Frame Selected in Window under Cursor");
            Add(edit, "Lock View to Selected", "Lock View to Selected");
            Separator(edit);
            Add(edit, "Search", "Search", Shortcuts.Search);
            Separator(edit);
            Add(edit, "Play", "Play", Shortcuts.Play);
            Add(edit, "Pause", "Pause", Shortcuts.Pause);
            Add(edit, "Step", "Step");
            Add(edit, "Stop", "Stop");
            Separator(edit);
            Add(edit, "Project Settings...", "Project Settings...");
            Add(edit, "Clear All PlayerPrefs", "Clear All PlayerPrefs");
            Separator(edit);
            Add(edit, "Lighting", "Lighting");
            Add(edit, "Graphics Tier", "Graphics Tier");
            Add(edit, "Rendering", "Rendering");
            groups.Add(edit);

            AppMenuGroup view = Group("View");
            Add(view, "Toggle Grid", "Toggle Grid");
            Add(view, "Toggle Snap", "Toggle Snap");
            Separator(view);
            Add(view, "Frame Scene", "Frame Scene");
            Add(view, "Frame Selected", "Frame Selected");
            Add(view, "Reset View", "Reset View");
            Add(view, "Reset Layout", "Reset Layout");
            Separator(view);
            Add(view, "Scene View", "Scene View");
            Add(view, "Game View", "Game View");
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
            Add(gameObject, "UI", "UI");
            Separator(gameObject);
            Add(gameObject, "Light", "Light");
            Add(gameObject, "Audio", "Audio");
            Separator(gameObject);
            Add(gameObject, "Tilemap", "Tilemap");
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
            Add(component, "Audio", "Audio");
            Add(component, "UI", "UI");
            Add(component, "Scripts", "Scripts");
            groups.Add(component);

            AppMenuGroup tools = Group("Tools");
            Add(tools, "Sprite Editor", "Sprite Editor");
            Add(tools, "Tilemap Editor", "Tilemap Editor");
            Add(tools, "Animation Editor", "Animation Editor");
            Separator(tools);
            Add(tools, "Open Node Graph Editor", "Open Node Graph Editor");
            Add(tools, "Open Console", "Open Console");
            Add(tools, "Open Asset Browser", "Open Asset Browser");
            Add(tools, "Open Settings", "Open Settings");
            Separator(tools);
            Add(tools, "Custom Tools...", "Custom Tools...");
            groups.Add(tools);

            AppMenuGroup window = Group("Window");
            Add(window, "General", "General");
            Add(window, "Scene View", "Scene View");
            Add(window, "Game View", "Game View");
            Add(window, "Inspector", "Inspector");
            Add(window, "Hierarchy", "Hierarchy");
            Add(window, "Console", "Console");
            Add(window, "Node Graph", "Node Graph");
            Add(window, "Assets", "Assets");
            Add(window, "Project", "Project");
            Add(window, "Audio Player", "Audio Player");
            Add(window, "Preview", "Preview");
            Add(window, "Video Player", "Video Player");
            Add(window, "Settings", "Settings");
            Separator(window);
            Add(window, "Reset Layout", "Reset Layout");
            groups.Add(window);

            AppMenuGroup help = Group("Help");
            Add(help, "About Alis", "About Alis");
            Add(help, "Preferences...", "Preferences");
            Separator(help);
            Add(help, "Alis Manual", "Alis Manual");
            Add(help, "API Reference", "API Reference");
            Add(help, "Report Bug", "Report Bug");
            Separator(help);
            Add(help, "Quit Alis", "Quit Alis");
            groups.Add(help);

            AppMenuGroup language = Group("Language");
            foreach (LanguageInfo info in Loc.Languages)
            {
                language.Items.Add(AppMenuItem.Command(info.NativeName, "language:" + info.Code));
            }

            groups.Add(language);

            return groups;
        }

        private static AppMenuGroup Group(string title) => new AppMenuGroup {Title = Loc.T(title)};

        private static void Add(AppMenuGroup group, string label, string action, string shortcut = "")
        {
            group.Items.Add(AppMenuItem.Command(Loc.T(label), action, shortcut));
        }

        private static void Separator(AppMenuGroup group) => group.Items.Add(AppMenuItem.SeparatorItem());
    }
}
