using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Alis.Core.Aspect.Logging.Abstractions;
using Alis.Core.Engine2D;
using Alis.Core.Graphic.Backends;
using Xunit;

namespace Alis.Test.Engine2D
{
    /// <summary>Residual coverage for diagnostics, profiler, module snapshots and CLI error paths.</summary>
    public class EngineDiagnosticsCliCoverageTests
    {
        private sealed class MinimalBackend : IGraphicsBackend
        {
            public string Id { get; set; } = "fake";
            public string DisplayName => "Fake";
            public GraphicsBackendKind Kind => GraphicsBackendKind.OpenGl;
            public string Description => "Fake backend";
            public bool IsAvailable => true;
            public string StatusMessage => string.Empty;
            public int Priority => 0;
            public IGraphicsSession CreateSession() => null;
        }

        private sealed class MinimalDevice : IGraphicsDevice
        {
            public string ApiName { get; set; } = "FakeApi";
            public string RendererName => "Fake";
            public uint CreateShader(GraphicsShaderStage stage, string source, out bool success, out string infoLog) { success = true; infoLog = string.Empty; return 1; }
            public void DeleteShader(uint shader) { }
            public uint CreateProgram() => 1;
            public void AttachShader(uint program, uint shader) { }
            public bool LinkProgram(uint program, out string infoLog) { infoLog = string.Empty; return true; }
            public void DeleteProgram(uint program) { }
            public int GetUniformLocation(uint program, string name) => 0;
            public void SetUniform1(uint program, int location, int value) { }
            public void SetUniform1(uint program, int location, float value) { }
            public void SetUniform2(uint program, int location, float x, float y) { }
            public void SetUniformMatrix4(int location, ReadOnlySpan<float> matrix) { }
            public uint GenVertexArray() => 1;
            public void BindVertexArray(uint vertexArray) { }
            public void DeleteVertexArray(uint vertexArray) { }
            public uint GenBuffer() => 1;
            public void BindBuffer(GraphicsBufferTarget target, uint buffer) { }
            public void UploadBuffer(GraphicsBufferTarget target, ReadOnlySpan<byte> data, GraphicsBufferUsage usage) { }
            public void UploadBuffer(GraphicsBufferTarget target, IntPtr data, int byteLength, GraphicsBufferUsage usage) { }
            public void DeleteBuffer(uint buffer) { }
            public void DefineVertexAttribute(int index, int components, GraphicsAttributeType type, bool normalized, int stride, int offset) { }
            public void EnableVertexAttribute(int index) { }
            public uint GenTexture() => 1;
            public void DeleteTexture(uint texture) { }
            public void ActiveTexture(int unit) { }
            public void BindTexture(uint texture) { }
            public void UploadTexture2D(int width, int height, IntPtr rgbaPixels, GraphicsTextureFilter filter, GraphicsTextureWrap wrap) { }
            public uint GenFramebuffer() => 1;
            public void BindFramebuffer(uint framebuffer) { }
            public void AttachColorTexture(uint texture) { }
            public void SetViewport(int x, int y, int width, int height) { }
            public void SetScissor(int x, int y, int width, int height) { }
            public void SetCapability(GraphicsCapability capability, bool enabled) { }
            public void SetBlendEquation(GraphicsBlendEquation equation) { }
            public void SetBlendFunction(GraphicsBlendFactor source, GraphicsBlendFactor destination) { }
            public void SetClearColor(float red, float green, float blue, float alpha) { }
            public void Clear(GraphicsClearMask mask) { }
            public void UseProgram(uint program) { }
            public void DrawArrays(GraphicsPrimitiveType mode, int first, int count) { }
            public void DrawElements(GraphicsPrimitiveType mode, int count, GraphicsIndexType type, int offsetBytes) { }
            public int GetError() => 0;
        }

