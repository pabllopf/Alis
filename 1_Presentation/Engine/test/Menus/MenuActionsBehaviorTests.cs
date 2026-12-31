using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Menus;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.Platforms;
using Xunit;

namespace Alis.App.Engine.Test.Menus
{
    /// <summary>
    ///     Verifies that the expanded top menus expose real editor operations, multi-selection
    ///     utilities, graphics commands and the new modal-based tools.
    /// </summary>
    public class MenuActionsBehaviorTests
    {
        /// <summary>
        /// Tests that editor menu catalog registers every action and new useful options
        /// </summary>
        [Fact]
        public void EditorMenuCatalog_RegistersEveryActionAndNewUsefulOptions()
        {
            List<AppMenuGroup> groups = EditorMenuCatalog.BuildGroups();
            HashSet<string> registered = new HashSet<string>(TopMenuAction.GetRegisteredActions(), StringComparer.Ordinal);
            int commands = 0;
            foreach (AppMenuGroup group in groups)
            {
                foreach (AppMenuItem item in group.Items)
                {
                    if (item.Separator)
                    {
                        continue;
                    }

                    commands++;
                    Assert.False(string.IsNullOrWhiteSpace(item.ActionId), group.Title + "/" + item.Label);
                    if (!item.ActionId.StartsWith("language:", StringComparison.OrdinalIgnoreCase))
                    {
                        Assert.Contains(item.ActionId, registered);
                    }
                }
            }

            Assert.True(commands >= 115, "Expected expanded menus, found " + commands);
            foreach (string action in new[]
                     {
                         "Revert Scene", "Select Same Layer", "Select Same Tag",
                         "Select Next Object", "Select Previous Object", "Paste at View Center",
                         "Reset Play", "Graphics Settings...", "Graphics Tier", "Rendering", "Zoom In", "Zoom Out",
                         "Reset Zoom", "Toggle Fullscreen", "Toggle VSync", "Show All Tool Windows",
                         "Rectangle", "Circle", "Triangle", "Capsule", "Line", "Polygon", "Text",
                         "UI Text", "Audio Source", "Bring Forward", "Send Backward", "Physics 2D",
                         "Rendering 2D", "Add Audio Clip", "Player Controller", "Patrol", "Rotator",
                         "Follow Target", "Oscillator", "Trigger Actions", "Scene Summary",
                         "Console Command Help"
                     })
            {
                Assert.Contains(action, registered);
            }

            if (EngineBuildInfo.IsDebugBuild)
            {
                Assert.Contains("Load Sample Scene", registered);
                Assert.Contains(groups, group => group.Title == "File" &&
                                                 group.Items.Exists(item => item.ActionId == "Load Sample Scene"));
            }
            Assert.Contains(groups, group => group.Title == "Edit" &&
                                             group.Items.Exists(item => item.ActionId == "Select Same Tag"));
            Assert.Contains(groups, group => group.Title == "View" &&
                                             group.Items.Exists(item => item.ActionId == "Toggle Fullscreen"));
            Assert.Contains(groups, group => group.Title == "GameObject" &&
                                             group.Items.Exists(item => item.ActionId == "Audio Source"));
            Assert.Contains(groups, group => group.Title == "Tools" &&
                                             group.Items.Exists(item => item.ActionId == "Scene Summary"));
        }

