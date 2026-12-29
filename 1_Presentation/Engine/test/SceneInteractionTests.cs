// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SceneInteractionTests.cs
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
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Windows;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Tests for scene viewport mouse interaction: left-click selection and Inspector reveal,
    ///     right-click context menu options and object-targeted context actions.
    /// </summary>
    public class SceneInteractionTests
    {
        /// <summary>
        /// Renders the scene frame using the specified session
        /// </summary>
        /// <param name="session">The session</param>
        /// <param name="window">The window</param>
        private static void RenderSceneFrame(NativeImGuiSession session, SceneWindow window)
        {
            session.BeginFrame();
            ImGui.SetNextWindowPos(new Vector2F(0f, 0f));
            ImGui.SetNextWindowSize(new Vector2F(900f, 650f));
            window.Render();
            session.RenderFrame();
        }

        /// <summary>
        /// Creates the view using the specified window
        /// </summary>
        /// <param name="window">The window</param>
        /// <param name="editor">The editor</param>
        /// <returns>The scene view</returns>
        private static SceneView CreateView(SceneWindow window, EditorState editor)
        {
            return new SceneView
            {
                Origin = window.LastCanvasOrigin,
                Size = window.LastCanvasSize,
                Center = editor.ViewCenter,
                Zoom = editor.ViewZoom
            };
        }

        /// <summary>
        /// Scenes the window left click selects object and reveals inspector
        /// </summary>
        [NativeImGuiFact]
        public void SceneWindow_LeftClickSelectsObjectAndRevealsInspector()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            EditorState editor = spaceWork.Editor;
            editor.Scene.Objects.Clear();
            SceneObject target = editor.CreateObject(SceneShapeKind.Rectangle, new Vector2F(640f, 360f));
            target.Size = new Vector2F(120f, 80f);
            editor.DeselectAll();
            editor.FrameSceneRequested = false;
            spaceWork.ToolWindows.Hide(EditorToolWindowId.Inspector);
            SceneWindow window = new SceneWindow(spaceWork);

            RenderSceneFrame(session, window);
            RenderSceneFrame(session, window);
            Assert.False(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Inspector));
            Assert.Equal(0, editor.SelectedObjectId);

            SceneView view = CreateView(window, editor);
            Vector2F screenPoint = view.WorldToScreen(target.Position);
            ImGuiIoPtr io = ImGui.GetIo();
            io.AddMousePosEvent(screenPoint.X, screenPoint.Y);
            RenderSceneFrame(session, window);
            RenderSceneFrame(session, window);
            io.AddMouseButtonEvent(0, true);
            RenderSceneFrame(session, window);
            io.AddMouseButtonEvent(0, false);
            RenderSceneFrame(session, window);

            Assert.Equal(target.Id, editor.SelectedObjectId);
            Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Inspector));
        }

        /// <summary>
        /// Scenes the window right click shows context menu and actions target clicked object
        /// </summary>
        [NativeImGuiFact]
        public void SceneWindow_RightClickShowsContextMenuAndActionsTargetClickedObject()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            EditorState editor = spaceWork.Editor;
            editor.Scene.Objects.Clear();
            SceneObject selected = editor.CreateObject(SceneShapeKind.Rectangle, new Vector2F(320f, 300f));
            selected.Size = new Vector2F(100f, 70f);
            SceneObject clicked = editor.CreateObject(SceneShapeKind.Rectangle, new Vector2F(840f, 460f));
            clicked.Size = new Vector2F(100f, 70f);
            editor.SelectObject(selected.Id);
            editor.FrameSceneRequested = false;
            SceneWindow window = new SceneWindow(spaceWork);

            RenderSceneFrame(session, window);
            RenderSceneFrame(session, window);
            SceneView view = CreateView(window, editor);
            Vector2F screenPoint = view.WorldToScreen(clicked.Position);
            ImGuiIoPtr io = ImGui.GetIo();
            io.AddMousePosEvent(screenPoint.X, screenPoint.Y);
            RenderSceneFrame(session, window);
            RenderSceneFrame(session, window);
            io.AddMouseButtonEvent(1, true);
            RenderSceneFrame(session, window);

            Assert.Equal(selected.Id, editor.SelectedObjectId);
            Assert.Equal(clicked.Id, window.ContextMenuObjectId);
            Assert.True(window.IsObjectContextMenuOpen);

            io.AddMouseButtonEvent(1, false);
            RenderSceneFrame(session, window);

            int beforeFrame = editor.Scene.Objects.Count;
            window.FrameContextObject(editor);
            Assert.Equal(clicked.Id, editor.SelectedObjectId);
            Assert.True(editor.FrameSelectedRequested);

            window.DuplicateContextObject(editor);
            Assert.Equal(beforeFrame + 1, editor.Scene.Objects.Count);
            Assert.NotNull(editor.GetSelectedObject());
            Assert.NotEqual(clicked.Id, editor.SelectedObjectId);
            Assert.NotEqual(selected.Id, editor.SelectedObjectId);

            window.DeleteContextObject(editor);
            Assert.Equal(beforeFrame, editor.Scene.Objects.Count);
            Assert.Null(editor.Scene.FindObject(clicked.Id));
            Assert.NotNull(editor.Scene.FindObject(selected.Id));
        }

        /// <summary>
        ///     GameObject context-menu actions support pasting at a position, scene reference search,
        ///     active toggling with undo, and hierarchy selection revealing Inspector components.
        /// </summary>
        [NativeImGuiFact]
        public void GameObjectContextMenu_ActionsWorkAndHierarchySelectionRevealsInspector()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            EditorState editor = spaceWork.Editor;
            editor.Scene.Objects.Clear();
            SceneObject target = editor.CreateObject(SceneShapeKind.Rectangle, new Vector2F(200f, 200f));
            SceneObject follower = editor.CreateObject(SceneShapeKind.Circle, new Vector2F(420f, 200f));
            follower.Behaviors.Add(new SceneBehavior
            {
                Kind = SceneBehaviorKind.FollowTarget,
                TargetObjectId = target.Id
            });

            editor.SelectObject(target.Id);
            editor.SnapEnabled = false;
            Assert.True(editor.CopySelected());
            SceneObject pasted = editor.PasteAt(new Vector2F(640f, 360f));
            Assert.NotNull(pasted);
            Assert.Equal(640f, pasted.Position.X);
            Assert.Equal(360f, pasted.Position.Y);

            editor.DeselectAll();
            int references = GameObjectContextMenu.FindReferences(editor, target);
            Assert.True(references >= 1);
            Assert.True(editor.IsSelected(follower.Id));
            Assert.Contains("references", editor.StatusMessage);

            bool active = target.Active;
            GameObjectContextMenu.ToggleActiveState(editor, target);
            Assert.NotEqual(active, target.Active);
            Assert.True(editor.Undo());
            Assert.Equal(active, editor.Scene.FindObject(target.Id).Active);

            spaceWork.ToolWindows.Hide(EditorToolWindowId.Inspector);
            SolutionWindow hierarchy = new SolutionWindow(spaceWork);
            hierarchy.SelectHierarchyObject(editor, follower);
            Assert.Equal(follower.Id, editor.SelectedObjectId);
            Assert.True(spaceWork.ToolWindows.IsVisible(EditorToolWindowId.Inspector));
            ImDrawData inspectorData = session.RenderWindow(spaceWork.InspectorWindow.Render);
            Assert.True(inspectorData.Valid != 0);
            Assert.True(inspectorData.TotalVtxCount > 0);
        }
    }
}