        [Fact]
        public void DiagnosticsOptionsExceptionPropertiesLevelsPreferencesAndBanner()
        {
            EngineDiagnostics.ResetForTests();
            try
            {
                EngineValidationException validation = new EngineValidationException("C", "problem", EngineIssueSeverity.Error, "ctx", new InvalidOperationException("inner"));
                Assert.Equal(EngineIssueSeverity.Error, validation.Severity);
                Assert.Equal("ctx", validation.Context);
                Assert.Contains("(ctx)", validation.Message);
                Assert.Equal("C", validation.Code);
                _ = new EngineValidationException(null, null);

                EngineDiagnosticsOptions options = new EngineDiagnosticsOptions { BufferCapacity = 0, LogFilePath = null, TraceLevel = (LogLevel) 99 };
                Assert.True(options.Normalize());
                Assert.Equal(1, options.BufferCapacity);
                Assert.Equal(string.Empty, options.LogFilePath);
                Assert.Equal(LogLevel.Info, options.TraceLevel);
                options.BufferCapacity = 70000;
                Assert.True(options.Normalize());
                Assert.Equal(65536, options.BufferCapacity);
                Assert.False(options.Normalize());
                EngineDiagnosticsOptions cloned = options.Clone();
                Assert.Equal(65536, cloned.BufferCapacity);

                EngineDiagnostics.Log(LogLevel.None, "X", "NONE", "ignored");
                Assert.False(EngineDiagnostics.TryParseLevel("   ", out _));
                EngineDiagnostics.SetMinimumLevel(LogLevel.Debug);
                Assert.Equal(LogLevel.Debug, EngineDiagnostics.Options.TraceLevel);
                Assert.True(EngineDiagnostics.IsEnabled(LogLevel.Debug));
                EngineDiagnostics.Info("CatA", "A", "msg");
                EngineDiagnostics.Warning("CatB", "B", "msg");
                Assert.Single(EngineDiagnostics.GetEntries(LogLevel.Warning));
                Assert.Single(EngineDiagnostics.GetEntries(LogLevel.Trace, "cata"));
                EngineDiagnostics.ApplyPreferences(null);
                EngineDiagnostics.CapturePreferences(null);
                ScenePreferences prefs = new ScenePreferences
                {
                    TraceLevel = "Trace",
                    WriteLogsToConsole = false,
                    WriteLogsToFile = false,
                    LogFilePath = null
                };
                EngineDiagnostics.ApplyPreferences(prefs);
                Assert.Equal(LogLevel.Trace, EngineDiagnostics.Options.TraceLevel);
                EngineDiagnostics.CapturePreferences(prefs);
                Assert.Equal("Trace", prefs.TraceLevel);
                Assert.Equal(string.Empty, prefs.LogFilePath);

                string label = EngineBuildInfo.DistributionLabel;
                Assert.NotNull(label);
                string suffix = EngineBuildInfo.WindowTitleSuffix;
                Assert.NotNull(suffix);
                Assert.Equal("Title [DEBUG BUILD - NOT FOR DISTRIBUTION]", EngineBuildInfo.DecorateTitle("Title", true));
                Assert.Equal("Title", EngineBuildInfo.DecorateTitle("Title", false));
                string decorated = EngineBuildInfo.DecorateTitle("Title");
                Assert.NotNull(decorated);
                EngineBuildInfo.LogBanner();
                Assert.NotEmpty(EngineDiagnostics.GetEntries(LogLevel.Trace, "Build"));

                EngineGuard.Report(EngineIssueSeverity.Trace, "G_TRACE", "trace");
                EngineGuard.Report(EngineIssueSeverity.Debug, "G_DEBUG", "debug");
                Assert.NotEmpty(EngineDiagnostics.GetEntries(LogLevel.Trace, "Validation"));

                if (!EngineBuildInfo.IsDebugBuild)
                {
                    Assert.True(EngineGuard.CheckPositive(2, "G_POS_I"));
                    Assert.True(EngineGuard.CheckRange(1, 0, 2, "G_RANGE_I"));
                }
                else
                {
                    Assert.Throws<EngineValidationException>(() => EngineGuard.CheckPositive(0, "G_POS_I"));
                    Assert.Throws<EngineValidationException>(() => EngineGuard.CheckRange(3, 0, 2, "G_RANGE_I"));
                }
            }
            finally
            {
                EngineDiagnostics.ResetForTests();
            }
        }

