using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Backends;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Headless command-line entry point for validation, deterministic simulation, canonical export and software rendering.
    ///     It never creates a window, native graphics context or editor UI.
    /// </summary>
    public static class EngineCli
    {
        /// <summary>Engine CLI version reported by info/help.</summary>
        public const string Version = "1.5.6";

        /// <summary>Executes CLI arguments and returns the process exit code (0 ok, 1 failure, 2 usage).</summary>
        public static int Run(string[] args, TextWriter output = null, TextWriter error = null)
        {
            output = output ?? Console.Out;
            error = error ?? Console.Error;
            if (args == null || args.Length == 0)
            {
                WriteUsage(output);
                return 2;
            }

            string command = args[0].ToLowerInvariant();
            try
            {
                switch (command)
                {
                    case "help":
                    case "--help":
                    case "-h":
                        WriteUsage(output);
                        return 0;
                    case "version":
                    case "--version":
                        output.WriteLine("Alis.App.Engine " + Version);
                        return 0;
                    case "info":
                        return RunInfo(output);
                    case "validate":
                        return RunValidate(args, output, error);
                    case "export":
                        return RunExport(args, output, error);
                    case "run":
                        return RunSimulation(args, output, error);
                    case "render":
                        return RunRender(args, output, error);
                    case "assets":
                        return RunAssets(args, output, error);
                    default:
                        error.WriteLine("Unknown command: " + args[0]);
                        WriteUsage(error);
                        return 2;
                }
            }
            catch (Exception exception)
            {
                error.WriteLine("error: " + exception.Message);
                return 1;
            }
        }

        /// <summary>
        /// Runs the info using the specified output
        /// </summary>
        /// <param name="output">The output</param>
        /// <returns>The int</returns>
        private static int RunInfo(TextWriter output)
        {
            PlatformCapabilities capabilities = PlatformCapabilities.DetectHeadless();
            output.WriteLine("engine: Alis.App.Engine " + Version);
            output.WriteLine("rid: " + capabilities.Rid);
            output.WriteLine("tfm: " + capabilities.TargetFramework);
            output.WriteLine("tier: " + capabilities.GraphicsTier);
            output.WriteLine("pointer: " + capabilities.PointerSize * 8 + "-bit");
            output.WriteLine("aot: " + capabilities.Aot);
            output.WriteLine("build: " + EngineBuildInfo.DescribeBuild(EngineBuildInfo.IsDebugBuild));
#if DEBUG
            output.WriteLine("publishable: false");
#else
            output.WriteLine("publishable: true");
#endif
            output.WriteLine("graphics: " + EngineRuntimeSettings.Graphics.Describe());
            output.WriteLine("commands: help, version, info, validate, export, run, render, assets");
            return 0;
        }

        /// <summary>
        /// Runs the assets using the specified args
        /// </summary>
        /// <param name="args">The args</param>
        /// <param name="output">The output</param>
        /// <param name="error">The error</param>
        /// <returns>The int</returns>
        private static int RunAssets(string[] args, TextWriter output, TextWriter error)
        {
            if (args.Length < 3)
            {
                error.WriteLine("usage: assets <scan|import|reimport> <projectRoot> [assetPath] [--target id] [--settings key=value;key=value]");
                return 2;
            }

            string action = (args[1] ?? string.Empty).ToLowerInvariant();
            string projectRoot = args[2];
            if (Engine2DPlatform.IsBrowser())
            {
                error.WriteLine("assets requires a desktop project folder.");
                return 1;
            }

            AssetImportPipeline pipeline = new AssetImportPipeline(projectRoot);
            if (action == "scan")
            {
                AssetCatalog catalog = pipeline.ScanCatalog();
                output.WriteLine("assets=" + catalog.Entries.Count + " diagnostics=" + catalog.Diagnostics.Count);
                for (int i = 0; i < catalog.Entries.Count; i++)
                {
                    AssetCatalogEntry entry = catalog.Entries[i];
                    output.WriteLine("asset " + entry.Metadata.AssetId + " " + entry.SourcePath + " importer=" +
                                     entry.Metadata.ImporterId + " source=" + (entry.HasSource ? "ok" : "missing"));
                }

                int errors = 0;
                for (int i = 0; i < catalog.Diagnostics.Count; i++)
                {
                    AssetDiagnostic diagnostic = catalog.Diagnostics[i];
                    if (diagnostic.Severity == AssetDiagnosticSeverity.Error)
                    {
                        errors++;
                    }

                    output.WriteLine(diagnostic.Severity.ToString().ToLowerInvariant() + ": " +
                                     diagnostic.Code + " " + diagnostic.Message +
                                     (diagnostic.Path.Length > 0 ? " [" + diagnostic.Path + "]" : string.Empty));
                }

                return errors == 0 ? 0 : 1;
            }

            if (action == "import")
            {
                if (args.Length < 4)
                {
                    error.WriteLine("usage: assets import <projectRoot> <assetPath> [--target id] [--settings key=value;key=value]");
                    return 2;
                }

                if (!TryParseOptions(args, 4, out Dictionary<string, string> options, out string optionError))
                {
                    error.WriteLine(optionError);
                    return 2;
                }

                AssetImportSettings settings = new AssetImportSettings();
                if (options.TryGetValue("settings", out string rawSettings))
                {
                    string[] pairs = rawSettings.Split(new[] {';'}, StringSplitOptions.RemoveEmptyEntries);
                    for (int i = 0; i < pairs.Length; i++)
                    {
                        int split = pairs[i].IndexOf('=');
                        if (split <= 0)
                        {
                            error.WriteLine("invalid setting: " + pairs[i]);
                            return 2;
                        }

                        settings.SetValue(pairs[i].Substring(0, split), pairs[i].Substring(split + 1));
                    }
                }

                string target = options.TryGetValue("target", out string targetValue) ? targetValue : "default";
                AssetImportRecord record = pipeline.ImportFile(args[3], settings, target);
                for (int i = 0; i < record.Diagnostics.Count; i++)
                {
                    output.WriteLine(record.Diagnostics[i].Severity.ToString().ToLowerInvariant() + ": " +
                                     record.Diagnostics[i].Code + " " + record.Diagnostics[i].Message);
                }

                if (!record.Success)
                {
                    error.WriteLine("import failed: " + record.Error);
                    return 1;
                }

                output.WriteLine("status=" + record.Status.ToString().ToLowerInvariant() + " assetId=" +
                                 (record.Metadata != null ? record.Metadata.AssetId : string.Empty) +
                                 " importKey=" + (record.Metadata != null ? record.Metadata.ImportKey : string.Empty));
                return 0;
            }

            if (action == "reimport")
            {
                AssetCatalog catalog = pipeline.ScanCatalog();
                List<AssetImportRequest> requests = new List<AssetImportRequest>();
                for (int i = 0; i < catalog.Entries.Count; i++)
                {
                    AssetCatalogEntry entry = catalog.Entries[i];
                    if (!entry.HasSource)
                    {
                        continue;
                    }

                    AssetImportSettings settings = new AssetImportSettings();
                    if (!AssetImportSettings.TryDeserialize(entry.Metadata.SettingsJson, out settings, out string settingsError))
                    {
                        output.WriteLine("error: " + settingsError + " [" + entry.SourcePath + "]");
                        continue;
                    }

                    requests.Add(new AssetImportRequest
                    {
                        SourcePath = entry.SourcePath,
                        Settings = settings,
                        Target = entry.Metadata.Target
                    });
                }

                AssetBatchResult batch = pipeline.ImportBatch(requests);
                output.WriteLine("reimported=" + batch.ImportedCount + " upToDate=" + batch.UpToDateCount +
                                 " failed=" + batch.FailedCount);
                for (int i = 0; i < batch.Records.Count; i++)
                {
                    if (!batch.Records[i].Success)
                    {
                        output.WriteLine("error: " + batch.Records[i].SourcePath + ": " + batch.Records[i].Error);
                    }
                }

                return batch.FailedCount == 0 ? 0 : 1;
            }

            error.WriteLine("Unknown assets action: " + action);
            return 2;
        }

        /// <summary>
        /// Runs the validate using the specified args
        /// </summary>
        /// <param name="args">The args</param>
        /// <param name="output">The output</param>
        /// <param name="error">The error</param>
        /// <returns>The int</returns>
        private static int RunValidate(string[] args, TextWriter output, TextWriter error)
        {
            if (args.Length < 2)
            {
                error.WriteLine("usage: validate <scene.json>");
                return 2;
            }

            if (!TryLoadScene(args[1], out SceneDocument scene, out string loadError))
            {
                error.WriteLine(loadError);
                return 1;
            }

            SceneValidationResult validation = SceneValidator.Validate(scene);
            for (int i = 0; i < validation.Messages.Count; i++)
            {
                SceneValidationMessage message = validation.Messages[i];
                output.WriteLine(message.Severity.ToString().ToLowerInvariant() + ": " + message.Message);
            }

            output.WriteLine("valid: " + (validation.IsValid ? "true" : "false") + " errors=" + validation.ErrorCount +
                             " warnings=" + (validation.Messages.Count - validation.ErrorCount));
            return validation.IsValid ? 0 : 1;
        }

        /// <summary>
        /// Runs the export using the specified args
        /// </summary>
        /// <param name="args">The args</param>
        /// <param name="output">The output</param>
        /// <param name="error">The error</param>
        /// <returns>The int</returns>
        private static int RunExport(string[] args, TextWriter output, TextWriter error)
        {
            if (args.Length < 3)
            {
                error.WriteLine("usage: export <scene.json> <out.json>");
                return 2;
            }

            if (!TryLoadScene(args[1], out SceneDocument scene, out string loadError))
            {
                error.WriteLine(loadError);
                return 1;
            }

            SceneValidationResult validation = SceneValidator.Validate(scene);
            if (!validation.IsValid)
            {
                error.WriteLine("Scene validation failed with " + validation.ErrorCount + " error(s); export aborted.");
                return 1;
            }

            string json = SceneDocumentCodec.Serialize(scene);
            string directory = Path.GetDirectoryName(Path.GetFullPath(args[2]));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(args[2], json, Encoding.UTF8);
            output.WriteLine("exported: " + args[2] + " bytes=" + Encoding.UTF8.GetByteCount(json));
            return 0;
        }

        /// <summary>
        /// Runs the simulation using the specified args
        /// </summary>
        /// <param name="args">The args</param>
        /// <param name="output">The output</param>
        /// <param name="error">The error</param>
        /// <returns>The int</returns>
        private static int RunSimulation(string[] args, TextWriter output, TextWriter error)
        {
            if (args.Length < 2)
            {
                error.WriteLine("usage: run <scene.json> --ticks N [--dt 0.016] [--save slot --save-dir dir]");
                return 2;
            }

            if (!TryParseOptions(args, 2, out Dictionary<string, string> options, out string optionError))
            {
                error.WriteLine(optionError);
                return 2;
            }

            int ticks = GetIntOption(options, "ticks", 60);
            float dt = GetFloatOption(options, "dt", 1f / 60f);
            if (ticks < 0 || dt <= 0f || float.IsNaN(dt) || dt > 0.25f)
            {
                error.WriteLine("run requires --ticks >= 0 and 0 < --dt <= 0.25.");
                return 2;
            }

            if (!TryLoadScene(args[1], out SceneDocument scene, out string loadError))
            {
                error.WriteLine(loadError);
                return 1;
            }

            SceneValidationResult validation = SceneValidator.Validate(scene);
            if (!validation.IsValid)
            {
                error.WriteLine("Scene validation failed with " + validation.ErrorCount + " error(s); run aborted.");
                for (int i = 0; i < validation.Messages.Count; i++)
                {
                    if (validation.Messages[i].Severity == SceneValidationSeverity.Error)
                    {
                        error.WriteLine("error: " + validation.Messages[i].Message);
                    }
                }

                return 1;
            }

            using SceneRuntime runtime = new SceneRuntime(scene);
            for (int i = 0; i < ticks; i++)
            {
                runtime.Step(dt);
            }

            output.WriteLine("ticks=" + ticks + " time=" + runtime.Time.ToString("0.###", CultureInfo.InvariantCulture) +
                             " objects=" + runtime.Scene.Objects.Count + " script_errors=" + runtime.CSharpScripts.Errors.Count);
            if (options.TryGetValue("save", out string slot))
            {
                string directory = options.TryGetValue("save-dir", out string saveDir) && !string.IsNullOrWhiteSpace(saveDir)
                    ? saveDir
                    : Path.Combine(Path.GetTempPath(), "AlisCliSaves");
                SceneSaveSystem saveSystem = new SceneSaveSystem();
                SceneSaveDocument document = saveSystem.Capture(slot, runtime, runtime.Time);
                SceneSaveStore store = new SceneSaveStore(new FileSaveStorageBackend(directory));
                if (!store.Save(slot, document, out SceneSaveStoreResult result))
                {
                    error.WriteLine("save failed: " + result.Message);
                    return 1;
                }

                output.WriteLine("saved: " + slot + " dir=" + directory);
            }

            return 0;
        }

        /// <summary>
        /// Runs the render using the specified args
        /// </summary>
        /// <param name="args">The args</param>
        /// <param name="output">The output</param>
        /// <param name="error">The error</param>
        /// <returns>The int</returns>
        private static int RunRender(string[] args, TextWriter output, TextWriter error)
        {
            if (args.Length < 3)
            {
                error.WriteLine("usage: render <scene.json> <out.bmp> --width W --height H [--zoom Z]");
                return 2;
            }

            if (!TryParseOptions(args, 3, out Dictionary<string, string> options, out string optionError))
            {
                error.WriteLine(optionError);
                return 2;
            }

            int width = GetIntOption(options, "width", 320);
            int height = GetIntOption(options, "height", 180);
            if (width <= 0 || height <= 0 || width > 4096 || height > 4096)
            {
                error.WriteLine("render dimensions must be between 1 and 4096.");
                return 2;
            }

            if (!TryLoadScene(args[1], out SceneDocument scene, out string loadError))
            {
                error.WriteLine(loadError);
                return 1;
            }

            SceneValidationResult validation = SceneValidator.Validate(scene);
            if (!validation.IsValid)
            {
                error.WriteLine("Scene validation failed with " + validation.ErrorCount + " error(s); render aborted.");
                return 1;
            }

            float zoom = GetFloatOption(options, "zoom", 0f);
            if (zoom <= 0f)
            {
                zoom = EngineMathF.Min(width / EngineMathF.Max(1f, scene.WorldSize.X), height / EngineMathF.Max(1f, scene.WorldSize.Y));
            }

            SceneView view = new SceneView
            {
                Origin = new Vector2F(0f, 0f),
                Size = new Vector2F(width, height),
                Center = new Vector2F(scene.WorldSize.X * 0.5f, scene.WorldSize.Y * 0.5f),
                Zoom = zoom
            };
            SoftwareFramebuffer framebuffer = SoftwareSceneRenderer.Render(scene, view, width, height);
            string directory = Path.GetDirectoryName(Path.GetFullPath(args[2]));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            WriteBmp(args[2], framebuffer);
            output.WriteLine("rendered: " + args[2] + " size=" + width + "x" + height + " objects=" +
                             SoftwareSceneRenderer.LastObjectsDrawn + " sprites=" + SoftwareSceneRenderer.LastSpritesDrawn);
            return 0;
        }

        /// <summary>
        /// Tries the load scene using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="scene">The scene</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool TryLoadScene(string path, out SceneDocument scene, out string error)
        {
            scene = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                error = "Scene path is required.";
                return false;
            }

            if (!File.Exists(path))
            {
                error = "Scene file not found: " + path;
                return false;
            }

            string json;
            try
            {
                json = File.ReadAllText(path, Encoding.UTF8);
            }
            catch (Exception exception)
            {
                error = "Could not read scene file: " + exception.Message;
                return false;
            }

            if (!SceneDocumentCodec.TryDeserialize(json, out scene))
            {
                error = "Could not parse scene JSON: " + path;
                return false;
            }

            return true;
        }

        /// <summary>
        /// Tries the parse options using the specified args
        /// </summary>
        /// <param name="args">The args</param>
        /// <param name="start">The start</param>
        /// <param name="options">The options</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool TryParseOptions(string[] args, int start, out Dictionary<string, string> options,
            out string error)
        {
            options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            error = string.Empty;
            for (int i = start; i < args.Length; i++)
            {
                string arg = args[i];
                if (!arg.StartsWith("--", StringComparison.Ordinal))
                {
                    error = "Unexpected argument: " + arg;
                    return false;
                }

                string key = arg.Substring(2);
                if (key.Length == 0)
                {
                    error = "Invalid option: " + arg;
                    return false;
                }

                if (i + 1 >= args.Length)
                {
                    error = "Option requires a value: " + arg;
                    return false;
                }

                options[key] = args[++i];
            }

            return true;
        }

        /// <summary>
        /// Gets the int option using the specified options
        /// </summary>
        /// <param name="options">The options</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The int</returns>
        private static int GetIntOption(Dictionary<string, string> options, string key, int fallback) =>
            options.TryGetValue(key, out string value) &&
            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
                ? parsed
                : fallback;

        /// <summary>
        /// Gets the float option using the specified options
        /// </summary>
        /// <param name="options">The options</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The float</returns>
        private static float GetFloatOption(Dictionary<string, string> options, string key, float fallback) =>
            options.TryGetValue(key, out string value) &&
            float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)
                ? parsed
                : fallback;

        /// <summary>
        /// Writes the bmp using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="framebuffer">The framebuffer</param>
        private static void WriteBmp(string path, SoftwareFramebuffer framebuffer)
        {
            int width = framebuffer.Width;
            int height = framebuffer.Height;
            int rowSize = (width * 3 + 3) & ~3;
            int pixelBytes = rowSize * height;
            using FileStream stream = File.Create(path);
            using BinaryWriter writer = new BinaryWriter(stream);
            writer.Write((byte)'B');
            writer.Write((byte)'M');
            writer.Write(54 + pixelBytes);
            writer.Write(0);
            writer.Write(54);
            writer.Write(40);
            writer.Write(width);
            writer.Write(height);
            writer.Write((short)1);
            writer.Write((short)24);
            writer.Write(0);
            writer.Write(pixelBytes);
            writer.Write(2835);
            writer.Write(2835);
            writer.Write(0);
            writer.Write(0);
            for (int y = height - 1; y >= 0; y--)
            {
                int written = 0;
                for (int x = 0; x < width; x++)
                {
                    Rgba32 pixel = framebuffer.GetPixel(x, y);
                    writer.Write(pixel.B);
                    writer.Write(pixel.G);
                    writer.Write(pixel.R);
                    written += 3;
                }

                while (written < rowSize)
                {
                    writer.Write((byte)0);
                    written++;
                }
            }
        }

        /// <summary>
        /// Writes the usage using the specified writer
        /// </summary>
        /// <param name="writer">The writer</param>
        private static void WriteUsage(TextWriter writer)
        {
            writer.WriteLine("Alis Engine CLI " + Version);
            writer.WriteLine("usage:");
            writer.WriteLine("  info");
            writer.WriteLine("  validate <scene.json>");
            writer.WriteLine("  export <scene.json> <out.json>");
            writer.WriteLine("  run <scene.json> --ticks N [--dt 0.016] [--save slot --save-dir dir]");
            writer.WriteLine("  render <scene.json> <out.bmp> --width W --height H [--zoom Z]");
            writer.WriteLine("  assets <scan|import|reimport> <projectRoot> [assetPath] [--target id] [--settings key=value;key=value]");
            writer.WriteLine("  version");
        }
    }
}