        /// <summary>
        /// Tests that editor state supports multi selection rename view lock and history
        /// </summary>
        [Fact]
        public void EditorState_SupportsMultiSelectionRenameViewLockAndHistory()
        {
            EditorState editor = TestEditorScenes.CreateWithSampleScene();
            int total = editor.Scene.Objects.Count;
            Assert.True(total > 1);

            Assert.Equal(total, editor.SelectAllObjects());
            Assert.Equal(total, editor.SelectedCount);
            Assert.Equal(0, editor.InvertSelection());
            Assert.Equal(0, editor.SelectedCount);

            int firstId = editor.Scene.Objects[0].Id;
            editor.SelectObject(firstId);
            Assert.Equal(total - 1, editor.InvertSelection());
            Assert.Equal(total - 1, editor.SelectedCount);

            editor.SelectObject(firstId);
            Assert.True(editor.SelectSameLayer() >= 1);
            Assert.True(editor.IsSelected(firstId));
            Assert.True(editor.SelectSameTag() >= 1);
            Assert.True(editor.IsSelected(firstId));

            editor.SelectObject(firstId);
            SceneObject next = editor.SelectAdjacent(1);
            Assert.NotNull(next);
            Assert.NotEqual(firstId, editor.SelectedObjectId);
            SceneObject previous = editor.SelectAdjacent(-1);
            Assert.NotNull(previous);
            Assert.Equal(firstId, previous.Id);

            editor.SelectAllObjects();
            Vector2F position = editor.Scene.FindObject(firstId).Position;
            Assert.True(editor.NudgeSelected(new Vector2F(8f, 0f)));
            Assert.Equal(position.X + 8f, editor.Scene.FindObject(firstId).Position.X);
            Assert.True(editor.Undo());
            Assert.Equal(position.X, editor.Scene.FindObject(firstId).Position.X);
            Assert.True(editor.Redo());
            Assert.Equal(position.X + 8f, editor.Scene.FindObject(firstId).Position.X);

            Assert.True(editor.RenameObject(firstId, "Renamed Object"));
            Assert.Equal("Renamed Object", editor.Scene.FindObject(firstId).Name);
            Assert.False(editor.RenameObject(firstId, "   "));
            Assert.False(editor.RenameObject(9999, "Missing"));
            editor.SelectObject(firstId);
            Assert.True(editor.AlignSelectedToView());
            Assert.Equal(editor.ViewCenter, editor.Scene.FindObject(firstId).Position);
            Assert.True(editor.MoveSelectedToView());
            Assert.Equal(editor.ViewCenter, editor.Scene.FindObject(firstId).Position);

            editor.SelectObject(firstId);
            editor.ViewLockedToSelected = true;
            editor.Scene.FindObject(firstId).Position = new Vector2F(222f, 333f);
            editor.Tick(0.016f);
            Assert.Equal(222f, editor.ViewCenter.X);
            Assert.Equal(333f, editor.ViewCenter.Y);
            editor.ViewLockedToSelected = false;

            editor.SelectObject(firstId);
            SceneObject second = editor.Scene.Objects[1];
            editor.ToggleSelection(second.Id);
            Assert.Equal(2, editor.SelectedCount);
            Assert.True(editor.IsSelected(second.Id));
            editor.ToggleSelection(second.Id);
            Assert.Equal(1, editor.SelectedCount);
            Assert.True(editor.AlignSelectedToView());

            editor.SelectAllObjects();
            int beforeDuplicate = editor.Scene.Objects.Count;
            SceneObject copy = editor.DuplicateSelected();
            Assert.NotNull(copy);
            Assert.Equal(beforeDuplicate + total, editor.Scene.Objects.Count);
            Assert.Equal(total, editor.SelectedCount);
            Assert.True(editor.DeleteSelected());
            Assert.Equal(beforeDuplicate, editor.Scene.Objects.Count);
            Assert.Equal(0, editor.SelectedCount);

            int undoCount = editor.UndoCount;
            Assert.True(undoCount > 0);
            editor.ClearHistory();
            Assert.Equal(0, editor.UndoCount);
            Assert.Equal(0, editor.RedoCount);
            Assert.False(editor.CanUndo);
            Assert.False(editor.CanRedo);

            editor.SelectAllObjects();
            Assert.True(editor.CopySelected());
            int beforePaste = editor.Scene.Objects.Count;
            editor.DeselectAll();
            SceneObject pasted = editor.Paste();
            Assert.NotNull(pasted);
            Assert.Equal(beforePaste + total, editor.Scene.Objects.Count);
            Assert.Equal(total, editor.SelectedCount);
            Assert.True(editor.Undo());
            Assert.Equal(beforePaste, editor.Scene.Objects.Count);

            editor.SelectObject(firstId);
            editor.ToggleSelection(editor.Scene.Objects[1].Id);
            int beforeCut = editor.Scene.Objects.Count;
            Assert.True(editor.CutSelected());
            Assert.Equal(beforeCut - 2, editor.Scene.Objects.Count);
            editor.SnapEnabled = false;
            editor.ViewCenter = new Vector2F(123.5f, 77.25f);
            SceneObject atView = editor.PasteAtViewCenter();
            Assert.NotNull(atView);
            Assert.Equal(123.5f, atView.Position.X, 3);
            Assert.Equal(77.25f, atView.Position.Y, 3);
        }

