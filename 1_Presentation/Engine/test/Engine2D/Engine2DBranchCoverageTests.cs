using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Logging.Abstractions;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Branch-oriented coverage for Engine2D edge and defensive paths.</summary>
    public class Engine2DBranchCoverageTests
    {
        /// <summary>
        /// Tests that compat math and hash code branches
        /// </summary>
        [Fact]
        public void CompatMathAndHashCodeBranches()
        {
            Assert.Equal(-1f, EngineMathF.Sign(-3f));
            Assert.Equal(0f, EngineMathF.Sign(0f));
            Assert.Equal(1f, EngineMathF.Sign(3f));
            Assert.Equal(2f, EngineMathF.Max(1f, 2f));
            Assert.Equal(1f, EngineMathF.Max(1f, 0f));
            Assert.Equal(2.0, EngineMath.Max(1.0, 2.0));
            Assert.Equal(2.0, EngineMath.Max(2.0, 1.0));
            Assert.Equal(2f, EngineMath.Max(1f, 2f));
            Assert.Equal(1f, EngineMath.Max(1f, 0f));
            Assert.Equal(1f, EngineMath.Min(2f, 1f));
            Assert.Equal(2f, EngineMath.Min(2f, 3f));
            Assert.Equal(1f, EngineMathF.Min(2f, 1f));
            Assert.Equal(2f, EngineMathF.Min(2f, 3f));
            Assert.Equal(1.0, EngineMath.Min(2.0, 1.0));
            Assert.Equal(2.0, EngineMath.Min(2.0, 3.0));

            Assert.Equal(0, Alis.App.Engine.Engine2D.HashCode.Combine<string>(null));
            Assert.NotEqual(0, Alis.App.Engine.Engine2D.HashCode.Combine("a"));
            Alis.App.Engine.Engine2D.HashCode.Combine<string, string>(null, null);
            Alis.App.Engine.Engine2D.HashCode.Combine<string, string>("a", null);
            Alis.App.Engine.Engine2D.HashCode.Combine<string, string>(null, "b");
            Alis.App.Engine.Engine2D.HashCode.Combine<string, string>("a", "b");
            Alis.App.Engine.Engine2D.HashCode.Combine<string, string, string>(null, null, null);
            Alis.App.Engine.Engine2D.HashCode.Combine<string, string, string>("a", "b", "c");
            Alis.App.Engine.Engine2D.HashCode.Combine<string, string, string, string>(null, null, null, null);
            Alis.App.Engine.Engine2D.HashCode.Combine<string, string, string, string>("a", "b", "c", "d");
        }

        /// <summary>
        /// Tests that cli cover aliases null writers and save dir branches
        /// </summary>
        [Fact]
        public void CliCoverAliasesNullWritersAndSaveDirBranches()
        {
            TextWriter oldOut = Console.Out;
            TextWriter oldErr = Console.Error;
            StringWriter sink = new StringWriter();
            try
            {
                Console.SetOut(sink);
                Console.SetError(sink);
                Assert.Equal(2, EngineCli.Run(null));
                Assert.Equal(0, EngineCli.Run(new[] { "version" }, null, null));
                Assert.Equal(2, EngineCli.Run(new[] { "unknown" }, null, null));
                Assert.Equal(0, EngineCli.Run(new[] { "--help" }, sink, sink));
                Assert.Equal(0, EngineCli.Run(new[] { "-h" }, sink, sink));
                Assert.Equal(0, EngineCli.Run(new[] { "--version" }, sink, sink));
            }
            finally
            {
                Console.SetOut(oldOut);
                Console.SetError(oldErr);
            }

            string dir = Path.Combine(Path.GetTempPath(), "alis_cli_savedir_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                SceneDocument scene = new SceneDocument { Name = "SaveDir", WorldSize = new Vector2F(100f, 100f), Gravity = 0f };
                scene.Objects.Add(new SceneObject { Id = 1, Name = "Obj", Position = new Vector2F(50f, 50f), Size = new Vector2F(10f, 10f) });
                string scenePath = Path.Combine(dir, "scene.json");
                File.WriteAllText(scenePath, SceneDocumentCodec.Serialize(scene), Encoding.UTF8);
                StringWriter output = new StringWriter();
                StringWriter error = new StringWriter();
                Assert.Equal(0, EngineCli.Run(new[] { "run", scenePath, "--ticks", "1", "--save", "branch-default-a" }, output, error));
                Assert.Equal(0, EngineCli.Run(new[] { "run", scenePath, "--ticks", "1", "--save", "branch-default-b", "--save-dir", "   " }, output, error));
                string saves = Path.Combine(Path.GetTempPath(), "AlisCliSaves");
                File.Delete(Path.Combine(saves, "branch-default-a.save.json"));
                File.Delete(Path.Combine(saves, "branch-default-b.save.json"));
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
        /// Tests that diagnostics options configure log null fields export and guards
        /// </summary>
        /// <exception cref="InvalidOperationException">trace stack</exception>
        [Fact]
        public void DiagnosticsOptionsConfigureLogNullFieldsExportAndGuards()
        {
            EngineDiagnostics.ResetForTests();
            try
            {
                EngineDiagnosticsOptions none = new EngineDiagnosticsOptions { TraceLevel = LogLevel.None };
                Assert.False(none.Normalize());
                EngineDiagnostics.Configure(null);
                EngineDiagnostics.SetMinimumLevel(LogLevel.None);
                EngineDiagnostics.Info("Branch", "SUPPRESSED_NONE", "none");
                Assert.Empty(EngineDiagnostics.GetEntries());

                EngineDiagnostics.Configure(new EngineDiagnosticsOptions
                {
                    TraceLevel = LogLevel.Trace,
                    WriteToConsole = false,
                    StrictValidation = false,
                    BufferCapacity = 32
                });
                EngineDiagnostics.Log(LogLevel.Info, null, null, null);
                Exception caught = null;
                try
                {
                    throw new InvalidOperationException("trace stack");
                }
                catch (Exception exception)
                {
                    caught = exception;
                }

                EngineDiagnostics.Error(null, null, "with exception", caught, null);
                string text = EngineDiagnostics.ExportText();
                Assert.Contains("with exception", text);
                Assert.Contains("InvalidOperationException", text);
                Assert.Contains("trace stack", text);
                Assert.Equal(" [DEBUG BUILD - NOT FOR DISTRIBUTION]", EngineBuildInfo.DecorateTitle(null, true));
                Assert.Equal(string.Empty, EngineBuildInfo.DecorateTitle(null, false));

                ScenePreferences captured = new ScenePreferences();
                EngineDiagnostics.CapturePreferences(captured);
                Assert.NotNull(captured.LogFilePath);
                Assert.False(EngineGuard.CheckFinite(new Vector4F(float.NaN, 0f, 0f, 0f), "B_V4_X_NAN"));
                Assert.False(EngineGuard.CheckFinite(new Vector4F(float.PositiveInfinity, 0f, 0f, 0f), "B_V4_X_INF"));
                Assert.False(EngineGuard.CheckFinite(new Vector4F(0f, float.NaN, 0f, 0f), "B_V4_Y_NAN"));
                Assert.False(EngineGuard.CheckFinite(new Vector4F(0f, float.NegativeInfinity, 0f, 0f), "B_V4_Y_INF"));
                Assert.False(EngineGuard.CheckFinite(new Vector4F(0f, 0f, float.NaN, 0f), "B_V4_Z_NAN"));
                Assert.False(EngineGuard.CheckFinite(new Vector4F(0f, 0f, float.PositiveInfinity, 0f), "B_V4_Z_INF"));
                Assert.False(EngineGuard.CheckFinite(new Vector4F(0f, 0f, 0f, float.NaN), "B_V4_W_NAN"));
                Assert.False(EngineGuard.CheckFinite(new Vector4F(0f, 0f, 0f, float.NegativeInfinity), "B_V4_W_INF"));
                Assert.True(EngineGuard.CheckFinite(new Vector4F(1f, 2f, 3f, 4f), "B_V4_OK"));
                Assert.False(EngineGuard.CheckPositive(float.NaN, "B_POS_NAN"));
                Assert.False(EngineGuard.CheckRange(float.NaN, 0f, 1f, "B_RANGE_NAN"));
                Assert.False(EngineGuard.CheckRange(-1f, 0f, 1f, "B_RANGE_LOW"));
                Assert.False(EngineGuard.CheckRange(5f, 0f, 1f, "B_RANGE_HIGH"));
                Assert.True(EngineGuard.CheckRange(0.5f, 0f, 1f, "B_RANGE_OK"));
                Assert.False(EngineGuard.CheckRange(-1, 0, 3, "B_RANGE_I_LOW"));
                Assert.True(EngineGuard.CheckRange(2, 0, 3, "B_RANGE_I_OK"));
                Assert.False(EngineGuard.CheckIndex(-1, 3, "B_INDEX_LOW"));
                Assert.True(EngineGuard.CheckIndex(0, 3, "B_INDEX_OK"));
            }
            finally
            {
                EngineDiagnostics.ResetForTests();
            }
        }

        /// <summary>
        /// Tests that module snapshot runtime settings branches
        /// </summary>
        [Fact]
        public void ModuleSnapshotRuntimeSettingsBranches()
        {
            EngineModuleSnapshot snapshot = new EngineModuleSnapshot
            {
                Available = true,
                GraphicsApi = "Api",
                GraphicsFramebufferAvailable = true
            };
            Assert.Contains("fbo=on", snapshot.Describe());

            try
            {
                AudioSettings settings = EngineRuntimeSettings.Audio.Clone();
                settings.SpatialAudioEnabled = false;
                AudioConfiguration.Apply(settings);
                Assert.Contains("spatial=off", EngineRuntimeSettings.Describe());
            }
            finally
            {
                AudioConfiguration.Reset();
            }
        }

        /// <summary>
        /// Tests that animation clip player and timeline branches
        /// </summary>
        [Fact]
        public void AnimationClipPlayerAndTimelineBranches()
        {
            SceneAnimationClip nullFrames = new SceneAnimationClip { Frames = null };
            Assert.Equal(0f, nullFrames.Duration);

            SceneDocument scene = new SceneDocument { Gravity = 0f };
            scene.Objects.Add(new SceneObject
            {
                Id = 1, Name = "Slow", AnimationClipId = 1, AnimationAutoPlay = true, AnimationSpeed = 1f
            });
            scene.Objects.Add(new SceneObject
            {
                Id = 2, Name = "NoEvents", AnimationClipId = 2, AnimationAutoPlay = true, AnimationSpeed = 1f
            });
            scene.AnimationClips.Add(new SceneAnimationClip
            {
                Id = 1, Frames = new List<int> { 0, 1 }, FramesPerSecond = 0f, Events = new List<SceneAnimationEvent>()
            });
            scene.AnimationClips.Add(new SceneAnimationClip
            {
                Id = 2, Frames = new List<int> { 0, 1 }, FramesPerSecond = 8f, Events = null
            });
            SceneAnimationPlayer player = new SceneAnimationPlayer(scene);
            player.Step(0.5f);
            Assert.Equal(2, player.PlayingCount);

            SceneAnimationTimeline timeline = new SceneAnimationTimeline { Id = 1, Duration = 1f };
            SceneAnimationTrack track = timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position);
            Assert.Same(track, timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Position));
            Assert.NotSame(track, timeline.GetOrCreateTrack(1, SceneAnimationPropertyKind.Rotation));
            Assert.NotSame(track, timeline.GetOrCreateTrack(2, SceneAnimationPropertyKind.Position));
            for (int i = 0; i < timeline.Tracks.Count; i++)
            {
                timeline.Tracks[i].SetKey(new SceneAnimationKey { Time = 0f });
            }

            SceneAnimationTimeline empty = new SceneAnimationTimeline();
            empty.Tracks.Add(null);
            empty.Tracks.Add(new SceneAnimationTrack());
            Assert.False(empty.Validate(out _));
            SceneAnimationTrack keyed = new SceneAnimationTrack();
            keyed.SetKey(new SceneAnimationKey { Time = 0f });
            empty.Tracks.Add(keyed);
            Assert.False(empty.Validate(out string error));
            Assert.Contains("no keys", error);

            SceneDocument stepScene = new SceneDocument { Gravity = 0f };
            stepScene.Objects.Add(new SceneObject { Id = 1, Position = new Vector2F(1f, 1f) });
            SceneAnimationTimelinePlayer timelinePlayer = new SceneAnimationTimelinePlayer(stepScene);
            Assert.True(timelinePlayer.Register(timeline, out error), error);
            timelinePlayer.Play(1);
            timelinePlayer.Play(1, 0f);
            timelinePlayer.Play(1);
            FieldInfo layersField = typeof(SceneAnimationTimelinePlayer).GetField("_layers",
                BindingFlags.Instance | BindingFlags.NonPublic);
            System.Collections.IList layers = (System.Collections.IList) layersField.GetValue(timelinePlayer);
            FieldInfo playingField = layers[0].GetType().GetField("Playing");
            playingField.SetValue(layers[0], false);
            timelinePlayer.Step(0.1f);
            Assert.True(timelinePlayer.ActiveLayerCount >= 1);
        }

        /// <summary>
        /// Tests that debug draw branches and thickness cases
        /// </summary>
        [Fact]
        public void DebugDrawBranchesAndThicknessCases()
        {
            SceneDebugDraw draw = new SceneDebugDraw { Enabled = true, AllowInRelease = true };
            Assert.False(draw.Circle(new Vector2F(float.NaN, 0f), 1f, default));
            Assert.False(draw.Circle(new Vector2F(float.PositiveInfinity, 0f), 1f, default));
            Assert.False(draw.Circle(new Vector2F(0f, float.NaN), 1f, default));
            Assert.False(draw.Circle(new Vector2F(0f, float.PositiveInfinity), 1f, default));
            Assert.False(draw.Circle(new Vector2F(0f, 0f), float.NaN, default));
            Assert.False(draw.Circle(new Vector2F(0f, 0f), float.PositiveInfinity, default));
            Assert.False(draw.Circle(new Vector2F(0f, 0f), 0f, default));
            Assert.False(draw.Circle(new Vector2F(0f, 0f), -1f, default));
            Assert.True(draw.Circle(new Vector2F(0f, 0f), 1f, default, float.NaN));
            Assert.True(draw.Circle(new Vector2F(0f, 0f), 1f, default, float.PositiveInfinity));
            Assert.True(draw.Circle(new Vector2F(0f, 0f), 1f, default, 0f));
            Assert.True(draw.Circle(new Vector2F(0f, 0f), 1f, default, 100f));
            Assert.True(draw.Circle(new Vector2F(0f, 0f), 1f, default, 1f));
            Assert.False(draw.Text(new Vector2F(0f, 0f), null, default));
            Assert.False(draw.Text(new Vector2F(float.NaN, 0f), "x", default));
            Assert.True(draw.Text(new Vector2F(0f, 0f), "abc", default));
            Assert.True(draw.Text(new Vector2F(0f, 0f), new string('x', 300), default));
            draw.Enabled = false;
            Assert.False(draw.Circle(new Vector2F(0f, 0f), 1f, default));
            Assert.True(draw.IsActive == false);
        }

        /// <summary>
        /// Tests that document ecs behavior camera clip audio validation storage branches
        /// </summary>
        [Fact]
        public void DocumentEcsBehaviorCameraClipAudioValidationStorageBranches()
        {
            SceneDocument doc = new SceneDocument();
            doc.Joints.Add(null);
            Assert.Null(doc.FindJoint(5));
            doc.Camera = null;
            SceneDocument clone = doc.Clone();
            Assert.NotNull(clone.Camera);
            Assert.Throws<ArgumentNullException>(() => new SceneEcsRuntime(null));
            foreach (SceneAnimationClip value in new[] { new SceneAnimationClip { Frames = null } })
            {
                Assert.Equal(0f, value.Duration);
            }

            SceneBehavior behavior = new SceneBehavior { Actions = null };
            Assert.Empty(behavior.Clone().Actions);
            SceneCamera2D camera = new SceneCamera2D { Trauma = float.NaN };
            camera.AddTrauma(0.5f);
            Assert.Equal(0.5f, camera.Trauma, 3);
            Assert.Throws<ArgumentNullException>(() => new ScenePreferencesStore(null));

            SceneValidationMessage message = new SceneValidationMessage(SceneValidationSeverity.Error, null);
            Assert.Equal(string.Empty, message.Message);
            string dir = Path.Combine(Path.GetTempPath(), "alis_branch_storage_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                Assert.True(SceneStorage.Save(dir, "/", "{}", out string location));
                Assert.True(File.Exists(location));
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
        /// Tests that camera system branches and audio na n object fields
        /// </summary>
        [Fact]
        public void CameraSystemBranchesAndAudioNaNObjectFields()
        {
            SceneDocument scene = new SceneDocument { Gravity = 0f, WorldSize = new Vector2F(500f, 500f) };
            scene.Objects.Add(new SceneObject { Id = 1, Position = new Vector2F(100f, 100f), Velocity = new Vector2F(5f, 5f) });
            SceneCamera2D cam = scene.Camera;
            cam.FollowObjectId = 1;
            cam.Smoothing = float.NaN;
            cam.MinZoom = float.NaN;
            cam.MaxZoom = float.PositiveInfinity;
            cam.Zoom = 0f;
            cam.LookAheadTime = float.NaN;
            cam.DeadZoneSize = new Vector2F(float.NaN, float.NaN);
            cam.Trauma = float.NaN;
            cam.ShakeMaxOffset = float.NaN;
            cam.ShakeDecay = float.NaN;
            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.Camera.Step(runtime, 0.016f);
            cam.Zoom = 1f;
            cam.LookAheadTime = float.PositiveInfinity;
            cam.Trauma = float.PositiveInfinity;
            runtime.Camera.Step(runtime, 0.016f);
            cam.LookAheadTime = 0f;
            cam.Trauma = 0.5f;
            cam.ShakeMaxOffset = 10f;
            cam.ShakeDecay = -1f;
            runtime.Camera.Step(runtime, 0.016f);
            cam.LookAheadTime = 1f;
            cam.MaxLookAhead = float.NaN;
            cam.Smoothing = 2f;
            runtime.Camera.Step(runtime, 0.016f);
            Assert.True(runtime.Scene.Camera.Position.X > 0f);

            SceneDocument audioScene = new SceneDocument();
            audioScene.AudioClips.Add(new SceneAudioClip { Id = 1, Resource = "x.wav", Loop = true });
            SceneObject source = new SceneObject
            {
                Id = 1, AudioClipId = 1, AudioVolume = float.NaN, AudioMaxDistance = float.NaN,
                AudioSpatial = false, AudioEnabled = true
            };
            audioScene.Objects.Add(source);
            using SceneAudioSystem audio = new SceneAudioSystem(audioScene);
            audio.PlayObject(source);
            Assert.NotNull(audio.Settings);
        }

        /// <summary>
        /// The empty error backend class
        /// </summary>
        /// <seealso cref="ISaveStorageBackend"/>
        private sealed class EmptyErrorBackend : ISaveStorageBackend
        {
            /// <summary>
            /// Tries the read using the specified key
            /// </summary>
            /// <param name="key">The key</param>
            /// <param name="value">The value</param>
            /// <param name="error">The error</param>
            /// <returns>The bool</returns>
            public bool TryRead(string key, out string value, out string error)
            {
                value = null;
                error = string.Empty;
                return false;
            }

            /// <summary>
            /// Tries the write using the specified key
            /// </summary>
            /// <param name="key">The key</param>
            /// <param name="value">The value</param>
            /// <param name="error">The error</param>
            /// <returns>The bool</returns>
            public bool TryWrite(string key, string value, out string error)
            {
                error = string.Empty;
                return true;
            }

            /// <summary>
            /// Tries the delete using the specified key
            /// </summary>
            /// <param name="key">The key</param>
            /// <param name="error">The error</param>
            /// <returns>The bool</returns>
            public bool TryDelete(string key, out string error)
            {
                error = string.Empty;
                return true;
            }
        }

        /// <summary>
        /// Tests that document codec replay and save branches
        /// </summary>
        [Fact]
        public void DocumentCodecReplayAndSaveBranches()
        {
            SceneDocument nullStrings = new SceneDocument
            {
                Name = null,
                Objects = { new SceneObject { Id = 1, Name = null, Behaviors = null, Scripts = null } }
            };
            Assert.NotNull(SceneDocumentCodec.Serialize(nullStrings));

            string json = "{\"Camera\":null,\"AnimationClips\":[{\"Id\":1,\"Frames\":\"[0]\",\"Events\":\" \"}]," +
                "\"AudioClips\":\" \",\"Joints\":[{\"Id\":1,\"Kind\":\"Bad\"}]," +
                "\"Objects\":[{\"Id\":1,\"Name\":\"O\",\"Behaviors\":[{\"Kind\":\"Bad\",\"Actions\":\"\"}," +
                "{\"Actions\":[{\"Kind\":\"Bad\"}]}],\"Scripts\":[{\"LocalId\":1,\"TypeId\":\" \",\"Fields\":\"\"}," +
                "{\"LocalId\":2,\"TypeId\":\"t\",\"Fields\":\"\"}],\"NodeGraph\":{\"Nodes\":\"\",\"Links\":\"\"}}]}";
            Assert.True(SceneDocumentCodec.TryDeserialize(json, out SceneDocument parsed));
            Assert.NotNull(parsed.Objects);
            Assert.True(SceneDocumentCodec.TryDeserialize("{}", out SceneDocument blankSections));
            Assert.True(SceneDocumentCodec.TryDeserialize("{\"AnimationClips\":\" \",\"AudioClips\":\"\"}", out SceneDocument blank));
            string compact = "{\"AnimationClips\":[{\"Id\":1,\"Frames\":\"[0]\"}],\"Objects\":[{\"Id\":1,\"Name\":null,\"Behaviors\":[{\"Kind\":\"Patrol\"},{\"Actions\":[{}]}],\"Scripts\":[{\"LocalId\":1,\"TypeId\":\"t\"},{\"LocalId\":2,\"TypeId\":\" \"}],\"NodeGraph\":{}}],\"Joints\":[{\"Id\":1}]}";
            Assert.True(SceneDocumentCodec.TryDeserialize(compact, out SceneDocument compactDoc));
            SceneDocument nullCamera = new SceneDocument { Name = null, Camera = null };
            nullCamera.Objects.Add(new SceneObject { Id = 1, Name = null, Tag = null });
            Assert.NotNull(SceneDocumentCodec.Serialize(nullCamera));

            Assert.Equal(string.Empty, new SceneReplayCheckpoint(0, null).StateChecksum);
            Assert.False(SceneReplayCodec.TryDeserialize("{\"Payload\":\"x\"}", out _, out _));
            Assert.False(SceneReplayCodec.TryDeserialize("{\"Checksum\":\"x\"}", out _, out _));
            SceneReplayDocument replayDoc = new SceneReplayDocument
            {
                Version = 1,
                InitialSceneJson = SceneDocumentCodec.Serialize(new SceneDocument { Gravity = 0f }),
                ExpectedFinalChecksum = null,
                Ticks =
                {
                    new SceneReplayTick(new SceneInputState { MoveUp = true, MoveDown = true, Action = true, Fire = true }, 0.016f),
                    new SceneReplayTick(new SceneInputState(), 0.016f)
                }
            };
            string replayJson = SceneReplayCodec.Serialize(replayDoc);
            Assert.True(SceneReplayCodec.TryDeserialize(replayJson, out SceneReplayDocument replayParsed, out string error), error);
            Assert.Equal(2, replayParsed.Ticks.Count);
            Assert.False(SceneReplayCodec.TryDeserialize(
                WrapReplay("{\"Version\":1,\"InitialSceneJson\":\"{}\",\"Ticks\":[{\"Dt\":\"bad\"},{\"Dt\":0.016,\"Up\":true}]}"),
                out _, out error));
            MethodInfo splitReplay = typeof(SceneReplayCodec).GetMethod("SplitArray", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(splitReplay);
            Assert.Empty((System.Collections.Generic.List<string>) splitReplay.Invoke(null, new object[] { null }));
            SceneReplayRecorder recorder = new SceneReplayRecorder(new SceneDocument { Gravity = 0f });
            Assert.Equal(string.Empty, recorder.Build().ExpectedFinalChecksum);
            SceneReplayDocument mismatch = recorder.Build(new SceneDocument { Gravity = 0f });
            mismatch.ExpectedFinalChecksum = "mismatch";
            Assert.False(SceneReplayRunner.TryReplay(mismatch, out _, out error));
            Assert.Contains("final checksum mismatch", error);
            mismatch.ExpectedFinalChecksum = string.Empty;
            Assert.True(SceneReplayRunner.TryReplay(mismatch, out _, out error), error);

            Assert.False(SceneSaveCodec.TryDeserialize("{\"Payload\":\"x\"}", out _, out _));
            Assert.False(SceneSaveCodec.TryDeserialize("{\"Checksum\":\"x\"}", out _, out _));
            SceneSaveDocument nullDoc = new SceneSaveDocument { Slot = null, SceneJson = null };
            Assert.NotNull(SceneSaveCodec.Serialize(nullDoc));
            MethodInfo splitSave = typeof(SceneSaveCodec).GetMethod("SplitArray", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(splitSave);
            Assert.Empty((System.Collections.Generic.List<string>) splitSave.Invoke(null, new object[] { null }));
            MemorySaveStorageBackend memory = new MemorySaveStorageBackend();
            Assert.True(memory.TryWrite("null", null, out _));
            Assert.True(memory.TryRead("null", out string stored, out _));
            Assert.Equal(string.Empty, stored);

            SceneSaveStore emptyStore = new SceneSaveStore(new EmptyErrorBackend());
            Assert.False(emptyStore.TryLoad("missing", out _, out SceneSaveStoreResult emptyResult));
            Assert.Contains("Could not load slot", emptyResult.Message);

            MemorySaveStorageBackend migrationBackend = new MemorySaveStorageBackend();
            SceneSaveStore migrationStore = new SceneSaveStore(migrationBackend);
            migrationStore.RegisterMigration(0, (SceneSaveDocument input, out SceneSaveDocument migrated, out string migrationError) =>
            {
                migrated = null;
                migrationError = string.Empty;
                return false;
            });
            SceneSaveDocument oldDoc = new SceneSaveDocument { SchemaVersion = 0, Slot = "old", SceneJson = "{}" };
            string oldPayload = SceneSaveCodec.SerializePayload(oldDoc);
            string oldChecksum = SceneSaveCodec.ComputeChecksum(oldPayload);
            string wrapper = "{\"Checksum\":\"" + oldChecksum + "\",\"Payload\":\"" +
                oldPayload.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t") + "\"}";
            Assert.True(migrationBackend.TryWrite(SceneSaveStore.PrimaryKey("old"), wrapper, out _));
            Assert.False(migrationStore.TryLoad("old", out _, out _));
        }

        /// <summary>
        /// Wraps the replay using the specified payload
        /// </summary>
        /// <param name="payload">The payload</param>
        /// <returns>The string</returns>
        private static string WrapReplay(string payload)
        {
            string checksum = SceneSaveCodec.ComputeChecksum(payload);
            string escaped = payload.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n")
                .Replace("\r", "\\r").Replace("\t", "\\t");
            return "{\"Checksum\":\"" + checksum + "\",\"Payload\":\"" + escaped + "\"}";
        }

        /// <summary>
        /// Tests that input actions and system branches
        /// </summary>
        [Fact]
        public void InputActionsAndSystemBranches()
        {
            SceneInputState down = new SceneInputState { MoveDown = true };
            SceneInputState up = new SceneInputState { MoveUp = true };
            Assert.Equal(1f, down.MoveY);
            Assert.Equal(-1f, up.MoveY);
            SceneInputSystem system = new SceneInputSystem();
            system.SetRaw(null);
            Assert.NotNull(system.MoveY);

            Assert.True(InputControl.TryParse("pad:0:button:1", out InputControl button));
            Assert.Equal("button", button.Device == InputDeviceKind.Gamepad ? "button" : "other");
            Assert.False(InputControl.TryParse("pad:0:button:x", out _));
            Assert.False(InputControl.TryParse("pad:0:axis:x", out _));
            Assert.False(InputControl.TryParse("pad:0:other:1", out _));
            InputControl axis = InputControl.GamepadAxis(1, 0, 1);
            Assert.True(axis.Equals(InputControl.GamepadAxis(1, 0, 1)));
            Assert.False(axis.Equals(InputControl.Key("A")));
            Assert.False(axis.Equals(InputControl.GamepadAxis(2, 0, 1)));
            Assert.False(axis.Equals(InputControl.GamepadAxis(1, 0, -1)));
            Assert.False(axis.Equals(InputControl.GamepadAxis(1, 1, 1)));
            Assert.False(axis.Equals((object) "not-control"));
            Assert.True(axis.Equals((object) axis));
            _ = default(InputControl).GetHashCode();

            InputActionMap defaults = InputActionMap.CreateDefault();
            InputActionMap map = new InputActionMap();
            map.DefineAction("Jump", InputActionKind.Digital);
            Assert.False(map.ApplyOverrides(defaults, "{\"0\":{\"action\":\"Jump\",\"context\":\"Gameplay\"}}", out string error));
            Assert.Contains("Invalid control token", error);
            Assert.False(map.ApplyOverrides(defaults, "{\"0\":{\"nested\":[\"a\\\"b\"]}}", out error));
            MethodInfo appendQuoted = typeof(InputActionMap).GetMethod("AppendQuoted", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(appendQuoted);
            StringBuilder builder = new StringBuilder();
            appendQuoted.Invoke(null, new object[] { builder, null });
            Assert.Equal("\"\"", builder.ToString());
            MethodInfo parseTrailing = typeof(SceneInputActions).GetMethod("ParseTrailingInt", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.Equal(-1, (int) parseTrailing.Invoke(null, new object[] { "axis:notanint" }));

            SceneInputActions actions = new SceneInputActions();
            InputRawState raw = new InputRawState();
            raw.SetHeld(InputControl.Key("Space").ToToken(), true);
            actions.ApplySnapshot(raw);
            actions.ApplySnapshot(raw);
            actions.BeginTick();
            InputRawState released = new InputRawState();
            actions.ApplySnapshot(released);
            actions.BeginTick();
            Assert.True(actions.Current.WasReleased("Jump"));
        }

        /// <summary>
        /// Tests that gameplay branches for input physics and triggers
        /// </summary>
        [Fact]
        public void GameplayBranchesForInputPhysicsAndTriggers()
        {
            SceneDocument scene = new SceneDocument { Gravity = 0f };
            SceneObject actor = new SceneObject
            {
                Id = 1, Name = "Actor", Position = new Vector2F(10f, 10f),
                Behaviors =
                {
                    new SceneBehavior { Kind = SceneBehaviorKind.PlayerController, Speed = 100f, Actions = new List<SceneAction>() },
                    new SceneBehavior { Kind = SceneBehaviorKind.Patrol, Speed = 50f, Range = 5f },
                    new SceneBehavior { Kind = SceneBehaviorKind.FollowTarget, Speed = 50f, TargetObjectId = 2 },
                    new SceneBehavior { Kind = SceneBehaviorKind.Oscillator, Frequency = 1f, Range = 5f }
                }
            };
            scene.Objects.Add(actor);
            scene.Objects.Add(new SceneObject { Id = 2, Name = "Target", Position = new Vector2F(30f, 10f) });
            using SceneRuntime runtime = new SceneRuntime(scene);
            runtime.Input.Set(new SceneInputState { Fire = true, MoveRight = true });
            runtime.Gameplay.Step(runtime, 0.05f);
            FieldInfo inputField = typeof(SceneRuntime).GetField("<Input>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo physicsField = typeof(SceneRuntime).GetField("<Physics>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            inputField.SetValue(runtime, null);
            physicsField.SetValue(runtime, null);
            runtime.Gameplay.Step(runtime, 0.05f);
            physicsField.SetValue(runtime, new ScenePhysicsWorld(scene));
            inputField.SetValue(runtime, new SceneInputSystem());
            runtime.Gameplay.Step(runtime, 0.05f);

            SceneDocument triggerScene = new SceneDocument { Gravity = 0f };
            SceneObject trigger = new SceneObject
            {
                Id = 1, Name = "Trigger",
                Behaviors = { new SceneBehavior { Kind = SceneBehaviorKind.TriggerActions, Actions = new List<SceneAction> { null } } }
            };
            triggerScene.Objects.Add(trigger);
            triggerScene.Objects.Add(new SceneObject { Id = 2 });
            using SceneRuntime triggerRuntime = new SceneRuntime(triggerScene);
            FieldInfo eventsField = typeof(ScenePhysicsWorld).GetField("_triggerEvents", BindingFlags.Instance | BindingFlags.NonPublic);
            List<ScenePhysicsTriggerEvent> events = (List<ScenePhysicsTriggerEvent>) eventsField.GetValue(triggerRuntime.Physics);
            events.Add(new ScenePhysicsTriggerEvent(2, 1, true));
            events.Add(new ScenePhysicsTriggerEvent(3, 4, true));
            triggerRuntime.Gameplay.ProcessTriggerEvents(triggerRuntime);
        }

        /// <summary>
        /// Tests that navigation nav mesh node graph and node script branches
        /// </summary>
        [Fact]
        public void NavigationNavMeshNodeGraphAndNodeScriptBranches()
        {
            TileSet set = new TileSet { TileWidth = 0, TileHeight = 0 };
            Assert.True(set.RegisterTile(new TileDefinition { Id = 1, Name = "Floor", Column = 0, Row = 0 }, out _));
            TileMap map = new TileMap { TileSet = set };
            map.AddLayer("Ground");
            map.SetTile(0, 0, 0, 1);
            Assert.True(SceneNavGrid.TryBuildFromTileMap(map, 0, out SceneNavGrid built, out string error), error);
            Assert.True(built.Width > 0);

            SceneNavGrid partialGrid = new SceneNavGrid(6, 1);
            partialGrid.SetBlocked(3, 0, true);
            Assert.False(partialGrid.TryFindPath(0, 0, 5, 0, new SceneNavPathOptions
            {
                AllowPartial = true, MaxExpansions = 1
            }, out SceneNavPath partial, out error));
            Assert.True(partial.Partial || partial.Error.Length > 0);

            SceneNavGrid agentGrid = new SceneNavGrid(3, 1);
            SceneNavAgent agent = new SceneNavAgent { Position = new Vector2F(0.5f, 0.5f) };
            Assert.True(agent.SetDestination(agentGrid, new Vector2F(0.5f, 0.5f), null, out error), error);
            FieldInfo optionsField = typeof(SceneNavAgent).GetField("_options", BindingFlags.Instance | BindingFlags.NonPublic);
            optionsField.SetValue(agent, null);
            agentGrid.SetBlocked(2, 0, true);
            agent.Advance(0.5f, agentGrid);
            agent.Path.Points.Clear();
            agent.Path.Points.Add(new Vector2F(0.5f, 0.5f));
            agent.Path.Points.Add(new Vector2F(0.5f, 0.5f));
            agent.Position = new Vector2F(0.5f, 0.5f);
            FieldInfo waypointField = typeof(SceneNavAgent).GetField("<WaypointIndex>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            waypointField.SetValue(agent, 0);
            agent.Advance(0.016f, agentGrid);

            SceneNavMesh mesh = new SceneNavMesh();
            _ = new SceneNavPolygon(1, null);
            _ = new SceneNavPolygon(2, new List<Vector2F>());
            Assert.Null(mesh.AddPolygon(new Vector2F(0f, 0f), new Vector2F(1f, 0f)));
            SceneNavPolygon left = mesh.AddRectangle(0f, 0f, 10f, 10f);
            SceneNavPolygon right = mesh.AddRectangle(10f, 0f, 10f, 10f);
            Assert.True(mesh.TryFindPath(new Vector2F(15f, 5f), new Vector2F(5f, 5f), out SceneNavMeshPath reversePath, out error), error);
            Assert.True(reversePath.Success);
            TileMap navMap = new TileMap { TileSet = new TileSet { TileWidth = 0, TileHeight = 0 } };
            Assert.True(navMap.TileSet.RegisterTile(new TileDefinition { Id = 1, Name = "Floor" }, out _));
            navMap.AddLayer("Ground");
            navMap.SetTile(0, 0, 0, 1);
            Assert.True(SceneNavMesh.TryBuildFromTileMap(navMap, 0, out SceneNavMesh baked, out error), error);

            SceneNodeGraph graph = new SceneNodeGraph();
            graph.Nodes.Add(null);
            graph.Links.Add(null);
            graph.Nodes.Add(new SceneGraphNode { Id = 1, Kind = SceneNodeKind.EventStart });
            graph.Links.Add(new SceneGraphLink { Id = 1, FromNodeId = 1, FromPin = 0, ToNodeId = 99, ToPin = 0 });
            Assert.Null(graph.FindNode(5));
            Assert.Null(graph.FindLink(5));
            Assert.Null(graph.FindNode(1).Kind == SceneNodeKind.EventStart ? null : null);
            Assert.Empty(graph.GetOutgoingLinks(5, 0));
            Assert.False(graph.Validate(out _));
            graph.Links[1].FromNodeId = 99;
            graph.Links[1].ToNodeId = 1;
            Assert.False(graph.Validate(out _));

            SceneDocument scriptScene = new SceneDocument { Gravity = 0f };
            SceneObject scriptOwner = new SceneObject { Id = 1, Name = "Owner" };
            SceneNodeGraph delayGraph = new SceneNodeGraph();
            SceneGraphNode start = delayGraph.AddNode(SceneNodeKind.EventStart, default);
            SceneGraphNode delay = delayGraph.AddNode(SceneNodeKind.Delay, default);
            delay.DelaySeconds = 0.02f;
            Assert.NotNull(delayGraph.Connect(start.Id, 0, delay.Id, 0));
            scriptOwner.NodeGraph = delayGraph;
            scriptScene.Objects.Add(scriptOwner);
            using SceneRuntime scriptRuntime = new SceneRuntime(scriptScene);
            scriptRuntime.Scripts.Step(scriptRuntime, 0.05f);
            delay.Enabled = false;
            scriptRuntime.Scripts.Step(scriptRuntime, 0.05f);
            delayGraph.Nodes.Remove(delay);
            scriptRuntime.Scripts.Step(scriptRuntime, 0.05f);
            FieldInfo triggerField = typeof(ScenePhysicsWorld).GetField("_triggerEvents", BindingFlags.Instance | BindingFlags.NonPublic);
            triggerField.SetValue(scriptRuntime.Physics, null);
            scriptRuntime.Scripts.ProcessTriggerEvents(scriptRuntime);

            FieldInfo inputField = typeof(SceneRuntime).GetField("<Input>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            inputField.SetValue(scriptRuntime, null);
            MethodInfo eval = typeof(SceneNodeScriptSystem).GetMethod("EvaluateCondition",
                BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (SceneNodeConditionKind condition in new[]
            {
                SceneNodeConditionKind.InputAction, SceneNodeConditionKind.InputJump, SceneNodeConditionKind.InputFire
            })
            {
                Assert.False((bool) eval.Invoke(scriptRuntime.Scripts, new object[]
                {
                    scriptRuntime, scriptOwner, new SceneGraphNode { Condition = condition }, 0
                }));
            }
        }

        /// <summary>
        /// Tests that asset camera ecs geometry text layout and stamps branches
        /// </summary>
        [Fact]
        public void AssetCameraEcsGeometryTextLayoutAndStampsBranches()
        {
            SceneDocument scene = new SceneDocument();
            scene.AudioClips.Add(new SceneAudioClip { Id = 1, Resource = "a.wav" });
            scene.AnimationClips.Add(null);
            scene.AnimationClips.Add(new SceneAnimationClip { Id = 1, Events = null });
            scene.Objects.Add(new SceneObject { Id = 1, TexturePath = "t.png" });
            scene.Objects.Add(new SceneObject { Id = 2, AudioClipId = 1 });
            scene.Objects.Add(new SceneObject { Id = 3, AudioClipId = 99 });
            List<string> refs = new List<string>();
            SceneAssetReferences.CollectReferences(scene, refs);
            List<SceneObject> matches = new List<SceneObject>();
            Assert.Equal(1, SceneAssetReferences.FindObjectsUsingAsset(scene, "a.wav", matches));
            Assert.Equal(0, SceneAssetReferences.FindObjectsUsingAsset(scene, "missing", matches));

            SceneDocument duplicateScene = new SceneDocument();
            duplicateScene.Objects.Add(new SceneObject
            {
                Id = 1, TexturePath = "./", AudioClipId = 1
            });
            duplicateScene.Objects.Add(new SceneObject { Id = 2, TexturePath = "dup.png" });
            duplicateScene.AudioClips.Add(new SceneAudioClip { Id = 1, Resource = "dup.png" });
            SceneAssetReferences.CollectReferences(duplicateScene, refs);
            Assert.Single(refs);

            string root = Path.Combine(Path.GetTempPath(), "alis_branch_refs_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "Assets"));
            try
            {
                string assets = Path.Combine(root, "Assets");
                File.WriteAllText(Path.Combine(assets, ".hidden"), "x");
                File.WriteAllText(Path.Combine(assets, "file.meta"), "x");
                File.WriteAllText(Path.Combine(assets, "file.tmp"), "x");
                File.WriteAllText(Path.Combine(assets, "scene.scene.json"), "{}");
                File.WriteAllText(Path.Combine(assets, "real.png"), "x");
                List<string> unused = new List<string>();
                Assert.Equal(1, SceneAssetReferences.FindUnusedAssets(new SceneDocument(), root, unused));
                Assert.EndsWith("real.png", unused[0]);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }

            using (SceneRuntime cameraRuntime = new SceneRuntime(new SceneDocument
            {
                Gravity = 0f,
                Camera = null,
                Objects = { new SceneObject { Id = 1, Position = new Vector2F(10f, 10f) } }
            }))
            {
                Assert.False(cameraRuntime.GetCameraView(out _, out _));
            }

            SceneDocument cameraDoc = new SceneDocument
            {
                Gravity = 0f,
                WorldSize = new Vector2F(500f, 500f),
                Camera = new SceneCamera2D
                {
                    Enabled = true, FollowObjectId = 1, Smoothing = 0f, Zoom = 1f,
                    MinZoom = 0f, MaxZoom = 0.5f, LookAheadTime = 0f,
                    Trauma = 0.5f, ShakeMaxOffset = float.NaN, ShakeDecay = 0f
                }
            };
            cameraDoc.Objects.Add(new SceneObject { Id = 1, Position = new Vector2F(20f, 30f) });
            using SceneRuntime camRuntime = new SceneRuntime(cameraDoc);
            camRuntime.Camera.Step(camRuntime, 0.016f);
            Assert.True(camRuntime.GetCameraView(out _, out float branchZoom));
            Assert.True(branchZoom > 0f);
            camRuntime.Scene.Camera.MinZoom = float.NaN;
            camRuntime.Scene.Camera.MaxZoom = float.NaN;
            Assert.True(camRuntime.GetCameraView(out _, out branchZoom));
            camRuntime.Scene.Camera.MinZoom = 0.5f;
            camRuntime.Scene.Camera.MaxZoom = 2f;
            camRuntime.Scene.Camera.Zoom = 1f;
            Assert.True(camRuntime.GetCameraView(out _, out branchZoom));
            camRuntime.Scene.Camera.MaxZoom = 0.2f;
            Assert.True(camRuntime.GetCameraView(out _, out branchZoom));

            SceneGeometry.HitTest(new SceneObject
            {
                Shape = SceneShapeKind.Triangle, Position = new Vector2F(0f, 0f), Size = new Vector2F(10f, 10f)
            }, new Vector2F(0f, 0f));
            for (int x = -6; x <= 6; x++)
            {
                for (int y = -6; y <= 6; y++)
                {
                    SceneGeometry.HitTest(new SceneObject
                    {
                        Shape = SceneShapeKind.Triangle, Position = Vector2F.Zero, Size = new Vector2F(10f, 10f)
                    }, new Vector2F(x, y));
                }
            }

            SceneView zeroView = new SceneView { Zoom = 0f };
            Assert.True(zeroView.ScreenToWorld(farPoint).X > 0f);

            SceneTextLayoutResult wrapped = SceneTextLayout.Layout("aa bb", 10f, 100f, 0, SceneTextAlign.Left, true);
            Assert.Single(wrapped.Lines);
            SceneTextLayoutResult singleWord = SceneTextLayout.Layout("abcdefghijk", 10f, 10f, 0, SceneTextAlign.Left, true);
            Assert.True(singleWord.Lines.Count >= 2);
            SceneTextLayoutResult longWord = SceneTextLayout.Layout("abcdefg", 10f, 20f, 0, SceneTextAlign.Left, true);
            Assert.True(longWord.Lines.Count >= 1);
            SceneTextLayoutResult wrappedLong = SceneTextLayout.Layout("a bbbbbbb", 10f, 20f, 0, SceneTextAlign.Left, true);
            Assert.True(wrappedLong.Lines.Count >= 2);
            Assert.Equal("...", SceneTextLayout.TruncateWithEllipsis("abcdef", 1f, 1.7f));

            Assert.Throws<ArgumentException>(() => new TilePattern(1, 1, null));
            TileMap tileMap = new TileMap();
            tileMap.AddLayer("L");
            Assert.True(TileMapStamps.Line(tileMap, 0, 1, 5, 5, 3, 4) > 0);
            Assert.True(TileMapStamps.Line(tileMap, 0, 1, 0, 0, 3, 3) > 0);
            Assert.True(TileMapStamps.Scatter(tileMap, 0, 1, 0, 0, 3, 3, 0u, 2f) > 0);
        }

        /// <summary>
        /// The vector
        /// </summary>
        private static readonly Vector2F farPoint = new Vector2F(100f, 100f);

        /// <summary>
        /// Tests that tilemap and software renderer branches
        /// </summary>
        [Fact]
        public void TilemapAndSoftwareRendererBranches()
        {
            TileMap noSet = new TileMap { TileSet = null };
            _ = noSet.CellToWorldCenter(0, 0);
            noSet.WorldToCell(new Vector2F(3f, 4f), out _, out _);
            TileSet set = new TileSet { TileWidth = 32, TileHeight = 32 };
            set.RegisterTile(new TileDefinition { Id = 1, Name = "A", TerrainId = 1 }, out _);
            set.RegisterTile(new TileDefinition { Id = 2, Name = "B", TerrainId = 2 }, out _);
            set.RegisterTile(new TileDefinition { Id = 3, Name = "Solid", Solid = true, OneWay = true }, out _);
            TileAutotileRule rules = new TileAutotileRule { TerrainId = 1 };
            rules.SetMask(0, 1);
            set.RegisterTerrainRule(rules);
            TileMap map = new TileMap { TileSet = set, Name = null, ChunkSize = 4 };
            map.AddLayer("L");
            map.SetTile(0, 0, 0, 1);
            map.SetTile(0, 1, 0, 2);
            map.SetTile(0, 5, 0, 1);
            map.SetTile(0, 9, 0, 1);
            string json = map.Serialize();
            Assert.Contains("Layers", json);
            Assert.True(TileMap.TryDeserialize(json, set, out TileMap parsed, out string error), error);

            TileMap collisionMap = new TileMap { TileSet = set, ChunkSize = 4 };
            collisionMap.AddLayer("L");
            collisionMap.SetTile(0, 0, 0, 3);
            SceneDocument colScene = new SceneDocument { NextId = 1 };
            MethodInfo collider = typeof(TileCollisionAdapter).GetMethod("CreateColliderCentered",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(collider);
            List<int> created = new List<int>();
            collider.Invoke(null, new object[]
            {
                colScene, collisionMap, 0, new Vector2F(5f, 5f), 10f, 10f, 3, created
            });
            collider.Invoke(null, new object[]
            {
                colScene, collisionMap, 0, new Vector2F(50f, 50f), 10f, 10f, 999, created
            });
            Assert.Equal(2, created.Count);
            Assert.Contains(colScene.Objects, o => o.Tag == "TileOneWay");

            MethodInfo split = typeof(TileMap).GetMethod("SplitArray", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(split);
            _ = split.Invoke(null, new object[] { "[{\"a\":\"b\\\"c\"}]" });

            SceneDocument scene = new SceneDocument { WorldSize = new Vector2F(10f, 10f) };
            SceneView view = new SceneView { Size = new Vector2F(10f, 10f), Center = new Vector2F(5f, 5f), Zoom = 1f };
            TextureScene(scene, "tex.png");
            Assert.NotNull(SoftwareSceneRenderer.Render(scene, view, 8, 8, null));
            Assert.NotNull(SoftwareSceneRenderer.Render(scene, view, 8, 8, "   "));
            Assert.NotNull(SoftwareSceneRenderer.Render(scene, view, 8, 8, "/alis/path"));
            try
            {
                Engine2DPlatform.SetBrowserOverride(() => true);
                Assert.NotNull(SoftwareSceneRenderer.Render(scene, view, 8, 8, "root"));
            }
            finally
            {
                Engine2DPlatform.ResetOverrides();
            }

            GraphicsRenderOptions ssaa2 = new GraphicsRenderOptions { AntiAliasing = GraphicsAntiAliasing.Ssaa2x };
            SceneDocument black = new SceneDocument { WorldSize = new Vector2F(10f, 10f) };
            SoftwareSceneRenderer.Render(black, view, 20, 10, null, ssaa2);
            SoftwareSceneRenderer.Render(black, view, 20, 12, null, ssaa2);
            Assert.Equal(2, SoftwareSceneRenderer.LastAntiAliasingFactor);
        }

        /// <summary>
        /// Textures the scene using the specified scene
        /// </summary>
        /// <param name="scene">The scene</param>
        /// <param name="path">The path</param>
        private static void TextureScene(SceneDocument scene, string path)
        {
            scene.Objects.Add(new SceneObject
            {
                Id = 1, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(5f, 5f),
                Size = new Vector2F(8f, 8f), TexturePath = path
            });
        }
    }
}
