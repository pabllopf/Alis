using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Backends;

namespace Alis.App.Engine.Editor
{
    /// <summary>Severity of a scene validation diagnostic.</summary>
    public enum SceneValidationSeverity
    {
        Warning,
        Error
    }

    /// <summary>A single scene validation diagnostic.</summary>
    public sealed class SceneValidationMessage
    {
        /// <summary>Initializes a validation message.</summary>
        public SceneValidationMessage(SceneValidationSeverity severity, string message)
        {
            Severity = severity;
            Message = message ?? string.Empty;
        }

        /// <summary>Gets the severity.</summary>
        public SceneValidationSeverity Severity { get; }

        /// <summary>Gets the diagnostic text.</summary>
        public string Message { get; }
    }

    /// <summary>Result of validating a scene document before build/run.</summary>
    public sealed class SceneValidationResult
    {
        /// <summary>Gets the diagnostics.</summary>
        public List<SceneValidationMessage> Messages { get; } = new List<SceneValidationMessage>();

        /// <summary>Gets the number of error diagnostics.</summary>
        public int ErrorCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Messages.Count; i++)
                {
                    if (Messages[i].Severity == SceneValidationSeverity.Error)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Gets whether validation passed without errors.</summary>
        public bool IsValid => ErrorCount == 0;

        /// <summary>Adds a diagnostic.</summary>
        public void Add(SceneValidationSeverity severity, string message) => Messages.Add(new SceneValidationMessage(severity, message));
    }

    /// <summary>Validation rules for scene documents used by CLI build/run and editor diagnostics.</summary>
    public static class SceneValidator
    {
        /// <summary>Validates a scene document and returns structured diagnostics.</summary>
        public static SceneValidationResult Validate(SceneDocument scene)
        {
            SceneValidationResult result = new SceneValidationResult();
            if (scene == null)
            {
                result.Add(SceneValidationSeverity.Error, "Scene is null.");
                return result;
            }

            if (string.IsNullOrWhiteSpace(scene.Name))
            {
                result.Add(SceneValidationSeverity.Warning, "Scene has no display name.");
            }

            if (scene.WorldSize.X <= 0f || scene.WorldSize.Y <= 0f || float.IsNaN(scene.WorldSize.X) ||
                float.IsNaN(scene.WorldSize.Y))
            {
                result.Add(SceneValidationSeverity.Error, "World size must be positive and finite.");
            }

            HashSet<int> objectIds = new HashSet<int>();
            for (int i = 0; i < scene.Objects.Count; i++)
            {
                SceneObject obj = scene.Objects[i];
                if (obj == null)
                {
                    result.Add(SceneValidationSeverity.Error, "Object at index " + i + " is null.");
                    continue;
                }

                if (obj.Id <= 0)
                {
                    result.Add(SceneValidationSeverity.Error, "Object '" + obj.Name + "' has a non-positive id " + obj.Id + ".");
                }
                else if (!objectIds.Add(obj.Id))
                {
                    result.Add(SceneValidationSeverity.Error, "Duplicate object id " + obj.Id + ".");
                }

                if (float.IsNaN(obj.Position.X) || float.IsNaN(obj.Position.Y) || float.IsInfinity(obj.Position.X) ||
                    float.IsInfinity(obj.Position.Y))
                {
                    result.Add(SceneValidationSeverity.Error, "Object #" + obj.Id + " has invalid position.");
                }

                if (obj.AnimationClipId > 0 && scene.FindAnimationClip(obj.AnimationClipId) == null)
                {
                    result.Add(SceneValidationSeverity.Error,
                        "Object #" + obj.Id + " references missing animation clip " + obj.AnimationClipId + ".");
                }

                if (obj.AudioClipId > 0 && scene.FindAudioClip(obj.AudioClipId) == null)
                {
                    result.Add(SceneValidationSeverity.Error,
                        "Object #" + obj.Id + " references missing audio clip " + obj.AudioClipId + ".");
                }

                for (int b = 0; b < obj.Behaviors.Count; b++)
                {
                    SceneBehavior behavior = obj.Behaviors[b];
                    if (behavior == null)
                    {
                        result.Add(SceneValidationSeverity.Error, "Object #" + obj.Id + " has a null behavior.");
                        continue;
                    }

                    if (behavior.TargetObjectId > 0 && scene.FindObject(behavior.TargetObjectId) == null)
                    {
                        result.Add(SceneValidationSeverity.Error,
                            "Object #" + obj.Id + " behavior '" + behavior.Name + "' targets missing object " +
                            behavior.TargetObjectId + ".");
                    }

                    for (int a = 0; a < behavior.Actions.Count; a++)
                    {
                        SceneAction action = behavior.Actions[a];
                        if (action != null && action.TargetObjectId > 0 && scene.FindObject(action.TargetObjectId) == null)
                        {
                            result.Add(SceneValidationSeverity.Error,
                                "Object #" + obj.Id + " action targets missing object " + action.TargetObjectId + ".");
                        }
                    }
                }

                if (obj.NodeGraph != null && !obj.NodeGraph.Validate(out string graphError))
                {
                    result.Add(SceneValidationSeverity.Error,
                        "Object #" + obj.Id + " node graph invalid: " + graphError);
                }

                HashSet<int> scriptIds = new HashSet<int>();
                for (int s = 0; s < obj.Scripts.Count; s++)
                {
                    SceneScriptAttachment script = obj.Scripts[s];
                    if (script == null)
                    {
                        result.Add(SceneValidationSeverity.Error, "Object #" + obj.Id + " has a null script attachment.");
                        continue;
                    }

                    if (script.LocalId <= 0 || !scriptIds.Add(script.LocalId))
                    {
                        result.Add(SceneValidationSeverity.Error,
                            "Object #" + obj.Id + " has duplicate/invalid script local id " + script.LocalId + ".");
                    }

                    if (string.IsNullOrWhiteSpace(script.TypeId))
                    {
                        result.Add(SceneValidationSeverity.Error, "Object #" + obj.Id + " script attachment has empty TypeId.");
                    }
                    else if (SceneScriptRegistry.Shared.Find(script.TypeId) == null)
                    {
                        result.Add(SceneValidationSeverity.Warning,
                            "Object #" + obj.Id + " script type is not registered in this build: " + script.TypeId + ".");
                    }
                }
            }

            if (scene.Camera != null && scene.Camera.FollowObjectId > 0 && scene.FindObject(scene.Camera.FollowObjectId) == null)
            {
                result.Add(SceneValidationSeverity.Error,
                    "Camera follows missing object " + scene.Camera.FollowObjectId + ".");
            }

            HashSet<int> jointIds = new HashSet<int>();
            for (int i = 0; i < scene.Joints.Count; i++)
            {
                SceneJoint joint = scene.Joints[i];
                if (joint == null)
                {
                    result.Add(SceneValidationSeverity.Error, "Joint at index " + i + " is null.");
                    continue;
                }

                if (joint.Id <= 0 || !jointIds.Add(joint.Id))
                {
                    result.Add(SceneValidationSeverity.Error, "Joint has duplicate/invalid id " + joint.Id + ".");
                }

                if (scene.FindObject(joint.BodyAId) == null || scene.FindObject(joint.BodyBId) == null)
                {
                    result.Add(SceneValidationSeverity.Error,
                        "Joint #" + joint.Id + " references a missing body.");
                }
            }

            HashSet<int> clipIds = new HashSet<int>();
            for (int i = 0; i < scene.AnimationClips.Count; i++)
            {
                SceneAnimationClip clip = scene.AnimationClips[i];
                if (clip == null)
                {
                    result.Add(SceneValidationSeverity.Error, "Animation clip at index " + i + " is null.");
                    continue;
                }

                if (clip.Id <= 0 || !clipIds.Add(clip.Id))
                {
                    result.Add(SceneValidationSeverity.Error, "Animation clip has duplicate/invalid id " + clip.Id + ".");
                }

                if (clip.Frames == null || clip.Frames.Count == 0)
                {
                    result.Add(SceneValidationSeverity.Error, "Animation clip #" + clip.Id + " has no frames.");
                }
                else if (clip.FramesPerSecond <= 0f)
                {
                    result.Add(SceneValidationSeverity.Error, "Animation clip #" + clip.Id + " requires a positive FPS.");
                }
            }

            HashSet<int> audioIds = new HashSet<int>();
            for (int i = 0; i < scene.AudioClips.Count; i++)
            {
                SceneAudioClip clip = scene.AudioClips[i];
                if (clip == null || clip.Id <= 0 || !audioIds.Add(clip.Id))
                {
                    result.Add(SceneValidationSeverity.Error, "Audio clip has duplicate/invalid id.");
                }
            }

            return result;
        }
    }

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