        /// <summary>
        /// Tests that top menu actions execute real editor and graphics operations
        /// </summary>
        [Fact]
        public void TopMenuActions_ExecuteRealEditorAndGraphicsOperations()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis_menus_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "Assets", "Sprites"));
            File.WriteAllText(Path.Combine(root, "Assets", "Sprites", "used.png"), "used");
            File.WriteAllText(Path.Combine(root, "Assets", "Sprites", "unused.png"), "unused");
            Engine2DPlatform.SetBrowserOverride(() => false, localAppData: () => root);
            ScenePreferencesStore preferenceStore = new ScenePreferencesStore();
            ScenePreferences previousPreferences = preferenceStore.LoadOrDefault(out _);
            SpaceWork spaceWork = new SpaceWork
            {
                Project = new Project("Menu Test", root, "Local", "now", "1.0.0")
            };
            TopMenuAction.SetSpaceWork(spaceWork);
            try
            {
                EditorState editor = spaceWork.Editor;
                int initialObjects = editor.Scene.Objects.Count;
                TopMenuAction.ExecuteMenuAction("Rectangle");
                Assert.Equal(initialObjects + 1, editor.Scene.Objects.Count);
                Assert.Equal(SceneShapeKind.Rectangle, editor.GetSelectedObject().Shape);

                TopMenuAction.ExecuteMenuAction("UI Text");
                Assert.Equal(SceneShapeKind.Text, editor.GetSelectedObject().Shape);
                Assert.Contains("UI Text", editor.GetSelectedObject().Name);

                int clips = editor.Scene.AudioClips.Count;
                TopMenuAction.ExecuteMenuAction("Audio Source");
                Assert.Equal(clips + 1, editor.Scene.AudioClips.Count);
                SceneObject audioSource = editor.GetSelectedObject();
                Assert.True(audioSource.AudioClipId > 0);

                TopMenuAction.ExecuteMenuAction("Create Empty Child");
                Assert.Equal(SceneShapeKind.Empty, editor.GetSelectedObject().Shape);

                TopMenuAction.ExecuteMenuAction("Physics 2D");
                SceneObject selected = editor.GetSelectedObject();
                Assert.True(selected.PhysicsEnabled);
                TopMenuAction.ExecuteMenuAction("Physics 2D");
                Assert.False(selected.PhysicsEnabled);

                int animations = editor.Scene.AnimationClips.Count;
                TopMenuAction.ExecuteMenuAction("Rendering 2D");
                Assert.Equal(animations + 1, editor.Scene.AnimationClips.Count);
                Assert.True(selected.AnimationClipId > 0);

                TopMenuAction.ExecuteMenuAction("Scripts");
                Assert.NotNull(selected.NodeGraph);
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.NodeGraph));

                int behaviors = selected.Behaviors != null ? selected.Behaviors.Count : 0;
                TopMenuAction.ExecuteMenuAction("Player Controller");
                Assert.NotNull(selected.Behaviors);
                Assert.Equal(behaviors + 1, selected.Behaviors.Count);
                Assert.Equal(SceneBehaviorKind.PlayerController, selected.Behaviors[behaviors].Kind);
                TopMenuAction.ExecuteMenuAction("Follow Target");
                Assert.Equal(SceneBehaviorKind.FollowTarget, selected.Behaviors[selected.Behaviors.Count - 1].Kind);

                editor.ViewCenter = new Vector2F(250f, 260f);
                selected.Position = new Vector2F(1f, 2f);
                selected.Rotation = 45f;
                TopMenuAction.ExecuteMenuAction("Align With View");
                Vector2F alignedWorld = SceneHierarchy.GetWorldPosition(editor.Scene, selected);
                Assert.Equal(250f, alignedWorld.X, 3);
                Assert.Equal(260f, alignedWorld.Y, 3);
                Assert.Equal(0f, SceneHierarchy.GetWorldRotation(editor.Scene, selected), 3);
                selected.Position = new Vector2F(1f, 2f);
                TopMenuAction.ExecuteMenuAction("Move to View");
                Vector2F movedWorld = SceneHierarchy.GetWorldPosition(editor.Scene, selected);
                Assert.Equal(250f, movedWorld.X, 3);
                Assert.Equal(260f, movedWorld.Y, 3);

                int order = selected.Order;
                TopMenuAction.ExecuteMenuAction("Bring Forward");
                Assert.Equal(order + 1, selected.Order);
                TopMenuAction.ExecuteMenuAction("Send Backward");
                Assert.Equal(order, selected.Order);

                TopMenuAction.ExecuteMenuAction("Select All");
                Assert.Equal(editor.Scene.Objects.Count, editor.SelectedCount);
                TopMenuAction.ExecuteMenuAction("Invert Selection");
                Assert.Equal(0, editor.SelectedCount);
                TopMenuAction.ExecuteMenuAction("Select Next Object");
                Assert.Equal(1, editor.SelectedCount);
                TopMenuAction.ExecuteMenuAction("Select Same Layer");
                Assert.True(editor.SelectedCount >= 1);
                TopMenuAction.ExecuteMenuAction("Select Same Tag");
                Assert.True(editor.SelectedCount >= 1);
                TopMenuAction.ExecuteMenuAction("Deselect All");
                Assert.Equal(0, editor.SelectedCount);

                editor.ViewZoom = 1f;
                TopMenuAction.ExecuteMenuAction("Zoom In");
                Assert.True(editor.ViewZoom > 1f);
                TopMenuAction.ExecuteMenuAction("Zoom Out");
                Assert.InRange(editor.ViewZoom, 0.99f, 1.01f);
                TopMenuAction.ExecuteMenuAction("Zoom In");
                TopMenuAction.ExecuteMenuAction("Reset Zoom");
                Assert.Equal(1f, editor.ViewZoom);

                bool grid = editor.ShowGrid;
                TopMenuAction.ExecuteMenuAction("Toggle Grid");
                Assert.NotEqual(grid, editor.ShowGrid);
                TopMenuAction.ExecuteMenuAction("Toggle Grid");
                Assert.Equal(grid, editor.ShowGrid);
                bool snap = editor.SnapEnabled;
                TopMenuAction.ExecuteMenuAction("Toggle Snap");
                Assert.NotEqual(snap, editor.SnapEnabled);
                TopMenuAction.ExecuteMenuAction("Toggle Snap");
                Assert.Equal(snap, editor.SnapEnabled);

                spaceWork.ToolWindows.Hide(EditorToolWindowId.Console);
                Assert.False(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Console));
                TopMenuAction.ExecuteMenuAction("Show All Tool Windows");
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Console));

                TopMenuAction.ExecuteMenuAction("Scene Summary");
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Console));
                Assert.Contains("Scene '", editor.StatusMessage);
                TopMenuAction.ExecuteMenuAction("Console Command Help");
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Console));

                TopMenuAction.ExecuteMenuAction("Undo History");
                TopMenuAction.ExecuteMenuAction("Search");
                TopMenuAction.ExecuteMenuAction("Rename");
                TopMenuAction.ExecuteMenuAction("Find References In Scene");
                Assert.Contains("Select an asset", editor.StatusMessage);
                TopMenuAction.ExecuteMenuAction("Remove Unused Assets");
                Assert.True(File.Exists(Path.Combine(root, "Assets", "Sprites", "unused.png")));

                editor.Play();
                editor.Tick(0.1f);
                Assert.True(editor.IsPlaying);
                Assert.True(editor.RuntimeTime > 0f);
                TopMenuAction.ExecuteMenuAction("Pause");
                Assert.True(editor.IsPaused);
                TopMenuAction.ExecuteMenuAction("Pause");
                Assert.False(editor.IsPaused);
                TopMenuAction.ExecuteMenuAction("Reset Play");
                Assert.False(editor.IsPlaying);
                Assert.False(editor.IsPaused);
                Assert.Equal(0f, editor.RuntimeTime);
                Assert.Null(editor.RuntimeScene);
                TopMenuAction.ExecuteMenuAction("Play");
                editor.Tick(0.1f);
                float frozenTime = editor.RuntimeTime;
                TopMenuAction.ExecuteMenuAction("Stop");
                Assert.True(editor.IsPlaying);
                Assert.True(editor.IsPaused);
                Assert.Equal(frozenTime, editor.RuntimeTime);
                editor.Stop();

                GraphicsRenderOptions graphics = EngineRuntimeSettings.Graphics;
                GraphicsQualityPreset quality = graphics.Quality;
                TopMenuAction.ExecuteMenuAction("Graphics Tier");
                Assert.NotEqual(quality, EngineRuntimeSettings.Graphics.Quality);
                bool grading = EngineRuntimeSettings.Graphics.HasPostProcessing;
                TopMenuAction.ExecuteMenuAction("Rendering");
                Assert.NotEqual(grading, EngineRuntimeSettings.Graphics.HasPostProcessing);
                bool vsync = EngineRuntimeSettings.Graphics.VSync;
                TopMenuAction.ExecuteMenuAction("Toggle VSync");
                Assert.NotEqual(vsync, EngineRuntimeSettings.Graphics.VSync);
                bool fullscreen = EngineRuntimeSettings.Graphics.Fullscreen;
                TopMenuAction.ExecuteMenuAction("Toggle Fullscreen");
                Assert.NotEqual(fullscreen, EngineRuntimeSettings.Graphics.Fullscreen);
                TopMenuAction.ExecuteMenuAction("Graphics Settings...");
                Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Settings));
            }
            finally
            {
                TopMenuAction.SetSpaceWork(null);
                try
                {
                    preferenceStore.Save(previousPreferences, out _);
                }
                catch
                {
                    // Best-effort preference restoration for parallel test hosts.
                }

                EngineRuntimeSettings.ResetAll();
                Engine2DPlatform.ResetOverrides();
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }
    }
}
