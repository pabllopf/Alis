// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AiAgentOptionalExtensionTests.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Agent;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Extensions;
using Alis.App.Engine.Hub;
using Alis.App.Engine.Menus;
using Alis.App.Engine.Windows;
using Alis.Core.Graphic.Platforms;
using Xunit;

namespace Alis.App.Engine.Test.Agent
{
    /// <summary>
    ///     Verifies that AI agents, the assistant and the MCP server are strictly optional through
    ///     the <c>ai.agent</c> extension: opt-in by default, hidden in menus/sidebar when disabled
    ///     and blocked from starting runtime services until enabled.
    /// </summary>
    public class AiAgentOptionalExtensionTests
    {
        /// <summary>
        /// Creates the temp project
        /// </summary>
        /// <returns>The root</returns>
        private static string CreateTempProject()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-optional-ai-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return root;
        }

        /// <summary>
        /// Deletes the directory using the specified root
        /// </summary>
        /// <param name="root">The root</param>
        private static void DeleteDirectory(string root)
        {
            try
            {
                if (!string.IsNullOrEmpty(root) && Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
            catch
            {
                // Best-effort cleanup.
            }
        }

        /// <summary>
        /// Tests that ai agent extension is opt in and gates runtime and tool window
        /// </summary>
        [Fact]
        public void AiAgentExtension_IsOptInAndGatesRuntimeAndToolWindow()
        {
            string root = CreateTempProject();
            SpaceWork spaceWork = null;
            ExtensionsWindow extensions = null;
            try
            {
                Assert.DoesNotContain("ai.agent", EngineExtensionCatalog.GetDefaultEnabledIds());
                Assert.False(ProjectExtensionSettings.CreateDefault().IsEnabled("ai.agent"));
                Assert.Equal("false", EngineExtensionCatalog.BuildMsBuildProperties(
                    ProjectExtensionSettings.CreateDefault().EnabledIds)["AlisExtensionAiAgent"]);

                spaceWork = new SpaceWork
                {
                    Project = new Project("Optional AI", root, "Local", "now", "1.0.0")
                };
                spaceWork.RefreshExtensionStates(true);
                Assert.False(spaceWork.IsAiAgentExtensionEnabled);
                Assert.False(spaceWork.IsToolWindowAvailable(EditorToolWindowId.Agents));
                Assert.False(AiAgentExtension.IsAvailable(spaceWork));

                Assert.False(spaceWork.AgentRuntime.StartServer(out string startError));
                Assert.Contains("disabled", startError, StringComparison.OrdinalIgnoreCase);
                Assert.False(spaceWork.AgentRuntime.RunTask("Build a game", out string taskError));
                Assert.Contains("disabled", taskError, StringComparison.OrdinalIgnoreCase);

                extensions = new ExtensionsWindow(spaceWork);
                extensions.Reload();
                Assert.False(extensions.IsEnabled("ai.agent"));
                Assert.True(extensions.SetEnabled("ai.agent", true));
                Assert.True(spaceWork.IsAiAgentExtensionEnabled);
                Assert.True(spaceWork.IsToolWindowAvailable(EditorToolWindowId.Agents));
                Assert.True(AiAgentExtension.IsAvailable(spaceWork));

                Assert.True(extensions.SetEnabled("ai.agent", false));
                Assert.False(spaceWork.IsAiAgentExtensionEnabled);
                Assert.False(spaceWork.IsToolWindowAvailable(EditorToolWindowId.Agents));
                Assert.False(spaceWork.AgentRuntime.IsServerRunning);
            }
            finally
            {
                extensions?.Dispose();
                spaceWork?.AgentRuntime?.Dispose();
                DeleteDirectory(root);
            }
        }

        /// <summary>
        /// Tests that ai agent commands and menus are hidden when disabled
        /// </summary>
        [Fact]
        public void AiAgentCommandsAndMenus_AreHiddenWhenDisabled()
        {
            string root = CreateTempProject();
            SpaceWork spaceWork = null;
            try
            {
                List<AppMenuGroup> disabledGroups = EditorMenuCatalog.BuildGroups(false);
                Assert.DoesNotContain(disabledGroups, group => group.Items.Exists(item =>
                    item.ActionId == "Agents..." || item.ActionId == "AI Assistant..." ||
                    item.ActionId == "Agents" || item.ActionId == "AI Assistant"));
                List<AppMenuGroup> enabledGroups = EditorMenuCatalog.BuildGroups(true);
                Assert.Contains(enabledGroups, group => group.Items.Exists(item => item.ActionId == "Agents..."));
                Assert.Contains(enabledGroups, group => group.Items.Exists(item => item.ActionId == "AI Assistant..."));

                spaceWork = new SpaceWork
                {
                    Project = new Project("Menu AI", root, "Local", "now", "1.0.0")
                };
                spaceWork.RefreshExtensionStates(true);
                TopMenuAction.SetSpaceWork(spaceWork);
                spaceWork.ToolWindows.Hide(EditorToolWindowId.Agents);
                spaceWork.ToolWindows.Hide(EditorToolWindowId.Extensions);

                TopMenuAction.ExecuteMenuAction("Agents...");
                Assert.False(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Agents));
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Extensions));
                Assert.Contains("disabled", spaceWork.Editor.StatusMessage, StringComparison.OrdinalIgnoreCase);

                Assert.True(ProjectExtensionStore.SetEnabled(root, "ai.agent", true, out string error), error);
                spaceWork.RefreshExtensionStates(true);
                spaceWork.ToolWindows.Hide(EditorToolWindowId.Agents);
                TopMenuAction.ExecuteMenuAction("Agents...");
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Agents));
            }
            finally
            {
                TopMenuAction.SetSpaceWork(null);
                DeleteDirectory(root);
            }
        }

        /// <summary>
        /// Tests that hub project creation skips ai files unless prompt opts in
        /// </summary>
        [Fact]
        public void HubProjectCreation_SkipsAiFilesUnlessPromptOptsIn()
        {
            string root = CreateTempProject();
            try
            {
                HubProjectService service = new HubProjectService();
                HubProjectCreateResult plain = service.Create(root, "PlainGame");
                Assert.True(plain.Success, plain.Error);
                Assert.False(ProjectExtensionStore.Load(plain.ProjectPath).IsEnabled("ai.agent"));
                Assert.False(File.Exists(Path.Combine(plain.ProjectPath, "project.agent.json")));

                HubProjectCreateResult prompted = service.Create(root, "PromptGame", "v1.0.0",
                    "Create a complete Pong game with score and menus");
                Assert.True(prompted.Success, prompted.Error);
                Assert.True(ProjectExtensionStore.Load(prompted.ProjectPath).IsEnabled("ai.agent"));
                Assert.True(File.Exists(Path.Combine(prompted.ProjectPath, "project.agent.json")));
                Assert.NotEmpty(prompted.Warnings);
            }
            finally
            {
                DeleteDirectory(root);
            }
        }

        /// <summary>
        /// Tests that agent cli rejects projects where extension is disabled
        /// </summary>
        [Fact]
        public void AgentCli_RejectsProjectsWhereExtensionIsDisabled()
        {
            string root = CreateTempProject();
            TextWriter originalError = Console.Error;
            StringWriter captured = new StringWriter();
            try
            {
                Console.SetError(captured);
                bool handled = AgentCli.TryRun(new[] {"--mcp-server", "--project", root}, out int exitCode);
                Assert.True(handled);
                Assert.Equal(1, exitCode);
                Assert.Contains("disabled", captured.ToString(), StringComparison.OrdinalIgnoreCase);
            }
            finally
            {
                Console.SetError(originalError);
                DeleteDirectory(root);
            }
        }
    }
}
