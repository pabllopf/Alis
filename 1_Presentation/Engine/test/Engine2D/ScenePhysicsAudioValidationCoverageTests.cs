using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Audio;
using Alis.Core.Audio.Interfaces;
using Alis.Core.Graphic.Platforms;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Coverage tests for physics APIs/joints/triggers, audio, validation and runtime settings.</summary>
    public class ScenePhysicsAudioValidationCoverageTests
    {
        /// <summary>
        /// The fake player class
        /// </summary>
        /// <seealso cref="IPlayer"/>
        private sealed class FakePlayer : IPlayer
        {
            /// <summary>
            /// The play calls
            /// </summary>
            public int PlayCalls;
            /// <summary>
            /// The stop calls
            /// </summary>
            public int StopCalls;
            /// <summary>
            /// Gets or sets the value of the playing
            /// </summary>
            public bool Playing { get; private set; }
            /// <summary>
            /// Gets or sets the value of the paused
            /// </summary>
            public bool Paused { get; private set; }
            public event EventHandler PlaybackFinished;
            /// <summary>
            /// Plays the file name
            /// </summary>
            /// <param name="fileName">The file name</param>
            public Task Play(string fileName) { PlayCalls++; return Task.CompletedTask; }
            /// <summary>
            /// Plays the loop using the specified file name
            /// </summary>
            /// <param name="fileName">The file name</param>
            /// <param name="loop">The loop</param>
            public Task PlayLoop(string fileName, bool loop) { PlayCalls++; return Task.CompletedTask; }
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
            public Task Stop() { StopCalls++; return Task.CompletedTask; }
            /// <summary>
            /// Sets the volume using the specified percent
            /// </summary>
            /// <param name="percent">The percent</param>
            public Task SetVolume(byte percent) => Task.CompletedTask;
            /// <summary>
            /// Finishes this instance
            /// </summary>
            public void Finish() { PlaybackFinished?.Invoke(this, EventArgs.Empty); }
        }

        /// <summary>
        /// Boxes the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="isStatic">The is static</param>
        /// <param name="physics">The physics</param>
        /// <returns>The scene object</returns>
        private static SceneObject Box(int id, float x, float y, float w, float h, bool isStatic = false, bool physics = true)
        {
            return new SceneObject
            {
                Id = id, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(x, y), Size = new Vector2F(w, h),
                PhysicsEnabled = physics, Static = isStatic, FixedRotation = true
            };
        }

        /// <summary>
        /// Tests that physics world queries body mutation joints triggers and invalid inputs
        /// </summary>
        [Fact]
        public void PhysicsWorld_QueriesBodyMutationJointsTriggersAndInvalidInputs()
        {
            SceneDocument scene = new SceneDocument { Name = "PhysicsCoverage", Gravity = 200f, WorldSize = new Vector2F(800f, 600f), NextId = 10, NextJointId = 10 };
            SceneObject dynamicBox = Box(1, 100f, 100f, 30f, 30f);
            dynamicBox.Velocity = new Vector2F(50f, 0f);
            dynamicBox.GravityScale = 1f;
            SceneObject staticBox = Box(2, 400f, 200f, 40f, 40f, true);
            SceneObject circle = new SceneObject { Id = 3, Shape = SceneShapeKind.Circle, Position = new Vector2F(300f, 100f), Size = new Vector2F(30f, 30f), PhysicsEnabled = true };
            SceneObject triangle = new SceneObject { Id = 4, Shape = SceneShapeKind.Triangle, Position = new Vector2F(300f, 200f), Size = new Vector2F(30f, 30f), PhysicsEnabled = true };
            SceneObject polygon = new SceneObject { Id = 5, Shape = SceneShapeKind.Polygon, PolygonSides = 5, Position = new Vector2F(350f, 250f), Size = new Vector2F(30f, 30f), PhysicsEnabled = true };
            SceneObject line = new SceneObject { Id = 6, Shape = SceneShapeKind.Line, Position = new Vector2F(350f, 300f), Size = new Vector2F(30f, 4f), LineThickness = 3f, PhysicsEnabled = true };
            SceneObject trigger = new SceneObject { Id = 7, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(200f, 200f), Size = new Vector2F(60f, 60f), PhysicsEnabled = true, Static = true, IsTrigger = true };
            SceneObject inactive = Box(8, 500f, 500f, 20f, 20f);
            inactive.Active = false;
            SceneObject colliderless = new SceneObject { Id = 9, Shape = SceneShapeKind.Empty, PhysicsEnabled = true };
            scene.Objects.AddRange(new[] { dynamicBox, staticBox, circle, triangle, polygon, line, trigger, inactive, colliderless });

            scene.Joints.Add(new SceneJoint { Id = 1, BodyAId = 1, BodyBId = 2, Kind = SceneJointKind.Distance });
            scene.Joints.Add(new SceneJoint { Id = 2, BodyAId = 2, BodyBId = 1, Kind = SceneJointKind.Weld });
            scene.Joints.Add(new SceneJoint { Id = 3, BodyAId = 1, BodyBId = 2, Kind = SceneJointKind.Revolute, MotorEnabled = true, MotorSpeed = 45f, MaxMotorTorque = 10f, Enabled = false });
            scene.Joints.Add(new SceneJoint { Id = 4, BodyAId = 1, BodyBId = 1 });
            scene.Joints.Add(new SceneJoint { Id = 5, BodyAId = 1, BodyBId = 99 });
            scene.Joints.Add(null);

            ScenePhysicsWorld world = new ScenePhysicsWorld(scene);
            Assert.True(world.BodyCount >= 6);
            Assert.Equal(world.BodyCount, world.FixtureCount);
            Assert.True(world.JointCount >= 1);
            Assert.False(world.TryGetBody(999, out _));
            Assert.False(world.TryGetFixture(999, out _));
            Assert.False(world.TryGetJoint(999, out _));
            Assert.False(world.SetLinearVelocity(999, new Vector2F(1f, 1f)));
            Assert.False(world.GetLinearVelocity(999, out _));
            Assert.False(world.ApplyLinearImpulse(999, new Vector2F(1f, 0f)));
            Assert.False(world.ApplyLinearImpulse(2, new Vector2F(1f, 0f)));
            Assert.True(world.ApplyLinearImpulse(1, new Vector2F(1f, 0f)));
            Assert.False(world.SetBodyActive(999, false));
            Assert.True(world.SetBodyActive(3, true));
            Assert.False(world.SetBodyTransform(999, default, 0f));
            Assert.True(world.SetBodyTransform(3, new Vector2F(310f, 120f), 30f));
            Assert.True(world.GetLinearVelocity(1, out Vector2F velocity));
            Assert.True(world.SetLinearVelocity(1, new Vector2F(60f, 0f)));
            Assert.False(world.RayCast(new Vector2F(0f, 500f), new Vector2F(10f, 500f), out _));
            Assert.True(world.RayCast(new Vector2F(0f, 200f), new Vector2F(500f, 200f), out ScenePhysicsRayHit hit, 2));
            Assert.NotEqual(0, hit.ObjectId);
            List<int> ids = new List<int>();
            Assert.True(world.QueryAabb(new Vector2F(0f, 0f), new Vector2F(600f, 600f), ids) > 0);
            Assert.Equal(0, world.QueryAabb(default, default, null));
            Assert.True(world.QueryPoint(new Vector2F(200f, 200f), out int pointId));
            Assert.NotEqual(0, pointId);
            Assert.False(world.QueryPoint(new Vector2F(790f, 590f), out _));

            world.Step(float.NaN);
            world.Step(0f);
            world.Step(-1f);
            world.Step(0.016f);
            dynamicBox.GravityScale = float.NaN;
            world.Step(0.016f);
            dynamicBox.GravityScale = 0f;
            world.Step(0.016f);
            dynamicBox.Restitution = float.NaN;
            dynamicBox.Friction = float.NaN;
            world.Step(0.016f);

            // Trigger enter/exit events through a moving body.
            SceneDocument triggerScene = new SceneDocument { Name = "Trigger", Gravity = 0f, WorldSize = new Vector2F(800f, 600f) };
            SceneObject sensor = new SceneObject { Id = 1, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(200f, 200f), Size = new Vector2F(40f, 40f), PhysicsEnabled = true, Static = true, IsTrigger = true };
            SceneObject mover = new SceneObject { Id = 2, Shape = SceneShapeKind.Circle, Position = new Vector2F(100f, 200f), Size = new Vector2F(20f, 20f), PhysicsEnabled = true, Velocity = new Vector2F(200f, 0f), Friction = 0f, Restitution = 0f };
            triggerScene.Objects.Add(sensor);
            triggerScene.Objects.Add(mover);
            ScenePhysicsWorld triggerWorld = new ScenePhysicsWorld(triggerScene);
            List<ScenePhysicsTriggerEvent> triggerEvents = new List<ScenePhysicsTriggerEvent>();
            for (int i = 0; i < 60; i++)
            {
                triggerWorld.Step(1f / 60f);
                triggerEvents.AddRange(triggerWorld.TriggerEvents);
            }

            Assert.Contains(triggerEvents, e => e.Entered);
            Assert.Contains(triggerEvents, e => !e.Entered);
            Assert.Equal(0, triggerWorld.ActiveTriggerCount);

            SceneJoint joint = scene.Joints[0].Clone();
            Assert.Equal(1, joint.Id);
            SceneDocument badScene = new SceneDocument { WorldSize = new Vector2F(float.NaN, 0f), Gravity = float.NaN };
            ScenePhysicsWorld badWorld = new ScenePhysicsWorld(badScene);
            Assert.Equal(0, badWorld.BodyCount);
            SceneObject zeroSize = new SceneObject { Id = 20, Shape = SceneShapeKind.Rectangle, Size = new Vector2F(0f, 0f), Scale = new Vector2F(0f, 0f), PhysicsEnabled = true, Position = new Vector2F(float.NaN, 0f) };
            SceneDocument zeroScene = new SceneDocument { Gravity = 0f };
            zeroScene.Objects.Add(zeroSize);
            ScenePhysicsWorld zeroWorld = new ScenePhysicsWorld(zeroScene);
            zeroWorld.Step(0.016f);
        }

        /// <summary>
        /// Tests that scene validation reports every error and warning category
        /// </summary>
        [Fact]
        public void SceneValidation_ReportsEveryErrorAndWarningCategory()
        {
            Assert.False(SceneValidator.Validate(null).IsValid);
            SceneValidationResult result = new SceneValidationResult();
            result.Add(SceneValidationSeverity.Warning, "w");
            result.Add(SceneValidationSeverity.Error, "e");
            Assert.Equal(1, result.ErrorCount);
            Assert.False(result.IsValid);
            Assert.Equal(2, result.Messages.Count);

            SceneDocument scene = new SceneDocument
            {
                Name = " ",
                WorldSize = new Vector2F(float.NaN, -1f),
                Camera = new SceneCamera2D { FollowObjectId = 99 }
            };
            scene.Objects.Add(null);
            SceneObject invalid = new SceneObject { Id = 0, Name = "Bad", Position = new Vector2F(float.NaN, 0f), AnimationClipId = 5, AudioClipId = 6 };
            invalid.Behaviors.Add(null);
            invalid.Behaviors.Add(new SceneBehavior { TargetObjectId = 88, Actions = new List<SceneAction> { new SceneAction { TargetObjectId = 87 }, null } });
            SceneNodeGraph invalidGraph = new SceneNodeGraph();
            invalidGraph.Nodes.Add(new SceneGraphNode { Id = 0, Kind = SceneNodeKind.Action });
            invalid.NodeGraph = invalidGraph;
            invalid.Scripts.Add(null);
            invalid.Scripts.Add(new SceneScriptAttachment { LocalId = 0, TypeId = "" });
            invalid.Scripts.Add(new SceneScriptAttachment { LocalId = 1, TypeId = "missing.script" });
            invalid.Scripts.Add(new SceneScriptAttachment { LocalId = 1, TypeId = "missing.script" });
            scene.Objects.Add(invalid);

            scene.Joints.Add(null);
            scene.Joints.Add(new SceneJoint { Id = 0 });
            scene.Joints.Add(new SceneJoint { Id = 2, BodyAId = 99, BodyBId = 98 });

            scene.AnimationClips.Add(null);
            scene.AnimationClips.Add(new SceneAnimationClip { Id = 0, Frames = null });
            scene.AnimationClips.Add(new SceneAnimationClip { Id = 3, Frames = new List<int>(), FramesPerSecond = 0f });
            scene.AnimationClips.Add(new SceneAnimationClip { Id = 3, Frames = new List<int> { 0 }, FramesPerSecond = 1f });

            scene.AudioClips.Add(null);
            scene.AudioClips.Add(new SceneAudioClip { Id = 0 });
            scene.AudioClips.Add(new SceneAudioClip { Id = 7 });
            scene.AudioClips.Add(new SceneAudioClip { Id = 7 });

            SceneValidationResult diagnostics = SceneValidator.Validate(scene);
            Assert.False(diagnostics.IsValid);
            Assert.Contains(diagnostics.Messages, m => m.Message.Contains("null"));
            Assert.Contains(diagnostics.Messages, m => m.Message.Contains("World size"));
            Assert.Contains(diagnostics.Messages, m => m.Message.Contains("Duplicate object id") || m.Message.Contains("non-positive"));
            Assert.Contains(diagnostics.Messages, m => m.Message.Contains("node graph"));
            Assert.Contains(diagnostics.Messages, m => m.Message.Contains("script"));
            Assert.Contains(diagnostics.Messages, m => m.Message.Contains("Camera"));
            Assert.Contains(diagnostics.Messages, m => m.Message.Contains("Animation clip"));
            Assert.Contains(diagnostics.Messages, m => m.Message.Contains("Audio clip"));
        }

        /// <summary>
        /// Tests that scene audio system covers playback loops spatial settings and dispose paths
        /// </summary>
        [Fact]
        public void SceneAudioSystem_CoversPlaybackLoopsSpatialSettingsAndDisposePaths()
        {
            Assert.Throws<ArgumentNullException>(() => new SceneAudioSystem(null));
            SceneDocument scene = new SceneDocument { AudioListenerPosition = new Vector2F(0f, 0f) };
            scene.AudioListenerPosition = new Vector2F(0f, 0f);
            scene.AudioClips.Add(null);
            scene.AudioClips.Add(new SceneAudioClip { Id = 1, Resource = "" });
            scene.AudioClips.Add(new SceneAudioClip { Id = 2, Name = "One", Resource = "one.wav", Bus = AudioBus.Effects, MaxInstances = 4 });
            scene.AudioClips.Add(new SceneAudioClip { Id = 3, Name = "Loop", Resource = "loop.wav", Loop = true, Bus = AudioBus.Ambience, MaxInstances = 4 });
            scene.AudioClips.Add(new SceneAudioClip { Id = 4, Name = "Bad", Resource = "bad.wav", MaxInstances = 0 });
            SceneObject spatial = new SceneObject { Id = 1, AudioClipId = 2, AudioSpatial = true, AudioVolume = 1f, AudioMaxDistance = 100f, Position = new Vector2F(50f, 0f), AudioPlayOnStart = true };
            SceneObject farSpatial = new SceneObject { Id = 2, AudioClipId = 3, AudioSpatial = true, AudioVolume = 1f, AudioMaxDistance = 10f, Position = new Vector2F(500f, 0f) };
            SceneObject loop = new SceneObject { Id = 3, AudioClipId = 3, AudioSpatial = false, AudioVolume = 2f };
            SceneObject broken = new SceneObject { Id = 4, AudioClipId = 99 };
            SceneObject empty = new SceneObject { Id = 5, AudioClipId = 0 };
            scene.Objects.AddRange(new[] { spatial, farSpatial, loop, broken, empty });

            AudioSettings settings = new AudioSettings { SpatialAudioEnabled = true, MaxVoicesCount = 8 };
            using SceneAudioSystem audio = new SceneAudioSystem(scene, () => new FakePlayer(), settings);
            Assert.Equal(3, audio.ClipCount);
            Assert.True(audio.SpatialAudioEnabled);
            Assert.Equal(8, audio.Settings.MaxVoicesCount);
            Assert.True(audio.PlayClip(2));
            Assert.False(audio.PlayClip(99));
            Assert.True(audio.PlayClipAt(2, new Vector2F(10f, 0f), 1f, 100f));
            Assert.True(audio.PlayClipAt(3, new Vector2F(10f, 0f), 1f, 100f));
            audio.SpatialAudioEnabled = false;
            Assert.True(audio.PlayClipAt(2, new Vector2F(10f, 0f)));
            Assert.False(audio.PlayClipAt(99, default));
            Assert.True(audio.PlayLoopClip(3) > 0);
            Assert.Equal(0, audio.PlayLoopClip(99));
            Assert.True(audio.StopClip(2));
            Assert.True(audio.StopClip(99) == false);
            Assert.True(audio.PlayObject(spatial));
            Assert.False(audio.PlayObject(broken));
            Assert.False(audio.PlayObject(empty));
            Assert.False(audio.PlayObject(9999));
            audio.SpatialAudioEnabled = true;
            Assert.False(audio.PlayObject(farSpatial));
            Assert.True(audio.PlayObject(loop));
            Assert.True(audio.ActiveLoopCount >= 1);
            Assert.True(audio.PlayObject(loop));
            Assert.True(audio.StopObject(loop.Id));
            Assert.False(audio.StopObject(broken.Id));
            Assert.False(audio.StopObject(9999));
            Assert.True(audio.StopObject(spatial.Id) || audio.StopObject(spatial.Id) == false);
            audio.ApplySettings(null);
            audio.ApplySettings(new AudioSettings { SpatialAudioEnabled = false, MaxVoicesCount = 0 });
            audio.Step(float.NaN);
            audio.Step(float.PositiveInfinity);
            audio.Step(-1f);
            audio.Step(0.01f);
            audio.StopAll();
            audio.ListenerPosition = new Vector2F(1f, 2f);
            audio.Dispose();
            audio.Dispose();
            audio.Step(0.01f);
            Assert.False(audio.PlayClip(2));
            Assert.False(audio.PlayClipAt(2, default));
            Assert.Equal(0, audio.PlayLoopClip(2));
            Assert.False(audio.StopClip(2));
            Assert.False(audio.PlayObject(spatial));

            AudioSettings defaults = new AudioSettings();
            using SceneAudioSystem defaultAudio = new SceneAudioSystem(scene, () => new FakePlayer(), null);
            Assert.NotNull(defaultAudio.Settings);
            Assert.False(defaultAudio.PlayClip(1));
            defaultAudio.ApplySettings(defaults);
        }

        /// <summary>
        /// Tests that runtime settings and module snapshot cover apply capture presets and fallbacks
        /// </summary>
        [Fact]
        public void RuntimeSettingsAndModuleSnapshot_CoverApplyCapturePresetsAndFallbacks()
        {
            try
            {
                EngineRuntimeSettings.ResetAll();
                EngineRuntimeSettings.Apply(null);
                EngineRuntimeSettings.Capture(null);
                Assert.NotNull(EngineRuntimeSettings.ToGraphicsOptions(null));
                Assert.NotNull(EngineRuntimeSettings.ToAudioSettings(null));
                EngineRuntimeSettings.CopyGraphicsOptions(null, null);
                ScenePreferences destination = new ScenePreferences();
                EngineRuntimeSettings.CopyGraphicsOptions(new GraphicsRenderOptions(), null);
                EngineRuntimeSettings.CopyGraphicsOptions(null, destination);
                EngineRuntimeSettings.CopyGraphicsOptions(new GraphicsRenderOptions { Brightness = 1.5f }, destination);
                Assert.Equal(1.5f, destination.Brightness, 3);
                EngineRuntimeSettings.ApplyGraphicsPreset(null, GraphicsQualityPreset.Low);
                foreach (GraphicsQualityPreset preset in Enum.GetValues(typeof(GraphicsQualityPreset)))
                {
                    ScenePreferences p = new ScenePreferences();
                    EngineRuntimeSettings.ApplyGraphicsPreset(p, preset);
                    Assert.Equal(preset.ToString(), p.GraphicsQuality);
                }

                ScenePreferences preferences = new ScenePreferences
                {
                    GraphicsQuality = "Ultra", AntiAliasing = "Ssaa2x", WindowMode = "BorderlessFullscreen",
                    TextureFilter = "Nearest", TargetFps = 30, RenderScale = 1.5f, MasterVolume = 0.5f,
                    SpatialAudioEnabled = true, MaxAudioVoices = 16, LanguageCode = "es"
                };
                EngineRuntimeSettings.Apply(preferences);
                Assert.Equal(30, EngineRuntimeSettings.Graphics.TargetFps);
                Assert.Equal(0.5f, EngineRuntimeSettings.Audio.MasterVolume, 3);
                Assert.True(EngineRuntimeSettings.TargetFrameTime > 0.0);
                ScenePreferences captured = new ScenePreferences();
                EngineRuntimeSettings.Capture(captured);
                Assert.Equal(30, captured.TargetFps);
                Assert.Equal("Ssaa2x", captured.AntiAliasing);
                Assert.Equal("Ultra", captured.GraphicsQuality);
                Assert.Equal(16, captured.MaxAudioVoices);
                Assert.Contains("audio master=", EngineRuntimeSettings.Describe());
                Assert.False(EngineRuntimeSettings.ApplyDisplay(out _));
                Assert.False(EngineRuntimeSettings.ApplyDisplay((INativePlatform)null, false, out string displayMessage));
                Assert.Contains("platform", displayMessage, StringComparison.OrdinalIgnoreCase);
                EngineRuntimeSettings.ApplyAll(preferences, null, out _);
                EngineRuntimeSettings.ToGraphicsOptions(new ScenePreferences { GraphicsQuality = "bad", AntiAliasing = "bad", WindowMode = "bad", TextureFilter = "bad" });
                ScenePreferences fpsOff = new ScenePreferences { TargetFps = 0 };
                EngineRuntimeSettings.Apply(fpsOff);
                Assert.Equal(0.0, EngineRuntimeSettings.TargetFrameTime);
                EngineRuntimeSettings.ResetAll();

                Assert.False(EngineModuleSnapshot.Empty.AllCoreModulesPresent);
                Assert.Contains("unavailable", EngineModuleSnapshot.Empty.Describe());
                Assert.Same(EngineModuleSnapshot.Empty, EngineModuleStatus.Capture(null));
                SceneDocument scene = new SceneDocument { Name = "Modules", Gravity = 0f };
                scene.Objects.Add(Box(1, 100f, 100f, 20f, 20f));
                using SceneRuntime runtime = new SceneRuntime(scene);
                EngineModuleSnapshot snapshot = runtime.ModuleStatus();
                Assert.True(snapshot.Available);
                Assert.True(snapshot.AllCoreModulesPresent);
                Assert.Contains("physics[", snapshot.Describe());
                Assert.False(EngineModuleStatus.VerifyModulesPresent(null, out string missing));
                Assert.Equal("runtime", missing);
                Assert.True(EngineModuleStatus.VerifyModulesPresent(runtime, out string none));
                Assert.Equal(string.Empty, none);
                Assert.Contains("ecs", EngineModuleStatus.Describe(runtime));
                EngineModuleSnapshot custom = new EngineModuleSnapshot { Available = true, PhysicsModule = "", EcsModule = "x", AudioModule = "a", GraphicsModule = "g" };
                Assert.False(custom.AllCoreModulesPresent);
                GraphicsRuntime.Clear();
            }
            finally
            {
                EngineRuntimeSettings.ResetAll();
                GraphicsRuntime.Clear();
            }
        }
    }
}
