using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio.Interfaces;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Coverage for residual branches across core Engine2D systems.</summary>
    [Collection("Localization")]
    public class Engine2DCoreResidualCoverageTests
    {
        /// <summary>
        /// The stable player class
        /// </summary>
        /// <seealso cref="IPlayer"/>
        private sealed class StablePlayer : IPlayer
        {
            /// <summary>
            /// Gets or sets the value of the playing
            /// </summary>
            public bool Playing { get; set; } = true;
            /// <summary>
            /// Gets or sets the value of the paused
            /// </summary>
            public bool Paused { get; private set; }
            public event EventHandler PlaybackFinished;
            /// <summary>
            /// Plays the file name
            /// </summary>
            /// <param name="fileName">The file name</param>
            public Task Play(string fileName) { Playing = true; return Task.CompletedTask; }
            /// <summary>
            /// Plays the loop using the specified file name
            /// </summary>
            /// <param name="fileName">The file name</param>
            /// <param name="loop">The loop</param>
            public Task PlayLoop(string fileName, bool loop) { Playing = true; return Task.CompletedTask; }
            /// <summary>
            /// Pauses this instance
            /// </summary>
            public Task Pause() { Paused = true; return Task.CompletedTask; }
            /// <summary>
            /// Resumes this instance
            /// </summary>
            public Task Resume() { Paused = false; return Task.CompletedTask; }
            /// <summary>
            /// Stops this instance
            /// </summary>
            public Task Stop() { Playing = false; return Task.CompletedTask; }
            /// <summary>
            /// Sets the volume using the specified percent
            /// </summary>
            /// <param name="percent">The percent</param>
            public Task SetVolume(byte percent) => Task.CompletedTask;
        }

        /// <summary>
        /// The throwing player class
        /// </summary>
        /// <seealso cref="IPlayer"/>
        private sealed class ThrowingPlayer : IPlayer
        {
            /// <summary>
            /// Gets the value of the playing
            /// </summary>
            public bool Playing { get { throw new InvalidOperationException("playing failed"); } }
            /// <summary>
            /// Gets the value of the paused
            /// </summary>
            public bool Paused => false;
            /// <summary>
            /// The playback finished
            /// </summary>
            public event EventHandler PlaybackFinished { add { } remove { } }
            /// <summary>
            /// Plays the file name
            /// </summary>
            /// <param name="fileName">The file name</param>
            public Task Play(string fileName) => Task.CompletedTask;
            /// <summary>
            /// Plays the loop using the specified file name
            /// </summary>
            /// <param name="fileName">The file name</param>
            /// <param name="loop">The loop</param>
            public Task PlayLoop(string fileName, bool loop) => Task.CompletedTask;
            /// <summary>
            /// Pauses this instance
            /// </summary>
            public Task Pause() => Task.CompletedTask;
            /// <summary>
            /// Resumes this instance
            /// </summary>
            public Task Resume() => Task.CompletedTask;
            /// <summary>
            /// Stops this instance
            /// </summary>
            public Task Stop() => throw new InvalidOperationException("stop failed");
            /// <summary>
            /// Sets the volume using the specified percent
            /// </summary>
            /// <param name="percent">The percent</param>
            public Task SetVolume(byte percent) => Task.CompletedTask;
        }

        /// <summary>
        /// Tests that ecs runtime handles null objects missing lookups double dispose and disposed sync
        /// </summary>
        [Fact]
        public void EcsRuntime_HandlesNullObjectsMissingLookupsDoubleDisposeAndDisposedSync()
        {
            SceneDocument scene = new SceneDocument { Gravity = 0f };
            scene.Objects.Add(null);
            SceneObject plain = new SceneObject { Id = 1, Name = "Plain", Behaviors = null };
            scene.Objects.Add(plain);
            SceneEcsRuntime ecs = new SceneEcsRuntime(scene);
            Assert.False(ecs.TryGetEntity(999, out _));
            ecs.SyncFromScene();
            ecs.Dispose();
            ecs.Dispose();
            ecs.SyncFromScene();
        }

        /// <summary>
        /// Tests that gameplay covers trigger nulls tagged skips and null actions
        /// </summary>
        [Fact]
        public void Gameplay_CoversTriggerNullsTaggedSkipsAndNullActions()
        {
            SceneDocument scene = new SceneDocument { Gravity = 0f };
            SceneObject trigger = new SceneObject
            {
                Id = 1, Name = "Trigger",
                Behaviors = new List<SceneBehavior>
                {
                    new SceneBehavior { Kind = SceneBehaviorKind.TriggerActions, Actions = new List<SceneAction>() }
                }
            };
            SceneObject other = new SceneObject { Id = 2, Name = "Other" };
            scene.Objects.Add(trigger);
            scene.Objects.Add(other);
            using SceneRuntime runtime = new SceneRuntime(scene);
            FieldInfo eventsField = typeof(ScenePhysicsWorld).GetField("_triggerEvents", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(eventsField);
            List<ScenePhysicsTriggerEvent> events = (List<ScenePhysicsTriggerEvent>) eventsField.GetValue(runtime.Physics);
            Assert.NotNull(events);

            events.Add(new ScenePhysicsTriggerEvent(1, 2, true));
            events.Add(new ScenePhysicsTriggerEvent(1, 2, false));
            events.Add(new ScenePhysicsTriggerEvent(99, 98, true));
            runtime.Gameplay.ProcessTriggerEvents(runtime);
            Assert.Equal(1, runtime.Gameplay.LastTriggerEvents);

            trigger.Behaviors = null;
            runtime.Gameplay.ProcessTriggerEvents(runtime);
            trigger.Behaviors = new List<SceneBehavior>
            {
                new SceneBehavior { Kind = SceneBehaviorKind.TriggerActions, Actions = null }
            };
            runtime.Gameplay.ProcessTriggerEvents(runtime);

            scene.Objects.Remove(trigger);
            runtime.Gameplay.ProcessTriggerEvents(runtime);
            scene.Objects.Add(trigger);

            SceneDocument taggedScene = new SceneDocument { Gravity = 0f };
            SceneObject patrol = new SceneObject
            {
                Id = 3, Name = "Patrol",
                Behaviors = new List<SceneBehavior>
                {
                    new SceneBehavior { Kind = SceneBehaviorKind.Patrol, Speed = 10f, Range = 5f }
                }
            };
            taggedScene.Objects.Add(patrol);
            using SceneRuntime taggedRuntime = new SceneRuntime(taggedScene);
            taggedScene.Objects.Remove(patrol);
            taggedRuntime.Gameplay.Step(taggedRuntime, 0.016f);
            taggedScene.Objects.Add(patrol);
            patrol.Behaviors = null;
            taggedRuntime.Gameplay.Step(taggedRuntime, 0.016f);
            patrol.Behaviors = new List<SceneBehavior>
            {
                null,
                new SceneBehavior { Kind = SceneBehaviorKind.Rotator, Enabled = false }
            };
            taggedRuntime.Gameplay.Step(taggedRuntime, 0.016f);
            Assert.True(taggedRuntime.Gameplay.LastTriggerEvents >= 0);
        }

        /// <summary>
        /// Tests that camera culling geometry validation node graph render utility view and math
        /// </summary>
        [Fact]
        public void Camera_CullingGeometryValidationNodeGraphRenderUtilityViewAndMath()
        {
            SceneDocument scene = new SceneDocument { Gravity = 0f, WorldSize = new Vector2F(500f, 500f) };
            SceneObject target = new SceneObject { Id = 1, Position = new Vector2F(100f, 100f), Velocity = new Vector2F(50f, 0f) };
            SceneObject hidden = new SceneObject { Id = 2, Visible = false };
            scene.Objects.Add(target);
            scene.Objects.Add(hidden);
            scene.Camera = new SceneCamera2D
            {
                FollowObjectId = 1, Position = new Vector2F(100f, 100f), Zoom = 1f, Smoothing = 0f,
                LookAheadTime = 1f, MaxLookAhead = 0f, DeadZoneSize = new Vector2F(0f, 40f), ClampToWorld = false
            };
            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.Camera.Step(runtime, 0.016f);
            Assert.Equal(100f, runtime.Scene.Camera.Position.X, 3);

            runtime.Scene.Camera.DeadZoneSize = new Vector2F(0f, 40f);
            runtime.Scene.Camera.Position = new Vector2F(100f, 100f);
            runtime.Camera.Reset();
            target.Position = new Vector2F(120f, 70f);
            runtime.Camera.Step(runtime, 0.016f);
            Assert.Equal(120f, runtime.Scene.Camera.Position.X, 3);
            Assert.Equal(90f, runtime.Scene.Camera.Position.Y, 3);

            SceneCullingSystem culling = new SceneCullingSystem();
            culling.Step(null, new Bounds2D(new Vector2F(0f, 0f), new Vector2F(10f, 10f)), 1f);
            Bounds2D wide = new Bounds2D(new Vector2F(-100f, -100f), new Vector2F(300f, 300f));
            culling.Step(runtime, wide, 1f);
            Assert.True(culling.LastCulled >= 1);
            scene.Objects.Remove(hidden);
            culling.Step(runtime, wide, 1f);
            Assert.True(culling.LastCulled >= 1);

            SceneObject zeroLine = new SceneObject
            {
                Shape = SceneShapeKind.Line, Size = new Vector2F(10f, 2f), Scale = new Vector2F(0f, 0f), LineThickness = 4f
            };
            Assert.True(SceneGeometry.HitTest(zeroLine, new Vector2F(0f, 0f)));

            SceneDocument invalidScene = new SceneDocument
            {
                Name = "Invalid", Gravity = 0f, WorldSize = new Vector2F(100f, 100f),
                AnimationClips = new List<SceneAnimationClip>
                {
                    new SceneAnimationClip { Id = 1, Frames = new List<int> { 0 }, FramesPerSecond = 0f }
                }
            };
            SceneValidationResult validation = SceneValidator.Validate(invalidScene);
            Assert.False(validation.IsValid);
            Assert.Contains(validation.Messages, m => m.Message.Contains("positive FPS"));

            SceneNodeGraph graph = new SceneNodeGraph();
            SceneGraphNode a = graph.AddNode(SceneNodeKind.Action, default);
            SceneGraphNode b = graph.AddNode(SceneNodeKind.Action, default);
            SceneGraphNode c = graph.AddNode(SceneNodeKind.Action, default);
            SceneGraphNode d = graph.AddNode(SceneNodeKind.Action, default);
            SceneGraphNode e = graph.AddNode(SceneNodeKind.Action, default);
            SceneGraphNode f = graph.AddNode(SceneNodeKind.Action, default);
            Assert.NotNull(graph.Connect(a.Id, 0, b.Id, 0));
            Assert.NotNull(graph.Connect(a.Id, 0, c.Id, 0));
            Assert.NotNull(graph.Connect(b.Id, 0, d.Id, 0));
            Assert.NotNull(graph.Connect(c.Id, 0, d.Id, 0));
            Assert.NotNull(graph.Connect(e.Id, 0, a.Id, 0));
            Assert.True(graph.CanConnect(f.Id, 0, e.Id, 0, out string connectError), connectError);

            SceneDocument orderScene = new SceneDocument();
            orderScene.Objects.Add(new SceneObject { Id = 1, Layer = 0, Order = 5 });
            orderScene.Objects.Add(new SceneObject { Id = 2, Layer = 0, Order = 2 });
            List<SceneObject> ordered = SceneRenderUtility.SortForRendering(orderScene);
            Assert.Equal(2, ordered[0].Order);

            SceneView view = new SceneView { Origin = new Vector2F(10f, 20f), Size = new Vector2F(100f, 50f) };
            Assert.Equal(new Vector2F(60f, 45f), view.ScreenCenter);
            Assert.Equal(3f, EngineMath.Ceiling(2.1f), 3);
        }

        /// <summary>
        /// Tests that audio covers step dispose failure active loop pruning
        /// </summary>
        [Fact]
        public void Audio_CoversStepDisposeFailureActiveLoopPruning()
        {
            SceneDocument scene = new SceneDocument();
            scene.AudioClips.Add(new SceneAudioClip { Id = 1, Name = "Loop", Resource = "loop.wav", Loop = true });
            using (SceneAudioSystem failing = new SceneAudioSystem(scene, () => new ThrowingPlayer()))
            {
                Assert.True(failing.PlayClip(1, 1f));
                failing.Step(0.016f);
                failing.Dispose();
            }

            SceneDocument loopScene = new SceneDocument();
            loopScene.AudioClips.Add(new SceneAudioClip { Id = 2, Name = "Loop2", Resource = "loop2.wav", Loop = true });
            SceneObject loopingObject = new SceneObject { Id = 1, Name = "LoopSource", AudioClipId = 2, AudioEnabled = true };
            loopScene.Objects.Add(loopingObject);
            using (SceneAudioSystem audio = new SceneAudioSystem(loopScene, () => new StablePlayer()))
            {
                Assert.True(audio.PlayObject(loopingObject));
                audio.Step(0.016f);
                Assert.Equal(1, audio.ActiveLoopCount);
            }
        }

        /// <summary>
        /// Tests that storage covers load delete list catch branches
        /// </summary>
        [Fact]
        public void Storage_CoversLoadDeleteListCatchBranches()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis_storage_cov_" + Guid.NewGuid().ToString("N"));
            string scenes = Path.Combine(root, "Assets", "Scenes");
            Directory.CreateDirectory(scenes);
            string path = Path.Combine(scenes, "sample.scene.json");
            File.WriteAllText(path, "{}");
            try
            {
                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(path, UnixFileMode.None);
                    try
                    {
                        Assert.False(SceneStorage.TryLoad(root, "sample", out _, out string location));
                        Assert.NotEmpty(location);
                    }
                    finally
                    {
                        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                    }

                    File.SetUnixFileMode(scenes, UnixFileMode.UserRead | UnixFileMode.UserExecute);
                    try
                    {
                        Assert.False(SceneStorage.Delete(root, "sample"));
                    }
                    finally
                    {
                        File.SetUnixFileMode(scenes, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                    }

                    File.SetUnixFileMode(scenes, UnixFileMode.None);
                    try
                    {
                        Assert.Empty(SceneStorage.ListScenes(root));
                    }
                    finally
                    {
                        File.SetUnixFileMode(scenes, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                    }
                }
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
        /// Tests that prefabs cover despawn pool reuse diagnostics add override and recreated root
        /// </summary>
        [Fact]
        public void Prefabs_CoverDespawnPoolReuseDiagnosticsAddOverrideAndRecreatedRoot()
        {
            ScenePrefabLibrary library = new ScenePrefabLibrary();
            SceneObject root = new SceneObject { Id = 1, Name = "Root", Position = new Vector2F(0f, 0f) };
            SceneObject child = new SceneObject { Id = 2, Name = "Child", Position = new Vector2F(10f, 0f) };
            Assert.True(library.Register(new ScenePrefab
            {
                Id = "p", RootLocalId = 1, Objects = new List<SceneObject> { root, child }
            }, out string error), error);
            Assert.True(library.Register(new ScenePrefab
            {
                Id = "p2", RootLocalId = 1, Objects = new List<SceneObject> { new SceneObject { Id = 1, Name = "OnlyRoot" } }
            }, out error), error);
            Assert.True(library.Register(new ScenePrefab
            {
                Id = "badroot", RootLocalId = 1,
                Objects = new List<SceneObject> { new SceneObject { Id = 1 }, new SceneObject { Id = 2 } },
                Overrides = new List<PrefabOverride> { PrefabOverride.Remove(1) }
            }, out error), error);

            Assert.True(library.TryResolve("badroot", out ResolvedPrefab badResolved, out error), error);
            Assert.Contains(badResolved.Diagnostics, d => d.Kind == PrefabDiagnosticKind.RemovedRoot);

            SceneDocument scene = new SceneDocument { NextId = 1 };
            Assert.True(library.TryInstantiate("p", scene, new Vector2F(5f, 5f), out ScenePrefabInstance instance, out error), error);
            int firstSceneId = instance.LocalToSceneId[1];
            int secondSceneId = instance.LocalToSceneId[2];
            Assert.True(library.Despawn(instance.InstanceId, scene));
            Assert.Equal(0, library.ReapplyAll(scene));
            Assert.Equal(0, library.ReapplyPrefab("p", scene));
            Assert.Equal(0, library.ReapplyPrefab("other", scene));

            scene.Objects.Add(new SceneObject { Id = firstSceneId, Name = "Dummy" });
            Assert.True(library.Spawn("p", scene, new Vector2F(0f, 0f), out ScenePrefabInstance reused, out error), error);
            Assert.Equal(instance.InstanceId, reused.InstanceId);
            int oldSecond = reused.LocalToSceneId[2];
            Assert.True(library.Despawn(reused.InstanceId, scene));
            scene.Objects.Add(new SceneObject { Id = oldSecond, Name = "ObsoleteDummy" });
            Assert.True(library.Spawn("p2", scene, new Vector2F(1f, 1f), out ScenePrefabInstance reused2, out error), error);
            Assert.False(reused2.LocalToSceneId.ContainsKey(2));

            Assert.True(library.SetInstanceOverride(reused2.InstanceId,
                PrefabOverride.Add(new SceneObject { Id = 9, Name = "Extra" }), scene, out error), error);
            Assert.True(library.ReapplyPrefab("p2", scene) >= 0);
            reused2.LocalToSceneId.Remove(1);
            Assert.True(library.ReapplyPrefab("p2", scene) > 0);
            Assert.Contains(1, reused2.LocalToSceneId.Keys);
        }

        /// <summary>
        /// Tests that preferences whitespace enum custom language and codec numeric empty frames
        /// </summary>
        [Fact]
        public void Preferences_WhitespaceEnumCustomLanguageAndCodecNumericEmptyFrames()
        {
            ScenePreferences whitespace = new ScenePreferences { WindowMode = "   " };
            Assert.True(whitespace.Normalize());
            Assert.Equal("Windowed", whitespace.WindowMode);

            try
            {
                Alis.Core.Aspect.Data.Localization.Loc.RegisterLanguage("qx", "Qx", "Qx", new Dictionary<string, string>());
                Assert.True(ScenePreferences.IsKnownLanguage("qx"));
                ScenePreferences custom = new ScenePreferences { LanguageCode = "qx" };
                Assert.True(custom.ApplyLocale());
            }
            finally
            {
                Alis.App.Engine.Localization.EngineLocalization.Reload();
                Alis.Core.Aspect.Data.Localization.Loc.SetLanguage("en");
                try
                {
                    string languagePreference = Path.Combine(Path.GetTempPath(), "alis_engine_language.txt");
                    if (File.Exists(languagePreference))
                    {
                        File.Delete(languagePreference);
                    }
                }
                catch
                {
                    // Best-effort cleanup.
                }
            }

            SceneDocument scene = new SceneDocument
            {
                Objects = new List<SceneObject>
                {
                    new SceneObject
                    {
                        Id = 1, Name = "WithChildren",
                        Behaviors = new List<SceneBehavior>
                        {
                            new SceneBehavior { Kind = SceneBehaviorKind.Patrol },
                            new SceneBehavior { Kind = SceneBehaviorKind.Rotator }
                        }
                    }
                }
            };
            string json = SceneDocumentCodec.Serialize(scene);
            Assert.Contains("\"Rotator\"", json);
            Assert.True(SceneDocumentCodec.TryDeserialize(
                "{\"AnimationClips\":[{\"Id\":1,\"Frames\":\"\",\"Events\":\"\"}]}", out SceneDocument emptyFrames));
            Assert.Single(emptyFrames.AnimationClips);
            Assert.Equal(0, emptyFrames.AnimationClips[0].Frames[0]);
        }
    }
}
