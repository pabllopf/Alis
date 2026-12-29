using System;
using Alis.App.Engine.Core;
using Alis.App.Engine.Extensions;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.Platforms;

namespace Alis.App.Engine.Menus
{
    /// <summary>
    ///     Installs and manages the native macOS application menu bar from the shared editor
    ///     menu catalog. On non-macOS hosts it stays inert and the in-window menu bar is used.
    /// </summary>
    /// <seealso cref="IMenu" />
    public class TopMenuMac : IMenu
    {
        /// <summary>
        /// The install attempted
        /// </summary>
        private bool _installAttempted;
        /// <summary>
        /// The language subscribed
        /// </summary>
        private bool _languageSubscribed;
        /// <summary>
        /// The installed with ai agent
        /// </summary>
        private bool _installedWithAiAgent;
        /// <summary>
        /// The installed ai agent known
        /// </summary>
        private bool _installedAiAgentKnown;

        /// <summary>
        ///     Initializes a new instance of the <see cref="TopMenuMac" /> class.
        /// </summary>
        /// <param name="spaceWork">The space work.</param>
        public TopMenuMac(SpaceWork spaceWork)
        {
            SpaceWork = spaceWork;
            TopMenuAction.SetSpaceWork(spaceWork);
        }

        /// <summary>Gets the value of the space work.</summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>Gets whether the native macOS menu bar is currently installed.</summary>
        public bool IsNativeMenuActive => NativeMenuInstalledOverride != null
            ? NativeMenuInstalledOverride()
            : NativeAppMenu.IsInstalled;

        /// <summary>Gets whether macOS is currently presenting the window in native fullscreen.</summary>
        public bool IsMacOsFullscreen
        {
            get
            {
                bool isMac = IsMacOsOverride != null ? IsMacOsOverride() : OperatingSystem.IsMacOS();
                if (!isMac)
                {
                    return false;
                }

                if (IsFullscreenOverride != null)
                {
                    return IsFullscreenOverride();
                }

                return GraphicsRuntime.Platform is IWindowModePlatform windowMode && windowMode.IsFullscreen;
            }
        }

        /// <summary>
        ///     Gets whether the editor/Hub must draw the top menus inside the window (Windows/Linux
        ///     behavior). On macOS this is true while the native menu bar is hidden by native
        ///     fullscreen mode.
        /// </summary>
        public bool ShouldUseInWindowMenuBar
        {
            get
            {
                bool isMac = IsMacOsOverride != null ? IsMacOsOverride() : OperatingSystem.IsMacOS();
                bool nativeActive = IsNativeMenuActive;
                bool fullscreen = IsMacOsFullscreen;
                return ShouldRenderInWindowMenuBar(isMac, nativeActive, fullscreen);
            }
        }

        /// <summary>
        ///     Gets whether the macOS native menu layout offsets (rather than the standard
        ///     Windows/Linux in-window menu layout) should be used for the workspace chrome.
        /// </summary>
        public bool UseNativeMacMenuLayout => !ShouldUseInWindowMenuBar;

        /// <summary>
        ///     Pure logic deciding between native macOS menu bar and in-window menus. Native menus
        ///     are used only on a windowed macOS host; fullscreen always falls back to in-window
        ///     menus like Windows/Linux so the menu remains visible and reachable.
        /// </summary>
        internal static bool ShouldRenderInWindowMenuBar(bool isMacOs, bool nativeMenuActive, bool fullscreen)
        {
            if (!isMacOs)
            {
                return true;
            }

            return !nativeMenuActive || fullscreen;
        }

        /// <summary>
        /// Gets or sets the value of the is mac os override
        /// </summary>
        internal Func<bool> IsMacOsOverride { get; set; }
        /// <summary>
        /// Gets or sets the value of the is fullscreen override
        /// </summary>
        internal Func<bool> IsFullscreenOverride { get; set; }
        /// <summary>
        /// Gets or sets the value of the native menu installed override
        /// </summary>
        internal Func<bool> NativeMenuInstalledOverride { get; set; }

        /// <summary>
        ///     Installs the native macOS menu bar once when running on macOS with a live editor.
        ///     Returns true when the native menu is active.
        /// </summary>
        public bool EnsureInstalled()
        {
            bool isMac = IsMacOsOverride != null ? IsMacOsOverride() : OperatingSystem.IsMacOS();
            if (!isMac)
            {
                return false;
            }

            if (NativeMenuInstalledOverride != null)
            {
                return NativeMenuInstalledOverride();
            }

            if (NativeAppMenu.IsInstalled)
            {
                bool currentAiAgent = AiAgentExtension.IsAvailable(SpaceWork);
                if (_installedAiAgentKnown && currentAiAgent != _installedWithAiAgent)
                {
                    InstallMenu(currentAiAgent);
                }

                return true;
            }

            if (_installAttempted || SpaceWork?.Editor == null)
            {
                return NativeAppMenu.IsInstalled;
            }

            _installAttempted = true;
            if (!_languageSubscribed)
            {
                _languageSubscribed = true;
                Loc.LanguageChanged += OnLanguageChanged;
            }

            InstallMenu(AiAgentExtension.IsAvailable(SpaceWork));
            return NativeAppMenu.IsInstalled;
        }

        /// <summary>Rebuilds the native macOS menu when it is already installed.</summary>
        public void RefreshMenus()
        {
            if (!NativeAppMenu.IsInstalled)
            {
                return;
            }

            InstallMenu(AiAgentExtension.IsAvailable(SpaceWork));
        }

        /// <summary>
        /// Installs the menu using the specified include ai agent
        /// </summary>
        /// <param name="includeAiAgent">The include ai agent</param>
        private void InstallMenu(bool includeAiAgent)
        {
            NativeAppMenu.Install(EditorMenuCatalog.BuildGroups(includeAiAgent), TopMenuAction.ExecuteMenuAction);
            _installedWithAiAgent = includeAiAgent;
            _installedAiAgentKnown = true;
        }

        /// <summary>
        /// Ons the language changed using the specified language
        /// </summary>
        /// <param name="language">The language</param>
        private void OnLanguageChanged(string language)
        {
            if (_installAttempted && SpaceWork?.Editor != null)
            {
                InstallMenu(AiAgentExtension.IsAvailable(SpaceWork));
            }
        }

        /// <summary>Initializes this instance.</summary>
        public void Initialize()
        {
        }

        /// <summary>Starts this instance.</summary>
        public void Start()
        {
        }

        /// <summary>Updates this instance.</summary>
        public void Update()
        {
        }

        /// <summary>
        ///     Ensures the native menu exists on macOS. Safe to call from tests and non-macOS hosts.
        /// </summary>
        public void Render()
        {
            EnsureInstalled();
        }
    }
}
