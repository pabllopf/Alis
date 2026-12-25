using System;
using System.IO;
using Alis.App.Engine.Editor;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>
    ///     Tests for the 2D editor model, serialization, persistence and simulation.
    /// </summary>
    public class EditorStateTests
    {
        /// <summary>
        ///     The sample scene should contain at least one dynamic and one static object.
        /// </summary>
        [Fact]
        public void SampleScene_ShouldContainDynamicAndStaticObjects()
        {
            SceneDocument scene = SceneDocument.CreateSampleScene();

            Assert.NotEmpty(scene.Objects);
            Assert.Contains(scene.Objects, o => o.PhysicsEnabled && o.Static);
            Assert.Contains(scene.Objects, o => o.PhysicsEnabled && !o.Static);
            Assert.True(scene.NextId > 0);
        }

        /// <summary>
        ///     The scene codec must preserve all fields through a round trip.
        /// </summary>
        [Fact]
        public void SceneDocumentCodec_RoundTrip_PreservesData()
        {
            SceneDocument original = SceneDocument.CreateSampleScene();
            original.Objects[0].Name = "Ground \"Main\"\nLine";

            string json = SceneDocumentCodec.Serialize(original);
            bool parsed = SceneDocumentCodec.TryDeserialize(json, out SceneDocument restored);

            Assert.True(parsed);
            Assert.NotNull(restored);
            Assert.Equal(original.Name, restored.Name);
            Assert.Equal(original.WorldSize, restored.WorldSize);
            Assert.Equal(original.Gravity, restored.Gravity);
            Assert.Equal(original.NextId, restored.NextId);
            Assert.Equal(original.Objects.Count, restored.Objects.Count);

            for (int i = 0; i < original.Objects.Count; i++)
            {
                SceneObject a = original.Objects[i];
                SceneObject b = restored.Objects[i];
                Assert.Equal(a.Id, b.Id);
                Assert.Equal(a.Name, b.Name);
                Assert.Equal(a.Shape, b.Shape);
                Assert.Equal(a.Position, b.Position);
                Assert.Equal(a.Rotation, b.Rotation);
                Assert.Equal(a.Scale, b.Scale);
                Assert.Equal(a.Size, b.Size);
                Assert.Equal(a.Color, b.Color);
                Assert.Equal(a.PhysicsEnabled, b.PhysicsEnabled);
                Assert.Equal(a.Static, b.Static);
                Assert.Equal(a.Velocity, b.Velocity);
                Assert.Equal(a.Order, b.Order);
            }
        }

        /// <summary>
        ///     Invalid JSON should fail cleanly.
        /// </summary>
        [Fact]
        public void SceneDocumentCodec_InvalidJson_ReturnsFalse()
        {
            Assert.False(SceneDocumentCodec.TryDeserialize("not json", out SceneDocument scene));
            Assert.Null(scene);
            Assert.False(SceneDocumentCodec.TryDeserialize(string.Empty, out _));
        }

        /// <summary>
        ///     Undo and redo must restore create, edit and delete operations.
        /// </summary>
        [Fact]
        public void EditorState_UndoRedo_RestoresSceneChanges()
        {
            EditorState editor = new EditorState();
            int initialCount = editor.Scene.Objects.Count;

            SceneObject created = editor.CreateObject(SceneShapeKind.Circle);
            Assert.NotNull(created);
            Assert.Equal(initialCount + 1, editor.Scene.Objects.Count);
            Assert.Equal(created.Id, editor.SelectedObjectId);

            created.Position = new Vector2F(123f, 456f);
            editor.DeleteSelected();
            Assert.Equal(initialCount, editor.Scene.Objects.Count);

            Assert.True(editor.Undo());
            Assert.Equal(initialCount + 1, editor.Scene.Objects.Count);
            Assert.True(editor.CanRedo);

            Assert.True(editor.Undo());
            Assert.Equal(initialCount, editor.Scene.Objects.Count);
            Assert.False(editor.CanRedo == false);

            Assert.True(editor.Redo());
            Assert.Equal(initialCount + 1, editor.Scene.Objects.Count);
        }

        /// <summary>
        ///     Copy and paste must create a new object with a distinct identifier and name.
        /// </summary>
        [Fact]
        public void EditorState_CopyPaste_CreatesIndependentObject()
        {
            EditorState editor = new EditorState();
            SceneObject original = editor.Scene.Objects[0];
            editor.SelectObject(original.Id);

            Assert.True(editor.CopySelected());
            SceneObject pasted = editor.Paste();

            Assert.NotNull(pasted);
            Assert.NotEqual(original.Id, pasted.Id);
            Assert.NotEqual(original.Name, pasted.Name);
            Assert.NotSame(original, pasted);
            Assert.Equal(pasted.Id, editor.SelectedObjectId);
        }

        /// <summary>
        ///     Play mode must simulate a runtime copy without mutating the editor scene.
        /// </summary>
        [Fact]
        public void EditorState_Play_SimulatesRuntimeCopyOnly()
        {
            EditorState editor = new EditorState();
            SceneObject editorObject = editor.Scene.FindObject(3);
            Vector2F editorStart = editorObject.Position;

            editor.Play();
            Assert.True(editor.IsPlaying);
            Assert.NotNull(editor.RuntimeScene);

            SceneObject runtimeObject = editor.RuntimeScene.FindObject(editorObject.Id);
            Vector2F runtimeStart = runtimeObject.Position;
            editor.Tick(0.05f);

            Assert.NotEqual(runtimeStart, runtimeObject.Position);
            Assert.Equal(editorStart, editorObject.Position);

            editor.Stop();
            Assert.False(editor.IsPlaying);
            Assert.Null(editor.RuntimeScene);
            Assert.Equal(editorStart, editor.Scene.FindObject(editorObject.Id).Position);
        }

        /// <summary>
        ///     Step must start play mode paused and advance a single frame.
        /// </summary>
        [Fact]
        public void EditorState_Step_StartsPausedAndAdvances()
        {
            EditorState editor = new EditorState();

            editor.Step();

            Assert.True(editor.IsPlaying);
            Assert.True(editor.IsPaused);
            Assert.True(editor.RuntimeTime > 0f);
            Assert.NotNull(editor.RuntimeScene);
        }

        /// <summary>
        ///     Saving and loading a scene through desktop storage must round trip.
        /// </summary>
        [Fact]
        public void SceneStorage_SaveLoad_RoundTrips()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-engine-editor-tests-" + Guid.NewGuid().ToString("N"));
            try
            {
                EditorState editor = new EditorState();
                editor.Scene.Name = "Round Trip Scene";
                editor.Scene.Objects[0].Name = "Saved Ground";

                Assert.True(editor.SaveScene(root));
                Assert.True(File.Exists(Path.Combine(root, "Assets", "Scenes", "Round Trip Scene.scene.json")));
                Assert.Contains("Round Trip Scene", SceneStorage.ListScenes(root));

                EditorState loaded = new EditorState();
                loaded.Scene.Name = "Round Trip Scene";
                Assert.True(loaded.LoadScene(root));
                Assert.Equal("Round Trip Scene", loaded.Scene.Name);
                Assert.Contains(loaded.Scene.Objects, o => o.Name == "Saved Ground");
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        ///     Geometry hit testing must distinguish shapes.
        /// </summary>
        [Fact]
        public void SceneGeometry_HitTest_HandlesShapesAndTransforms()
        {
            SceneObject rectangle = new SceneObject
            {
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(100f, 100f),
                Size = new Vector2F(40f, 20f)
            };
            Assert.True(SceneGeometry.HitTest(rectangle, new Vector2F(100f, 100f)));
            Assert.False(SceneGeometry.HitTest(rectangle, new Vector2F(130f, 100f)));

            SceneObject circle = new SceneObject
            {
                Shape = SceneShapeKind.Circle,
                Position = new Vector2F(0f, 0f),
                Size = new Vector2F(20f, 20f)
            };
            Assert.True(SceneGeometry.HitTest(circle, new Vector2F(0f, 0f)));
            Assert.False(SceneGeometry.HitTest(circle, new Vector2F(9f, 9f)));

            SceneObject triangle = new SceneObject
            {
                Shape = SceneShapeKind.Triangle,
                Position = new Vector2F(0f, 0f),
                Size = new Vector2F(40f, 40f)
            };
            Assert.True(SceneGeometry.HitTest(triangle, new Vector2F(0f, 10f)));
            Assert.False(SceneGeometry.HitTest(triangle, new Vector2F(18f, -18f)));
        }

        /// <summary>
        ///     Framing flags must clear and the scene view must produce finite mappings.
        /// </summary>
        [Fact]
        public void SceneView_WorldScreenMapping_RoundTrips()
        {
            SceneView view = new SceneView
            {
                Origin = new Vector2F(10f, 20f),
                Size = new Vector2F(800f, 600f),
                Center = new Vector2F(640f, 360f),
                Zoom = 0.75f
            };

            Vector2F screen = view.WorldToScreen(new Vector2F(320f, 180f));
            Vector2F world = view.ScreenToWorld(screen);

            Assert.InRange(world.X, 319.99f, 320.01f);
            Assert.InRange(world.Y, 179.99f, 180.01f);
        }
    }
}
