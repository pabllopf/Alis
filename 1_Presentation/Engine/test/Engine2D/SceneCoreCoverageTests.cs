using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Broad deterministic tests covering scene document, geometry, storage, animation and render utilities.</summary>
    public class SceneCoreCoverageTests
    {
        /// <summary>
        /// Tests that scene document sample clone finders and ordering work
        /// </summary>
        [Fact]
        public void SceneDocument_SampleCloneFindersAndOrderingWork()
        {
            SceneDocument scene = SceneDocument.CreateSampleScene();
            Assert.NotEmpty(scene.Objects);
            Assert.NotEmpty(scene.Joints);
            Assert.NotEmpty(scene.AnimationClips);
            Assert.NotEmpty(scene.AudioClips);
            Assert.NotNull(scene.Camera);
            Assert.True(scene.Objects.Exists(o => o.Behaviors.Count > 0));
            Assert.True(scene.Objects.Exists(o => o.NodeGraph != null));

            SceneDocument clone = scene.Clone();
            Assert.Equal(scene.Name, clone.Name);
            Assert.Equal(scene.WorldSize, clone.WorldSize);
            Assert.Equal(scene.BackgroundColor, clone.BackgroundColor);
            Assert.Equal(scene.Gravity, clone.Gravity);
            Assert.Equal(scene.NextId, clone.NextId);
            Assert.Equal(scene.NextJointId, clone.NextJointId);
            Assert.Equal(scene.NextAnimationClipId, clone.NextAnimationClipId);
            Assert.Equal(scene.NextAudioClipId, clone.NextAudioClipId);
            Assert.Equal(scene.AudioListenerPosition, clone.AudioListenerPosition);
            Assert.Equal(scene.Camera.Position, clone.Camera.Position);
            Assert.Equal(scene.Objects.Count, clone.Objects.Count);
            Assert.Equal(scene.Joints.Count, clone.Joints.Count);
            Assert.Equal(scene.AnimationClips.Count, clone.AnimationClips.Count);
            Assert.Equal(scene.AudioClips.Count, clone.AudioClips.Count);
            Assert.NotSame(scene.Objects[0], clone.Objects[0]);

            Assert.NotNull(scene.FindObject(scene.Objects[0].Id));
            Assert.Null(scene.FindObject(-999));
            Assert.NotNull(scene.FindJoint(scene.Joints[0].Id));
            Assert.Null(scene.FindJoint(-999));
            Assert.NotNull(scene.FindAnimationClip(scene.AnimationClips[0].Id));
            Assert.Null(scene.FindAnimationClip(-999));
            Assert.NotNull(scene.FindAudioClip(scene.AudioClips[0].Id));
            Assert.Null(scene.FindAudioClip(-999));
            Assert.True(scene.GetNextOrder() > 0);
            Assert.Equal(0, new SceneDocument().GetNextOrder());
        }

        /// <summary>
        /// Tests that scene document codec round trips full sample and handles invalid json
        /// </summary>
        [Fact]
        public void SceneDocumentCodec_RoundTripsFullSampleAndHandlesInvalidJson()
        {
            SceneDocument scene = SceneDocument.CreateSampleScene();
            string json = SceneDocumentCodec.Serialize(scene);
            Assert.False(string.IsNullOrWhiteSpace(json));
            Assert.True(SceneDocumentCodec.TryDeserialize(json, out SceneDocument restored));
            Assert.Equal(scene.Name, restored.Name);
            Assert.Equal(scene.Objects.Count, restored.Objects.Count);
            Assert.Equal(scene.Joints.Count, restored.Joints.Count);
            Assert.Equal(scene.AnimationClips.Count, restored.AnimationClips.Count);
            Assert.Equal(scene.AudioClips.Count, restored.AudioClips.Count);
            Assert.Equal(scene.Objects[0].Name, restored.Objects[0].Name);
            Assert.Equal(scene.Objects[0].Shape, restored.Objects[0].Shape);
            Assert.Equal(scene.Objects[0].Behaviors.Count, restored.Objects[0].Behaviors.Count);
            Assert.Equal(scene.Objects[0].Scripts.Count, restored.Objects[0].Scripts.Count);
            Assert.NotNull(SceneDocumentCodec.Deserialize(json));
            Assert.False(SceneDocumentCodec.TryDeserialize("", out _));
            Assert.False(SceneDocumentCodec.TryDeserialize("not-json", out _));
            Assert.NotNull(SceneDocumentCodec.Deserialize("not-json"));
            Assert.Throws<ArgumentNullException>(() => SceneDocumentCodec.Serialize(null));

            string minimal = SceneDocumentCodec.Serialize(new SceneDocument());
            Assert.True(SceneDocumentCodec.TryDeserialize(minimal, out SceneDocument blank));
            Assert.Empty(blank.Objects);
        }

        /// <summary>
        /// Tests that scene geometry handles every shape hits bounds and corners
        /// </summary>
        [Fact]
        public void SceneGeometry_HandlesEveryShapeHitsBoundsAndCorners()
        {
            foreach (SceneShapeKind shape in Enum.GetValues(typeof(SceneShapeKind)))
            {
                SceneObject obj = new SceneObject
                {
                    Id = 1, Shape = shape, Position = new Vector2F(20f, 30f), Size = new Vector2F(40f, 20f),
                    Scale = new Vector2F(2f, 1f), Rotation = 15f, CornerRadius = 4f, PolygonSides = 6,
                    LineThickness = 4f
                };
                Vector2F[] local = SceneGeometry.GetLocalPolygon(obj);
                Vector2F[] world = SceneGeometry.GetWorldPolygon(obj);
                Assert.NotEmpty(local);
                Assert.Equal(local.Length, world.Length);
                Bounds2D bounds = SceneGeometry.GetBounds(obj);
                Assert.True(bounds.Size.X > 0f && bounds.Size.Y > 0f);
                Assert.True(SceneGeometry.HitTest(obj, obj.Position));
                Assert.False(SceneGeometry.HitTest(obj, new Vector2F(5000f, 5000f)));
                _ = SceneGeometry.GetTopCenter(obj);
                SceneGeometry.GetLineEndpoints(obj, out Vector2F lineStart, out Vector2F lineEnd);
                Assert.NotEqual(lineStart, lineEnd);
                Vector2F[] corners = SceneGeometry.GetWorldCorners(obj);
                Assert.Equal(4, corners.Length);
                Vector2F[] buffer = new Vector2F[4];
                SceneGeometry.FillWorldCorners(obj, buffer);
                Assert.Equal(corners[0], buffer[0]);
            }

            SceneObject capsuleWide = new SceneObject { Shape = SceneShapeKind.Capsule, Size = new Vector2F(80f, 20f) };
            SceneObject capsuleTall = new SceneObject { Shape = SceneShapeKind.Capsule, Size = new Vector2F(20f, 80f) };
            Assert.NotEmpty(SceneGeometry.GetLocalPolygon(capsuleWide));
            Assert.NotEmpty(SceneGeometry.GetLocalPolygon(capsuleTall));
            Assert.NotEmpty(SceneGeometry.GetLocalPolygon(new SceneObject { Shape = SceneShapeKind.Polygon, PolygonSides = 1 }));
            Assert.NotEmpty(SceneGeometry.GetLocalPolygon(new SceneObject { Shape = SceneShapeKind.Rectangle, CornerRadius = 0f }));
            Assert.NotEmpty(SceneGeometry.GetLocalPolygon(new SceneObject { Shape = SceneShapeKind.Rectangle, CornerRadius = 50f }));

            SceneObject rotated = new SceneObject { Position = new Vector2F(10f, 10f), Rotation = 90f, Scale = new Vector2F(1f, 1f) };
            Vector2F worldPoint = SceneGeometry.LocalToWorld(rotated, new Vector2F(5f, 0f));
            Assert.Equal(rotated.Position.Y + 5f, worldPoint.Y, 3);
            SceneObject zeroScale = new SceneObject { Position = new Vector2F(1f, 2f), Scale = new Vector2F(0f, 0f) };
            Vector2F worldToLocal = SceneGeometry.WorldToLocal(zeroScale, new Vector2F(2f, 3f));
            Assert.Equal(10000f, worldToLocal.X, 1);
            SceneGeometry.GetLineEndpoints(new SceneObject { Shape = SceneShapeKind.Line, Size = new Vector2F(40f, 4f) }, out Vector2F lineA, out Vector2F lineB);
            Assert.True(lineA.X < lineB.X);

            SceneDocument scene = new SceneDocument { WorldSize = new Vector2F(100f, 100f) };
            scene.Objects.Add(new SceneObject { Id = 1, Position = new Vector2F(10f, 10f), Size = new Vector2F(20f, 20f) });
            scene.Objects.Add(new SceneObject { Id = 2, Position = new Vector2F(500f, 500f), Active = false });
            scene.Objects.Add(new SceneObject { Id = 3, Position = new Vector2F(600f, 600f), Visible = false });
            Bounds2D sceneBounds = SceneGeometry.GetSceneBounds(scene);
            Assert.True(sceneBounds.Contains(new Vector2F(10f, 10f)));
            Assert.True(sceneBounds.Contains(new Vector2F(99f, 99f)));

            Assert.Throws<ArgumentNullException>(() => SceneGeometry.FillWorldCorners(rotated, null));
            Assert.Throws<ArgumentException>(() => SceneGeometry.FillWorldCorners(rotated, new Vector2F[3]));
        }

        /// <summary>
        /// Tests that animation clips and player loop non loop events and invalid inputs
        /// </summary>
        [Fact]
        public void AnimationClipsAndPlayer_LoopNonLoopEventsAndInvalidInputs()
        {
            SceneAnimationClip clip = new SceneAnimationClip
            {
                Id = 1, Name = "Walk", Frames = new List<int> { 3, 4, 5 }, FramesPerSecond = 10f, Loop = true,
                Events = new List<SceneAnimationEvent>
                {
                    new SceneAnimationEvent { Frame = 1, Name = "Step", AudioClipId = 2 },
                    null,
                    new SceneAnimationEvent { Frame = 99, Name = "Clamped" }
                }
            };
            SceneAnimationClip clone = clip.Clone();
            Assert.Equal("Walk", clone.Name);
            Assert.Equal(3, clone.Frames.Count);
            Assert.Equal(2, clone.Events.Count);
            Assert.Equal(0.3f, clip.Duration, 3);
            clip.FramesPerSecond = 0f;
            Assert.Equal(0.375f, clip.Duration, 3);
            clip.Frames.Clear();
            Assert.Equal(0f, clip.Duration, 3);
            Assert.Empty(new SceneAnimationClip { Frames = null, Events = null, FramesPerSecond = 0f }.Clone().Frames);
            Assert.Empty(new SceneAnimationClip { Frames = null, Events = null }.Clone().Events);

            SceneDocument scene = new SceneDocument { NextAnimationClipId = 2 };
            SceneAnimationClip playClip = new SceneAnimationClip
            {
                Id = 1, Name = "Walk", Frames = new List<int> { 3, 4, 5 }, FramesPerSecond = 10f, Loop = true,
                Events = new List<SceneAnimationEvent>
                {
                    new SceneAnimationEvent { Frame = 1, Name = "Step", AudioClipId = 2 },
                    null,
                    new SceneAnimationEvent { Frame = 99, Name = "Clamped" }
                }
            };
            scene.AnimationClips.Add(playClip);
            SceneObject auto = new SceneObject { Id = 1, AnimationClipId = 1, AnimationAutoPlay = true };
            SceneObject manual = new SceneObject { Id = 2, AnimationClipId = 1, AnimationAutoPlay = false };
            SceneObject broken = new SceneObject { Id = 3, AnimationClipId = 99, AnimationAutoPlay = true };
            scene.Objects.Add(auto);
            scene.Objects.Add(manual);
            scene.Objects.Add(broken);

            SceneAnimationPlayer player = new SceneAnimationPlayer(scene);
            Assert.Equal(1, player.PlayingCount);
            Assert.True(player.IsPlaying(1));
            Assert.False(player.IsPlaying(2));
            Assert.True(player.TryGetState(1, out int clipId, out float elapsed, out int framePosition, out bool playing));
            Assert.Equal(1, clipId);
            Assert.Equal(0, framePosition);
            Assert.True(playing);
            Assert.False(player.TryGetState(99, out _, out _, out _, out _));
            Assert.False(player.Play(99));
            Assert.False(player.Play(2, 99));
            Assert.True(player.Play(2));
            Assert.Equal(2, player.PlayingCount);
            Assert.True(player.Play(2, 1));
            Assert.True(player.Stop(1));
            Assert.False(player.Stop(999));

            player.Step(float.NaN);
            player.Step(0f);
            player.Step(0.1f);
            Assert.Contains(player.Events, e => e.ObjectId == 2 && e.EventName == "Step" && e.AudioClipId == 2);
            Assert.Equal(1, player.PlayingCount);

            playClip.Loop = false;
            playClip.Frames = new List<int> { 3, 4 };
            playClip.FramesPerSecond = 10f;
            player.Play(2);
            for (int i = 0; i < 20; i++)
            {
                player.Step(0.05f);
            }

            Assert.False(player.IsPlaying(2));

            // State refresh for a manual object whose clip changes after construction.
            auto.AnimationAutoPlay = false;
            auto.AnimationClipId = 2;
            SceneDocument second = new SceneDocument();
            second.AnimationClips.Add(new SceneAnimationClip { Id = 2, Frames = new List<int> { 1 }, Loop = true, FramesPerSecond = 5f });
            second.Objects.Add(auto);
            SceneAnimationPlayer secondPlayer = new SceneAnimationPlayer(second);
            Assert.Equal(0, secondPlayer.PlayingCount);
            secondPlayer.Step(0.05f);
            Assert.Equal(0, secondPlayer.PlayingCount);
            auto.AnimationAutoPlay = true;
            secondPlayer.Step(0.05f);
            Assert.Equal(1, secondPlayer.PlayingCount);
            second.Objects[0].AnimationClipId = 0;
            secondPlayer.Step(0.05f);
            second.Objects.RemoveAt(0);
            secondPlayer.Step(0.05f);
            auto.AnimationSpeed = 0f;
            second.AnimationClips[0].Frames = new List<int> { 1 };
            second.Objects.Add(new SceneObject { Id = 9, AnimationClipId = 2, AnimationAutoPlay = true, AnimationSpeed = 0f });
            SceneAnimationPlayer zeroSpeed = new SceneAnimationPlayer(second);
            zeroSpeed.Step(0.05f);

            SceneDocument noClips = new SceneDocument();
            SceneAnimationPlayer empty = new SceneAnimationPlayer(noClips);
            empty.Step(0.05f);
            Assert.Throws<ArgumentNullException>(() => new SceneAnimationPlayer(null));
        }

        /// <summary>
        /// Tests that scene storage file round trip delete list and sanitize
        /// </summary>
        [Fact]
        public void SceneStorage_FileRoundTripDeleteListAndSanitize()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis-storage-cov-" + Guid.NewGuid().ToString("N"));
            try
            {
                Assert.False(SceneStorage.Save(root, "Scene", null, out _));
                Assert.True(SceneStorage.Save(root, "My/Scene:1", "{\"ok\":true}", out string location));
                Assert.True(File.Exists(location));
                Assert.True(SceneStorage.TryLoad(root, "My/Scene:1", out string json, out string loadedLocation));
                Assert.Equal("{\"ok\":true}", json);
                Assert.Equal(location, loadedLocation);
                Assert.Contains("My_Scene_1", SceneStorage.ListScenes(root));
                Assert.False(SceneStorage.TryLoad(root, "missing", out _, out string missing));
                Assert.Contains("not found", missing);
                Assert.True(SceneStorage.Delete(root, "My/Scene:1"));
                Assert.False(SceneStorage.Delete(root, "My/Scene:1"));
                Assert.False(SceneStorage.Delete(root, " "));
                Assert.True(SceneStorage.Save(root, "   ", "{}", out _));
                Assert.True(SceneStorage.TryLoad(root, "   ", out _, out _));
                Assert.Empty(SceneStorage.ListScenes(root + "-missing"));
                Assert.True(SceneStorage.Save("/alis/Engine", "Temp", "{}", out string tempLocation));
                Assert.True(File.Exists(tempLocation));
                Assert.True(SceneStorage.Delete(null, "Temp"));
                Assert.Empty(SceneStorage.ListScenes("/alis/Engine"));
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
        /// Tests that scene simulation render utility bounds view and clone edges
        /// </summary>
        [Fact]
        public void SceneSimulation_RenderUtilityBoundsViewAndCloneEdges()
        {
            SceneDocument scene = new SceneDocument();
            SceneObject obj = new SceneObject
            {
                Id = 1, Name = "N", Layer = 2, Order = 1, Position = new Vector2F(5f, 6f), PhysicsEnabled = true,
                Behaviors = new List<SceneBehavior> { new SceneBehavior { Kind = SceneBehaviorKind.Rotator } },
                Scripts = new List<SceneScriptAttachment> { new SceneScriptAttachment { TypeId = "T", Enabled = false } },
                NodeGraph = new SceneNodeGraph()
            };
            SceneObject copy = obj.Clone();
            Assert.Equal(obj.Position, copy.Position);
            Assert.Equal(obj.Behaviors.Count, copy.Behaviors.Count);
            Assert.Equal(obj.Scripts.Count, copy.Scripts.Count);
            Assert.NotSame(obj.NodeGraph, copy.NodeGraph);
            SceneObject noCollections = new SceneObject { Behaviors = null, Scripts = null, NodeGraph = null };
            Assert.Empty(noCollections.Clone().Behaviors);
            Assert.Empty(noCollections.Clone().Scripts);

            Assert.Null(SceneSimulation.GetOrCreate(null));
            SceneSimulation.Step(null, 0.01f);
            Assert.False(SceneSimulation.TryGetWorld(null, out _));
            SceneSimulation.Reset(null);
            Assert.False(SceneSimulation.TryGetWorld(scene, out _));
            SceneSimulation.Step(scene, 0f);
            SceneSimulation.Step(scene, -1f);
            ScenePhysicsWorld world = SceneSimulation.GetOrCreate(scene);
            Assert.NotNull(world);
            Assert.True(SceneSimulation.TryGetWorld(scene, out ScenePhysicsWorld cached));
            Assert.Same(world, cached);
            SceneSimulation.Step(scene, 0.02f);
            SceneSimulation.Reset(scene);
            Assert.False(SceneSimulation.TryGetWorld(scene, out _));

            scene.Objects.Add(new SceneObject { Id = 3, Layer = 1, Order = 0 });
            scene.Objects.Add(new SceneObject { Id = 2, Layer = 1, Order = 0 });
            scene.Objects.Add(new SceneObject { Id = 1, Layer = 0, Order = 5 });
            List<SceneObject> sorted = SceneRenderUtility.SortForRendering(scene);
            Assert.Equal(1, sorted[0].Id);
            Assert.Equal(2, sorted[1].Id);
            Assert.Equal(3, sorted[2].Id);
            List<SceneObject> reuse = new List<SceneObject> { new SceneObject() };
            SceneRenderUtility.FillSortedForRendering(scene, reuse);
            Assert.Equal(3, reuse.Count);
            SceneRenderUtility.FillSortedForRendering(null, reuse);
            Assert.Empty(reuse);
            SceneRenderUtility.FillSortedForRendering(scene, new List<SceneObject>());
            Assert.Throws<ArgumentNullException>(() => SceneRenderUtility.FillSortedForRendering(scene, null));

            SceneObject sprite = new SceneObject { SpriteColumns = 2, SpriteRows = 2, SpriteFrame = 3, FlipX = true, FlipY = true };
            SceneRenderUtility.GetSpriteUV(sprite, out float u0, out float v0, out float u1, out float v1);
            Assert.True(u0 > u1);
            Assert.True(v0 > v1);
            sprite.SpriteFrame = 99;
            SceneRenderUtility.GetSpriteUV(sprite, out _, out _, out _, out _);
            sprite.SpriteColumns = 0;
            sprite.SpriteRows = 0;
            SceneRenderUtility.GetSpriteUV(sprite, out _, out _, out _, out _);

            Bounds2D a = new Bounds2D(new Vector2F(0f, 0f), new Vector2F(10f, 10f));
            Bounds2D b = new Bounds2D(new Vector2F(5f, 5f), new Vector2F(20f, 20f));
            Assert.True(a.Intersects(b));
            Assert.Equal(new Vector2F(0f, 0f), a.Merge(b).Min);
            Assert.Equal(new Vector2F(20f, 20f), a.Merge(b).Max);
            Assert.Equal(new Vector2F(10f, 10f), Bounds2D.FromMinAndSize(new Vector2F(2f, 3f), new Vector2F(8f, 7f)).Max);

            SceneView view = new SceneView { Origin = new Vector2F(10f, 20f), Size = new Vector2F(200f, 100f), Zoom = 2f };
            view.Fit(new Bounds2D(new Vector2F(0f, 0f), new Vector2F(100f, 50f)), 0f);
            Assert.True(view.Zoom > 0f);
            Assert.Equal(new Vector2F(50f, 25f), view.Center);
            Assert.True(view.VisibleWorldBounds.Size.X > 0f);

            SceneCamera2D camera = new SceneCamera2D();
            camera.AddTrauma(float.NaN);
            camera.AddTrauma(0.6f);
            camera.AddTrauma(0.8f);
            Assert.Equal(1f, camera.Trauma, 3);
            Assert.Equal(camera.Position, camera.Clone().Position);
        }
    }
}
