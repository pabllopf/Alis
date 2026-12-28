using System;
using System.IO;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for runtime snapshots, typed save participants, checksums, backups, migration and storage.</summary>
    public class SceneSaveSystemTests
    {
        /// <summary>
        /// The counter participant class
        /// </summary>
        /// <seealso cref="ISceneSaveParticipant"/>
        private sealed class CounterParticipant : ISceneSaveParticipant
        {
            /// <summary>
            /// Gets the value of the type id
            /// </summary>
            public string TypeId => "demo.counter";
            /// <summary>
            /// Gets the value of the version
            /// </summary>
            public int Version => 1;
            /// <summary>
            /// Gets or sets the value of the count
            /// </summary>
            public int Count { get; set; }
            /// <summary>
            /// Gets or sets the value of the label
            /// </summary>
            public string Label { get; set; } = "none";
            /// <summary>
            /// Gets or sets the value of the collected
            /// </summary>
            public bool Collected { get; set; }
            /// <summary>
            /// Gets or sets the value of the elapsed
            /// </summary>
            public float Elapsed { get; set; }

            /// <summary>
            /// Captures the context
            /// </summary>
            /// <param name="context">The context</param>
            public void Capture(SceneSaveContext context)
            {
                context.SetInt("count", Count);
                context.SetString("label", Label);
                context.SetBool("collected", Collected);
                context.SetFloat("elapsed", Elapsed);
            }

            /// <summary>
            /// Restores the context
            /// </summary>
            /// <param name="context">The context</param>
            public void Restore(SceneSaveContext context)
            {
                Count = context.GetInt("count", -1);
                Label = context.GetString("label", "missing");
                Collected = context.GetBool("collected");
                Elapsed = context.GetFloat("elapsed");
            }
        }

        /// <summary>
        /// Creates the runtime
        /// </summary>
        /// <returns>The scene runtime</returns>
        private static SceneRuntime CreateRuntime()
        {
            SceneDocument scene = new SceneDocument { Name = "Save Scene", NextId = 1 };
            scene.Objects.Add(new SceneObject
            {
                Id = 1,
                Name = "Hero",
                Position = new Vector2F(12f, 34f),
                Color = new Vector4F(0.1f, 0.2f, 0.3f, 1f),
                TexturePath = "assets/hero.png"
            });
            scene.NextId = 2;
            return new SceneRuntime(scene);
        }

        /// <summary>
        /// Tests that capture and restore round trips scene and typed participants
        /// </summary>
        [Fact]
        public void CaptureAndRestore_RoundTripsSceneAndTypedParticipants()
        {
            SceneSaveSystem system = new SceneSaveSystem();
            CounterParticipant participant = new CounterParticipant
            {
                Count = 7, Label = "gate", Collected = true, Elapsed = 12.5f
            };
            system.Register(participant);
            using SceneRuntime runtime = CreateRuntime();
            runtime.Scene.FindObject(1).Position = new Vector2F(77f, 88f);
            SceneSaveDocument document = system.Capture("slot1", runtime, 42.25f, "2026-12-25T00:00:00.0000000Z");
            Assert.Equal("slot1", document.Slot);
            Assert.Equal(42.25f, document.PlaytimeSeconds);
            Assert.Equal("Save Scene", document.SceneName);
            Assert.Equal(1, document.SchemaVersion);
            Assert.Single(document.Participants);

            string json = SceneSaveCodec.Serialize(document);
            Assert.True(SceneSaveCodec.TryDeserialize(json, out SceneSaveDocument parsed, out string error), error);
            Assert.Equal(document.Checksum, parsed.Checksum);

            CounterParticipant restored = new CounterParticipant();
            SceneSaveSystem restoreSystem = new SceneSaveSystem();
            restoreSystem.Register(restored);
            SceneRestoreResult result = restoreSystem.Restore(parsed);
            Assert.True(result.Succeeded, result.Message);
            using SceneRuntime restoredRuntime = result.Runtime;
            Assert.Equal(new Vector2F(77f, 88f), result.Scene.FindObject(1).Position);
            Assert.Equal("assets/hero.png", result.Scene.FindObject(1).TexturePath);
            Assert.Equal(7, restored.Count);
            Assert.Equal("gate", restored.Label);
            Assert.True(restored.Collected);
            Assert.Equal(12.5f, restored.Elapsed);

            SceneRestoreResult missing = restoreSystem.Restore(new SceneSaveDocument
            {
                SceneJson = "{bad", SchemaVersion = 1
            });
            Assert.False(missing.Succeeded);
            Assert.Null(missing.Runtime);
        }

        /// <summary>
        /// Tests that checksum tamper and future schema are rejected
        /// </summary>
        [Fact]
        public void ChecksumTamperAndFutureSchema_AreRejected()
        {
            SceneSaveSystem system = new SceneSaveSystem();
            using SceneRuntime runtime = CreateRuntime();
            SceneSaveDocument document = system.Capture("slot1", runtime, 1f, "t");
            string json = SceneSaveCodec.Serialize(document);

            string tampered = json.Replace("\\\"PlaytimeSeconds\\\":1", "\\\"PlaytimeSeconds\\\":9");
            Assert.NotEqual(json, tampered);
            Assert.False(SceneSaveCodec.TryDeserialize(tampered, out _, out string error));
            Assert.Contains("checksum", error, StringComparison.OrdinalIgnoreCase);

            document.SchemaVersion = 99;
            Assert.False(system.Restore(document).Succeeded);
            Assert.False(SceneSaveCodec.TryDeserialize("{", out _, out error));
        }

        /// <summary>
        /// Tests that store backs up and recovers from primary corruption
        /// </summary>
        [Fact]
        public void Store_BacksUpAndRecoversFromPrimaryCorruption()
        {
            MemorySaveStorageBackend backend = new MemorySaveStorageBackend();
            SceneSaveStore store = new SceneSaveStore(backend);
            SceneSaveSystem system = new SceneSaveSystem();
            using SceneRuntime runtime = CreateRuntime();
            SceneSaveDocument v1 = system.Capture("slot", runtime, 10f, "t1");
            Assert.True(store.Save("slot", v1, out SceneSaveStoreResult result), result.Message);
            runtime.Scene.FindObject(1).Position = new Vector2F(500f, 600f);
            SceneSaveDocument v2 = system.Capture("slot", runtime, 20f, "t2");
            Assert.True(store.Save("slot", v2, out result), result.Message);

            // Corrupt the primary slot; backup should still hold v1.
            Assert.True(backend.TryWrite(SceneSaveStore.PrimaryKey("slot"), "not json", out _));
            Assert.True(store.TryLoad("slot", out SceneSaveDocument loaded, out SceneSaveStoreResult loadResult),
                loadResult.Message);
            Assert.True(loadResult.RecoveredFromBackup);
            Assert.Equal(10f, loaded.PlaytimeSeconds);
            Assert.NotNull(loaded);

            SceneSaveStore empty = new SceneSaveStore(new MemorySaveStorageBackend());
            Assert.False(empty.TryLoad("missing", out _, out loadResult));
            Assert.False(string.IsNullOrEmpty(loadResult.Message));
        }

        /// <summary>
        /// Tests that store failed commit preserves previous save
        /// </summary>
        [Fact]
        public void Store_FailedCommitPreservesPreviousSave()
        {
            MemorySaveStorageBackend backend = new MemorySaveStorageBackend();
            SceneSaveStore store = new SceneSaveStore(backend);
            SceneSaveSystem system = new SceneSaveSystem();
            using SceneRuntime runtime = CreateRuntime();
            Assert.True(store.Save("slot", system.Capture("slot", runtime, 1f, "t1"), out _));
            string previousPrimary = backend.Snapshot()[SceneSaveStore.PrimaryKey("slot")];

            backend.FailWriteWhen = key => key == SceneSaveStore.PrimaryKey("slot");
            Assert.False(store.Save("slot", system.Capture("slot", runtime, 2f, "t2"), out SceneSaveStoreResult failed));
            Assert.Contains("commit", failed.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(previousPrimary, backend.Snapshot()[SceneSaveStore.PrimaryKey("slot")]);
            backend.FailWriteWhen = null;
            Assert.True(store.TryLoad("slot", out SceneSaveDocument loaded, out _));
            Assert.Equal(1f, loaded.PlaytimeSeconds);
        }

        /// <summary>
        /// Tests that store migrates older save and preserves original on failure
        /// </summary>
        [Fact]
        public void Store_MigratesOlderSaveAndPreservesOriginalOnFailure()
        {
            MemorySaveStorageBackend backend = new MemorySaveStorageBackend();
            SceneSaveStore store = new SceneSaveStore(backend);
            SceneSaveSystem system = new SceneSaveSystem();
            using SceneRuntime runtime = CreateRuntime();
            SceneSaveDocument legacy = system.Capture("old", runtime, 5f, "t");
            legacy.SchemaVersion = 0;
            // Serialize a valid v0 payload by temporarily bypassing the current schema default.
            string legacyText = SerializeLegacy(legacy);
            Assert.True(backend.TryWrite(SceneSaveStore.PrimaryKey("old"), legacyText, out _));

            Assert.False(store.TryLoad("old", out _, out SceneSaveStoreResult noMigration));
            Assert.Contains("No migration", noMigration.Message);

            store.RegisterMigration(0, (SceneSaveDocument source, out SceneSaveDocument migrated, out string error) =>
            {
                migrated = source;
                migrated.SchemaVersion = 1;
                migrated.PlaytimeSeconds += 100f;
                error = string.Empty;
                return true;
            });
            Assert.True(store.TryLoad("old", out SceneSaveDocument loaded, out SceneSaveStoreResult result), result.Message);
            Assert.True(result.Migrated);
            Assert.Equal(0, result.MigratedFromVersion);
            Assert.Equal(105f, loaded.PlaytimeSeconds);

            // A failing migration keeps the original stored file untouched.
            SceneSaveDocument bad = system.Capture("bad", runtime, 5f, "t");
            bad.SchemaVersion = 0;
            string badText = SerializeLegacy(bad);
            Assert.True(backend.TryWrite(SceneSaveStore.PrimaryKey("bad"), badText, out _));
            SceneSaveStore failStore = new SceneSaveStore(backend);
            failStore.RegisterMigration(0, (SceneSaveDocument source, out SceneSaveDocument migrated, out string error) =>
            {
                migrated = null;
                error = "boom";
                return false;
            });
            Assert.False(failStore.TryLoad("bad", out _, out SceneSaveStoreResult failed));
            Assert.Contains("boom", failed.Message);
            Assert.Equal(badText, backend.Snapshot()[SceneSaveStore.PrimaryKey("bad")]);
        }

        /// <summary>
        /// Serializes the legacy using the specified document
        /// </summary>
        /// <param name="document">The document</param>
        /// <returns>The string</returns>
        private static string SerializeLegacy(SceneSaveDocument document)
        {
            // Payload serializer is public; build a valid wrapper so checksum validation passes.
            string payload = SceneSaveCodec.SerializePayload(document);
            string checksum = SceneSaveCodec.ComputeChecksum(payload);
            string escaped = payload.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n")
                .Replace("\r", "\\r").Replace("\t", "\\t");
            return "{\"Checksum\":\"" + checksum + "\",\"Payload\":\"" + escaped + "\"}";
        }

        /// <summary>
        /// Tests that file backend atomically writes and sanitizes slot names
        /// </summary>
        [Fact]
        public void FileBackend_AtomicallyWritesAndSanitizesSlotNames()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis_save_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                FileSaveStorageBackend backend = new FileSaveStorageBackend(root);
                Assert.True(backend.TryWrite("slot.save.json", "first", out string error), error);
                Assert.True(backend.TryWrite("slot.save.json", "second", out error), error);
                Assert.True(backend.TryRead("slot.save.json", out string text, out error), error);
                Assert.Equal("second", text);
                Assert.False(backend.TryRead("../escape.json", out _, out error));

                Assert.Equal("_._x", SceneSaveStore.SanitizeSlot("../x"));
                Assert.Equal("a_b_c", SceneSaveStore.SanitizeSlot("a/b\\c"));
                Assert.Contains("save.json", SceneSaveStore.PrimaryKey("my slot"));
                Assert.Contains("bak", SceneSaveStore.BackupKey("my slot"));
                Assert.True(backend.TryDelete("slot.save.json", out error));
                Assert.False(backend.TryRead("slot.save.json", out _, out _));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }
    }
}
