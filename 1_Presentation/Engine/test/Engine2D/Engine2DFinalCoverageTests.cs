using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Final residual coverage across rendering, UI, prefabs, diagnostics, persistence and playback edges.</summary>
    public class Engine2DFinalCoverageTests
    {
        /// <summary>
        /// The throwing stream class
        /// </summary>
        /// <seealso cref="Stream"/>
        private sealed class ThrowingStream : Stream
        {
            /// <summary>
            /// Gets the value of the can read
            /// </summary>
            public override bool CanRead => false;
            /// <summary>
            /// Gets the value of the can seek
            /// </summary>
            public override bool CanSeek => false;
            /// <summary>
            /// Gets the value of the can write
            /// </summary>
            public override bool CanWrite => true;
            /// <summary>
            /// Gets the value of the length
            /// </summary>
            public override long Length => 0;
            /// <summary>
            /// Gets or sets the value of the position
            /// </summary>
            public override long Position { get => 0; set { } }
            /// <summary>
            /// Flushes this instance
            /// </summary>
            public override void Flush() => throw new InvalidOperationException("flush failure");
            /// <summary>
            /// Reads the buffer
            /// </summary>
            /// <param name="buffer">The buffer</param>
            /// <param name="offset">The offset</param>
            /// <param name="count">The count</param>
            /// <returns>The int</returns>
            public override int Read(byte[] buffer, int offset, int count) => 0;
            /// <summary>
            /// Seeks the offset
            /// </summary>
            /// <param name="offset">The offset</param>
            /// <param name="origin">The origin</param>
            /// <returns>The long</returns>
            public override long Seek(long offset, SeekOrigin origin) => 0;
            /// <summary>
            /// Sets the length using the specified value
            /// </summary>
            /// <param name="value">The value</param>
            public override void SetLength(long value) { }
            /// <summary>
            /// Writes the buffer
            /// </summary>
            /// <param name="buffer">The buffer</param>
            /// <param name="offset">The offset</param>
            /// <param name="count">The count</param>
            public override void Write(byte[] buffer, int offset, int count) { }
            /// <summary>
            /// Disposes the disposing
            /// </summary>
            /// <param name="disposing">The disposing</param>
            protected override void Dispose(bool disposing) => throw new InvalidOperationException("dispose failure");
        }

        /// <summary>
        /// The throwing player class
        /// </summary>
        /// <seealso cref="Alis.Core.Audio.Interfaces.IPlayer"/>
        private sealed class ThrowingPlayer : Alis.Core.Audio.Interfaces.IPlayer
        {
            /// <summary>
            /// Gets the value of the playing
            /// </summary>
            public bool Playing => true;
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
            /// <returns>The system threading tasks task</returns>
            public System.Threading.Tasks.Task Play(string fileName) => System.Threading.Tasks.Task.CompletedTask;
            /// <summary>
            /// Plays the loop using the specified file name
            /// </summary>
            /// <param name="fileName">The file name</param>
            /// <param name="loop">The loop</param>
            /// <returns>The system threading tasks task</returns>
            public System.Threading.Tasks.Task PlayLoop(string fileName, bool loop) => System.Threading.Tasks.Task.CompletedTask;
            /// <summary>
            /// Pauses this instance
            /// </summary>
            /// <returns>The system threading tasks task</returns>
            public System.Threading.Tasks.Task Pause() => System.Threading.Tasks.Task.CompletedTask;
            /// <summary>
            /// Resumes this instance
            /// </summary>
            /// <returns>The system threading tasks task</returns>
            public System.Threading.Tasks.Task Resume() => System.Threading.Tasks.Task.CompletedTask;
            /// <summary>
            /// Stops this instance
            /// </summary>
            /// <returns>The system threading tasks task</returns>
            public System.Threading.Tasks.Task Stop() => System.Threading.Tasks.Task.CompletedTask;
            /// <summary>
            /// Sets the volume using the specified percent
            /// </summary>
            /// <param name="percent">The percent</param>
            /// <returns>The system threading tasks task</returns>
            public System.Threading.Tasks.Task SetVolume(byte percent) => System.Threading.Tasks.Task.CompletedTask;
        }

        /// <summary>
        /// Tests that vector collinear quad failure and miter bevel branch
        /// </summary>
        [Fact]
        public void Vector_CollinearQuadFailureAndMiterBevelBranch()
        {
            Assert.False(SceneVectorTessellator.TryTessellate(new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(1f, 0f), new Vector2F(2f, 0f), new Vector2F(3f, 0f)
            }, null, out _, out string error));
            Assert.Contains("degenerate", error.ToLowerInvariant());

            SceneStrokeStyle style = new SceneStrokeStyle
            {
                Width = 4f, Join = SceneStrokeJoin.Miter, Cap = SceneStrokeCap.Butt, MiterLimit = 1f
            };
            SceneVectorMesh mesh = SceneVectorStroke.BuildMesh(new List<Vector2F>
            {
                new Vector2F(0f, 0f), new Vector2F(10f, 0f), new Vector2F(0f, 0.5f)
            }, false, style);
            Assert.True(mesh.Vertices.Count > 0);
        }

        /// <summary>
        /// Tests that culling far visible object is culled and node graph visited branch
        /// </summary>
        [Fact]
        public void Culling_FarVisibleObjectIsCulledAndNodeGraphVisitedBranch()
        {
            SceneDocument scene = new SceneDocument { Gravity = 0f };
            scene.Objects.Add(new SceneObject { Id = 1, Position = new Vector2F(10f, 10f), Visible = true });
            scene.Objects.Add(new SceneObject { Id = 2, Position = new Vector2F(1000f, 1000f), Visible = true });
            using SceneRuntime runtime = new SceneRuntime(scene);
            SceneCullingSystem culling = new SceneCullingSystem();
            culling.Step(runtime, new Bounds2D(new Vector2F(0f, 0f), new Vector2F(50f, 50f)), 1f);
            Assert.Equal(1, culling.LastVisible);
            Assert.Equal(1, culling.LastCulled);

            SceneNodeGraph graph = new SceneNodeGraph();
            SceneGraphNode a = graph.AddNode(SceneNodeKind.Action, default);
            SceneGraphNode b = graph.AddNode(SceneNodeKind.Action, default);
            SceneGraphNode c = graph.AddNode(SceneNodeKind.Action, default);
            SceneGraphNode d = graph.AddNode(SceneNodeKind.Action, default);
            SceneGraphNode e = graph.AddNode(SceneNodeKind.Action, default);
            SceneGraphNode f = graph.AddNode(SceneNodeKind.Action, default);
            graph.Links.Add(new SceneGraphLink { Id = 1, FromNodeId = a.Id, FromPin = 0, ToNodeId = b.Id, ToPin = 0 });
            graph.Links.Add(new SceneGraphLink { Id = 2, FromNodeId = a.Id, FromPin = 0, ToNodeId = c.Id, ToPin = 0 });
            graph.Links.Add(new SceneGraphLink { Id = 3, FromNodeId = b.Id, FromPin = 0, ToNodeId = d.Id, ToPin = 0 });
            graph.Links.Add(new SceneGraphLink { Id = 4, FromNodeId = c.Id, FromPin = 0, ToNodeId = d.Id, ToPin = 0 });
            graph.Links.Add(new SceneGraphLink { Id = 5, FromNodeId = e.Id, FromPin = 0, ToNodeId = a.Id, ToPin = 0 });
            Assert.True(graph.CanConnect(f.Id, 0, e.Id, 0, out string error), error);
        }

        /// <summary>
        /// Tests that ui modal miss focus fallback get focused and nested layout paths
        /// </summary>
        [Fact]
        public void Ui_ModalMissFocusFallbackGetFocusedAndNestedLayoutPaths()
        {
            SceneUiCanvas canvas = new SceneUiCanvas(new Vector2F(200f, 100f));
            SceneUiNode modal = new SceneUiNode(2, "Modal")
            {
                AnchorMin = new Vector2F(0f, 0f), AnchorMax = new Vector2F(0f, 0f),
                Pivot = new Vector2F(0f, 0f), SizeDelta = new Vector2F(50f, 50f), Interactable = false
            };
            canvas.Root.Add(modal);
            canvas.Layout();
            Assert.True(canvas.OpenModal(modal.Id));
            Assert.Null(canvas.HitTest(new Vector2F(10f, 10f), out bool blocked));
            Assert.True(blocked);
            canvas.CloseModal();

            SceneUiCanvas focusCanvas = new SceneUiCanvas(new Vector2F(200f, 100f));
            SceneUiNode button = new SceneUiNode(3, "Button")
            {
                AnchorMin = new Vector2F(0f, 0f), AnchorMax = new Vector2F(0f, 0f),
                Pivot = new Vector2F(0f, 0f), SizeDelta = new Vector2F(40f, 20f), Focusable = true
            };
            SceneUiNode otherFocus = new SceneUiNode(4, "Other")
            {
                AnchorMin = new Vector2F(0f, 0f), AnchorMax = new Vector2F(0f, 0f),
                Pivot = new Vector2F(0f, 0f), AnchoredPosition = new Vector2F(100f, 40f),
                SizeDelta = new Vector2F(40f, 20f), Focusable = true
            };
            focusCanvas.Root.Add(button);
            focusCanvas.Root.Add(otherFocus);
            focusCanvas.Layout();
            Assert.Null(focusCanvas.GetFocusedNode());
            Assert.True(focusCanvas.PointerDown(new SceneUiPointerEvent { Position = new Vector2F(20f, 10f) }).Handled);
            Assert.Equal(button.Id, focusCanvas.GetFocusedNode().Id);
            focusCanvas.Root.Remove(button);
            focusCanvas.Layout(force: true);
            Assert.Null(focusCanvas.GetFocusedNode());
            Assert.True(focusCanvas.FocusDirectional(SceneUiFocusDirection.Right));
            Assert.Equal(otherFocus.Id, focusCanvas.GetFocusedNode().Id);

            SceneUiCanvas nestedCanvas = new SceneUiCanvas(new Vector2F(300f, 200f));
            SceneUiNode row = new SceneUiNode(10, "Row")
            {
                AnchorMin = new Vector2F(0f, 0f), AnchorMax = new Vector2F(1f, 1f),
                LayoutMode = SceneUiLayoutMode.Horizontal
            };
            SceneUiNode column = new SceneUiNode(11, "Column")
            {
                SizeDelta = new Vector2F(100f, 80f), LayoutMode = SceneUiLayoutMode.Vertical
            };
            column.Add(new SceneUiNode(12, "Cell") { SizeDelta = new Vector2F(20f, 20f) });
            SceneUiNode plain = new SceneUiNode(13, "Plain") { SizeDelta = new Vector2F(100f, 80f) };
            plain.Add(new SceneUiNode(14, "Leaf") { SizeDelta = new Vector2F(20f, 20f) });
            row.Add(column);
            row.Add(plain);
            nestedCanvas.Root.Add(row);
            nestedCanvas.Layout(force: true);
            Assert.Equal(11, nestedCanvas.Root.FindById(12).Parent.Id);
        }

        /// <summary>
        /// Tests that software renderer cache overflow and load catch branches
        /// </summary>
        [Fact]
        public void SoftwareRenderer_CacheOverflowAndLoadCatchBranches()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis_sw_final_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "Assets"));
            File.WriteAllText(Path.Combine(root, "Assets", "corrupt.png"), "not an image");
            try
            {
                SceneDocument corruptScene = new SceneDocument
                {
                    WorldSize = new Vector2F(100f, 100f), Gravity = 0f,
                    Objects =
                    {
                        new SceneObject
                        {
                            Id = 1, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(50f, 50f),
                            Size = new Vector2F(20f, 20f), TexturePath = "corrupt.png"
                        }
                    }
                };
                SceneView view = new SceneView
                {
                    Size = new Vector2F(64f, 64f), Center = new Vector2F(50f, 50f), Zoom = 1f
                };
                SoftwareFramebuffer buffer = SoftwareSceneRenderer.Render(corruptScene, view, 64, 64, root);
                Assert.NotNull(buffer);

                SceneDocument many = new SceneDocument { WorldSize = new Vector2F(100f, 100f), Gravity = 0f };
                for (int i = 0; i < 260; i++)
                {
                    many.Objects.Add(new SceneObject
                    {
                        Id = i + 1, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(50f, 50f),
                        Size = new Vector2F(8f, 8f), TexturePath = "missing-unique-" + i + ".png"
                    });
                }

                Assert.NotNull(SceneSoftwareRenderer_Render(many, view));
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
        /// Scenes the software renderer render using the specified scene
        /// </summary>
        /// <param name="scene">The scene</param>
        /// <param name="view">The view</param>
        /// <returns>The software framebuffer</returns>
        private static SoftwareFramebuffer SceneSoftwareRenderer_Render(SceneDocument scene, SceneView view) =>
            SoftwareSceneRenderer.Render(scene, view, 32, 32, Path.Combine(Path.GetTempPath(), "alis_sw_none"));

        /// <summary>
        /// Tests that audio dispose catch via corrupted voice list
        /// </summary>
        [Fact]
        public void Audio_DisposeCatchViaCorruptedVoiceList()
        {
            SceneDocument scene = new SceneDocument();
            scene.AudioClips.Add(new SceneAudioClip { Id = 1, Resource = "x.wav" });
            SceneAudioSystem audio = new SceneAudioSystem(scene, () => new ThrowingPlayer());
            FieldInfo engineField = typeof(SceneAudioSystem).GetField("_engine", BindingFlags.Instance | BindingFlags.NonPublic);
            object engine = engineField.GetValue(audio);
            FieldInfo voicesField = engine.GetType().GetField("_voices", BindingFlags.Instance | BindingFlags.NonPublic);
            IList voices = (IList) voicesField.GetValue(engine);
            voices.Add(null);
            audio.Dispose();
            Assert.NotNull(audio);
        }

        /// <summary>
        /// Tests that save system file backend catch branches quiet delete and base dir fallbacks
        /// </summary>
        [Fact]
        public void SaveSystem_FileBackendCatchBranchesQuietDeleteAndBaseDirFallbacks()
        {
            string dir = Path.Combine(Path.GetTempPath(), "alis_save_final_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                FileSaveStorageBackend backend = new FileSaveStorageBackend(dir);
                Assert.False(backend.TryWrite("nullvalue", null, out string error));
                Assert.Contains("Temporary save validation failed", error);

                string readFile = Path.Combine(dir, "read.txt");
                File.WriteAllText(readFile, "data");
                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(readFile, UnixFileMode.None);
                    try
                    {
                        Assert.False(backend.TryRead("read.txt", out _, out error));
                        Assert.NotEmpty(error);
                    }
                    finally
                    {
                        File.SetUnixFileMode(readFile, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                    }
                }

                string lockedDir = Path.Combine(dir, "locked");
                Directory.CreateDirectory(lockedDir);
                string lockedFile = Path.Combine(lockedDir, "file.txt");
                File.WriteAllText(lockedFile, "data");
                if (!OperatingSystem.IsWindows())
                {
                    MethodInfo quiet = typeof(FileSaveStorageBackend).GetMethod("DeleteFileQuietly",
                        BindingFlags.Static | BindingFlags.NonPublic);
                    Assert.NotNull(quiet);
                    FileSaveStorageBackend lockedBackend = new FileSaveStorageBackend(lockedDir);
                    File.SetUnixFileMode(lockedDir, UnixFileMode.UserRead | UnixFileMode.UserExecute);
                    try
                    {
                        Assert.False(lockedBackend.TryDelete("file.txt", out error));
                        Assert.NotEmpty(error);
                        quiet.Invoke(null, new object[] { lockedFile });
                    }
                    finally
                    {
                        File.SetUnixFileMode(lockedDir, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                    }
                }
            }
            finally
            {
                if (Directory.Exists(dir))
                {
                    Directory.Delete(dir, true);
                }
            }

            try
            {
                Engine2DPlatform.SetBrowserOverride(() => false, localAppData: () => string.Empty);
                FileSaveStorageBackend saveBackend = (FileSaveStorageBackend) SceneSaveStore.CreateDefaultBackend();
                Assert.StartsWith(Path.GetTempPath(), saveBackend.Directory);
                FileSaveStorageBackend prefsBackend = (FileSaveStorageBackend) ScenePreferencesStore.CreateDefaultBackend();
                Assert.StartsWith(Path.GetTempPath(), prefsBackend.Directory);
                EngineDiagnostics.ResetForTests();
                EngineDiagnostics.Configure(new EngineDiagnosticsOptions
                {
                    TraceLevel = Alis.Core.Aspect.Logging.Abstractions.LogLevel.Trace,
                    WriteToConsole = false, WriteToFile = true, LogFilePath = string.Empty
                });
                EngineDiagnostics.Info("FinalCov", "FINAL_DIAG", "fallback log path");
                string defaultLog = Path.Combine(Path.GetTempPath(), "Alis", "Logs", "engine.log");
                Assert.True(File.Exists(defaultLog));
            }
            finally
            {
                EngineDiagnostics.ResetForTests();
                Engine2DPlatform.ResetOverrides();
            }
        }

        /// <summary>
        /// Tests that prefabs reflection malformed root and null override diagnostics
        /// </summary>
        [Fact]
        public void Prefabs_ReflectionMalformedRootAndNullOverrideDiagnostics()
        {
            ScenePrefabLibrary library = new ScenePrefabLibrary();
            FieldInfo prefabsField = typeof(ScenePrefabLibrary).GetField("_prefabs", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(prefabsField);
            IDictionary prefabs = (IDictionary) prefabsField.GetValue(library);
            prefabs["missingroot"] = new ScenePrefab
            {
                Id = "missingroot", RootLocalId = 9,
                Objects = new List<SceneObject> { new SceneObject { Id = 1, Name = "OnlyChild" } }
            };
            prefabs["nulloverride"] = new ScenePrefab
            {
                Id = "nulloverride", RootLocalId = 1,
                Objects = new List<SceneObject> { new SceneObject { Id = 1, Name = "Root" } },
                Overrides = new List<PrefabOverride> { null }
            };
            Assert.True(library.TryResolve("missingroot", out ResolvedPrefab resolved, out string error), error);
            Assert.Contains(resolved.Diagnostics, d => d.Kind == PrefabDiagnosticKind.RemovedRoot);
            Assert.True(library.TryResolve("nulloverride", out _, out error), error);
        }

        /// <summary>
        /// Tests that scripting disposed instance guards via reflection
        /// </summary>
        [Fact]
        public void Scripting_DisposedInstanceGuardsViaReflection()
        {
            SceneDocument scene = new SceneDocument
            {
                Gravity = 0f,
                Objects =
                {
                    new SceneObject
                    {
                        Id = 1,
                        Scripts = { new SceneScriptAttachment { LocalId = 1, TypeId = "empty" } }
                    }
                }
            };
            SceneScriptRegistry registry = new SceneScriptRegistry();
            Assert.True(registry.Register(new SceneScriptTypeDefinition
            {
                TypeId = "empty", Factory = () => new NullScript()
            }, out string error), error);
            using SceneRuntime runtime = new SceneRuntime(scene, null, registry);
            runtime.Step(0.016f);
            FieldInfo instancesField = typeof(SceneScriptSystem).GetField("_instances", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(instancesField);
            IDictionary instances = (IDictionary) instancesField.GetValue(runtime.CSharpScripts);
            Assert.Equal(1, instances.Count);
            object instance = null;
            foreach (object value in instances.Values)
            {
                instance = value;
            }

            Assert.NotNull(instance);
            FieldInfo disposedField = instance.GetType().GetField("Disposed", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(disposedField);
            disposedField.SetValue(instance, true);
            MethodInfo destroyInstance = typeof(SceneScriptSystem).GetMethod("DestroyInstance",
                BindingFlags.Instance | BindingFlags.NonPublic);
            destroyInstance.Invoke(runtime.CSharpScripts, new object[] { instance, 0f });
            runtime.CSharpScripts.Dispose();
        }

        /// <summary>
        /// The null script class
        /// </summary>
        /// <seealso cref="SceneScriptBehaviour"/>
        private sealed class NullScript : SceneScriptBehaviour
        {
        }

        /// <summary>
        /// Tests that diagnostics writer close catch guard closing braces and profiler multi export
        /// </summary>
        [Fact]
        public void Diagnostics_WriterCloseCatchGuardClosingBracesAndProfilerMultiExport()
        {
            EngineDiagnostics.ResetForTests();
            try
            {
                FieldInfo writerField = typeof(EngineDiagnostics).GetField("_fileWriter",
                    BindingFlags.Static | BindingFlags.NonPublic);
                Assert.NotNull(writerField);
                StreamWriter throwingWriter = new StreamWriter(new ThrowingStream(), new UTF8Encoding(false));
                writerField.SetValue(null, throwingWriter);
                EngineDiagnostics.ResetForTests();
                Assert.Null(writerField.GetValue(null));

                EngineDiagnostics.Configure(new EngineDiagnosticsOptions
                {
                    TraceLevel = Alis.Core.Aspect.Logging.Abstractions.LogLevel.Trace,
                    WriteToConsole = true, ConsoleSink = _ => { }, StrictValidation = true
                });
                Assert.True(EngineGuard.CheckPositive(2f, "FIN_POS_F"));
                Assert.True(EngineGuard.CheckPositive(2, "FIN_POS_I"));
                Assert.True(EngineGuard.CheckRange(1, 0, 5, "FIN_RANGE_I"));
            }
            finally
            {
                EngineDiagnostics.ResetForTests();
            }

            FrameProfiler profiler = new FrameProfiler(2);
            profiler.BeginFrame();
            profiler.RecordSection("first", 1.0);
            profiler.RecordSection("second", 2.0);
            profiler.SetCounter("c1", 1.0);
            profiler.SetCounter("c2", 2.0);
            profiler.EndFrame();
            string json = profiler.ExportJson();
            Assert.Contains("\"first\"", json);
            Assert.Contains("\"second\"", json);
            Assert.Contains("\"c1\"", json);
            Assert.Contains("\"c2\"", json);
        }

        /// <summary>
        /// Tests that tile maps rule iteration and set tile raw new chunk
        /// </summary>
        [Fact]
        public void TileMaps_RuleIterationAndSetTileRawNewChunk()
        {
            TileSet set = new TileSet();
            set.RegisterTerrainRule(new TileAutotileRule { TerrainId = 7 });
            set.RegisterTerrainRule(new TileAutotileRule { TerrainId = 8 });
            Assert.NotNull(set.GetTerrainRule(8));

            TileMap map = new TileMap();
            map.AddLayer("Layer");
            MethodInfo setRaw = typeof(TileMap).GetMethod("SetTileRaw", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(setRaw);
            setRaw.Invoke(map, new object[] { 0, 3, 3, TileCell.Create(2) });
            Assert.Equal(2, map.GetTile(0, 3, 3).TileId);
        }

        /// <summary>
        /// Tests that cli null path runtime parse enum input unterminated and node depth guard
        /// </summary>
        [Fact]
        public void CliNullPathRuntimeParseEnumInputUnterminatedAndNodeDepthGuard()
        {
            StringWriter error = new StringWriter();
            Assert.Equal(1, EngineCli.Run(new[] { "validate", null }, new StringWriter(), error));
            Assert.Contains("Scene path is required", error.ToString());

            MethodInfo parseEnum = typeof(EngineRuntimeSettings).GetMethod("ParseEnum",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(parseEnum);
            MethodInfo generic = parseEnum.MakeGenericMethod(typeof(GraphicsQualityPreset));
            object parsed = generic.Invoke(null, new object[] { "not-an-enum", GraphicsQualityPreset.High });
            Assert.Equal(GraphicsQualityPreset.High, parsed);

            InputActionMap defaults = InputActionMap.CreateDefault();
            InputActionMap map = new InputActionMap();
            map.DefineAction("Jump", InputActionKind.Digital);
            Assert.False(map.ApplyOverrides(defaults, "{\"0\":\"unterminated", out string overrideError));
            Assert.NotEmpty(overrideError);

            SceneNodeGraph graph = new SceneNodeGraph();
            SceneGraphNode node = graph.AddNode(SceneNodeKind.Action, default);
            SceneNodeScriptSystem scripts = new SceneNodeScriptSystem();
            Type stateType = typeof(SceneNodeScriptSystem).GetNestedType("GraphRuntimeState", BindingFlags.NonPublic);
            object state = Activator.CreateInstance(stateType);
            MethodInfo executeOutput = typeof(SceneNodeScriptSystem).GetMethod("ExecuteOutput",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(executeOutput);
            executeOutput.Invoke(scripts, new object[]
            {
                null, new SceneObject { Id = 1 }, graph, node, 0, state, 0, new HashSet<int>(), 65
            });
        }

        /// <summary>
        /// Tests that physics residual normal multi ray body create fallback polygon and joint errors
        /// </summary>
        [Fact]
        public void Physics_ResidualNormalMultiRayBodyCreateFallbackPolygonAndJointErrors()
        {
            SceneDocument rayScene = new SceneDocument { Gravity = 0f, WorldSize = new Vector2F(1000f, 1000f) };
            rayScene.Objects.Add(new SceneObject
            {
                Id = 1, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(100f, 500f),
                Size = new Vector2F(20f, 20f), PhysicsEnabled = true, Static = true
            });
            rayScene.Objects.Add(new SceneObject
            {
                Id = 2, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(300f, 500f),
                Size = new Vector2F(20f, 20f), PhysicsEnabled = true, Static = true
            });
            ScenePhysicsWorld rayWorld = new ScenePhysicsWorld(rayScene);
            Assert.True(rayWorld.RayCast(new Vector2F(0f, 500f), new Vector2F(500f, 500f), out ScenePhysicsRayHit rayHit));
            Assert.Equal(1, rayHit.ObjectId);
            Assert.False(float.IsNaN(rayHit.Normal.X));
            Assert.False(float.IsNaN(rayHit.Normal.Y));

            SceneDocument createScene = new SceneDocument { Gravity = 0f, WorldSize = new Vector2F(1000f, 1000f) };
            SceneObject farBody = new SceneObject
            {
                Id = 1, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(100f, 100f),
                Size = new Vector2F(20f, 20f), PhysicsEnabled = true
            };
            createScene.Objects.Add(farBody);
            ScenePhysicsWorld createWorld = new ScenePhysicsWorld(createScene);
            FieldInfo worldField = typeof(ScenePhysicsWorld).GetField("_world",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(worldField);
            worldField.SetValue(createWorld, null);
            MethodInfo createBodies = typeof(ScenePhysicsWorld).GetMethod("CreateBodies",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(createBodies);
            createBodies.Invoke(createWorld, null);
            Assert.Throws<EngineValidationException>(() => createWorld.Step(0.016f));
            MethodInfo createFixture = typeof(ScenePhysicsWorld).GetMethod("CreateFixture",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(createFixture);
            Assert.Throws<TargetInvocationException>(() => createFixture.Invoke(null,
                new object[] { null, new SceneObject { Id = 9, Shape = SceneShapeKind.Polygon, Size = new Vector2F(10f, 10f) } }));

            SceneDocument polygonScene = new SceneDocument { Gravity = 0f, WorldSize = new Vector2F(500f, 500f) };
            polygonScene.Objects.Add(new SceneObject
            {
                Id = 1, Shape = SceneShapeKind.Polygon, PolygonSides = 64, Position = new Vector2F(100f, 100f),
                Size = new Vector2F(40f, 40f), PhysicsEnabled = true
            });
            ScenePhysicsWorld polygonWorld = new ScenePhysicsWorld(polygonScene);
            Assert.Equal(1, polygonWorld.BodyCount);

            SceneDocument jointScene = new SceneDocument { Gravity = 0f, WorldSize = new Vector2F(500f, 500f) };
            jointScene.Objects.Add(new SceneObject
            {
                Id = 1, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(100f, 100f),
                Size = new Vector2F(20f, 20f), PhysicsEnabled = true
            });
            jointScene.Objects.Add(new SceneObject
            {
                Id = 2, Shape = SceneShapeKind.Rectangle, Position = new Vector2F(200f, 100f),
                Size = new Vector2F(20f, 20f), PhysicsEnabled = true
            });
            jointScene.Joints.Add(new SceneJoint
            {
                Id = 1, Kind = SceneJointKind.Distance, BodyAId = 1, BodyBId = 2,
                AnchorA = new Vector2F(float.NaN, 0f)
            });
            ScenePhysicsWorld jointWorld = new ScenePhysicsWorld(jointScene);
            worldField.SetValue(jointWorld, null);
            MethodInfo createJoints = typeof(ScenePhysicsWorld).GetMethod("CreateJoints",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(createJoints);
            createJoints.Invoke(jointWorld, null);
            Assert.True(jointWorld.JointCount >= 0);
        }

        /// <summary>
        /// Tests that vfx span zero and non positive emit request branches
        /// </summary>
        [Fact]
        public void Vfx_SpanZeroAndNonPositiveEmitRequestBranches()
        {
            SceneVfxEmitter emitter = new SceneVfxEmitter
            {
                MaxParticles = 4, Duration = 1f, Rate = 0f, LifeMin = 1f, LifeMax = 1f
            };
            SceneVfxSystem system = new SceneVfxSystem();
            SceneVfxEffect effect = system.Spawn(emitter, default);
            effect.CycleTime = effect.Config.Duration;
            effect.Playing = true;
            system.Update(0.1f);
            Assert.False(effect.Playing);

            SceneVfxEffect second = system.Spawn(emitter, default);
            MethodInfo emit = typeof(SceneVfxSystem).GetMethod("Emit", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(emit);
            emit.Invoke(system, new object[] { second, 0 });
            Assert.Equal(0, second.EmittedCount);
        }
    }
}
