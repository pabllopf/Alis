using System;
using System.Collections.Generic;
using Alis.App.Hub.Core;
using Alis.App.Hub.Menus;
using Alis.Core.Graphic.Platforms;
using Xunit;

namespace Alis.App.Hub.Test
{
    /// <summary>
    ///     Tests for the Hub shared menu catalog, menu actions and sidebar section navigation.
    /// </summary>
    public class HubMenuTests
    {
        [Fact]
        public void HubMenuCatalog_ExposesExpandedGroupsForMacAndInWindowMenus()
        {
            List<AppMenuGroup> groups = HubMenuCatalog.BuildGroups();

            Assert.Contains(groups, group => group.Title == "Alis");
            Assert.Contains(groups, group => group.Title == "File");
            Assert.Contains(groups, group => group.Title == "View");
            Assert.Contains(groups, group => group.Title == "Help");

            int commands = 0;
            foreach (AppMenuGroup group in groups)
            {
                foreach (AppMenuItem item in group.Items)
                {
                    if (!item.Separator)
                    {
                        commands++;
                        Assert.False(string.IsNullOrWhiteSpace(item.ActionId));
                    }
                }
            }

            Assert.True(commands >= 12, $"Expected an expanded Hub menu, found {commands} commands.");
            Assert.Contains(groups, group => group.Title == "View" && group.Items.Exists(item => item.ActionId == "Installs"));
            Assert.Contains(groups, group => group.Title == "Help" && group.Items.Exists(item => item.ActionId == "Documentation"));
        }

        [Fact]
        public void HubMenuActions_SelectSectionsRefreshAndQuit()
        {
            SpaceWork spaceWork = new SpaceWork();
            HubMenuAction.SetSpaceWork(spaceWork);

            HubMenuAction.Execute("Projects");
            Assert.Equal(0, spaceWork.HubWindow.SelectedSection);
            HubMenuAction.Execute("Install Editor");
            Assert.Equal(1, spaceWork.HubWindow.SelectedSection);
            HubMenuAction.Execute("Learn");
            Assert.Equal(2, spaceWork.HubWindow.SelectedSection);
            HubMenuAction.Execute("Community");
            Assert.Equal(3, spaceWork.HubWindow.SelectedSection);

            HubMenuAction.Execute("Refresh");
            HubMenuAction.Execute("Preferences");
            HubMenuAction.Execute("About Alis");
            Assert.False(spaceWork.QuitRequested);

            HubMenuAction.Execute("Quit Alis");
            Assert.True(spaceWork.QuitRequested);
            Assert.False(spaceWork.IsRunning);
        }

        [Fact]
        public void HubMenu_NonMacOrHeadlessHosts_AreSafeNoOps()
        {
            SpaceWork spaceWork = new SpaceWork();
            HubMenuAction.SetSpaceWork(spaceWork);

            if (!OperatingSystem.IsMacOS())
            {
                Assert.False(HubMenu.EnsureNativeMenu());
                Assert.False(HubMenu.IsNativeMenuActive);
            }
            else
            {
                bool active = HubMenu.EnsureNativeMenu();
                if (active)
                {
                    Assert.True(HubMenu.IsNativeMenuActive);
                    NativeAppMenu.Uninstall();
                }
            }

            HubMenuAction.Execute("Unknown Action");
        }
    }
}