        private static int RunInfo(TextWriter output)
        {
            PlatformCapabilities capabilities = PlatformCapabilities.DetectHeadless();
            output.WriteLine("engine: Alis.App.Engine " + Version);
            output.WriteLine("rid: " + capabilities.Rid);
            output.WriteLine("tfm: " + capabilities.TargetFramework);
            output.WriteLine("tier: " + capabilities.GraphicsTier);
            output.WriteLine("pointer: " + capabilities.PointerSize * 8 + "-bit");
            output.WriteLine("aot: " + capabilities.Aot);
            output.WriteLine("commands: help, version, info, validate, export, run, render");
            return 0;
        }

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
                zoom = MathF.Min(width / MathF.Max(1f, scene.WorldSize.X), height / MathF.Max(1f, scene.WorldSize.Y));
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

        private static int GetIntOption(Dictionary<string, string> options, string key, int fallback) =>
            options.TryGetValue(key, out string value) &&
            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
                ? parsed
                : fallback;

        private static float GetFloatOption(Dictionary<string, string> options, string key, float fallback) =>
            options.TryGetValue(key, out string value) &&
            float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)
                ? parsed
                : fallback;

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

        private static void WriteUsage(TextWriter writer)
        {
            writer.WriteLine("Alis Engine CLI " + Version);
            writer.WriteLine("usage:");
            writer.WriteLine("  info");
            writer.WriteLine("  validate <scene.json>");
            writer.WriteLine("  export <scene.json> <out.json>");
            writer.WriteLine("  run <scene.json> --ticks N [--dt 0.016] [--save slot --save-dir dir]");
            writer.WriteLine("  render <scene.json> <out.bmp> --width W --height H [--zoom Z]");
            writer.WriteLine("  version");
        }
    }
}
