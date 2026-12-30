//  --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:BitmapFont.cs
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

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Alis.Core.Graphic.Ui
{
    /// <summary>
    ///     Embedded monospace bitmap font used by the immediate-mode UI overlay.
    ///     The atlas is generated in memory from <see cref="BitmapFontData" />, so text rendering
    ///     does not depend on project assets.
    /// </summary>
    public sealed class BitmapFont
    {
        /// <summary>The glyph cell width in pixels.</summary>
        public const int CellWidth = BitmapFontData.CellWidth;

        /// <summary>The glyph cell height in pixels.</summary>
        public const int CellHeight = BitmapFontData.CellHeight;

        /// <summary>The horizontal advance per character in pixels at scale 1.</summary>
        public const int Advance = BitmapFontData.Advance;

        /// <summary>The line height in pixels at scale 1.</summary>
        public const int LineHeight = BitmapFontData.LineHeight;

        /// <summary>Number of glyph columns in the generated atlas.</summary>
        private const int AtlasColumns = 16;

        /// <summary>Padding applied to each atlas cell to keep neighbouring glyphs apart.</summary>
        private const int CellPadding = 1;

        /// <summary>Maps a character to its glyph slot, or -1 when unsupported.</summary>
        private readonly Dictionary<char, int> _glyphSlots = new Dictionary<char, int>();

        /// <summary>Normalized atlas coordinates for each glyph slot.</summary>
        private readonly Dictionary<int, AtlasRect> _uv = new Dictionary<int, AtlasRect>();

        /// <summary>Fast lookup table for ASCII glyphs, avoiding a dictionary probe per rendered character.</summary>
        private readonly AtlasRect[] _asciiRects = new AtlasRect[128];

        /// <summary>True when the matching ASCII slot has a drawable glyph.</summary>
        private readonly bool[] _asciiHasGlyph = new bool[128];

        /// <summary>Fallback glyph rectangle used for unsupported characters.</summary>
        private readonly AtlasRect _fallbackRect;

        /// <summary>True when the fallback '?' glyph exists.</summary>
        private readonly bool _hasFallbackGlyph;

        /// <summary>Initializes the generated atlas and glyph lookup tables.</summary>
        private BitmapFont()
        {
            string characters = BitmapFontData.Characters;
            int glyphCount = characters.Length;
            int rows = (glyphCount + AtlasColumns - 1) / AtlasColumns;
            int cellW = CellWidth + CellPadding;
            int cellH = CellHeight + CellPadding;
            AtlasWidth = AtlasColumns * cellW;
            AtlasHeight = rows * cellH;

            byte[] pixels = new byte[AtlasWidth * AtlasHeight * 4];
            string hex = BitmapFontData.HexData;
            for (int slot = 0; slot < glyphCount; slot++)
            {
                char c = characters[slot];
                _glyphSlots[c] = slot;

                int originX = slot % AtlasColumns * cellW;
                int originY = slot / AtlasColumns * cellH;
                _uv[slot] = new AtlasRect(
                    originX / (float) AtlasWidth,
                    originY / (float) AtlasHeight,
                    (originX + CellWidth) / (float) AtlasWidth,
                    (originY + CellHeight) / (float) AtlasHeight);

                for (int row = 0; row < CellHeight; row++)
                {
                    int rowOffset = (slot * CellHeight + row) * 2;
                    int bits = Convert.ToInt32(hex.Substring(rowOffset, 2), 16);
                    for (int column = 0; column < CellWidth; column++)
                    {
                        if ((bits & (1 << column)) == 0)
                        {
                            continue;
                        }

                        int px = originX + column;
                        int py = originY + row;
                        int index = (py * AtlasWidth + px) * 4;
                        pixels[index] = 255;
                        pixels[index + 1] = 255;
                        pixels[index + 2] = 255;
                        pixels[index + 3] = 255;
                    }
                }
            }

            for (int slot = 0; slot < glyphCount; slot++)
            {
                char c = characters[slot];
                if (c >= 128)
                {
                    continue;
                }

                _asciiRects[c] = _uv[slot];
                _asciiHasGlyph[c] = true;
            }

            if (_glyphSlots.TryGetValue('?', out int fallbackSlot))
            {
                _hasFallbackGlyph = true;
                _fallbackRect = _uv[fallbackSlot];
            }

            AtlasImage = Image.FromRgba(AtlasWidth, AtlasHeight, pixels);
        }

        /// <summary>Gets the shared built-in font instance.</summary>
        public static BitmapFont Default { get; } = new BitmapFont();

        /// <summary>Gets the generated atlas width in pixels.</summary>
        public int AtlasWidth { get; }

        /// <summary>Gets the generated atlas height in pixels.</summary>
        public int AtlasHeight { get; }

        /// <summary>Gets the RGBA atlas image (white glyphs with alpha).</summary>
        public Image AtlasImage { get; }

        /// <summary>
        ///     Looks up the atlas region of a character. Unsupported glyphs fall back to '?'.
        /// </summary>
        /// <param name="c">Character to look up.</param>
        /// <param name="rect">Receives the normalized atlas rectangle.</param>
        /// <returns>True when the character has a drawable glyph.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetGlyph(char c, out AtlasRect rect)
        {
            if (c < 128)
            {
                if (_asciiHasGlyph[c])
                {
                    rect = _asciiRects[c];
                    return true;
                }

                rect = _fallbackRect;
                return _hasFallbackGlyph;
            }

            if (_glyphSlots.TryGetValue(c, out int slot))
            {
                rect = _uv[slot];
                return true;
            }

            rect = _fallbackRect;
            return _hasFallbackGlyph;
        }

        /// <summary>
        ///     Measures the widest line of a (possibly multi-line) text in pixels at the given scale.
        /// </summary>
        /// <param name="text">Text to measure.</param>
        /// <param name="scale">Pixel scale.</param>
        /// <returns>Width in pixels.</returns>
        public static float MeasureWidth(string text, float scale = 1f)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0f;
            }

            int firstNewline = text.IndexOf('\n');
            if (firstNewline < 0)
            {
                return text.Length * Advance * scale;
            }

            int widest = firstNewline;
            int lineStart = firstNewline + 1;
            while (lineStart < text.Length)
            {
                int nextNewline = text.IndexOf('\n', lineStart);
                int lineLength = nextNewline < 0 ? text.Length - lineStart : nextNewline - lineStart;
                if (lineLength > widest)
                {
                    widest = lineLength;
                }

                if (nextNewline < 0)
                {
                    break;
                }

                lineStart = nextNewline + 1;
            }

            return widest * Advance * scale;
        }

        /// <summary>
        ///     Measures the total height of a (possibly multi-line) text in pixels at the given scale.
        /// </summary>
        /// <param name="text">Text to measure.</param>
        /// <param name="scale">Pixel scale.</param>
        /// <returns>Height in pixels.</returns>
        public static float MeasureHeight(string text, float scale = 1f)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0f;
            }

            int lines = 1;
            int newline = text.IndexOf('\n');
            while (newline >= 0)
            {
                lines++;
                newline = text.IndexOf('\n', newline + 1);
            }

            return lines * LineHeight * scale;
        }

        /// <summary>
        ///     Normalized atlas rectangle for a single glyph.
        /// </summary>
        public readonly struct AtlasRect
        {
            /// <summary>Initializes the normalized glyph rectangle.</summary>
            /// <param name="u0">Left texture coordinate.</param>
            /// <param name="v0">Top texture coordinate.</param>
            /// <param name="u1">Right texture coordinate.</param>
            /// <param name="v1">Bottom texture coordinate.</param>
            public AtlasRect(float u0, float v0, float u1, float v1)
            {
                U0 = u0;
                V0 = v0;
                U1 = u1;
                V1 = v1;
            }

            /// <summary>Gets the left texture coordinate.</summary>
            public float U0 { get; }

            /// <summary>Gets the top texture coordinate.</summary>
            public float V0 { get; }

            /// <summary>Gets the right texture coordinate.</summary>
            public float U1 { get; }

            /// <summary>Gets the bottom texture coordinate.</summary>
            public float V1 { get; }
        }
    }
}
