// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GeneralSetting.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Data.Json;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Ecs.Components.Ui;

namespace Alis.Core.Ecs.Systems.Configuration.General
{
    /// <summary>
    ///     The general setting class
    /// </summary>
    /// <seealso cref="IGeneralSetting" />
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct GeneralSetting(
        bool debug,
        string name,
        string description,
        string version,
        string author,
        string license,
        string icon,
        bool showAlisBanner = true,
        Color? alisBannerBackgroundColor = null,
        Color? alisBannerForegroundColor = null,
        float? alisBannerDuration = null) : IGeneralSetting, IJsonSerializable, IJsonDesSerializable<GeneralSetting>
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="GeneralSetting" /> class with default values.
        /// </summary>
        public GeneralSetting() : this(false, "Default Name", "Default Description", "0.0.0",
            "Pablo Perdomo Falcón", "GPL-3.0 license", "app.ico", true)
        {
        }

        /// <summary>
        ///     Gets or sets the value of the debug
        /// </summary>
        public bool Debug { get; set; } = debug;

        /// <summary>
        ///     Gets or sets the value of the name
        /// </summary>
        public string Name { get; set; } = name;

        /// <summary>
        ///     Gets or sets the value of the description
        /// </summary>
        public string Description { get; set; } = description;

        /// <summary>
        ///     Gets or sets the value of the version
        /// </summary>
        public string Version { get; set; } = version;

        /// <summary>
        ///     Gets or sets the value of the author
        /// </summary>
        public string Author { get; set; } = author;

        /// <summary>
        ///     Gets or sets the value of the license
        /// </summary>
        public string License { get; set; } = license;

        /// <summary>
        ///     Gets or sets the value of the icon
        /// </summary>
        public string Icon { get; set; } = icon;

        /// <summary>
        ///     Gets or sets whether the Alis launch splash is displayed.
        ///     Enabled by default.
        /// </summary>
        public bool ShowAlisBanner { get; set; } = showAlisBanner;

        /// <summary>
        ///     Gets or sets the full-screen background color of the Alis launch splash.
        ///     Black by default.
        /// </summary>
        public Color AlisBannerBackgroundColor { get; set; } = alisBannerBackgroundColor ?? Color.Black;

        /// <summary>
        ///     Gets or sets the color of the Alis logo and wordmark in the launch splash.
        ///     White by default.
        /// </summary>
        public Color AlisBannerForegroundColor { get; set; } = alisBannerForegroundColor ?? Color.White;

        /// <summary>
        ///     Gets or sets how long the Alis launch splash remains visible in seconds.
        ///     Three seconds by default.
        /// </summary>
        public float AlisBannerDuration { get; set; } = alisBannerDuration ?? AlisBanner.DefaultDuration;

        /// <summary>
        ///     Ons the save
        /// </summary>
        internal void OnSave() => JsonNativeAot.SerializeToFile(this, nameof(GeneralSetting), "Data");

        /// <summary>
        ///     Ons the load
        /// </summary>
        /// <returns>The general setting</returns>
        internal static GeneralSetting OnLoad() => JsonNativeAot.DeserializeFromFile<GeneralSetting>(nameof(GeneralSetting), "Data");

        /// <summary>
        ///     Gets the serializable properties
        /// </summary>
        /// <returns>An enumerable of string property name and string value</returns>
        IEnumerable<(string PropertyName, string Value)> IJsonSerializable.GetSerializableProperties()
        {
            yield return (nameof(Debug), Debug.ToString());
            yield return (nameof(Name), Name);
            yield return (nameof(Description), Description);
            yield return (nameof(Version), Version);
            yield return (nameof(Author), Author);
            yield return (nameof(License), License);
            yield return (nameof(Icon), Icon);
            yield return (nameof(ShowAlisBanner), ShowAlisBanner.ToString());
            yield return (nameof(AlisBannerBackgroundColor), FormatColor(AlisBannerBackgroundColor));
            yield return (nameof(AlisBannerForegroundColor), FormatColor(AlisBannerForegroundColor));
            yield return (nameof(AlisBannerDuration), AlisBannerDuration.ToString("R", CultureInfo.InvariantCulture));
        }

