using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Platforms;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Residual coverage for asset references, VFX, skeleton, replay, stamps, animation, runtime settings and compat math.</summary>
    public class Engine2DResidual2CoverageTests
    {
        /// <summary>
        /// The fake platform class
        /// </summary>
        /// <seealso cref="INativePlatform"/>
        private sealed class FakePlatform : INativePlatform
        {
            /// <summary>
            /// The size
            /// </summary>
            public int SizeW;
            /// <summary>
            /// The size
            /// </summary>
            public int SizeH;
            /// <summary>
            /// Initializes the width
            /// </summary>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            /// <param name="title">The title</param>
            /// <returns>The bool</returns>
            public bool Initialize(int width, int height, string title) => true;
            /// <summary>
            /// Initializes the width
            /// </summary>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            /// <param name="title">The title</param>
            /// <param name="iconPath">The icon path</param>
            /// <returns>The bool</returns>
            public bool Initialize(int width, int height, string title, string iconPath) => true;
            /// <summary>
            /// Shows the window
            /// </summary>
            public void ShowWindow() { }
            /// <summary>
            /// Hides the window
            /// </summary>
            public void HideWindow() { }
            /// <summary>
            /// Sets the title using the specified title
            /// </summary>
            /// <param name="title">The title</param>
            public void SetTitle(string title) { }
            /// <summary>
            /// Sets the size using the specified width
            /// </summary>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            public void SetSize(int width, int height) { SizeW = width; SizeH = height; }
            /// <summary>
            /// Makes the context current
            /// </summary>
            public void MakeContextCurrent() { }
            /// <summary>
            /// Swaps the buffers
            /// </summary>
            public void SwapBuffers() { }
            /// <summary>
            /// Ises the window visible
            /// </summary>
            /// <returns>The bool</returns>
            public bool IsWindowVisible() => true;
            /// <summary>
            /// Polls the events
            /// </summary>
            /// <returns>The bool</returns>
            public bool PollEvents() => true;
            /// <summary>
            /// Cleanups this instance
            /// </summary>
            public void Cleanup() { }
            /// <summary>
            /// Gets the window width
            /// </summary>
            /// <returns>The int</returns>
            public int GetWindowWidth() => 640;
            /// <summary>
            /// Gets the window height
            /// </summary>
            /// <returns>The int</returns>
            public int GetWindowHeight() => 360;
            /// <summary>
            /// Gets the proc address using the specified proc name
            /// </summary>
            /// <param name="procName">The proc name</param>
            /// <returns>The int ptr</returns>
            public IntPtr GetProcAddress(string procName) => IntPtr.Zero;
            /// <summary>
            /// Tries the get last key pressed using the specified key
            /// </summary>
            /// <param name="key">The key</param>
            /// <returns>The bool</returns>
            public bool TryGetLastKeyPressed(out ConsoleKey key) { key = default; return false; }
            /// <summary>
            /// Ises the key down using the specified console key
            /// </summary>
            /// <param name="consoleKey">The console key</param>
            /// <returns>The bool</returns>
            public bool IsKeyDown(ConsoleKey consoleKey) => false;
            /// <summary>
            /// Sets the window icon using the specified icon path
            /// </summary>
            /// <param name="iconPath">The icon path</param>
            public void SetWindowIcon(string iconPath) { }
            /// <summary>
            /// Gets the mouse state using the specified x
            /// </summary>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            /// <param name="buttons">The buttons</param>
            public void GetMouseState(out int x, out int y, out bool[] buttons) { x = 0; y = 0; buttons = Array.Empty<bool>(); }
            /// <summary>
            /// Gets the mouse wheel
            /// </summary>
            /// <returns>The float</returns>
            public float GetMouseWheel() => 0f;
            /// <summary>
            /// Tries the get last input characters using the specified chars
            /// </summary>
            /// <param name="chars">The chars</param>
            /// <returns>The bool</returns>
            public bool TryGetLastInputCharacters(out string chars) { chars = string.Empty; return false; }
            /// <summary>
            /// Gets the window position x
            /// </summary>
            /// <returns>The int</returns>
            public int GetWindowPositionX() => 0;
            /// <summary>
            /// Gets the window position y
            /// </summary>
            /// <returns>The int</returns>
            public int GetWindowPositionY() => 0;
            /// <summary>
            /// Gets the window metrics using the specified win x
            /// </summary>
            /// <param name="winX">The win</param>
            /// <param name="winY">The win</param>
            /// <param name="winW">The win</param>
            /// <param name="winH">The win</param>
            /// <param name="fbW">The fb</param>
            /// <param name="fbH">The fb</param>
            public void GetWindowMetrics(out int winX, out int winY, out int winW, out int winH, out int fbW, out int fbH)
            { winX = 0; winY = 0; winW = 640; winH = 360; fbW = 640; fbH = 360; }
            /// <summary>
            /// Gets the mouse position in view using the specified x
            /// </summary>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            public void GetMousePositionInView(out float x, out float y) { x = 0f; y = 0f; }
        }

        /// <summary>
        /// Tests that asset references covers nulls events catch paths and bad paths
        /// </summary>
        [Fact]
        public void AssetReferences_CoversNullsEventsCatchPathsAndBadPaths()
        {
            List<string> references = new List<string>();
            SceneAssetReferences.CollectReferences(null, references);
            Assert.Empty(references);

            SceneDocument scene = new SceneDocument();
            scene.AudioClips.Add(new SceneAudioClip { Id = 1, Resource = "a.wav" });
            scene.AudioClips.Add(null);
            scene.Objects.Add(null);
            scene.Objects.Add(new SceneObject
            {
                Id = 1, TexturePath = "t.png", AudioClipId = 1,
                AnimationClipId = 1
            });
            Assert.False(scene.AnimationClips.Exists(c => c != null));
            scene.AnimationClips.Add(new SceneAnimationClip { Id = 1, Events = null });
            scene.AnimationClips.Add(new SceneAnimationClip
            {
                Id = 2,
                Events = new List<SceneAnimationEvent>
                {
                    null,
                    new SceneAnimationEvent { Frame = 0, Name = "ok", AudioClipId = 1 },
                    new SceneAnimationEvent { Frame = 1, Name = "missing", AudioClipId = 99 }
                }
            });
            SceneAssetReferences.CollectReferences(scene, references);
            Assert.Contains("t.png", references);
            Assert.Contains("a.wav", references);

            List<SceneObject> matches = new List<SceneObject>();
            Assert.Equal(1, SceneAssetReferences.FindObjectsUsingAsset(scene, "a.wav", matches));
            Assert.Equal(0, SceneAssetReferences.FindObjectsUsingAsset(scene, " ", matches));

            List<string> unused = new List<string>();
            Assert.Equal(0, SceneAssetReferences.FindUnusedAssets(scene, "bad\0root", unused));
            Assert.Equal(0, SceneAssetReferences.FindUnusedAssets(scene, Path.Combine(Path.GetTempPath(), "no_such_" + Guid.NewGuid().ToString("N")), unused));

            string root = Path.Combine(Path.GetTempPath(), "alis_refs_cov_" + Guid.NewGuid().ToString("N"));
            try
            {
                string assets = Path.Combine(root, "Assets");
                Directory.CreateDirectory(assets);
                File.WriteAllText(Path.Combine(assets, "x.png"), "x");
                Engine2DPlatform.SetBrowserOverride(() => true);
                Assert.Equal(0, SceneAssetReferences.FindUnusedAssets(scene, root, unused));
                Engine2DPlatform.ResetOverrides();
                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(assets, UnixFileMode.None);
                    try
                    {
                        Assert.Equal(0, SceneAssetReferences.FindUnusedAssets(scene, root, unused));
                    }
                    finally
                    {
                        File.SetUnixFileMode(assets, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                    }
                }
            }
            finally
            {
                Engine2DPlatform.ResetOverrides();
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }

            Assert.Equal(0, SceneAssetReferences.DeleteAssetFiles(new[] { " ", "bad\0/Assets/x.png", "/outside.png" }));
        }

        /// <summary>
        /// Tests that vfx covers nulls getters pause restart invalid delta bursts budget and sub emitter cap
        /// </summary>
        [Fact]
        public void Vfx_CoversNullsGettersPauseRestartInvalidDeltaBurstsBudgetAndSubEmitterCap()
        {
            SceneVfxSystem system = new SceneVfxSystem();
            Assert.Throws<ArgumentNullException>(() => system.Spawn(null, default));
            Assert.False(system.SetPaused(null, true));
            Assert.False(system.Restart(null, default));

            SceneVfxEmitter delayed = new SceneVfxEmitter
            {
                Name = "Delayed", MaxParticles = 10, Duration = 1f, StartDelay = 0.5f, Rate = 1f,
                LifeMin = 1f, LifeMax = 1f
            };
            SceneVfxEffect effect = system.Spawn(delayed, new Vector2F(1f, 2f));
            Assert.Equal(1, effect.Id);
            Assert.Equal("Delayed", effect.Name);
            Assert.Equal(0f, effect.Elapsed);
            system.Update(0.1f);
            Assert.False(effect.Playing == false && effect.EmissionFinished);
            Assert.True(effect.Playing);
            system.Update(0.1f);
            Assert.Equal(0, effect.EmittedCount);
            system.Update(0.01f); // NaN/negative below are invalid
            system.Update(float.NaN);
            system.Update(float.PositiveInfinity);
            system.Update(-1f);
            system.Update(0f);
            system.Update(0.4f);
            Assert.True(effect.Playing);
            Assert.True(effect.Elapsed > 0f);

            Assert.True(system.SetPaused(effect, true));
            Assert.False(effect.Playing);
            Assert.True(system.SetPaused(effect, false));
            Assert.True(effect.Playing);

            SceneVfxEmitter prewarm = new SceneVfxEmitter
            {
                Name = "Prewarm", MaxParticles = 20, Duration = 0.2f, Rate = 10f, Prewarm = true,
                LifeMin = 1f, LifeMax = 1f
            };
            SceneVfxEffect prewarmed = system.Spawn(prewarm, default);
            Assert.True(prewarmed.ParticleCount > 0);
            Assert.True(system.Restart(prewarmed, new Vector2F(5f, 5f)));
            Assert.True(prewarmed.ParticleCount > 0);

            SceneVfxEmitter burstCfg = new SceneVfxEmitter
            {
                MaxParticles = 10, Duration = 2f, Loop = true, Rate = 0f, LifeMin = 5f, LifeMax = 5f
            };
            burstCfg.Bursts.Add(new SceneVfxBurst { Time = 1.000005f, Count = 1 });
            SceneVfxSystem burstSystem = new SceneVfxSystem();
            SceneVfxEffect burstEffect = burstSystem.Spawn(burstCfg, default);
            burstSystem.Update(1f);
            burstSystem.Update(1f);
            Assert.True(burstEffect.EmittedCount >= 1);

            SceneVfxEmitter full = new SceneVfxEmitter
            {
                MaxParticles = 1, Duration = 1f, Loop = true, Rate = 10f, LifeMin = 10f, LifeMax = 10f
            };
            SceneVfxSystem fullSystem = new SceneVfxSystem();
            SceneVfxEffect fullEffect = fullSystem.Spawn(full, default);
            fullSystem.Update(1f);
            fullSystem.Update(1f);
            Assert.Equal(1, fullEffect.ParticleCount);
            Assert.True(fullSystem.DiscardedByCapacity > 0);

            SceneVfxSystem capSystem = new SceneVfxSystem { MaxSubEmitterDepth = 1 };
            SceneVfxEmitter plain = new SceneVfxEmitter { MaxParticles = 1, Duration = 0.01f, Rate = 0f };
            for (int i = 0; i < 255; i++)
            {
                capSystem.Spawn(plain, default);
            }

            SceneVfxEmitter parentCfg = new SceneVfxEmitter { MaxParticles = 1, Duration = 0.01f, Rate = 0f };
            parentCfg.SubEmitters.Add(new SceneVfxSubEmitter
            {
                Trigger = SceneVfxSubEmitterTrigger.OnStart,
                Emitter = new SceneVfxEmitter { MaxParticles = 1, Duration = 0.01f, Rate = 0f }
            });
            int before = capSystem.Effects.Count;
            capSystem.Spawn(parentCfg, default);
            Assert.Equal(before + 1, capSystem.Effects.Count);

            SceneTrail trail = new SceneTrail();
            SceneTrailPoint point = new SceneTrailPoint(new Vector2F(3f, 4f), 1.5f);
            Assert.Equal(new Vector2F(3f, 4f), point.Position);
            Assert.Equal(1.5f, point.Age);
            trail.AddPoint(new Vector2F(0f, 0f));
            trail.Update(float.NaN);
            trail.Update(0f);
            trail.Update(0.6f);
            Assert.Equal(0, trail.Count);
        }

        /// <summary>
        /// Tests that skeleton covers nulls cycles invalid transforms ik edges clone bind and skeleton getter
        /// </summary>
        [Fact]
        public void Skeleton_CoversNullsCyclesInvalidTransformsIkEdgesCloneBindAndSkeletonGetter()
        {
            Assert.Throws<ArgumentNullException>(() => SceneSkeletonPose.EvaluateFk(null));
            SceneSkeleton skeleton = new SceneSkeleton();
            Assert.True(skeleton.TryAddBone(new SceneBone { Id = 1, ParentId = 0 }, out string error), error);
            Assert.True(skeleton.TryAddBone(new SceneBone { Id = 2, ParentId = 1 }, out error), error);
            Assert.False(skeleton.TryAddBone(new SceneBone { Id = 3, ParentId = 3 }, out error));
            Assert.Contains("cannot parent itself", error);
            Assert.True(skeleton.TryAddBone(new SceneBone { Id = 4 }, out error), error);
            skeleton.FindBone(4).ParentId = 99; // unreachable parent id
            skeleton.Bones.Add(new SceneBone { Id = 5 });

            skeleton.FindBone(1).ParentId = 2;
            skeleton.FindBone(2).ParentId = 1;
            SceneSkeletonPose cyclic = SceneSkeletonPose.EvaluateFk(skeleton);
            Assert.True(cyclic.Contains(1));
            skeleton.FindBone(1).ParentId = 0;
            skeleton.FindBone(2).ParentId = 1;
            skeleton.FindBone(4).ParentId = 0;
            Assert.False(skeleton.TryAddBone(new SceneBone { Id = 6, LocalRotation = float.NaN }, out error));
            Assert.Contains("local transform", error);
            Assert.False(skeleton.TrySetParent(1, 7, out error));
            Assert.Contains("not found", error);

            SceneSkeletonPose pose = SceneSkeletonPose.EvaluateFk(skeleton);
            Assert.Equal(float.NaN, SceneSkeletonSolver.SolveTwoBoneIk(skeleton, null, 1, 2, default).Error);
            Assert.Equal(float.NaN, SceneSkeletonSolver.SolveTwoBoneIk(skeleton, new SceneSkeletonPose(), 1, 2, default).Error);
            SceneSkeleton emptySkeleton = new SceneSkeleton();
            SceneSkeletonPose orphanPose = new SceneSkeletonPose();
            orphanPose.Set(1, default, 0f, new Vector2F(1f, 1f));
            orphanPose.Set(2, default, 0f, new Vector2F(1f, 1f));
            Assert.Equal(float.NaN, SceneSkeletonSolver.SolveTwoBoneIk(emptySkeleton, orphanPose, 1, 2, default).Error);

            SceneSkeleton zero = new SceneSkeleton();
            Assert.True(zero.TryAddBone(new SceneBone { Id = 1, Length = 0f }, out error), error);
            Assert.True(zero.TryAddBone(new SceneBone { Id = 2, ParentId = 1, Length = 0f }, out error), error);
            SceneSkeletonPose zeroPose = SceneSkeletonPose.EvaluateFk(zero);
            SceneTwoBoneIkResult zeroResult = SceneSkeletonSolver.SolveTwoBoneIk(zero, zeroPose, 1, 2, new Vector2F(5f, 0f));
            Assert.Equal(5f, zeroResult.Error, 3);
            Assert.Equal(float.NaN, SceneSkeletonSolver.SolveTwoBoneIk(zero, new SceneSkeletonPose(), 1, 2, default).Error);

            SceneSkinVertex vertex = new SceneSkinVertex { BindPosition = new Vector2F(1f, 2f) };
            vertex.Weights.Add(new SceneSkinWeight(1, 0.5f));
            SceneSkinVertex copy = vertex.Clone();
            Assert.Equal(1, copy.Weights.Count);
            SceneSkinMesh mesh = new SceneSkinMesh(zero);
            Assert.Same(zero, mesh.Skeleton);
            mesh.Vertices.Add(new SceneSkinVertex { BindPosition = new Vector2F(2f, 3f) });
            List<Vector2F> deformed = mesh.Skin(zeroPose, new List<string>());
            Assert.Single(deformed);
            Assert.Equal(new Vector2F(2f, 3f), deformed[0]);
        }

        /// <summary>
        /// Tests that replay covers validation errors escapes recorder and runner errors
        /// </summary>
        [Fact]
        public void Replay_CoversValidationErrorsEscapesRecorderAndRunnerErrors()
        {
            Assert.Throws<ArgumentNullException>(() => SceneReplayCodec.Serialize(null));
            Assert.False(SceneReplayCodec.TryDeserialize("{\"Checksum\":\"x\"}", out _, out string error));
            Assert.Contains("missing Checksum or Payload", error);

            string validPayload = SceneReplayCodec.SerializePayload(new SceneReplayDocument
            {
                Version = 1,
                InitialSceneJson = SceneDocumentCodec.Serialize(new SceneDocument { Gravity = 0f }),
                ExpectedFinalChecksum = "line1\nline2\r\t\"\\",
                Ticks = { new SceneReplayTick(new SceneInputState { MoveLeft = true, Jump = true }, 0.016f) },
                Checkpoints = { new SceneReplayCheckpoint(1, "abc") }
            });
            string validJson = WrapReplay(validPayload);
            Assert.True(SceneReplayCodec.TryDeserialize(validJson, out SceneReplayDocument parsed, out error), error);
            Assert.Equal(1, parsed.Ticks.Count);
            Assert.True(parsed.Ticks[0].Input.MoveLeft);
            Assert.True(parsed.Ticks[0].Input.Jump);
            Assert.Equal("line1\nline2\r\t\"\\", parsed.ExpectedFinalChecksum);

            Assert.False(SceneReplayCodec.TryDeserialize(WrapReplay("{\"Version\":1,\"InitialSceneJson\":\"\"}"), out _, out error));
            Assert.Contains("snapshot is empty", error);
            Assert.True(SceneReplayCodec.TryDeserialize(WrapReplay("{\"Version\":1,\"InitialSceneJson\":\"{}\",\"Ticks\":\"bad\"}"), out SceneReplayDocument noTicks, out error), error);
            Assert.Empty(noTicks.Ticks);
            Assert.False(SceneReplayCodec.TryDeserialize(WrapReplay("{\"Version\":1,\"InitialSceneJson\":\"{}\",\"Ticks\":[{\"Dt\":0}]}"), out _, out error));
            Assert.Contains("invalid delta time", error);
            Assert.False(SceneReplayCodec.TryDeserialize(WrapReplay("{\"Version\":1,\"InitialSceneJson\":\"{}\",\"Checkpoints\":[{\"Tick\":-1}]}"), out _, out error));
            Assert.Contains("invalid tick", error);
            string boolPayload = "{\"Version\":1,\"InitialSceneJson\":\"{}\",\"Ticks\":[{\"Dt\":0.016,\"Jump\":\"true\",\"Fire\":\"1\"},{\"Dt\":0.016}]}";
            Assert.True(SceneReplayCodec.TryDeserialize(WrapReplay(boolPayload), out SceneReplayDocument boolDoc, out error), error);
            Assert.True(boolDoc.Ticks[0].Input.Jump);
            Assert.True(boolDoc.Ticks[0].Input.Fire);
            Assert.False(boolDoc.Ticks[1].Input.Jump);

            Assert.Throws<ArgumentOutOfRangeException>(() => new SceneReplayRecorder(new SceneDocument { Gravity = 0f }).Record(new SceneInputState(), 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SceneReplayRecorder(new SceneDocument { Gravity = 0f }).RecordCheckpoint(-1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SceneReplayRecorder(new SceneDocument { Gravity = 0f }).RecordCheckpoint(0, null));
            Assert.Throws<ArgumentNullException>(() => SceneReplayRunner.ComputeSceneChecksum(null));
            Assert.False(SceneReplayRunner.TryReplay(null, out _, out error));
            Assert.Contains("null", error);

            SceneReplayRecorder recorder = new SceneReplayRecorder(new SceneDocument { Gravity = 0f });
            recorder.Record(new SceneInputState(), 0.016f);
            SceneReplayDocument built = recorder.Build(new SceneDocument { Gravity = 0f });
            Assert.NotEmpty(built.ExpectedFinalChecksum);
            SceneReplayCodec.Serialize(built);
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
        /// Tests that tile map stamps covers validation and no ops
        /// </summary>
        [Fact]
        public void TileMapStamps_CoversValidationAndNoOps()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TilePattern(0, 1, Array.Empty<int>()));
            Assert.Throws<ArgumentException>(() => new TilePattern(2, 2, new[] { 1 }));
            Assert.Throws<ArgumentException>(() => TilePattern.FromRows());
            Assert.Throws<ArgumentException>(() => TilePattern.FromRows(new int[][] { null }));
            TilePattern ragged = TilePattern.FromRows(new[] { 1, 2, 3 }, null, new[] { 4 });
            Assert.Equal(3, ragged.Width);
            Assert.Equal(3, ragged.Height);
            Assert.Equal(3, ragged.Get(2, 0));
            Assert.Equal(0, ragged.Get(3, 0));
            Assert.Equal(0, ragged.Get(-1, 0));
            Assert.Equal(0, ragged.Get(5, 5));

            TileMap map = new TileMap();
            map.AddLayer("main");
            Assert.Equal(0, TileMapStamps.Apply(null, 0, ragged, 0, 0));
            Assert.Equal(0, TileMapStamps.Apply(map, 99, ragged, 0, 0));
            Assert.Equal(0, TileMapStamps.Line(null, 0, 1, 0, 0, 2, 2));
            Assert.Equal(0, TileMapStamps.Line(map, 99, 1, 0, 0, 2, 2));
            Assert.Equal(0, TileMapStamps.Rectangle(null, 0, 1, 0, 0, 2, 2));
            Assert.Equal(0, TileMapStamps.Rectangle(map, 0, 1, 0, 0, 0, 2));
            Assert.Equal(0, TileMapStamps.Scatter(null, 0, 1, 0, 0, 2, 2, 1u, 0.5f));
            Assert.Equal(0, TileMapStamps.Scatter(map, 0, 1, 0, 0, 2, 2, 1u, 0f));
            Assert.Equal(0, TileMapStamps.Scatter(map, 0, 0, 0, 0, 2, 2, 1u, 0.5f));

            TilePattern pattern = TilePattern.FromRows(new[] { 1, 0 }, new[] { 0, 2 });
            Assert.Equal(2, TileMapStamps.Apply(map, 0, pattern, 0, 0, true));
            map.SetTile(0, 1, 0, 5);
            int erased = TileMapStamps.Apply(map, 0, pattern, 0, 0, true);
            Assert.Equal(3, erased);
            Assert.Equal(0, map.GetTile(0, 1, 0).TileId);
            map.SetTile(0, 0, 0, 0);
            map.SetTile(0, 0, 0, 5);
            Assert.Equal(1, TileMapStamps.Line(map, 0, 0, 0, 0, 0, 0));
            Assert.Equal(0, map.GetTile(0, 0, 0).TileId);
            Assert.Equal(1, TileMapStamps.Line(map, 0, 3, 0, 0, 0, 0));
            Assert.Equal(3, TileMapStamps.Line(map, 0, 3, 5, 5, 4, 3));
        }

        /// <summary>
        /// Tests that animation player runtime and settings cover residual branches
        /// </summary>
        /// <exception cref="InvalidOperationException">dispose fail</exception>
        [Fact]
        public void AnimationPlayer_RuntimeAndSettings_CoverResidualBranches()
        {
            SceneDocument scene = new SceneDocument { Gravity = 0f };
            SceneObject obj = new SceneObject
            {
                Id = 1, Name = "Anim", AnimationClipId = 1, AnimationAutoPlay = false,
                AnimationSpeed = float.NaN
            };
            scene.Objects.Add(obj);
            scene.AnimationClips.Add(new SceneAnimationClip
            {
                Id = 1, Frames = new List<int> { 0, 1 }, FramesPerSecond = 10f, Loop = true,
                Events = new List<SceneAnimationEvent> { new SceneAnimationEvent { Frame = 1, Name = "Evt", AudioClipId = 0 } }
            });
            SceneAnimationPlayer player = new SceneAnimationPlayer(scene);
            Assert.True(player.Play(1, 1));
            player.Step(0.1f);
            SceneAnimationEventInstance instance = player.Events[0];
            Assert.Equal(1, instance.ClipId);
            Assert.Equal("Animation", instance.ClipName);
            Assert.Equal(1, instance.Frame);
            player.Step(0.2f);
            Assert.True(player.Play(1, 1));
            player.Step(0.1f);

            SceneRuntime runtime = new SceneRuntime(new SceneDocument { Gravity = 0f });
            Action throwing = () => throw new InvalidOperationException("dispose fail");
            MethodInfo safeDispose = typeof(SceneRuntime).GetMethod("SafeDispose", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(safeDispose);
            safeDispose.Invoke(null, new object[] { throwing, "Test" });
            runtime.Dispose();
            runtime.Step(0.016f);
            Assert.Equal(0f, runtime.Time);

            SceneDocument eventScene = new SceneDocument { Gravity = 0f };
            SceneObject nonSpatial = new SceneObject
            {
                Id = 1, Name = "NonSpatial", AnimationClipId = 1, AnimationAutoPlay = true,
                AudioSpatial = false, AnimationSpeed = 1f
            };
            eventScene.Objects.Add(nonSpatial);
            eventScene.AudioClips.Add(new SceneAudioClip { Id = 1, Name = "Clip", Resource = "missing.wav" });
            eventScene.AnimationClips.Add(new SceneAnimationClip
            {
                Id = 1, Frames = new List<int> { 0, 1 }, FramesPerSecond = 1f, Loop = false,
                Events = new List<SceneAnimationEvent>
                {
                    new SceneAnimationEvent { Frame = 0, Name = "Sound", AudioClipId = 1 }
                }
            });
            using SceneRuntime eventRuntime = new SceneRuntime(eventScene);
            eventRuntime.Step(0.016f);
            eventRuntime.Step(1f);

            ScenePreferences prefs = new ScenePreferences
            {
                GraphicsQuality = "Bogus",
                AntiAliasing = "Bogus",
                WindowMode = "Bogus",
                TextureFilter = "Bogus",
                Fullscreen = false,
                ResolutionWidth = 640,
                ResolutionHeight = 360
            };
            GraphicsRenderOptions graphics = EngineRuntimeSettings.ToGraphicsOptions(prefs);
            Assert.Equal(GraphicsQualityPreset.High, graphics.Quality);
            Assert.Equal(GraphicsAntiAliasing.None, graphics.AntiAliasing);
            Assert.Equal(GraphicsWindowMode.Windowed, graphics.WindowMode);
            Assert.Equal(GraphicsTextureFilter.Linear, graphics.TextureFilter);
            Assert.Equal(GraphicsQualityPreset.High,
                EngineRuntimeSettings.ToGraphicsOptions(new ScenePreferences { WindowMode = " " }).Quality);

            SceneRuntime settingsRuntime = new SceneRuntime(new SceneDocument { Gravity = 0f });
            try
            {
                FakePlatform platform = new FakePlatform();
                GraphicsRuntime.SetActive(null, null, platform);
                EngineRuntimeSettings.ApplyAll(prefs, settingsRuntime, out string message);
                Assert.Equal(640, platform.SizeW);
                Assert.Equal(360, platform.SizeH);
                Assert.Contains("size=", message);
            }
            finally
            {
                GraphicsRuntime.Clear();
                settingsRuntime.Dispose();
                EngineRuntimeSettings.ResetAll();
            }

            Assert.Equal(-1.0, EngineMath.Min(-1.0, 2.0));
            Assert.Equal(1.5, EngineMath.Min(1.5, 2.0));
            Assert.Equal(2.5, EngineMath.Abs(-2.5));
            Assert.Equal(2.5, EngineMath.Abs(-2.5f), 3);
            Assert.Equal(1.0, EngineMath.Clamp(0.0, 1.0, 2.0));
            Assert.Equal(2.0, EngineMath.Clamp(5.0, 1.0, 2.0));
            Assert.Equal(1.5, EngineMath.Clamp(1.5, 1.0, 2.0));
            Assert.Equal(2.0, EngineMath.Round(2.4), 3);
            Assert.Equal(3.0, EngineMath.Ceiling(2.1), 3);
        }
    }
}
