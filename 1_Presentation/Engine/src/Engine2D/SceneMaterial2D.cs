using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Alis.Core.Aspect.Data.Json;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Blend mode supported by a 2D material.</summary>
    public enum SceneMaterialBlendMode2D
    {
        /// <summary>
        /// The opaque scene material blend mode
        /// </summary>
        Opaque,
        /// <summary>
        /// The alpha scene material blend mode
        /// </summary>
        Alpha,
        /// <summary>
        /// The additive scene material blend mode
        /// </summary>
        Additive,
        /// <summary>
        /// The multiply scene material blend mode
        /// </summary>
        Multiply
    }

    /// <summary>
    ///     Serializable 2D material description. Built-in shader ids are <c>unlit</c>,
    ///     <c>sprite-lit</c>, <c>outline</c> and <c>dissolve</c>; renderers can also consume custom
    ///     shader ids via capability fallbacks while retaining tint, opacity and property data.
    /// </summary>
    public sealed class SceneMaterial2D
    {
        /// <summary>Gets or sets the unique material identifier (0 is reserved for no material).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the material display name.</summary>
        public string Name { get; set; } = "Material";

        /// <summary>Gets or sets the shader identifier.</summary>
        public string Shader { get; set; } = "unlit";

        /// <summary>Gets or sets the blend mode.</summary>
        public SceneMaterialBlendMode2D BlendMode { get; set; } = SceneMaterialBlendMode2D.Alpha;

        /// <summary>Gets or sets the material tint multiplied with the object color.</summary>
        public Vector4F Tint { get; set; } = new Vector4F(1f, 1f, 1f, 1f);

        /// <summary>Gets or sets the material opacity multiplier in 0..1.</summary>
        public float Opacity { get; set; } = 1f;

        /// <summary>Gets or sets the alpha cutoff in 0..1. Zero disables clipping.</summary>
        public float AlphaCutoff { get; set; }

        /// <summary>Gets or sets an optional texture path override.</summary>
        public string TexturePath { get; set; } = string.Empty;

        /// <summary>Gets the named scalar shader properties.</summary>
        public Dictionary<string, float> FloatProperties { get; } = new Dictionary<string, float>(StringComparer.Ordinal);

        /// <summary>Sets a scalar property, normalizing its name.</summary>
        public void SetFloat(string name, float value)
        {
            string key = NormalizePropertyName(name);
            if (key.Length == 0)
            {
                return;
            }

            FloatProperties[key] = float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;
        }

        /// <summary>Gets a scalar property or returns the supplied fallback.</summary>
        public float GetFloat(string name, float fallback = 0f)
        {
            string key = NormalizePropertyName(name);
            return key.Length > 0 && FloatProperties.TryGetValue(key, out float value) ? value : fallback;
        }

        /// <summary>Removes a scalar property.</summary>
        public bool RemoveFloat(string name)
        {
            string key = NormalizePropertyName(name);
            return key.Length > 0 && FloatProperties.Remove(key);
        }

        /// <summary>Normalizes identifiers, shader id, tint, opacity and cutoff ranges.</summary>
        public void Normalize()
        {
            if (Id < 0)
            {
                Id = 0;
            }

            Name = string.IsNullOrWhiteSpace(Name) ? "Material" : Name.Trim();
            Shader = string.IsNullOrWhiteSpace(Shader) ? "unlit" : Shader.Trim().ToLowerInvariant();
            Tint = new Vector4F(
                Clamp01(Tint.X),
                Clamp01(Tint.Y),
                Clamp01(Tint.Z),
                Clamp01(Tint.W));
            Opacity = Clamp01(Opacity);
            AlphaCutoff = Clamp01(AlphaCutoff);
            TexturePath = (TexturePath ?? string.Empty).Replace('\\', '/').Trim();
            List<string> nullOrInvalid = null;
            foreach (KeyValuePair<string, float> pair in FloatProperties)
            {
                string key = NormalizePropertyName(pair.Key);
                if (key.Length == 0 || string.Equals(key, pair.Key, StringComparison.Ordinal) == false ||
                    float.IsNaN(pair.Value) || float.IsInfinity(pair.Value))
                {
                    if (nullOrInvalid == null)
                    {
                        nullOrInvalid = new List<string>();
                    }

                    nullOrInvalid.Add(pair.Key);
                }
            }

            if (nullOrInvalid != null)
            {
                for (int i = 0; i < nullOrInvalid.Count; i++)
                {
                    float value = FloatProperties[nullOrInvalid[i]];
                    FloatProperties.Remove(nullOrInvalid[i]);
                    string key = NormalizePropertyName(nullOrInvalid[i]);
                    if (key.Length > 0)
                    {
                        FloatProperties[key] = float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;
                    }
                }
            }
        }

        /// <summary>Validates the material and returns diagnostics.</summary>
        public bool Validate(out string error)
        {
            error = string.Empty;
            if (Id <= 0)
            {
                error = "Material id must be positive.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(Name))
            {
                error = "Material name is required.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(Shader))
            {
                error = "Material shader is required.";
                return false;
            }

            if (!IsUnitRange(Tint.X) || !IsUnitRange(Tint.Y) || !IsUnitRange(Tint.Z) || !IsUnitRange(Tint.W) ||
                !IsUnitRange(Opacity) || !IsUnitRange(AlphaCutoff))
            {
                error = "Material color and opacity values must be finite and within 0..1.";
                return false;
            }

            foreach (KeyValuePair<string, float> pair in FloatProperties)
            {
                if (string.IsNullOrWhiteSpace(pair.Key) || float.IsNaN(pair.Value) || float.IsInfinity(pair.Value))
                {
                    error = "Material float properties must have finite names and values.";
                    return false;
                }
            }

            return true;
        }

        /// <summary>Returns whether a material scalar is finite and inside the inclusive 0..1 range.</summary>
        private static bool IsUnitRange(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f && value <= 1f;
        }

        /// <summary>Multiplies an object tint by this material's tint and opacity.</summary>
        public Vector4F ApplyToColor(Vector4F objectColor)
        {
            return new Vector4F(
                Clamp01(objectColor.X * Tint.X),
                Clamp01(objectColor.Y * Tint.Y),
                Clamp01(objectColor.Z * Tint.Z),
                Clamp01(objectColor.W * Tint.W * Opacity));
        }

        /// <summary>Creates a deep copy of this material.</summary>
        public SceneMaterial2D Clone()
        {
            SceneMaterial2D copy = new SceneMaterial2D
            {
                Id = Id,
                Name = Name,
                Shader = Shader,
                BlendMode = BlendMode,
                Tint = Tint,
                Opacity = Opacity,
                AlphaCutoff = AlphaCutoff,
                TexturePath = TexturePath
            };
            foreach (KeyValuePair<string, float> pair in FloatProperties)
            {
                copy.FloatProperties[pair.Key] = pair.Value;
            }

            return copy;
        }

        /// <summary>
        /// Normalizes the property name using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The string</returns>
        internal static string NormalizePropertyName(string name)
        {
            return string.IsNullOrWhiteSpace(name) ? string.Empty : name.Trim();
        }

        /// <summary>
        /// Clamps the 01 using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        private static float Clamp01(float value)
        {
            if (float.IsNaN(value) || value <= 0f)
            {
                return 0f;
            }

            return value >= 1f ? 1f : value;
        }
    }

    /// <summary>Collection of materials available to one scene or reusable asset.</summary>
    public sealed class SceneMaterialLibrary
    {
        /// <summary>Gets the material list.</summary>
        public List<SceneMaterial2D> Materials { get; } = new List<SceneMaterial2D>();

        /// <summary>Creates a library with the built-in 2D materials.</summary>
        public static SceneMaterialLibrary CreateDefault()
        {
            SceneMaterialLibrary library = new SceneMaterialLibrary();
            library.AddOrUpdate(new SceneMaterial2D
            {
                Id = 1,
                Name = "Unlit Default",
                Shader = "unlit",
                BlendMode = SceneMaterialBlendMode2D.Alpha
            });
            library.AddOrUpdate(new SceneMaterial2D
            {
                Id = 2,
                Name = "Sprite Lit",
                Shader = "sprite-lit",
                BlendMode = SceneMaterialBlendMode2D.Alpha
            });
            library.AddOrUpdate(new SceneMaterial2D
            {
                Id = 3,
                Name = "Additive",
                Shader = "unlit",
                BlendMode = SceneMaterialBlendMode2D.Additive
            });
            library.AddOrUpdate(new SceneMaterial2D
            {
                Id = 4,
                Name = "Multiply",
                Shader = "unlit",
                BlendMode = SceneMaterialBlendMode2D.Multiply
            });
            return library;
        }

        /// <summary>Finds a material by identifier.</summary>
        public SceneMaterial2D Find(int id)
        {
            if (id <= 0)
            {
                return null;
            }

            for (int i = 0; i < Materials.Count; i++)
            {
                if (Materials[i] != null && Materials[i].Id == id)
                {
                    return Materials[i];
                }
            }

            return null;
        }

        /// <summary>Finds a material by case-insensitive name.</summary>
        public SceneMaterial2D FindByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            for (int i = 0; i < Materials.Count; i++)
            {
                if (Materials[i] != null &&
                    string.Equals(Materials[i].Name, name.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return Materials[i];
                }
            }

            return null;
        }

        /// <summary>Adds a material or replaces an existing one with the same id.</summary>
        public bool AddOrUpdate(SceneMaterial2D material) => AddOrUpdate(material, out _);

        /// <summary>Adds a material or replaces an existing one with the same id.</summary>
        public bool AddOrUpdate(SceneMaterial2D material, out string error)
        {
            error = string.Empty;
            if (material == null)
            {
                error = "Material is required.";
                return false;
            }

            material.Normalize();
            if (!material.Validate(out error))
            {
                return false;
            }

            SceneMaterial2D existing = Find(material.Id);
            if (existing != null)
            {
                Materials[Materials.IndexOf(existing)] = material.Clone();
            }
            else
            {
                Materials.Add(material.Clone());
            }

            Materials.Sort((a, b) => a.Id.CompareTo(b.Id));
            return true;
        }

        /// <summary>Removes a material by identifier.</summary>
        public bool Remove(int id)
        {
            for (int i = 0; i < Materials.Count; i++)
            {
                if (Materials[i] != null && Materials[i].Id == id)
                {
                    Materials.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Returns the next free positive material identifier.</summary>
        public int NextId()
        {
            int max = 0;
            for (int i = 0; i < Materials.Count; i++)
            {
                if (Materials[i] != null && Materials[i].Id > max)
                {
                    max = Materials[i].Id;
                }
            }

            return max + 1;
        }

        /// <summary>Validates all materials for duplicate ids and names and invalid values.</summary>
        public bool Validate(out string error)
        {
            error = string.Empty;
            HashSet<int> ids = new HashSet<int>();
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < Materials.Count; i++)
            {
                SceneMaterial2D material = Materials[i];
                if (material == null)
                {
                    error = "Material library contains a null entry.";
                    return false;
                }

                if (!material.Validate(out error))
                {
                    return false;
                }

                if (!ids.Add(material.Id))
                {
                    error = "Duplicate material id: " + material.Id.ToString(CultureInfo.InvariantCulture) + ".";
                    return false;
                }

                if (!names.Add(material.Name))
                {
                    error = "Duplicate material name: " + material.Name + ".";
                    return false;
                }
            }

            return true;
        }

        /// <summary>Creates a deep copy of the library.</summary>
        public SceneMaterialLibrary Clone()
        {
            SceneMaterialLibrary copy = new SceneMaterialLibrary();
            for (int i = 0; i < Materials.Count; i++)
            {
                if (Materials[i] != null)
                {
                    copy.Materials.Add(Materials[i].Clone());
                }
            }

            return copy;
        }
    }

    /// <summary>Deterministic AOT-safe JSON codec for <see cref="SceneMaterialLibrary" />.</summary>
    public static class SceneMaterialLibraryCodec
    {
        /// <summary>Current schema version.</summary>
        public const int SchemaVersion = 1;

        /// <summary>Serializes a material library to canonical JSON.</summary>
        public static string Serialize(SceneMaterialLibrary library)
        {
            if (library == null)
            {
                throw new ArgumentNullException(nameof(library));
            }

            StringBuilder builder = new StringBuilder(256);
            builder.Append("{\"SchemaVersion\":").Append(SchemaVersion.ToString(CultureInfo.InvariantCulture))
                .Append(",\"Materials\":");
            AppendArray(builder, library);
            builder.Append('}');
            return builder.ToString();
        }

        /// <summary>Serializes only the canonical material array.</summary>
        public static string SerializeArray(SceneMaterialLibrary library)
        {
            StringBuilder builder = new StringBuilder(256);
            AppendArray(builder, library ?? new SceneMaterialLibrary());
            return builder.ToString();
        }

        /// <summary>Deserializes a material library from JSON.</summary>
        public static bool TryDeserialize(string json, out SceneMaterialLibrary library, out string error)
        {
            library = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Material library JSON is empty.";
                return false;
            }

            try
            {
                Dictionary<string, string> root = JsonNativeAot.ParseJsonToDictionary(json);
                int version = GetInt(root, "SchemaVersion", 1);
                if (version <= 0 || version > SchemaVersion)
                {
                    error = "Unsupported material library schema version: " +
                            version.ToString(CultureInfo.InvariantCulture) + ".";
                    return false;
                }

                if (!root.TryGetValue("Materials", out string materialsRaw) ||
                    !TryParseArray(materialsRaw, out SceneMaterialLibrary parsed, out error))
                {
                    return false;
                }

                if (!parsed.Validate(out error))
                {
                    return false;
                }

                library = parsed;
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not parse material library: " + exception.Message;
                return false;
            }
        }

        /// <summary>Deserializes a canonical material array.</summary>
        public static bool TryDeserializeArray(string raw, out SceneMaterialLibrary library, out string error)
        {
            if (!TryParseArray(raw, out library, out error))
            {
                return false;
            }

            return library.Validate(out error);
        }

        /// <summary>
        /// Appends the array using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="library">The library</param>
        private static void AppendArray(StringBuilder builder, SceneMaterialLibrary library)
        {
            builder.Append('[');
            List<SceneMaterial2D> ordered = new List<SceneMaterial2D>(library.Materials);
            ordered.Sort((a, b) =>
            {
                int left = a != null ? a.Id : 0;
                int right = b != null ? b.Id : 0;
                return left.CompareTo(right);
            });
            bool first = true;
            for (int i = 0; i < ordered.Count; i++)
            {
                SceneMaterial2D material = ordered[i];
                if (material == null)
                {
                    continue;
                }

                if (!first)
                {
                    builder.Append(',');
                }

                first = false;
                AppendMaterial(builder, material);
            }

            builder.Append(']');
        }

        /// <summary>
        /// Appends the material using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="material">The material</param>
        private static void AppendMaterial(StringBuilder builder, SceneMaterial2D material)
        {
            builder.Append('{');
            bool first = true;
            AppendInt(builder, ref first, "Id", material.Id);
            AppendString(builder, ref first, "Name", material.Name);
            AppendString(builder, ref first, "Shader", material.Shader);
            AppendString(builder, ref first, "BlendMode", material.BlendMode.ToString());
            AppendFloat(builder, ref first, "TintR", material.Tint.X);
            AppendFloat(builder, ref first, "TintG", material.Tint.Y);
            AppendFloat(builder, ref first, "TintB", material.Tint.Z);
            AppendFloat(builder, ref first, "TintA", material.Tint.W);
            AppendFloat(builder, ref first, "Opacity", material.Opacity);
            AppendFloat(builder, ref first, "AlphaCutoff", material.AlphaCutoff);
            AppendString(builder, ref first, "TexturePath", material.TexturePath ?? string.Empty);
            AppendName(builder, ref first, "Floats");
            builder.Append('[');
            List<KeyValuePair<string, float>> floats = new List<KeyValuePair<string, float>>(material.FloatProperties);
            floats.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
            for (int i = 0; i < floats.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append('{');
                bool floatFirst = true;
                AppendString(builder, ref floatFirst, "Name", floats[i].Key);
                AppendFloat(builder, ref floatFirst, "Value", floats[i].Value);
                builder.Append('}');
            }

            builder.Append("]}");
        }

        /// <summary>
        /// Tries the parse array using the specified raw
        /// </summary>
        /// <param name="raw">The raw</param>
        /// <param name="library">The library</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool TryParseArray(string raw, out SceneMaterialLibrary library, out string error)
        {
            library = new SceneMaterialLibrary();
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return true;
            }

            try
            {
                List<string> materialJson = SplitObjectArray(raw);
                for (int i = 0; i < materialJson.Count; i++)
                {
                    Dictionary<string, string> values = JsonNativeAot.ParseJsonToDictionary(materialJson[i]);
                    SceneMaterial2D material = new SceneMaterial2D
                    {
                        Id = GetInt(values, "Id", 0),
                        Name = GetString(values, "Name", "Material"),
                        Shader = GetString(values, "Shader", "unlit"),
                        Tint = new Vector4F(
                            GetFloat(values, "TintR", 1f),
                            GetFloat(values, "TintG", 1f),
                            GetFloat(values, "TintB", 1f),
                            GetFloat(values, "TintA", 1f)),
                        Opacity = GetFloat(values, "Opacity", 1f),
                        AlphaCutoff = GetFloat(values, "AlphaCutoff", 0f),
                        TexturePath = GetString(values, "TexturePath", string.Empty)
                    };
                    if (Enum.TryParse(GetString(values, "BlendMode", "Alpha"), true,
                            out SceneMaterialBlendMode2D blendMode))
                    {
                        material.BlendMode = blendMode;
                    }

                    if (values.TryGetValue("Floats", out string floatsRaw) &&
                        !string.IsNullOrWhiteSpace(floatsRaw))
                    {
                        List<string> floatJson = SplitObjectArray(floatsRaw);
                        for (int f = 0; f < floatJson.Count; f++)
                        {
                            Dictionary<string, string> floatValues = JsonNativeAot.ParseJsonToDictionary(floatJson[f]);
                            string name = GetString(floatValues, "Name", string.Empty);
                            float value = GetFloat(floatValues, "Value", 0f);
                            material.SetFloat(name, value);
                        }
                    }

                    material.Normalize();
                    if (!material.Validate(out error))
                    {
                        return false;
                    }

                    SceneMaterial2D existing = library.Find(material.Id);
                    if (existing != null)
                    {
                        library.Materials[library.Materials.IndexOf(existing)] = material;
                    }
                    else
                    {
                        library.Materials.Add(material);
                    }
                }

                library.Materials.Sort((a, b) => a.Id.CompareTo(b.Id));
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not parse material array: " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Splits the object array using the specified raw
        /// </summary>
        /// <param name="raw">The raw</param>
        /// <returns>The result</returns>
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
            builder.Append('"').Append(Escape(name)).Append("\":");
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
            builder.Append('"').Append(Escape(value)).Append('"');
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
            if (!first)
            {
                builder.Append(',');
            }

            first = false;
            builder.Append('"').Append(name).Append("\":").Append(value.ToString(CultureInfo.InvariantCulture));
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
            if (!first)
            {
                builder.Append(',');
            }

            first = false;
            builder.Append('"').Append(name).Append("\":")
                .Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Escapes the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string Escape(string value)
        {
            string source = value ?? string.Empty;
            StringBuilder builder = new StringBuilder(source.Length + 8);
            for (int i = 0; i < source.Length; i++)
            {
                char c = source[i];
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
                        builder.Append(c);
                        break;
                }
            }

            return builder.ToString();
        }

        /// <summary>
        /// Gets the string using the specified values
        /// </summary>
        /// <param name="values">The values</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The string</returns>
        private static string GetString(Dictionary<string, string> values, string key, string fallback)
        {
            return values.TryGetValue(key, out string value) && value != null ? value : fallback;
        }

        /// <summary>
        /// Gets the int using the specified values
        /// </summary>
        /// <param name="values">The values</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The int</returns>
        private static int GetInt(Dictionary<string, string> values, string key, int fallback)
        {
            return values.TryGetValue(key, out string value) &&
                   int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
                ? parsed
                : fallback;
        }

        /// <summary>
        /// Gets the float using the specified values
        /// </summary>
        /// <param name="values">The values</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The float</returns>
        private static float GetFloat(Dictionary<string, string> values, string key, float fallback)
        {
            return values.TryGetValue(key, out string value) &&
                   float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)
                ? parsed
                : fallback;
        }
    }
}
