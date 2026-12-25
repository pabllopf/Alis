using System;
using Alis.App.Engine.Core;
using Alis.Core.Aspect.Data.Localization;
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
        private bool _installAttempted;
        private bool _languageSubscribed;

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
        public bool IsNativeMenuActive => NativeAppMenu.IsInstalled;

        /// <summary>
        ///     Installs the native macOS menu bar once when running on macOS with a live editor.
        ///     Returns true when the native menu is active.
        /// </summary>
        public bool EnsureInstalled()
        {
            if (!OperatingSystem.IsMacOS())
            {
                return false;
            }

            if (NativeAppMenu.IsInstalled)
            {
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

            NativeAppMenu.Install(EditorMenuCatalog.BuildGroups(), TopMenuAction.ExecuteMenuAction);
            return NativeAppMenu.IsInstalled;
        }

        private void OnLanguageChanged(string language)
        {
            if (_installAttempted && SpaceWork?.Editor != null)
            {
                NativeAppMenu.Install(EditorMenuCatalog.BuildGroups(), TopMenuAction.ExecuteMenuAction);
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
