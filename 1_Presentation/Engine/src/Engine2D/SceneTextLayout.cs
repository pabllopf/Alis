using System.Collections.Generic;
using System.Text;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Alignment of text lines inside a layout box.</summary>
    public enum SceneTextAlign
    {
        /// <summary>
        /// The left scene text align
        /// </summary>
        Left,
        /// <summary>
        /// The center scene text align
        /// </summary>
        Center,
        /// <summary>
        /// The right scene text align
        /// </summary>
        Right
    }

    /// <summary>Result of measuring and wrapping text without any platform text API.</summary>
    public sealed class SceneTextLayoutResult
    {
        /// <summary>Gets the laid-out lines.</summary>
        public List<string> Lines { get; } = new List<string>();

        /// <summary>Gets the widest line width in logical units.</summary>
        public float Width { get; set; }

        /// <summary>Gets the total height in logical units.</summary>
        public float Height { get; set; }

        /// <summary>Gets whether text was truncated with ellipsis.</summary>
        public bool Truncated { get; set; }

        /// <summary>Gets the number of glyphs that required a fallback font assumption.</summary>
        public int FallbackGlyphCount { get; set; }

        /// <summary>Gets the number of logical text elements counted (UTF-16 scalar aware).</summary>
        public int GlyphCount { get; set; }
    }

    /// <summary>
    ///     Deterministic managed text layout with word wrapping, max-line ellipsis, alignment and
    ///     UTF-16 surrogate/combining support diagnostics. Actual glyph rasterization is supplied by the renderer.
    /// </summary>
    public static class SceneTextLayout
    {
        /// <summary>Default line-height multiplier.</summary>
        public const float DefaultLineHeight = 1.2f;

        /// <summary>Default average glyph advance relative to font size.</summary>
        public const float DefaultGlyphWidthFactor = 0.56f;

        /// <summary>Lays out text inside a maximum width, wrapping words and truncating with ellipsis at max lines.</summary>
        public static SceneTextLayoutResult Layout(string text, float fontSize, float maxWidth = 0f,
            int maxLines = 0, SceneTextAlign align = SceneTextAlign.Left, bool wrap = true,
            float glyphWidthFactor = DefaultGlyphWidthFactor)
        {
            SceneTextLayoutResult result = new SceneTextLayoutResult();
            string source = text ?? string.Empty;
            float font = EngineMathF.Max(1f, fontSize);
            float factor = glyphWidthFactor > 0.01f ? glyphWidthFactor : DefaultGlyphWidthFactor;
            float lineHeight = font * DefaultLineHeight;
            string[] paragraphs = source.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int p = 0; p < paragraphs.Length; p++)
            {
                string paragraph = paragraphs[p];
                if (!wrap || maxWidth <= 0f)
                {
                    result.Lines.Add(paragraph);
                    continue;
                }

                if (paragraph.Length == 0)
                {
                    result.Lines.Add(string.Empty);
                    continue;
                }

                string[] words = paragraph.Split(' ');
                StringBuilder line = new StringBuilder();
                for (int w = 0; w < words.Length; w++)
                {
                    string word = words[w];
                    string candidate = line.Length == 0 ? word : line.ToString() + " " + word;
                    if (MeasureWidth(candidate, font, factor) <= maxWidth || line.Length == 0)
                    {
                        line.Clear();
                        line.Append(candidate);
                        if (MeasureWidth(line.ToString(), font, factor) > maxWidth)
                        {
                            // Long single word: hard-break by logical text elements.
                            string remaining = line.ToString();
                            line.Clear();
                            foreach (string element in EnumerateTextElements(remaining))
                            {
                                if (line.Length > 0 && MeasureWidth(line.ToString() + element, font, factor) > maxWidth)
                                {
                                    result.Lines.Add(line.ToString());
                                    line.Clear();
                                }

                                line.Append(element);
                            }
                        }
                    }
                    else
                    {
                        result.Lines.Add(line.ToString());
                        line.Clear();
                        line.Append(word);
                        if (MeasureWidth(word, font, factor) > maxWidth)
                        {
                            string remaining = line.ToString();
                            line.Clear();
                            foreach (string element in EnumerateTextElements(remaining))
                            {
                                if (line.Length > 0 && MeasureWidth(line.ToString() + element, font, factor) > maxWidth)
                                {
                                    result.Lines.Add(line.ToString());
                                    line.Clear();
                                }

                                line.Append(element);
                            }
                        }
                    }
                }

                if (line.Length > 0)
                {
                    result.Lines.Add(line.ToString());
                }
            }

            int limit = maxLines > 0 ? maxLines : int.MaxValue;
            if (result.Lines.Count > limit)
            {
                result.Truncated = true;
                result.Lines.RemoveRange(limit, result.Lines.Count - limit);
                if (result.Lines.Count > 0)
                {
                    string last = result.Lines[result.Lines.Count - 1];
                    string ellipsis = "...";
                    if (maxWidth > 0f)
                    {
                        while (last.Length > 0 && MeasureWidth(last + ellipsis, font, factor) > maxWidth)
                        {
                            List<string> elements = new List<string>(EnumerateTextElements(last));
                            elements.RemoveAt(elements.Count - 1);
                            last = string.Concat(elements);
                        }
                    }

                    result.Lines[result.Lines.Count - 1] = last + ellipsis;
                }
            }

            CountGlyphs(source, out int glyphCount, out int fallbackCount);
            result.GlyphCount = glyphCount;
            result.FallbackGlyphCount = fallbackCount;
            float maxLineWidth = 0f;
            for (int i = 0; i < result.Lines.Count; i++)
            {
                maxLineWidth = EngineMathF.Max(maxLineWidth, MeasureWidth(result.Lines[i], font, factor));
            }

            result.Width = maxLineWidth;
            result.Height = result.Lines.Count * lineHeight;
            _ = align;
            return result;
        }

        /// <summary>Measures text width in logical units using deterministic average advance metrics.</summary>
        public static float MeasureWidth(string text, float fontSize, float glyphWidthFactor = DefaultGlyphWidthFactor)
        {
            float font = EngineMathF.Max(1f, fontSize);
            float factor = glyphWidthFactor > 0.01f ? glyphWidthFactor : DefaultGlyphWidthFactor;
            int count = 0;
            string value = text ?? string.Empty;
            for (int i = 0; i < value.Length; i++)
            {
                if (char.IsLowSurrogate(value[i]))
                {
                    continue;
                }

                if (char.IsHighSurrogate(value[i]) && i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]))
                {
                    i++;
                    count++;
                    continue;
                }

                count++;
            }

            return count * font * factor;
        }

        /// <summary>Truncates a single line with ellipsis to fit a maximum width.</summary>
        public static string TruncateWithEllipsis(string text, float fontSize, float maxWidth)
        {
            string value = text ?? string.Empty;
            if (maxWidth <= 0f || MeasureWidth(value, fontSize) <= maxWidth)
            {
                return value;
            }

            const string ellipsis = "...";
            float ellipsisWidth = MeasureWidth(ellipsis, fontSize);
            if (ellipsisWidth > maxWidth)
            {
                return ellipsis;
            }

            List<string> elements = new List<string>(EnumerateTextElements(value));
            string trimmed = ellipsis;
            while (elements.Count > 0)
            {
                elements.RemoveAt(elements.Count - 1);
                trimmed = string.Concat(elements) + ellipsis;
                if (MeasureWidth(trimmed, fontSize) <= maxWidth)
                {
                    break;
                }
            }

            return trimmed;
        }

        /// <summary>Computes a horizontal line start offset for alignment inside a box width.</summary>
        public static float GetAlignOffset(SceneTextAlign align, float boxWidth, float lineWidth)
        {
            switch (align)
            {
                case SceneTextAlign.Center:
                    return (boxWidth - lineWidth) * 0.5f;
                case SceneTextAlign.Right:
                    return boxWidth - lineWidth;
                default:
                    return 0f;
            }
        }

        /// <summary>
        /// Enumerates the text elements using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>An enumerable of string</returns>
        private static IEnumerable<string> EnumerateTextElements(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    yield return text.Substring(i, 2);
                    i++;
                }
                else
                {
                    yield return text[i].ToString();
                }
            }
        }

        /// <summary>
        /// Counts the glyphs using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="glyphs">The glyphs</param>
        /// <param name="fallback">The fallback</param>
        private static void CountGlyphs(string text, out int glyphs, out int fallback)
        {
            glyphs = 0;
            fallback = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsLowSurrogate(c))
                {
                    continue;
                }

                if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    glyphs++;
                    i++;
                    fallback++; // supplemental plane relies on the configured fallback font.
                    continue;
                }

                if (char.IsControl(c))
                {
                    continue;
                }

                glyphs++;
                // Keep basic Latin + common Latin-1 accents in the primary font; other scripts require fallback.
                if (c > 0x024F && c != 0x2026)
                {
                    fallback++;
                }
            }
        }
    }
}
