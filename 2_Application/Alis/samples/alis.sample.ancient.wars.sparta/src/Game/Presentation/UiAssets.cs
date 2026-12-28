//  --------------------------------------------------------------------------
//  File:UiAssets.cs
//  Alis: Aegean Wars — cached BMP images for the HUD and front-end screens
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Graphic;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>
    ///     Loads and caches original procedural UI artwork from <c>assets.pack</c>. Missing assets
    ///     return null so callers can fall back to plain rectangles instead of failing.
    /// </summary>
    internal static class UiAssets
    {
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private static readonly Dictionary<string, Image> Cache = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private static readonly HashSet<string> Missing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Loads an image by file name or returns null when it is not available.</summary>
        /// <param name="fileName">Resource file name (for example ui_i_gold.bmp).</param>
        /// <returns>The cached image, or null.</returns>
        internal static Image Load(string fileName)
        {
            if (string.IsNullOrEmpty(fileName) || Missing.Contains(fileName))
            {
                return null;
            }

            if (Cache.TryGetValue(fileName, out Image cached))
            {
                return cached;
            }

            try
            {
                Image image = Image.LoadImageFromResources(fileName);
                Cache[fileName] = image;
                return image;
            }
            catch (Exception)
            {
                Missing.Add(fileName);
                return null;
            }
        }

        /// <summary>Returns a named icon image (ui_i_&lt;name&gt;.bmp).</summary>
        /// <param name="name">Icon name.</param>
        /// <returns>The image or null.</returns>
        internal static Image Icon(string name) => Load("ui_i_" + name + ".bmp");

        /// <summary>Returns the representative icon name (ui_i_equip_&lt;id&gt;.bmp) for an equipment piece.</summary>
        /// <param name="equipmentId">Equipment definition id.</param>
        /// <returns>Icon name without file name prefix, or empty.</returns>
        internal static string EquipmentIconName(string equipmentId)
        {
            return string.IsNullOrWhiteSpace(equipmentId) ? string.Empty : "equip_" + equipmentId;
        }

        /// <summary>Returns the representative icon image for an equipment piece.</summary>
        /// <param name="equipmentId">Equipment definition id.</param>
        /// <returns>The cached image, or null.</returns>
        internal static Image EquipmentIcon(string equipmentId)
        {
            string name = EquipmentIconName(equipmentId);
            return string.IsNullOrEmpty(name) ? null : Icon(name);
        }

        /// <summary>Returns the unique 32x32 icon name (ui_i_tech_&lt;id&gt;.bmp) for a technology.</summary>
        /// <param name="techId">Technology definition id.</param>
        /// <returns>Icon name without file name prefix, or empty.</returns>
        internal static string TechIconName(string techId)
        {
            return string.IsNullOrWhiteSpace(techId) ? string.Empty : "tech_" + techId;
        }

        /// <summary>Returns the unique representative icon for a technology or upgrade.</summary>
        /// <param name="techId">Technology definition id.</param>
        /// <returns>The cached image, or null.</returns>
        internal static Image TechIcon(string techId)
        {
            string name = TechIconName(techId);
            return string.IsNullOrEmpty(name) ? null : Icon(name);
        }

        /// <summary>Returns the unique building icon name (ui_i_b_&lt;id&gt;.bmp).</summary>
        /// <param name="buildingId">Building definition id.</param>
        /// <returns>Icon name without file name prefix, or empty.</returns>
        internal static string BuildingIconName(string buildingId)
        {
            return string.IsNullOrWhiteSpace(buildingId) ? string.Empty : "b_" + buildingId;
        }

        /// <summary>Returns the custom 32x32 training preview icon name for a unit loadout.</summary>
        /// <param name="unitId">Unit definition id.</param>
        /// <returns>Icon name without file name prefix, or empty.</returns>
        internal static string UnitPreviewIconName(string unitId)
        {
            return string.IsNullOrWhiteSpace(unitId) ? string.Empty : "unit_" + unitId;
        }

        /// <summary>Returns the custom 32x32 training preview icon with weapon badges for a unit.</summary>
        /// <param name="unitId">Unit definition id.</param>
        /// <returns>The cached image, or null.</returns>
        internal static Image UnitPreviewIcon(string unitId)
        {
            string name = UnitPreviewIconName(unitId);
            return string.IsNullOrEmpty(name) ? null : Icon(name);
        }

        /// <summary>Returns the 96x96 loadout preview portrait (unit plus weapon icons) for a unit.</summary>
        /// <param name="unitId">Unit definition id.</param>
        /// <returns>The cached image, or null.</returns>
        internal static Image UnitPreviewPortrait(string unitId)
        {
            return string.IsNullOrWhiteSpace(unitId) ? null : Load("ui_p_unit_" + unitId + ".bmp");
        }

        /// <summary>Returns the portrait card generated for a unit or building sprite.</summary>
        /// <param name="spriteFile">Sprite file name such as u_hoplite.bmp.</param>
        /// <returns>The portrait image or null.</returns>
        internal static Image Portrait(string spriteFile)
        {
            if (string.IsNullOrEmpty(spriteFile))
            {
                return null;
            }

            string baseName = spriteFile.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase)
                ? spriteFile.Substring(0, spriteFile.Length - 4)
                : spriteFile;
            return Load("ui_p_" + baseName + ".bmp");
        }
    }
}