        /// <summary>
        ///     Creates the from properties using the specified properties
        /// </summary>
        /// <param name="properties">The properties</param>
        /// <returns>The general setting</returns>
        GeneralSetting IJsonDesSerializable<GeneralSetting>.CreateFromProperties(Dictionary<string, string> properties) => new GeneralSetting(
            properties.TryGetValue(nameof(Debug), out string debugValue) && bool.TryParse(debugValue, out bool debugValueLocal) && debugValueLocal,
            properties.TryGetValue(nameof(Name), out string nameValue) ? nameValue : "Default Name",
            properties.TryGetValue(nameof(Description), out string descriptionValue) ? descriptionValue : "Default Description",
            properties.TryGetValue(nameof(Version), out string versionValue) ? versionValue : "0.0.0",
            properties.TryGetValue(nameof(Author), out string authorValue) ? authorValue : "Pablo Perdomo Falcón",
            properties.TryGetValue(nameof(License), out string licenseValue) ? licenseValue : "GPL-3.0 license",
            properties.TryGetValue(nameof(Icon), out string iconValue) ? iconValue : "app.jpeg",
            ParseShowAlisBanner(properties),
            ParseColor(properties, nameof(AlisBannerBackgroundColor), Color.Black),
            ParseColor(properties, nameof(AlisBannerForegroundColor), Color.White),
            ParseDuration(properties, nameof(AlisBannerDuration), AlisBanner.DefaultDuration)
        );

        /// <summary>
        ///     Parses the persisted banner visibility flag, defaulting to enabled when absent or invalid.
        /// </summary>
        /// <param name="properties">Deserialized property table.</param>
        /// <returns>The parsed banner visibility flag.</returns>
        private static bool ParseShowAlisBanner(Dictionary<string, string> properties)
        {
            if (!properties.TryGetValue(nameof(ShowAlisBanner), out string value))
            {
                return true;
            }

            return !bool.TryParse(value, out bool parsed) || parsed;
        }

        /// <summary>
        ///     Serializes a color as comma-separated RGBA byte components.
        /// </summary>
        /// <param name="color">Color to serialize.</param>
        /// <returns>The serialized color string.</returns>
        private static string FormatColor(Color color)
        {
            return color.R.ToString(CultureInfo.InvariantCulture) + "," +
                   color.G.ToString(CultureInfo.InvariantCulture) + "," +
                   color.B.ToString(CultureInfo.InvariantCulture) + "," +
                   color.A.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        ///     Parses a persisted comma-separated RGBA color, falling back when absent or invalid.
        /// </summary>
        /// <param name="properties">Deserialized property table.</param>
        /// <param name="key">Property name holding the color.</param>
        /// <param name="fallback">Color used when the value is missing or malformed.</param>
        /// <returns>The parsed color or the fallback.</returns>
        private static Color ParseColor(Dictionary<string, string> properties, string key, Color fallback)
        {
            if (!properties.TryGetValue(key, out string value) || string.IsNullOrWhiteSpace(value))
            {
                return fallback;
            }

            string[] parts = value.Split(',');
            if (parts.Length != 4)
            {
                return fallback;
            }

            if (!byte.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out byte r) ||
                !byte.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out byte g) ||
                !byte.TryParse(parts[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out byte b) ||
                !byte.TryParse(parts[3].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out byte a))
            {
                return fallback;
            }

            return new Color(r, g, b, a);
        }

        /// <summary>
        ///     Parses a persisted non-negative splash duration, falling back when absent or invalid.
        /// </summary>
        /// <param name="properties">Deserialized property table.</param>
        /// <param name="key">Property name holding the duration.</param>
        /// <param name="fallback">Duration used when the value is missing or malformed.</param>
        /// <returns>The parsed duration in seconds or the fallback.</returns>
        private static float ParseDuration(Dictionary<string, string> properties, string key, float fallback)
        {
            if (!properties.TryGetValue(key, out string value) ||
                !float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float duration) ||
                float.IsNaN(duration) || float.IsInfinity(duration) || duration < 0f)
            {
                return fallback;
            }

            return duration;
        }
    }
}