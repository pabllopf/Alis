using System;
using Alis.Core.Graphic.Platforms;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms
{
    /// <summary>
    ///     Covers the managed menu model, shortcut parsing and install/uninstall contract of
    ///     <see cref="NativeAppMenu" />.
    /// </summary>
    public class NativeAppMenuContractTests
    {
        /// <summary>
        ///     Verifies menu item factories, child insertion and nested item flags.
        /// </summary>
        [Fact]
        public void AppMenuItem_FactoriesAndChildren_ExposeExpectedState()
        {
            AppMenuItem command = AppMenuItem.Command("Save", "file.save", null);
            Assert.Equal("Save", command.Label);
            Assert.Equal("file.save", command.ActionId);
            Assert.Equal(string.Empty, command.Shortcut);
            Assert.False(command.Separator);
            Assert.False(command.HasChildren);

            AppMenuItem submenu = AppMenuItem.Submenu("File", null);
            Assert.Equal("File", submenu.Label);
            Assert.Equal(string.Empty, submenu.ActionId);
            Assert.Same(submenu, submenu.AddChild(null));
            Assert.False(submenu.HasChildren);
            AppMenuItem child = AppMenuItem.Command("Open", "file.open", "Cmd+O");
            Assert.Same(submenu, submenu.AddChild(child));
            Assert.True(submenu.HasChildren);
            Assert.Contains(child, submenu.Children);

            AppMenuItem native = AppMenuItem.Native("Hide", "hide:", null);
            Assert.Equal("Hide", native.Label);
            Assert.Equal("hide:", native.NativeSelector);
            Assert.Equal(string.Empty, native.Shortcut);

            AppMenuItem separator = AppMenuItem.SeparatorItem();
            Assert.True(separator.Separator);
            Assert.Equal(string.Empty, separator.Label);
            Assert.Equal(string.Empty, separator.ActionId);
            Assert.Equal(string.Empty, separator.NativeSelector);
            Assert.Equal(string.Empty, separator.Shortcut);
        }

        /// <summary>
        ///     Verifies default menu group state.
        /// </summary>
        [Fact]
        public void AppMenuGroup_DefaultsToEmptyTitleAndItems()
        {
            AppMenuGroup group = new AppMenuGroup();

            Assert.Equal(string.Empty, group.Title);
            Assert.NotNull(group.Items);
            Assert.Empty(group.Items);
        }

        /// <summary>
        ///     Verifies the public modifier constants match AppKit event masks.
        /// </summary>
        [Fact]
        public void ModifierConstants_MatchAppKitMasks()
        {
            Assert.Equal(1UL << 20, NativeAppMenu.CommandModifier);
            Assert.Equal(1UL << 17, NativeAppMenu.ShiftModifier);
            Assert.Equal(1UL << 19, NativeAppMenu.OptionModifier);
            Assert.Equal(1UL << 18, NativeAppMenu.ControlModifier);
        }

        /// <summary>
        ///     Verifies shortcut parsing handles modifier aliases, key normalization and defaults.
        /// </summary>
        [Fact]
        public void TryParseShortcut_ParsesModifiersKeysAndDefaults()
        {
            Assert.True(NativeAppMenu.TryParseShortcut("Cmd+Shift+S", out ulong modifiers, out string key));
            Assert.Equal("s", key);
            Assert.Equal(NativeAppMenu.CommandModifier | NativeAppMenu.ShiftModifier, modifiers);

            Assert.True(NativeAppMenu.TryParseShortcut("Command+Control+Option+Alt+Opt+Ctrl+X", out modifiers, out key));
            Assert.Equal("x", key);
            Assert.Equal(
                NativeAppMenu.CommandModifier | NativeAppMenu.ControlModifier |
                NativeAppMenu.OptionModifier, modifiers);

            Assert.True(NativeAppMenu.TryParseShortcut("Cmd+Backspace", out modifiers, out key));
            Assert.Equal("\b", key);
            Assert.Equal(NativeAppMenu.CommandModifier, modifiers);

            Assert.True(NativeAppMenu.TryParseShortcut("Shift+Delete", out modifiers, out key));
            Assert.Equal("\u007f", key);
            Assert.Equal(NativeAppMenu.ShiftModifier, modifiers);

            Assert.True(NativeAppMenu.TryParseShortcut("Ctrl+Del", out modifiers, out key));
            Assert.Equal("\u007f", key);
            Assert.Equal(NativeAppMenu.ControlModifier, modifiers);

            Assert.True(NativeAppMenu.TryParseShortcut("Cmd+Enter", out modifiers, out key));
            Assert.Equal("\r", key);
            Assert.True(NativeAppMenu.TryParseShortcut("Alt+Return", out modifiers, out key));
            Assert.Equal("\r", key);
            Assert.Equal(NativeAppMenu.OptionModifier, modifiers);

            Assert.True(NativeAppMenu.TryParseShortcut("Cmd+Escape", out modifiers, out key));
            Assert.Equal("\u001b", key);
            Assert.True(NativeAppMenu.TryParseShortcut("Shift+Esc", out modifiers, out key));
            Assert.Equal("\u001b", key);

            Assert.True(NativeAppMenu.TryParseShortcut("A", out modifiers, out key));
            Assert.Equal("a", key);
            Assert.Equal(NativeAppMenu.CommandModifier, modifiers);
            Assert.True(NativeAppMenu.TryParseShortcut("Shift+Tab", out modifiers, out key));
            Assert.Equal("Tab", key);
            Assert.Equal(NativeAppMenu.ShiftModifier, modifiers);

            Assert.True(NativeAppMenu.TryParseShortcut("Cmd++S", out modifiers, out key));
            Assert.Equal("s", key);
            Assert.Equal(NativeAppMenu.CommandModifier, modifiers);
        }

        /// <summary>
        ///     Verifies invalid shortcut strings and entries without a key are rejected.
        /// </summary>
        [Fact]
        public void TryParseShortcut_RejectsEmptyAndModifierOnlyInputs()
        {
            Assert.False(NativeAppMenu.TryParseShortcut(null, out ulong modifiers, out string key));
            Assert.Equal(0UL, modifiers);
            Assert.Equal(string.Empty, key);

            Assert.False(NativeAppMenu.TryParseShortcut("   ", out modifiers, out key));
            Assert.False(NativeAppMenu.TryParseShortcut("Cmd+", out modifiers, out key));
            Assert.False(NativeAppMenu.TryParseShortcut("Cmd+Shift", out modifiers, out key));
            Assert.False(NativeAppMenu.TryParseShortcut("+++", out modifiers, out key));
        }

        /// <summary>
        ///     Verifies install validates null groups on macOS and uninstall resets installed state.
        /// </summary>
        [Fact]
        public void InstallAndUninstall_HandleNullGroupsAndResetState()
        {
            NativeAppMenu.Uninstall();
            Assert.False(NativeAppMenu.IsInstalled);

            if (OperatingSystem.IsMacOS())
            {
                Assert.Throws<ArgumentNullException>(() => NativeAppMenu.Install(null, null));
            }
            else
            {
                Assert.Null(Record.Exception(() => NativeAppMenu.Install(null, null)));
            }

            NativeAppMenu.Uninstall();
            Assert.False(NativeAppMenu.IsInstalled);
        }

    }
}
