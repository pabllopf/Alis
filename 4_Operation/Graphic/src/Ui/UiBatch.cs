//  --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:UiBatch.cs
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
using System.Runtime.InteropServices;
using Alis.Core.Aspect.Math;
using Alis.Core.Aspect.Math.Definition;
using GameImage = Alis.Core.Graphic.Image;

namespace Alis.Core.Graphic.Ui
{
    /// <summary>
    ///     Horizontal alignment for text drawn through <see cref="UiBatch" />.
    /// </summary>
    public enum UiTextAlign
    {
        /// <summary>Text starts at the given X position.</summary>
        Left,

        /// <summary>Text is centered on the given X position.</summary>
        Center,

        /// <summary>Text ends at the given X position.</summary>
        Right
    }

    /// <summary>
    ///     A solid, axis-aligned rectangle in viewport pixels (top-left origin, Y down).
    /// </summary>
    public readonly struct UiRect
    {
        /// <summary>Initializes a rectangle command.</summary>
        /// <param name="x">Left coordinate in pixels.</param>
        /// <param name="y">Top coordinate in pixels.</param>
        /// <param name="width">Width in pixels.</param>
        /// <param name="height">Height in pixels.</param>
        /// <param name="color">Fill color.</param>
        public UiRect(float x, float y, float width, float height, Color color)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Color = color;
        }

        /// <summary>Gets the left coordinate in pixels.</summary>
        public float X { get; }

        /// <summary>Gets the top coordinate in pixels.</summary>
        public float Y { get; }

        /// <summary>Gets the width in pixels.</summary>
        public float Width { get; }

        /// <summary>Gets the height in pixels.</summary>
        public float Height { get; }

