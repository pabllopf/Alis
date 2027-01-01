using System;
using Alis.Core.Graphic.Platforms;
using Xunit;

namespace Alis.Core.Graphic.Test.Platforms
{
    /// <summary>
    ///     Covers mutable menu model state and shortcut parser boundary branches of <see cref="NativeAppMenu" />.
    /// </summary>
    public class NativeAppMenuManagedCoverageTests
    {
        /// <summary>
        ///     Verifies menu item and group properties are independently mutable and lists are per-instance.
        /// </summary>
        [Fact]
        public void ShouldKeepMenuModelPropertiesAndListsIndependentPerInstance()
        {
            AppMenuItem first = AppMenuItem.Command("Save", "file.save", "Cmd+S");
            AppMenuItem second = AppMenuItem.Command("Open", "file.open", "Cmd+O");
            first.Label = "Save As";
            first.ActionId = "file.saveAs";
            first.Shortcut = "Cmd+Shift+S";
            first.NativeSelector = "custom:";

            AppMenuItem child = AppMenuItem.Submenu("Recent", "file.recent");
            first.Children.Add(child);

            AppMenuGroup firstGroup = new AppMenuGroup {Title = "File"};
            AppMenuGroup secondGroup = new AppMenuGroup();
            firstGroup.Items.Add(first);

            Assert.Equal("Save As", first.Label);
            Assert.Equal("file.saveAs", first.ActionId);
            Assert.Equal("Cmd+Shift+S", first.Shortcut);
            Assert.Equal("custom:", first.NativeSelector);
            Assert.True(first.HasChildren);
            Assert.Same(child, first.Children[0]);
            Assert.False(second.HasChildren);
            Assert.Empty(second.Children);
            Assert.Equal("File", firstGroup.Title);
            Assert.Single(firstGroup.Items);
            Assert.Empty(secondGroup.Items);
        }

        /// <summary>
        ///     Verifies shortcut parser trims tokens, preserves multi-character key names and lowercases single keys.
        /// </summary>
        /// <param name="shortcut">The shortcut text.</param>
        /// <param name="expectedModifiers">The expected modifier mask.</param>
        /// <param name="expectedKey">The expected normalized key.</param>
        [Theory]
        [InlineData("  Cmd + Shift + K  ", NativeAppMenu.CommandModifier | NativeAppMenu.ShiftModifier, "k")]
        [InlineData("ctrl+option+F1", NativeAppMenu.ControlModifier | NativeAppMenu.OptionModifier, "F1")]
        [InlineData("Cmd+PageUp", NativeAppMenu.CommandModifier, "PageUp")]
        [InlineData("Cmd+Alt+Ctrl+Shift+Z", NativeAppMenu.CommandModifier | NativeAppMenu.OptionModifier | NativeAppMenu.ControlModifier | NativeAppMenu.ShiftModifier, "z")]
        [InlineData("Cmd+A+B", NativeAppMenu.CommandModifier, "b")]
        public void ShouldParseShortcutBoundaryInputs(string shortcut, ulong expectedModifiers, string expectedKey)
        {
            bool parsed = NativeAppMenu.TryParseShortcut(shortcut, out ulong modifiers, out string key);

            Assert.True(parsed);
            Assert.Equal(expectedModifiers, modifiers);
            Assert.Equal(expectedKey, key);
        }

        /// <summary>
        ///     Verifies malformed token combinations leave no key and report failure.
        /// </summary>
        /// <param name="shortcut">The malformed shortcut text.</param>
        [Theory]
        [InlineData("+Cmd")]
        [InlineData("Cmd+ +Shift")]
        [InlineData("Command+Control+Option+Shift")]
        public void ShouldRejectShortcutWithoutKeyToken(string shortcut)
        {
            bool parsed = NativeAppMenu.TryParseShortcut(shortcut, out ulong modifiers, out string key);

            Assert.False(parsed);
            Assert.Equal(string.Empty, key);
            Assert.NotEqual(0UL, modifiers);
        }
    }
}
