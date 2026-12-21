//  --------------------------------------------------------------------------
//  File:UiAssets.cs
//  Alis: Guerras del Egeo — cached BMP images for the HUD and front-end screens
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
        private static readonly Dictionary<string, Image> Cache = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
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
