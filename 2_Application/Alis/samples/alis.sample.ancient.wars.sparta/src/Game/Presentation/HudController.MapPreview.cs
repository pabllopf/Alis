//  --------------------------------------------------------------------------
//  File:HudController.MapPreview.cs
//  Alis Sample RTS - tactical map preview and legend for the custom battle setup
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    public sealed partial class HudController
    {
        private SkirmishPreview _customPreview;
        private string _customPreviewKey = string.Empty;

        private SkirmishPreview GetCustomPreview(CustomMapInfo map)
        {
            if (_game.Database == null || map == null)
            {
                return null;
            }

            string key = map.MissionId + "|" + _game.CustomFactionIndex + "|" + _game.CustomOpponentCount + "|" + _game.CustomOpenSlots;
            for (int i = 0; i < _game.CustomOpponentCount; i++)
            {
                key += "|" + _game.CustomOpponentFaction(i) + "," + _game.CustomOpponentTeam(i);
            }

            if (key == _customPreviewKey)
            {
                return _customPreview;
            }

            string[] opponentFactions = new string[_game.CustomOpponentCount];
            int[] opponentTeams = new int[_game.CustomOpponentCount];
            for (int i = 0; i < _game.CustomOpponentCount; i++)
            {
                opponentFactions[i] = FrontEndCatalog.FactionIdForCampaign(_game.CustomOpponentFaction(i));
                opponentTeams[i] = _game.CustomOpponentTeam(i);
            }

            try
            {
                _customPreview = SkirmishBuilder.BuildPreview(_game.Database, map.MissionId,
                    FrontEndCatalog.FactionIdForCampaign(_game.CustomFactionIndex), _game.CustomOpponentCount,
                    _game.CustomOpenSlots, opponentFactions, _game.CustomTeam, opponentTeams);
            }
            catch (Exception)
            {
                _customPreview = null;
            }

            _customPreviewKey = key;
            return _customPreview;
        }

        /// <summary>Draws the tactical map preview with terrain, resource spots and starting bases.</summary>
        private void DrawCustomMapPreview(UiBatch ui, CustomMapInfo map, float x, float y, float w, float h)
        {
            ui.Rect(x, y, w, h, new Color(8, 10, 12, 252));
            ui.Rect(x, y, w, 2f, UiTheme.Bronze);
            ui.Rect(x, y + h - 2f, w, 2f, UiTheme.SteelDeep);
            ui.Rect(x, y, 2f, h, UiTheme.Bronze);
            ui.Rect(x + w - 2f, y, 2f, h, UiTheme.SteelDeep);

            SkirmishPreview preview = GetCustomPreview(map);
            if (preview == null || preview.Width <= 0 || preview.Height <= 0 || preview.Tiles.Count < preview.Height)
            {
                var fallback = UiAssets.Load(map.Art);
                if (fallback != null)
                {
                    ui.Image(fallback, x + 8f, y + 8f, w - 16f, h - 16f);
                }

                return;
            }

            const float pad = 8f;
            float availableW = MathF.Max(1f, w - pad * 2f);
            float availableH = MathF.Max(1f, h - pad * 2f);
            float cell = MathF.Min(availableW / preview.Width, availableH / preview.Height);
            float mapW = cell * preview.Width;
            float mapH = cell * preview.Height;
            float mapX = x + (w - mapW) * 0.5f;
            float mapY = y + (h - mapH) * 0.5f;

            ui.Rect(mapX - 3f, mapY - 3f, mapW + 6f, mapH + 6f, new Color(22, 26, 30, 255));
            for (int row = 0; row < preview.Height; row++)
            {
                string line = preview.Tiles[row] ?? string.Empty;
                Color runColor = PreviewTerrainColor(line.Length > 0 ? line[0] : '.');
                int runStart = 0;
                for (int col = 1; col <= preview.Width; col++)
                {
                    Color current = col < preview.Width
                        ? PreviewTerrainColor(col < line.Length ? line[col] : '.')
                        : new Color(0, 0, 0, 0);
                    if (col == preview.Width || !SamePreviewColor(current, runColor))
                    {
                        ui.Rect(mapX + runStart * cell, mapY + row * cell,
                            (col - runStart) * cell + 0.35f, cell + 0.35f, runColor);
                        runStart = col;
                        runColor = current;
                    }
                }
            }

            float marker = MathF.Max(2.4f, cell * 0.34f);
            float outline = MathF.Max(0.8f, marker * 0.22f);
            foreach (SkirmishPreviewResource node in preview.Resources)
            {
                if (node.Col < 0 || node.Row < 0 || node.Col >= preview.Width || node.Row >= preview.Height)
                {
                    continue;
                }

                Color color = PreviewResourceColor(node.Kind);
                float cx = mapX + (node.Col + 0.5f) * cell;
                float cy = mapY + (node.Row + 0.5f) * cell;
                ui.Rect(cx - marker * 0.5f - outline, cy - marker * 0.5f - outline,
                    marker + outline * 2f, marker + outline * 2f, new Color(8, 10, 12, 205));
                ui.Rect(cx - marker * 0.5f, cy - marker * 0.5f, marker, marker, color);
            }

            float stroke = MathF.Max(1f, cell * 0.12f);
            foreach (SkirmishPreviewBase item in preview.Bases)
            {
                if (item.Col < 0 || item.Row < 0 || item.Col + item.Width > preview.Width || item.Row + item.Height > preview.Height)
                {
                    continue;
                }

                Color color = BasePreviewColor(item.OwnerId);
                float bx = mapX + item.Col * cell;
                float by = mapY + item.Row * cell;
                float bw = item.Width * cell;
                float bh = item.Height * cell;
                ui.Rect(bx - stroke, by - stroke, bw + stroke * 2f, bh + stroke * 2f, new Color(8, 10, 12, 235));
                ui.Rect(bx, by, bw, bh, new Color(color.R, color.G, color.B, (byte) 220));
                ui.Rect(bx, by, bw, stroke, new Color(255, 242, 214, 230));
                ui.Rect(bx, by + bh - stroke, bw, stroke, new Color(25, 20, 14, 210));
                ui.Rect(bx, by, stroke, bh, new Color(255, 242, 214, 120));
                ui.Rect(bx + bw - stroke, by, stroke, bh, new Color(25, 20, 14, 150));
                float labelScale = MathF.Max(0.7f, MathF.Min(0.92f, bw / 32f));
                ui.Text((item.OwnerId + 1).ToString(), bx + bw * 0.5f,
                    by + (bh - 9f * labelScale) * 0.5f, new Color(255, 248, 226, 255),
                    labelScale, UiTextAlign.Center, true);
            }
        }

        /// <summary>Draws the resource counts and player-base colour legend beside the map preview.</summary>
        private void DrawCustomPreviewLegend(UiBatch ui, SkirmishPreview preview, float x, float y, float w, float h)
        {
            ui.Rect(x, y, w, h, new Color(12, 15, 19, 218));
            ui.Rect(x, y, w, 2f, UiTheme.Bronze);
            ui.Rect(x, y + h - 2f, w, 2f, UiTheme.SteelDeep);
            ui.Rect(x, y, 2f, h, UiTheme.Bronze);
            ui.Rect(x + w - 2f, y, 2f, h, UiTheme.SteelDeep);

            float textX = x + 10f;
            float maxText = w - 36f;
            ui.Text(UiTheme.FitText(Loc.T("custom.resources_title"), maxText + 10f, 0.84f),
                textX, y + 9f, UiTheme.GoldBright, 0.84f, UiTextAlign.Left, true);
            float rowY = y + 29f;
            DrawPreviewResourceRow(ui, textX, rowY, PreviewResourceColor("wood"),
                Loc.T("custom.resource_summary", Loc.T("hud.wood"), preview != null ? preview.WoodNodeCount : 0), maxText);
            rowY += 17f;
            DrawPreviewResourceRow(ui, textX, rowY, PreviewResourceColor("gold"),
                Loc.T("custom.resource_summary", Loc.T("hud.gold"), preview != null ? preview.GoldNodeCount : 0), maxText);
            rowY += 17f;
            DrawPreviewResourceRow(ui, textX, rowY, PreviewResourceColor("hunt"),
                Loc.T("custom.resource_summary", Loc.T("hud.food"), preview != null ? preview.HuntNodeCount : 0), maxText);

            float separatorY = y + 86f;
            ui.Rect(x + 10f, separatorY, w - 20f, 1f, new Color(76, 68, 54, 190));
            ui.Text(UiTheme.FitText(Loc.T("custom.bases_title"), maxText + 10f, 0.84f),
                textX, y + 96f, UiTheme.GoldBright, 0.84f, UiTextAlign.Left, true);

            float baseY = y + 117f;
            if (preview != null)
            {
                for (int i = 0; i < preview.Bases.Count && baseY < y + h - 22f; i++)
                {
                    SkirmishPreviewBase item = preview.Bases[i];
                    string label;
                    if (item.OwnerId <= 0)
                    {
                        label = Loc.T("custom.base_you") + " (" + FactionLabel(_game.CustomFactionIndex) + ")";
                    }
                    else
                    {
                        int opponentIndex = item.OwnerId - 1;
                        label = Loc.T("custom.ai_row", item.OwnerId) + " (" + FactionLabel(_game.CustomOpponentFaction(opponentIndex)) + ")";
                    }

                    DrawPreviewBaseRow(ui, textX, baseY, BasePreviewColor(item.OwnerId),
                        (item.OwnerId + 1) + " - " + label, maxText);
                    baseY += 16f;
                }
            }

            if (_game.CustomOpenSlots > 0)
            {
                ui.Text(UiTheme.FitText(Loc.T("custom.open_slots_value", _game.CustomOpenSlots), maxText + 10f, 0.7f),
                    textX, y + h - 18f, UiTheme.Muted, 0.7f, UiTextAlign.Left, false);
            }
        }

        private static void DrawPreviewResourceRow(UiBatch ui, float x, float y, Color color, string text, float maxText)
        {
            ui.Rect(x, y + 2f, 8f, 8f, new Color(8, 10, 12, 235));
            ui.Rect(x + 1f, y + 3f, 6f, 6f, color);
            ui.Text(UiTheme.FitText(text, maxText, 0.74f), x + 13f, y, UiTheme.Parchment, 0.74f, UiTextAlign.Left, false);
        }

        private static void DrawPreviewBaseRow(UiBatch ui, float x, float y, Color color, string text, float maxText)
        {
            ui.Rect(x, y, 11f, 11f, new Color(8, 10, 12, 240));
            ui.Rect(x + 1.5f, y + 1.5f, 8f, 8f, color);
            ui.Rect(x + 1.5f, y + 1.5f, 8f, 1f, new Color(255, 242, 214, 150));
            ui.Text(UiTheme.FitText(text, maxText, 0.72f), x + 16f, y - 1f, UiTheme.Parchment, 0.72f, UiTextAlign.Left, false);
        }

        private Color BasePreviewColor(int ownerId)
        {
            int colourIndex = ownerId <= 0 ? _game.CustomColorIndex : _game.CustomOpponentColour(ownerId - 1);
            return ArmyColor(colourIndex);
        }

        private static Color PreviewResourceColor(string kind)
        {
            switch (kind)
            {
                case "gold": return new Color(228, 186, 78, 255);
                case "hunt": return new Color(206, 126, 74, 255);
                default: return new Color(84, 164, 88, 255);
            }
        }

        private static Color PreviewTerrainColor(char terrain)
        {
            switch (terrain)
            {
                case '~': return new Color(36, 78, 112, 255);
                case '#': return new Color(86, 82, 76, 255);
                case ',': return new Color(176, 150, 108, 255);
                case 'f': return new Color(52, 96, 48, 255);
                default: return new Color(94, 130, 66, 255);
            }
        }

        private static bool SamePreviewColor(Color a, Color b)
        {
            return a.R == b.R && a.G == b.G && a.B == b.B && a.A == b.A;
        }
    }
}