        [Fact]
        public void DiagnosticsFileSinksDefaultPathAndBrowserSkip()
        {
            EngineDiagnostics.ResetForTests();
            string dir = Path.Combine(Path.GetTempPath(), "alis_diag_cov_" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(dir, "nested", "engine.log");
            try
            {
                EngineDiagnostics.Configure(new EngineDiagnosticsOptions
                {
                    TraceLevel = LogLevel.Trace,
                    WriteToConsole = false,
                    WriteToFile = true,
                    LogFilePath = path
                });
                EngineDiagnostics.Info("FileCov", "F1", "first");
                EngineDiagnostics.Info("FileCov", "F2", "second");
                Assert.True(File.Exists(path));
                Assert.Contains("F2", File.ReadAllText(path));
                string secondPath = Path.Combine(dir, "other", "engine.log");
                EngineDiagnostics.Configure(new EngineDiagnosticsOptions
                {
                    TraceLevel = LogLevel.Trace,
                    WriteToConsole = false,
                    WriteToFile = true,
                    LogFilePath = secondPath
                });
                EngineDiagnostics.Info("FileCov", "F3", "third");
                Assert.True(File.Exists(secondPath));

                Engine2DPlatform.SetBrowserOverride(() => true);
                EngineDiagnostics.Info("FileCov", "F4", "browser");
                Engine2DPlatform.ResetOverrides();

                string defaultDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Alis", "Logs");
                string defaultLog = Path.Combine(defaultDir, "engine.log");
                bool existedBefore = File.Exists(defaultLog);
                EngineDiagnostics.Configure(new EngineDiagnosticsOptions
                {
                    TraceLevel = LogLevel.Trace,
                    WriteToConsole = false,
                    WriteToFile = true,
                    LogFilePath = string.Empty
                });
                EngineDiagnostics.Info("FileCov", "F_DEFAULT", "default path");
                Assert.True(File.Exists(defaultLog));
                Assert.Contains("F_DEFAULT", File.ReadAllText(defaultLog));
            }
            finally
            {
                Engine2DPlatform.ResetOverrides();
                EngineDiagnostics.ResetForTests();
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, true);
                }
            }
        }

        [Fact]
        public void FrameProfiler_CoversGuardsCapacityLastSampleEmptySnapshotAndMultiJson()
        {
            FrameProfiler profiler = new FrameProfiler(0);
            Assert.Equal(1, profiler.Capacity);
            Assert.Null(profiler.LastSample);
            Assert.Equal(0, profiler.GetSnapshot().Total.Count);
            profiler.BeginSection("ignored");
            profiler.RecordSection("ignored", 1.0);
            profiler.SetCounter("ignored", 1.0);
            profiler.EndSection();
            Assert.Null(profiler.EndFrame());

            profiler.BeginFrame();
            profiler.BeginSection(" ");
            profiler.RecordSection(" ", 1.0);
            profiler.SetCounter("", 1.0);
            profiler.RecordSection("dup", 1.0);
            profiler.RecordSection("dup", 2.0);
            profiler.BeginSection("live");
            profiler.BeginSection("live");
            profiler.EndSection();
            profiler.EndSection();
            profiler.SetCounter("a", 1.0);
            profiler.SetCounter("b", 2.0);
            FrameProfileSample sample = profiler.EndFrame();
            Assert.NotNull(sample);
            Assert.Equal(3.0, sample.Sections["dup"], 3);
            Assert.Equal(2, sample.Sections.Count);
            Assert.Same(sample, profiler.LastSample);
            Assert.Equal(1, profiler.Capacity);

            profiler.BeginFrame();
            profiler.RecordSection("second", 4.0);
            profiler.SetCounter("c", 3.0);
            profiler.SetCounter("d", 4.0);
            profiler.EndFrame();
            string json = profiler.ExportJson();
            Assert.Contains("\"c\"", json);
            Assert.Contains("\"d\"", json);
            Assert.Contains("\"second\"", json);
            Assert.Equal(0, FrameProfiler.Compute(null).Count);

            profiler.Enabled = false;
            profiler.BeginSection("off");
            profiler.RecordSection("off", 1.0);
            profiler.SetCounter("off", 1.0);
            profiler.EndSection();
            profiler.EndFrame();
            profiler.Enabled = true;
            profiler.BeginFrame();
            profiler.Enabled = false;
            profiler.EndFrame();
            Assert.Equal(1, profiler.SampleCount);
        }

