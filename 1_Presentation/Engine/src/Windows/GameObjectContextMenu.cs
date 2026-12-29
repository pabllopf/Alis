using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Menus;
using Alis.App.Engine.Shortcut;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     Unity-style GameObject context menu shared by the Scene viewport and the Hierarchy window.
    ///     Contains clipboard, selection, scene-reference, creation, component and transform actions.
    /// </summary>
    internal static class GameObjectContextMenu
    {
        /// <summary>Renders the full GameObject context menu contents for the targeted object.</summary>
        internal static void Render(SpaceWork spaceWork, EditorState editor, SceneObject target)
        {
            if (editor == null || target == null)
            {
                return;
            }

            bool editing = !editor.IsPlaying;
            bool close = false;

            if (Item("Cut", Shortcuts.Cut, editing))
            {
                SelectTarget(editor, target);
                editor.CutSelected();
                close = true;
            }

            if (Item("Copy", Shortcuts.Copy, editing))
            {
                SelectTarget(editor, target);
                editor.CopySelected();
                close = true;
            }

            if (Item("Paste", Shortcuts.Paste, editing && editor.HasClipboard))
            {
                editor.Paste();
                close = true;
            }

            if (ImGui.BeginMenu(Loc.T("Paste Special")))
            {
                if (Item("Paste at View Center", string.Empty, editing && editor.HasClipboard))
                {
                    editor.PasteAtViewCenter();
                    close = true;
                }

                if (Item("Paste at Object Position", string.Empty, editing && editor.HasClipboard))
                {
                    editor.PasteAt(SceneHierarchy.GetWorldPosition(editor.Scene, target));
                    close = true;
                }

                ImGui.EndMenu();
            }

            if (Item("Rename", string.Empty, editing))
            {
                SelectTarget(editor, target);
                if (spaceWork != null)
                {
                    TopMenuAction.SetSpaceWork(spaceWork);
                }

                TopMenuAction.ExecuteMenuAction("Rename");
                close = true;
            }

            if (Item("Duplicate", Shortcuts.Duplicate, editing))
            {
                SelectTarget(editor, target);
                editor.DuplicateSelected();
                close = true;
            }

            if (Item("Delete", Shortcuts.Delete, editing))
            {
                SelectTarget(editor, target);
                editor.DeleteSelected();
                close = true;
            }

            ImGui.Separator();

            if (Item("Select All", Command("A"), true))
            {
                int count = editor.SelectAllObjects();
                editor.SetStatus(Loc.F("Selected {0} objects.", count));
                close = true;
            }

            if (Item("Deselect All", "Shift+D", true))
            {
                editor.DeselectAll();
                editor.SetStatus(Loc.T("Selection cleared."));
                close = true;
            }

            if (Item("Invert Selection", Command("I"), true))
            {
                int count = editor.InvertSelection();
                editor.SetStatus(Loc.F("Selected {0} objects.", count));
                close = true;
            }

            if (Item("Select Same Layer", string.Empty, true))
            {
                SelectTarget(editor, target);
                int count = editor.SelectSameLayer();
                editor.SetStatus(Loc.F("Selected {0} objects.", count));
                close = true;
            }

            if (Item("Select Same Tag", string.Empty, true))
            {
                SelectTarget(editor, target);
                int count = editor.SelectSameTag();
                editor.SetStatus(Loc.F("Selected {0} objects.", count));
                close = true;
            }

            ImGui.Separator();

            if (Item("Find References In Scene", string.Empty, true))
            {
                FindReferences(editor, target);
                close = true;
            }

            ImGui.Separator();

            if (ImGui.BeginMenu(Loc.T("Set Parent")))
            {
                ImGui.BeginDisabled(!editing);
                if (target.ParentId > 0 && ImGui.MenuItem(Loc.T("None") + "##SetParentNone"))
                {
                    editor.SetParent(target, null, true);
                    close = true;
                }

                for (int i = 0; i < editor.Scene.Objects.Count; i++)
                {
                    SceneObject candidate = editor.Scene.Objects[i];
                    if (candidate == null || candidate.Id == target.Id ||
                        !SceneHierarchy.CanSetParent(editor.Scene, target, candidate))
                    {
                        continue;
                    }

                    bool currentParent = target.ParentId == candidate.Id;
                    if (ImGui.MenuItem(candidate.Name + "##SetParent" + candidate.Id, string.Empty, currentParent, true))
                    {
                        editor.SetParent(target, candidate, true);
                        close = true;
                    }
                }

                ImGui.EndDisabled();
                ImGui.EndMenu();
            }

            if (Item("Create Empty", Command("Shift+N"), editing))
            {
                Vector2F targetWorld = SceneHierarchy.GetWorldPosition(editor.Scene, target);
                Vector2F spawn = new Vector2F(targetWorld.X + 32f, targetWorld.Y + 32f);
                editor.CreateObjectNamed(SceneShapeKind.Empty, "Empty", spawn);
                close = true;
            }

            if (Item("Create Empty Child", "Alt+Shift+N", editing))
            {
                editor.CreateChildObject(target, SceneShapeKind.Empty, "Child");
                close = true;
            }

            if (ImGui.BeginMenu(Loc.T("2D Object")))
            {
                close |= RenderShapeItem(editor, "Rectangle", SceneShapeKind.Rectangle, editing);
                close |= RenderShapeItem(editor, "Circle", SceneShapeKind.Circle, editing);
                close |= RenderShapeItem(editor, "Triangle", SceneShapeKind.Triangle, editing);
                close |= RenderShapeItem(editor, "Capsule", SceneShapeKind.Capsule, editing);
                close |= RenderShapeItem(editor, "Line", SceneShapeKind.Line, editing);
                close |= RenderShapeItem(editor, "Polygon", SceneShapeKind.Polygon, editing);
                close |= RenderShapeItem(editor, "Text", SceneShapeKind.Text, editing);
                if (Item("UI Text", string.Empty, editing))
                {
                    editor.CreateObjectNamed(SceneShapeKind.Text, "UI Text");
                    close = true;
                }

                ImGui.EndMenu();
            }

            if (ImGui.BeginMenu(Loc.T("Audio")))
            {
                if (Item("Audio Source", string.Empty, editing))
                {
                    Vector2F targetWorld = SceneHierarchy.GetWorldPosition(editor.Scene, target);
                    Vector2F spawn = new Vector2F(targetWorld.X + 48f, targetWorld.Y);
                    SceneObject source = editor.CreateObjectNamed(SceneShapeKind.Empty, "Audio Source", spawn);
                    if (source != null)
                    {
                        editor.AddAudioClip(source);
                    }

                    close = true;
                }

                if (Item("Add Audio Clip", string.Empty, editing))
                {
                    SelectTarget(editor, target);
                    editor.AddAudioClip(target);
                    close = true;
                }

                ImGui.EndMenu();
            }

            if (ImGui.BeginMenu(Loc.T("UI")))
            {
                if (Item("UI Text", string.Empty, editing))
                {
                    editor.CreateObjectNamed(SceneShapeKind.Text, "UI Text");
                    close = true;
                }

                ImGui.EndMenu();
            }

            if (ImGui.BeginMenu(Loc.T("Rendering")))
            {
                if (Item("Add Renderer", string.Empty, editing && !target.HasComponent(SceneComponentKind.Renderer)))
                {
                    SelectTarget(editor, target);
                    editor.AddComponent(target, SceneComponentKind.Renderer);
                    close = true;
                }

                if (Item("Add Animation Clip", string.Empty, editing))
                {
                    SelectTarget(editor, target);
                    editor.AddAnimationClip(target);
                    close = true;
                }

                if (Item("Add Node Script", string.Empty, editing))
                {
                    SelectTarget(editor, target);
                    editor.EnsureNodeGraph(target);
                    spaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.NodeGraph);
                    close = true;
                }

                ImGui.EndMenu();
            }

            if (ImGui.BeginMenu(Loc.T("Gameplay")))
            {
                close |= RenderBehaviorItem(editor, target, "Player Controller", SceneBehaviorKind.PlayerController,
                    editing);
                close |= RenderBehaviorItem(editor, target, "Patrol", SceneBehaviorKind.Patrol, editing);
                close |= RenderBehaviorItem(editor, target, "Rotator", SceneBehaviorKind.Rotator, editing);
                close |= RenderBehaviorItem(editor, target, "Follow Target", SceneBehaviorKind.FollowTarget,
                    editing);
                close |= RenderBehaviorItem(editor, target, "Oscillator", SceneBehaviorKind.Oscillator, editing);
                close |= RenderBehaviorItem(editor, target, "Trigger Actions", SceneBehaviorKind.TriggerActions,
                    editing);
                ImGui.EndMenu();
            }

            if (ImGui.BeginMenu(Loc.T("Physics 2D")))
            {
                bool hasPhysics = target.HasComponent(SceneComponentKind.Physics2D);
                if (Item("Add Physics 2D", string.Empty, editing && !hasPhysics))
                {
                    SelectTarget(editor, target);
                    editor.AddComponent(target, SceneComponentKind.Physics2D);
                    close = true;
                }

                if (Item("Remove Physics 2D", string.Empty, editing && hasPhysics))
                {
                    SelectTarget(editor, target);
                    editor.RemoveComponent(target, SceneComponentKind.Physics2D);
                    close = true;
                }

                ImGui.EndMenu();
            }

            ImGui.Separator();

            if (Item("Move To View", Command("Alt+F"), editing))
            {
                SelectTarget(editor, target);
                editor.MoveSelectedToView();
                close = true;
            }

            if (Item("Align With View", Command("Shift+F"), editing))
            {
                SelectTarget(editor, target);
                editor.AlignSelectedToView();
                close = true;
            }

            if (Item("Align View to Selected", string.Empty, true))
            {
                SelectTarget(editor, target);
                editor.FrameSelected();
                close = true;
            }

            if (Item("Toggle Active State", "Alt+Shift+A", editing))
            {
                ToggleActiveState(editor, target);
                close = true;
            }

            ImGui.Separator();

            if (Item("Properties...", string.Empty, true))
            {
                SelectTarget(editor, target);
                spaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.Inspector);
                close = true;
            }

            if (close)
            {
                ImGui.CloseCurrentPopup();
            }
        }

        /// <summary>Toggles active state of the target object with an undo snapshot.</summary>
        internal static void ToggleActiveState(EditorState editor, SceneObject target)
        {
            if (editor == null || target == null || editor.IsPlaying)
            {
                return;
            }

            editor.BeforeChange();
            target.Active = !target.Active;
            editor.SetStatus(Loc.F("Toggled active state for {0}.", target.Name));
        }

        /// <summary>
        ///     Selects all scene objects that reference the target through camera follow, joints,
        ///     behaviors/actions or shared assets and returns the reference count.
        /// </summary>
        internal static int FindReferences(EditorState editor, SceneObject target)
        {
            if (editor?.Scene == null || target == null)
            {
                return 0;
            }

            SceneDocument scene = editor.Scene;
            List<SceneObject> matches = new List<SceneObject>();
            bool cameraReference = scene.Camera != null && scene.Camera.FollowObjectId == target.Id;
            for (int i = 0; i < scene.Objects.Count; i++)
            {
                SceneObject candidate = scene.Objects[i];
                if (candidate == null || candidate.Id == target.Id)
                {
                    continue;
                }

                if (ReferencesTarget(candidate, target))
                {
                    AddUnique(matches, candidate);
                }
            }

            for (int i = 0; i < scene.Joints.Count; i++)
            {
                SceneJoint joint = scene.Joints[i];
                if (joint == null)
                {
                    continue;
                }

                int otherId = joint.BodyAId == target.Id
                    ? joint.BodyBId
                    : joint.BodyBId == target.Id
                        ? joint.BodyAId
                        : 0;
                if (otherId == 0)
                {
                    continue;
                }

                SceneObject other = scene.FindObject(otherId);
                if (other != null)
                {
                    AddUnique(matches, other);
                }
            }

            editor.DeselectAll();
            for (int i = 0; i < matches.Count; i++)
            {
                editor.ToggleSelection(matches[i].Id);
            }

            int count = matches.Count + (cameraReference ? 1 : 0);
            editor.SetStatus(count == 0
                ? Loc.T("No references found in the scene.")
                : Loc.F("Found {0} references in the scene.", count));
            return count;
        }

        /// <summary>Creates a 2D primitive from the context menu and returns whether it was clicked.</summary>
        private static bool RenderShapeItem(EditorState editor, string label, SceneShapeKind shape, bool enabled)
        {
            if (!Item(label, string.Empty, enabled))
            {
                return false;
            }

            editor.CreateObject(shape);
            return true;
        }

        /// <summary>Adds a gameplay behavior from the context menu and returns whether it was clicked.</summary>
        private static bool RenderBehaviorItem(EditorState editor, SceneObject target, string label,
            SceneBehaviorKind kind, bool enabled)
        {
            if (!Item(label, string.Empty, enabled))
            {
                return false;
            }

            SelectTarget(editor, target);
            editor.AddBehavior(target, kind);
            return true;
        }

        /// <summary>
        /// Checks whether a scene object references another object through behaviors, actions or assets.
        /// </summary>
        private static bool ReferencesTarget(SceneObject candidate, SceneObject target)
        {
            if (candidate.Behaviors != null)
            {
                for (int i = 0; i < candidate.Behaviors.Count; i++)
                {
                    SceneBehavior behavior = candidate.Behaviors[i];
                    if (behavior == null)
                    {
                        continue;
                    }

                    if (behavior.TargetObjectId == target.Id)
                    {
                        return true;
                    }

                    if (behavior.Actions != null)
                    {
                        for (int a = 0; a < behavior.Actions.Count; a++)
                        {
                            SceneAction action = behavior.Actions[a];
                            if (action != null && action.TargetObjectId == target.Id)
                            {
                                return true;
                            }
                        }
                    }
                }
            }

            if (!string.IsNullOrEmpty(target.TexturePath) &&
                string.Equals(candidate.TexturePath, target.TexturePath, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (target.MaterialId > 0 && candidate.MaterialId == target.MaterialId)
            {
                return true;
            }

            if (target.AnimationClipId > 0 && candidate.AnimationClipId == target.AnimationClipId)
            {
                return true;
            }

            return target.AudioClipId > 0 && candidate.AudioClipId == target.AudioClipId;
        }

        /// <summary>Adds an object to a list only once.</summary>
        private static void AddUnique(List<SceneObject> list, SceneObject candidate)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Id == candidate.Id)
                {
                    return;
                }
            }

            list.Add(candidate);
        }

        /// <summary>Selects only the context-menu target object.</summary>
        private static void SelectTarget(EditorState editor, SceneObject target)
        {
            if (editor != null && target != null)
            {
                editor.SelectObject(target.Id);
            }
        }

        /// <summary>Draws a localized context-menu item with shortcut and enabled state.</summary>
        private static bool Item(string label, string shortcut, bool enabled)
        {
            return ImGui.MenuItem(Loc.T(label), shortcut ?? string.Empty, false, enabled);
        }

        /// <summary>Returns the platform primary shortcut prefix ("Cmd" on macOS, "Ctrl" elsewhere).</summary>
        private static string Command(string key)
        {
            return (OperatingSystem.IsMacOS() ? "Cmd+" : "Ctrl+") + key;
        }
    }
}
