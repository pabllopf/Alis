using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Windows;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for Unity-style scene object parenting, transform inheritance and hierarchy editing.</summary>
    public class SceneHierarchyTests
    {
        /// <summary>Child transforms and active/visible state inherit from ancestor objects.</summary>
        [Fact]
        public void Resolve_ComposesParentTransformsAndInheritedState()
        {
            SceneDocument scene = new SceneDocument();
            SceneObject parent = new SceneObject
            {
                Id = 1,
                Name = "Parent",
                Position = new Vector2F(100f, 50f),
                Rotation = 90f,
                Scale = new Vector2F(2f, 2f)
            };
            SceneObject child = new SceneObject
            {
                Id = 2,
                Name = "Child",
                ParentId = 1,
                Position = new Vector2F(10f, 0f),
                Rotation = 45f,
                Scale = new Vector2F(0.5f, 0.5f)
            };
            scene.Objects.Add(parent);
            scene.Objects.Add(child);
            scene.NextId = 3;

            SceneWorldTransform world = SceneHierarchy.Resolve(scene, child);
            Assert.Equal(100f, world.Position.X, 3);
            Assert.Equal(70f, world.Position.Y, 3);
            Assert.Equal(135f, world.Rotation, 3);
            Assert.Equal(1f, world.Scale.X, 3);
            Assert.Equal(1f, world.Scale.Y, 3);
            Assert.True(world.Active);
            Assert.True(world.Visible);

            parent.Position = new Vector2F(200f, 50f);
            Assert.Equal(200f, SceneHierarchy.GetWorldPosition(scene, child).X, 3);

            parent.Active = false;
            Assert.False(SceneHierarchy.IsActiveInHierarchy(scene, child));
            parent.Active = true;
            parent.Visible = false;
            Assert.False(SceneHierarchy.IsVisibleInHierarchy(scene, child));
            parent.Visible = true;
            child.Active = false;
            world = SceneHierarchy.Resolve(scene, child);
            Assert.False(world.Active);
            Assert.True(world.Visible);
        }

        /// <summary>Reparenting preserves world transforms and rejects cycles or self-parenting.</summary>
        [Fact]
        public void SetParent_PreservesWorldTransformAndRejectsInvalidParents()
        {
            SceneDocument scene = new SceneDocument();
            SceneObject firstParent = new SceneObject
            {
                Id = 1,
                Name = "First",
                Position = new Vector2F(10f, 20f),
                Rotation = 45f,
                Scale = new Vector2F(1.5f, 1.5f)
            };
            SceneObject secondParent = new SceneObject
            {
                Id = 2,
                Name = "Second",
                Position = new Vector2F(100f, 40f),
                Rotation = 90f,
                Scale = new Vector2F(2f, 2f)
            };
            SceneObject child = new SceneObject
            {
                Id = 3,
                Name = "Child",
                ParentId = firstParent.Id,
                Position = new Vector2F(20f, 0f),
                Rotation = 15f,
                Scale = new Vector2F(0.75f, 0.5f)
            };
            scene.Objects.Add(firstParent);
            scene.Objects.Add(secondParent);
            scene.Objects.Add(child);
            scene.NextId = 4;

            SceneWorldTransform before = SceneHierarchy.Resolve(scene, child);
            Assert.False(SceneHierarchy.CanSetParent(scene, firstParent, child));
            Assert.False(SceneHierarchy.CanSetParent(scene, child, child));
            Assert.True(SceneHierarchy.CanSetParent(scene, child, secondParent));
            Assert.True(SceneHierarchy.SetParent(scene, child, secondParent, true));

            SceneWorldTransform after = SceneHierarchy.Resolve(scene, child);
            Assert.Equal(before.Position.X, after.Position.X, 3);
            Assert.Equal(before.Position.Y, after.Position.Y, 3);
            Assert.Equal(before.Rotation, after.Rotation, 3);
            Assert.Equal(before.Scale.X, after.Scale.X, 3);
            Assert.Equal(before.Scale.Y, after.Scale.Y, 3);
            Assert.Equal(secondParent.Id, child.ParentId);

            Assert.True(SceneHierarchy.SetParent(scene, child, null, true));
            SceneWorldTransform unparented = SceneHierarchy.Resolve(scene, child);
            Assert.Equal(before.Position.X, unparented.Position.X, 3);
            Assert.Equal(before.Position.Y, unparented.Position.Y, 3);
            Assert.Equal(before.Rotation, unparented.Rotation, 3);
            Assert.Equal(before.Scale.X, unparented.Scale.X, 3);
            Assert.Equal(before.Scale.Y, unparented.Scale.Y, 3);
            Assert.Equal(0, child.ParentId);
        }

        /// <summary>Scene serialization round-trips parent identifiers and normalizes corrupt links.</summary>
        [Fact]
        public void SceneDocumentCodec_RoundTripsAndNormalizesParentLinks()
        {
            SceneDocument scene = new SceneDocument();
            scene.Objects.Add(new SceneObject { Id = 1, Name = "Root" });
            scene.Objects.Add(new SceneObject { Id = 2, Name = "Child", ParentId = 1, Position = new Vector2F(15f, 25f) });
            scene.Objects.Add(new SceneObject { Id = 3, Name = "Grandchild", ParentId = 2 });
            scene.NextId = 4;

            string json = SceneDocumentCodec.Serialize(scene);
            Assert.True(SceneDocumentCodec.TryDeserialize(json, out SceneDocument restored));
            Assert.Equal(0, restored.FindObject(1).ParentId);
            Assert.Equal(1, restored.FindObject(2).ParentId);
            Assert.Equal(2, restored.FindObject(3).ParentId);
            Assert.Equal(new Vector2F(15f, 25f), restored.FindObject(2).Position);

            string corrupt = json.Replace("\"ParentId\":1", "\"ParentId\":99");
            Assert.True(SceneDocumentCodec.TryDeserialize(corrupt, out SceneDocument normalized));
            Assert.Equal(0, normalized.FindObject(2).ParentId);
            Assert.Equal(2, normalized.FindObject(3).ParentId);

            SceneDocument cyclic = new SceneDocument();
            cyclic.Objects.Add(new SceneObject { Id = 1, Name = "A", ParentId = 2 });
            cyclic.Objects.Add(new SceneObject { Id = 2, Name = "B", ParentId = 1 });
            SceneHierarchy.NormalizeParents(cyclic);
            Assert.True(cyclic.FindObject(1).ParentId == 0 || cyclic.FindObject(2).ParentId == 0);

            SceneObject geometryChild = restored.FindObject(2);
            restored.FindObject(1).Position = new Vector2F(100f, 200f);
            restored.FindObject(1).Rotation = 180f;
            Vector2F geometryWorld = SceneGeometry.LocalToWorld(restored, geometryChild, Vector2F.Zero);
            Assert.Equal(85f, geometryWorld.X, 3);
            Assert.Equal(175f, geometryWorld.Y, 3);
        }

        /// <summary>EditorState creates children, duplicates subtrees, preserves transforms and deletes descendants.</summary>
        [Fact]
        public void EditorState_ManagesChildHierarchyWithDuplicateDeleteAndUndo()
        {
            EditorState editor = new EditorState();
            editor.Scene.Objects.Clear();
            editor.Scene.NextId = 1;
            editor.SnapEnabled = false;
            SceneObject parent = editor.CreateObject(SceneShapeKind.Empty, new Vector2F(100f, 100f));
            parent.Rotation = 90f;
            SceneObject child = editor.CreateChildObject(parent, SceneShapeKind.Rectangle, "Child",
                new Vector2F(120f, 100f));
            Assert.NotNull(child);
            Assert.Equal(parent.Id, child.ParentId);
            Assert.True(SceneHierarchy.GetWorldPosition(editor.Scene, child).X > 110f);
            Assert.True(editor.SetParent(child, null, true));
            Vector2F worldAfterUnparent = SceneHierarchy.GetWorldPosition(editor.Scene, child);
            Assert.Equal(0, child.ParentId);
            Assert.Equal(120f, worldAfterUnparent.X, 3);
            Assert.Equal(100f, worldAfterUnparent.Y, 3);
            Assert.True(editor.SetParent(child, parent, true));

            int beforeDuplicate = editor.Scene.Objects.Count;
            editor.SelectObject(parent.Id);
            SceneObject parentCopy = editor.DuplicateSelected();
            Assert.NotNull(parentCopy);
            Assert.Equal(beforeDuplicate + 2, editor.Scene.Objects.Count);
            SceneObject childCopy = editor.Scene.Objects.Find(candidate => candidate.ParentId == parentCopy.Id);
            Assert.NotNull(childCopy);
            SceneWorldTransform originalWorld = SceneHierarchy.Resolve(editor.Scene, child);
            SceneWorldTransform copyWorld = SceneHierarchy.Resolve(editor.Scene, childCopy);
            Assert.Equal(originalWorld.Position.X + 16f, copyWorld.Position.X, 3);
            Assert.Equal(originalWorld.Position.Y + 16f, copyWorld.Position.Y, 3);

            editor.SelectObject(parent.Id);
            Assert.True(editor.DeleteSelected());
            Assert.Null(editor.Scene.FindObject(parent.Id));
            Assert.Null(editor.Scene.FindObject(child.Id));
            Assert.NotNull(editor.Scene.FindObject(parentCopy.Id));
            Assert.NotNull(editor.Scene.FindObject(childCopy.Id));
            Assert.True(editor.Undo());
            Assert.NotNull(editor.Scene.FindObject(parent.Id));
        }

        /// <summary>The hierarchy window renders the scene root and nested parent/child rows with collapse arrows.</summary>
        [NativeImGuiFact]
        public void SolutionWindow_RendersNestedHierarchy()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            EditorState editor = spaceWork.Editor;
            editor.Scene.Name = "SampleScene";
            editor.Scene.Objects.Clear();
            editor.Scene.NextId = 1;
            SceneObject parent = editor.CreateObject(SceneShapeKind.Empty, new Vector2F(50f, 50f));
            SceneObject child = editor.CreateChildObject(parent, SceneShapeKind.Rectangle, "Child");
            SolutionWindow window = new SolutionWindow(spaceWork);
            ImDrawData drawData = session.RenderWindow(window.Render);
            Assert.True(drawData.Valid != 0);
            Assert.True(drawData.TotalVtxCount > 0);

            window.SceneRootCollapsed = true;
            ImDrawData collapsedData = session.RenderWindow(window.Render);
            Assert.True(collapsedData.Valid != 0);
            Assert.True(collapsedData.TotalVtxCount > 0);

            Assert.True(window.RevealObject(editor, child.Id));
            Assert.False(window.SceneRootCollapsed);
        }

        /// <summary>
        ///     Clicking the scene root row collapses the object tree and selects the scene so the
        ///     Inspector shows its scene properties instead of the previous object.
        /// </summary>
        [NativeImGuiFact]
        public void SolutionWindow_ClickSceneRoot_CollapsesTreeAndShowsSceneProperties()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            EditorState editor = spaceWork.Editor;
            editor.Scene.Name = "SceneProps";
            editor.Scene.Objects.Clear();
            editor.Scene.NextId = 1;
            SceneObject parent = editor.CreateObject(SceneShapeKind.Empty, new Vector2F(50f, 50f));
            editor.CreateChildObject(parent, SceneShapeKind.Rectangle, "Child");
            editor.SelectObject(parent.Id);
            Assert.NotNull(editor.GetSelectedObject());
            SolutionWindow window = new SolutionWindow(spaceWork);
            session.RenderWindow(window.Render);
            Vector2F sceneCenter = window.LastSceneRootCenter;
            Assert.True(sceneCenter.X > 0f && sceneCenter.Y > 0f);
            Assert.False(window.SceneRootCollapsed);

            ImGuiIoPtr io = ImGui.GetIo();
            io.AddMousePosEvent(sceneCenter.X, sceneCenter.Y);
            session.RenderWindow(window.Render);
            io.AddMouseButtonEvent(0, true);
            session.RenderWindow(window.Render);
            io.AddMouseButtonEvent(0, false);
            session.RenderWindow(window.Render);

            Assert.True(window.SceneRootCollapsed);
            Assert.Equal(0, editor.SelectedCount);
            Assert.Null(editor.GetSelectedObject());
            Assert.True(spaceWork.ToolWindows.IsFocused(EditorToolWindowId.Inspector));
            InspectorWindow inspector = new InspectorWindow(spaceWork);
            ImDrawData inspectorData = session.RenderWindow(inspector.Render);
            Assert.True(inspectorData.Valid != 0);
            Assert.True(inspectorData.TotalVtxCount > 0);

            // Clicking the collapsed scene row again expands the tree while keeping scene selection.
            io.AddMousePosEvent(sceneCenter.X, sceneCenter.Y);
            session.RenderWindow(window.Render);
            io.AddMouseButtonEvent(0, true);
            session.RenderWindow(window.Render);
            io.AddMouseButtonEvent(0, false);
            session.RenderWindow(window.Render);
            Assert.False(window.SceneRootCollapsed);
            Assert.Null(editor.GetSelectedObject());
        }

        /// <summary>The hierarchy window still renders its scene root row for an empty scene.</summary>
        [NativeImGuiFact]
        public void SolutionWindow_EmptyScene_RendersSceneRootRow()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            EditorState editor = spaceWork.Editor;
            editor.Scene.Name = "EmptyScene";
            editor.Scene.Objects.Clear();
            SolutionWindow window = new SolutionWindow(spaceWork);
            ImDrawData drawData = session.RenderWindow(window.Render);
            Assert.True(drawData.Valid != 0);
            Assert.True(drawData.TotalVtxCount > 0);
        }

        /// <summary>The object context menu opens on right click only, never on a normal left click.</summary>
        [NativeImGuiFact]
        public void SolutionWindow_ObjectContextMenu_OpensOnRightClickOnly()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            EditorState editor = spaceWork.Editor;
            editor.Scene.Objects.Clear();
            editor.Scene.NextId = 1;
            editor.CreateObject(SceneShapeKind.Rectangle, new Vector2F(20f, 20f));
            SolutionWindow window = new SolutionWindow(spaceWork);
            session.RenderWindow(window.Render);
            Vector2F rowCenter = window.LastObjectRowCenter;
            Assert.True(rowCenter.X > 0f && rowCenter.Y > 0f);

            ImGuiIoPtr io = ImGui.GetIo();
            io.AddMousePosEvent(rowCenter.X, rowCenter.Y);
            session.RenderWindow(window.Render);
            io.AddMouseButtonEvent(0, true);
            session.RenderWindow(window.Render);
            io.AddMouseButtonEvent(0, false);
            session.RenderWindow(window.Render);
            session.RenderWindow(window.Render);
            Assert.False(window.ObjectContextMenuVisible);

            io.AddMouseButtonEvent(1, true);
            session.RenderWindow(window.Render);
            io.AddMouseButtonEvent(1, false);
            session.RenderWindow(window.Render);
            bool opened = window.ObjectContextMenuVisible;
            for (int i = 0; i < 3 && !opened; i++)
            {
                session.RenderWindow(window.Render);
                opened = window.ObjectContextMenuVisible;
            }

            Assert.True(opened);
        }
    }
}
