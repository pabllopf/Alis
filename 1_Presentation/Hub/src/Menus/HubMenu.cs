using System;
using System.Collections.Generic;
using Alis.App.Hub.Core;
using Alis.App.Hub.Localization;
using Alis.App.Hub.Utils;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Hub.Menus
{
    /// <summary>
    ///     Shared Hub menu definition used by the native macOS menu bar and the in-window
    ///     ImGui menu bar on Windows, Linux and web.
    /// </summary>
    public static class HubMenuCatalog
    {
        /// <summary>Builds the top-level Hub menu groups.</summary>
        public static List<AppMenuGroup> BuildGroups()
        {
            string mod = OperatingSystem.IsMacOS() ? "Cmd" : "Ctrl";
            List<AppMenuGroup> groups = new List<AppMenuGroup>();

            AppMenuGroup alis = Group("Alis");
            Add(alis, "About Alis", "About Alis");
            Add(alis, "Preferences...", "Preferences", mod + "+,");
            Separator(alis);
            Add(alis, "Quit Alis", "Quit Alis", mod + "+Q");
            groups.Add(alis);

            AppMenuGroup file = Group("File");
            Add(file, "New Project", "New Project", mod + "+N");
            Add(file, "Install Editor", "Install Editor", mod + "+I");
            Separator(file);
            Add(file, "Refresh", "Refresh", mod + "+R");
            Separator(file);
            Add(file, "Quit Alis", "Quit Alis", mod + "+Q");
            groups.Add(file);

            AppMenuGroup view = Group("View");
            Add(view, "Projects", "Projects", mod + "+1");
            Add(view, "Installs", "Installs", mod + "+2");
            Add(view, "Learn", "Learn", mod + "+3");
            Add(view, "Community", "Community", mod + "+4");
            Separator(view);
            Add(view, "Preferences...", "Preferences", mod + "+,");
            groups.Add(view);

            AppMenuGroup help = Group("Help");
            Add(help, "Alis Website", "Alis Website");
            Add(help, "Documentation", "Documentation");
            Add(help, "Report a Bug", "Report a Bug");
            Separator(help);
            Add(help, "About Alis", "About Alis");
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

    /// <summary>Executes Hub menu commands against the active Hub window.</summary>
    public static class HubMenuAction
    {
        private const string AlisWebsiteUrl = "https://www.alisengine.com";
        private const string DocumentationUrl = "https://www.alisengine.com/en/v0.4.0/api/Alis.html";
        private const string BugReportUrl = "https://github.com/pabllopf/Alis/issues/new";

        private static SpaceWork _spaceWork;

        /// <summary>Sets the space work used by subsequent Hub menu commands.</summary>
        public static void SetSpaceWork(SpaceWork spaceWork)
        {
            _spaceWork = spaceWork;
        }

        /// <summary>Executes the named Hub action without throwing.</summary>
        public static void Execute(string action)
        {
            try
            {
                if (action != null && action.StartsWith("language:", StringComparison.OrdinalIgnoreCase))
                {
                    HubLocalization.SetLanguage(action.Substring("language:".Length));
                    return;
                }

                switch (action)
                {
                    case "About Alis":
                        _spaceWork?.HubWindow.RequestAbout();
                        break;
                    case "Preferences":
                        _spaceWork?.HubWindow.RequestPreferences();
                        break;
                    case "Quit Alis":
                        if (_spaceWork != null)
                        {
                            _spaceWork.QuitRequested = true;
                            _spaceWork.IsRunning = false;
                        }

                        break;
                    case "New Project":
                    case "Projects":
                        _spaceWork?.HubWindow.SelectSection(0);
                        break;
                    case "Install Editor":
                    case "Installs":
                        _spaceWork?.HubWindow.SelectSection(1);
                        break;
                    case "Learn":
                        _spaceWork?.HubWindow.SelectSection(2);
                        break;
                    case "Community":
                        _spaceWork?.HubWindow.SelectSection(3);
                        break;
                    case "Refresh":
                        _spaceWork?.HubWindow.RefreshActiveSection();
                        break;
                    case "Alis Website":
                        PlatformLauncher.OpenUrl(AlisWebsiteUrl);
                        break;
                    case "Documentation":
                        PlatformLauncher.OpenUrl(DocumentationUrl);
                        break;
                    case "Report a Bug":
                        PlatformLauncher.OpenUrl(BugReportUrl);
                        break;
                }
            }
            catch
            {
                // Keep menu interactions safe on every platform.
            }
        }
    }

    /// <summary>Installs the native Hub menu bar on macOS and reports whether it is active.</summary>
    public static class HubMenu
    {
        private static bool _installAttempted;

        /// <summary>Gets whether the native AppKit menu is active.</summary>
        public static bool IsNativeMenuActive => NativeAppMenu.IsInstalled;

        /// <summary>
        ///     Installs the native macOS menu bar once when running on macOS. Returns true when
        ///     the native menu is active; other platforms return false and use the ImGui menu.
        /// </summary>
        public static bool EnsureNativeMenu()
        {
            if (!OperatingSystem.IsMacOS())
            {
                return false;
            }

            if (NativeAppMenu.IsInstalled)
            {
                return true;
            }

            if (_installAttempted)
            {
                return false;
            }

            _installAttempted = true;
            Loc.LanguageChanged += OnLanguageChanged;
            NativeAppMenu.Install(HubMenuCatalog.BuildGroups(), HubMenuAction.Execute);
            return NativeAppMenu.IsInstalled;
        }

        private static void OnLanguageChanged(string language)
        {
            if (_installAttempted)
            {
                NativeAppMenu.Install(HubMenuCatalog.BuildGroups(), HubMenuAction.Execute);
            }
        }
    }
}
