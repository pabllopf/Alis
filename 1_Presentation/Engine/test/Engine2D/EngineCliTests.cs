using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for the headless CLI, scene validation, export, simulation, rendering and profiler.</summary>
    public class EngineCliTests
    {
        /// <summary>
        /// Creates the scene
        /// </summary>
        /// <returns>The scene</returns>
        private static SceneDocument CreateScene()
        {
            SceneDocument scene = new SceneDocument
            {
                Name = "CLI Scene",
                WorldSize = new Vector2F(100f, 100f),
                Gravity = 0f,
                NextId = 2
            };
            SceneObject player = new SceneObject
            {
                Id = 1,
                Name = "Player",
                Shape = SceneShapeKind.Rectangle,
                Position = new Vector2F(10f, 10f),
                Size = new Vector2F(20f, 20f),
                Color = new Vector4F(1f, 0f, 0f, 1f)
            };
            player.Behaviors.Add(new SceneBehavior { Kind = SceneBehaviorKind.PlayerController, Speed = 100f });
            scene.Objects.Add(player);
            return scene;
        }

        /// <summary>
        /// Writes the scene using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="scene">The scene</param>
        /// <param name="name">The name</param>
        /// <returns>The path</returns>
        private static string WriteScene(string directory, SceneDocument scene, string name = "scene.json")
        {
            string path = Path.Combine(directory, name);
            File.WriteAllText(path, SceneDocumentCodec.Serialize(scene), Encoding.UTF8);
            return path;
        }

        /// <summary>
        /// Runs the args
        /// </summary>
        /// <param name="args">The args</param>
        /// <returns>The int code string out string err</returns>
        private static (int Code, string Out, string Err) Run(params string[] args)
        {
            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();
            int code = EngineCli.Run(args, output, error);
            return (code, output.ToString(), error.ToString());
        }

        /// <summary>
        /// Tests that commands help version info and usage errors
        /// </summary>
        [Fact]
        public void Commands_HelpVersionInfoAndUsageErrors()
        {
            (int code, string output, _) = Run("help");
            Assert.Equal(0, code);
            Assert.Contains("validate", output);
            Assert.Contains("render", output);
            (code, output, _) = Run("version");
            Assert.Equal(0, code);
            Assert.Contains(EngineCli.Version, output);
            (code, output, _) = Run("info");
            Assert.Equal(0, code);
            Assert.Contains("tier: Software2D", output);
            Assert.Contains("64-bit", output);
            (code, _, string error) = Run("unknown");
            Assert.Equal(2, code);
            Assert.Contains("Unknown command", error);
            (code, _, _) = Run();
            Assert.Equal(2, code);
            (code, _, error) = Run("validate");
            Assert.Equal(2, code);
            Assert.Contains("usage", error);
            (code, _, error) = Run("run", "x.json", "--ticks");
            Assert.Equal(2, code);
            Assert.Contains("requires a value", error);
            (code, _, _) = Run("run", "x.json", "--ticks", "1", "extra");
            Assert.Equal(2, code);
            (code, _, _) = Run("run", "missing.json", "--ticks", "1");
            Assert.Equal(1, code);
            (code, _, _) = Run("run", "scene.json", "--ticks", "1", "--dt", "0");
            Assert.Equal(2, code);
        }

        /// <summary>
        /// Tests that validate and export report errors and write canonical scene
        /// </summary>
        [Fact]
        public void ValidateAndExport_ReportErrorsAndWriteCanonicalScene()
        {
            string dir = Path.Combine(Path.GetTempPath(), "alis_cli_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string validPath = WriteScene(dir, CreateScene());
                (int code, string output, _) = Run("validate", validPath);
                Assert.Equal(0, code);
                Assert.Contains("valid: true", output);

                // Dangling references and duplicate ids are reported as errors.
                SceneDocument broken = CreateScene();
                SceneObject clone = broken.Objects[0].Clone();
                broken.Objects.Add(clone); // duplicate id 1
                broken.Joints.Add(new SceneJoint { Id = 1, BodyAId = 1, BodyBId = 99 });
                broken.Camera.FollowObjectId = 42;
                broken.Objects[0].AnimationClipId = 7;
                broken.Objects[0].NodeGraph = new SceneNodeGraph();
                broken.Objects[0].NodeGraph.Nodes.Add(new SceneGraphNode { Id = 1, Kind = SceneNodeKind.Action });
                broken.Objects[0].NodeGraph.Links.Add(new SceneGraphLink
                {
                    Id = 1, FromNodeId = 1, FromPin = 0, ToNodeId = 99, ToPin = 0
                });
                string brokenPath = WriteScene(dir, broken, "broken.json");
                (code, output, _) = Run("validate", brokenPath);
                Assert.Equal(1, code);
                Assert.Contains("Duplicate object id", output);
                Assert.Contains("missing body", output);
                Assert.Contains("Camera follows missing object", output);
                Assert.Contains("missing animation clip", output);
                Assert.Contains("node graph invalid", output);
                Assert.Contains("valid: false", output);

                string badJson = Path.Combine(dir, "bad.json");
                File.WriteAllText(badJson, "{ nope");
                (code, _, string error) = Run("validate", badJson);
                Assert.Equal(1, code);
                Assert.Contains("Could not parse", error);

                // Export only succeeds for valid scenes and round-trips semantically.
                (code, _, _) = Run("export", brokenPath, Path.Combine(dir, "out.json"));
                Assert.Equal(1, code);
                string outPath = Path.Combine(dir, "out.json");
                (code, output, _) = Run("export", validPath, outPath);
                Assert.Equal(0, code);
                Assert.Contains("exported:", output);
                Assert.True(File.Exists(outPath));
                Assert.True(SceneDocumentCodec.TryDeserialize(File.ReadAllText(outPath), out SceneDocument exported));
                Assert.Equal("CLI Scene", exported.Name);
                Assert.Equal("Player", exported.FindObject(1).Name);

                (code, _, _) = Run("validate", Path.Combine(dir, "nope.json"));
                Assert.Equal(1, code);
                (code, _, _) = Run("validate");
                Assert.Equal(2, code);
                (code, _, _) = Run("export", validPath);
                Assert.Equal(2, code);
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
        /// Tests that run headless advances simulation and saves without window
        /// </summary>
        [Fact]
        public void RunHeadless_AdvancesSimulationAndSavesWithoutWindow()
        {
            string dir = Path.Combine(Path.GetTempPath(), "alis_cli_run_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string scenePath = WriteScene(dir, CreateScene());
                string saveDir = Path.Combine(dir, "saves");
                (int code, string output, string error) = Run("run", scenePath, "--ticks", "20", "--dt", "0.016",
                    "--save", "slot1", "--save-dir", saveDir);
                Assert.Equal(0, code);
                Assert.Contains("ticks=20", output);
                Assert.Contains("script_errors=0", output);
                Assert.Contains("saved: slot1", output);
                Assert.Equal(string.Empty, error);

                SceneSaveStore store = new SceneSaveStore(new FileSaveStorageBackend(saveDir));
                Assert.True(store.TryLoad("slot1", out SceneSaveDocument saved, out SceneSaveStoreResult result),
                    result.Message);
                Assert.Equal("slot1", saved.Slot);
                Assert.Equal(0.32f, saved.PlaytimeSeconds, 2);
                Assert.Contains("Player", saved.SceneJson);

                // Invalid scene blocks run before runtime creation.
                SceneDocument bad = CreateScene();
                bad.WorldSize = new Vector2F(0f, 100f);
                string badPath = WriteScene(dir, bad, "bad.json");
                (code, _, error) = Run("run", badPath, "--ticks", "1");
                Assert.Equal(1, code);
                Assert.Contains("validation failed", error);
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
        /// Tests that render headless writes bmp without graphics context
        /// </summary>
        [Fact]
        public void RenderHeadless_WritesBmpWithoutGraphicsContext()
        {
            string dir = Path.Combine(Path.GetTempPath(), "alis_cli_render_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string scenePath = WriteScene(dir, CreateScene());
                string bmpPath = Path.Combine(dir, "frame.bmp");
                (int code, string output, string error) = Run("render", scenePath, bmpPath, "--width", "160",
                    "--height", "90", "--zoom", "0.8");
                Assert.Equal(0, code);
                Assert.Contains("rendered:", output);
                Assert.Contains("size=160x90", output);
                Assert.Equal(string.Empty, error);
                byte[] bytes = File.ReadAllBytes(bmpPath);
                Assert.True(bytes.Length > 54);
                Assert.Equal((byte)'B', bytes[0]);
                Assert.Equal((byte)'M', bytes[1]);
                Assert.Equal(160, BitConverter.ToInt32(bytes, 18));
                Assert.Equal(90, BitConverter.ToInt32(bytes, 22));
                int expectedSize = 54 + ((160 * 3 + 3) & ~3) * 90;
                Assert.Equal(expectedSize, bytes.Length);

                (code, _, error) = Run("render", scenePath, Path.Combine(dir, "bad.bmp"), "--width", "0");
                Assert.Equal(2, code);
                Assert.Contains("dimensions", error);
                (code, _, _) = Run("render", scenePath, Path.Combine(dir, "bad2.bmp"), "--height", "0");
                Assert.Equal(2, code);
                (code, _, _) = Run("render", "missing.json", Path.Combine(dir, "x.bmp"));
                Assert.Equal(1, code);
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
        /// Tests that frame profiler sections percentiles ring and json
        /// </summary>
        [Fact]
        public void FrameProfiler_SectionsPercentilesRingAndJson()
        {
            FrameProfiler profiler = new FrameProfiler(3);
            for (int i = 1; i <= 5; i++)
            {
                profiler.BeginFrame();
                profiler.RecordSection("render", i * 2.0);
                profiler.RecordSection("render", 1.0);
                profiler.SetCounter("draws", i);
                FrameProfileSample sample = profiler.EndFrame();
                Assert.Equal(i, sample.Frame);
            }

            Assert.Equal(3, profiler.SampleCount);
            FrameProfileSnapshot snapshot = profiler.GetSnapshot();
            Assert.Equal(3, snapshot.FrameCount);
            Assert.Equal(3, snapshot.Total.Count);
            Assert.True(snapshot.Total.Average >= 0.0);
            float sectionCount = snapshot.Sections["render"].Count;
            Assert.Equal(3, sectionCount);
            FramePercentiles render = snapshot.Sections["render"];
            // Retained frames had render sections 7, 9, 11 ms.
            Assert.Equal(9.0, render.Average, 3);
            Assert.Equal(9.0, render.P50, 3);
            Assert.Equal(11.0, render.P95, 3);
            Assert.Equal(11.0, render.P99, 3);
            Assert.Equal(11.0, render.Max, 3);
            Assert.Equal(5.0, snapshot.Counters["draws"], 3);

            using JsonDocument json = JsonDocument.Parse(profiler.ExportJson());
            Assert.Equal(3, json.RootElement.GetProperty("frames").GetInt32());
            Assert.Equal(9.0, json.RootElement.GetProperty("sections").GetProperty("render").GetProperty("avg").GetDouble(), 3);
            Assert.Equal(5.0, json.RootElement.GetProperty("counters").GetProperty("draws").GetDouble(), 3);

            // Live sections are measured and nested/left-open sections close on frame end.
            profiler.Reset();
            profiler.BeginFrame();
            profiler.BeginSection("update");
            profiler.BeginSection("physics");
            profiler.EndSection();
            profiler.EndFrame();
            FrameProfileSnapshot live = profiler.GetSnapshot();
            Assert.True(live.Sections.ContainsKey("update"));
            Assert.True(live.Sections.ContainsKey("physics"));
            Assert.True(live.Sections["update"].Average >= live.Sections["physics"].Average);

            profiler.Enabled = false;
            profiler.BeginFrame();
            Assert.False(profiler.IsCapturing);
            Assert.Null(profiler.EndFrame());
            Assert.Equal(1, profiler.SampleCount);
            FramePercentiles empty = FrameProfiler.Compute(new List<double>());
            Assert.Equal(0, empty.Count);
            Assert.Equal(0.0, empty.Max, 3);
        }
    }
}
