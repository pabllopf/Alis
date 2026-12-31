using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Alis.Core.Graphic.Platforms
{
    /// <summary>
    ///     A command or separator shown in a native or in-window application menu.
    /// </summary>
    public sealed class AppMenuItem
    {
        /// <summary>Gets or sets the visible menu item label.</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets the action identifier dispatched to managed code.</summary>
        public string ActionId { get; set; } = string.Empty;

        /// <summary>Gets or sets the shortcut text, for example Cmd+S or Ctrl+S.</summary>
        public string Shortcut { get; set; } = string.Empty;

        /// <summary>Gets or sets a native macOS selector used instead of a managed action.</summary>
        public string NativeSelector { get; set; } = string.Empty;

        /// <summary>Gets whether this entry is a separator line.</summary>
        public bool Separator { get; private set; }

        /// <summary>Gets the nested menu items when this entry is a submenu.</summary>
        public List<AppMenuItem> Children { get; } = new List<AppMenuItem>();

        /// <summary>Gets whether this entry opens a submenu.</summary>
        public bool HasChildren => Children.Count > 0;

        /// <summary>Creates a normal command item.</summary>
        public static AppMenuItem Command(string label, string actionId, string shortcut = "")
        {
            return new AppMenuItem {Label = label, ActionId = actionId, Shortcut = shortcut ?? string.Empty};
        }

        /// <summary>Creates a submenu item with optional fallback action identifier.</summary>
        public static AppMenuItem Submenu(string label, string actionId = "")
        {
            return new AppMenuItem {Label = label, ActionId = actionId ?? string.Empty};
        }

        /// <summary>Adds a nested command item to this submenu and returns it.</summary>
        public AppMenuItem AddChild(AppMenuItem child)
        {
            if (child != null)
            {
                Children.Add(child);
            }

            return this;
        }

        /// <summary>Creates a separator entry.</summary>
        public static AppMenuItem SeparatorItem() => new AppMenuItem {Separator = true};

        /// <summary>Creates an item bound to a native macOS selector.</summary>
        public static AppMenuItem Native(string label, string selector, string shortcut = "")
        {
            return new AppMenuItem {Label = label, NativeSelector = selector, Shortcut = shortcut ?? string.Empty};
        }
    }

    /// <summary>
    ///     A top-level menu group used by the native macOS menu bar and the in-window fallback menu bar.
    /// </summary>
    public sealed class AppMenuGroup
    {
        /// <summary>Gets or sets the top-level menu title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets the ordered items contained in this group.</summary>
        public List<AppMenuItem> Items { get; } = new List<AppMenuItem>();
    }

    /// <summary>
    ///     Installs the application menu bar through AppKit on macOS. On other platforms this
    ///     class is a safe no-op so applications can decide whether to render an in-window menu bar.
    /// </summary>
    public static class NativeAppMenu
    {
        /// <summary>NSMenuItem key equivalent modifier for Command.</summary>
        public const ulong CommandModifier = 1UL << 20;

        /// <summary>NSMenuItem key equivalent modifier for Shift.</summary>
        public const ulong ShiftModifier = 1UL << 17;

        /// <summary>NSMenuItem key equivalent modifier for Option/Alt.</summary>
        public const ulong OptionModifier = 1UL << 19;

        /// <summary>NSMenuItem key equivalent modifier for Control.</summary>
        public const ulong ControlModifier = 1UL << 18;

        /// <summary>
        /// The installed
        /// </summary>
        private static bool _installed;
        /// <summary>
        /// The handler
        /// </summary>
        private static Action<string> _handler;
        /// <summary>
        /// The actions
        /// </summary>
        private static List<string> _actions;

        /// <summary>Gets whether the native AppKit menu bar is currently installed.</summary>
        public static bool IsInstalled
        {
            get
            {
#if (osxarm64 || osxarm || osxx64 || osx) && NET7_0_OR_GREATER
                return _installed;
#else
                return false;
#endif
            }
        }

        /// <summary>
        ///     Installs the supplied menu groups as the macOS main menu and invokes
        ///     <paramref name="onAction" /> when an item is chosen. No-op on other platforms.
        /// </summary>
        public static void Install(IReadOnlyList<AppMenuGroup> groups, Action<string> onAction)
        {
#if (osxarm64 || osxarm || osxx64 || osx) && NET7_0_OR_GREATER
            InstallMac(groups, onAction);
#else
            _ = groups;
            _ = onAction;
#endif
        }

        /// <summary>Removes the installed native menu and clears the callback.</summary>
        public static void Uninstall()
        {
            _handler = null;
            _actions = null;
            _installed = false;
        }

        /// <summary>
        ///     Converts a shortcut label such as Cmd+Shift+S into a macOS key equivalent and
        ///     NSEvent modifier mask. This helper is pure managed code and works on all platforms.
        /// </summary>
        public static bool TryParseShortcut(string shortcut, out ulong modifiers, out string key)
        {
            modifiers = 0;
            key = string.Empty;
            if (string.IsNullOrWhiteSpace(shortcut))
            {
                return false;
            }

            string[] parts = shortcut.Split('+');
            string token = string.Empty;
            for (int i = 0; i < parts.Length; i++)
            {
                token = parts[i].Trim();
                if (token.Length == 0)
                {
                    continue;
                }

                if (TryParseModifierToken(token, out ulong modifier))
                {
                    modifiers |= modifier;
                }
                else
                {
                    key = token;
                }
            }

            if (key.Length == 0)
            {
                return false;
            }

            key = NormalizeShortcutKey(key);
            if (modifiers == 0)
            {
                modifiers = CommandModifier;
            }

            return true;
        }

        /// <summary>Parses a shortcut modifier token into its macOS NSEvent mask.</summary>
        private static bool TryParseModifierToken(string token, out ulong modifier)
        {
            if (token.Equals("Cmd", StringComparison.OrdinalIgnoreCase) ||
                token.Equals("Command", StringComparison.OrdinalIgnoreCase))
            {
                modifier = CommandModifier;
                return true;
            }

            if (token.Equals("Shift", StringComparison.OrdinalIgnoreCase))
            {
                modifier = ShiftModifier;
                return true;
            }

            if (token.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) ||
                token.Equals("Control", StringComparison.OrdinalIgnoreCase))
            {
                modifier = ControlModifier;
                return true;
            }

            if (token.Equals("Alt", StringComparison.OrdinalIgnoreCase) ||
                token.Equals("Option", StringComparison.OrdinalIgnoreCase) ||
                token.Equals("Opt", StringComparison.OrdinalIgnoreCase))
            {
                modifier = OptionModifier;
                return true;
            }

            modifier = 0;
            return false;
        }

        /// <summary>Normalizes a shortcut key token to its macOS key-equivalent value.</summary>
        private static string NormalizeShortcutKey(string key)
        {
            if (key.Equals("Backspace", StringComparison.OrdinalIgnoreCase))
            {
                return "\b";
            }

            if (key.Equals("Delete", StringComparison.OrdinalIgnoreCase) ||
                key.Equals("Del", StringComparison.OrdinalIgnoreCase))
            {
                return "\u007f";
            }

            if (key.Equals("Enter", StringComparison.OrdinalIgnoreCase) ||
                key.Equals("Return", StringComparison.OrdinalIgnoreCase))
            {
                return "\r";
            }

            if (key.Equals("Escape", StringComparison.OrdinalIgnoreCase) ||
                key.Equals("Esc", StringComparison.OrdinalIgnoreCase))
            {
                return "\u001b";
            }

            return key.Length == 1 ? key.ToLowerInvariant() : key;
        }

#if (osxarm64 || osxarm || osxx64 || osx) && NET7_0_OR_GREATER
        private const string ObjectiveCLibrary = "/usr/lib/libobjc.A.dylib";
        private const string AllocSelector = "alloc";
        private const string AddItemSelector = "addItem:";

        private static IntPtr _target;
        private static IntPtr _menuClass;
        private static IntPtr _customSelector;

        private static void InstallMac(IReadOnlyList<AppMenuGroup> groups, Action<string> onAction)
        {
            if (groups == null)
            {
                throw new ArgumentNullException(nameof(groups));
            }

            try
            {
                NSApplicationLoad();
                IntPtr nsApp = MsgSend(GetClass("NSApplication"), GetSelector("sharedApplication"));
                if (nsApp == IntPtr.Zero)
                {
                    return;
                }

                EnsureTargetClass();
                IntPtr allocatedTarget = MsgSend(_menuClass, GetSelector(AllocSelector));
                _target = MsgSend(allocatedTarget, GetSelector("init"));
                _handler = onAction;
                _actions = new List<string>();

                IntPtr nsMenuClass = GetClass("NSMenu");
                IntPtr nsMenuItemClass = GetClass("NSMenuItem");
                IntPtr mainMenuAlloc = MsgSend(nsMenuClass, GetSelector(AllocSelector));
                IntPtr mainMenu = MsgSend1(mainMenuAlloc, GetSelector("initWithTitle:"), NsString("MainMenu"));

                for (int g = 0; g < groups.Count; g++)
                {
                    AppMenuGroup group = groups[g];
                    if (group == null)
                    {
                        continue;
                    }

                    IntPtr submenuAlloc = MsgSend(nsMenuClass, GetSelector(AllocSelector));
                    IntPtr submenu = MsgSend1(submenuAlloc, GetSelector("initWithTitle:"), NsString(group.Title ?? string.Empty));

                    AddMenuItems(submenu, nsMenuItemClass, nsMenuClass, group.Items);

                    if (g == 0)
                    {
                        IntPtr hideSeparator = MsgSend(nsMenuItemClass, GetSelector("separatorItem"));
                        MsgSendVoid1(submenu, GetSelector(AddItemSelector), hideSeparator);
                        MsgSendVoid1(submenu, GetSelector(AddItemSelector),
                            CreateNativeMenuItem(nsMenuItemClass, "Hide Alis", "hide:", "Cmd+H"));
                        MsgSendVoid1(submenu, GetSelector(AddItemSelector),
                            CreateNativeMenuItem(nsMenuItemClass, "Hide Others", "hideOtherApplications:", "Cmd+Alt+H"));
                        MsgSendVoid1(submenu, GetSelector(AddItemSelector),
                            CreateNativeMenuItem(nsMenuItemClass, "Show All", "unhideAllApplications:", string.Empty));
                    }

                    IntPtr topItem = CreateMenuItem(nsMenuItemClass, group.Title ?? string.Empty, IntPtr.Zero, string.Empty,
                        IntPtr.Zero, -1);
                    MsgSendVoid1(topItem, GetSelector("setSubmenu:"), submenu);
                    MsgSendVoid1(mainMenu, GetSelector(AddItemSelector), topItem);
                }

                MsgSendVoid1(nsApp, GetSelector("setMainMenu:"), mainMenu);
                _installed = true;
            }
            catch
            {
                _installed = false;
            }
        }

        private static void AddMenuItems(IntPtr menu, IntPtr nsMenuItemClass, IntPtr nsMenuClass,
            IReadOnlyList<AppMenuItem> items)
        {
            if (items == null)
            {
                return;
            }

            for (int i = 0; i < items.Count; i++)
            {
                AppMenuItem item = items[i];
                if (item == null)
                {
                    continue;
                }

                if (item.Separator)
                {
                    IntPtr separator = MsgSend(nsMenuItemClass, GetSelector("separatorItem"));
                    MsgSendVoid1(menu, GetSelector(AddItemSelector), separator);
                    continue;
                }

                if (item.HasChildren)
                {
                    IntPtr childAlloc = MsgSend(nsMenuClass, GetSelector(AllocSelector));
                    IntPtr childMenu = MsgSend1(childAlloc, GetSelector("initWithTitle:"),
                        NsString(item.Label ?? string.Empty));
                    AddMenuItems(childMenu, nsMenuItemClass, nsMenuClass, item.Children);
                    IntPtr parentItem = CreateMenuItem(nsMenuItemClass, item.Label ?? string.Empty, IntPtr.Zero,
                        string.Empty, IntPtr.Zero, -1);
                    MsgSendVoid1(parentItem, GetSelector("setSubmenu:"), childMenu);
                    MsgSendVoid1(menu, GetSelector(AddItemSelector), parentItem);
                    continue;
                }

                IntPtr actionSelector = IntPtr.Zero;
                IntPtr target = IntPtr.Zero;
                int tag = -1;
                if (!string.IsNullOrEmpty(item.ActionId))
                {
                    tag = _actions.Count;
                    _actions.Add(item.ActionId);
                    actionSelector = _customSelector;
                    target = _target;
                }
                else if (!string.IsNullOrEmpty(item.NativeSelector))
                {
                    actionSelector = GetSelector(item.NativeSelector);
                }

                IntPtr menuItem = CreateMenuItem(nsMenuItemClass, item.Label, actionSelector, item.Shortcut,
                    target, tag);
                MsgSendVoid1(menu, GetSelector(AddItemSelector), menuItem);
            }
        }

        [SuppressMessage("SonarAnalyzer.CSharp", "S6640", Justification = "Unmanaged function pointer is required for the Objective-C callback")]
        private static unsafe void EnsureTargetClass()
        {
            if (_menuClass != IntPtr.Zero)
            {
                return;
            }

            IntPtr nsObject = GetClass("NSObject");
            IntPtr cls = objc_allocateClassPair(nsObject, "AlisNativeMenuTarget", UIntPtr.Zero);
            if (cls == IntPtr.Zero)
            {
                cls = objc_getClass("AlisNativeMenuTarget");
                _menuClass = cls;
                return;
            }

            _customSelector = GetSelector("alisMenuAction:");
            IntPtr callback = (IntPtr) (delegate* unmanaged[Cdecl]<IntPtr, IntPtr, IntPtr, void>) &OnMenuAction;
            class_addMethod(cls, _customSelector, callback, "v@:@");
            objc_registerClassPair(cls);
            _menuClass = cls;
        }

        private static IntPtr CreateNativeMenuItem(IntPtr nsMenuItemClass, string title, string selector, string shortcut)
        {
            IntPtr action = GetSelector(selector);
            return CreateMenuItem(nsMenuItemClass, title, action, shortcut, IntPtr.Zero, -1);
        }

        private static IntPtr CreateMenuItem(IntPtr nsMenuItemClass, string title, IntPtr actionSelector, string shortcut,
            IntPtr target, int tag)
        {
            ulong modifiers = 0;
            string key = string.Empty;
            bool hasShortcut = TryParseShortcut(shortcut, out modifiers, out key);

            IntPtr allocated = MsgSend(nsMenuItemClass, GetSelector(AllocSelector));
            IntPtr item = MsgSend3(allocated, GetSelector("initWithTitle:action:keyEquivalent:"),
                NsString(title ?? string.Empty), actionSelector, NsString(key));
            if (target != IntPtr.Zero)
            {
                MsgSendVoid1(item, GetSelector("setTarget:"), target);
            }

            if (tag >= 0)
            {
                MsgSendVoidLong(item, GetSelector("setTag:"), (nint) tag);
            }

            if (hasShortcut)
            {
                MsgSendVoidULong(item, GetSelector("setKeyEquivalentModifierMask:"), modifiers);
            }

            return item;
        }

        [UnmanagedCallersOnly(CallConvs = new[] {typeof(CallConvCdecl)})]
        private static void OnMenuAction(IntPtr self, IntPtr command, IntPtr sender)
        {
            try
            {
                if (sender == IntPtr.Zero)
                {
                    return;
                }

                long tag = (long) MsgSendNInt(sender, GetSelector("tag"));
                List<string> actions = _actions;
                if (actions == null || tag < 0 || tag >= actions.Count)
                {
                    return;
                }

                Action<string> handler = _handler;
                handler?.Invoke(actions[(int) tag]);
            }
            catch
            {
                // Never let a managed exception cross the Objective-C callback boundary.
            }
        }

        private static IntPtr GetClass(string name) => objc_getClass(name);

        private static IntPtr GetSelector(string name) => sel_registerName(name);

        private static IntPtr NsString(string value)
        {
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(value ?? string.Empty);
            IntPtr buffer = Marshal.AllocHGlobal(bytes.Length + 1);
            try
            {
                Marshal.Copy(bytes, 0, buffer, bytes.Length);
                Marshal.WriteByte(buffer, bytes.Length, 0);
                return MsgSend1(GetClass("NSString"), GetSelector("stringWithUTF8String:"), buffer);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        [DllImport("/System/Library/Frameworks/AppKit.framework/AppKit", CallingConvention = CallingConvention.Cdecl)]
        private static extern void NSApplicationLoad();

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_getClass", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr objc_getClass([MarshalAs(UnmanagedType.LPStr)] string name);

        [DllImport(ObjectiveCLibrary, EntryPoint = "sel_registerName", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr sel_registerName([MarshalAs(UnmanagedType.LPStr)] string name);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_allocateClassPair", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr objc_allocateClassPair(IntPtr superclass, [MarshalAs(UnmanagedType.LPStr)] string name, UIntPtr extraBytes);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_registerClassPair", CallingConvention = CallingConvention.Cdecl)]
        private static extern void objc_registerClassPair(IntPtr cls);

        [DllImport(ObjectiveCLibrary, EntryPoint = "class_addMethod", CallingConvention = CallingConvention.Cdecl)]
        private static extern bool class_addMethod(IntPtr cls, IntPtr name, IntPtr implementation, [MarshalAs(UnmanagedType.LPStr)] string types);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr MsgSend(IntPtr receiver, IntPtr selector);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr MsgSend1(IntPtr receiver, IntPtr selector, IntPtr argument1);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr MsgSend3(IntPtr receiver, IntPtr selector, IntPtr argument1, IntPtr argument2, IntPtr argument3);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend", CallingConvention = CallingConvention.Cdecl)]
        private static extern void MsgSendVoid1(IntPtr receiver, IntPtr selector, IntPtr argument1);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend", CallingConvention = CallingConvention.Cdecl)]
        private static extern void MsgSendVoidLong(IntPtr receiver, IntPtr selector, nint argument1);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend", CallingConvention = CallingConvention.Cdecl)]
        private static extern void MsgSendVoidULong(IntPtr receiver, IntPtr selector, ulong argument1);

        [DllImport(ObjectiveCLibrary, EntryPoint = "objc_msgSend", CallingConvention = CallingConvention.Cdecl)]
        private static extern nint MsgSendNInt(IntPtr receiver, IntPtr selector);
#endif
    }
}
