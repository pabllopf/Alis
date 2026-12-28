using System;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for typed user preferences and deterministic scene input replays.</summary>
    public class ScenePreferencesReplayTests
    {
        /// <summary>
        /// Tests that preferences normalize codec and selective reset
        /// </summary>
        [Fact]
        public void Preferences_NormalizeCodecAndSelectiveReset()
        {
            ScenePreferences prefs = new ScenePreferences
            {
                LanguageCode = "ES",
                MasterVolume = 2f,
                MusicVolume = -1f,
                SfxVolume = float.NaN,
                UiScale = 9f,
                InputOverridesJson = "{\"0\":\"x\"}",
                Fullscreen = true,
                VSync = false
            };
            Assert.True(prefs.Normalize());
            Assert.Equal("es", prefs.LanguageCode);
            Assert.Equal(1f, prefs.MasterVolume);
            Assert.Equal(0f, prefs.MusicVolume);
            Assert.Equal(0f, prefs.SfxVolume);
            Assert.Equal(2f, prefs.UiScale);
            Assert.False(prefs.Normalize());

            prefs.LanguageCode = "zz";
            prefs.Normalize();
            Assert.Equal("en", prefs.LanguageCode);
            Assert.True(ScenePreferences.IsKnownLanguage("fr"));
            Assert.False(ScenePreferences.IsKnownLanguage("zz"));

            string json = ScenePreferencesCodec.Serialize(prefs);
            Assert.True(ScenePreferencesCodec.TryDeserialize(json, out ScenePreferences loaded, out string error), error);
            Assert.Equal("en", loaded.LanguageCode);
            Assert.Equal(1f, loaded.MasterVolume);
            Assert.Equal("{\"0\":\"x\"}", loaded.InputOverridesJson);
            Assert.True(loaded.Fullscreen);
            Assert.False(loaded.VSync);

            loaded.ResetAudio();
            Assert.Equal(1f, loaded.MasterVolume);
            Assert.Equal(0.8f, loaded.MusicVolume);
            Assert.True(loaded.Fullscreen); // audio reset preserves video
            loaded.ResetVideo();
            Assert.False(loaded.Fullscreen);
            Assert.True(loaded.VSync);
            Assert.Equal(1f, loaded.UiScale);
            loaded.ResetInput();
            Assert.True(loaded.ShowGrid);
            Assert.Equal(string.Empty, loaded.InputOverridesJson);
            loaded.LanguageCode = "fr";
            loaded.ResetAll();
            Assert.Equal("en", loaded.LanguageCode);

            ScenePreferences clone = loaded.Clone();
            clone.MasterVolume = 0.25f;
            Assert.Equal(1f, loaded.MasterVolume);

            Assert.False(ScenePreferencesCodec.TryDeserialize("", out _, out error));
            Assert.False(ScenePreferencesCodec.TryDeserialize("{", out _, out error));
            Assert.False(ScenePreferencesCodec.TryDeserialize("{\"SchemaVersion\":99}", out _, out error));
            Assert.Contains("newer", error);
            Assert.False(ScenePreferencesCodec.TryDeserialize(
                "{\"SchemaVersion\":1,\"MasterVolume\":NaN}", out _, out error));
            Assert.Contains("non-finite", error);
            Assert.False(ScenePreferencesCodec.TryDeserialize(
                "{\"SchemaVersion\":1,\"MasterVolume\":\"loud\"}", out _, out error));
        }

        /// <summary>
        /// Tests that preferences store saves loads and falls back to defaults
        /// </summary>
        [Fact]
        public void PreferencesStore_SavesLoadsAndFallsBackToDefaults()
        {
            MemorySaveStorageBackend backend = new MemorySaveStorageBackend();
            ScenePreferencesStore store = new ScenePreferencesStore(backend);
            Assert.False(store.TryLoad(out ScenePreferences missing, out string error));
            Assert.Equal("en", missing.LanguageCode);
            Assert.Contains("not found", error);

            ScenePreferences prefs = new ScenePreferences
            {
                LanguageCode = "fr", MasterVolume = 0.5f, MusicVolume = 0.4f, SfxVolume = 0.3f, VSync = false
            };
            Assert.True(store.Save(prefs, out error), error);
            Assert.True(store.TryLoad(out ScenePreferences loaded, out error), error);
            Assert.Equal("fr", loaded.LanguageCode);
            Assert.Equal(0.5f, loaded.MasterVolume);
            Assert.False(loaded.VSync);

            // Corrupt stored data yields defaults and a diagnostic without throwing.
            Assert.True(backend.TryWrite(ScenePreferencesStore.Key, "corrupt", out _));
            ScenePreferences fallback = store.LoadOrDefault(out string diagnostic);
            Assert.Equal("en", fallback.LanguageCode);
            Assert.Contains("parse", diagnostic, StringComparison.OrdinalIgnoreCase);

            Assert.True(store.Reset(out error), error);
            Assert.True(store.TryLoad(out loaded, out error), error);
            Assert.Equal(1f, loaded.MasterVolume);
            Assert.False(store.Save(null, out error));
        }

        /// <summary>
        /// Creates the replay scene
        /// </summary>
        /// <returns>The scene</returns>
        private static SceneDocument CreateReplayScene()
        {
            SceneDocument scene = new SceneDocument { Name = "Replay", WorldSize = new Vector2F(500f, 500f), Gravity = 0f, NextId = 2 };
            SceneObject player = new SceneObject
            {
                Id = 1,
                Name = "Player",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(100f, 100f),
                Size = new Vector2F(20f, 20f)
            };
            player.Behaviors.Add(new SceneBehavior { Kind = SceneBehaviorKind.PlayerController, Speed = 100f, JumpSpeed = 300f });
            scene.Objects.Add(player);
            return scene;
        }

        /// <summary>
        /// Tests that replay records serializes and replays checkpoints and checksum
        /// </summary>
        [Fact]
        public void Replay_RecordsSerializesAndReplaysCheckpointsAndChecksum()
        {
            using SceneRuntime original = new SceneRuntime(CreateReplayScene());
            SceneReplayRecorder recorder = new SceneReplayRecorder(original.Scene, seed: 7);
            for (int i = 0; i < 20; i++)
            {
                SceneInputState input = new SceneInputState
                {
                    MoveRight = i < 10,
                    MoveLeft = i >= 15,
                    Jump = i == 5 || i == 6
                };
                recorder.Record(input, 0.016f);
                original.Input.Set(input);
                if (i == 4)
                {
                    // The runtime itself advances via SceneRuntime.Step in record loop below, no manual tick here.
                }
                original.Step(0.016f);
                if (i + 1 == 5 || i + 1 == 10)
                {
                    recorder.RecordCheckpoint(i + 1, original.Scene);
                }
            }

            Assert.Equal(20, recorder.TickCount);
            SceneReplayDocument document = recorder.Build(original.Scene);
            Assert.Equal(2, document.Checkpoints.Count);
            Assert.False(string.IsNullOrEmpty(document.ExpectedFinalChecksum));
            string json = SceneReplayCodec.Serialize(document);
            Assert.True(SceneReplayCodec.TryDeserialize(json, out SceneReplayDocument parsed, out string error), error);
            Assert.Equal(20, parsed.Ticks.Count);
            Assert.True(SceneReplayRunner.TryReplay(parsed, out SceneDocument replayed, out error), error);
            Assert.Equal(SceneReplayRunner.ComputeSceneChecksum(original.Scene),
                SceneReplayRunner.ComputeSceneChecksum(replayed));
            Assert.True(replayed.FindObject(1).Position.X > 100f);
            // Tampering wrapper checksum is rejected by codec.
            string tampered = json.Replace("\\\"Seed\\\":7", "\\\"Seed\\\":8");
            Assert.NotEqual(json, tampered);
            Assert.False(SceneReplayCodec.TryDeserialize(tampered, out _, out error));
            Assert.Contains("checksum", error, StringComparison.OrdinalIgnoreCase);

            // Wrong expected final checksum fails replay.
            parsed.ExpectedFinalChecksum = new string('0', 64);
            Assert.False(SceneReplayRunner.TryReplay(parsed, out _, out error));
            Assert.Contains("final checksum", error);

            // Diverged checkpoint fails at the exact tick.
            parsed.ExpectedFinalChecksum = document.ExpectedFinalChecksum;
            parsed.Checkpoints[0] = new SceneReplayCheckpoint(5, new string('1', 64));
            Assert.False(SceneReplayRunner.TryReplay(parsed, out _, out error));
            Assert.Contains("checkpoint tick 5", error);

            Assert.False(SceneReplayCodec.TryDeserialize("", out _, out error));
            Assert.False(SceneReplayCodec.TryDeserialize("{bad", out _, out error));
            SceneReplayDocument future = new SceneReplayDocument { Version = 2, InitialSceneJson = document.InitialSceneJson };
            Assert.False(SceneReplayCodec.TryDeserialize(SceneReplayCodec.Serialize(future), out _, out error));
            Assert.Contains("Unsupported replay version", error);
            Assert.Throws<ArgumentOutOfRangeException>(() => recorder.Record(default, 0f));
            Assert.Throws<ArgumentNullException>(() => new SceneReplayRecorder(null));
            Assert.False(SceneReplayRunner.TryReplay(new SceneReplayDocument { Version = 1, InitialSceneJson = "{bad" },
                out _, out error));
        }
    }
}
