using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Logging.Abstractions;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for build indicators, diagnostic trace levels/sinks, validation guards and preferences.</summary>
    public class EngineDiagnosticsTests
    {
        /// <summary>
        /// Tests that build info identifies debug and blocks publishing
        /// </summary>
        [Fact]
        public void BuildInfo_IdentifiesDebugAndBlocksPublishing()
        {
            Assert.Contains("Debug", EngineBuildInfo.DescribeBuild(true));
            Assert.Contains("DO NOT DISTRIBUTE", EngineBuildInfo.DescribeBuild(true));
            Assert.Equal("Release", EngineBuildInfo.DescribeBuild(false));
            Assert.Contains("DEBUG BUILD - NOT FOR DISTRIBUTION", EngineBuildInfo.DecorateTitle("Alis", true));
            Assert.Equal("Alis", EngineBuildInfo.DecorateTitle("Alis", false));
            if (EngineBuildInfo.IsDebugBuild)
            {
                Assert.Equal(EngineBuildKind.Debug, EngineBuildInfo.Kind);
                Assert.False(EngineBuildInfo.IsPublishAllowed);
                Assert.Contains("Debug", EngineBuildInfo.ConfigurationName);
                Assert.Throws<EngineValidationException>(() => EngineBuildInfo.EnsurePublishAllowed());
            }
            else
            {
                Assert.Equal(EngineBuildKind.Release, EngineBuildInfo.Kind);
                Assert.True(EngineBuildInfo.IsPublishAllowed);
                EngineBuildInfo.EnsurePublishAllowed();
            }
        }

        /// <summary>
        /// Tests that trace levels filter and capture structured entries
        /// </summary>
        [Fact]
        public void TraceLevels_FilterAndCaptureStructuredEntries()
        {
            EngineDiagnostics.ResetForTests();
            List<string> console = new List<string>();
            try
            {
                EngineDiagnostics.Configure(new EngineDiagnosticsOptions
                {
                    TraceLevel = LogLevel.Warning,
                    WriteToConsole = true,
                    WriteToFile = false,
                    ConsoleSink = line => console.Add(line)
                });
                Assert.False(EngineDiagnostics.IsEnabled(LogLevel.Info));
                Assert.True(EngineDiagnostics.IsEnabled(LogLevel.Warning));
                Assert.False(EngineDiagnostics.IsEnabled(LogLevel.None));

                EngineDiagnostics.Info("TestTrace", "T_INFO", "info suppressed");
                EngineDiagnostics.Trace("TestTrace", "T_TRACE", "trace suppressed");
                EngineDiagnostics.Warning("TestTrace", "T_WARN", "warning visible", "ctx=1");
                EngineDiagnostics.Error("TestTrace", "T_ERR", "error visible", new InvalidOperationException("boom"));
                EngineDiagnostics.Critical("TestTrace", "T_CRIT", "critical visible");

                List<EngineLogEntry> entries = EngineDiagnostics.GetEntries(LogLevel.Warning, "TestTrace");
                Assert.Equal(3, entries.Count);
                Assert.Equal("T_WARN", entries[0].Code);
                Assert.Equal("ctx=1", entries[0].Context);
                Assert.Equal(LogLevel.Error, entries[1].Level);
                Assert.Equal("boom", entries[1].Exception.Message);
                Assert.Equal(LogLevel.Critical, entries[2].Level);
                Assert.Equal(3, console.Count);
                Assert.Contains("[Warning]", console[0]);
                Assert.Contains("[TestTrace]", console[0]);
                Assert.Contains("T_ERR", console[1]);
                Assert.Contains("boom", console[1]);
                EngineDiagnosticsStatistics stats = EngineDiagnostics.GetStatistics();
                Assert.True(stats.Suppressed >= 2);
                Assert.Equal(1, stats.Warnings); // category filter? global may include other parallel logs; assert >=1
                Assert.True(stats.Warnings >= 1);
                Assert.True(stats.Errors >= 1);
                Assert.True(stats.Criticals >= 1);
                Assert.Contains("T_WARN", EngineDiagnostics.ExportText());

                Assert.True(EngineDiagnostics.TryParseLevel("Off", out LogLevel off));
                Assert.Equal(LogLevel.None, off);
                Assert.True(EngineDiagnostics.TryParseLevel("Debug", out LogLevel debug));
                Assert.Equal(LogLevel.Debug, debug);
                Assert.False(EngineDiagnostics.TryParseLevel("bogus", out _));
                Assert.Equal("Off", EngineDiagnostics.LevelName(LogLevel.None));
                Assert.Equal("Info", EngineDiagnostics.LevelName(LogLevel.Info));

                EngineDiagnostics.Clear();
                Assert.Equal(0, EngineDiagnostics.GetStatistics().TotalLogged);
                Assert.Empty(EngineDiagnostics.GetEntries(LogLevel.Trace, "TestTrace"));
            }
            finally
            {
                EngineDiagnostics.ResetForTests();
            }
        }

        /// <summary>
        /// Tests that ring buffer file sink and sink failures are safe
        /// </summary>
        /// <exception cref="IOException">sink down</exception>
        [Fact]
        public void RingBuffer_FileSinkAndSinkFailures_AreSafe()
        {
            EngineDiagnostics.ResetForTests();
            string dir = Path.Combine(Path.GetTempPath(), "alis_diag_" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(dir, "engine.log");
            try
            {
                EngineDiagnostics.Configure(new EngineDiagnosticsOptions
                {
                    TraceLevel = LogLevel.Trace,
                    BufferCapacity = 3,
                    WriteToConsole = false,
                    WriteToFile = true,
                    LogFilePath = path
                });
                for (int i = 0; i < 5; i++)
                {
                    EngineDiagnostics.Debug("DiagBuffer", "BUF_" + i, "message " + i);
                }

                Assert.Equal(3, EngineDiagnostics.GetEntries(LogLevel.Trace, "DiagBuffer").Count);
                Assert.True(EngineDiagnostics.GetStatistics().Dropped >= 2);
                Assert.True(File.Exists(path));
                string content = File.ReadAllText(path);
                Assert.Contains("BUF_4", content);
                Assert.Contains("message 4", content);

                // A bad file path must not throw or recurse; the sink failure is counted.
                EngineDiagnostics.Configure(new EngineDiagnosticsOptions
                {
                    TraceLevel = LogLevel.Trace,
                    WriteToConsole = false,
                    WriteToFile = true,
                    LogFilePath = dir // directory path cannot be opened as a file
                });
                long failuresBefore = EngineDiagnostics.GetStatistics().SinkFailures;
                EngineDiagnostics.Error("DiagBuffer", "BAD_SINK", "must not throw");
                Assert.True(EngineDiagnostics.GetStatistics().SinkFailures > failuresBefore);
                Assert.Contains("file:", EngineDiagnostics.LastSinkError);

                // Console sink failures are also isolated.
                EngineDiagnostics.Configure(new EngineDiagnosticsOptions
                {
                    TraceLevel = LogLevel.Trace,
                    WriteToConsole = true,
                    WriteToFile = false,
                    ConsoleSink = _ => throw new IOException("sink down")
                });
                failuresBefore = EngineDiagnostics.GetStatistics().SinkFailures;
                EngineDiagnostics.Info("DiagBuffer", "CONSOLE_SINK_FAIL", "must not throw");
                Assert.True(EngineDiagnostics.GetStatistics().SinkFailures > failuresBefore);
                Assert.Contains("console:", EngineDiagnostics.LastSinkError);
            }
            finally
            {
                EngineDiagnostics.ResetForTests();
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, true);
                }
            }
        }

        /// <summary>
        /// Tests that guard severity policy and validation helpers
        /// </summary>
        [Fact]
        public void Guard_SeverityPolicy_AndValidationHelpers()
        {
            EngineDiagnostics.ResetForTests();
            List<string> logs = new List<string>();
            try
            {
                EngineDiagnostics.Configure(new EngineDiagnosticsOptions
                {
                    TraceLevel = LogLevel.Trace,
                    WriteToConsole = true,
                    ConsoleSink = logs.Add,
                    EnableDebugValidation = true,
                    StrictValidation = true
                });

                Assert.True(EngineGuard.Check(true, "G_OK", "no problem"));
                Assert.Empty(logs);

                // Error fails fast in debug + strict, but simulated Release logs and returns false.
                if (EngineBuildInfo.IsDebugBuild)
                {
                    EngineValidationException ex = Assert.Throws<EngineValidationException>(() =>
                        EngineGuard.Check(false, "G_DEBUG_ERR", "boom", EngineIssueSeverity.Error, "ctx"));
                    Assert.Equal("G_DEBUG_ERR", ex.Code);
                    Assert.Contains("ctx", ex.Message);
                }

                Assert.False(EngineGuard.CheckMode(false, false, "G_RELEASE_ERR", "degraded", EngineIssueSeverity.Error, "ctx"));
                Assert.Contains(logs, line => line.Contains("G_RELEASE_ERR") && line.Contains("[Error]"));

                // Critical and fatal always throw even with Release profile.
                Assert.Throws<EngineValidationException>(() =>
                    EngineGuard.CheckMode(false, false, "G_CRIT", "critical", EngineIssueSeverity.Critical));
                Assert.Throws<EngineValidationException>(() =>
                    EngineGuard.CheckMode(false, false, "G_FATAL", "fatal", EngineIssueSeverity.Fatal));
                Assert.True(EngineGuard.ShouldThrow(false, EngineIssueSeverity.Fatal));
                Assert.False(EngineGuard.ShouldThrow(false, EngineIssueSeverity.Error));
                Assert.True(EngineGuard.ShouldThrow(true, EngineIssueSeverity.Error));
                Assert.False(EngineGuard.ShouldThrow(false, EngineIssueSeverity.Warning));

                int warningsBefore = logs.Count;
                Assert.False(EngineGuard.Check(false, "G_WARN", "warning", EngineIssueSeverity.Warning));
                Assert.True(logs.Count > warningsBefore);
                Assert.Contains(logs, line => line.Contains("G_WARN") && line.Contains("[Warning]"));

                // Helpers validate nulls, finiteness, ranges and indexes according to the build policy.
                Assert.True(EngineGuard.CheckNotNull("x", "G_NULL"));
                Assert.False(EngineGuard.CheckMode(false, false, "G_NULL_MODE", "missing", EngineIssueSeverity.Error));
                Assert.True(EngineGuard.CheckFinite(1.5f, "G_FINITE"));
                Assert.True(EngineGuard.CheckRange(0.5f, 0f, 1f, "G_RANGE_OK"));
                Assert.True(EngineGuard.CheckIndex(1, 2, "G_INDEX_OK"));
                Assert.True(EngineGuard.CheckFinite(new Alis.Core.Aspect.Math.Vector.Vector2F(1f, 2f), "G_V2"));
                Assert.True(EngineGuard.CheckFinite(new Alis.Core.Aspect.Math.Vector.Vector4F(1f, 2f, 3f, 4f), "G_V4"));
                if (EngineBuildInfo.IsDebugBuild)
                {
                    Assert.Throws<EngineValidationException>(() => EngineGuard.CheckNotNull(null, "G_NULL_FAIL"));
                    Assert.Throws<EngineValidationException>(() => EngineGuard.CheckFinite(float.NaN, "G_NAN"));
                    Assert.Throws<EngineValidationException>(() => EngineGuard.CheckPositive(0, "G_POS"));
                    Assert.Throws<EngineValidationException>(() => EngineGuard.CheckPositive(-1.0f, "G_POS_F"));
                    Assert.Throws<EngineValidationException>(() => EngineGuard.CheckRange(5f, 0f, 1f, "G_RANGE"));
                    Assert.Throws<EngineValidationException>(() => EngineGuard.CheckRange(5, 0, 3, "G_RANGE_I"));
                    Assert.Throws<EngineValidationException>(() => EngineGuard.CheckIndex(2, 2, "G_INDEX"));
                    Assert.Throws<EngineValidationException>(() =>
                        EngineGuard.CheckFinite(new Alis.Core.Aspect.Math.Vector.Vector2F(float.NaN, 0f), "G_V2_BAD"));
                    Exception wrapper = null;
                    try
                    {
                        EngineGuard.CheckNotNull(null, "G_NULL_WRAP");
                    }
                    catch (EngineValidationException exception)
                    {
                        wrapper = exception;
                    }

                    Assert.NotNull(wrapper);
                    Assert.Equal("G_NULL_WRAP", ((EngineValidationException)wrapper).Code);
                }
                else
                {
                    Assert.False(EngineGuard.CheckNotNull(null, "G_NULL_FAIL"));
                    Assert.False(EngineGuard.CheckFinite(float.NaN, "G_NAN"));
                    Assert.False(EngineGuard.CheckPositive(0, "G_POS"));
                    Assert.False(EngineGuard.CheckPositive(-1.0f, "G_POS_F"));
                    Assert.False(EngineGuard.CheckRange(5f, 0f, 1f, "G_RANGE"));
                    Assert.False(EngineGuard.CheckRange(5, 0, 3, "G_RANGE_I"));
                    Assert.False(EngineGuard.CheckIndex(2, 2, "G_INDEX"));
                    Assert.False(EngineGuard.CheckFinite(new Alis.Core.Aspect.Math.Vector.Vector2F(float.NaN, 0f), "G_V2_BAD"));
                    Assert.False(EngineGuard.CheckNotNull(null, "G_NULL_WRAP"));
                }

                // Debug-only checks: active in Debug unless disabled; skipped in Release by definition.
                EngineDiagnostics.Configure(new EngineDiagnosticsOptions
                {
                    TraceLevel = LogLevel.Trace, WriteToConsole = true, ConsoleSink = logs.Add,
                    EnableDebugValidation = false, StrictValidation = true
                });
                Assert.True(EngineGuard.CheckDebug(false, "G_DBG_OFF", "not executed when disabled"));
                int countBefore = logs.Count;
                Assert.True(EngineGuard.CheckDebug(true, "G_DBG_ON", "ok"));
                Assert.Equal(countBefore, logs.Count);

                EngineDiagnostics.Configure(new EngineDiagnosticsOptions
                {
                    TraceLevel = LogLevel.Trace, WriteToConsole = true, ConsoleSink = logs.Add,
                    EnableDebugValidation = true, StrictValidation = false
                });
                Assert.False(EngineGuard.Check(false, "G_STRICT_OFF", "no throw", EngineIssueSeverity.Error));
                Assert.True(EngineGuard.CheckDebug(true, "G_DBG_STRICT_OFF", "no throw"));

                EngineDiagnostics.Configure(new EngineDiagnosticsOptions
                {
                    TraceLevel = LogLevel.Trace, WriteToConsole = true, ConsoleSink = logs.Add,
                    EnableDebugValidation = true, StrictValidation = true
                });
                if (EngineBuildInfo.IsDebugBuild)
                {
                    Assert.Throws<EngineValidationException>(() =>
                        EngineGuard.CheckDebug(false, "G_DBG_ON_FAIL", "debug invariant"));
                }
                else
                {
                    Assert.True(EngineGuard.CheckDebug(false, "G_DBG_ON_FAIL", "skipped in release"));
                }

                EngineGuard.Report(EngineIssueSeverity.Info, "G_REPORT", "reported");
                Assert.Contains(logs, line => line.Contains("G_REPORT"));
                Assert.NotNull(EngineGuard.EnsureNotNull("value", "G_ENSURE"));
                if (EngineBuildInfo.IsDebugBuild)
                {
                    Assert.Throws<EngineValidationException>(() => EngineGuard.EnsureNotNull<string>(null, "G_ENSURE_NULL"));
                }
            }
            finally
            {
                EngineDiagnostics.ResetForTests();
            }
        }

        /// <summary>
        /// Tests that preferences round trip diagnostics options and apply to runtime
        /// </summary>
        [Fact]
        public void Preferences_RoundTripDiagnosticsOptions_AndApplyToRuntime()
        {
            EngineDiagnostics.ResetForTests();
            try
            {
                ScenePreferences preferences = new ScenePreferences
                {
                    TraceLevel = " Garbage ",
                    EnableDebugValidation = false,
                    StrictValidation = false,
                    WriteLogsToConsole = false,
                    WriteLogsToFile = true,
                    LogFilePath = "/tmp/diag-test.log"
                };
                Assert.True(preferences.Normalize());
                Assert.Equal("Info", preferences.TraceLevel);
                preferences.TraceLevel = "Trace";
                string json = ScenePreferencesCodec.Serialize(preferences);
                Assert.True(ScenePreferencesCodec.TryDeserialize(json, out ScenePreferences loaded, out string error), error);
                Assert.Equal("Trace", loaded.TraceLevel);
                Assert.False(loaded.EnableDebugValidation);
                Assert.False(loaded.StrictValidation);
                Assert.False(loaded.WriteLogsToConsole);
                Assert.True(loaded.WriteLogsToFile);
                Assert.Equal("/tmp/diag-test.log", loaded.LogFilePath);

                EngineDiagnostics.ApplyPreferences(loaded);
                EngineDiagnosticsOptions options = EngineDiagnostics.Options;
                Assert.Equal(LogLevel.Trace, options.TraceLevel);
                Assert.False(options.EnableDebugValidation);
                Assert.False(options.StrictValidation);
                Assert.False(options.WriteToConsole);
                Assert.True(options.WriteToFile);
                Assert.Equal("/tmp/diag-test.log", options.LogFilePath);

                loaded.ResetDiagnostics();
                Assert.Equal("Info", loaded.TraceLevel);
                Assert.True(loaded.EnableDebugValidation);
                Assert.True(loaded.WriteLogsToConsole);
                Assert.False(loaded.WriteLogsToFile);
            }
            finally
            {
                EngineDiagnostics.ResetForTests();
            }
        }

        /// <summary>
        /// Tests that runtime and event bus log invalid input and isolate failing listeners
        /// </summary>
        /// <exception cref="InvalidOperationException">listener boom</exception>
        [Fact]
        public void RuntimeAndEventBus_LogInvalidInputAndIsolateFailingListeners()
        {
            EngineDiagnostics.ResetForTests();
            List<string> logs = new List<string>();
            try
            {
                EngineDiagnostics.Configure(new EngineDiagnosticsOptions
                {
                    TraceLevel = LogLevel.Trace, WriteToConsole = true, ConsoleSink = logs.Add
                });
                SceneDocument scene = new SceneDocument { Name = "DiagScene", Gravity = 0f };
                using SceneRuntime runtime = new SceneRuntime(scene);
                runtime.Step(float.NaN);
                runtime.Step(-1f);
                Assert.Equal(0f, runtime.Time);
                runtime.UpdateViewport(new Alis.Core.Aspect.Math.Vector.Vector2F(float.NaN, 10f));
                Assert.Equal(new Alis.Core.Aspect.Math.Vector.Vector2F(640f, 360f), runtime.ViewportSize);
                runtime.Step(0.1f);
                Assert.Equal(0.05f, runtime.Time, 3);
                Assert.Contains(logs, line => line.Contains("RUNTIME_INVALID_DELTA"));
                Assert.Contains(logs, line => line.Contains("RUNTIME_VIEWPORT_REJECTED"));
                Assert.Contains(logs, line => line.Contains("RUNTIME_DELTA_CLAMPED"));

                int invoked = 0;
                SceneEventBus bus = new SceneEventBus();
                bus.Subscribe<int>(1, _ => throw new InvalidOperationException("listener boom"));
                bus.Subscribe<int>(2, _ => invoked++);
                Assert.Equal(1, bus.Emit(5));
                Assert.Equal(1, invoked);
                Assert.Contains(logs, line => line.Contains("EVENT_HANDLER_FAILED"));

                bool parsed = SceneDocumentCodec.TryDeserialize("{broken", out _);
                Assert.False(parsed);
                Assert.Contains(logs, line => line.Contains("SCENE_DESERIALIZE_FAILED"));
            }
            finally
            {
                EngineDiagnostics.ResetForTests();
            }
        }

        /// <summary>
        /// Tests that cli info reports build profile and publishability
        /// </summary>
        [Fact]
        public void CliInfo_ReportsBuildProfileAndPublishability()
        {
            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();
            int code = EngineCli.Run(new[] { "info" }, output, error);
            Assert.Equal(0, code);
            string text = output.ToString();
            Assert.Contains("build: ", text);
            Assert.Contains("publishable: ", text);
            if (EngineBuildInfo.IsDebugBuild)
            {
                Assert.Contains("DO NOT DISTRIBUTE", text);
                Assert.Contains("publishable: false", text);
            }
            else
            {
                Assert.Contains("publishable: true", text);
            }
        }

        /// <summary>
        /// Tests that exception names are mapped without runtime type metadata
        /// </summary>
        [Fact]
        public void ExceptionNames_AreMappedWithoutRuntimeTypeMetadata()
        {
            Assert.Equal(string.Empty, EngineExceptionNames.GetTypeName(null));
            Assert.Equal("InvalidOperationException", EngineExceptionNames.GetTypeName(new InvalidOperationException()));
            Assert.Equal("ArgumentNullException", EngineExceptionNames.GetTypeName(new ArgumentNullException("value")));
            Assert.Equal("IOException", EngineExceptionNames.GetTypeName(new IOException()));
            Assert.Equal("EngineValidationException",
                EngineExceptionNames.GetTypeName(new EngineValidationException("C1", "bad")));
            Assert.Equal("AggregateException",
                EngineExceptionNames.GetTypeName(new AggregateException(new InvalidOperationException())));
            Assert.Equal("Exception", EngineExceptionNames.GetTypeName(new CustomAotProbeException()));
        }

        /// <summary>
        /// The custom aot probe exception class
        /// </summary>
        /// <seealso cref="Exception"/>
        private sealed class CustomAotProbeException : Exception
        {
        }
    }
}
