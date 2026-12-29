using System;

namespace Alis.App.Engine.Shortcut
{
    /// <summary>
    ///     Backwards-compatible static shortcut labels backed by <see cref="ShortcutManager" />.
    /// </summary>
    public static class Shortcuts
    {
        /// <summary>Gets the shortcut label for the New Scene command.</summary>
        public static string NewScene => ShortcutManager.GetShortcut("New Scene");
        /// <summary>Gets the shortcut label for the Open Scene command.</summary>
        public static string OpenScene => ShortcutManager.GetShortcut("Open Scene");
        /// <summary>Gets the shortcut label for the Save command.</summary>
        public static string Save => ShortcutManager.GetShortcut("Save");
        /// <summary>Gets the shortcut label for the Save As command.</summary>
        public static string SaveAs => ShortcutManager.GetShortcut("Save As");
        /// <summary>Gets the shortcut label for the Undo command.</summary>
        public static string Undo => ShortcutManager.GetShortcut("Undo");
        /// <summary>Gets the shortcut label for the Redo command.</summary>
        public static string Redo => ShortcutManager.GetShortcut("Redo");
        /// <summary>Gets the shortcut label for the Play command.</summary>
        public static string Play => ShortcutManager.GetShortcut("Play");
        /// <summary>Gets the shortcut label for the Pause command.</summary>
        public static string Pause => ShortcutManager.GetShortcut("Pause");
        /// <summary>Gets the shortcut label for the Cut command.</summary>
        public static string Cut => ShortcutManager.GetShortcut("Cut");
        /// <summary>Gets the shortcut label for the Copy command.</summary>
        public static string Copy => ShortcutManager.GetShortcut("Copy");
        /// <summary>Gets the shortcut label for the Paste command.</summary>
        public static string Paste => ShortcutManager.GetShortcut("Paste");
        /// <summary>Gets the shortcut label for the Duplicate command.</summary>
        public static string Duplicate => ShortcutManager.GetShortcut("Duplicate");
        /// <summary>Gets the shortcut label for the Delete command.</summary>
        public static string Delete => ShortcutManager.GetShortcut("Delete");
        /// <summary>Gets the shortcut label for the Search command.</summary>
        public static string Search => ShortcutManager.GetShortcut("Search");
        /// <summary>Gets the shortcut label for the About Alis command.</summary>
        public static string AboutAlis => ShortcutManager.GetShortcut("About Alis");
        /// <summary>Gets the shortcut label for the Preferences command.</summary>
        public static string Preferences => ShortcutManager.GetShortcut("Preferences");
        /// <summary>Gets the shortcut label for the Quit Alis command.</summary>
        public static string QuitAlis => ShortcutManager.GetShortcut("Quit Alis");
    }
}