        /// <summary>Gets the fill color.</summary>
        public Color Color { get; }
    }

    /// <summary>
    ///     A straight, thick line segment in viewport pixels (top-left origin, Y down).
    /// </summary>
    public readonly struct UiLine
    {
        /// <summary>Initializes a line command.</summary>
        /// <param name="x1">Start X coordinate.</param>
        /// <param name="y1">Start Y coordinate.</param>
        /// <param name="x2">End X coordinate.</param>
        /// <param name="y2">End Y coordinate.</param>
        /// <param name="thickness">Stroke thickness in pixels.</param>
        /// <param name="color">Stroke color.</param>
        public UiLine(float x1, float y1, float x2, float y2, float thickness, Color color)
        {
            X1 = x1;
            Y1 = y1;
            X2 = x2;
            Y2 = y2;
            Thickness = thickness;
            Color = color;
        }

        /// <summary>Gets the start X coordinate.</summary>
        public float X1 { get; }

        /// <summary>Gets the start Y coordinate.</summary>
        public float Y1 { get; }

        /// <summary>Gets the end X coordinate.</summary>
        public float X2 { get; }

        /// <summary>Gets the end Y coordinate.</summary>
        public float Y2 { get; }

        /// <summary>Gets the stroke thickness in pixels.</summary>
        public float Thickness { get; }

        /// <summary>Gets the stroke color.</summary>
        public Color Color { get; }
    }

    /// <summary>
    ///     A text command positioned in viewport pixels (top-left origin, Y down).
    /// </summary>
    public readonly struct UiText
    {
        /// <summary>Initializes a text command.</summary>
        /// <param name="text">Text to draw. Lines are separated by '\n'.</param>
        /// <param name="x">Anchor X coordinate in pixels.</param>
        /// <param name="y">Top Y coordinate in pixels.</param>
        /// <param name="scale">Pixel scale (1 = 6x14 px per character cell).</param>
        /// <param name="color">Text color.</param>
        /// <param name="align">Horizontal alignment relative to <paramref name="x" />.</param>
        /// <param name="shadow">Whether to draw a dark drop shadow behind the text.</param>
        public UiText(string text, float x, float y, float scale, Color color, UiTextAlign align, bool shadow)
        {
            Text = text;
            X = x;
            Y = y;
            Scale = scale;
            Color = color;
            Align = align;
            Shadow = shadow;
        }

        /// <summary>Gets the text to draw.</summary>
        public string Text { get; }

        /// <summary>Gets the anchor X coordinate in pixels.</summary>
        public float X { get; }

        /// <summary>Gets the top Y coordinate in pixels.</summary>
        public float Y { get; }

        /// <summary>Gets the pixel scale.</summary>
        public float Scale { get; }

        /// <summary>Gets the text color.</summary>
        public Color Color { get; }

        /// <summary>Gets the horizontal alignment.</summary>
        public UiTextAlign Align { get; }

        /// <summary>Gets whether the text is drawn with a drop shadow.</summary>
        public bool Shadow { get; }
    }

    /// <summary>
    ///     A source rectangle in an image's pixel coordinates used by <see cref="UiImage" /> commands.
    /// </summary>
    public readonly struct UiSourceRect
    {
        /// <summary>Initializes an image source rectangle.</summary>
        /// <param name="x">Source rectangle left coordinate in image pixels.</param>
        /// <param name="y">Source rectangle top coordinate in image pixels.</param>
        /// <param name="width">Source rectangle width in image pixels.</param>
        /// <param name="height">Source rectangle height in image pixels.</param>
        public UiSourceRect(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        /// <summary>Gets the source rectangle left coordinate in image pixels.</summary>
        public float X { get; }

        /// <summary>Gets the source rectangle top coordinate in image pixels.</summary>
        public float Y { get; }

        /// <summary>Gets the source rectangle width in image pixels.</summary>
        public float Width { get; }

        /// <summary>Gets the source rectangle height in image pixels.</summary>
        public float Height { get; }
    }

    /// <summary>
    ///     A textured image command positioned in viewport pixels. Background images are rendered
    ///     before solid geometry; foreground images are rendered after lines and before text.
    /// </summary>
    public readonly struct UiImage
    {
        /// <summary>Initializes an image command.</summary>
        /// <param name="image">Image pixels to draw.</param>
        /// <param name="x">Left coordinate in pixels.</param>
        /// <param name="y">Top coordinate in pixels.</param>
        /// <param name="width">Width in pixels.</param>
        /// <param name="height">Height in pixels.</param>
        /// <param name="tint">Multiplicative tint color.</param>
        /// <param name="background">True to render before solid geometry.</param>
        /// <param name="smooth">True to sample the texture with linear filtering; false uses nearest filtering.</param>
        public UiImage(GameImage image, float x, float y, float width, float height, Color tint, bool background, bool smooth = false)
            : this(image, x, y, width, height, tint, background,
                new UiSourceRect(0f, 0f, image != null ? image.Width : 0f, image != null ? image.Height : 0f), 0f, smooth)
        {
        }

        /// <summary>Initializes an image command with an atlas source rectangle and rotation.</summary>
        /// <param name="image">Image pixels to draw.</param>
        /// <param name="x">Left coordinate in pixels.</param>
        /// <param name="y">Top coordinate in pixels.</param>
        /// <param name="width">Width in pixels.</param>
        /// <param name="height">Height in pixels.</param>
        /// <param name="tint">Multiplicative tint color.</param>
        /// <param name="background">True to render before solid geometry.</param>
        /// <param name="source">Source rectangle in image pixels.</param>
        /// <param name="rotationDegrees">Clockwise rotation around the destination center in degrees.</param>
        /// <param name="smooth">True to sample the texture with linear filtering; false uses nearest filtering.</param>
        public UiImage(GameImage image, float x, float y, float width, float height, Color tint, bool background,
            UiSourceRect source, float rotationDegrees = 0f, bool smooth = false)
        {
            Image = image;
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Tint = tint;
            Background = background;
            SourceX = source.X;
            SourceY = source.Y;
            SourceWidth = source.Width;
            SourceHeight = source.Height;
            RotationDegrees = rotationDegrees;
            Smooth = smooth;
        }

        /// <summary>Gets the image to draw.</summary>
        public GameImage Image { get; }

        /// <summary>Gets the left coordinate in pixels.</summary>
        public float X { get; }

        /// <summary>Gets the top coordinate in pixels.</summary>
        public float Y { get; }

        /// <summary>Gets the width in pixels.</summary>
        public float Width { get; }

        /// <summary>Gets the height in pixels.</summary>
        public float Height { get; }

        /// <summary>Gets the multiplicative tint color.</summary>
        public Color Tint { get; }

        /// <summary>Gets whether the image renders before solid geometry.</summary>
        public bool Background { get; }

        /// <summary>Gets the source rectangle left coordinate in image pixels.</summary>
        public float SourceX { get; }

        /// <summary>Gets the source rectangle top coordinate in image pixels.</summary>
        public float SourceY { get; }

        /// <summary>Gets the source rectangle width in image pixels.</summary>
        public float SourceWidth { get; }

        /// <summary>Gets the source rectangle height in image pixels.</summary>
        public float SourceHeight { get; }

        /// <summary>Gets the clockwise rotation around the destination center in degrees.</summary>
        public float RotationDegrees { get; }

        /// <summary>Gets whether the image texture uses linear filtering instead of nearest filtering.</summary>
        public bool Smooth { get; }
    }

    /// <summary>
    ///     Immediate-mode command buffer for 2D UI drawn on top of the scene every frame.
    ///     Background images are drawn first, then solid fills and lines, foreground images and
    ///     finally text so text always stays readable. The graphic manager renders and clears the
    ///     batch at the end of each frame.
    /// </summary>
    public sealed class UiBatch
    {
        /// <summary>Backing list of filled rectangles.</summary>
        private readonly List<UiRect> _rects = new List<UiRect>();

        /// <summary>Backing list of line segments.</summary>
        private readonly List<UiLine> _lines = new List<UiLine>();

        /// <summary>Backing list of text commands.</summary>
        private readonly List<UiText> _texts = new List<UiText>();

        /// <summary>Backing list of image commands.</summary>
        private readonly List<UiImage> _images = new List<UiImage>();

        /// <summary>Gets the queued rectangle fills.</summary>
        public IReadOnlyList<UiRect> Rects => _rects;

        /// <summary>Gets the queued line segments.</summary>
        public IReadOnlyList<UiLine> Lines => _lines;

        /// <summary>Gets the queued text commands.</summary>
        public IReadOnlyList<UiText> Texts => _texts;

        /// <summary>Gets the queued image commands.</summary>
        public IReadOnlyList<UiImage> Images => _images;

        /// <summary>Gets the total number of queued commands.</summary>
        public int Count => _rects.Count + _lines.Count + _texts.Count + _images.Count;

        /// <summary>
        ///     Optional localization hook applied to every queued text command. Samples install a
        ///     translator backed by the Alis language extension; when null, text is queued unchanged.
        /// </summary>
        public static Func<string, string> TextTranslator { get; set; }

        /// <summary>Queues a filled rectangle.</summary>
        /// <param name="x">Left coordinate in pixels.</param>
        /// <param name="y">Top coordinate in pixels.</param>
        /// <param name="width">Width in pixels.</param>
        /// <param name="height">Height in pixels.</param>
        /// <param name="color">Fill color.</param>
        public void Rect(float x, float y, float width, float height, Color color)
        {
            if (width <= 0f || height <= 0f || color.A == 0)
            {
                return;
            }

            _rects.Add(new UiRect(x, y, width, height, color));
        }

        /// <summary>Queues a filled rectangle with a border drawn on top of it.</summary>
        /// <param name="x">Left coordinate in pixels.</param>
        /// <param name="y">Top coordinate in pixels.</param>
        /// <param name="width">Width in pixels.</param>
        /// <param name="height">Height in pixels.</param>
        /// <param name="fill">Fill color.</param>
        /// <param name="border">Border color.</param>
        /// <param name="borderThickness">Border thickness in pixels.</param>
        public void Panel(float x, float y, float width, float height, Color fill, Color border, float borderThickness = 1f)
        {
            Rect(x, y, width, height, fill);
            Outline(x, y, width, height, borderThickness, border);
        }

        /// <summary>Queues the outline of an axis-aligned rectangle.</summary>
        /// <param name="x">Left coordinate in pixels.</param>
        /// <param name="y">Top coordinate in pixels.</param>
        /// <param name="width">Width in pixels.</param>
        /// <param name="height">Height in pixels.</param>
        /// <param name="thickness">Stroke thickness in pixels.</param>
        /// <param name="color">Stroke color.</param>
        public void Outline(float x, float y, float width, float height, float thickness, Color color)
        {
            if (width <= 0f || height <= 0f || thickness <= 0f || color.A == 0)
            {
                return;
            }

            Rect(x, y, width, thickness, color);
            Rect(x, y + height - thickness, width, thickness, color);
            Rect(x, y + thickness, thickness, height - thickness * 2f, color);
            Rect(x + width - thickness, y + thickness, thickness, height - thickness * 2f, color);
        }

        /// <summary>Queues a straight line segment of the given thickness.</summary>
        /// <param name="x1">Start X coordinate.</param>
        /// <param name="y1">Start Y coordinate.</param>
        /// <param name="x2">End X coordinate.</param>
        /// <param name="y2">End Y coordinate.</param>
        /// <param name="thickness">Stroke thickness in pixels.</param>
        /// <param name="color">Stroke color.</param>
        public void Line(float x1, float y1, float x2, float y2, float thickness, Color color)
        {
            if (thickness <= 0f || color.A == 0)
            {
                return;
            }

            _lines.Add(new UiLine(x1, y1, x2, y2, thickness, color));
        }

        /// <summary>Queues a text command drawn with the built-in bitmap font.</summary>
        /// <param name="text">Text to draw. Use '\n' for line breaks.</param>
        /// <param name="x">Anchor X coordinate in pixels.</param>
        /// <param name="y">Top Y coordinate in pixels.</param>
        /// <param name="color">Text color.</param>
        /// <param name="scale">Pixel scale (1 by default).</param>
        /// <param name="align">Horizontal alignment relative to <paramref name="x" />.</param>
        /// <param name="shadow">Whether to draw a dark drop shadow (enabled by default).</param>
        public void Text(string text, float x, float y, Color color, float scale = 1f, UiTextAlign align = UiTextAlign.Left, bool shadow = true)
        {
            if (string.IsNullOrEmpty(text) || color.A == 0 || scale <= 0f)
            {
                return;
            }

            Func<string, string> translator = TextTranslator;
            if (translator != null)
            {
                text = translator(text);
                if (string.IsNullOrEmpty(text))
                {
                    return;
                }
            }

            _texts.Add(new UiText(text, x, y, scale, color, align, shadow));
        }

        /// <summary>Queues an image drawn before solid geometry (screen backgrounds).</summary>
        /// <param name="image">Image to draw.</param>
        /// <param name="x">Left coordinate in pixels.</param>
        /// <param name="y">Top coordinate in pixels.</param>
        /// <param name="width">Width in pixels.</param>
        /// <param name="height">Height in pixels.</param>
        /// <param name="tint">Optional multiplicative tint; white when omitted.</param>
        public void BackgroundImage(GameImage image, float x, float y, float width, float height, Color? tint = null)
        {
            QueueImage(image, x, y, width, height, tint ?? new Color(255, 255, 255, 255), true,
                new UiSourceRect(0f, 0f, image != null ? image.Width : 0f, image != null ? image.Height : 0f), 0f);
        }

        /// <summary>Queues an image drawn after lines and before text (portraits, icons, illustrations).</summary>
        /// <param name="image">Image to draw.</param>
        /// <param name="x">Left coordinate in pixels.</param>
        /// <param name="y">Top coordinate in pixels.</param>
        /// <param name="width">Width in pixels.</param>
        /// <param name="height">Height in pixels.</param>
        /// <param name="tint">Optional multiplicative tint; white when omitted.</param>
        /// <param name="rotationDegrees">Clockwise rotation around the destination center in degrees.</param>
        /// <param name="smooth">True to sample the texture with linear filtering; false uses nearest filtering.</param>
        public void Image(GameImage image, float x, float y, float width, float height, Color? tint = null,
            float rotationDegrees = 0f, bool smooth = false)
        {
            QueueImage(image, x, y, width, height, tint ?? new Color(255, 255, 255, 255), false,
                new UiSourceRect(0f, 0f, image != null ? image.Width : 0f, image != null ? image.Height : 0f), rotationDegrees, smooth);
        }

        /// <summary>Queues a source-rectangle image command drawn after lines and before text.</summary>
        /// <param name="image">Atlas or sprite-sheet image.</param>
        /// <param name="x">Left coordinate in pixels.</param>
        /// <param name="y">Top coordinate in pixels.</param>
        /// <param name="width">Destination width in pixels.</param>
        /// <param name="height">Destination height in pixels.</param>
        /// <param name="sourceX">Source rectangle left coordinate in image pixels.</param>
        /// <param name="sourceY">Source rectangle top coordinate in image pixels.</param>
        /// <param name="sourceWidth">Source rectangle width in image pixels.</param>
        /// <param name="sourceHeight">Source rectangle height in image pixels.</param>
        /// <param name="tint">Optional multiplicative tint; white when omitted.</param>
        /// <param name="rotationDegrees">Clockwise rotation around the destination center in degrees.</param>
        public void ImageRegion(GameImage image, float x, float y, float width, float height,
            float sourceX, float sourceY, float sourceWidth, float sourceHeight, Color? tint = null, float rotationDegrees = 0f)
        {
            QueueImage(image, x, y, width, height, tint ?? new Color(255, 255, 255, 255), false,
                new UiSourceRect(sourceX, sourceY, sourceWidth, sourceHeight), rotationDegrees);
        }

        /// <summary>
        /// Queues the image using the specified image
        /// </summary>
        /// <param name="image">The image</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="tint">The tint</param>
        /// <param name="background">The background</param>
        /// <param name="source">The source rectangle in image pixels</param>
        /// <param name="rotationDegrees">The rotation degrees</param>
        /// <param name="smooth">Whether to use linear texture filtering instead of nearest filtering.</param>
        private void QueueImage(GameImage image, float x, float y, float width, float height, Color tint, bool background,
            UiSourceRect source, float rotationDegrees, bool smooth = false)
        {
            if (image == null || width <= 0f || height <= 0f || tint.A == 0 || image.Data == null || image.Width <= 0 || image.Height <= 0)
            {
                return;
            }

            float safeSourceX = source.X;
            float safeSourceY = source.Y;
            float safeSourceWidth = source.Width <= 0f ? image.Width : source.Width;
            float safeSourceHeight = source.Height <= 0f ? image.Height : source.Height;
            if (safeSourceX < 0f)
            {
                safeSourceWidth += safeSourceX;
                safeSourceX = 0f;
            }

            if (safeSourceY < 0f)
            {
                safeSourceHeight += safeSourceY;
                safeSourceY = 0f;
            }

            if (safeSourceX >= image.Width || safeSourceY >= image.Height || safeSourceWidth <= 0f || safeSourceHeight <= 0f)
            {
                return;
            }

            if (safeSourceX + safeSourceWidth > image.Width)
            {
                safeSourceWidth = image.Width - safeSourceX;
            }

            if (safeSourceY + safeSourceHeight > image.Height)
            {
                safeSourceHeight = image.Height - safeSourceY;
            }

            _images.Add(new UiImage(image, x, y, width, height, tint, background,
                new UiSourceRect(safeSourceX, safeSourceY, safeSourceWidth, safeSourceHeight), rotationDegrees, smooth));
        }

        /// <summary>
        ///     Scales every queued command (positions, sizes, stroke widths and text scale) around
        ///     the top-left origin. Used by the sample for accessible UI scaling without rebuilding
        ///     layout code; a logical viewport of size / factor fills the physical viewport.
        /// </summary>
        /// <param name="factor">Positive scale factor (1 leaves commands unchanged).</param>
        public void Scale(float factor)
        {
            Transform(factor, 0f, 0f);
        }

        /// <summary>
        ///     Applies a uniform scale and a viewport offset to every queued command. This lets the
        ///     sample render a fixed logical design canvas (1280×720) inside any window size or
        ///     aspect ratio, centered with letterboxing when the aspect differs.
        /// </summary>
        /// <param name="factor">Positive uniform scale factor.</param>
        /// <param name="offsetX">Horizontal translation applied after scaling.</param>
        /// <param name="offsetY">Vertical translation applied after scaling.</param>
        public void Transform(float factor, float offsetX, float offsetY)
        {
            if (factor <= 0f)
            {
                return;
            }

            bool scaled = CustomMathF.Abs(factor - 1f) >= 0.0001f;
            bool translated = CustomMathF.Abs(offsetX) >= 0.0001f || CustomMathF.Abs(offsetY) >= 0.0001f;
            if (!scaled && !translated)
            {
                return;
            }

#if NET8_0_OR_GREATER
            Span<UiRect> rects = CollectionsMarshal.AsSpan(_rects);
            for (int i = 0; i < rects.Length; i++)
            {
                UiRect r = rects[i];
                rects[i] = new UiRect(r.X * factor + offsetX, r.Y * factor + offsetY, r.Width * factor, r.Height * factor, r.Color);
            }

            Span<UiLine> lines = CollectionsMarshal.AsSpan(_lines);
            for (int i = 0; i < lines.Length; i++)
            {
                UiLine l = lines[i];
                lines[i] = new UiLine(l.X1 * factor + offsetX, l.Y1 * factor + offsetY,
                    l.X2 * factor + offsetX, l.Y2 * factor + offsetY, l.Thickness * factor, l.Color);
            }

            Span<UiText> texts = CollectionsMarshal.AsSpan(_texts);
            for (int i = 0; i < texts.Length; i++)
            {
                UiText t = texts[i];
                texts[i] = new UiText(t.Text, t.X * factor + offsetX, t.Y * factor + offsetY, t.Scale * factor, t.Color, t.Align, t.Shadow);
            }

            Span<UiImage> images = CollectionsMarshal.AsSpan(_images);
            for (int i = 0; i < images.Length; i++)
            {
                UiImage im = images[i];
                images[i] = new UiImage(im.Image, im.X * factor + offsetX, im.Y * factor + offsetY,
                    im.Width * factor, im.Height * factor, im.Tint, im.Background,
                    new UiSourceRect(im.SourceX, im.SourceY, im.SourceWidth, im.SourceHeight), im.RotationDegrees, im.Smooth);
            }
#else
            for (int i = 0; i < _rects.Count; i++)
            {
                UiRect r = _rects[i];
                _rects[i] = new UiRect(r.X * factor + offsetX, r.Y * factor + offsetY, r.Width * factor, r.Height * factor, r.Color);
            }

            for (int i = 0; i < _lines.Count; i++)
            {
                UiLine l = _lines[i];
                _lines[i] = new UiLine(l.X1 * factor + offsetX, l.Y1 * factor + offsetY,
                    l.X2 * factor + offsetX, l.Y2 * factor + offsetY, l.Thickness * factor, l.Color);
            }

            for (int i = 0; i < _texts.Count; i++)
            {
                UiText t = _texts[i];
                _texts[i] = new UiText(t.Text, t.X * factor + offsetX, t.Y * factor + offsetY, t.Scale * factor, t.Color, t.Align, t.Shadow);
            }

            for (int i = 0; i < _images.Count; i++)
            {
                UiImage im = _images[i];
                _images[i] = new UiImage(im.Image, im.X * factor + offsetX, im.Y * factor + offsetY,
                    im.Width * factor, im.Height * factor, im.Tint, im.Background,
                    new UiSourceRect(im.SourceX, im.SourceY, im.SourceWidth, im.SourceHeight), im.RotationDegrees, im.Smooth);
            }
#endif
        }

        /// <summary>Removes every queued command.</summary>
        public void Clear()
        {
            _rects.Clear();
            _lines.Clear();
            _texts.Clear();
            _images.Clear();
        }
    }
}
