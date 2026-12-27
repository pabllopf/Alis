using System;
using System.Collections.Generic;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     A named string property belonging to a user-defined scene component.
    /// </summary>
    public sealed class SceneCustomComponentProperty
    {
        /// <summary>Gets or sets the property display name.</summary>
        public string Name { get; set; } = "Property";

        /// <summary>Gets or sets the property value as editable text.</summary>
        public string Value { get; set; } = string.Empty;

        /// <summary>Creates a deep copy of the property.</summary>
        public SceneCustomComponentProperty Clone() => new SceneCustomComponentProperty
        {
            Name = Name,
            Value = Value
        };
    }

    /// <summary>
    ///     A user-defined component attached to a scene object. Unlike the built-in optional
    ///     <see cref="SceneComponentKind" /> capabilities, custom components are created by name
    ///     with any list of editable string properties and can be added or removed per object.
    /// </summary>
    public sealed class SceneCustomComponent
    {
        /// <summary>Maximum supported custom component name length.</summary>
        public const int MaxNameLength = 64;

        /// <summary>Maximum supported custom property name length.</summary>
        public const int MaxPropertyNameLength = 64;

        /// <summary>Gets or sets the stable identifier within the owning scene object.</summary>
        public int LocalId { get; set; }

        /// <summary>Gets or sets the user-defined component name/type.</summary>
        public string Name { get; set; } = "Custom Component";

        /// <summary>Gets or sets whether the component is enabled.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Gets or sets the editable properties attached to this component instance.</summary>
        public List<SceneCustomComponentProperty> Properties { get; set; } =
            new List<SceneCustomComponentProperty>();

        /// <summary>Normalizes custom component names by trimming and enforcing the length limit.</summary>
        public static string NormalizeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            string trimmed = name.Trim();
            return trimmed.Length > MaxNameLength ? trimmed.Substring(0, MaxNameLength) : trimmed;
        }

        /// <summary>Normalizes property names by trimming and enforcing the length limit.</summary>
        public static string NormalizePropertyName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            string trimmed = name.Trim();
            return trimmed.Length > MaxPropertyNameLength ? trimmed.Substring(0, MaxPropertyNameLength) : trimmed;
        }

        /// <summary>Returns whether a property with the supplied name exists.</summary>
        public bool HasProperty(string name) => FindProperty(name) != null;

        /// <summary>Finds a property by case-insensitive name, or null.</summary>
        public SceneCustomComponentProperty FindProperty(string name)
        {
            string normalized = NormalizePropertyName(name);
            if (normalized.Length == 0 || Properties == null)
            {
                return null;
            }

            for (int i = 0; i < Properties.Count; i++)
            {
                SceneCustomComponentProperty property = Properties[i];
                if (property != null && string.Equals(property.Name, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    return property;
                }
            }

            return null;
        }

        /// <summary>Gets a property value, or the fallback when the property is missing.</summary>
        public string GetProperty(string name, string fallback = "")
        {
            SceneCustomComponentProperty property = FindProperty(name);
            return property != null ? property.Value ?? string.Empty : fallback ?? string.Empty;
        }

        /// <summary>Adds or updates a property value. Returns true when the property was added or changed.</summary>
        public bool SetProperty(string name, string value)
        {
            string normalized = NormalizePropertyName(name);
            if (normalized.Length == 0)
            {
                return false;
            }

            if (Properties == null)
            {
                Properties = new List<SceneCustomComponentProperty>();
            }

            string updatedValue = value ?? string.Empty;
            SceneCustomComponentProperty property = FindProperty(normalized);
            if (property != null)
            {
                if (string.Equals(property.Value ?? string.Empty, updatedValue, StringComparison.Ordinal))
                {
                    return false;
                }

                property.Value = updatedValue;
                return true;
            }

            Properties.Add(new SceneCustomComponentProperty {Name = normalized, Value = updatedValue});
            return true;
        }

        /// <summary>Removes a property by case-insensitive name.</summary>
        public bool RemoveProperty(string name)
        {
            SceneCustomComponentProperty property = FindProperty(name);
            return property != null && Properties.Remove(property);
        }

        /// <summary>Creates a deep copy of the custom component.</summary>
        public SceneCustomComponent Clone()
        {
            SceneCustomComponent clone = new SceneCustomComponent
            {
                LocalId = LocalId,
                Name = Name,
                Enabled = Enabled,
                Properties = new List<SceneCustomComponentProperty>(Properties != null ? Properties.Count : 0)
            };
            if (Properties != null)
            {
                for (int i = 0; i < Properties.Count; i++)
                {
                    if (Properties[i] != null)
                    {
                        clone.Properties.Add(Properties[i].Clone());
                    }
                }
            }

            return clone;
        }
    }
}
