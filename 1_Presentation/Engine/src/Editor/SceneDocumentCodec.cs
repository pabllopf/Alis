using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Alis.Core.Aspect.Data.Json;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     AOT-safe JSON codec for <see cref="SceneDocument" />.
    /// </summary>
    public static class SceneDocumentCodec
    {
        /// <summary>
        ///     Serializes a scene document to JSON.
        /// </summary>
        public static string Serialize(SceneDocument scene)
        {
            if (scene == null)
            {
                throw new ArgumentNullException(nameof(scene));
            }

            StringBuilder builder = new StringBuilder(1024);
            builder.Append('{');
            bool first = true;
            AppendString(builder, ref first, "Name", scene.Name);
            AppendFloat(builder, ref first, "WorldWidth", scene.WorldSize.X);
            AppendFloat(builder, ref first, "WorldHeight", scene.WorldSize.Y);
            AppendFloat(builder, ref first, "BackgroundR", scene.BackgroundColor.X);
            AppendFloat(builder, ref first, "BackgroundG", scene.BackgroundColor.Y);
            AppendFloat(builder, ref first, "BackgroundB", scene.BackgroundColor.Z);
            AppendFloat(builder, ref first, "BackgroundA", scene.BackgroundColor.W);
            AppendFloat(builder, ref first, "Gravity", scene.Gravity);
            AppendInt(builder, ref first, "NextId", scene.NextId);
            AppendName(builder, ref first, "Objects");
            builder.Append('[');

            for (int i = 0; i < scene.Objects.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                SerializeObject(builder, scene.Objects[i]);
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>
        ///     Deserializes a scene document from JSON.
        /// </summary>
        public static bool TryDeserialize(string json, out SceneDocument scene)
        {
            scene = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            try
            {
                Dictionary<string, string> root = JsonNativeAot.ParseJsonToDictionary(json);
                SceneDocument document = new SceneDocument
                {
                    Name = GetString(root, "Name", "Untitled Scene"),
                    WorldSize = new Vector2F(
                        GetFloat(root, "WorldWidth", 1280f),
                        GetFloat(root, "WorldHeight", 720f)),
                    BackgroundColor = new Vector4F(
                        GetFloat(root, "BackgroundR", 0.08f),
                        GetFloat(root, "BackgroundG", 0.09f),
                        GetFloat(root, "BackgroundB", 0.11f),
                        GetFloat(root, "BackgroundA", 1f)),
                    Gravity = GetFloat(root, "Gravity", 980f),
                    NextId = GetInt(root, "NextId", 1),
                    Objects = new List<SceneObject>()
                };

                if (root.TryGetValue("Objects", out string objectsRaw) && !string.IsNullOrWhiteSpace(objectsRaw))
                {
                    List<string> objectJson = SplitObjectArray(objectsRaw);
                    for (int i = 0; i < objectJson.Count; i++)
                    {
                        SceneObject sceneObject = DeserializeObject(objectJson[i]);
                        document.Objects.Add(sceneObject);
                        if (sceneObject.Id >= document.NextId)
                        {
                            document.NextId = sceneObject.Id + 1;
                        }
                    }
                }

                scene = document;
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        ///     Deserializes a scene document from JSON, returning a blank scene on failure.
        /// </summary>
        public static SceneDocument Deserialize(string json)
        {
            return TryDeserialize(json, out SceneDocument scene) ? scene : new SceneDocument();
        }

        private static void SerializeObject(StringBuilder builder, SceneObject sceneObject)
        {
            builder.Append('{');
            bool first = true;
            AppendInt(builder, ref first, "Id", sceneObject.Id);
            AppendString(builder, ref first, "Name", sceneObject.Name);
            AppendBool(builder, ref first, "Active", sceneObject.Active);
            AppendBool(builder, ref first, "Visible", sceneObject.Visible);
            AppendBool(builder, ref first, "Locked", sceneObject.Locked);
            AppendInt(builder, ref first, "Layer", sceneObject.Layer);
            AppendInt(builder, ref first, "Order", sceneObject.Order);
            AppendString(builder, ref first, "Shape", sceneObject.Shape.ToString());
            AppendFloat(builder, ref first, "PosX", sceneObject.Position.X);
            AppendFloat(builder, ref first, "PosY", sceneObject.Position.Y);
            AppendFloat(builder, ref first, "Rotation", sceneObject.Rotation);
            AppendFloat(builder, ref first, "ScaleX", sceneObject.Scale.X);
            AppendFloat(builder, ref first, "ScaleY", sceneObject.Scale.Y);
            AppendFloat(builder, ref first, "SizeX", sceneObject.Size.X);
            AppendFloat(builder, ref first, "SizeY", sceneObject.Size.Y);
            AppendFloat(builder, ref first, "ColorR", sceneObject.Color.X);
            AppendFloat(builder, ref first, "ColorG", sceneObject.Color.Y);
            AppendFloat(builder, ref first, "ColorB", sceneObject.Color.Z);
            AppendFloat(builder, ref first, "ColorA", sceneObject.Color.W);
            AppendFloat(builder, ref first, "CornerRadius", sceneObject.CornerRadius);
            AppendBool(builder, ref first, "PhysicsEnabled", sceneObject.PhysicsEnabled);
            AppendBool(builder, ref first, "Static", sceneObject.Static);
            AppendFloat(builder, ref first, "VelX", sceneObject.Velocity.X);
            AppendFloat(builder, ref first, "VelY", sceneObject.Velocity.Y);
            AppendFloat(builder, ref first, "AngularVelocity", sceneObject.AngularVelocity);
            AppendFloat(builder, ref first, "GravityScale", sceneObject.GravityScale);
            AppendFloat(builder, ref first, "Restitution", sceneObject.Restitution);
            AppendFloat(builder, ref first, "Friction", sceneObject.Friction);
            AppendString(builder, ref first, "Tag", sceneObject.Tag);
            builder.Append('}');
        }

        private static SceneObject DeserializeObject(string json)
        {
            Dictionary<string, string> values = JsonNativeAot.ParseJsonToDictionary(json);
            SceneShapeKind shape = SceneShapeKind.Rectangle;
            if (values.TryGetValue("Shape", out string shapeValue) &&
                Enum.TryParse(shapeValue, true, out SceneShapeKind parsedShape))
            {
                shape = parsedShape;
            }

            return new SceneObject
            {
                Id = GetInt(values, "Id", 0),
                Name = GetString(values, "Name", "GameObject"),
                Active = GetBool(values, "Active", true),
                Visible = GetBool(values, "Visible", true),
                Locked = GetBool(values, "Locked", false),
                Layer = GetInt(values, "Layer", 0),
                Order = GetInt(values, "Order", 0),
                Shape = shape,
                Position = new Vector2F(GetFloat(values, "PosX", 0f), GetFloat(values, "PosY", 0f)),
                Rotation = GetFloat(values, "Rotation", 0f),
                Scale = new Vector2F(GetFloat(values, "ScaleX", 1f), GetFloat(values, "ScaleY", 1f)),
                Size = new Vector2F(GetFloat(values, "SizeX", 100f), GetFloat(values, "SizeY", 100f)),
                Color = new Vector4F(
                    GetFloat(values, "ColorR", 0.3f),
                    GetFloat(values, "ColorG", 0.62f),
                    GetFloat(values, "ColorB", 0.92f),
                    GetFloat(values, "ColorA", 1f)),
                CornerRadius = GetFloat(values, "CornerRadius", 0f),
                PhysicsEnabled = GetBool(values, "PhysicsEnabled", false),
                Static = GetBool(values, "Static", false),
                Velocity = new Vector2F(GetFloat(values, "VelX", 0f), GetFloat(values, "VelY", 0f)),
                AngularVelocity = GetFloat(values, "AngularVelocity", 0f),
                GravityScale = GetFloat(values, "GravityScale", 1f),
                Restitution = GetFloat(values, "Restitution", 0.25f),
                Friction = GetFloat(values, "Friction", 0.5f),
                Tag = GetString(values, "Tag", "Untagged")
            };
        }

        private static List<string> SplitObjectArray(string raw)
        {
            List<string> result = new List<string>();
            string text = raw.Trim();
            int open = text.IndexOf('[');
            int close = text.LastIndexOf(']');
            if (open < 0 || close <= open)
            {
                return result;
            }

            text = text.Substring(open + 1, close - open - 1);
            int depth = 0;
            int objectStart = -1;
            bool inString = false;
            bool escaped = false;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (inString)
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (c == '\\')
                    {
                        escaped = true;
                    }
                    else if (c == '"')
                    {
                        inString = false;
                    }

                    continue;
                }

                if (c == '"')
                {
                    inString = true;
                }
                else if (c == '{')
                {
                    if (depth == 0)
                    {
                        objectStart = i;
                    }

                    depth++;
                }
                else if (c == '}')
                {
                    if (depth > 0)
                    {
                        depth--;
                        if (depth == 0 && objectStart >= 0)
                        {
                            result.Add(text.Substring(objectStart, i - objectStart + 1));
                            objectStart = -1;
                        }
                    }
                }
                else if (c == '[')
                {
                    depth++;
                }
                else if (c == ']' && depth > 0)
                {
                    depth--;
                }
            }

            return result;
        }

        private static void AppendName(StringBuilder builder, ref bool first, string name)
        {
            if (!first)
            {
                builder.Append(',');
            }

            first = false;
            builder.Append('"').Append(name).Append("\":");
        }

        private static void AppendString(StringBuilder builder, ref bool first, string name, string value)
        {
            AppendName(builder, ref first, name);
            builder.Append('"');
            AppendEscaped(builder, value ?? string.Empty);
            builder.Append('"');
        }

        private static void AppendFloat(StringBuilder builder, ref bool first, string name, float value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        private static void AppendInt(StringBuilder builder, ref bool first, string name, int value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        private static void AppendBool(StringBuilder builder, ref bool first, string name, bool value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value ? "true" : "false");
        }

        private static void AppendEscaped(StringBuilder builder, string value)
        {
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '\\': builder.Append("\\\\"); break;
                    case '"': builder.Append("\\\""); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '\t': builder.Append("\\t"); break;
                    default:
                        if (c < 32)
                        {
                            builder.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(c);
                        }

                        break;
                }
            }
        }

        private static string GetString(Dictionary<string, string> values, string key, string fallback) =>
            values.TryGetValue(key, out string value) && value != null ? value : fallback;

        private static float GetFloat(Dictionary<string, string> values, string key, float fallback)
        {
            if (values.TryGetValue(key, out string value) &&
                float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
            {
                return parsed;
            }

            return fallback;
        }

        private static int GetInt(Dictionary<string, string> values, string key, int fallback)
        {
            if (values.TryGetValue(key, out string value) &&
                int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                return parsed;
            }

            return fallback;
        }

        private static bool GetBool(Dictionary<string, string> values, string key, bool fallback)
        {
            if (values.TryGetValue(key, out string value) &&
                bool.TryParse(value, out bool parsed))
            {
                return parsed;
            }

            return fallback;
        }
    }
}
