using System;
using System.IO;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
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
            Assert.Contains(scene.Objects, o => o.Shape == SceneShapeKind.Line);
            Assert.Contains(scene.Objects, o => o.Shape == SceneShapeKind.Polygon);
            Assert.Contains(scene.Objects, o => o.Shape == SceneShapeKind.Text);
            Assert.Contains(scene.Objects, o => !string.IsNullOrEmpty(o.TexturePath));
            Assert.Contains(scene.Objects, o => o.IsTrigger);
            Assert.Contains(scene.Objects, o => o.Density > 0f);
            Assert.NotEmpty(scene.Joints);
            Assert.Contains(scene.Joints, j => j.Kind == SceneJointKind.Distance);
            Assert.Contains(scene.Joints, j => j.Kind == SceneJointKind.Revolute);
            Assert.NotEmpty(scene.AnimationClips);
            Assert.Contains(scene.AnimationClips, c => c.Frames.Count >= 4 && c.Events.Count > 0);
            Assert.NotEmpty(scene.AudioClips);
            Assert.Contains(scene.AudioClips, c => c.Loop);
            Assert.Contains(scene.Objects, o => o.AnimationClipId > 0);
            Assert.Contains(scene.Objects, o => o.AudioClipId > 0);
            Assert.Contains(scene.Objects, o => o.Name == "Player" && o.Behaviors.Count > 0);
            Assert.Contains(scene.Objects, o => o.Name == "Patrol Drone" && o.Behaviors.Count > 0);
            Assert.NotNull(scene.Camera);
            Assert.True(scene.Camera.Enabled);
            Assert.True(scene.Camera.Zoom > 0f);
            Assert.True(scene.NextJointId > 1);
            Assert.True(scene.NextAnimationClipId > 1);
            Assert.True(scene.NextAudioClipId > 1);
            Assert.True(scene.NextId > 0);
        }

        /// <summary>
        ///     The PNG loader must decode the embedded sprite-sheet asset.
        /// </summary>
        [Fact]
        public void TextureImageLoader_LoadPngSpriteSheet_ReturnsRgbaPixels()
        {
            string directory = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(directory) && !File.Exists(Path.Combine(directory, "alis.slnx")))
            {
                directory = Directory.GetParent(directory)?.FullName;
            }

            Assert.False(string.IsNullOrEmpty(directory));
            string assetPath = Path.Combine(directory, "1_Presentation", "Engine", "src", "Assets", "Sprites", "Engine_hero_sheet.png");
            Image image = TextureImageLoader.LoadFile(assetPath);

            Assert.Equal(128, image.Width);
            Assert.Equal(32, image.Height);
            Assert.Equal(128 * 32 * 4, image.Data.Length);
            bool hasOpaquePixel = false;
            for (int i = 3; i < image.Data.Length; i += 4)
            {
                if (image.Data[i] == 255)
                {
                    hasOpaquePixel = true;
                    break;
                }
            }

            Assert.True(hasOpaquePixel);
        }

        /// <summary>
        /// Tests that texture image loader load jpeg photo decodes baseline
        /// </summary>
        [Fact]
        public void TextureImageLoader_LoadJpegPhoto_DecodesBaseline()
        {
            string directory = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(directory) && !File.Exists(Path.Combine(directory, "alis.slnx")))
            {
                directory = Directory.GetParent(directory)?.FullName;
            }

            Assert.False(string.IsNullOrEmpty(directory));
            string assetPath = Path.Combine(directory, "1_Presentation", "Engine", "src", "Assets", "Photos", "Engine_photo.jpg");
            Image image = TextureImageLoader.LoadFile(assetPath);

            Assert.Equal(384, image.Width);
            Assert.Equal(384, image.Height);
            Assert.Equal(384 * 384 * 4, image.Data.Length);
            bool hasColor = false;
            bool hasOpaque = false;
            for (int i = 0; i < image.Data.Length; i += 4)
            {
                if (image.Data[i + 3] == 255)
                {
                    hasOpaque = true;
                }

                if (image.Data[i] != image.Data[i + 1] || image.Data[i + 1] != image.Data[i + 2])
                {
                    hasColor = true;
                }
            }

            Assert.True(hasOpaque);
            Assert.True(hasColor);
        }

        /// <summary>
        ///     The PNG loader must decode sub-byte palette images used by application icons.
        /// </summary>
        [Fact]
        public void TextureImageLoader_LoadPalettePng_DecodesFourBitDepth()
        {
            string directory = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(directory) && !File.Exists(Path.Combine(directory, "alis.slnx")))
            {
                directory = Directory.GetParent(directory)?.FullName;
            }

            Assert.False(string.IsNullOrEmpty(directory));
            string assetPath = Path.Combine(directory, "1_Presentation", "Engine", "src", "Assets", "Logo", "Engine_app.png");
            Image image = TextureImageLoader.LoadFile(assetPath);

            Assert.Equal(512, image.Width);
            Assert.Equal(512, image.Height);
            Assert.Equal(512 * 512 * 4, image.Data.Length);
            bool hasTransparent = false;
            for (int i = 3; i < image.Data.Length; i += 4)
            {
                if (image.Data[i] < 255)
                {
                    hasTransparent = true;
                    break;
                }
            }

            Assert.True(hasTransparent);
        }

        /// <summary>
        ///     Sprite-sheet UVs must follow columns, rows, frame index and flips.
        /// </summary>
        [Fact]
        public void SceneRenderer_GetSpriteUV_UsesSheetFrameAndFlips()
        {
            SceneObject sprite = new SceneObject
            {
                SpriteColumns = 4,
                SpriteRows = 2,
                SpriteFrame = 5
            };

            SceneRenderer.GetSpriteUV(sprite, out float u0, out float v0, out float u1, out float v1);
            Assert.Equal(0.25f, u0, 4);
            Assert.Equal(0.5f, u1, 4);
            Assert.Equal(0.5f, v0, 4);
            Assert.Equal(1f, v1, 4);

            sprite.FlipX = true;
            sprite.FlipY = true;
            SceneRenderer.GetSpriteUV(sprite, out u0, out v0, out u1, out v1);
            Assert.Equal(0.5f, u0, 4);
            Assert.Equal(0.25f, u1, 4);
            Assert.Equal(1f, v0, 4);
            Assert.Equal(0.5f, v1, 4);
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
            Assert.Equal(original.NextJointId, restored.NextJointId);
            Assert.Equal(original.NextAnimationClipId, restored.NextAnimationClipId);
            Assert.Equal(original.NextAudioClipId, restored.NextAudioClipId);
            Assert.Equal(original.AudioListenerPosition, restored.AudioListenerPosition);
            Assert.NotNull(restored.Camera);
            Assert.Equal(original.Camera.Enabled, restored.Camera.Enabled);
            Assert.Equal(original.Camera.Position, restored.Camera.Position);
            Assert.Equal(original.Camera.Zoom, restored.Camera.Zoom, 4);
            Assert.Equal(original.Camera.FollowObjectId, restored.Camera.FollowObjectId);
            Assert.Equal(original.Camera.FollowOffset, restored.Camera.FollowOffset);
            Assert.Equal(original.Camera.Smoothing, restored.Camera.Smoothing, 4);
            Assert.Equal(original.Camera.ClampToWorld, restored.Camera.ClampToWorld);
            Assert.Equal(original.Objects.Count, restored.Objects.Count);
            Assert.Equal(original.Joints.Count, restored.Joints.Count);
            Assert.Equal(original.AnimationClips.Count, restored.AnimationClips.Count);
            Assert.Equal(original.AudioClips.Count, restored.AudioClips.Count);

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
                Assert.Equal(a.IsTrigger, b.IsTrigger);
                Assert.Equal(a.Density, b.Density, 4);
                Assert.Equal(a.FixedRotation, b.FixedRotation);
                Assert.Equal(a.Velocity, b.Velocity);
                Assert.Equal(a.Order, b.Order);
                Assert.Equal(a.Layer, b.Layer);
                Assert.Equal(a.TexturePath, b.TexturePath);
                Assert.Equal(a.SpriteColumns, b.SpriteColumns);
                Assert.Equal(a.SpriteRows, b.SpriteRows);
                Assert.Equal(a.SpriteFrame, b.SpriteFrame);
                Assert.Equal(a.FlipX, b.FlipX);
                Assert.Equal(a.FlipY, b.FlipY);
                Assert.Equal(a.LineThickness, b.LineThickness, 4);
                Assert.Equal(a.PolygonSides, b.PolygonSides);
                Assert.Equal(a.Text, b.Text);
                Assert.Equal(a.FontSize, b.FontSize, 4);
                Assert.Equal(a.AnimationClipId, b.AnimationClipId);
                Assert.Equal(a.AnimationAutoPlay, b.AnimationAutoPlay);
                Assert.Equal(a.AnimationSpeed, b.AnimationSpeed, 4);
                Assert.Equal(a.AudioClipId, b.AudioClipId);
                Assert.Equal(a.AudioEnabled, b.AudioEnabled);
                Assert.Equal(a.AudioSpatial, b.AudioSpatial);
                Assert.Equal(a.AudioPlayOnStart, b.AudioPlayOnStart);
                Assert.Equal(a.AudioVolume, b.AudioVolume, 4);
                Assert.Equal(a.AudioMaxDistance, b.AudioMaxDistance, 4);
                Assert.Equal(a.Behaviors.Count, b.Behaviors.Count);
                for (int k = 0; k < a.Behaviors.Count; k++)
                {
                    SceneBehavior ba = a.Behaviors[k];
                    SceneBehavior bb = b.Behaviors[k];
                    Assert.Equal(ba.Name, bb.Name);
                    Assert.Equal(ba.Kind, bb.Kind);
                    Assert.Equal(ba.Enabled, bb.Enabled);
                    Assert.Equal(ba.Speed, bb.Speed, 4);
                    Assert.Equal(ba.JumpSpeed, bb.JumpSpeed, 4);
                    Assert.Equal(ba.Range, bb.Range, 4);
                    Assert.Equal(ba.Frequency, bb.Frequency, 4);
                    Assert.Equal(ba.TargetObjectId, bb.TargetObjectId);
                    Assert.Equal(ba.Actions.Count, bb.Actions.Count);
                    for (int m = 0; m < ba.Actions.Count; m++)
                    {
                        SceneAction aa = ba.Actions[m];
                        SceneAction ab = bb.Actions[m];
                        Assert.Equal(aa.Kind, ab.Kind);
                        Assert.Equal(aa.TargetObjectId, ab.TargetObjectId);
                        Assert.Equal(aa.ClipId, ab.ClipId);
                        Assert.Equal(aa.Value, ab.Value);
                        Assert.Equal(aa.BoolValue, ab.BoolValue);
                    }
                }
            }

            for (int i = 0; i < original.Joints.Count; i++)
            {
                SceneJoint a = original.Joints[i];
                SceneJoint b = restored.Joints[i];
                Assert.Equal(a.Id, b.Id);
                Assert.Equal(a.Name, b.Name);
                Assert.Equal(a.Kind, b.Kind);
                Assert.Equal(a.BodyAId, b.BodyAId);
                Assert.Equal(a.BodyBId, b.BodyBId);
                Assert.Equal(a.Enabled, b.Enabled);
                Assert.Equal(a.CollideConnected, b.CollideConnected);
                Assert.Equal(a.AnchorA, b.AnchorA);
                Assert.Equal(a.AnchorB, b.AnchorB);
                Assert.Equal(a.Frequency, b.Frequency, 4);
                Assert.Equal(a.DampingRatio, b.DampingRatio, 4);
                Assert.Equal(a.MotorEnabled, b.MotorEnabled);
                Assert.Equal(a.MotorSpeed, b.MotorSpeed, 4);
                Assert.Equal(a.MaxMotorTorque, b.MaxMotorTorque, 4);
            }

            for (int i = 0; i < original.AnimationClips.Count; i++)
            {
                SceneAnimationClip a = original.AnimationClips[i];
                SceneAnimationClip b = restored.AnimationClips[i];
                Assert.Equal(a.Id, b.Id);
                Assert.Equal(a.Name, b.Name);
                Assert.Equal(a.Frames, b.Frames);
                Assert.Equal(a.FramesPerSecond, b.FramesPerSecond, 4);
                Assert.Equal(a.Loop, b.Loop);
                Assert.Equal(a.Events.Count, b.Events.Count);
                for (int e = 0; e < a.Events.Count; e++)
                {
                    Assert.Equal(a.Events[e].Frame, b.Events[e].Frame);
                    Assert.Equal(a.Events[e].Name, b.Events[e].Name);
                    Assert.Equal(a.Events[e].AudioClipId, b.Events[e].AudioClipId);
                }
            }

            for (int i = 0; i < original.AudioClips.Count; i++)
            {
                SceneAudioClip a = original.AudioClips[i];
                SceneAudioClip b = restored.AudioClips[i];
                Assert.Equal(a.Id, b.Id);
                Assert.Equal(a.Name, b.Name);
                Assert.Equal(a.Resource, b.Resource);
                Assert.Equal(a.Bus, b.Bus);
                Assert.Equal(a.Loop, b.Loop);
                Assert.Equal(a.BaseVolume, b.BaseVolume, 4);
                Assert.Equal(a.CooldownSeconds, b.CooldownSeconds, 4);
                Assert.Equal(a.MaxInstances, b.MaxInstances);
                Assert.Equal(a.Priority, b.Priority);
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
            EditorState editor = TestEditorScenes.CreateWithSampleScene();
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
            EditorState editor = TestEditorScenes.CreateWithSampleScene();
            SceneObject editorObject = editor.Scene.FindObject(3);
            Vector2F editorStart = editorObject.Position;

            editor.Play();
            Assert.True(editor.IsPlaying);
            Assert.NotNull(editor.RuntimeScene);
            Assert.NotNull(editor.Runtime);
            Assert.NotNull(editor.RuntimePhysics);
            Assert.NotNull(editor.RuntimeAnimation);
            Assert.NotNull(editor.RuntimeAudio);
            Assert.NotNull(editor.Runtime.Ecs);
            Assert.NotNull(editor.Runtime.Input);
            Assert.NotNull(editor.Runtime.Gameplay);
            Assert.NotNull(editor.Runtime.Camera);
            Assert.NotNull(editor.Runtime.Culling);
            Assert.Equal(editor.RuntimeScene.Objects.Count + 1, editor.Runtime.Ecs.EntityCount);
            Assert.True(editor.RuntimePhysics.BodyCount > 0);
            Assert.True(editor.RuntimePhysics.JointCount >= 2);
            Assert.True(editor.RuntimeAudio.ClipCount >= 3);

            SceneObject runtimeObject = editor.RuntimeScene.FindObject(editorObject.Id);
            Vector2F runtimeStart = runtimeObject.Position;
            editor.Tick(0.05f);

            Assert.NotEqual(runtimeStart, runtimeObject.Position);
            Assert.Equal(editorStart, editorObject.Position);

            editor.Stop();
            Assert.False(editor.IsPlaying);
            Assert.Null(editor.RuntimeScene);
            Assert.Null(editor.RuntimePhysics);
            Assert.Null(editor.RuntimeAnimation);
            Assert.Null(editor.RuntimeAudio);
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
        ///     StopAtCurrentFrame must freeze the running scene at the current frame without
        ///     discarding the runtime snapshot or resetting its time.
        /// </summary>
        [Fact]
        public void EditorState_StopAtCurrentFrame_FreezesRuntimeAtFrame()
        {
            EditorState editor = TestEditorScenes.CreateWithSampleScene();
            editor.Play();
            editor.Tick(0.05f);
            float frozenTime = editor.RuntimeTime;
            SceneDocument frozenScene = editor.RuntimeScene;
            SceneObject frozenObject = frozenScene.FindObject(editor.Scene.Objects[0].Id);
            Vector2F frozenPosition = frozenObject.Position;
            Assert.True(frozenTime > 0f);

            editor.StopAtCurrentFrame();

            Assert.True(editor.IsPlaying);
            Assert.True(editor.IsPaused);
            Assert.Same(frozenScene, editor.RuntimeScene);
            Assert.Equal(frozenTime, editor.RuntimeTime);
            Assert.Equal(frozenPosition, frozenObject.Position);
            editor.Tick(0.05f);
            Assert.Equal(frozenTime, editor.RuntimeTime);
            Assert.Equal(frozenPosition, frozenObject.Position);
            editor.Stop();
        }

        /// <summary>
        ///     ResetPlay must stop play mode, reset the scene to its editor snapshot and leave
        ///     the editor ready for a fresh Play instead of starting it automatically.
        /// </summary>
        [Fact]
        public void EditorState_ResetPlay_StopsAndResetsReadyForPlay()
        {
            EditorState editor = TestEditorScenes.CreateWithSampleScene();
            SceneObject origin = editor.Scene.Objects[0];
            Vector2F editorPosition = origin.Position;
            editor.Play();
            editor.Tick(0.05f);
            Assert.True(editor.RuntimeTime > 0f);

            editor.ResetPlay();

            Assert.False(editor.IsPlaying);
            Assert.False(editor.IsPaused);
            Assert.Equal(0f, editor.RuntimeTime);
            Assert.Null(editor.RuntimeScene);
            Assert.Null(editor.Runtime);
            Assert.Equal(editorPosition, editor.Scene.FindObject(origin.Id).Position);

            editor.Play();

            Assert.True(editor.IsPlaying);
            Assert.False(editor.IsPaused);
            Assert.Equal(0f, editor.RuntimeTime);
            Assert.NotNull(editor.RuntimeScene);
            Assert.Equal(editor.Scene.Objects.Count, editor.RuntimeScene.Objects.Count);
            SceneObject resetObject = editor.RuntimeScene.FindObject(origin.Id);
            Assert.NotNull(resetObject);
            Assert.Equal(editorPosition, resetObject.Position);
            editor.Stop();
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
                EditorState editor = TestEditorScenes.CreateWithSampleScene();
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

            SceneObject line = new SceneObject
            {
                Shape = SceneShapeKind.Line,
                Position = new Vector2F(0f, 0f),
                Size = new Vector2F(100f, 4f),
                LineThickness = 6f
            };
            Assert.True(SceneGeometry.HitTest(line, new Vector2F(0f, 0f)));
            Assert.False(SceneGeometry.HitTest(line, new Vector2F(0f, 30f)));

            SceneObject polygon = new SceneObject
            {
                Shape = SceneShapeKind.Polygon,
                PolygonSides = 6,
                Position = new Vector2F(0f, 0f),
                Size = new Vector2F(60f, 60f)
            };
            Assert.True(SceneGeometry.HitTest(polygon, new Vector2F(0f, 0f)));
            Assert.False(SceneGeometry.HitTest(polygon, new Vector2F(29f, 29f)));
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