        [Fact]
        public void ModuleSnapshot_CoversGraphicBranchesInventoryAndMissingModules()
        {
            EngineModuleSnapshot manual = new EngineModuleSnapshot
            {
                Available = true,
                GraphicsApi = "MyApi",
                GraphicsBackendId = "backend",
                GraphicsModule = "Alis.Core.Graphic.backend"
            };
            string described = manual.Describe();
            Assert.Contains("api=MyApi", described);
            manual.GraphicsFramebufferAvailable = true;
            Assert.Contains("fbo=on", manual.Describe());
            Assert.True(manual.AllCoreModulesPresent);
            Assert.Equal("physics=unavailable ecs=unavailable audio=unavailable graphics=unavailable", EngineModuleSnapshot.Empty.Describe());

            SceneRuntime runtime = new SceneRuntime(new SceneDocument { Gravity = 0f });
            try
            {
                GraphicsRuntime.Clear();
                MinimalDevice device = new MinimalDevice();
                GraphicsRuntime.SetActive(null, device);
                EngineModuleSnapshot deviceSnapshot = runtime.ModuleStatus();
                Assert.Equal("Alis.Core.Graphic", deviceSnapshot.GraphicsModule);
                Assert.Equal("FakeApi", deviceSnapshot.GraphicsBackendId);
                Assert.Equal("FakeApi", deviceSnapshot.GraphicsApi);

                device.ApiName = null;
                Assert.Equal(string.Empty, runtime.ModuleStatus().GraphicsApi);
                device.ApiName = string.Empty;
                EngineModuleSnapshot emptyApi = runtime.ModuleStatus();
                Assert.Equal("device", emptyApi.GraphicsBackendId);
                Assert.Equal(string.Empty, emptyApi.GraphicsApi);

                MinimalBackend backend = new MinimalBackend { Id = "fake" };
                GraphicsRuntime.SetActive(backend, device);
                EngineModuleSnapshot backendSnapshot = runtime.ModuleStatus();
                Assert.Equal("Alis.Core.Graphic.fake", backendSnapshot.GraphicsModule);
                Assert.Equal("fake", backendSnapshot.GraphicsBackendId);

                Assert.False(EngineModuleStatus.VerifyModulesPresent(null, out string missing));
                Assert.Equal("runtime", missing);
                Assert.True(EngineModuleStatus.VerifyModulesPresent(runtime, out missing));
                Assert.Equal(string.Empty, missing);

                object physics = GetRuntimeModule(runtime, "Physics");
                object ecs = GetRuntimeModule(runtime, "Ecs");
                object audio = GetRuntimeModule(runtime, "Audio");
                object vfx = GetRuntimeModule(runtime, "Vfx");
                SetRuntimeModule(runtime, "Physics", null);
                SetRuntimeModule(runtime, "Ecs", null);
                SetRuntimeModule(runtime, "Audio", null);
                SetRuntimeModule(runtime, "Vfx", null);
                Assert.False(EngineModuleStatus.VerifyModulesPresent(runtime, out missing));
                Assert.Contains("physics", missing);
                Assert.Contains("ecs", missing);
                Assert.Contains("audio", missing);
                Assert.Contains("vfx", missing);

                EngineModuleSnapshot unavailable = runtime.ModuleStatus();
                Assert.False(unavailable.AllCoreModulesPresent);
                Assert.Contains("unavailable", unavailable.PhysicsModule);
                Assert.Contains("unavailable", unavailable.EcsModule);
                Assert.Contains("unavailable", unavailable.AudioModule);
                SetRuntimeModule(runtime, "Physics", physics);
                SetRuntimeModule(runtime, "Ecs", ecs);
                SetRuntimeModule(runtime, "Audio", audio);
                SetRuntimeModule(runtime, "Vfx", vfx);
                runtime.Dispose();
            }
            finally
            {
                GraphicsRuntime.Clear();
            }
        }

        private static object GetRuntimeModule(SceneRuntime runtime, string propertyName)
        {
            FieldInfo field = typeof(SceneRuntime).GetField("<" + propertyName + ">k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);
            return field.GetValue(runtime);
        }

