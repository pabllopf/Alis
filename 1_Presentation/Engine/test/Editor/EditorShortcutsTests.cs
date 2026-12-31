using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Menus;
using Alis.App.Engine.Shortcut;
using Alis.App.Engine.Windows;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>
    ///     Covers the editor shortcut catalog, override persistence, conflict detection,
    ///     import/export presets and the Shortcuts configuration window.
    /// </summary>
    public class EditorShortcutsTests
    {
        /// <summary>The catalog exposes broad command coverage and every action is dispatchable.</summary>
        [Fact]
        public void ShortcutCatalog_CoversEditorCommandsAndRegisteredActions()
        {
            ShortcutManager.ResetDefaults();
            IReadOnlyList<ShortcutDefinition> definitions = ShortcutManager.Definitions;
            Assert.True(definitions.Count >= 100);
            List<string> registered = new List<string>(TopMenuAction.GetRegisteredActions());
            for (int i = 0; i < definitions.Count; i++)
            {
                ShortcutDefinition definition = definitions[i];
                Assert.False(string.IsNullOrWhiteSpace(definition.Id));
                Assert.False(string.IsNullOrWhiteSpace(definition.LabelKey));
                if (!EngineBuildInfo.IsDebugBuild &&
                    string.Equals(definition.ActionId, "Load Sample Scene", StringComparison.Ordinal))
                {
                    continue;
                }

                Assert.Contains(definition.ActionId, registered);
            }

            Assert.Contains("Main Menu", ShortcutManager.GetCategories());
            Assert.Contains("Edit", ShortcutManager.GetCategories());
            Assert.Contains("Scene View", ShortcutManager.GetCategories());
            Assert.Contains("Window", ShortcutManager.GetCategories());
            Assert.True(ShortcutManager.Definitions.Count > 20);
        }

        /// <summary>Overrides update effective labels, reject conflicts and round-trip through JSON/preferences.</summary>
        [Fact]
        public void ShortcutManager_OverridesPersistenceAndConflicts()
        {
            ShortcutManager.ResetDefaults();
            try
            {
                Assert.Equal("Default", ShortcutManager.PresetName);
                string originalNewScene = ShortcutManager.GetShortcut("New Scene");
                Assert.False(string.IsNullOrEmpty(originalNewScene));

                Assert.True(ShortcutManager.SetShortcut("New Scene", "F9", out string conflict, out string error), error);
                Assert.Equal(string.Empty, conflict);
                Assert.Equal("F9", ShortcutManager.GetShortcut("New Scene"));
                Assert.Equal("Custom", ShortcutManager.PresetName);
                Assert.Equal("F9", Shortcuts.NewScene);
                Assert.True(ShortcutManager.HasOverride("New Scene"));

                Assert.False(ShortcutManager.SetShortcut("Open Scene", "F9", out conflict, out error));
                Assert.Equal("New Scene", conflict);
                Assert.Contains("already assigned", error);
                Assert.False(ShortcutManager.SetShortcut("Open Scene", "NotAKey+?", out _, out error));
                Assert.False(ShortcutManager.SetShortcut("Unknown Command", "F9", out _, out error));

                string json = ShortcutManager.SerializeOverrides();
                Assert.Contains("New Scene", json);
                ShortcutManager.ResetDefaults();
                Assert.Equal(originalNewScene, ShortcutManager.GetShortcut("New Scene"));
                ShortcutManager.LoadOverrides(json);
                Assert.Equal("F9", ShortcutManager.GetShortcut("New Scene"));

                ScenePreferences preferences = new ScenePreferences { ShortcutOverridesJson = json };
                string prefJson = ScenePreferencesCodec.Serialize(preferences);
                Assert.True(ScenePreferencesCodec.TryDeserialize(prefJson, out ScenePreferences restored, out error), error);
                Assert.Equal(json, restored.ShortcutOverridesJson);
                EngineRuntimeSettings.Apply(restored);
                Assert.Equal("F9", ShortcutManager.GetShortcut("New Scene"));

                Assert.True(ShortcutManager.SetShortcut("New Scene", string.Empty, out _, out error), error);
                Assert.Equal(string.Empty, ShortcutManager.GetShortcut("New Scene"));
                ShortcutManager.ResetShortcut("New Scene");
                Assert.Equal(originalNewScene, ShortcutManager.GetShortcut("New Scene"));
            }
            finally
            {
                ShortcutManager.ResetDefaults();
            }
        }

        /// <summary>Export/import presets round-trip and reject corrupt JSON.</summary>
        [Fact]
        public void ShortcutManager_ImportExportRoundTrips()
        {
            ShortcutManager.ResetDefaults();
            try
            {
                Assert.True(ShortcutManager.SetShortcut("New Scene", "F9", out _, out _));
                Assert.True(ShortcutManager.SetShortcut("Save", "Cmd+Alt+Shift+6", out _, out _));
                string exported = ShortcutManager.ExportAll();
                Assert.Contains("\"New Scene\": \"F9\"", exported);
                Assert.Contains("\"Open Scene\":", exported);

                ShortcutManager.ResetDefaults();
                Assert.True(ShortcutManager.ImportAll(exported, out string error), error);
                Assert.Equal("F9", ShortcutManager.GetShortcut("New Scene"));
                Assert.Equal("Cmd+Alt+Shift+6", ShortcutManager.GetShortcut("Save"));
                Assert.False(ShortcutManager.ImportAll(string.Empty, out error));
                Assert.False(ShortcutManager.ImportAll("[]", out error));
                Assert.False(ShortcutManager.ImportAll("{bad", out error));
            }
            finally
            {
                ShortcutManager.ResetDefaults();
            }
        }

        /// <summary>Bindings parse/format common keys and modifiers across the catalog.</summary>
        [Fact]
        public void ShortcutBindings_ParseFormatAndReportConflicts()
        {
            Assert.True(ShortcutBinding.TryParse("Cmd+Shift+S", out ShortcutBinding binding));
            Assert.True(binding.Cmd);
            Assert.True(binding.Shift);
            Assert.Equal(ImGuiKey.S, binding.Key);
            Assert.Equal("Cmd+Shift+S", binding.Format());
            Assert.True(ShortcutBinding.TryParse("Ctrl+Alt+Backspace", out binding));
            Assert.True(binding.Ctrl);
            Assert.True(binding.Alt);
            Assert.Equal(ImGuiKey.Backspace, binding.Key);
            Assert.Equal("Ctrl+Alt+Backspace", binding.Format());
            Assert.True(ShortcutBinding.TryParse("Del", out binding));
            Assert.Equal(ImGuiKey.Delete, binding.Key);
            Assert.Equal("Del", binding.Format());
            Assert.True(ShortcutBinding.TryParse("Alt+Down", out binding));
            Assert.Equal(ImGuiKey.DownArrow, binding.Key);
            Assert.Equal("Alt+Down", binding.Format());
            Assert.False(ShortcutBinding.TryParse(string.Empty, out _));
            Assert.False(ShortcutBinding.TryParse("Cmd+", out _));

            ShortcutManager.ResetDefaults();
            try
            {
                ShortcutManager.SetShortcut("Open Scene", "F9", out _, out _);
                ShortcutManager.SetShortcut("Save", "F9", out _, out _);
                // Direct override injection is rejected by SetShortcut; simulate a legacy conflict.
                ShortcutManager.LoadOverrides("{\"Open Scene\":\"F9\",\"Save\":\"F9\"}");
                Assert.True(ShortcutManager.HasConflicts());
                Assert.Equal("Open Scene", ShortcutManager.FindConflict("Save"));
                Assert.Equal("Save", ShortcutManager.FindConflict("Open Scene"));
            }
            finally
            {
                ShortcutManager.ResetDefaults();
            }
        }

        /// <summary>Configured overrides drive menu labels and dispatch keyboard shortcuts to editor actions.</summary>
        [NativeImGuiFact]
        public void ShortcutOverrides_UpdateMenusAndDispatchEditorActions()
        {
            ShortcutManager.ResetDefaults();
            try
            {
                Assert.True(ShortcutManager.SetShortcut("New Scene", "F9", out _, out _));
                List<Alis.Core.Graphic.Platforms.AppMenuGroup> groups = EditorMenuCatalog.BuildGroups(false);
                Alis.Core.Graphic.Platforms.AppMenuItem newScene = groups[1].Items.Find(item => item.ActionId == "New Scene");
                Assert.NotNull(newScene);
                Assert.Equal("F9", newScene.Shortcut);

                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                spaceWork.Editor.Tool = EditorTool.Select;
                ImGuiIoPtr io = ImGui.GetIo();
                io.AddKeyEvent(ImGuiKey.W, true);
                session.RenderWindow(() =>
                {
                    Assert.True(ShortcutManager.ProcessInput(spaceWork));
                });
                io.AddKeyEvent(ImGuiKey.W, false);
                Assert.Equal(EditorTool.Move, spaceWork.Editor.Tool);

                TopMenuAction.SetSpaceWork(spaceWork);
                TopMenuAction.ExecuteMenuAction("Layout: Tall");
                Assert.True(spaceWork.ToolWindows.ConsumeLayoutRequest(out EditorWorkspaceLayout layout));
                Assert.Equal(EditorWorkspaceLayout.Tall, layout);
            }
            finally
            {
                TopMenuAction.SetSpaceWork(null);
                ShortcutManager.ResetDefaults();
            }
        }

        /// <summary>The Shortcuts menu action opens the configuration window and renders its UI.</summary>
        [NativeImGuiFact]
        public void ShortcutsWindow_RendersAndOpensFromMenuAction()
        {
            ShortcutManager.ResetDefaults();
            try
            {
                using NativeImGuiSession session = NativeImGuiSession.Create();
                SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
                TopMenuAction.SetSpaceWork(spaceWork);
                TopMenuAction.ExecuteMenuAction("Shortcuts...");
                Assert.True(spaceWork.ShortcutsWindow.IsOpen);

                ImDrawData drawData = session.RenderWindow(spaceWork.ShortcutsWindow.Render);
                Assert.True(drawData.Valid != 0);
                Assert.True(drawData.TotalVtxCount > 0);

                spaceWork.ShortcutsWindow.Close();
                Assert.False(spaceWork.ShortcutsWindow.IsOpen);
            }
            finally
            {
                TopMenuAction.SetSpaceWork(null);
                ShortcutManager.ResetDefaults();
            }
        }
    }
}
