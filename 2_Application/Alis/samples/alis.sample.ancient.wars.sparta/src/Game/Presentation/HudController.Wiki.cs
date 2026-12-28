//  --------------------------------------------------------------------------
//  File:HudController.Wiki.cs
//  Alis: Aegean Wars — in-game encyclopedia (units, buildings, techs, equipment, factions, missions, guide)
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Text;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Wiki;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>
    /// The hud controller class
    /// </summary>
    public sealed partial class HudController
    {
        /// <summary>
        /// The wiki left
        /// </summary>
        private const float WikiLeftX = 44f;
        /// <summary>
        /// The wiki left
        /// </summary>
        private const float WikiLeftY = 96f;
        /// <summary>
        /// The wiki left
        /// </summary>
        private const float WikiLeftW = 356f;
        /// <summary>
        /// The wiki left
        /// </summary>
        private const float WikiLeftH = 508f;
        /// <summary>
        /// The wiki detail
        /// </summary>
        private const float WikiDetailX = 412f;
        /// <summary>
        /// The wiki detail
        /// </summary>
        private const float WikiDetailH = 508f;
        /// <summary>
        /// The wiki row height
        /// </summary>
        private const float WikiRowHeight = 24f;
        /// <summary>
        /// The wiki line height
        /// </summary>
        private const float WikiLineHeight = 16f;
        /// <summary>
        /// The wiki wrap columns
        /// </summary>
        private const int WikiWrapColumns = 96;
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color WikiLinkColor = new Color(255, 216, 126, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color WikiLinkHoverColor = new Color(255, 243, 188, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color WikiLinkUnderline = new Color(193, 147, 68, 235);

        /// <summary>Number of wrapped detail lines visible in the encyclopedia detail pane.</summary>
        internal const int WikiDetailVisibleLines = 22;

        /// <summary>Counts the wrapped visual lines of one encyclopedia entry, including spacing blanks.</summary>
        /// <param name="entry">Entry to measure.</param>
        /// <returns>Total visual line count.</returns>
        internal static int CountWikiVisualLines(WikiEntry entry)
        {
            return BuildWikiDisplayLines(entry).Count;
        }

        /// <summary>Builds the wrapped visual lines (with adjusted link offsets) for an entry.</summary>
        /// <param name="entry">Entry to wrap.</param>
        /// <returns>Wrapped lines ready for the detail pane.</returns>
        public static List<WikiLine> BuildWikiDisplayLines(WikiEntry entry)
        {
            List<WikiLine> lines = new List<WikiLine>();
            BuildWikiVisualLines(entry, lines);
            return lines;
        }

        /// <summary>
        /// Builds the wiki visual lines using the specified entry
        /// </summary>
        /// <param name="entry">The entry</param>
        /// <param name="lines">The lines</param>
        private static void BuildWikiVisualLines(WikiEntry entry, List<WikiLine> lines)
        {
            lines.Clear();
            if (entry == null || entry.Lines == null)
            {
                return;
            }

            for (int i = 0; i < entry.Lines.Count; i++)
            {
                WikiLine line = entry.Lines[i];
                if (line == null || string.IsNullOrWhiteSpace(line.Text))
                {
                    continue;
                }

                if (line.Kind == WikiLineKind.Heading && lines.Count > 0)
                {
                    // Blank spacer between sections keeps dense stat blocks readable.
                    lines.Add(new WikiLine { Kind = WikiLineKind.Muted, Text = string.Empty });
                }

                string content = line.Kind == WikiLineKind.Heading ? line.Text.ToUpperInvariant() : line.Text;
                AppendWrappedWikiLines(lines, line, content, WikiWrapColumns);
            }
        }

        /// <summary>
        /// Appends the wrapped wiki lines using the specified lines
        /// </summary>
        /// <param name="lines">The lines</param>
        /// <param name="source">The source</param>
        /// <param name="content">The content</param>
        /// <param name="maxChars">The max chars</param>
        private static void AppendWrappedWikiLines(List<WikiLine> lines, WikiLine source, string content, int maxChars)
        {
            if (content == null || content.Length == 0)
            {
                return;
            }

            int paragraphStart = 0;
            while (paragraphStart <= content.Length)
            {
                int newline = content.IndexOf('\n', paragraphStart);
                int paragraphEnd = newline < 0 ? content.Length : newline;
                string paragraph = content.Substring(paragraphStart, paragraphEnd - paragraphStart);
                AppendWrappedParagraph(lines, source, paragraphStart, paragraph, maxChars);
                if (newline < 0)
                {
                    break;
                }

                paragraphStart = newline + 1;
            }
        }

        /// <summary>
        /// Appends the wrapped paragraph using the specified lines
        /// </summary>
        /// <param name="lines">The lines</param>
        /// <param name="source">The source</param>
        /// <param name="paragraphStart">The paragraph start</param>
        /// <param name="paragraph">The paragraph</param>
        /// <param name="maxChars">The max chars</param>
        private static void AppendWrappedParagraph(List<WikiLine> lines, WikiLine source, int paragraphStart, string paragraph, int maxChars)
        {
            if (maxChars < 8)
            {
                maxChars = 8;
            }

            if (paragraph.Length <= maxChars)
            {
                AddWrappedWikiLine(lines, source, paragraphStart, paragraph);
                return;
            }

            string[] tokens = paragraph.Split(' ');
            StringBuilder current = new StringBuilder();
            int lineStart = paragraphStart;
            int tokenStart = paragraphStart;
            for (int i = 0; i < tokens.Length; i++)
            {
                string token = tokens[i];
                if (current.Length > 0 && current.Length + 1 + token.Length > maxChars)
                {
                    AddWrappedWikiLine(lines, source, lineStart, current.ToString());
                    current.Clear();
                    lineStart = tokenStart;
                }

                if (current.Length > 0)
                {
                    current.Append(' ');
                }

                current.Append(token);
                tokenStart += token.Length + 1;
            }

            if (current.Length > 0)
            {
                AddWrappedWikiLine(lines, source, lineStart, current.ToString());
            }
        }

        /// <summary>
        /// Adds the wrapped wiki line using the specified lines
        /// </summary>
        /// <param name="lines">The lines</param>
        /// <param name="source">The source</param>
        /// <param name="sourceStart">The source start</param>
        /// <param name="text">The text</param>
        private static void AddWrappedWikiLine(List<WikiLine> lines, WikiLine source, int sourceStart, string text)
        {
            WikiLine wrapped = new WikiLine { Kind = source.Kind, Text = text };
            if (source.Links != null && source.Links.Count > 0 && text.Length > 0)
            {
                int sourceEnd = sourceStart + text.Length;
                for (int i = 0; i < source.Links.Count; i++)
                {
                    WikiLink link = source.Links[i];
                    int start = Math.Max(link.Start, sourceStart);
                    int end = Math.Min(link.Start + link.Length, sourceEnd);
                    if (start >= end)
                    {
                        continue;
                    }

                    wrapped.Links.Add(new WikiLink
                    {
                        Category = link.Category,
                        EntryId = link.EntryId,
                        TargetName = link.TargetName,
                        Start = start - sourceStart,
                        Length = end - start
                    });
                }
            }

            lines.Add(wrapped);
        }

        /// <summary>
        /// Draws the wiki using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawWiki(UiBatch ui, HudFrame frame)
        {
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            DrawScreenBackdrop(ui, frame, "ui_bg_campaign.bmp", true);
            DrawOriginalFrame(ui, frame);

            IReadOnlyList<WikiEntry> entries = _game.WikiEntries;
            int category = _game.WikiCategoryIndex;

            DrawScreenTitle(ui, w, Loc.T("wiki.title"), 1.25f);
            MenuButton(ui, w - 166f, 4f, 122f, 26f, Loc.T("menu.language"), _game.ToggleLanguage, "language", false, true, Loc.T("tip.language"));

            float tabGap = 6f;
            float tabW = (w - WikiLeftX * 2f - tabGap * (WikiCatalog.CategoryCount - 1)) / WikiCatalog.CategoryCount;
            for (int i = 0; i < WikiCatalog.CategoryCount; i++)
            {
                int index = i;
                MenuButton(ui, WikiLeftX + i * (tabW + tabGap), 62f, tabW, 32f,
                    Loc.T(WikiCatalog.CategoryLabelKeys[i]), () => _game.SetWikiCategory(index),
                    WikiCatalog.CategoryIcons[i], index == category, true, Loc.T(WikiCatalog.CategoryLabelKeys[i]), 0.98f);
            }

            // Left chapter list.
            UiTheme.DrawPanel(ui, WikiLeftX, WikiLeftY, WikiLeftW, WikiLeftH, true);
            _regions.Add(new Region { X = WikiLeftX, Y = WikiLeftY, W = WikiLeftW, H = WikiLeftH, OnClick = () => { } });
            int count = entries.Count;
            int selected = count > 0 ? Math.Clamp(_game.WikiEntryIndex, 0, count - 1) : 0;
            ui.Text(Loc.T("wiki.count", count > 0 ? selected + 1 : 0, count), WikiLeftX + 14f, WikiLeftY + 9f, UiTheme.Gold, 0.96f, UiTextAlign.Left, true);
            string categoryText = Loc.T(WikiCatalog.CategoryLabelKeys[category]);
            float categoryChipW = MathF.Min(WikiLeftW - 110f, MathF.Max(64f, categoryText.Length * BitmapFont.Advance * 0.84f + 24f));
            UiTheme.DrawChip(ui, WikiLeftX + WikiLeftW - 10f - categoryChipW, WikiLeftY + 6f, categoryChipW, 20f,
                UiTheme.FitTextExact(categoryText, categoryChipW - 16f, 0.84f), UiTheme.GoldDim, 0.84f);
            ui.Rect(WikiLeftX + 10f, WikiLeftY + 28f, WikiLeftW - 20f, 1f, new Color(96, 82, 58, 210));

            int visible = WikiCatalog.ListVisibleRows;
            int first = count <= visible ? 0 : Math.Clamp(selected - visible / 2, 0, count - visible);
            for (int row = 0; row < visible; row++)
            {
                int index = first + row;
                if (index >= count)
                {
                    break;
                }

                WikiEntry entry = entries[index];
                float rowX = WikiLeftX + 8f;
                float rowY = WikiLeftY + 34f + row * WikiRowHeight;
                float rowW = WikiLeftW - 16f;
                float rowH = 22f;
                bool hovered = _pointerX >= rowX && _pointerX <= rowX + rowW && _pointerY >= rowY && _pointerY <= rowY + rowH;
                bool isSelected = index == selected;
                Color fill = isSelected ? new Color(78, 94, 108, 255) : hovered ? new Color(46, 55, 64, 255) : new Color(20, 24, 29, 255);
                ui.Rect(rowX, rowY, rowW, rowH, fill);
                if (isSelected)
                {
                    ui.Rect(rowX, rowY, 3f, rowH, UiTheme.GoldBright);
                    ui.Rect(rowX, rowY, rowW, 1f, new Color(170, 148, 94, 220));
                }

                float iconSize = 16f;
                float iconX = rowX + 8f;
                float iconY = rowY + 3f;
                var iconImage = !string.IsNullOrEmpty(entry.Icon) ? UiAssets.Icon(entry.Icon) : null;
                var portrait = !string.IsNullOrEmpty(entry.PortraitSprite) ? UiAssets.Portrait(entry.PortraitSprite) : null;
                if (iconImage != null)
                {
                    ui.Image(iconImage, iconX, iconY, iconSize, iconSize);
                }
                else if (portrait != null)
                {
                    ui.Image(portrait, iconX, iconY, iconSize, iconSize);
                }

                ui.Text(UiTheme.FitTextExact(entry.Name, rowW - 38f, 0.96f), rowX + 32f, rowY + 5f, isSelected ? UiTheme.GoldBright : UiTheme.Parchment, 0.96f, UiTextAlign.Left, isSelected);
                _regions.Add(new Region { X = rowX, Y = rowY, W = rowW, H = rowH, Tooltip = entry.Name, CursorIcon = "guide", OnClick = () => _game.SelectWikiEntry(index) });
            }

            if (count > visible)
            {
                float trackX = WikiLeftX + WikiLeftW - 7f;
                float trackY = WikiLeftY + 34f;
                float trackH = visible * WikiRowHeight - 2f;
                ui.Rect(trackX, trackY, 3f, trackH, new Color(8, 10, 12, 190));
                float thumbH = MathF.Max(18f, trackH * visible / count);
                float thumbY = trackY + (trackH - thumbH) * first / MathF.Max(1f, count - visible);
                ui.Rect(trackX, thumbY, 3f, thumbH, UiTheme.Bronze);
            }

            // Right detail pane.
            float detailW = w - WikiDetailX - WikiLeftX;
            UiTheme.DrawPanel(ui, WikiDetailX, WikiLeftY, detailW, WikiDetailH, true);
            _regions.Add(new Region { X = WikiDetailX, Y = WikiLeftY, W = detailW, H = WikiDetailH, OnClick = () => { } });
            if (count == 0)
            {
                ui.Text(Loc.T("wiki.empty"), WikiDetailX + detailW * 0.5f, WikiLeftY + WikiDetailH * 0.5f, UiTheme.Dim, 1.1f, UiTextAlign.Center, false);
            }
            else
            {
                DrawWikiDetail(ui, entries[selected], selected, count, WikiDetailX, WikiLeftY, detailW);
            }

            float wikiBackX = w - WikiLeftX - 172f;
            ui.Text(UiTheme.FitTextExact(Loc.T("wiki.hint"), MathF.Max(80f, wikiBackX - 84f - WikiLeftX - 12f), 0.88f), WikiLeftX, 614f, UiTheme.Dim, 0.88f, UiTextAlign.Left, true);
            MenuIconButton(ui, wikiBackX - 84f, 610f, 36f, 30f, "arrow_left", _game.WikiGoBack, Loc.T("wiki.history_back"), false, _game.CanWikiGoBack);
            MenuIconButton(ui, wikiBackX - 44f, 610f, 36f, 30f, "arrow_right", _game.WikiGoForward, Loc.T("wiki.history_forward"), false, _game.CanWikiGoForward);
            MenuButton(ui, wikiBackX, 610f, 172f, 30f, Loc.T("wiki.back"), _game.CloseWiki, "back", false, true, Loc.T("wiki.back"));
        }

        /// <summary>
        /// Draws the wiki detail using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="entry">The entry</param>
        /// <param name="index">The index</param>
        /// <param name="count">The count</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        private void DrawWikiDetail(UiBatch ui, WikiEntry entry, int index, int count, float x, float y, float width)
        {
            float pad = 18f;
            float px = x + pad;
            float py = y + 16f;
            var portrait = !string.IsNullOrEmpty(entry.Icon) && entry.Icon.StartsWith("unit_", StringComparison.Ordinal)
                ? UiAssets.UnitPreviewPortrait(entry.Id)
                : null;

            if (portrait == null && !string.IsNullOrEmpty(entry.PortraitSprite))
            {
                portrait = UiAssets.Portrait(entry.PortraitSprite);
            }

            if (portrait != null)
            {
                UiTheme.DrawPortrait(ui, portrait, px, py, 108f, 108f, -1f, false);
            }
            else
            {
                ui.Rect(px + 2f, py + 3f, 108f, 108f, UiTheme.Shadow);
                ui.Rect(px, py, 108f, 108f, new Color(22, 27, 34, 255));
                ui.Rect(px, py, 108f, 2f, UiTheme.Bronze);
                ui.Rect(px, py + 106f, 108f, 2f, UiTheme.SteelDeep);
                ui.Rect(px, py, 2f, 108f, UiTheme.Bronze);
                ui.Rect(px + 106f, py, 2f, 108f, UiTheme.SteelDeep);
                var iconImage = !string.IsNullOrEmpty(entry.Icon) ? UiAssets.Icon(entry.Icon) : null;
                if (iconImage != null)
                {
                    ui.Image(iconImage, px + 22f, py + 22f, 64f, 64f);
                }
                else
                {
                    ui.Text(entry.Icon ?? "?", px + 54f, py + 44f, UiTheme.Gold, 1.4f, UiTextAlign.Center, false);
                }
            }

            float textX = x + 140f;
            float textW = width - 158f;
            ui.Text(UiTheme.FitTextExact(entry.Name, textW, 1.35f), textX, y + 22f, UiTheme.GoldBright, 1.35f, UiTextAlign.Left, true);
            float subtitleY = y + 54f;
            int subtitleIndex = 0;
            if (!string.IsNullOrEmpty(entry.Subtitle))
            {
                foreach (string line in Wrap(entry.Subtitle, Math.Max(32, (int) (textW / (BitmapFont.Advance * 0.95f)))))
                {
                    if (subtitleIndex >= 2)
                    {
                        break;
                    }

                    ui.Text(UiTheme.FitTextExact(line, textW, 0.95f), textX, subtitleY, UiTheme.Dim, 0.95f, UiTextAlign.Left, false);
                    subtitleY += 15f;
                    subtitleIndex++;
                }
            }

            UiTheme.DrawOrnament(ui, x + pad, y + 132f, width - pad * 2f, UiTheme.GoldDim);

            List<WikiLine> lines = new List<WikiLine>();
            BuildWikiVisualLines(entry, lines);
            int maxScroll = Math.Max(0, lines.Count - WikiDetailVisibleLines);
            int scroll = Math.Clamp(_game.WikiScroll, 0, maxScroll);
            float lineX = x + pad;
            float lineY = y + 146f;
            float lineAreaH = WikiDetailVisibleLines * WikiLineHeight;
            for (int i = 0; i < WikiDetailVisibleLines; i++)
            {
                int lineIndex = scroll + i;
                if (lineIndex >= lines.Count)
                {
                    break;
                }

                WikiLine line = lines[lineIndex];
                if (string.IsNullOrEmpty(line.Text))
                {
                    continue;
                }

                Color color;
                float scale = 1f;
                bool shadow = false;
                switch (line.Kind)
                {
                    case WikiLineKind.Heading:
                        color = UiTheme.Gold;
                        scale = 1.02f;
                        shadow = true;
                        break;
                    case WikiLineKind.Accent:
                        color = UiTheme.GoldBright;
                        shadow = true;
                        break;
                    case WikiLineKind.Muted:
                        color = UiTheme.Dim;
                        break;
                    default:
                        color = UiTheme.Parchment;
                        break;
                }

                DrawWikiTextLine(ui, line, lineX, lineY + i * WikiLineHeight, color, scale, shadow);
            }

            if (maxScroll > 0)
            {
                float trackX = x + width - 13f;
                float trackY = y + 144f;
                float trackH = lineAreaH - 4f;
                ui.Rect(trackX, trackY, 4f, trackH, new Color(8, 10, 12, 200));
                float thumbH = MathF.Max(22f, trackH * WikiDetailVisibleLines / lines.Count);
                float thumbY = trackY + (trackH - thumbH) * scroll / maxScroll;
                ui.Rect(trackX, thumbY, 4f, thumbH, UiTheme.Bronze);
            }
            else
            {
                float trackX = x + width - 13f;
                float trackY = y + 144f;
                ui.Rect(trackX, trackY, 4f, lineAreaH - 4f, new Color(8, 10, 12, 140));
            }
        }

        /// <summary>
        /// Draws the wiki text line using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="line">The line</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="color">The color</param>
        /// <param name="scale">The scale</param>
        /// <param name="shadow">The shadow</param>
        private void DrawWikiTextLine(UiBatch ui, WikiLine line, float x, float y, Color color, float scale, bool shadow)
        {
            if (string.IsNullOrEmpty(line.Text))
            {
                return;
            }

            if (line.Links == null || line.Links.Count == 0)
            {
                ui.Text(line.Text, x, y, color, scale, UiTextAlign.Left, shadow);
                return;
            }

            float advance = BitmapFont.Advance * scale;
            int cursor = 0;
            for (int i = 0; i < line.Links.Count; i++)
            {
                WikiLink link = line.Links[i];
                if (link.Start < cursor || link.Start < 0 || link.Length <= 0 || link.Start + link.Length > line.Text.Length)
                {
                    continue;
                }

                if (link.Start > cursor)
                {
                    ui.Text(line.Text.Substring(cursor, link.Start - cursor), x + cursor * advance, y, color, scale, UiTextAlign.Left, shadow);
                }

                string label = line.Text.Substring(link.Start, link.Length);
                float linkX = x + link.Start * advance;
                float linkW = label.Length * advance;
                float hitH = 15f * scale;
                bool hovered = _pointerX >= linkX - 1f && _pointerX <= linkX + linkW + 1f &&
                               _pointerY >= y - 1f && _pointerY <= y + hitH;
                if (hovered)
                {
                    ui.Rect(linkX - 1f, y - 1f, linkW + 2f, hitH, new Color(255, 214, 110, 42));
                }

                ui.Text(label, linkX, y, hovered ? WikiLinkHoverColor : WikiLinkColor, scale, UiTextAlign.Left, shadow);
                ui.Rect(linkX, y + 13f * scale, linkW, hovered ? 1.5f : 1f, hovered ? WikiLinkHoverColor : WikiLinkUnderline);
                int category = link.Category;
                string entryId = link.EntryId;
                _regions.Add(new Region
                {
                    X = linkX - 1f,
                    Y = y - 1f,
                    W = linkW + 2f,
                    H = hitH,
                    Tooltip = Loc.T("wiki.link_tip", link.TargetName), CursorIcon = "guide",
                    OnClick = () => _game.NavigateWikiLink(category, entryId)
                });
                cursor = link.Start + link.Length;
            }

            if (cursor < line.Text.Length)
            {
                ui.Text(line.Text.Substring(cursor), x + cursor * advance, y, color, scale, UiTextAlign.Left, shadow);
            }
        }
    }
}