        private static void SetRuntimeModule(SceneRuntime runtime, string propertyName, object value)
        {
            FieldInfo field = typeof(SceneRuntime).GetField("<" + propertyName + ">k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);
            field.SetValue(runtime, value);
        }

        [Fact]
        public void Cli_CoversUsageLoadReadSaveRenderErrorAndPaddingBranches()
        {
            string dir = Path.Combine(Path.GetTempPath(), "alis_cli_cov_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                SceneDocument scene = new SceneDocument { Name = "CliCov", WorldSize = new Alis.Core.Aspect.Math.Vector.Vector2F(20f, 10f), Gravity = 0f };
                scene.Objects.Add(new SceneObject { Id = 1, Name = "Box", Position = new Alis.Core.Aspect.Math.Vector.Vector2F(10f, 5f), Size = new Alis.Core.Aspect.Math.Vector.Vector2F(4f, 4f) });
                string scenePath = Path.Combine(dir, "scene.json");
                File.WriteAllText(scenePath, SceneDocumentCodec.Serialize(scene), Encoding.UTF8);

                SceneDocument invalid = new SceneDocument { Name = "Bad", WorldSize = new Alis.Core.Aspect.Math.Vector.Vector2F(0f, 0f), Gravity = 0f };
                string invalidPath = Path.Combine(dir, "invalid.json");
                File.WriteAllText(invalidPath, SceneDocumentCodec.Serialize(invalid), Encoding.UTF8);

                StringWriter output = new StringWriter();
                StringWriter error = new StringWriter();
                Assert.Equal(2, EngineCli.Run(new[] { "run" }, output, error));
                Assert.Equal(2, EngineCli.Run(new[] { "render", scenePath }, output, error));
                Assert.Equal(2, EngineCli.Run(new[] { "run", scenePath, "--" }, output, error));
                Assert.Equal(2, EngineCli.Run(new[] { "render", scenePath, Path.Combine(dir, "x.bmp"), "--" }, output, error));
                Assert.Equal(1, EngineCli.Run(new[] { "export", Path.Combine(dir, "nope.json"), Path.Combine(dir, "x.json") }, output, error));
                Assert.Equal(1, EngineCli.Run(new[] { "run", invalidPath }, output, error));
                Assert.Equal(1, EngineCli.Run(new[] { "render", invalidPath, Path.Combine(dir, "bad.bmp") }, output, error));

                Assert.Equal(0, EngineCli.Run(new[] { "render", scenePath, Path.Combine(dir, "pad.bmp"), "--width", "3", "--height", "2" },
                    new StringWriter(), new StringWriter()));
                Assert.True(File.Exists(Path.Combine(dir, "pad.bmp")));

                string blockedSaveDir = Path.Combine(dir, "blocked-save");
                File.WriteAllText(blockedSaveDir, "file");
                StringWriter saveError = new StringWriter();
                Assert.Equal(1, EngineCli.Run(new[] { "run", scenePath, "--ticks", "1", "--save", "slot", "--save-dir", blockedSaveDir },
                    new StringWriter(), saveError));
                Assert.Contains("save failed", saveError.ToString());

                string unreadable = Path.Combine(dir, "unreadable.json");
                File.WriteAllText(unreadable, "{}");
                try
                {
                    File.SetUnixFileMode(unreadable, UnixFileMode.None);
                    StringWriter readError = new StringWriter();
                    int code = EngineCli.Run(new[] { "validate", unreadable }, new StringWriter(), readError);
                    if (code == 1)
                    {
                        Assert.Contains("Could not read scene file", readError.ToString());
                    }
                }
                finally
                {
                    try
                    {
                        File.SetUnixFileMode(unreadable, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                    }
                    catch
                    {
                    }
                }

                StringWriter exceptionError = new StringWriter();
                Assert.Equal(1, EngineCli.Run(new[] { "export", scenePath, dir }, new StringWriter(), exceptionError));
                Assert.Contains("error:", exceptionError.ToString());

                StringWriter stringError = new StringWriter();
                Assert.Equal(2, EngineCli.Run(new[] { "render", scenePath, Path.Combine(dir, "x.bmp"), "--width", "9999" },
                    new StringWriter(), stringError));
                Assert.Contains("dimensions", stringError.ToString());
            }
            finally
            {
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, true);
                }
            }
        }
    }
}
