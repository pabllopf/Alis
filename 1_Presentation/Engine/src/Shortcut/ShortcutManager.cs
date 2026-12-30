using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Alis.Core.Aspect.Data.Localization;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Menus;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Shortcut
{
    /// <summary>Behavior category shown in the Shortcuts window table.</summary>
    public enum ShortcutType
    {
        /// <summary>One-shot editor command.</summary>
        Action,
        /// <summary>Held modifier/modifier-like shortcut.</summary>
        Clutch,
        /// <summary>Global application command available in any workspace mode.</summary>
        Global
    }

    /// <summary>Immutable description of one configurable editor command shortcut.</summary>
    public sealed class ShortcutDefinition
    {
        /// <summary>Stable shortcut/command identifier.</summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>Menu or editor action identifier dispatched when triggered.</summary>
        public string ActionId { get; set; } = string.Empty;
        /// <summary>Localization key for the command label.</summary>
        public string LabelKey { get; set; } = string.Empty;
        /// <summary>Category displayed in the Shortcuts window.</summary>
        public string Category { get; set; } = "Editor";
        /// <summary>Context label displayed in the Shortcuts window.</summary>
        public string Context { get; set; } = "Editor";
        /// <summary>Command type displayed in the Shortcuts window.</summary>
        public ShortcutType Type { get; set; } = ShortcutType.Action;
        /// <summary>Platform default shortcut label.</summary>
        public string DefaultShortcut { get; set; } = string.Empty;
    }

    /// <summary>Parsed shortcut chord used for matching, capture and formatting.</summary>
    public struct ShortcutBinding
    {
        /// <summary>Whether the Command/Super modifier is required.</summary>
        public bool Cmd;
        /// <summary>Whether the Ctrl modifier is required.</summary>
        public bool Ctrl;
        /// <summary>Whether the Alt/Option modifier is required.</summary>
        public bool Alt;
        /// <summary>Whether Shift is required.</summary>
        public bool Shift;
        /// <summary>ImGui key matching the key chord.</summary>
        public ImGuiKey Key;

        /// <summary>Returns whether this binding contains any input.</summary>
        public bool IsValid => Key != ImGuiKey.None;

        /// <summary>Updates a binding from a display label such as <c>Cmd+Shift+S</c>.</summary>
        public static bool TryParse(string text, out ShortcutBinding binding)
        {
            binding = default;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            string[] parts = text.Split('+');
            string keyToken = string.Empty;
            for (int i = 0; i < parts.Length; i++)
            {
                string token = parts[i].Trim();
                if (token.Length == 0)
                {
                    continue;
                }

                switch (token.ToLowerInvariant())
                {
                    case "cmd":
                    case "command":
                    case "super":
                    case "meta":
                        binding.Cmd = true;
                        break;
                    case "ctrl":
                    case "control":
                        binding.Ctrl = true;
                        break;
                    case "alt":
                    case "option":
                    case "opt":
                        binding.Alt = true;
                        break;
                    case "shift":
                        binding.Shift = true;
                        break;
                    default:
                        if (keyToken.Length > 0)
                        {
                            binding = default;
                            return false;
                        }

                        keyToken = token;
                        break;
                }
            }

            if (!TryParseKey(keyToken, out binding.Key))
            {
                binding = default;
                return false;
            }

            return true;
        }

        /// <summary>Formats the binding using platform-appropriate modifier labels.</summary>
        public string Format()
        {
            if (Key == ImGuiKey.None)
            {
                return string.Empty;
            }

            StringBuilder builder = new StringBuilder();
            AppendModifier(builder, Cmd, "Cmd");
            AppendModifier(builder, Ctrl, "Ctrl");
            AppendModifier(builder, Alt, "Alt");
            AppendModifier(builder, Shift, "Shift");
            if (builder.Length > 0)
            {
                builder.Append('+');
            }

            builder.Append(KeyDisplayName(Key));
            return builder.ToString();
        }

        /// <summary>Returns whether the supplied ImGui keyboard state matches this chord.</summary>
        public bool Matches(ImGuiIoPtr io)
        {
            if (Key == ImGuiKey.None || io.NativePtr == IntPtr.Zero)
            {
                return false;
            }

            if (io.KeySuper != Cmd || io.KeyCtrl != Ctrl || io.KeyAlt != Alt || io.KeyShift != Shift)
            {
                return false;
            }

            return ImGui.IsKeyPressed(Key, false);
        }

        /// <summary>
        /// Appends the modifier using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="active">The active</param>
        /// <param name="label">The label</param>
        private static void AppendModifier(StringBuilder builder, bool active, string label)
        {
            if (!active)
            {
                return;
            }

            if (builder.Length > 0)
            {
                builder.Append('+');
            }

            builder.Append(label);
        }

        /// <summary>
        /// Tries the parse key using the specified token
        /// </summary>
        /// <param name="token">The token</param>
        /// <param name="key">The key</param>
        /// <returns>The bool</returns>
        private static bool TryParseKey(string token, out ImGuiKey key)
        {
            key = ImGuiKey.None;
            if (string.IsNullOrEmpty(token))
            {
                return false;
            }

            string lower = token.ToLowerInvariant();
            if (lower.Length == 1)
            {
                char c = char.ToUpperInvariant(lower[0]);
                if (c >= 'A' && c <= 'Z')
                {
                    key = (ImGuiKey) ((int) ImGuiKey.A + (c - 'A'));
                    return true;
                }

                if (c >= '0' && c <= '9')
                {
                    key = (ImGuiKey) ((int) ImGuiKey._0 + (c - '0'));
                    return true;
                }
            }

            switch (lower)
            {
                case "f1": key = ImGuiKey.F1; return true;
                case "f2": key = ImGuiKey.F2; return true;
                case "f3": key = ImGuiKey.F3; return true;
                case "f4": key = ImGuiKey.F4; return true;
                case "f5": key = ImGuiKey.F5; return true;
                case "f6": key = ImGuiKey.F6; return true;
                case "f7": key = ImGuiKey.F7; return true;
                case "f8": key = ImGuiKey.F8; return true;
                case "f9": key = ImGuiKey.F9; return true;
                case "f10": key = ImGuiKey.F10; return true;
                case "f11": key = ImGuiKey.F11; return true;
                case "f12": key = ImGuiKey.F12; return true;
                case "del":
                case "delete":
                    key = ImGuiKey.Delete;
                    return true;
                case "backspace":
                case "back":
                    key = ImGuiKey.Backspace;
                    return true;
                case "enter":
                case "return":
                    key = ImGuiKey.Enter;
                    return true;
                case "esc":
                case "escape":
                    key = ImGuiKey.Escape;
                    return true;
                case "space":
                    key = ImGuiKey.Space;
                    return true;
                case "tab":
                    key = ImGuiKey.Tab;
                    return true;
                case "left":
                    key = ImGuiKey.LeftArrow;
                    return true;
                case "right":
                    key = ImGuiKey.RightArrow;
                    return true;
                case "up":
                    key = ImGuiKey.UpArrow;
                    return true;
                case "down":
                    key = ImGuiKey.DownArrow;
                    return true;
                case "home":
                    key = ImGuiKey.Home;
                    return true;
                case "end":
                    key = ImGuiKey.End;
                    return true;
                case "pageup":
                case "pgup":
                    key = ImGuiKey.PageUp;
                    return true;
                case "pagedown":
                case "pgdn":
                    key = ImGuiKey.PageDown;
                    return true;
                case "insert":
                case "ins":
                    key = ImGuiKey.Insert;
                    return true;
                case "minus":
                case "-":
                    key = ImGuiKey.Minus;
                    return true;
                case "equal":
                case "=":
                    key = ImGuiKey.Equal;
                    return true;
                case "comma":
                case ",":
                    key = ImGuiKey.Comma;
                    return true;
                case "period":
                case ".":
                    key = ImGuiKey.Period;
                    return true;
                case "slash":
                case "/":
                    key = ImGuiKey.Slash;
                    return true;
                case "backslash":
                case "\\":
                    key = ImGuiKey.Backslash;
                    return true;
                case "semicolon":
                case ";":
                    key = ImGuiKey.Semicolon;
                    return true;
                case "apostrophe":
                case "'":
                    key = ImGuiKey.Apostrophe;
                    return true;
                case "leftbracket":
                case "[":
                    key = ImGuiKey.LeftBracket;
                    return true;
                case "rightbracket":
                case "]":
                    key = ImGuiKey.RightBracket;
                    return true;
                case "grave":
                case "`":
                    key = ImGuiKey.GraveAccent;
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Returns the display token for an ImGui key.</summary>
        public static string GetKeyDisplayName(ImGuiKey key) => KeyDisplayName(key);

        /// <summary>
        /// Keys the display name using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>The string</returns>
        private static string KeyDisplayName(ImGuiKey key)
        {
            if ((int) key >= (int) ImGuiKey.A && (int) key <= (int) ImGuiKey.Z)
            {
                return ((char) ('A' + ((int) key - (int) ImGuiKey.A))).ToString();
            }

            if ((int) key >= (int) ImGuiKey._0 && (int) key <= (int) ImGuiKey._9)
            {
                return ((char) ('0' + ((int) key - (int) ImGuiKey._0))).ToString();
            }

            switch (key)
            {
                case ImGuiKey.Delete: return "Del";
                case ImGuiKey.Backspace: return "Backspace";
                case ImGuiKey.Enter: return "Enter";
                case ImGuiKey.Escape: return "Esc";
                case ImGuiKey.Space: return "Space";
                case ImGuiKey.Tab: return "Tab";
                case ImGuiKey.LeftArrow: return "Left";
                case ImGuiKey.RightArrow: return "Right";
                case ImGuiKey.UpArrow: return "Up";
                case ImGuiKey.DownArrow: return "Down";
                case ImGuiKey.Home: return "Home";
                case ImGuiKey.End: return "End";
                case ImGuiKey.PageUp: return "PageUp";
                case ImGuiKey.PageDown: return "PageDown";
                case ImGuiKey.Insert: return "Ins";
                case ImGuiKey.Minus: return "-";
                case ImGuiKey.Equal: return "=";
                case ImGuiKey.Comma: return ",";
                case ImGuiKey.Period: return ".";
                case ImGuiKey.Slash: return "/";
                case ImGuiKey.Backslash: return "\\";
                case ImGuiKey.Semicolon: return ";";
                case ImGuiKey.Apostrophe: return "'";
                case ImGuiKey.LeftBracket: return "[";
                case ImGuiKey.RightBracket: return "]";
                case ImGuiKey.GraveAccent: return "`";
            }

            for (int offset = 0; offset <= (int) ImGuiKey.F12 - (int) ImGuiKey.F1; offset++)
            {
                if ((int) key == (int) ImGuiKey.F1 + offset)
                {
                    return "F" + (offset + 1);
                }
            }

            return ImGui.GetKeyName(key);
        }
    }

    /// <summary>Default catalog, overrides, persistence and keyboard dispatch for editor shortcuts.</summary>
    public static class ShortcutManager
    {
        /// <summary>
        /// The shortcut definition
        /// </summary>
        private static readonly List<ShortcutDefinition> Catalog = new List<ShortcutDefinition>();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private static readonly Dictionary<string, ShortcutDefinition> ById =
            new Dictionary<string, ShortcutDefinition>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private static readonly Dictionary<string, ShortcutDefinition> ByAction =
            new Dictionary<string, ShortcutDefinition>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private static readonly Dictionary<string, string> Overrides =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private static readonly Dictionary<string, string> Aliases =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Frame Selected in Scene"] = "Frame Selected",
                ["Frame Selected in Window under Cursor"] = "Frame Selected",
                ["Frame Selected"] = "Frame Selected"
            };

        /// <summary>
        /// The compiled shortcut
        /// </summary>
        private struct CompiledShortcut
        {
            /// <summary>
            /// The definition
            /// </summary>
            public ShortcutDefinition Definition;
            /// <summary>
            /// The binding
            /// </summary>
            public ShortcutBinding Binding;
        }

        /// <summary>
        /// The compiled shortcut
        /// </summary>
        private static readonly List<CompiledShortcut> Compiled = new List<CompiledShortcut>();
        /// <summary>
        /// The compiled dirty
        /// </summary>
        private static bool _compiledDirty = true;

        /// <summary>Raised after overrides change.</summary>
        public static event Action Changed;

        /// <summary>Marks the parsed shortcut cache dirty and raises <see cref="Changed" />.</summary>
        private static void NotifyChanged()
        {
            _compiledDirty = true;
            Changed?.Invoke();
        }

        /// <summary>Gets whether the Shortcuts window is currently capturing a new chord.</summary>
        public static bool IsCapturing { get; internal set; }

        /// <summary>Gets all shortcut definitions in display order.</summary>
        public static IReadOnlyList<ShortcutDefinition> Definitions => Catalog;

        /// <summary>Gets the currently selected preset label.</summary>
        public static string PresetName => Overrides.Count == 0 ? "Default" : "Custom";

        /// <summary>
        /// Initializes a new instance of the <see cref="ShortcutManager"/> class
        /// </summary>
        static ShortcutManager()
        {
            BuildCatalog();
        }

        /// <summary>
        /// Primaries the suffix
        /// </summary>
        /// <param name="suffix">The suffix</param>
        /// <returns>The string</returns>
        private static string Primary(string suffix) => (OperatingSystem.IsMacOS() ? "Cmd" : "Ctrl") + suffix;
        /// <summary>
        /// Platforms the mac
        /// </summary>
        /// <param name="mac">The mac</param>
        /// <param name="other">The other</param>
        /// <returns>The string</returns>
        private static string Platform(string mac, string other) => OperatingSystem.IsMacOS() ? mac : other;
        /// <summary>
        /// Gets the value of the delete shortcut
        /// </summary>
        private static string DeleteShortcut => OperatingSystem.IsMacOS() ? "Cmd+Backspace" : "Del";

        /// <summary>
        /// Adds the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="labelKey">The label key</param>
        /// <param name="category">The category</param>
        /// <param name="context">The context</param>
        /// <param name="type">The type</param>
        /// <param name="defaultShortcut">The default shortcut</param>
        /// <param name="actionId">The action id</param>
        private static void Add(string id, string labelKey, string category, string context,
            ShortcutType type, string defaultShortcut, string actionId = null)
        {
            ShortcutDefinition definition = new ShortcutDefinition
            {
                Id = id,
                ActionId = actionId ?? id,
                LabelKey = labelKey,
                Category = category,
                Context = context,
                Type = type,
                DefaultShortcut = defaultShortcut ?? string.Empty
            };
            Catalog.Add(definition);
            ById[id] = definition;
            if (!ByAction.ContainsKey(definition.ActionId))
            {
                ByAction[definition.ActionId] = definition;
            }
        }

        /// <summary>
        /// Builds the catalog
        /// </summary>
        private static void BuildCatalog()
        {
            // Main menu / global commands.
            Add("About Alis", "About Alis", "Main Menu", "Global", ShortcutType.Global, Platform("Cmd+I", "Ctrl+I"));
            Add("Preferences", "Preferences...", "Main Menu", "Global", ShortcutType.Global, Platform("Cmd+,", "Ctrl+,"));
            Add("Shortcuts...", "Shortcuts...", "Main Menu", "Global", ShortcutType.Global, Platform("Cmd+Alt+K", "Ctrl+Alt+K"));
            Add("Open Hub", "Open Hub", "Main Menu", "Global", ShortcutType.Global, Platform("Cmd+0", "Ctrl+0"));
            Add("Open Editor", "Open Editor", "Main Menu", "Global", ShortcutType.Global, Platform("Cmd+Alt+0", "Ctrl+Alt+0"));
            Add("Quit Alis", "Quit Alis", "Main Menu", "Global", ShortcutType.Global, Platform("Cmd+Q", "Ctrl+Q"));
            Add("Hub Projects", "Projects", "Main Menu", "Hub", ShortcutType.Global, Platform("Cmd+1", "Ctrl+1"));
            Add("Hub Installs", "Installs", "Main Menu", "Hub", ShortcutType.Global, Platform("Cmd+2", "Ctrl+2"));
            Add("Hub Learn", "Learn", "Main Menu", "Hub", ShortcutType.Global, Platform("Cmd+3", "Ctrl+3"));
            Add("Hub Community", "Community", "Main Menu", "Hub", ShortcutType.Global, Platform("Cmd+4", "Ctrl+4"));

            // File.
            Add("New Scene", "New Scene", "File", "Main Menu", ShortcutType.Action, Primary("+N"));
            Add("Open Scene", "Open Scene...", "File", "Main Menu", ShortcutType.Action, Primary("+O"));
            Add("Load Sample Scene", "Load Sample Scene", "File", "Main Menu", ShortcutType.Action, Platform("Cmd+Alt+L", "Ctrl+Alt+L"));
            Add("Revert Scene", "Revert Scene", "File", "Main Menu", ShortcutType.Action, Platform("Cmd+Alt+R", "Ctrl+Alt+R"));
            Add("Save", "Save", "File", "Main Menu", ShortcutType.Action, Primary("+S"));
            Add("Save As", "Save As...", "File", "Main Menu", ShortcutType.Action, Primary("+Shift+S"));
            Add("New Project", "New Project", "File", "Main Menu", ShortcutType.Action, Platform("Cmd+Alt+Shift+P", "Ctrl+Alt+Shift+P"));
            Add("Open Project", "Open Project", "File", "Main Menu", ShortcutType.Action, Platform("Cmd+Alt+Shift+O", "Ctrl+Alt+Shift+O"));
            Add("Save Project", "Save Project", "File", "Main Menu", ShortcutType.Action, Platform("Cmd+Alt+Shift+S", "Ctrl+Alt+Shift+S"));
            Add("New Script", "New Script", "File", "Main Menu", ShortcutType.Action, Platform("Cmd+Alt+Shift+C", "Ctrl+Alt+Shift+C"));
            Add("Save Script", "Save Script", "File", "Main Menu", ShortcutType.Action, Platform("Cmd+Alt+S", "Ctrl+Alt+S"));
            Add("Save All Scripts", "Save All Scripts", "File", "Main Menu", ShortcutType.Action, Platform("Cmd+Alt+Shift+X", "Ctrl+Alt+Shift+X"));
            Add("Export...", "Export...", "File", "Main Menu", ShortcutType.Action, Platform("Cmd+Alt+E", "Ctrl+Alt+E"));
            Add("Build Profiles", "Build Profiles", "File", "Main Menu", ShortcutType.Action, Platform("Cmd+Alt+B", "Ctrl+Alt+B"));
            Add("Build And Run", "Build And Run", "File", "Main Menu", ShortcutType.Action, "F5");
            Add("Close", "Close", "File", "Main Menu", ShortcutType.Action, Primary("+W"));

            // Edit / selection / clipboard.
            Add("Undo", "Undo", "Edit", "Scene", ShortcutType.Action, Primary("+Z"));
            Add("Redo", "Redo", "Edit", "Scene", ShortcutType.Action, Platform("Cmd+Shift+Z", "Ctrl+Shift+Z"));
            Add("Undo History", "Undo History", "Edit", "Scene", ShortcutType.Action, Platform("Cmd+Alt+Z", "Ctrl+Alt+Z"));
            Add("Select All", "Select All", "Edit", "Scene", ShortcutType.Action, Primary("+A"));
            Add("Deselect All", "Deselect All", "Edit", "Scene", ShortcutType.Action, Platform("Cmd+Shift+A", "Ctrl+Shift+A"));
            Add("Invert Selection", "Invert Selection", "Edit", "Scene", ShortcutType.Action, Platform("Cmd+Shift+I", "Ctrl+Shift+I"));
            Add("Select Same Layer", "Select Same Layer", "Edit", "Scene", ShortcutType.Action, Platform("Cmd+Shift+Alt+L", "Ctrl+Shift+Alt+L"));
            Add("Select Same Tag", "Select Same Tag", "Edit", "Scene", ShortcutType.Action, Platform("Cmd+Alt+T", "Ctrl+Alt+T"));
            Add("Select Next Object", "Select Next Object", "Edit", "Scene", ShortcutType.Action, "Alt+Down");
            Add("Select Previous Object", "Select Previous Object", "Edit", "Scene", ShortcutType.Action, "Alt+Up");
            Add("Cut", "Cut", "Edit", "Scene", ShortcutType.Action, Primary("+X"));
            Add("Copy", "Copy", "Edit", "Scene", ShortcutType.Action, Primary("+C"));
            Add("Paste", "Paste", "Edit", "Scene", ShortcutType.Action, Primary("+V"));
            Add("Paste at View Center", "Paste at View Center", "Edit", "Scene", ShortcutType.Action, Platform("Cmd+Shift+V", "Ctrl+Shift+V"));
            Add("Duplicate", "Duplicate", "Edit", "Scene", ShortcutType.Action, Primary("+D"));
            Add("Rename", "Rename", "Edit", "Scene", ShortcutType.Action, "F2");
            Add("Delete", "Delete", "Edit", "Scene", ShortcutType.Action, DeleteShortcut);
            Add("Lock View to Selected", "Lock View to Selected", "Edit", "Scene View", ShortcutType.Action, Platform("Cmd+Shift+Alt+K", "Ctrl+Shift+Alt+K"));
            Add("Search", "Search...", "Edit", "Global", ShortcutType.Global, Primary("+F"));
            Add("Project Settings...", "Project Settings...", "Edit", "Global", ShortcutType.Action, Platform("Cmd+Alt+,", "Ctrl+Alt+,"));
            Add("Clear All PlayerPrefs", "Clear All PlayerPrefs", "Edit", "Global", ShortcutType.Action, Platform("Cmd+Alt+Shift+F6", "Ctrl+Alt+Shift+F6"));
            Add("Graphics Settings...", "Graphics Settings...", "Edit", "Global", ShortcutType.Action, Platform("Cmd+Alt+Shift+F2", "Ctrl+Alt+Shift+F2"));
            Add("Graphics Tier", "Cycle Graphics Tier", "Edit", "Global", ShortcutType.Action, Platform("Cmd+Alt+Shift+T", "Ctrl+Alt+Shift+T"));
            Add("Rendering", "Toggle Color Grading", "Edit", "Global", ShortcutType.Action, Platform("Cmd+Alt+Y", "Ctrl+Alt+Y"));

            // Scene view tools and navigation.
            Add("Select Tool", "Select Tool", "Scene View", "Scene View", ShortcutType.Action, "Q", "Select Tool");
            Add("Move Tool", "Move Tool", "Scene View", "Scene View", ShortcutType.Action, "W", "Move Tool");
            Add("Rotate Tool", "Rotate Tool", "Scene View", "Scene View", ShortcutType.Action, "E", "Rotate Tool");
            Add("Scale Tool", "Scale Tool", "Scene View", "Scene View", ShortcutType.Action, "R", "Scale Tool");
            Add("Frame Selected", "Frame Selected", "Scene View", "Scene View", ShortcutType.Action, "F");
            Add("Frame Scene", "Frame Scene", "Scene View", "Scene View", ShortcutType.Action, "Home");
            Add("Reset View", "Reset View", "Scene View", "Scene View", ShortcutType.Action, Platform("Cmd+Alt+V", "Ctrl+Alt+V"));
            Add("Nudge Left", "Nudge Left", "Scene View", "Scene View", ShortcutType.Clutch, "Left");
            Add("Nudge Right", "Nudge Right", "Scene View", "Scene View", ShortcutType.Clutch, "Right");
            Add("Nudge Up", "Nudge Up", "Scene View", "Scene View", ShortcutType.Clutch, "Up");
            Add("Nudge Down", "Nudge Down", "Scene View", "Scene View", ShortcutType.Clutch, "Down");
            Add("Toggle Grid", "Toggle Grid", "Scene View", "Scene View", ShortcutType.Action, Platform("Cmd+Alt+G", "Ctrl+Alt+G"));
            Add("Toggle Snap", "Toggle Snap", "Scene View", "Scene View", ShortcutType.Action, Platform("Cmd+Shift+Alt+G", "Ctrl+Shift+Alt+G"));
            Add("Zoom In", "Zoom In", "Scene View", "Scene View", ShortcutType.Action, Platform("Cmd+=", "Ctrl+="));
            Add("Zoom Out", "Zoom Out", "Scene View", "Scene View", ShortcutType.Action, Platform("Cmd+-", "Ctrl+-"));
            Add("Reset Zoom", "Reset Zoom", "Scene View", "Scene View", ShortcutType.Action, Platform("Cmd+Shift+0", "Ctrl+Shift+0"));
            Add("Toggle Fullscreen", "Toggle Fullscreen", "Scene View", "Global", ShortcutType.Global, "F11");

            // GameObject.
            Add("Create Empty", "Create Empty", "GameObject", "Scene", ShortcutType.Action, Platform("Cmd+Shift+N", "Ctrl+Shift+N"));
            Add("Create Empty Child", "Create Empty Child", "GameObject", "Scene", ShortcutType.Action, Platform("Cmd+Alt+Shift+N", "Ctrl+Alt+Shift+N"));
            Add("Rectangle", "Rectangle", "GameObject", "Scene", ShortcutType.Action, Platform("Cmd+Shift+R", "Ctrl+Shift+R"));
            Add("Circle", "Circle", "GameObject", "Scene", ShortcutType.Action, Platform("Cmd+Shift+O", "Ctrl+Shift+O"));
            Add("Triangle", "Triangle", "GameObject", "Scene", ShortcutType.Action, Platform("Cmd+Shift+Y", "Ctrl+Shift+Y"));
            Add("Capsule", "Capsule", "GameObject", "Scene", ShortcutType.Action, Platform("Cmd+Shift+U", "Ctrl+Shift+U"));
            Add("Line", "Line", "GameObject", "Scene", ShortcutType.Action, Platform("Cmd+Shift+L", "Ctrl+Shift+L"));
            Add("Polygon", "Polygon", "GameObject", "Scene", ShortcutType.Action, Platform("Cmd+Alt+Shift+G", "Ctrl+Alt+Shift+G"));
            Add("Text", "Text", "GameObject", "Scene", ShortcutType.Action, Platform("Cmd+Shift+T", "Ctrl+Shift+T"));
            Add("UI Text", "UI Text", "GameObject", "Scene", ShortcutType.Action, Platform("Cmd+Alt+Shift+U", "Ctrl+Alt+Shift+U"));
            Add("Audio Source", "Audio Source", "GameObject", "Scene", ShortcutType.Action, Platform("Cmd+Alt+Shift+V", "Ctrl+Alt+Shift+V"));
            Add("Bring Forward", "Bring Forward", "GameObject", "Scene", ShortcutType.Action, Platform("Cmd+]", "Ctrl+]"));
            Add("Send Backward", "Send Backward", "GameObject", "Scene", ShortcutType.Action, Platform("Cmd+[", "Ctrl+["));
            Add("Align With View", "Align With View", "GameObject", "Scene", ShortcutType.Action, Platform("Cmd+Alt+A", "Ctrl+Alt+A"));
            Add("Move to View", "Move to View", "GameObject", "Scene", ShortcutType.Action, Platform("Cmd+Alt+M", "Ctrl+Alt+M"));

            // Components / behaviors.
            Add("Add Component", "Add Component", "Component", "Inspector", ShortcutType.Action, Platform("Cmd+Shift+K", "Ctrl+Shift+K"));
            Add("Physics 2D", "Physics 2D", "Component", "Inspector", ShortcutType.Action, Platform("Cmd+Alt+2", "Ctrl+Alt+2"));
            Add("Rendering 2D", "Rendering 2D", "Component", "Inspector", ShortcutType.Action, Platform("Cmd+Alt+3", "Ctrl+Alt+3"));
            Add("Add Audio Clip", "Add Audio Clip", "Component", "Inspector", ShortcutType.Action, Platform("Cmd+Alt+4", "Ctrl+Alt+4"));
            Add("Scripts", "Scripts", "Component", "Inspector", ShortcutType.Action, Platform("Cmd+Alt+5", "Ctrl+Alt+5"));
            Add("Player Controller", "Player Controller", "Component", "Inspector", ShortcutType.Action, Platform("Cmd+Alt+Shift+B", "Ctrl+Alt+Shift+B"));
            Add("Patrol", "Patrol", "Component", "Inspector", ShortcutType.Action, Platform("Cmd+Alt+Shift+H", "Ctrl+Alt+Shift+H"));
            Add("Rotator", "Rotator", "Component", "Inspector", ShortcutType.Action, Platform("Cmd+Alt+Shift+R", "Ctrl+Alt+Shift+R"));
            Add("Follow Target", "Follow Target", "Component", "Inspector", ShortcutType.Action, Platform("Cmd+Alt+Shift+F", "Ctrl+Alt+Shift+F"));
            Add("Oscillator", "Oscillator", "Component", "Inspector", ShortcutType.Action, Platform("Cmd+Alt+Shift+F5", "Ctrl+Alt+Shift+F5"));
            Add("Trigger Actions", "Trigger Actions", "Component", "Inspector", ShortcutType.Action, Platform("Cmd+Alt+Shift+A", "Ctrl+Alt+Shift+A"));

            // Playback.
            Add("Play", "Play", "Playback", "Game", ShortcutType.Action, Primary("+P"));
            Add("Pause", "Pause", "Playback", "Game", ShortcutType.Action, Platform("Cmd+Shift+P", "Ctrl+Shift+P"));
            Add("Step", "Step", "Playback", "Game", ShortcutType.Action, "F10");
            Add("Stop", "Stop", "Playback", "Game", ShortcutType.Action, Platform("Cmd+Shift+Alt+P", "Ctrl+Shift+Alt+P"));
            Add("Reset Play", "Reset Play", "Playback", "Game", ShortcutType.Action, Platform("Cmd+Shift+Alt+R", "Ctrl+Shift+Alt+R"));

            // Assets.
            Add("Create", "Create", "Assets", "Assets", ShortcutType.Action, Platform("Cmd+Alt+C", "Ctrl+Alt+C"));
            Add("Import New Asset...", "Import New Asset...", "Assets", "Assets", ShortcutType.Action, Platform("Cmd+Shift+Alt+I", "Ctrl+Shift+Alt+I"));
            Add("Import Package...", "Import Package...", "Assets", "Assets", ShortcutType.Action, Platform("Cmd+Alt+I", "Ctrl+Alt+I"));
            Add("Export Package...", "Export Package...", "Assets", "Assets", ShortcutType.Action, Platform("Cmd+Alt+Shift+E", "Ctrl+Alt+Shift+E"));
            Add("Find References In Scene", "Find References In Scene", "Assets", "Assets", ShortcutType.Action, Platform("Cmd+Shift+Alt+F", "Ctrl+Shift+Alt+F"));
            Add("Open Asset...", "Open Asset...", "Assets", "Assets", ShortcutType.Action, Platform("Cmd+Alt+O", "Ctrl+Alt+O"));
            Add("Reimport", "Reimport", "Assets", "Assets", ShortcutType.Action, Platform("Cmd+Alt+Shift+J", "Ctrl+Alt+Shift+J"));
            Add("Reimport All", "Reimport All", "Assets", "Assets", ShortcutType.Action, Platform("Cmd+Alt+Shift+Q", "Ctrl+Alt+Shift+Q"));
            Add("Refresh", "Refresh", "Assets", "Assets", ShortcutType.Action, "F6");
            Add("Remove Unused Assets", "Remove Unused Assets", "Assets", "Assets", ShortcutType.Action, Platform("Cmd+Alt+Shift+F7", "Ctrl+Alt+Shift+F7"));
            Add("Show Assets Window", "Show Assets Window", "Assets", "Assets", ShortcutType.Action, Platform("Cmd+Shift+Alt+A", "Ctrl+Shift+Alt+A"));

            // Window / tool panes.
            Add("Scene View", "Scene View", "Window", "Editor", ShortcutType.Action, Platform("Cmd+Shift+1", "Ctrl+Shift+1"));
            Add("Game View", "Game View", "Window", "Editor", ShortcutType.Action, Platform("Cmd+Shift+2", "Ctrl+Shift+2"));
            Add("Inspector", "Inspector", "Window", "Editor", ShortcutType.Action, Platform("Cmd+Shift+3", "Ctrl+Shift+3"));
            Add("Hierarchy", "Hierarchy", "Window", "Editor", ShortcutType.Action, Platform("Cmd+Shift+4", "Ctrl+Shift+4"));
            Add("Console", "Console", "Window", "Editor", ShortcutType.Action, Platform("Cmd+Shift+5", "Ctrl+Shift+5"));
            Add("Node Graph", "Node Graph", "Window", "Editor", ShortcutType.Action, Platform("Cmd+Shift+6", "Ctrl+Shift+6"));
            Add("Script Editor", "Script Editor", "Window", "Editor", ShortcutType.Action, Platform("Cmd+Shift+7", "Ctrl+Shift+7"));
            Add("Extensions", "Extensions", "Window", "Editor", ShortcutType.Action, Platform("Cmd+Shift+8", "Ctrl+Shift+8"));
            Add("Agents", "Agents", "Window", "Editor", ShortcutType.Action, Platform("Cmd+Shift+9", "Ctrl+Shift+9"));
            Add("Assets", "Assets", "Window", "Editor", ShortcutType.Action, Platform("Cmd+Alt+1", "Ctrl+Alt+1"));
            Add("Project", "Project", "Window", "Editor", ShortcutType.Action, Platform("Cmd+Alt+6", "Ctrl+Alt+6"));
            Add("Audio Player", "Audio Player", "Window", "Editor", ShortcutType.Action, Platform("Cmd+Alt+7", "Ctrl+Alt+7"));
            Add("Preview", "Preview", "Window", "Editor", ShortcutType.Action, Platform("Cmd+Alt+8", "Ctrl+Alt+8"));
            Add("Video Player", "Video Player", "Window", "Editor", ShortcutType.Action, Platform("Cmd+Alt+9", "Ctrl+Alt+9"));
            Add("Runtime Metrics", "Runtime Metrics", "Window", "Editor", ShortcutType.Action, Platform("Cmd+Alt+Shift+M", "Ctrl+Alt+Shift+M"));
            Add("Settings", "Settings", "Window", "Editor", ShortcutType.Action, Platform("Cmd+Alt+Shift+,", "Ctrl+Alt+Shift+,"));
            Add("Notifications", "Notifications", "Window", "Editor", ShortcutType.Action, Platform("Cmd+Alt+Shift+1", "Ctrl+Alt+Shift+1"));
            Add("Show All Tool Windows", "Show All Tool Windows", "Window", "Editor", ShortcutType.Action, Platform("Cmd+Alt+Shift+W", "Ctrl+Alt+Shift+W"));

            // Layout presets.
            Add("Layout: 2 by 3", "2 by 3", "Layout", "Workspace", ShortcutType.Action, Platform("Cmd+Alt+Shift+7", "Ctrl+Alt+Shift+7"));
            Add("Layout: 4 Split", "4 Split", "Layout", "Workspace", ShortcutType.Action, Platform("Cmd+Alt+Shift+8", "Ctrl+Alt+Shift+8"));
            Add("Layout: Default", "Default", "Layout", "Workspace", ShortcutType.Action, Platform("Cmd+Alt+Shift+9", "Ctrl+Alt+Shift+9"));
            Add("Layout: Tall", "Tall", "Layout", "Workspace", ShortcutType.Action, Platform("Cmd+Alt+Shift+[", "Ctrl+Alt+Shift+["));
            Add("Layout: Wide", "Wide", "Layout", "Workspace", ShortcutType.Action, Platform("Cmd+Alt+Shift+]", "Ctrl+Alt+Shift+]"));
            Add("Reset Layout", "Reset Layout", "Layout", "Workspace", ShortcutType.Action, Platform("Cmd+Alt+Shift+0", "Ctrl+Alt+Shift+0"));

            // Git.
            Add("Show Changes", "Show Changes", "Git", "Editor", ShortcutType.Action, Platform("Cmd+Alt+Shift+F8", "Ctrl+Alt+Shift+F8"));
            Add("Show History", "Show History & Branches", "Git", "Editor", ShortcutType.Action, Platform("Cmd+Alt+Shift+F3", "Ctrl+Alt+Shift+F3"));
            Add("Git Init", "Initialize Repository", "Git", "Editor", ShortcutType.Action, Platform("Cmd+Alt+Shift+F4", "Ctrl+Alt+Shift+F4"));
            Add("Git Refresh", "Refresh", "Git", "Editor", ShortcutType.Action, "F7");
            Add("Git Stage All", "Stage All Changes", "Git", "Editor", ShortcutType.Action, "F8");
            Add("Git Unstage All", "Unstage All Changes", "Git", "Editor", ShortcutType.Action, "Shift+F8");
            Add("Git Fetch", "Fetch", "Git", "Editor", ShortcutType.Action, Platform("Cmd+Alt+Shift+Y", "Ctrl+Alt+Shift+Y"));
            Add("Git Pull", "Pull", "Git", "Editor", ShortcutType.Action, Platform("Cmd+Alt+Shift+Down", "Ctrl+Alt+Shift+Down"));
            Add("Git Push", "Push", "Git", "Editor", ShortcutType.Action, Platform("Cmd+Alt+Shift+Up", "Ctrl+Alt+Shift+Up"));
            Add("Git Sync", "Sync", "Git", "Editor", ShortcutType.Action, Platform("Cmd+Alt+Shift+Z", "Ctrl+Alt+Shift+Z"));
            Add("Create Pull Request", "Create Pull Request", "Git", "Editor", ShortcutType.Action, string.Empty);
            Add("Open on GitHub", "Open on GitHub", "Git", "Editor", ShortcutType.Action, string.Empty);

            // Help.
            Add("Search Documentation...", "Search Documentation...", "Help", "Global", ShortcutType.Global, Platform("Cmd+Shift+/", "Ctrl+Shift+/"));
            Add("Documentation", "Documentation", "Help", "Global", ShortcutType.Global, "F1");
            Add("Tutorials", "Tutorials", "Help", "Global", ShortcutType.Action, "Shift+F1");
            Add("Report Bug", "Report Bug", "Help", "Global", ShortcutType.Action, string.Empty);
            Add("Alis Website", "Alis Website", "Help", "Global", ShortcutType.Action, string.Empty);
            Add("Licenses", "Licenses", "Help", "Global", ShortcutType.Action, string.Empty);
        }

        /// <summary>Returns every category in display order.</summary>
        public static List<string> GetCategories()
        {
            List<string> categories = new List<string>();
            for (int i = 0; i < Catalog.Count; i++)
            {
                string category = Catalog[i].Category;
                if (!categories.Contains(category))
                {
                    categories.Add(category);
                }
            }

            return categories;
        }

        /// <summary>Finds a shortcut definition by identifier or aliased action id.</summary>
        public static ShortcutDefinition Find(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            if (ById.TryGetValue(id, out ShortcutDefinition definition))
            {
                return definition;
            }

            if (Aliases.TryGetValue(id, out string alias) && ById.TryGetValue(alias, out definition))
            {
                return definition;
            }

            if (ByAction.TryGetValue(id, out definition))
            {
                return definition;
            }

            return null;
        }

        /// <summary>Finds the shortcut definition assigned to a menu action id.</summary>
        public static ShortcutDefinition FindByAction(string actionId)
        {
            if (string.IsNullOrEmpty(actionId))
            {
                return null;
            }

            if (Aliases.TryGetValue(actionId, out string alias) && ById.TryGetValue(alias, out ShortcutDefinition aliasDefinition))
            {
                return aliasDefinition;
            }

            return ByAction.TryGetValue(actionId, out ShortcutDefinition definition) ? definition : null;
        }

        /// <summary>Returns the effective shortcut label for an id (empty when unassigned).</summary>
        public static string GetShortcut(string id)
        {
            ShortcutDefinition definition = Find(id);
            if (definition == null)
            {
                return string.Empty;
            }

            return Overrides.TryGetValue(definition.Id, out string overrideValue)
                ? overrideValue ?? string.Empty
                : definition.DefaultShortcut;
        }

        /// <summary>Returns the effective shortcut label for a menu action id.</summary>
        public static string GetShortcutForAction(string actionId)
        {
            ShortcutDefinition definition = FindByAction(actionId);
            return definition == null ? string.Empty : GetShortcut(definition.Id);
        }

        /// <summary>Returns whether a definition currently has an override.</summary>
        public static bool HasOverride(string id)
        {
            ShortcutDefinition definition = Find(id);
            return definition != null && Overrides.ContainsKey(definition.Id);
        }

        /// <summary>Sets an override (empty clears the binding), returns any conflicting shortcut id.</summary>
        public static bool SetShortcut(string id, string shortcut, out string conflictId, out string error)
        {
            conflictId = string.Empty;
            error = string.Empty;
            ShortcutDefinition definition = Find(id);
            if (definition == null)
            {
                error = "Unknown shortcut command.";
                return false;
            }

            string normalized = NormalizeShortcut(shortcut, out string parseError);
            if (!string.IsNullOrEmpty(parseError))
            {
                error = parseError;
                return false;
            }

            if (!string.IsNullOrEmpty(normalized))
            {
                for (int i = 0; i < Catalog.Count; i++)
                {
                    ShortcutDefinition candidate = Catalog[i];
                    if (string.Equals(candidate.Id, definition.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (string.Equals(GetShortcut(candidate.Id), normalized, StringComparison.OrdinalIgnoreCase))
                    {
                        conflictId = candidate.Id;
                        error = "Shortcut is already assigned to " + Loc.T(candidate.LabelKey) + ".";
                        return false;
                    }
                }
            }

            if (string.Equals(GetNormalizedDefaultFor(definition.Id), normalized, StringComparison.OrdinalIgnoreCase))
            {
                Overrides.Remove(definition.Id);
            }
            else
            {
                Overrides[definition.Id] = normalized;
            }

            NotifyChanged();
            return true;
        }

        /// <summary>Returns the first command using the supplied shortcut label, or empty.</summary>
        public static string FindConflict(string id)
        {
            ShortcutDefinition definition = Find(id);
            if (definition == null)
            {
                return string.Empty;
            }

            string shortcut = GetShortcut(definition.Id);
            if (string.IsNullOrEmpty(shortcut))
            {
                return string.Empty;
            }

            for (int i = 0; i < Catalog.Count; i++)
            {
                ShortcutDefinition candidate = Catalog[i];
                if (!string.Equals(candidate.Id, definition.Id, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(GetShortcut(candidate.Id), shortcut, StringComparison.OrdinalIgnoreCase))
                {
                    return candidate.Id;
                }
            }

            return string.Empty;
        }

        /// <summary>Returns whether the catalog contains any duplicate effective bindings.</summary>
        public static bool HasConflicts()
        {
            for (int i = 0; i < Catalog.Count; i++)
            {
                if (!string.IsNullOrEmpty(FindConflict(Catalog[i].Id)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Clears all overrides and restores platform defaults.</summary>
        public static void ResetDefaults()
        {
            Overrides.Clear();
            NotifyChanged();
        }

        /// <summary>Clears one command override.</summary>
        public static void ResetShortcut(string id)
        {
            ShortcutDefinition definition = Find(id);
            if (definition != null && Overrides.Remove(definition.Id))
            {
                NotifyChanged();
            }
        }

        /// <summary>
        /// Normalizes the shortcut using the specified shortcut
        /// </summary>
        /// <param name="shortcut">The shortcut</param>
        /// <param name="error">The error</param>
        /// <returns>The string</returns>
        private static string NormalizeShortcut(string shortcut, out string error)
        {
            error = string.Empty;
            string text = (shortcut ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return string.Empty;
            }

            if (!ShortcutBinding.TryParse(text, out ShortcutBinding binding))
            {
                error = "Shortcut is not valid.";
                return string.Empty;
            }

            return binding.Format();
        }

        /// <summary>Replaces overrides from persisted JSON; invalid entries are ignored.</summary>
        public static void LoadOverrides(string json)
        {
            Overrides.Clear();
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    using JsonDocument document = JsonDocument.Parse(json);
                    if (document.RootElement.ValueKind == JsonValueKind.Object)
                    {
                        foreach (JsonProperty property in document.RootElement.EnumerateObject())
                        {
                            ShortcutDefinition definition = Find(property.Name);
                            if (definition == null || property.Value.ValueKind != JsonValueKind.String)
                            {
                                continue;
                            }

                            string value = property.Value.GetString() ?? string.Empty;
                            if (value.Length == 0)
                            {
                                Overrides[definition.Id] = string.Empty;
                                continue;
                            }

                            if (ShortcutBinding.TryParse(value, out ShortcutBinding binding))
                            {
                                Overrides[definition.Id] = binding.Format();
                            }
                        }
                    }
                }
                catch
                {
                    // Invalid persisted JSON falls back to defaults.
                }
            }

            NotifyChanged();
        }

        /// <summary>Serializes overrides to deterministic JSON for preferences or export.</summary>
        public static string SerializeOverrides()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append('{');
            bool first = true;
            for (int i = 0; i < Catalog.Count; i++)
            {
                ShortcutDefinition definition = Catalog[i];
                if (!Overrides.TryGetValue(definition.Id, out string value))
                {
                    continue;
                }

                if (!first)
                {
                    builder.Append(',');
                }

                first = false;
                builder.Append('"').Append(Escape(definition.Id)).Append("\":\"")
                    .Append(Escape(value ?? string.Empty)).Append('"');
            }

            builder.Append('}');
            return builder.ToString();
        }

        /// <summary>Exports all effective bindings (including unassigned entries) for sharing.</summary>
        public static string ExportAll()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("{\n");
            for (int i = 0; i < Catalog.Count; i++)
            {
                ShortcutDefinition definition = Catalog[i];
                if (i > 0)
                {
                    builder.Append(",\n");
                }

                builder.Append("  \"").Append(Escape(definition.Id)).Append("\": \"")
                    .Append(Escape(GetShortcut(definition.Id))).Append('"');
            }

            builder.Append("\n}\n");
            return builder.ToString();
        }

        /// <summary>Imports exported bindings as overrides, rejecting invalid JSON.</summary>
        public static bool ImportAll(string json, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Shortcut preset is empty.";
                return false;
            }

            try
            {
                using JsonDocument document = JsonDocument.Parse(json);
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    error = "Shortcut preset root must be an object.";
                    return false;
                }

                Dictionary<string, string> imported = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (JsonProperty property in document.RootElement.EnumerateObject())
                {
                    ShortcutDefinition definition = Find(property.Name);
                    if (definition == null || property.Value.ValueKind != JsonValueKind.String)
                    {
                        error = "Unknown shortcut or non-string value: " + property.Name;
                        return false;
                    }

                    string value = property.Value.GetString() ?? string.Empty;
                    if (value.Length == 0)
                    {
                        imported[definition.Id] = string.Empty;
                    }
                    else if (ShortcutBinding.TryParse(value, out ShortcutBinding binding))
                    {
                        imported[definition.Id] = binding.Format();
                    }
                    else
                    {
                        error = "Invalid shortcut for " + definition.Id + ": " + value;
                        return false;
                    }
                }

                if (imported.Count == 0)
                {
                    error = "Shortcut preset contains no commands.";
                    return false;
                }

                Dictionary<string, string> seenBindings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                Dictionary<string, bool> seenOverrides = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < Catalog.Count; i++)
                {
                    ShortcutDefinition definition = Catalog[i];
                    bool isImported = imported.TryGetValue(definition.Id, out string importedValue);
                    string effective = isImported ? importedValue : definition.DefaultShortcut;
                    if (string.IsNullOrWhiteSpace(effective))
                    {
                        continue;
                    }

                    bool isOverride = isImported &&
                                      !string.Equals(effective, GetNormalizedDefaultFor(definition.Id),
                                          StringComparison.OrdinalIgnoreCase);
                    if (seenBindings.TryGetValue(effective, out string existingId))
                    {
                        if (isOverride || seenOverrides[effective])
                        {
                            error = "Shortcut conflict: " + effective + " is assigned to both " + existingId + " and " +
                                    definition.Id + ".";
                            return false;
                        }

                        continue;
                    }

                    seenBindings[effective] = definition.Id;
                    seenOverrides[effective] = isOverride;
                }

                Overrides.Clear();
                foreach (KeyValuePair<string, string> pair in imported)
                {
                    if (!string.Equals(GetNormalizedDefaultFor(pair.Key), pair.Value, StringComparison.OrdinalIgnoreCase))
                    {
                        Overrides[pair.Key] = pair.Value;
                    }
                }

                NotifyChanged();
                return true;
            }
            catch (Exception exception)
            {
                error = "Invalid shortcut preset: " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Gets the default for using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The string</returns>
        private static string GetDefaultFor(string id)
        {
            return ById.TryGetValue(id, out ShortcutDefinition definition) ? definition.DefaultShortcut : string.Empty;
        }

        /// <summary>Returns the default shortcut normalized through the same parser/formatter as overrides.</summary>
        private static string GetNormalizedDefaultFor(string id)
        {
            string defaultValue = GetDefaultFor(id);
            return ShortcutBinding.TryParse(defaultValue, out ShortcutBinding binding)
                ? binding.Format()
                : defaultValue;
        }

        /// <summary>Captures the first non-modifier key chord pressed this frame.</summary>
        public static bool TryCapture(ImGuiIoPtr io, out string shortcut)
        {
            shortcut = string.Empty;
            if (io.NativePtr == IntPtr.Zero)
            {
                return false;
            }

            ImGuiKey[] keys = CaptureKeys;
            for (int i = 0; i < keys.Length; i++)
            {
                ImGuiKey key = keys[i];
                if (!ImGui.IsKeyPressed(key, false))
                {
                    continue;
                }

                ShortcutBinding binding = new ShortcutBinding
                {
                    Cmd = io.KeySuper,
                    Ctrl = io.KeyCtrl,
                    Alt = io.KeyAlt,
                    Shift = io.KeyShift,
                    Key = key
                };
                shortcut = binding.Format();
                return true;
            }

            return false;
        }

        /// <summary>
        /// The build capture keys
        /// </summary>
        private static readonly ImGuiKey[] CaptureKeys = BuildCaptureKeys();

        /// <summary>
        /// Builds the capture keys
        /// </summary>
        /// <returns>The im gui key array</returns>
        private static ImGuiKey[] BuildCaptureKeys()
        {
            List<ImGuiKey> keys = new List<ImGuiKey>();
            for (int i = 0; i < 26; i++)
            {
                keys.Add((ImGuiKey) ((int) ImGuiKey.A + i));
            }

            for (int i = 0; i < 10; i++)
            {
                keys.Add((ImGuiKey) ((int) ImGuiKey._0 + i));
            }

            for (int i = 0; i <= (int) ImGuiKey.F12 - (int) ImGuiKey.F1; i++)
            {
                keys.Add((ImGuiKey) ((int) ImGuiKey.F1 + i));
            }

            keys.AddRange(new[]
            {
                ImGuiKey.Delete, ImGuiKey.Backspace, ImGuiKey.Enter, ImGuiKey.Space, ImGuiKey.Tab,
                ImGuiKey.LeftArrow, ImGuiKey.RightArrow, ImGuiKey.UpArrow, ImGuiKey.DownArrow,
                ImGuiKey.Home, ImGuiKey.End, ImGuiKey.PageUp, ImGuiKey.PageDown, ImGuiKey.Insert,
                ImGuiKey.Minus, ImGuiKey.Equal, ImGuiKey.Comma, ImGuiKey.Period, ImGuiKey.Slash,
                ImGuiKey.Backslash, ImGuiKey.Semicolon, ImGuiKey.Apostrophe, ImGuiKey.LeftBracket,
                ImGuiKey.RightBracket, ImGuiKey.GraveAccent
            });
            return keys.ToArray();
        }

        /// <summary>Processes configured shortcuts for the active editor frame.</summary>
        public static bool ProcessInput(SpaceWork spaceWork)
        {
            if (spaceWork == null || IsCapturing || spaceWork.Mode != HostMode.Editor || spaceWork.IsHubMode)
            {
                return false;
            }

            ImGuiIoPtr io = ImGui.GetIo();
            if (io.NativePtr == IntPtr.Zero || io.WantTextInput || ImGui.IsAnyItemActive())
            {
                return false;
            }

            EnsureCompiled();
            for (int i = 0; i < Compiled.Count; i++)
            {
                CompiledShortcut shortcut = Compiled[i];
                if (shortcut.Binding.Matches(io))
                {
                    TopMenuAction.ExecuteMenuAction(shortcut.Definition.ActionId);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Rebuilds the parsed shortcut cache only after overrides change.</summary>
        private static void EnsureCompiled()
        {
            if (!_compiledDirty)
            {
                return;
            }

            Compiled.Clear();
            for (int i = 0; i < Catalog.Count; i++)
            {
                ShortcutDefinition definition = Catalog[i];
                string label = GetShortcut(definition.Id);
                if (string.IsNullOrWhiteSpace(label))
                {
                    continue;
                }

                if (ShortcutBinding.TryParse(label, out ShortcutBinding binding) && binding.IsValid)
                {
                    Compiled.Add(new CompiledShortcut {Definition = definition, Binding = binding});
                }
            }

            _compiledDirty = false;
        }

        /// <summary>
        /// Escapes the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string Escape(string value)
        {
            string source = value ?? string.Empty;
            StringBuilder builder = new StringBuilder(source.Length);
            for (int i = 0; i < source.Length; i++)
            {
                char c = source[i];
                switch (c)
                {
                    case '"': builder.Append("\\\""); break;
                    case '\\': builder.Append("\\\\"); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '\t': builder.Append("\\t"); break;
                    default: builder.Append(c); break;
                }
            }

            return builder.ToString();
        }
    }
}
