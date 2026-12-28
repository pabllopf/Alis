using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Internal deterministic JSON helpers shared by standalone asset codecs and the asset
    ///     metadata pipeline. Uses the repository's AOT-safe JsonSimple parser.
    /// </summary>
    internal static class AssetJsonUtil
    {
        /// <summary>
        /// Parses the object using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>A dictionary of string and string</returns>
        public static Dictionary<string, string> ParseObject(string json) => JsonSimple.ParseObject(json);

        /// <summary>
        /// Splits the array using the specified raw
        /// </summary>
        /// <param name="raw">The raw</param>
        /// <returns>The items</returns>
        public static List<string> SplitArray(string raw)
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
                if (c == '"' && !IsEscaped(text, i))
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

        /// <summary>
        /// Ises the escaped using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="index">The index</param>
        /// <returns>The bool</returns>
        private static bool IsEscaped(string text, int index)
        {
            int backslashes = 0;
            for (int i = index - 1; i >= 0 && text[i] == '\\'; i--)
            {
                backslashes++;
            }

            return (backslashes & 1) == 1;
        }

        /// <summary>
        /// Appends the name using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        public static void AppendName(StringBuilder builder, ref bool first, string name)
        {
            if (!first)
            {
                builder.Append(',');
            }

            first = false;
            AppendQuoted(builder, name);
            builder.Append(':');
        }

        /// <summary>
        /// Appends the string using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        public static void AppendString(StringBuilder builder, ref bool first, string name, string value)
        {
            AppendName(builder, ref first, name);
            AppendQuoted(builder, value);
        }

        /// <summary>
        /// Appends the int using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        public static void AppendInt(StringBuilder builder, ref bool first, string name, int value)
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
        public static void AppendFloat(StringBuilder builder, ref bool first, string name, float value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Appends the bool using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        public static void AppendBool(StringBuilder builder, ref bool first, string name, bool value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value ? "true" : "false");
        }

        /// <summary>
        /// Appends the raw using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="rawJson">The raw json</param>
        public static void AppendRaw(StringBuilder builder, ref bool first, string name, string rawJson)
        {
            AppendName(builder, ref first, name);
            builder.Append(string.IsNullOrWhiteSpace(rawJson) ? "null" : rawJson);
        }

        /// <summary>
        /// Appends the quoted using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="value">The value</param>
        public static void AppendQuoted(StringBuilder builder, string value)
        {
            builder.Append('"');
            string safe = value ?? string.Empty;
            for (int i = 0; i < safe.Length; i++)
            {
                char c = safe[i];
                switch (c)
                {
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    default:
                        if (c < 0x20)
                        {
                            builder.Append("\\u").Append(((int) c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(c);
                        }

                        break;
                }
            }

            builder.Append('"');
        }

        /// <summary>
        /// Gets the string using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The string</returns>
        public static string GetString(Dictionary<string, string> data, string key, string fallback = "") =>
            data.TryGetValue(key, out string value) ? value : fallback;

        /// <summary>
        /// Gets the int using the specified data
        /// </summary>
        /// <param name="data">The data</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The int</returns>
        public static int GetInt(Dictionary<string, string> data, string key, int fallback = 0) =>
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
        public static float GetFloat(Dictionary<string, string> data, string key, float fallback = 0f) =>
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
        public static bool GetBool(Dictionary<string, string> data, string key, bool fallback = false)
        {
            if (!data.TryGetValue(key, out string value))
            {
                return fallback;
            }

            if (bool.TryParse(value, out bool parsed))
            {
                return parsed;
            }

            return value == "1" ? true : value == "0" ? false : fallback;
        }

        /// <summary>
        /// Parses the enum using the specified data
        /// </summary>
        /// <typeparam name="TEnum">The enum</typeparam>
        /// <param name="data">The data</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The fallback</returns>
        public static TEnum ParseEnum<TEnum>(Dictionary<string, string> data, string key, TEnum fallback)
            where TEnum : struct
        {
            if (data.TryGetValue(key, out string value) &&
                Enum.TryParse(value, true, out TEnum parsed))
            {
                return parsed;
            }

            return fallback;
        }
    }

    /// <summary>Deterministic codec for one prefab asset including objects, overrides and nesting.</summary>
    public static class ScenePrefabCodec
    {
        /// <summary>Current prefab asset schema version.</summary>
        public const int SchemaVersion = 1;

        /// <summary>Serializes a prefab asset to deterministic JSON.</summary>
        public static string Serialize(ScenePrefab prefab)
        {
            if (prefab == null)
            {
                throw new ArgumentNullException(nameof(prefab));
            }

            StringBuilder builder = new StringBuilder(512);
            builder.Append('{');
            bool first = true;
            AssetJsonUtil.AppendInt(builder, ref first, "SchemaVersion", SchemaVersion);
            AssetJsonUtil.AppendString(builder, ref first, "Id", prefab.Id);
            AssetJsonUtil.AppendString(builder, ref first, "Name", prefab.Name);
            AssetJsonUtil.AppendString(builder, ref first, "BasePrefabId", prefab.BasePrefabId);
            AssetJsonUtil.AppendInt(builder, ref first, "RootLocalId", prefab.RootLocalId);

            AssetJsonUtil.AppendName(builder, ref first, "Objects");
            builder.Append('[');
            List<SceneObject> objects = prefab.Objects ?? new List<SceneObject>();
            for (int i = 0; i < objects.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append(SceneDocumentCodec.SerializeObjectJson(objects[i]));
            }

            builder.Append(']');
            AssetJsonUtil.AppendName(builder, ref first, "Overrides");
            builder.Append('[');
            List<PrefabOverride> overrides = prefab.Overrides ?? new List<PrefabOverride>();
            for (int i = 0; i < overrides.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                AppendOverride(builder, overrides[i]);
            }

            builder.Append(']');
            AssetJsonUtil.AppendName(builder, ref first, "NestedPrefabs");
            builder.Append('[');
            List<PrefabNesting> nested = prefab.NestedPrefabs ?? new List<PrefabNesting>();
            for (int i = 0; i < nested.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                PrefabNesting item = nested[i];
                builder.Append('{');
                bool nf = true;
                AssetJsonUtil.AppendString(builder, ref nf, "PrefabId", item.PrefabId);
                AssetJsonUtil.AppendInt(builder, ref nf, "RootLocalId", item.RootLocalId);
                AssetJsonUtil.AppendFloat(builder, ref nf, "OffsetX", item.Offset.X);
                AssetJsonUtil.AppendFloat(builder, ref nf, "OffsetY", item.Offset.Y);
                builder.Append('}');
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>Parses and structurally validates a prefab asset JSON document.</summary>
        public static bool TryDeserialize(string json, out ScenePrefab prefab, out string error)
        {
            prefab = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Prefab asset is empty.";
                return false;
            }

            try
            {
                Dictionary<string, string> root = AssetJsonUtil.ParseObject(json);
                int schema = AssetJsonUtil.GetInt(root, "SchemaVersion", 0);
                if (schema <= 0 || schema > SchemaVersion)
                {
                    error = "Unsupported prefab schema version: " + schema;
                    return false;
                }

                ScenePrefab result = new ScenePrefab
                {
                    Id = AssetJsonUtil.GetString(root, "Id"),
                    Name = AssetJsonUtil.GetString(root, "Name", "Prefab"),
                    BasePrefabId = AssetJsonUtil.GetString(root, "BasePrefabId"),
                    RootLocalId = AssetJsonUtil.GetInt(root, "RootLocalId", 1)
                };
                if (string.IsNullOrWhiteSpace(result.Id))
                {
                    error = "Prefab asset is missing Id.";
                    return false;
                }

                if (result.RootLocalId <= 0)
                {
                    error = "Prefab root local id must be positive.";
                    return false;
                }

                HashSet<int> localIds = new HashSet<int>();
                List<string> objectItems = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(root, "Objects", "[]"));
                for (int i = 0; i < objectItems.Count; i++)
                {
                    if (!SceneDocumentCodec.TryDeserializeObjectJson(objectItems[i], out SceneObject sceneObject))
                    {
                        error = "Prefab object at index " + i + " could not be parsed.";
                        return false;
                    }

                    if (sceneObject.Id <= 0 || !localIds.Add(sceneObject.Id))
                    {
                        error = "Prefab object at index " + i + " has an invalid or duplicate local id.";
                        return false;
                    }

                    result.Objects.Add(sceneObject);
                }

                if (result.Objects.Count > 0 && !localIds.Contains(result.RootLocalId))
                {
                    error = "Prefab root local id does not exist in prefab objects.";
                    return false;
                }

                List<string> overrideItems = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(root, "Overrides", "[]"));
                for (int i = 0; i < overrideItems.Count; i++)
                {
                    if (!TryParseOverride(overrideItems[i], out PrefabOverride prefabOverride, out error))
                    {
                        return false;
                    }

                    result.Overrides.Add(prefabOverride);
                }

                List<string> nestedItems = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(root, "NestedPrefabs", "[]"));
                for (int i = 0; i < nestedItems.Count; i++)
                {
                    Dictionary<string, string> nested = AssetJsonUtil.ParseObject(nestedItems[i]);
                    string nestedId = AssetJsonUtil.GetString(nested, "PrefabId");
                    if (string.IsNullOrWhiteSpace(nestedId))
                    {
                        error = "Nested prefab at index " + i + " is missing PrefabId.";
                        return false;
                    }

                    result.NestedPrefabs.Add(new PrefabNesting
                    {
                        PrefabId = nestedId,
                        RootLocalId = AssetJsonUtil.GetInt(nested, "RootLocalId", 1),
                        Offset = new Vector2F(
                            AssetJsonUtil.GetFloat(nested, "OffsetX"),
                            AssetJsonUtil.GetFloat(nested, "OffsetY"))
                    });
                }

                prefab = result;
                return true;
            }
            catch (Exception exception)
            {
                error = "Failed to parse prefab asset: " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Appends the override using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="item">The item</param>
        private static void AppendOverride(StringBuilder builder, PrefabOverride item)
        {
            builder.Append('{');
            bool first = true;
            AssetJsonUtil.AppendString(builder, ref first, "Kind", item.Kind.ToString());
            AssetJsonUtil.AppendInt(builder, ref first, "EntityLocalId", item.EntityLocalId);
            AssetJsonUtil.AppendString(builder, ref first, "Field", item.Field);
            AssetJsonUtil.AppendString(builder, ref first, "StringValue", item.StringValue);
            AssetJsonUtil.AppendFloat(builder, ref first, "FloatValue", item.FloatValue);
            AssetJsonUtil.AppendInt(builder, ref first, "IntValue", item.IntValue);
            AssetJsonUtil.AppendBool(builder, ref first, "BoolValue", item.BoolValue);
            AssetJsonUtil.AppendFloat(builder, ref first, "VectorX", item.VectorValue.X);
            AssetJsonUtil.AppendFloat(builder, ref first, "VectorY", item.VectorValue.Y);
            AssetJsonUtil.AppendFloat(builder, ref first, "ColorR", item.ColorValue.X);
            AssetJsonUtil.AppendFloat(builder, ref first, "ColorG", item.ColorValue.Y);
            AssetJsonUtil.AppendFloat(builder, ref first, "ColorB", item.ColorValue.Z);
            AssetJsonUtil.AppendFloat(builder, ref first, "ColorA", item.ColorValue.W);
            string addedEntity = item.AddedEntity != null
                ? SceneDocumentCodec.SerializeObjectJson(item.AddedEntity)
                : string.Empty;
            AssetJsonUtil.AppendString(builder, ref first, "AddedEntity", addedEntity);
            builder.Append('}');
        }

        /// <summary>
        /// Tries the parse override using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="preset">The preset</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool TryParseOverride(string json, out PrefabOverride preset, out string error)
        {
            preset = null;
            error = string.Empty;
            try
            {
                Dictionary<string, string> data = AssetJsonUtil.ParseObject(json);
                PrefabOverride item = new PrefabOverride
                {
                    Kind = AssetJsonUtil.ParseEnum(data, "Kind", PrefabOverrideKind.SetField),
                    EntityLocalId = AssetJsonUtil.GetInt(data, "EntityLocalId"),
                    Field = AssetJsonUtil.GetString(data, "Field"),
                    StringValue = AssetJsonUtil.GetString(data, "StringValue"),
                    FloatValue = AssetJsonUtil.GetFloat(data, "FloatValue"),
                    IntValue = AssetJsonUtil.GetInt(data, "IntValue"),
                    BoolValue = AssetJsonUtil.GetBool(data, "BoolValue"),
                    VectorValue = new Vector2F(
                        AssetJsonUtil.GetFloat(data, "VectorX"),
                        AssetJsonUtil.GetFloat(data, "VectorY")),
                    ColorValue = new Vector4F(
                        AssetJsonUtil.GetFloat(data, "ColorR"),
                        AssetJsonUtil.GetFloat(data, "ColorG"),
                        AssetJsonUtil.GetFloat(data, "ColorB"),
                        AssetJsonUtil.GetFloat(data, "ColorA"))
                };
                string added = AssetJsonUtil.GetString(data, "AddedEntity");
                if (!string.IsNullOrWhiteSpace(added))
                {
                    if (!SceneDocumentCodec.TryDeserializeObjectJson(added, out SceneObject entity))
                    {
                        error = "Prefab override added entity could not be parsed.";
                        return false;
                    }

                    item.AddedEntity = entity;
                }

                preset = item;
                return true;
            }
            catch (Exception exception)
            {
                error = "Failed to parse prefab override: " + exception.Message;
                return false;
            }
        }
    }

    /// <summary>Codec for a library of prefab assets.</summary>
    public static class ScenePrefabLibraryCodec
    {
        /// <summary>Current prefab library asset schema version.</summary>
        public const int SchemaVersion = 1;

        /// <summary>Serializes every prefab in the library in deterministic id order.</summary>
        public static string Serialize(ScenePrefabLibrary library)
        {
            if (library == null)
            {
                throw new ArgumentNullException(nameof(library));
            }

            List<string> ids = library.PrefabIds;
            StringBuilder builder = new StringBuilder(1024);
            builder.Append('{');
            bool first = true;
            AssetJsonUtil.AppendInt(builder, ref first, "SchemaVersion", SchemaVersion);
            AssetJsonUtil.AppendName(builder, ref first, "Prefabs");
            builder.Append('[');
            for (int i = 0; i < ids.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append(ScenePrefabCodec.Serialize(library.Get(ids[i])));
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>Loads a prefab library asset into a new library instance.</summary>
        public static bool TryDeserialize(string json, out ScenePrefabLibrary library, out string error)
        {
            library = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Prefab library asset is empty.";
                return false;
            }

            try
            {
                Dictionary<string, string> root = AssetJsonUtil.ParseObject(json);
                int schema = AssetJsonUtil.GetInt(root, "SchemaVersion", 0);
                if (schema <= 0 || schema > SchemaVersion)
                {
                    error = "Unsupported prefab library schema version: " + schema;
                    return false;
                }

                ScenePrefabLibrary result = new ScenePrefabLibrary();
                HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
                List<string> items = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(root, "Prefabs", "[]"));
                for (int i = 0; i < items.Count; i++)
                {
                    if (!ScenePrefabCodec.TryDeserialize(items[i], out ScenePrefab prefab, out error))
                    {
                        return false;
                    }

                    if (!ids.Add(prefab.Id))
                    {
                        error = "Duplicate prefab id in library: " + prefab.Id;
                        return false;
                    }

                    if (!result.Register(prefab, out error))
                    {
                        return false;
                    }
                }

                library = result;
                return true;
            }
            catch (Exception exception)
            {
                error = "Failed to parse prefab library asset: " + exception.Message;
                return false;
            }
        }
    }

    /// <summary>Deterministic codec for reusable animation timeline assets.</summary>
    public static class SceneAnimationTimelineCodec
    {
        /// <summary>Current timeline asset schema version.</summary>
        public const int SchemaVersion = 1;

        /// <summary>Serializes a timeline asset to deterministic JSON.</summary>
        public static string Serialize(SceneAnimationTimeline timeline)
        {
            if (timeline == null)
            {
                throw new ArgumentNullException(nameof(timeline));
            }

            StringBuilder builder = new StringBuilder(512);
            AppendTimeline(builder, timeline);
            return builder.ToString();
        }

        /// <summary>Parses and validates one timeline asset.</summary>
        public static bool TryDeserialize(string json, out SceneAnimationTimeline timeline, out string error)
        {
            timeline = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Timeline asset is empty.";
                return false;
            }

            try
            {
                Dictionary<string, string> root = AssetJsonUtil.ParseObject(json);
                int schema = AssetJsonUtil.GetInt(root, "SchemaVersion", 0);
                if (schema <= 0 || schema > SchemaVersion)
                {
                    error = "Unsupported timeline schema version: " + schema;
                    return false;
                }

                SceneAnimationTimeline result = new SceneAnimationTimeline
                {
                    Id = AssetJsonUtil.GetInt(root, "Id", 0),
                    Name = AssetJsonUtil.GetString(root, "Name", "Timeline"),
                    Duration = AssetJsonUtil.GetFloat(root, "Duration"),
                    LoopMode = AssetJsonUtil.ParseEnum(root, "LoopMode", SceneAnimationLoopMode.Once),
                    Speed = AssetJsonUtil.GetFloat(root, "Speed", 1f)
                };
                if (result.Id <= 0)
                {
                    error = "Timeline id must be positive.";
                    return false;
                }

                List<string> tracks = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(root, "Tracks", "[]"));
                for (int t = 0; t < tracks.Count; t++)
                {
                    Dictionary<string, string> trackData = AssetJsonUtil.ParseObject(tracks[t]);
                    SceneAnimationTrack track = new SceneAnimationTrack
                    {
                        ObjectId = AssetJsonUtil.GetInt(trackData, "ObjectId", 0),
                        Property = AssetJsonUtil.ParseEnum(trackData, "Property", SceneAnimationPropertyKind.Position)
                    };
                    List<string> keys = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(trackData, "Keys", "[]"));
                    for (int k = 0; k < keys.Count; k++)
                    {
                        Dictionary<string, string> keyData = AssetJsonUtil.ParseObject(keys[k]);
                        track.Keys.Add(new SceneAnimationKey
                        {
                            Time = AssetJsonUtil.GetFloat(keyData, "Time"),
                            VectorValue = new Vector2F(
                                AssetJsonUtil.GetFloat(keyData, "VectorX"),
                                AssetJsonUtil.GetFloat(keyData, "VectorY")),
                            ColorValue = new Vector4F(
                                AssetJsonUtil.GetFloat(keyData, "ColorR"),
                                AssetJsonUtil.GetFloat(keyData, "ColorG"),
                                AssetJsonUtil.GetFloat(keyData, "ColorB"),
                                AssetJsonUtil.GetFloat(keyData, "ColorA")),
                            FloatValue = AssetJsonUtil.GetFloat(keyData, "FloatValue"),
                            IntValue = AssetJsonUtil.GetInt(keyData, "IntValue"),
                            BoolValue = AssetJsonUtil.GetBool(keyData, "BoolValue"),
                            Interpolation = AssetJsonUtil.ParseEnum(keyData, "Interpolation",
                                SceneAnimationInterpolation.Linear),
                            TangentIn = AssetJsonUtil.GetFloat(keyData, "TangentIn"),
                            TangentOut = AssetJsonUtil.GetFloat(keyData, "TangentOut")
                        });
                    }

                    result.Tracks.Add(track);
                }

                List<string> events = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(root, "Events", "[]"));
                for (int e = 0; e < events.Count; e++)
                {
                    Dictionary<string, string> eventData = AssetJsonUtil.ParseObject(events[e]);
                    result.Events.Add(new SceneAnimationTimelineEvent
                    {
                        Time = AssetJsonUtil.GetFloat(eventData, "Time"),
                        Name = AssetJsonUtil.GetString(eventData, "Name", "Event"),
                        StringParameter = AssetJsonUtil.GetString(eventData, "StringParameter"),
                        FloatParameter = AssetJsonUtil.GetFloat(eventData, "FloatParameter"),
                        AudioClipId = AssetJsonUtil.GetInt(eventData, "AudioClipId")
                    });
                }

                if (!result.Validate(out error))
                {
                    return false;
                }

                timeline = result;
                return true;
            }
            catch (Exception exception)
            {
                error = "Failed to parse timeline asset: " + exception.Message;
                return false;
            }
        }

        /// <summary>Serializes a list of reusable timeline assets.</summary>
        public static string SerializeLibrary(IReadOnlyList<SceneAnimationTimeline> timelines)
        {
            if (timelines == null)
            {
                throw new ArgumentNullException(nameof(timelines));
            }

            List<SceneAnimationTimeline> sorted = new List<SceneAnimationTimeline>(timelines);
            sorted.Sort((a, b) => a.Id.CompareTo(b.Id));
            StringBuilder builder = new StringBuilder(1024);
            builder.Append('{');
            bool first = true;
            AssetJsonUtil.AppendInt(builder, ref first, "SchemaVersion", SchemaVersion);
            AssetJsonUtil.AppendName(builder, ref first, "Timelines");
            builder.Append('[');
            for (int i = 0; i < sorted.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                AppendTimeline(builder, sorted[i]);
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>Parses a timeline library with unique positive ids.</summary>
        public static bool TryDeserializeLibrary(string json, out List<SceneAnimationTimeline> timelines,
            out string error)
        {
            timelines = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Timeline library is empty.";
                return false;
            }

            try
            {
                Dictionary<string, string> root = AssetJsonUtil.ParseObject(json);
                int schema = AssetJsonUtil.GetInt(root, "SchemaVersion", 0);
                if (schema <= 0 || schema > SchemaVersion)
                {
                    error = "Unsupported timeline library schema version: " + schema;
                    return false;
                }

                List<SceneAnimationTimeline> result = new List<SceneAnimationTimeline>();
                HashSet<int> ids = new HashSet<int>();
                List<string> items = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(root, "Timelines", "[]"));
                for (int i = 0; i < items.Count; i++)
                {
                    if (!TryDeserialize(items[i], out SceneAnimationTimeline timeline, out error))
                    {
                        return false;
                    }

                    if (!ids.Add(timeline.Id))
                    {
                        error = "Duplicate timeline id in library: " + timeline.Id;
                        return false;
                    }

                    result.Add(timeline);
                }

                timelines = result;
                return true;
            }
            catch (Exception exception)
            {
                error = "Failed to parse timeline library: " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Appends the timeline using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="timeline">The timeline</param>
        private static void AppendTimeline(StringBuilder builder, SceneAnimationTimeline timeline)
        {
            builder.Append('{');
            bool first = true;
            AssetJsonUtil.AppendInt(builder, ref first, "SchemaVersion", SchemaVersion);
            AssetJsonUtil.AppendInt(builder, ref first, "Id", timeline.Id);
            AssetJsonUtil.AppendString(builder, ref first, "Name", timeline.Name);
            AssetJsonUtil.AppendFloat(builder, ref first, "Duration", timeline.Duration);
            AssetJsonUtil.AppendString(builder, ref first, "LoopMode", timeline.LoopMode.ToString());
            AssetJsonUtil.AppendFloat(builder, ref first, "Speed", timeline.Speed);
            AssetJsonUtil.AppendName(builder, ref first, "Tracks");
            builder.Append('[');
            for (int t = 0; t < timeline.Tracks.Count; t++)
            {
                if (t > 0)
                {
                    builder.Append(',');
                }

                SceneAnimationTrack track = timeline.Tracks[t];
                builder.Append('{');
                bool tf = true;
                AssetJsonUtil.AppendInt(builder, ref tf, "ObjectId", track.ObjectId);
                AssetJsonUtil.AppendString(builder, ref tf, "Property", track.Property.ToString());
                AssetJsonUtil.AppendName(builder, ref tf, "Keys");
                builder.Append('[');
                for (int k = 0; k < track.Keys.Count; k++)
                {
                    if (k > 0)
                    {
                        builder.Append(',');
                    }

                    SceneAnimationKey key = track.Keys[k];
                    builder.Append('{');
                    bool kf = true;
                    AssetJsonUtil.AppendFloat(builder, ref kf, "Time", key.Time);
                    AssetJsonUtil.AppendFloat(builder, ref kf, "VectorX", key.VectorValue.X);
                    AssetJsonUtil.AppendFloat(builder, ref kf, "VectorY", key.VectorValue.Y);
                    AssetJsonUtil.AppendFloat(builder, ref kf, "ColorR", key.ColorValue.X);
                    AssetJsonUtil.AppendFloat(builder, ref kf, "ColorG", key.ColorValue.Y);
                    AssetJsonUtil.AppendFloat(builder, ref kf, "ColorB", key.ColorValue.Z);
                    AssetJsonUtil.AppendFloat(builder, ref kf, "ColorA", key.ColorValue.W);
                    AssetJsonUtil.AppendFloat(builder, ref kf, "FloatValue", key.FloatValue);
                    AssetJsonUtil.AppendInt(builder, ref kf, "IntValue", key.IntValue);
                    AssetJsonUtil.AppendBool(builder, ref kf, "BoolValue", key.BoolValue);
                    AssetJsonUtil.AppendString(builder, ref kf, "Interpolation", key.Interpolation.ToString());
                    AssetJsonUtil.AppendFloat(builder, ref kf, "TangentIn", key.TangentIn);
                    AssetJsonUtil.AppendFloat(builder, ref kf, "TangentOut", key.TangentOut);
                    builder.Append('}');
                }

                builder.Append("]}");
            }

            builder.Append(']');
            AssetJsonUtil.AppendName(builder, ref first, "Events");
            builder.Append('[');
            for (int e = 0; e < timeline.Events.Count; e++)
            {
                if (e > 0)
                {
                    builder.Append(',');
                }

                SceneAnimationTimelineEvent item = timeline.Events[e];
                builder.Append('{');
                bool ef = true;
                AssetJsonUtil.AppendFloat(builder, ref ef, "Time", item.Time);
                AssetJsonUtil.AppendString(builder, ref ef, "Name", item.Name);
                AssetJsonUtil.AppendString(builder, ref ef, "StringParameter", item.StringParameter);
                AssetJsonUtil.AppendFloat(builder, ref ef, "FloatParameter", item.FloatParameter);
                AssetJsonUtil.AppendInt(builder, ref ef, "AudioClipId", item.AudioClipId);
                builder.Append('}');
            }

            builder.Append("]}");
        }
    }

    /// <summary>Deterministic codec for animator state-machine assets.</summary>
    public static class SceneAnimatorStateMachineCodec
    {
        /// <summary>Current animator asset schema version.</summary>
        public const int SchemaVersion = 1;

        /// <summary>Serializes a state machine definition including typed parameters.</summary>
        public static string Serialize(SceneAnimatorStateMachine machine)
        {
            if (machine == null)
            {
                throw new ArgumentNullException(nameof(machine));
            }

            StringBuilder builder = new StringBuilder(512);
            builder.Append('{');
            bool first = true;
            AssetJsonUtil.AppendInt(builder, ref first, "SchemaVersion", SchemaVersion);
            AssetJsonUtil.AppendString(builder, ref first, "Name", machine.Name);
            AssetJsonUtil.AppendInt(builder, ref first, "MaxTransitionsPerTick", machine.MaxTransitionsPerTick);
            List<SceneAnimatorParameter> parameters = machine.GetParameters();
            AssetJsonUtil.AppendName(builder, ref first, "Parameters");
            builder.Append('[');
            for (int i = 0; i < parameters.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                SceneAnimatorParameter parameter = parameters[i];
                builder.Append('{');
                bool pf = true;
                AssetJsonUtil.AppendString(builder, ref pf, "Name", parameter.Name);
                AssetJsonUtil.AppendString(builder, ref pf, "Kind", parameter.Kind.ToString());
                AssetJsonUtil.AppendBool(builder, ref pf, "BoolValue", parameter.BoolValue);
                AssetJsonUtil.AppendInt(builder, ref pf, "IntValue", parameter.IntValue);
                AssetJsonUtil.AppendFloat(builder, ref pf, "FloatValue", parameter.FloatValue);
                AssetJsonUtil.AppendBool(builder, ref pf, "TriggerValue", parameter.TriggerValue);
                builder.Append('}');
            }

            builder.Append(']');
            AssetJsonUtil.AppendName(builder, ref first, "States");
            builder.Append('[');
            for (int i = 0; i < machine.States.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                SceneAnimatorState state = machine.States[i];
                builder.Append('{');
                bool sf = true;
                AssetJsonUtil.AppendString(builder, ref sf, "Name", state.Name);
                AssetJsonUtil.AppendInt(builder, ref sf, "TimelineId", state.TimelineId);
                AssetJsonUtil.AppendFloat(builder, ref sf, "Speed", state.Speed);
                AssetJsonUtil.AppendFloat(builder, ref sf, "Length", state.Length);
                AssetJsonUtil.AppendBool(builder, ref sf, "IsDefault", state.IsDefault);
                builder.Append('}');
            }

            builder.Append(']');
            AssetJsonUtil.AppendName(builder, ref first, "Transitions");
            builder.Append('[');
            for (int i = 0; i < machine.Transitions.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                SceneAnimatorTransition transition = machine.Transitions[i];
                builder.Append('{');
                bool tf = true;
                AssetJsonUtil.AppendString(builder, ref tf, "FromState", transition.FromState);
                AssetJsonUtil.AppendString(builder, ref tf, "ToState", transition.ToState);
                AssetJsonUtil.AppendFloat(builder, ref tf, "ExitTime", transition.ExitTime);
                AssetJsonUtil.AppendFloat(builder, ref tf, "Duration", transition.Duration);
                AssetJsonUtil.AppendInt(builder, ref tf, "Priority", transition.Priority);
                AssetJsonUtil.AppendBool(builder, ref tf, "ConsumeTriggers", transition.ConsumeTriggers);
                AssetJsonUtil.AppendBool(builder, ref tf, "AllowSelf", transition.AllowSelf);
                AssetJsonUtil.AppendName(builder, ref tf, "Conditions");
                builder.Append('[');
                for (int c = 0; c < transition.Conditions.Count; c++)
                {
                    if (c > 0)
                    {
                        builder.Append(',');
                    }

                    SceneAnimatorCondition condition = transition.Conditions[c];
                    builder.Append('{');
                    bool cf = true;
                    AssetJsonUtil.AppendString(builder, ref cf, "Parameter", condition.Parameter);
                    AssetJsonUtil.AppendString(builder, ref cf, "Mode", condition.Mode.ToString());
                    AssetJsonUtil.AppendBool(builder, ref cf, "BoolValue", condition.BoolValue);
                    AssetJsonUtil.AppendFloat(builder, ref cf, "Threshold", condition.Threshold);
                    builder.Append('}');
                }

                builder.Append("]}");
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>Parses, validates and initializes an animator state-machine asset.</summary>
        public static bool TryDeserialize(string json, out SceneAnimatorStateMachine machine, out string error)
        {
            machine = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Animator asset is empty.";
                return false;
            }

            try
            {
                Dictionary<string, string> root = AssetJsonUtil.ParseObject(json);
                int schema = AssetJsonUtil.GetInt(root, "SchemaVersion", 0);
                if (schema <= 0 || schema > SchemaVersion)
                {
                    error = "Unsupported animator schema version: " + schema;
                    return false;
                }

                SceneAnimatorStateMachine result = new SceneAnimatorStateMachine
                {
                    Name = AssetJsonUtil.GetString(root, "Name", "Animator"),
                    MaxTransitionsPerTick = AssetJsonUtil.GetInt(root, "MaxTransitionsPerTick", 8)
                };
                List<string> parameters = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(root, "Parameters", "[]"));
                for (int i = 0; i < parameters.Count; i++)
                {
                    Dictionary<string, string> data = AssetJsonUtil.ParseObject(parameters[i]);
                    string name = AssetJsonUtil.GetString(data, "Name");
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        error = "Animator parameter at index " + i + " has no name.";
                        return false;
                    }

                    SceneAnimatorParameterKind kind = AssetJsonUtil.ParseEnum(data, "Kind", SceneAnimatorParameterKind.Bool);
                    result.AddParameter(name, kind,
                        AssetJsonUtil.GetBool(data, "BoolValue"),
                        AssetJsonUtil.GetInt(data, "IntValue"),
                        AssetJsonUtil.GetFloat(data, "FloatValue"));
                    if (kind == SceneAnimatorParameterKind.Trigger && AssetJsonUtil.GetBool(data, "TriggerValue"))
                    {
                        result.SetTrigger(name);
                    }
                }

                List<string> states = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(root, "States", "[]"));
                for (int i = 0; i < states.Count; i++)
                {
                    Dictionary<string, string> data = AssetJsonUtil.ParseObject(states[i]);
                    string name = AssetJsonUtil.GetString(data, "Name");
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        error = "Animator state at index " + i + " has no name.";
                        return false;
                    }

                    result.AddState(name,
                        AssetJsonUtil.GetInt(data, "TimelineId"),
                        AssetJsonUtil.GetBool(data, "IsDefault"),
                        AssetJsonUtil.GetFloat(data, "Speed", 1f),
                        AssetJsonUtil.GetFloat(data, "Length", 1f));
                }

                List<string> transitions = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(root, "Transitions", "[]"));
                for (int i = 0; i < transitions.Count; i++)
                {
                    Dictionary<string, string> data = AssetJsonUtil.ParseObject(transitions[i]);
                    SceneAnimatorTransition transition = result.AddTransition(
                        AssetJsonUtil.GetString(data, "FromState"),
                        AssetJsonUtil.GetString(data, "ToState"),
                        AssetJsonUtil.GetInt(data, "Priority"),
                        AssetJsonUtil.GetFloat(data, "Duration"),
                        AssetJsonUtil.GetFloat(data, "ExitTime", -1f));
                    transition.ConsumeTriggers = AssetJsonUtil.GetBool(data, "ConsumeTriggers", true);
                    transition.AllowSelf = AssetJsonUtil.GetBool(data, "AllowSelf");
                    List<string> conditions = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(data, "Conditions", "[]"));
                    for (int c = 0; c < conditions.Count; c++)
                    {
                        Dictionary<string, string> conditionData = AssetJsonUtil.ParseObject(conditions[c]);
                        transition.Conditions.Add(new SceneAnimatorCondition
                        {
                            Parameter = AssetJsonUtil.GetString(conditionData, "Parameter"),
                            Mode = AssetJsonUtil.ParseEnum(conditionData, "Mode", SceneAnimatorConditionMode.If),
                            BoolValue = AssetJsonUtil.GetBool(conditionData, "BoolValue", true),
                            Threshold = AssetJsonUtil.GetFloat(conditionData, "Threshold")
                        });
                    }
                }

                if (!result.Initialize(out error))
                {
                    return false;
                }

                machine = result;
                return true;
            }
            catch (Exception exception)
            {
                error = "Failed to parse animator asset: " + exception.Message;
                return false;
            }
        }
    }

    /// <summary>Deterministic codec for skeleton definitions including bind pose and cutout slots.</summary>
    public static class SceneSkeletonCodec
    {
        /// <summary>Current skeleton asset schema version.</summary>
        public const int SchemaVersion = 1;

        /// <summary>Serializes a skeleton asset to deterministic JSON.</summary>
        public static string Serialize(SceneSkeleton skeleton)
        {
            if (skeleton == null)
            {
                throw new ArgumentNullException(nameof(skeleton));
            }

            StringBuilder builder = new StringBuilder(512);
            builder.Append('{');
            bool first = true;
            AssetJsonUtil.AppendInt(builder, ref first, "SchemaVersion", SchemaVersion);
            AssetJsonUtil.AppendString(builder, ref first, "Name", skeleton.Name);
            AssetJsonUtil.AppendName(builder, ref first, "Bones");
            builder.Append('[');
            for (int i = 0; i < skeleton.Bones.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                AppendBone(builder, skeleton.Bones[i]);
            }

            builder.Append(']');
            AssetJsonUtil.AppendName(builder, ref first, "Slots");
            builder.Append('[');
            for (int i = 0; i < skeleton.Slots.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                SceneSkeletonSlot slot = skeleton.Slots[i];
                builder.Append('{');
                bool sf = true;
                AssetJsonUtil.AppendString(builder, ref sf, "Name", slot.Name);
                AssetJsonUtil.AppendString(builder, ref sf, "Attachment", slot.Attachment);
                AssetJsonUtil.AppendInt(builder, ref sf, "Order", slot.Order);
                AssetJsonUtil.AppendBool(builder, ref sf, "Visible", slot.Visible);
                builder.Append('}');
            }

            builder.Append(']');
            AssetJsonUtil.AppendName(builder, ref first, "BindPose");
            builder.Append('[');
            if (skeleton.HasBindPose)
            {
                for (int i = 0; i < skeleton.Bones.Count; i++)
                {
                    if (i > 0)
                    {
                        builder.Append(',');
                    }

                    if (skeleton.TryGetBindPoseBone(skeleton.Bones[i].Id, out SceneBone bind))
                    {
                        AppendBone(builder, bind);
                    }
                }
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>Parses and validates a skeleton asset; parent order is reconstructed automatically.</summary>
        public static bool TryDeserialize(string json, out SceneSkeleton skeleton, out string error)
        {
            skeleton = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Skeleton asset is empty.";
                return false;
            }

            try
            {
                Dictionary<string, string> root = AssetJsonUtil.ParseObject(json);
                int schema = AssetJsonUtil.GetInt(root, "SchemaVersion", 0);
                if (schema <= 0 || schema > SchemaVersion)
                {
                    error = "Unsupported skeleton schema version: " + schema;
                    return false;
                }

                SceneSkeleton result = new SceneSkeleton
                {
                    Name = AssetJsonUtil.GetString(root, "Name", "Skeleton")
                };
                List<SceneBone> pending = new List<SceneBone>();
                List<string> bones = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(root, "Bones", "[]"));
                for (int i = 0; i < bones.Count; i++)
                {
                    pending.Add(ParseBone(bones[i]));
                }

                while (pending.Count > 0)
                {
                    bool addedAny = false;
                    for (int i = 0; i < pending.Count; i++)
                    {
                        SceneBone bone = pending[i];
                        if (bone.ParentId == 0 || result.FindBone(bone.ParentId) != null)
                        {
                            if (!result.TryAddBone(bone, out error))
                            {
                                return false;
                            }

                            pending.RemoveAt(i);
                            addedAny = true;
                            i--;
                        }
                    }

                    if (!addedAny)
                    {
                        error = "Skeleton bones contain a missing parent or a cycle.";
                        return false;
                    }
                }

                List<string> slots = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(root, "Slots", "[]"));
                for (int i = 0; i < slots.Count; i++)
                {
                    Dictionary<string, string> data = AssetJsonUtil.ParseObject(slots[i]);
                    result.Slots.Add(new SceneSkeletonSlot
                    {
                        Name = AssetJsonUtil.GetString(data, "Name", "Slot"),
                        Attachment = AssetJsonUtil.GetString(data, "Attachment"),
                        Order = AssetJsonUtil.GetInt(data, "Order"),
                        Visible = AssetJsonUtil.GetBool(data, "Visible", true)
                    });
                }

                List<string> bindBones = AssetJsonUtil.SplitArray(AssetJsonUtil.GetString(root, "BindPose", "[]"));
                if (bindBones.Count > 0)
                {
                    for (int i = 0; i < bindBones.Count; i++)
                    {
                        SceneBone bind = ParseBone(bindBones[i]);
                        SceneBone bone = result.FindBone(bind.Id);
                        if (bone == null)
                        {
                            error = "Bind pose references missing bone " + bind.Id + ".";
                            return false;
                        }

                        bone.LocalPosition = bind.LocalPosition;
                        bone.LocalRotation = bind.LocalRotation;
                        bone.LocalScale = bind.LocalScale;
                    }

                    result.CaptureBindPose();
                }

                skeleton = result;
                return true;
            }
            catch (Exception exception)
            {
                error = "Failed to parse skeleton asset: " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Appends the bone using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="bone">The bone</param>
        private static void AppendBone(StringBuilder builder, SceneBone bone)
        {
            builder.Append('{');
            bool first = true;
            AssetJsonUtil.AppendInt(builder, ref first, "Id", bone.Id);
            AssetJsonUtil.AppendString(builder, ref first, "Name", bone.Name);
            AssetJsonUtil.AppendInt(builder, ref first, "ParentId", bone.ParentId);
            AssetJsonUtil.AppendFloat(builder, ref first, "LocalX", bone.LocalPosition.X);
            AssetJsonUtil.AppendFloat(builder, ref first, "LocalY", bone.LocalPosition.Y);
            AssetJsonUtil.AppendFloat(builder, ref first, "LocalRotation", bone.LocalRotation);
            AssetJsonUtil.AppendFloat(builder, ref first, "ScaleX", bone.LocalScale.X);
            AssetJsonUtil.AppendFloat(builder, ref first, "ScaleY", bone.LocalScale.Y);
            AssetJsonUtil.AppendFloat(builder, ref first, "Length", bone.Length);
            builder.Append('}');
        }

        /// <summary>
        /// Parses the bone using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The scene bone</returns>
        private static SceneBone ParseBone(string json)
        {
            Dictionary<string, string> data = AssetJsonUtil.ParseObject(json);
            return new SceneBone
            {
                Id = AssetJsonUtil.GetInt(data, "Id"),
                Name = AssetJsonUtil.GetString(data, "Name", "Bone"),
                ParentId = AssetJsonUtil.GetInt(data, "ParentId"),
                LocalPosition = new Vector2F(
                    AssetJsonUtil.GetFloat(data, "LocalX"),
                    AssetJsonUtil.GetFloat(data, "LocalY")),
                LocalRotation = AssetJsonUtil.GetFloat(data, "LocalRotation"),
                LocalScale = new Vector2F(
                    AssetJsonUtil.GetFloat(data, "ScaleX", 1f),
                    AssetJsonUtil.GetFloat(data, "ScaleY", 1f)),
                Length = AssetJsonUtil.GetFloat(data, "Length", 20f)
            };
        }
    }
}
