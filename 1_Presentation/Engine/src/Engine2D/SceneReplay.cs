using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>One recorded simulation input tick.</summary>
    public readonly struct SceneReplayTick
    {
        /// <summary>Initializes a recorded tick.</summary>
        public SceneReplayTick(SceneInputState input, float deltaTime)
        {
            Input = input;
            DeltaTime = deltaTime;
        }

        /// <summary>Gets the input state applied at the start of the tick.</summary>
        public SceneInputState Input { get; }

        /// <summary>Gets the requested step delta time in seconds.</summary>
        public float DeltaTime { get; }
    }

    /// <summary>A recorded state checksum at a specific simulation tick.</summary>
    public readonly struct SceneReplayCheckpoint
    {
        /// <summary>Initializes a checkpoint.</summary>
        public SceneReplayCheckpoint(int tick, string stateChecksum)
        {
            Tick = tick;
            StateChecksum = stateChecksum ?? string.Empty;
        }

        /// <summary>Gets the completed tick number (after stepping).</summary>
        public int Tick { get; }

        /// <summary>Gets the scene serialization SHA-256 checksum at that tick.</summary>
        public string StateChecksum { get; }
    }

    /// <summary>Versioned deterministic input replay with initial snapshot, checkpoints and checksum.</summary>
    public sealed class SceneReplayDocument
    {
        /// <summary>Gets or sets the replay format version.</summary>
        public int Version { get; set; } = 1;

        /// <summary>Gets or sets the deterministic random seed metadata.</summary>
        public int Seed { get; set; } = 1;

        /// <summary>Gets or sets the initial serialized scene document.</summary>
        public string InitialSceneJson { get; set; } = string.Empty;

        /// <summary>Gets the recorded input ticks.</summary>
        public List<SceneReplayTick> Ticks { get; } = new List<SceneReplayTick>();

        /// <summary>Gets the recorded checkpoints.</summary>
        public List<SceneReplayCheckpoint> Checkpoints { get; } = new List<SceneReplayCheckpoint>();

        /// <summary>Gets or sets the expected final scene checksum, when known.</summary>
        public string ExpectedFinalChecksum { get; set; } = string.Empty;

        /// <summary>Gets or sets the integrity checksum of the replay payload.</summary>
        public string Checksum { get; set; } = string.Empty;
    }

    /// <summary>Replay codec with wrapper checksum, finite validation and deterministic field ordering.</summary>
    public static class SceneReplayCodec
    {
        /// <summary>Serializes and checksums a replay document.</summary>
        public static string Serialize(SceneReplayDocument document)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            string payload = SerializePayload(document);
            string checksum = SceneSaveCodec.ComputeChecksum(payload);
            document.Checksum = checksum;
            StringBuilder builder = new StringBuilder(payload.Length + 128);
            builder.Append("{\"Checksum\":\"").Append(checksum).Append("\",\"Payload\":\"");
            AppendEscaped(builder, payload);
            builder.Append("\"}");
            return builder.ToString();
        }

        /// <summary>Deserializes and validates a replay wrapper, payload checksum and values.</summary>
        public static bool TryDeserialize(string json, out SceneReplayDocument document, out string error)
        {
            document = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Replay JSON is empty.";
                return false;
            }

            try
            {
                Dictionary<string, string> wrapper = JsonSimple.ParseObject(json);
                if (!wrapper.TryGetValue("Checksum", out string checksum) ||
                    !wrapper.TryGetValue("Payload", out string payload))
                {
                    error = "Replay wrapper is missing Checksum or Payload.";
                    return false;
                }

                string computed = SceneSaveCodec.ComputeChecksum(payload);
                if (!string.Equals(computed, checksum, StringComparison.OrdinalIgnoreCase))
                {
                    error = "Replay checksum mismatch: data is corrupted or was modified.";
                    return false;
                }

                Dictionary<string, string> root = JsonSimple.ParseObject(payload);
                SceneReplayDocument result = new SceneReplayDocument
                {
                    Checksum = checksum,
                    Version = GetInt(root, "Version", -1),
                    Seed = GetInt(root, "Seed", 1),
                    InitialSceneJson = GetString(root, "InitialSceneJson", string.Empty),
                    ExpectedFinalChecksum = GetString(root, "ExpectedFinalChecksum", string.Empty)
                };
                if (result.Version != 1)
                {
                    error = "Unsupported replay version: " + result.Version;
                    return false;
                }

                if (string.IsNullOrWhiteSpace(result.InitialSceneJson))
                {
                    error = "Replay initial scene snapshot is empty.";
                    return false;
                }

                if (root.TryGetValue("Ticks", out string ticksRaw))
                {
                    List<string> tickItems = SplitArray(ticksRaw);
                    for (int i = 0; i < tickItems.Count; i++)
                    {
                        Dictionary<string, string> tick = JsonSimple.ParseObject(tickItems[i]);
                        float dt = GetFloat(tick, "Dt", -1f);
                        if (float.IsNaN(dt) || dt <= 0f || dt > 1f)
                        {
                            error = "Replay tick " + i + " has invalid delta time.";
                            return false;
                        }

                        SceneInputState input = new SceneInputState
                        {
                            MoveLeft = GetBool(tick, "Left", false),
                            MoveRight = GetBool(tick, "Right", false),
                            MoveUp = GetBool(tick, "Up", false),
                            MoveDown = GetBool(tick, "Down", false),
                            Jump = GetBool(tick, "Jump", false),
                            Action = GetBool(tick, "Action", false),
                            Fire = GetBool(tick, "Fire", false)
                        };
                        result.Ticks.Add(new SceneReplayTick(input, dt));
                    }
                }

                if (root.TryGetValue("Checkpoints", out string checkpointsRaw))
                {
                    List<string> checkpointItems = SplitArray(checkpointsRaw);
                    for (int i = 0; i < checkpointItems.Count; i++)
                    {
                        Dictionary<string, string> cp = JsonSimple.ParseObject(checkpointItems[i]);
                        int tick = GetInt(cp, "Tick", -1);
                        if (tick < 0)
                        {
                            error = "Replay checkpoint " + i + " has an invalid tick.";
                            return false;
                        }

                        result.Checkpoints.Add(new SceneReplayCheckpoint(tick, GetString(cp, "Checksum", string.Empty)));
                    }
                }

                document = result;
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not parse replay: " + exception.Message;
                return false;
            }
        }

        /// <summary>Serializes the replay payload without wrapper checksum.</summary>
        public static string SerializePayload(SceneReplayDocument document)
        {
            StringBuilder builder = new StringBuilder(512);
            builder.Append('{');
            bool first = true;
            AppendInt(builder, ref first, "Version", document.Version);
            AppendInt(builder, ref first, "Seed", document.Seed);
            AppendString(builder, ref first, "InitialSceneJson", document.InitialSceneJson);
            AppendString(builder, ref first, "ExpectedFinalChecksum", document.ExpectedFinalChecksum);
            AppendName(builder, ref first, "Ticks");
            builder.Append('[');
            for (int i = 0; i < document.Ticks.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                SceneReplayTick tick = document.Ticks[i];
                builder.Append('{');
                bool tf = true;
                AppendInt(builder, ref tf, "Left", tick.Input.MoveLeft ? 1 : 0);
                AppendInt(builder, ref tf, "Right", tick.Input.MoveRight ? 1 : 0);
                AppendInt(builder, ref tf, "Up", tick.Input.MoveUp ? 1 : 0);
                AppendInt(builder, ref tf, "Down", tick.Input.MoveDown ? 1 : 0);
                AppendInt(builder, ref tf, "Jump", tick.Input.Jump ? 1 : 0);
                AppendInt(builder, ref tf, "Action", tick.Input.Action ? 1 : 0);
                AppendInt(builder, ref tf, "Fire", tick.Input.Fire ? 1 : 0);
                AppendFloat(builder, ref tf, "Dt", tick.DeltaTime);
                builder.Append('}');
            }

            builder.Append(']');
            AppendName(builder, ref first, "Checkpoints");
            builder.Append('[');
            for (int i = 0; i < document.Checkpoints.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                SceneReplayCheckpoint checkpoint = document.Checkpoints[i];
                builder.Append('{');
                bool cf = true;
                AppendInt(builder, ref cf, "Tick", checkpoint.Tick);
                AppendString(builder, ref cf, "Checksum", checkpoint.StateChecksum);
                builder.Append('}');
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>
        /// Gets the string using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The string</returns>
        private static string GetString(Dictionary<string, string> data, string key, string fallback) =>
            data.TryGetValue(key, out string value) ? value : fallback;

        /// <summary>
        /// Gets the int using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The int</returns>
        private static int GetInt(Dictionary<string, string> data, string key, int fallback) =>
            data.TryGetValue(key, out string value) &&
            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
                ? parsed
                : fallback;

        /// <summary>
        /// Gets the float using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The float</returns>
        private static float GetFloat(Dictionary<string, string> data, string key, float fallback) =>
            data.TryGetValue(key, out string value) &&
            float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)
                ? parsed
                : fallback;

        /// <summary>
        /// Gets the bool using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The bool</returns>
        private static bool GetBool(Dictionary<string, string> data, string key, bool fallback)
        {
            if (!data.TryGetValue(key, out string value))
            {
                return fallback;
            }

            if (bool.TryParse(value, out bool b))
            {
                return b;
            }

            return value == "1";
        }

        /// <summary>
        /// Appends the name using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        private static void AppendName(StringBuilder builder, ref bool first, string name)
        {
            if (!first)
            {
                builder.Append(',');
            }

            first = false;
            builder.Append('"').Append(name).Append("\":");
        }

        /// <summary>
        /// Appends the int using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void AppendInt(StringBuilder builder, ref bool first, string name, int value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Appends the float using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void AppendFloat(StringBuilder builder, ref bool first, string name, float value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Appends the string using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void AppendString(StringBuilder builder, ref bool first, string name, string value)
        {
            AppendName(builder, ref first, name);
            builder.Append('"');
            AppendEscaped(builder, value ?? string.Empty);
            builder.Append('"');
        }

        /// <summary>
        /// Appends the escaped using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="value">The value</param>
        private static void AppendEscaped(StringBuilder builder, string value)
        {
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '"': builder.Append("\\\""); break;
                    case '\\': builder.Append("\\\\"); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '\t': builder.Append("\\t"); break;
                    default: builder.Append(c); break;
                }
            }
        }

        /// <summary>
        /// Splits the array using the specified raw
        /// </summary>
        /// <param name="raw">The raw</param>
        /// <returns>The items</returns>
        private static List<string> SplitArray(string raw)
        {
            List<string> items = new List<string>();
            string text = (raw ?? string.Empty).Trim();
            if (text.Length < 2 || text[0] != '[' || text[text.Length - 1] != ']')
            {
                return items;
            }

            int depth = 0;
            bool inString = false;
            int start = 1;
            for (int i = 1; i < text.Length - 1; i++)
            {
                char c = text[i];
                if (c == '"' && text[i - 1] != '\\')
                {
                    inString = !inString;
                }

                if (inString)
                {
                    continue;
                }

                if (c == '{' || c == '[')
                {
                    depth++;
                }
                else if (c == '}' || c == ']')
                {
                    depth--;
                }
                else if (c == ',' && depth == 0)
                {
                    items.Add(text.Substring(start, i - start).Trim());
                    start = i + 1;
                }
            }

            string last = text.Substring(start, text.Length - 1 - start).Trim();
            if (last.Length > 0)
            {
                items.Add(last);
            }

            return items;
        }
    }

    /// <summary>Captures deterministic input ticks and optional checkpoints from a runtime scene.</summary>
    public sealed class SceneReplayRecorder
    {
        /// <summary>
        /// The document
        /// </summary>
        private readonly SceneReplayDocument _document;

        /// <summary>Initializes a recorder from an initial scene snapshot.</summary>
        public SceneReplayRecorder(SceneDocument initialScene, int seed = 1)
        {
            if (initialScene == null)
            {
                throw new ArgumentNullException(nameof(initialScene));
            }

            _document = new SceneReplayDocument
            {
                Version = 1,
                Seed = seed,
                InitialSceneJson = SceneDocumentCodec.Serialize(initialScene)
            };
        }

        /// <summary>Gets the number of recorded ticks.</summary>
        public int TickCount => _document.Ticks.Count;

        /// <summary>Records one simulation input tick.</summary>
        public void Record(SceneInputState input, float deltaTime)
        {
            if (float.IsNaN(deltaTime) || deltaTime <= 0f || deltaTime > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime), "Replay delta time must be in (0, 1].");
            }

            _document.Ticks.Add(new SceneReplayTick(input, deltaTime));
        }

        /// <summary>Records a state checkpoint after completing the given tick.</summary>
        public void RecordCheckpoint(int completedTick, SceneDocument scene)
        {
            if (completedTick < 0 || scene == null)
            {
                throw new ArgumentOutOfRangeException(nameof(completedTick));
            }

            _document.Checkpoints.Add(new SceneReplayCheckpoint(completedTick,
                SceneReplayRunner.ComputeSceneChecksum(scene)));
        }

        /// <summary>Builds the final document including the expected final checksum when a final scene is supplied.</summary>
        public SceneReplayDocument Build(SceneDocument finalScene = null)
        {
            SceneReplayDocument result = new SceneReplayDocument
            {
                Version = _document.Version,
                Seed = _document.Seed,
                InitialSceneJson = _document.InitialSceneJson,
                ExpectedFinalChecksum = finalScene != null
                    ? SceneReplayRunner.ComputeSceneChecksum(finalScene)
                    : _document.ExpectedFinalChecksum
            };
            result.Ticks.AddRange(_document.Ticks);
            result.Checkpoints.AddRange(_document.Checkpoints);
            return result;
        }
    }

    /// <summary>Replays input ticks in a fresh runtime and verifies checkpoints and final checksum.</summary>
    public static class SceneReplayRunner
    {
        /// <summary>Computes a deterministic SHA-256 checksum over the serialized scene document.</summary>
        public static string ComputeSceneChecksum(SceneDocument scene)
        {
            if (scene == null)
            {
                throw new ArgumentNullException(nameof(scene));
            }

            return SceneSaveCodec.ComputeChecksum(SceneDocumentCodec.Serialize(scene));
        }

        /// <summary>Replays a document, returning the final scene when all checks pass.</summary>
        public static bool TryReplay(SceneReplayDocument replay, out SceneDocument finalScene, out string error)
        {
            finalScene = null;
            error = string.Empty;
            if (replay == null)
            {
                error = "Replay document is null.";
                return false;
            }

            if (!SceneDocumentCodec.TryDeserialize(replay.InitialSceneJson, out SceneDocument initial))
            {
                error = "Replay initial scene snapshot is invalid.";
                return false;
            }

            Dictionary<int, string> checkpoints = new Dictionary<int, string>();
            for (int i = 0; i < replay.Checkpoints.Count; i++)
            {
                checkpoints[replay.Checkpoints[i].Tick] = replay.Checkpoints[i].StateChecksum;
            }

            using SceneRuntime runtime = new SceneRuntime(initial);
            for (int i = 0; i < replay.Ticks.Count; i++)
            {
                SceneReplayTick tick = replay.Ticks[i];
                runtime.Input.Set(tick.Input);
                runtime.Step(EngineMathF.Min(tick.DeltaTime, 0.25f));
                int completedTick = i + 1;
                if (checkpoints.TryGetValue(completedTick, out string expectedCheckpoint))
                {
                    string actual = ComputeSceneChecksum(runtime.Scene);
                    if (!string.Equals(actual, expectedCheckpoint, StringComparison.OrdinalIgnoreCase))
                    {
                        error = "Replay diverged at checkpoint tick " + completedTick + ".";
                        return false;
                    }
                }
            }

            string finalChecksum = ComputeSceneChecksum(runtime.Scene);
            if (!string.IsNullOrEmpty(replay.ExpectedFinalChecksum) &&
                !string.Equals(finalChecksum, replay.ExpectedFinalChecksum, StringComparison.OrdinalIgnoreCase))
            {
                error = "Replay final checksum mismatch.";
                return false;
            }

            finalScene = runtime.Scene.Clone();
            return true;
        }
    }
}
