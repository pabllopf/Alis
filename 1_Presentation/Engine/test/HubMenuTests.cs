using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Menus;
using Alis.Core.Graphic.Platforms;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Tests for the unified shared menu catalog, Hub menu actions and sidebar section navigation.
    /// </summary>
    public class HubMenuTests
    {
        /// <summary>
        /// Tests that hub menu catalog exposes expanded groups for mac and in window menus
        /// </summary>
        [Fact]
        public void HubMenuCatalog_ExposesExpandedGroupsForMacAndInWindowMenus()
        {
            List<AppMenuGroup> groups = EditorMenuCatalog.BuildGroups();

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
            Assert.Contains(groups, group => group.Title == "View" && group.Items.Exists(item => item.ActionId == "Hub Installs"));
            Assert.Contains(groups, group => group.Title == "Help" && group.Items.Exists(item => item.ActionId == "Documentation"));
            Assert.Contains(groups, group => group.Title == "Alis" && group.Items.Exists(item => item.ActionId == "Open Hub"));
            Assert.Contains(groups, group => group.Title == "Alis" && group.Items.Exists(item => item.ActionId == "Open Editor"));
        }

        /// <summary>
        /// Tests that hub menu actions select sections refresh and quit
        /// </summary>
        [Fact]
        public void HubMenuActions_SelectSectionsRefreshAndQuit()
        {
            SpaceWork spaceWork = new SpaceWork();
            TopMenuAction.SetSpaceWork(spaceWork);
            try
            {
                TopMenuAction.ExecuteMenuAction("Hub Projects");
                Assert.True(spaceWork.IsHubMode);
                Assert.Equal(0, spaceWork.HubWindow.SelectedSection);

                TopMenuAction.ExecuteMenuAction("Install Editor");
                Assert.Equal(1, spaceWork.HubWindow.SelectedSection);

                TopMenuAction.ExecuteMenuAction("Hub Learn");
                Assert.Equal(2, spaceWork.HubWindow.SelectedSection);

                TopMenuAction.ExecuteMenuAction("Hub Community");
                Assert.Equal(3, spaceWork.HubWindow.SelectedSection);

                TopMenuAction.ExecuteMenuAction("Hub Refresh");
                TopMenuAction.ExecuteMenuAction("Preferences");
                TopMenuAction.ExecuteMenuAction("About Alis");
                Assert.False(spaceWork.QuitRequested);

                TopMenuAction.ExecuteMenuAction("Open Editor");
                Assert.False(spaceWork.IsHubMode);
                TopMenuAction.ExecuteMenuAction("Open Hub");
                Assert.True(spaceWork.IsHubMode);

                TopMenuAction.ExecuteMenuAction("Quit Alis");
                Assert.True(spaceWork.QuitRequested);
                Assert.False(spaceWork.IsRunning);
            }
            finally
            {
                TopMenuAction.SetSpaceWork(null);
            }
        }

        /// <summary>
        /// Tests that hub menu non mac or headless hosts are safe no ops
        /// </summary>
        [Fact]
        public void HubMenu_NonMacOrHeadlessHosts_AreSafeNoOps()
        {
            SpaceWork spaceWork = new SpaceWork();
            TopMenuAction.SetSpaceWork(spaceWork);
            try
            {
                if (!OperatingSystem.IsMacOS())
                {
                    Assert.False(spaceWork.TopMenuMac.EnsureInstalled());
                    Assert.False(spaceWork.TopMenuMac.IsNativeMenuActive);
                }

                TopMenuAction.ExecuteMenuAction("Unknown Action");
            }
            finally
            {
                TopMenuAction.SetSpaceWork(null);
            }
        }
    }
}
