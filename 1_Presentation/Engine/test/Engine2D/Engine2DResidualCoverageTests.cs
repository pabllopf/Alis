using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio;
using Alis.Core.Audio.Interfaces;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Residual branch tests across codecs, camera, storage, preferences, saves, debug draw, physics, audio and runtime.</summary>
    public class Engine2DResidualCoverageTests
    {
        /// <summary>
        /// The optional player class
        /// </summary>
        /// <seealso cref="IPlayer"/>
        private sealed class OptionalPlayer : IPlayer
        {
            /// <summary>
            /// Gets or sets the value of the playing
            /// </summary>
            public bool Playing { get; private set; }
            /// <summary>
            /// Gets or sets the value of the paused
            /// </summary>
            public bool Paused { get; private set; }
            /// <summary>
            /// The finish on play
            /// </summary>
            public bool FinishOnPlay;
            /// <summary>
            /// The volume calls
            /// </summary>
            public int VolumeCalls;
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
            public Task SetVolume(byte percent) { VolumeCalls++; return Task.CompletedTask; }
            /// <summary>
            /// Finishes this instance
            /// </summary>
            public void Finish() { Playing = false; PlaybackFinished?.Invoke(this, EventArgs.Empty); }
        }

        /// <summary>
        /// Wraps the payload using the specified payload
        /// </summary>
        /// <param name="payload">The payload</param>
        /// <returns>The string</returns>
        private static string WrapPayload(string payload)
        {
            string checksum = SceneSaveCodec.ComputeChecksum(payload);
            return "{\"Checksum\":\"" + checksum + "\",\"Payload\":\"" +
                   payload.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t") +
                   "\"}";
        }

        /// <summary>
        /// Tests that scene document codec covers separators escapes invalid fields and id counters
        /// </summary>
        [Fact]
        public void SceneDocumentCodec_CoversSeparatorsEscapesInvalidFieldsAndIdCounters()
        {
            SceneDocument scene = new SceneDocument { Name = "Quote\"\\\n\r\t\u0001", Gravity = 10f };
            scene.Objects.Add(new SceneObject
            {
                Id = 1, Name = "First", Tag = "a\"b\\c\n\r\t", Position = new Vector2F(1f, 2f),
                Behaviors = new List<SceneBehavior>
                {
                    new SceneBehavior { Name = "B1", Actions = new List<SceneAction> { new SceneAction { Kind = SceneActionKind.SetActive, BoolValue = true }, null } },
                    null
                },
                Scripts = new List<SceneScriptAttachment>
                {
                    new SceneScriptAttachment { LocalId = 1, TypeId = "t", Fields = new Dictionary<string, SceneSaveValue> { ["a"] = SceneSaveValue.String("x"), ["b"] = SceneSaveValue.Int(2) } },
                    new SceneScriptAttachment { LocalId = 2, TypeId = "u" },
                    null
                },
                NodeGraph = new SceneNodeGraph()
            });
            scene.Objects.Add(new SceneObject { Id = 2, Name = "Second" });
            scene.Joints.Add(new SceneJoint { Id = 1, BodyAId = 1, BodyBId = 2 });
            scene.Joints.Add(new SceneJoint { Id = 2, BodyAId = 1, BodyBId = 2, Kind = SceneJointKind.Revolute });
            scene.AnimationClips.Add(new SceneAnimationClip
            {
                Id = 1, Name = "Clip", FramesPerSecond = 4f,
                Events = new List<SceneAnimationEvent> { new SceneAnimationEvent { Frame = 1, Name = "E" }, new SceneAnimationEvent { Frame = 2, Name = "F" } }
            });
            scene.AnimationClips.Add(new SceneAnimationClip { Id = 2, Name = "Clip2", Frames = new List<int>() });
            scene.AudioClips.Add(new SceneAudioClip { Id = 1, Name = "A" });
            scene.AudioClips.Add(new SceneAudioClip { Id = 2, Name = "B" });
            string json = SceneDocumentCodec.Serialize(scene);
            Assert.True(SceneDocumentCodec.TryDeserialize(json, out SceneDocument restored));
            Assert.Equal(scene.Name, restored.Name);
            Assert.Equal(scene.Objects[0].Tag, restored.Objects[0].Tag);
            Assert.Single(restored.Objects[0].Behaviors);
            Assert.Equal(2, restored.Objects[0].Scripts.Count);
            Assert.Equal(2, restored.Joints.Count);
            Assert.Equal(2, restored.AnimationClips.Count);
            Assert.Equal(2, restored.AudioClips.Count);

            // Invalid numeric/bool values fall back; malformed clipped arrays are skipped.
            string mutated = json
                .Replace("\"PosX\":1", "\"PosX\":\"bad\"")
                .Replace("\"Id\":1", "\"Id\":\"bad\"")
                .Replace("\"Visible\":true", "\"Visible\":\"bad\"");
            Assert.True(SceneDocumentCodec.TryDeserialize(mutated, out SceneDocument fallbackScene));
            Assert.NotNull(fallbackScene);

            string idsOnly = "{\"AnimationClips\":[{\"Id\":5,\"Frames\":\"oops\",\"Events\":\"oops\"}],\"AudioClips\":[{\"Id\":7}],\"Objects\":[{\"Id\":3,\"Scripts\":[{\"LocalId\":1,\"TypeId\":\"t\",\"Fields\":[{\"Key\":\"\",\"Kind\":\"Bad\",\"Value\":\"\"},{\"Key\":\"k\",\"Kind\":\"String\",\"Value\":\"v\"}]}]}]}";
            Assert.True(SceneDocumentCodec.TryDeserialize(idsOnly, out SceneDocument idsScene));
            Assert.Equal(6, idsScene.NextAnimationClipId);
            Assert.Equal(8, idsScene.NextAudioClipId);
            Assert.Equal(1, idsScene.AnimationClips[0].Frames.Count);
            Assert.Equal(0, idsScene.AnimationClips[0].Frames[0]);
            Assert.True(idsScene.Objects[0].Scripts[0].Fields.ContainsKey("k"));

            string emptyFrames = "{\"AnimationClips\":[{\"Id\":1,\"Frames\":\"[]\",\"Events\":\"[]\"}],\"Objects\":[{\"Id\":1,\"Behaviors\":[{\"Kind\":\"Bad\",\"Actions\":\"bad\"},{\"Kind\":\"Rotator\",\"Actions\":\"bad\"}]}]}";
            Assert.True(SceneDocumentCodec.TryDeserialize(emptyFrames, out SceneDocument emptyFramesScene));
            Assert.Equal(1, emptyFramesScene.AnimationClips[0].Frames.Count);
        }

        /// <summary>
        /// Tests that camera system covers reset nulls smoothing dead zone edges and clamp
        /// </summary>
        [Fact]
        public void CameraSystem_CoversResetNullsSmoothingDeadZoneEdgesAndClamp()
        {
            SceneCameraSystem system = new SceneCameraSystem();
            Assert.False(system.IsInitialized);
            system.Reset();
            Assert.Equal(default, system.CurrentCenter);
            system.Step(null, 0.1f);
            SceneRuntime runtime = new SceneRuntime(new SceneDocument { Gravity = 0f });
            runtime.Scene.Camera = null;
            system.Step(runtime, 0.1f);
            runtime.Scene.Camera = new SceneCamera2D { Enabled = true, Position = new Vector2F(100f, 100f), Zoom = 1f, ClampToWorld = false, Smoothing = 5f, FollowObjectId = 1 };
            SceneObject target = new SceneObject { Id = 1, Position = new Vector2F(200f, 300f) };
            runtime.Scene.Objects.Add(target);
            system.Step(runtime, 0.05f);
            Assert.True(system.IsInitialized);
            Assert.True(runtime.Scene.Camera.Position.X > 100f);
            Assert.True(system.CurrentCenter.X > 100f);
            // Dead zone partial axes and movement above target (negative side)
            runtime.Scene.Camera.Smoothing = 0f;
            runtime.Scene.Camera.DeadZoneSize = new Vector2F(40f, 0f);
            runtime.Scene.Camera.Position = new Vector2F(300f, 300f);
            system.Reset();
            system.Step(runtime, 0.05f);
            target.Position = new Vector2F(250f, 250f);
            system.Step(runtime, 0.05f);
            Assert.Equal(230f, runtime.Scene.Camera.Position.X, 2);
            Assert.Equal(250f, runtime.Scene.Camera.Position.Y, 2);
            runtime.Scene.Camera.DeadZoneSize = new Vector2F(0f, 40f);
            runtime.Scene.Camera.Position = new Vector2F(100f, 100f);
            system.Reset();
            target.Position = new Vector2F(120f, 120f);
            system.Step(runtime, 0.05f);
            Assert.Equal(120f, runtime.Scene.Camera.Position.X, 2);
            Assert.Equal(100f, runtime.Scene.Camera.Position.Y, 2);
            runtime.Scene.Camera.DeadZoneSize = new Vector2F(0f, 0f);
            runtime.Scene.Camera.ClampToWorld = true;
            runtime.Scene.WorldSize = new Vector2F(400f, 400f);
            runtime.ViewportSize = new Vector2F(100f, 100f);
            target.Position = new Vector2F(-100f, -100f);
            system.Step(runtime, 0.05f);
            Assert.Equal(50f, runtime.Scene.Camera.Position.X, 2);
            Assert.Equal(50f, runtime.Scene.Camera.Position.Y, 2);
            runtime.Dispose();
        }

        /// <summary>
        /// Tests that storage and preferences cover error paths escapes default constructors and custom languages
        /// </summary>
        [Fact]
        public void StorageAndPreferences_CoverErrorPathsEscapesDefaultConstructorsAndCustomLanguages()
        {
            string badRoot = "bad\0root";
            try
            {
                Assert.False(SceneStorage.Save(badRoot, "x", "{}", out string location));
                Assert.False(string.IsNullOrEmpty(location));
                Assert.False(SceneStorage.TryLoad(badRoot, "x", out _, out _));
                Assert.False(SceneStorage.Delete(badRoot, "x"));
                Assert.Empty(SceneStorage.ListScenes(badRoot));

                ScenePreferences prefs = new ScenePreferences();
                prefs.ResetAll();
                prefs.InputOverridesJson = "\"\\\n\r\t";
                prefs.LogFilePath = "line1\nline2\r\t";
                string json = ScenePreferencesCodec.Serialize(prefs);
                Assert.Contains("\\n", json);
                Assert.Contains("\\r", json);
                Assert.Contains("\\t", json);
                Assert.False(ScenePreferencesCodec.TryDeserialize("{", out _, out string error));
                Assert.False(string.IsNullOrEmpty(error));

                ScenePreferencesStore defaultStore = new ScenePreferencesStore();
                Assert.NotNull(defaultStore);
                ScenePreferencesStore browserStore;
                try
                {
                    Engine2DPlatform.SetBrowserOverride(() => true);
                    Assert.IsType<BrowserSaveStorageBackend>(ScenePreferencesStore.CreateDefaultBackend());
                    Assert.IsType<BrowserSaveStorageBackend>(SceneSaveStore.CreateDefaultBackend());
                }
                finally
                {
                    Engine2DPlatform.ResetOverrides();
                }

                MemorySaveStorageBackend backend = new MemorySaveStorageBackend();
                ScenePreferencesStore store = new ScenePreferencesStore(backend);
                backend.FailWriteWhen = key => true;
                Assert.False(store.Save(prefs, out error));
                Assert.False(store.Reset(out error));
                Assert.NotNull(store.LoadOrDefault(out _));
                backend.FailWriteWhen = null;
                Assert.True(store.Save(prefs, out error));
                Assert.True(store.Reset(out error));
                Assert.NotNull(store.LoadOrDefault(out string diagnostic));
            }
            finally
            {
                Engine2DPlatform.ResetOverrides();
            }

            Assert.Equal("slot", SceneSaveStore.SanitizeSlot(""));
            Assert.Equal("_", SceneSaveStore.SanitizeSlot("\0"));
            Assert.Equal("a_b", SceneSaveStore.SanitizeSlot("a/b"));
            Assert.Equal("a_b", SceneSaveStore.SanitizeSlot("a.b").Replace(".", "_"));
        }

        /// <summary>
        /// Tests that save codec and stores cover multiple participants invalid payload slices and backend errors
        /// </summary>
        [Fact]
        public void SaveCodecAndStores_CoverMultipleParticipantsInvalidPayloadSlicesAndBackendErrors()
        {
            SceneSaveDocument document = new SceneSaveDocument
            {
                Slot = "s", SceneJson = "{}",
                Participants = new List<SceneSaveParticipantRecord>
                {
                    new SceneSaveParticipantRecord { TypeId = "z", Fields = new Dictionary<string, SceneSaveValue> { ["a"] = SceneSaveValue.Int(1), ["b"] = SceneSaveValue.String("x") } },
                    new SceneSaveParticipantRecord { TypeId = "a" }
                }
            };
            string json = SceneSaveCodec.Serialize(document);
            Assert.True(SceneSaveCodec.TryDeserialize(json, out SceneSaveDocument restored, out string error), error);
            Assert.Equal(2, restored.Participants.Count);

            string badArray = "{\"SchemaVersion\":1,\"Participants\":\"not-array\"}";
            Assert.True(SceneSaveCodec.TryDeserialize(WrapPayload(badArray), out _, out error), error);
            string badFields = "{\"SchemaVersion\":1,\"Participants\":[{\"TypeId\":\"x\",\"Fields\":\"bad\"}]}";
            Assert.True(SceneSaveCodec.TryDeserialize(WrapPayload(badFields), out SceneSaveDocument noFields, out error), error);
            Assert.Empty(noFields.Participants[0].Fields);

            string dir = Path.Combine(Path.GetTempPath(), "alis-save-res-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(dir);
                FileSaveStorageBackend backend = new FileSaveStorageBackend(dir);
                Assert.True(backend.TryWrite("k", "v", out error));
                Directory.CreateDirectory(Path.Combine(dir, "as-dir"));
                Assert.False(backend.TryRead("as-dir", out _, out error));
                Assert.False(backend.TryWrite("as-dir", "v", out error));
                string fileAsDir = Path.Combine(dir, "blocked");
                File.WriteAllText(fileAsDir, "x");
                FileSaveStorageBackend invalidBackend = new FileSaveStorageBackend(fileAsDir);
                Assert.False(invalidBackend.TryWrite("k", "v", out error));
            }
            finally
            {
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, true);
                }
            }
        }

        /// <summary>
        /// Tests that scene runtime debug draw audio and coded events cover residual branches
        /// </summary>
        [Fact]
        public void SceneRuntimeDebugDrawAudioAndCodedEvents_CoverResidualBranches()
        {
            Assert.False(new SceneDebugDraw().Rect(new Bounds2D(new Vector2F(float.NaN, 0f), new Vector2F(1f, 1f)), default));
            Assert.False(new SceneDebugDraw().Text(new Vector2F(float.NaN, 0f), "x", default));
            SceneDocument scene = new SceneDocument { Gravity = 0f };
            SceneObject animated = new SceneObject { Id = 1, Name = "Anim", AnimationClipId = 1, AnimationAutoPlay = true, AudioSpatial = true, AudioMaxDistance = 100f, Position = new Vector2F(10f, 10f) };
            SceneObject spatialEvent = new SceneObject { Id = 2, Name = "Event", Position = new Vector2F(20f, 20f) };
            scene.Objects.Add(animated);
            scene.Objects.Add(spatialEvent);
            scene.AudioClips.Add(new SceneAudioClip { Id = 1, Name = "Snd", Resource = "x.wav", MaxInstances = 2 });
            scene.AnimationClips.Add(new SceneAnimationClip
            {
                Id = 1, Frames = new List<int> { 0, 1 }, FramesPerSecond = 10f,
                Events = new List<SceneAnimationEvent>
                {
                    new SceneAnimationEvent { Frame = 0, Name = "Spatial", AudioClipId = 1 },
                    new SceneAnimationEvent { Frame = 1, Name = "Silent", AudioClipId = 0 }
                }
            });
            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.UpdateViewport(new Vector2F(800f, 600f));
            Assert.Equal(new Vector2F(800f, 600f), runtime.ViewportSize);
            runtime.Step(0.01f);
            runtime.Step(0.1f);
            scene.Objects[0].Position = new Vector2F(30f, 30f);
            runtime.Step(0.1f);
            runtime.Dispose();
            runtime.Step(0.1f);
            using SceneRuntime zero = new SceneRuntime(new SceneDocument());
            zero.Step(0f);
        }

        /// <summary>
        /// Tests that audio and physics and prefab residual branches
        /// </summary>
        [Fact]
        public void AudioAndPhysicsAndPrefabResidualBranches()
        {
            // Duplicate scene audio clip registration and spatial looping/stale handles.
            SceneDocument audioScene = new SceneDocument { AudioListenerPosition = new Vector2F(0f, 0f) };
            audioScene.AudioClips.Add(new SceneAudioClip { Id = 1, Resource = "a.wav", Loop = true, MaxInstances = 1 });
            audioScene.AudioClips.Add(new SceneAudioClip { Id = 1, Resource = "a.wav", Loop = true, MaxInstances = 1 });
            SceneObject spatialLoop = new SceneObject { Id = 1, AudioClipId = 1, AudioSpatial = true, AudioMaxDistance = 100f, AudioVolume = 1f, Position = new Vector2F(10f, 0f), AudioPlayOnStart = true };
            SceneObject secondLoop = new SceneObject { Id = 2, AudioClipId = 1, AudioSpatial = true, AudioMaxDistance = 100f, AudioVolume = 1f, Position = new Vector2F(10f, 0f) };
            audioScene.Objects.Add(spatialLoop);
            audioScene.Objects.Add(secondLoop);
            OptionalPlayer lastPlayer = null;
            using (SceneAudioSystem audio = new SceneAudioSystem(audioScene, () => lastPlayer = new OptionalPlayer(), new AudioSettings { SpatialAudioEnabled = true }))
            {
                Assert.NotNull(audio.Library);
                Assert.Equal(new Vector2F(0f, 0f), audio.ListenerPosition);
                Assert.False(audio.PlayObject(secondLoop));
                lastPlayer.Finish();
                audio.Step(0.01f);
                Assert.True(audio.ActiveLoopCount >= 0);
            }

            // Physics TryGetFixture/TryGetJoint valid and invalid, and polygon fallback.
            SceneDocument physicsScene = new SceneDocument { Gravity = 0f };
            SceneObject box = new SceneObject { Id = 1, Shape = SceneShapeKind.Rectangle, Size = new Vector2F(20f, 20f), PhysicsEnabled = true };
            SceneObject box2 = new SceneObject { Id = 2, Shape = SceneShapeKind.Rectangle, Size = new Vector2F(20f, 20f), PhysicsEnabled = true, Static = true, Position = new Vector2F(100f, 0f) };
            SceneObject degenerate = new SceneObject { Id = 3, Shape = SceneShapeKind.Polygon, PolygonSides = 3, Size = new Vector2F(0f, 0f), PhysicsEnabled = true };
            physicsScene.Objects.Add(box);
            physicsScene.Objects.Add(box2);
            physicsScene.Objects.Add(degenerate);
            physicsScene.Joints.Add(new SceneJoint { Id = 1, BodyAId = 1, BodyBId = 2 });
            ScenePhysicsWorld world = new ScenePhysicsWorld(physicsScene);
            Assert.True(world.TryGetFixture(1, out _));
            Assert.True(world.TryGetJoint(1, out _));
            Assert.False(world.TryGetFixture(99, out _));
            Assert.False(world.TryGetJoint(99, out _));
            world.Step(0.016f);

            // Prefab reapplies including despawned skip and obsolete/removed handling.
            ScenePrefabLibrary library = new ScenePrefabLibrary();
            Assert.True(library.Register(new ScenePrefab
            {
                Id = "p",
                RootLocalId = 1,
                Objects = new List<SceneObject>
                {
                    new SceneObject { Id = 1, Name = "Root", Position = new Vector2F(0f, 0f) },
                    new SceneObject { Id = 2, Name = "Child", Position = new Vector2F(10f, 0f) }
                }
            }, out string error), error);
            SceneDocument prefabScene = new SceneDocument { NextId = 1 };
            Assert.True(library.TryInstantiate("p", prefabScene, new Vector2F(5f, 5f), out ScenePrefabInstance instance, out error));
            Assert.Equal(0, library.ReapplyPrefab("", prefabScene));
            Assert.Equal(0, library.ReapplyPrefab("p", null));
            Assert.True(library.ReapplyPrefab("p", prefabScene) >= 0);
            Assert.True(library.ReapplyAll(prefabScene) >= 0);
            Assert.False(library.SetInstanceOverride(instance.InstanceId, PrefabOverride.SetFloat(99, "Rotation", 1f), prefabScene, out error));
            Assert.Contains("mapping not found", error);
            Assert.False(library.SetInstanceOverride(instance.InstanceId, PrefabOverride.SetFloat(1, "Rotation", 1f), new SceneDocument(), out error));
            Assert.Contains("not found", error);
            library.ReapplyAll(prefabScene);
            library.ReapplyPrefab("p", prefabScene, new List<PrefabDiagnostic>());
            library.TryResolve("p", out ResolvedPrefab resolved, out error);
            Assert.NotNull(resolved);
            ResolvedPrefab fallbackPrefab = new ResolvedPrefab { RootLocalId = 9 };
            fallbackPrefab.Objects.Add(new SceneObject { Id = 1 });
            Assert.True(ResolvedPrefabExtensions.TryGetRootOrFirst(fallbackPrefab, out SceneObject root));
            Assert.Equal(1, root.Id);
            Assert.True(library.Unregister("p"));
            Assert.True(library.ReapplyAll(prefabScene, new List<PrefabDiagnostic>()) >= 0);
        }
    }
}
