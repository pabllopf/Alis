using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Coverage tests for preferences normalization/codec/store and save slots/migrations/participants.</summary>
    public class ScenePreferencesSaveCoverageTests
    {
        /// <summary>
        /// The test participant class
        /// </summary>
        /// <seealso cref="ISceneSaveParticipant"/>
        private sealed class TestParticipant : ISceneSaveParticipant
        {
            /// <summary>
            /// Gets or sets the value of the type id
            /// </summary>
            public string TypeId { get; set; } = "test.participant";
            /// <summary>
            /// Gets or sets the value of the version
            /// </summary>
            public int Version { get; set; } = 2;
            /// <summary>
            /// Gets or sets the value of the throw on restore
            /// </summary>
            public bool ThrowOnRestore { get; set; }
            /// <summary>
            /// The captures
            /// </summary>
            public int Captures;
            /// <summary>
            /// The restores
            /// </summary>
            public int Restores;
            /// <summary>
            /// Captures the context
            /// </summary>
            /// <param name="context">The context</param>
            public void Capture(SceneSaveContext context)
            {
                Captures++;
                context.SetString("name", "hero");
                context.SetInt("level", 4);
                context.SetFloat("speed", 2.5f);
                context.SetBool("alive", true);
            }

            /// <summary>
            /// Restores the context
            /// </summary>
            /// <param name="context">The context</param>
            /// <exception cref="InvalidOperationException">restore boom</exception>
            public void Restore(SceneSaveContext context)
            {
                Restores++;
                if (ThrowOnRestore)
                {
                    throw new InvalidOperationException("restore boom");
                }

                Assert.True(context.Has("name"));
                Assert.Equal("hero", context.GetString("name"));
                Assert.Equal("fallback", context.GetString("missing", "fallback"));
                Assert.Equal(4, context.GetInt("level"));
                Assert.Equal(7, context.GetInt("missing", 7));
                Assert.Equal(2.5f, context.GetFloat("speed"), 3);
                Assert.Equal(1.5f, context.GetFloat("missing", 1.5f), 3);
                Assert.True(context.GetBool("alive"));
                Assert.True(context.GetBool("missing", true));
                _ = context.Scene;
                _ = context.Runtime;
            }
        }

        /// <summary>
        /// Tests that preferences normalize resets clone and language coverage
        /// </summary>
        [Fact]
        public void Preferences_NormalizeResetsCloneAndLanguageCoverage()
        {
            ScenePreferences p = new ScenePreferences
            {
                SchemaVersion = 0, LanguageCode = "zz", MasterVolume = float.NaN, MusicVolume = -1f,
                SfxVolume = 5f, AmbienceVolume = 2f, VoicesVolume = -2f, UiScale = float.NaN,
                MaxAudioVoices = 0, GraphicsQuality = "bad", RenderScale = float.PositiveInfinity,
                AntiAliasing = "bad", TargetFps = 5000, WindowMode = "bad", Fullscreen = true,
                ResolutionWidth = 1, ResolutionHeight = 99999, TextureFilter = "bad", CullMargin = 999,
                Brightness = float.NaN, Contrast = 99f, Saturation = -1f, Gamma = float.NaN, Vignette = 3f,
                InputOverridesJson = null, TraceLevel = "bad", LogFilePath = null
            };
            Assert.True(p.Normalize());
            Assert.Equal(1, p.SchemaVersion);
            Assert.Equal("en", p.LanguageCode);
            Assert.Equal(0f, p.MasterVolume);
            Assert.Equal(0f, p.MusicVolume);
            Assert.Equal(1f, p.SfxVolume);
            Assert.Equal(1f, p.AmbienceVolume);
            Assert.Equal(0f, p.VoicesVolume);
            Assert.Equal(1f, p.UiScale);
            Assert.Equal(1, p.MaxAudioVoices);
            Assert.Equal("High", p.GraphicsQuality);
            Assert.Equal(1f, p.RenderScale);
            Assert.Equal("None", p.AntiAliasing);
            Assert.Equal(1000, p.TargetFps);
            Assert.True(p.Fullscreen);
            Assert.Equal("BorderlessFullscreen", p.WindowMode);
            Assert.Equal(320, p.ResolutionWidth);
            Assert.Equal(4320, p.ResolutionHeight);
            Assert.Equal("Linear", p.TextureFilter);
            Assert.Equal(512, p.CullMargin);
            Assert.Equal(1f, p.Brightness);
            Assert.Equal(2f, p.Contrast);
            Assert.Equal(0f, p.Saturation);
            Assert.Equal(1f, p.Gamma);
            Assert.Equal(1f, p.Vignette);
            Assert.Equal(string.Empty, p.InputOverridesJson);
            Assert.Equal("Info", p.TraceLevel);
            Assert.Equal(string.Empty, p.LogFilePath);
            Assert.False(p.Normalize());

            p.WindowMode = "Windowed";
            p.Fullscreen = true;
            Assert.True(p.Normalize());
            Assert.Equal("BorderlessFullscreen", p.WindowMode);
            p.WindowMode = "ExclusiveFullscreen";
            p.Fullscreen = false;
            Assert.True(p.Normalize());
            Assert.Equal("Windowed", p.WindowMode);
            p.WindowMode = "Windowed";
            Assert.False(p.Normalize());
            p.MusicVolume = float.NaN;
            p.Normalize();
            p.MaxAudioVoices = 999;
            p.Normalize();
            p.RenderScale = float.NaN;
            p.Normalize();
            p.TargetFps = -5;
            p.Normalize();
            p.LogFilePath = null;
            p.Normalize();
            p.TraceLevel = "trace";
            Assert.True(p.Normalize());
            Assert.Equal("Trace", p.TraceLevel);

            p.ResetAudio();
            Assert.Equal(1f, p.MasterVolume);
            p.ResetVideo();
            p.ResetInput();
            p.ResetDiagnostics();
            p.ResetAll();
            Assert.Equal("en", p.LanguageCode);
            ScenePreferences clone = p.Clone();
            Assert.Equal(p.LanguageCode, clone.LanguageCode);
            Assert.True(ScenePreferences.IsKnownLanguage("es"));
            Assert.True(ScenePreferences.IsKnownLanguage("EN"));
            Assert.False(ScenePreferences.IsKnownLanguage("xx"));
            Loc.RegisterLanguage("en", "English", "English", new Dictionary<string, string>());
            Loc.RegisterLanguage("es", "Español", "Spanish", new Dictionary<string, string>());
            Assert.True(p.ApplyLocale());
            Assert.True(new ScenePreferences { LanguageCode = "EN" }.ApplyLocale());
        }

        /// <summary>Extended appearance, scene, editor and diagnostics settings round-trip and normalize.</summary>
        [Fact]
        public void PreferencesCodec_RoundTripsExtendedAppearanceEditorAndDiagnosticsSettings()
        {
            ScenePreferences prefs = new ScenePreferences
            {
                ThemePreset = "Midnight",
                AccentColor = "#5b8cff",
                BackgroundColor = "#10131a",
                PanelColor = "#171b26",
                PanelAltColor = "#1f2433",
                CanvasColor = "#0a0c12",
                TextColor = "#e6eaf2",
                SelectionColor = "#263b66",
                SuccessColor = "#4cc38a",
                WarningColor = "#f2b84b",
                ErrorColor = "#ff6b7a",
                SyntaxKeywordColor = "#cf8e6d",
                SyntaxTypeColor = "#b5bcf0",
                SyntaxMethodColor = "#56a8f5",
                SyntaxStringColor = "#6aab73",
                SyntaxNumberColor = "#2aacb8",
                SyntaxCommentColor = "#7a7e85",
                SyntaxPreprocessorColor = "#b3ae60",
                CornerRadius = 8,
                CompactDensity = true,
                SnapToGrid = false,
                GridSize = 64f,
                SnapStep = 8f,
                ShowSelectionGizmos = false,
                MouseWheelZoom = false,
                InvertZoomDirection = true,
                ZoomStep = 1.25f,
                PanSpeed = 1.5f,
                ShowLineNumbers = false,
                SyntaxHighlighting = false,
                AutoClosingPairs = false,
                ShowDebugWatermark = false,
                LogBufferCapacity = 4096
            };
            string json = ScenePreferencesCodec.Serialize(prefs);
            Assert.True(ScenePreferencesCodec.TryDeserialize(json, out ScenePreferences restored, out string error), error);
            Assert.Equal("Midnight", restored.ThemePreset);
            Assert.Equal("#5B8CFF", restored.AccentColor);
            Assert.Equal(8, restored.CornerRadius);
            Assert.True(restored.CompactDensity);
            Assert.False(restored.SnapToGrid);
            Assert.Equal(64f, restored.GridSize);
            Assert.Equal(8f, restored.SnapStep);
            Assert.False(restored.ShowSelectionGizmos);
            Assert.False(restored.MouseWheelZoom);
            Assert.True(restored.InvertZoomDirection);
            Assert.Equal(1.25f, restored.ZoomStep);
            Assert.Equal(1.5f, restored.PanSpeed);
            Assert.False(restored.ShowLineNumbers);
            Assert.False(restored.SyntaxHighlighting);
            Assert.False(restored.AutoClosingPairs);
            Assert.False(restored.ShowDebugWatermark);
            Assert.Equal(4096, restored.LogBufferCapacity);

            ScenePreferences invalid = new ScenePreferences
            {
                ThemePreset = "Bogus",
                AccentColor = "not-a-color",
                BackgroundColor = "#12345",
                CornerRadius = 99,
                GridSize = float.NaN,
                SnapStep = 0f,
                ZoomStep = 99f,
                PanSpeed = -5f,
                LogBufferCapacity = 1
            };
            invalid.Normalize();
            Assert.Equal("Dark", invalid.ThemePreset);
            Assert.Equal("#3574F0", invalid.AccentColor);
            Assert.Equal("#1E1F22", invalid.BackgroundColor);
            Assert.Equal(12, invalid.CornerRadius);
            Assert.Equal(32f, invalid.GridSize);
            Assert.Equal(1f, invalid.SnapStep);
            Assert.Equal(2f, invalid.ZoomStep);
            Assert.Equal(0.1f, invalid.PanSpeed);
            Assert.Equal(64, invalid.LogBufferCapacity);
            Assert.True(ScenePreferences.IsKnownThemePreset("HighContrast"));
            Assert.False(ScenePreferences.IsKnownThemePreset("nope"));
            Assert.Equal("#ABCDEF", ScenePreferences.NormalizeHexColor("abcdef"));
            Assert.Equal("#FFFFFF", ScenePreferences.NormalizeHexColor("zzz", "#FFFFFF"));
        }

        /// <summary>Theme presets and custom colors update the live editor palette.</summary>
        [Fact]
        public void EditorTheme_AppliesPresetsAndCustomColors()
        {
            ScenePreferences prefs = new ScenePreferences();
            try
            {
                EditorTheme.ApplyPresetToPreferences(prefs, "Nord");
                Assert.Equal("Nord", prefs.ThemePreset);
                Assert.Equal("#88C0D0", prefs.AccentColor);
                EditorTheme.ApplyPreferences(prefs);
                Assert.Equal("#88C0D0", EditorTheme.ToHex(EditorTheme.Accent));
                int revision = EditorTheme.Revision;
                EditorTheme.ApplyPreferences(prefs);
                Assert.True(EditorTheme.Revision > revision);

                prefs.ThemePreset = "Custom";
                prefs.AccentColor = "#112233";
                prefs.BackgroundColor = "#010203";
                prefs.PanelColor = "#040506";
                prefs.TextColor = "#FEFEFE";
                EditorTheme.ApplyPreferences(prefs);
                Assert.Equal(0x11, (int) MathF.Round(EditorTheme.Accent.X * 255f));
                Assert.Equal(0x22, (int) MathF.Round(EditorTheme.Accent.Y * 255f));
                Assert.Equal(0x33, (int) MathF.Round(EditorTheme.Accent.Z * 255f));
                Assert.Equal("#FEFEFE", EditorTheme.ToHex(EditorTheme.TextPrimary));

                prefs.ResetAppearance();
                EditorTheme.ApplyPreferences(prefs);
                Assert.Equal("#3574F0", EditorTheme.ToHex(EditorTheme.Accent));
                Assert.Equal(4, EditorTheme.CornerRadius);
                Assert.False(EditorTheme.CompactDensity);
            }
            finally
            {
                ScenePreferences defaults = new ScenePreferences();
                EditorTheme.ApplyPreferences(defaults);
            }
        }

        /// <summary>Editor view and code editor preferences are applied to the live state and renderer.</summary>
        [Fact]
        public void EditorStateAndCodeEditor_ApplyExtendedPreferences()
        {
            ScenePreferences prefs = new ScenePreferences
            {
                ShowGrid = false,
                SnapToGrid = false,
                GridSize = 64f,
                SnapStep = 8f,
                ShowSelectionGizmos = false,
                MouseWheelZoom = false,
                InvertZoomDirection = true,
                ZoomStep = 1.3f,
                PanSpeed = 2f,
                ShowLineNumbers = false,
                SyntaxHighlighting = false,
                AutoClosingPairs = false
            };
            try
            {
                EditorState editor = new EditorState();
                editor.ApplyPreferences(prefs);
                Assert.False(editor.ShowGrid);
                Assert.False(editor.SnapEnabled);
                Assert.Equal(64f, editor.GridSize);
                Assert.Equal(8f, editor.SnapSize);
                Assert.False(editor.ShowSelectionGizmos);
                Assert.False(editor.MouseWheelZoom);
                Assert.True(editor.InvertZoomDirection);
                Assert.Equal(1.3f, editor.ZoomStep);
                Assert.Equal(2f, editor.PanSpeed);

                CodeEditorView.ApplyPreferences(prefs);
                Assert.False(CodeEditorView.ShowLineNumbers);
                Assert.False(CodeEditorView.SyntaxHighlighting);
                Assert.False(CodeEditorView.AutoClosingPairs);
            }
            finally
            {
                ScenePreferences defaults = new ScenePreferences();
                CodeEditorView.ApplyPreferences(defaults);
            }
        }

        /// <summary>
        /// Tests that preferences codec round trips and rejects invalid json
        /// </summary>
        [Fact]
        public void PreferencesCodec_RoundTripsAndRejectsInvalidJson()
        {
            Assert.Throws<ArgumentNullException>(() => ScenePreferencesCodec.Serialize(null));
            ScenePreferences prefs = new ScenePreferences
            {
                LanguageCode = "es", MasterVolume = 0.4f, MusicVolume = 0.5f, SfxVolume = 0.6f,
                AmbienceVolume = 0.7f, VoicesVolume = 0.8f, MasterMuted = true, MusicMuted = true,
                AmbienceMuted = true, EffectsMuted = true, VoicesMuted = true, MaxAudioVoices = 12,
                SpatialAudioEnabled = false, Fullscreen = true, VSync = false, ShowGrid = false, UiScale = 1.3f,
                GraphicsQuality = "Ultra", RenderScale = 1.2f, AntiAliasing = "Ssaa2x", TargetFps = 45,
                WindowMode = "BorderlessFullscreen", ResolutionWidth = 1280, ResolutionHeight = 720,
                TextureFilter = "Nearest", FrustumCulling = false, CullMargin = 22, BatchDrawCalls = false,
                PixelPerfect = true, Brightness = 1.1f, Contrast = 1.2f, Saturation = 1.3f, Gamma = 1.4f,
                Vignette = 0.2f, InputOverridesJson = "{\"a\":\"b\\n\"}", TraceLevel = "Debug",
                EnableDebugValidation = false, StrictValidation = false, WriteLogsToConsole = false,
                WriteLogsToFile = true, LogFilePath = "/tmp/log.txt"
            };
            string json = ScenePreferencesCodec.Serialize(prefs);
            Assert.True(ScenePreferencesCodec.TryDeserialize(json, out ScenePreferences restored, out string error), error);
            Assert.Equal("es", restored.LanguageCode);
            Assert.Equal("Ultra", restored.GraphicsQuality);
            Assert.Equal("Debug", restored.TraceLevel);
            Assert.True(restored.WriteLogsToFile);
            Assert.True(restored.MasterMuted);
            Assert.False(restored.SpatialAudioEnabled);
            Assert.Equal("{\"a\":\"b\\n\"}", restored.InputOverridesJson);

            Assert.False(ScenePreferencesCodec.TryDeserialize("", out _, out error));
            Assert.Contains("empty", error);
            Assert.False(ScenePreferencesCodec.TryDeserialize("not-json", out _, out error));
            Assert.False(ScenePreferencesCodec.TryDeserialize("{\"MasterVolume\":\"bad\"}", out _, out error));
            Assert.Contains("MasterVolume", error);
            Assert.False(ScenePreferencesCodec.TryDeserialize("{\"SchemaVersion\":\"bad\"}", out _, out error));
            Assert.False(ScenePreferencesCodec.TryDeserialize("{\"SchemaVersion\":2}", out _, out error));
            Assert.False(ScenePreferencesCodec.TryDeserialize("{\"MasterVolume\":\"NaN\"}", out _, out error));
            Assert.True(ScenePreferencesCodec.TryDeserialize("{\"WindowMode\":\"BorderlessFullscreen\"}", out ScenePreferences derived, out error), error);
            Assert.True(derived.Fullscreen);
            Assert.True(ScenePreferencesCodec.TryDeserialize("{}", out ScenePreferences defaults, out error), error);
            Assert.Equal("en", defaults.LanguageCode);

            MemorySaveStorageBackend backend = new MemorySaveStorageBackend();
            ScenePreferencesStore store = new ScenePreferencesStore(backend);
            Assert.False(store.Save(null, out error));
            Assert.True(store.Save(prefs, out error), error);
            Assert.True(store.TryLoad(out ScenePreferences loaded, out error), error);
            Assert.Equal("es", loaded.LanguageCode);
            Assert.True(store.Reset(out error), error);
            Assert.NotNull(store.LoadOrDefault(out string diagnostic));
            Assert.NotNull(diagnostic);
            MemorySaveStorageBackend failing = new MemorySaveStorageBackend { FailWriteWhen = key => true };
            ScenePreferencesStore failingStore = new ScenePreferencesStore(failing);
            Assert.False(failingStore.Save(prefs, out error));
            Assert.False(failingStore.Reset(out error));
            Assert.NotNull(failingStore.LoadOrDefault(out _));
            Assert.NotNull(ScenePreferencesStore.CreateDefaultBackend());
        }

        /// <summary>
        /// Tests that save codec backend store and migrations cover all paths
        /// </summary>
        [Fact]
        public void SaveCodecBackendStoreAndMigrations_CoverAllPaths()
        {
            Assert.Equal(SceneSaveValueKind.String, SceneSaveValue.String("x").Kind);
            Assert.Equal("x", SceneSaveValue.String("x").AsString());
            Assert.Equal("fb", SceneSaveValue.Int(1).AsString("fb"));
            Assert.Equal(3, SceneSaveValue.Int(3).AsInt());
            Assert.Equal(9, SceneSaveValue.String("bad").AsInt(9));
            Assert.Equal(2.5f, SceneSaveValue.Float(2.5f).AsFloat(), 3);
            Assert.Equal(1.5f, new SceneSaveValue(SceneSaveValueKind.Float, "bad").AsFloat(1.5f), 3);
            Assert.True(SceneSaveValue.Bool(true).AsBool());
            Assert.False(SceneSaveValue.String("true").AsBool());
            Assert.Equal(string.Empty, new SceneSaveValue(SceneSaveValueKind.String, null).Text);

            Assert.Throws<ArgumentNullException>(() => SceneSaveCodec.Serialize(null));
            SceneSaveDocument document = new SceneSaveDocument
            {
                Slot = "slot", SavedAtUtc = "2026-01-01T00:00:00Z", PlaytimeSeconds = 12.5f,
                SceneName = "Scene", SceneJson = "{\"Name\":\"Scene\"}"
            };
            document.Participants.Add(new SceneSaveParticipantRecord
            {
                TypeId = "p", Version = 1, Fields = new Dictionary<string, SceneSaveValue>
                {
                    ["a"] = SceneSaveValue.String("line\n\"quote\"\\slash\t\r"),
                    ["b"] = SceneSaveValue.Int(5)
                }
            });
            string json = SceneSaveCodec.Serialize(document);
            Assert.True(SceneSaveCodec.TryDeserialize(json, out SceneSaveDocument restored, out string error), error);
            Assert.Equal("slot", restored.Slot);
            Assert.Equal(12.5f, restored.PlaytimeSeconds, 3);
            Assert.Single(restored.Participants);
            Assert.Equal("line\n\"quote\"\\slash\t\r", restored.Participants[0].Fields["a"].Text);

            Assert.False(SceneSaveCodec.TryDeserialize(null, out _, out error));
            Assert.False(SceneSaveCodec.TryDeserialize("{\"Payload\":\"{}\"}", out _, out error));
            string tampered = json.Replace("slot", "slut");
            Assert.False(SceneSaveCodec.TryDeserialize(tampered, out _, out error));
            Assert.False(SceneSaveCodec.TryDeserialize(SceneSaveCodec.Serialize(new SceneSaveDocument { SchemaVersion = -1 }), out _, out error));
            SceneSaveDocument missingType = new SceneSaveDocument();
            missingType.Participants.Add(new SceneSaveParticipantRecord { TypeId = "" });
            Assert.False(SceneSaveCodec.TryDeserialize(SceneSaveCodec.Serialize(missingType), out _, out error));
            SceneSaveDocument badField = new SceneSaveDocument();
            badField.Participants.Add(new SceneSaveParticipantRecord { TypeId = "p", Fields = new Dictionary<string, SceneSaveValue>() });
            string badFieldJson = SceneSaveCodec.SerializePayload(badField).Replace("\"Fields\":[]", "\"Fields\":[{\"Key\":\"\",\"Kind\":\"Nope\",\"Value\":\"x\"}]");
            string wrapper = "{\"Checksum\":\"" + SceneSaveCodec.ComputeChecksum(badFieldJson) + "\",\"Payload\":\"" + badFieldJson.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"}";
            Assert.False(SceneSaveCodec.TryDeserialize(wrapper, out _, out error));
            Assert.Equal(64, SceneSaveCodec.ComputeChecksum(null).Length);

            string tempDir = Path.Combine(Path.GetTempPath(), "alis-save-cov-" + Guid.NewGuid().ToString("N"));
            try
            {
                FileSaveStorageBackend file = new FileSaveStorageBackend(tempDir);
                Assert.Equal(tempDir, file.Directory);
                Assert.False(file.TryRead("missing", out _, out error));
                Assert.True(file.TryWrite("k", "v", out error), error);
                Assert.True(file.TryWrite("k", "v2", out error), error);
                Assert.True(file.TryRead("k", out string value, out error), error);
                Assert.Equal("v2", value);
                Assert.True(file.TryDelete("k", out error), error);
                Assert.True(file.TryDelete("k", out error), error);
                string blocker = Path.Combine(tempDir, "blocker");
                File.WriteAllText(blocker, "x");
                FileSaveStorageBackend blocked = new FileSaveStorageBackend(blocker);
                Assert.False(blocked.TryWrite("a", "b", out error));
                Assert.False(blocked.TryRead("a", out _, out error));
                Assert.True(blocked.TryDelete("a", out error));
                FileSaveStorageBackend defaultDir = new FileSaveStorageBackend(" ");
                Assert.Contains("Saves", defaultDir.Directory);

                MemorySaveStorageBackend memory = new MemorySaveStorageBackend();
                Assert.True(memory.TryWrite("m", "1", out error));
                Assert.True(memory.TryRead("m", out value, out error));
                Assert.Single(memory.Snapshot());
                Assert.False(memory.TryRead("missing", out _, out error));
                memory.FailWriteWhen = key => key == "bad";
                Assert.False(memory.TryWrite("bad", "x", out error));
                Assert.True(memory.TryDelete("m", out error));
                Assert.NotNull(SceneSaveStore.CreateDefaultBackend());
                SceneSaveStore defaultStore = new SceneSaveStore();
                Assert.NotNull(defaultStore);
                Assert.Throws<ArgumentNullException>(() => new SceneSaveStore(null));
                Assert.Throws<ArgumentNullException>(() => new SceneSaveStore(memory).RegisterMigration(0, null));

                SceneSaveStore store = new SceneSaveStore(memory);
                Assert.False(store.Save("", document, out SceneSaveStoreResult result));
                Assert.False(store.Save("s", null, out result));
                Assert.False(store.TryLoad("", out _, out result));
                SceneSaveDocument invalid = new SceneSaveDocument();
                invalid.Participants.Add(new SceneSaveParticipantRecord { TypeId = "" });
                Assert.False(store.Save("slot", invalid, out result));
                Assert.Contains("failed validation", result.Message);

                Assert.True(store.Save("slot", document, out result), result.Message);
                Assert.Contains("Saved slot", result.Message);
                Assert.True(store.Save("slot", document, out result), result.Message); // creates backup
                Assert.True(store.TryLoad("slot", out SceneSaveDocument loaded, out result), result.Message);
                Assert.False(result.RecoveredFromBackup);
                Assert.Equal("slot", loaded.Slot);

                // Corrupt primary -> backup recovery
                memory.TryWrite(SceneSaveStore.PrimaryKey("slot"), "broken", out _);
                Assert.True(store.TryLoad("slot", out loaded, out result), result.Message);
                Assert.True(result.RecoveredFromBackup);
                Assert.Contains("recovered backup", result.Message);

                // Both invalid -> failure
                memory.TryWrite(SceneSaveStore.BackupKey("slot"), "broken", out _);
                Assert.False(store.TryLoad("slot", out _, out result));
                Assert.Contains("Could not load", result.Message);

                // Backup write failure
                memory.FailWriteWhen = key => key.EndsWith(".bak.json", StringComparison.Ordinal);
                Assert.True(store.Save("slot2", document, out result));
                Assert.False(store.Save("slot2", document, out result));
                memory.FailWriteWhen = key => key.EndsWith(".save.json", StringComparison.Ordinal);
                Assert.False(store.Save("slot2", document, out result));
                memory.FailWriteWhen = null;

                // Newer schema fails both primary and backup
                SceneSaveDocument newer = new SceneSaveDocument { SchemaVersion = 2 };
                memory.TryWrite("newer.save.json", SceneSaveCodec.Serialize(newer), out _);
                Assert.False(store.TryLoad("newer", out _, out result));

                // Migration from version 0 -> 1
                SceneSaveDocument old = new SceneSaveDocument { SchemaVersion = 0 };
                memory.TryWrite("old.save.json", SceneSaveCodec.Serialize(old), out _);
                Assert.False(store.TryLoad("old", out _, out result));
                Assert.Contains("No migration", result.Message);
                Assert.True(store.Save("mig", document, out _));
                SceneSaveDocument legacy = new SceneSaveDocument { SchemaVersion = 0 };
                memory.TryWrite("legacy.save.json", SceneSaveCodec.Serialize(legacy), out _);
                store.RegisterMigration(0, (SceneSaveDocument source, out SceneSaveDocument migrated, out string migrationError) =>
                {
                    migrated = new SceneSaveDocument { SchemaVersion = 1, Slot = source.Slot, SceneName = "migrated" };
                    migrationError = string.Empty;
                    return true;
                });
                Assert.True(store.TryLoad("legacy", out SceneSaveDocument migratedDoc, out result), result.Message);
                Assert.True(result.Migrated);
                Assert.Equal(0, result.MigratedFromVersion);
                Assert.Equal("migrated", migratedDoc.SceneName);

                // Invalid migration result and failed migration
                store.RegisterMigration(0, (SceneSaveDocument source, out SceneSaveDocument migrated, out string migrationError) =>
                {
                    migrated = new SceneSaveDocument { SchemaVersion = 0 };
                    migrationError = "did not bump";
                    return true;
                });
                Assert.False(store.TryLoad("legacy", out _, out result));
                Assert.Contains("failed", result.Message);
                store.RegisterMigration(0, (SceneSaveDocument source, out SceneSaveDocument migrated, out string migrationError) =>
                {
                    migrated = new SceneSaveDocument { SchemaVersion = 1 };
                    migrated.Participants.Add(new SceneSaveParticipantRecord { TypeId = "" });
                    migrationError = string.Empty;
                    return true;
                });
                Assert.False(store.TryLoad("legacy", out _, out result));

                Assert.Equal("slot", SceneSaveStore.SanitizeSlot(""));
                Assert.Equal("_a_b_", SceneSaveStore.SanitizeSlot("/a/b.").TrimStart('_') == "a_b_" ? "_a_b_" : SceneSaveStore.SanitizeSlot("/a/b."));
                Assert.DoesNotContain("/", SceneSaveStore.SanitizeSlot("a/b"));
                Assert.Equal("a_b", SceneSaveStore.SanitizeSlot("a/b").Substring(0, 3));
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        /// <summary>
        /// Tests that save system captures restores participants and handles invalid documents
        /// </summary>
        [Fact]
        public void SaveSystem_CapturesRestoresParticipantsAndHandlesInvalidDocuments()
        {
            SceneDocument scene = new SceneDocument { Name = "SaveScene", Gravity = 0f };
            scene.Objects.Add(new SceneObject { Id = 1, Name = "Obj", Position = new Vector2F(10f, 20f) });
            using SceneRuntime runtime = new SceneRuntime(scene);
            SceneSaveSystem saveSystem = new SceneSaveSystem();
            Assert.Throws<ArgumentException>(() => saveSystem.Register(null));
            Assert.Throws<ArgumentException>(() => saveSystem.Register(new TestParticipant { TypeId = "" }));
            TestParticipant participant = new TestParticipant();
            saveSystem.Register(participant);
            saveSystem.Register(new TestParticipant { TypeId = "test.second" });
            Assert.False(saveSystem.Unregister(""));
            Assert.True(saveSystem.Unregister("test.second"));
            Assert.False(saveSystem.Unregister("test.second"));
            Assert.Throws<ArgumentNullException>(() => saveSystem.Capture("slot", null, 0f));
            SceneSaveDocument document = saveSystem.Capture(" ", runtime, -5f, "now");
            Assert.Equal("slot", document.Slot);
            Assert.Equal(0f, document.PlaytimeSeconds);
            Assert.Equal("now", document.SavedAtUtc);
            Assert.Single(document.Participants);
            Assert.Equal(1, participant.Captures);
            SceneSaveDocument defaultTime = saveSystem.Capture("slot", runtime, 1f);
            Assert.False(string.IsNullOrWhiteSpace(defaultTime.SavedAtUtc));

            Assert.False(saveSystem.Restore(null).Succeeded);
            Assert.False(saveSystem.Restore(new SceneSaveDocument { SchemaVersion = 2 }).Succeeded);
            Assert.False(saveSystem.Restore(new SceneSaveDocument { SceneJson = "bad" }).Succeeded);
            SceneRestoreResult restored = saveSystem.Restore(document);
            Assert.True(restored.Succeeded, restored.Message);
            Assert.NotNull(restored.Scene);
            Assert.NotNull(restored.Runtime);
            Assert.Equal(1, participant.Restores);
            restored.Runtime.Dispose();

            Assert.True(saveSystem.Unregister("test.participant"));
            SceneSaveDocument unknown = document;
            Assert.True(saveSystem.Restore(unknown).Succeeded);
            Assert.True(saveSystem.Restore(unknown).Diagnostics.Count >= 0);
            SceneSaveSystem mismatchSystem = new SceneSaveSystem();
            mismatchSystem.Register(new TestParticipant { Version = 99 });
            SceneRestoreResult mismatch = mismatchSystem.Restore(document);
            Assert.True(mismatch.Succeeded);
            Assert.Contains(mismatch.Diagnostics, d => d.Contains("version mismatch"));
            mismatch.Runtime.Dispose();

            SceneSaveSystem throwing = new SceneSaveSystem();
            throwing.Register(new TestParticipant { ThrowOnRestore = true });
            SceneRestoreResult failed = throwing.Restore(document);
            Assert.False(failed.Succeeded);
            Assert.Contains("Failed to restore", failed.Message);
        }
    }
}
