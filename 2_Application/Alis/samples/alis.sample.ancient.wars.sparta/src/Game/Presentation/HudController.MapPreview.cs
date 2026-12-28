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
    /// <summary>
    /// The hud controller class
    /// </summary>
    public sealed partial class HudController
    {
        /// <summary>
        /// The preview reference width
        /// </summary>
        private const int PreviewReferenceWidth = 56;
        /// <summary>
        /// The preview reference height
        /// </summary>
        private const int PreviewReferenceHeight = 40;
        /// <summary>
        /// The preview ruler step
        /// </summary>
        private const int PreviewRulerStep = 4;
        /// <summary>
        /// The preview scale tiles
        /// </summary>
        private const int PreviewScaleTiles = 8;

        /// <summary>
        /// The custom preview
        /// </summary>
        private SkirmishPreview _customPreview;
        /// <summary>
        /// The empty
        /// </summary>
        private string _customPreviewKey = string.Empty;

        /// <summary>
        /// Gets the custom preview using the specified map
        /// </summary>
        /// <param name="map">The map</param>
        /// <returns>The custom preview</returns>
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

        /// <summary>Draws the tactical map preview with detailed terrain, scale, resource spots and starting bases.</summary>
        private void DrawCustomMapPreview(UiBatch ui, CustomMapInfo map, float x, float y, float w, float h)
        {
            ui.Rect(x, y, w, h, new Color(8, 10, 12, 255));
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

            const float padX = 14f;
            const float padTop = 10f;
            const float bottomReserve = 34f;
            float contentX = x + padX;
            float contentY = y + padTop;
            float contentW = MathF.Max(1f, w - padX * 2f);
            float contentH = MathF.Max(1f, h - padTop - bottomReserve);
            DrawPreviewBoard(ui, contentX, contentY, contentW, contentH);

            // Public maps all share one scale so their real footprints are comparable; the 72x56
            // Debug testing ground only scales down when it would otherwise overflow the frame.
            float referenceCell = MathF.Min(contentW / PreviewReferenceWidth, contentH / PreviewReferenceHeight);
            float cell = referenceCell;
            if (preview.Width > PreviewReferenceWidth || preview.Height > PreviewReferenceHeight)
            {
                cell = MathF.Min(contentW / preview.Width, contentH / preview.Height);
            }

            cell = MathF.Max(1f, cell);
            float mapW = cell * preview.Width;
            float mapH = cell * preview.Height;
            float mapX = contentX + (contentW - mapW) * 0.5f;
            float mapY = contentY + (contentH - mapH) * 0.5f;

            DrawPreviewFrame(ui, mapX, mapY, mapW, mapH);
            DrawPreviewTerrain(ui, preview, mapX, mapY, cell);
            DrawPreviewChunkGrid(ui, preview, mapX, mapY, mapW, mapH, cell);
            DrawPreviewRulers(ui, preview, mapX, mapY, cell);
            DrawPreviewResources(ui, preview, mapX, mapY, cell);
            DrawPreviewBases(ui, preview, mapX, mapY, cell);
            DrawPreviewScale(ui, preview, x, y, w, h, cell);
        }

        /// <summary>Draws the resource counts and player-base colour legend beside the map preview.</summary>
        private void DrawCustomPreviewLegend(UiBatch ui, SkirmishPreview preview, float x, float y, float w, float h)
        {
            ui.Rect(x, y, w, h, new Color(12, 15, 19, 255));
            ui.Rect(x, y, w, 2f, UiTheme.Bronze);
            ui.Rect(x, y + h - 2f, w, 2f, UiTheme.SteelDeep);
            ui.Rect(x, y, 2f, h, UiTheme.Bronze);
            ui.Rect(x + w - 2f, y, 2f, h, UiTheme.SteelDeep);

            float textX = x + 10f;
            float maxText = w - 38f;
            DrawLegendChip(ui, textX, y + 5f, w - 20f, Loc.T("custom.resources_title"), UiTheme.Gold);
            float rowY = y + 31f;
            DrawPreviewResourceRow(ui, textX, rowY, "wood", PreviewResourceColor("wood"),
                Loc.T("custom.resource_summary", Loc.T("hud.wood"), preview != null ? preview.WoodNodeCount : 0), maxText);
            rowY += 19f;
            DrawPreviewResourceRow(ui, textX, rowY, "gold", PreviewResourceColor("gold"),
                Loc.T("custom.resource_summary", Loc.T("hud.gold"), preview != null ? preview.GoldNodeCount : 0), maxText);
            rowY += 19f;
            DrawPreviewResourceRow(ui, textX, rowY, "food", PreviewResourceColor("hunt"),
                Loc.T("custom.resource_summary", Loc.T("hud.food"), preview != null ? preview.HuntNodeCount : 0), maxText);

            float separatorY = y + 89f;
            ui.Rect(x + 10f, separatorY, w - 20f, 1f, new Color(76, 68, 54, 190));
            DrawLegendChip(ui, textX, y + 95f, w - 20f, Loc.T("custom.bases_title"), UiTheme.Gold);

            float bottomReserve = _game.CustomOpenSlots > 0 ? 22f : 6f;
            float baseY = y + 121f;
            if (preview != null)
            {
                for (int i = 0; i < preview.Bases.Count && baseY + 12f <= y + h - bottomReserve; i++)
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
                    baseY += 18f;
                }
            }

            if (_game.CustomOpenSlots > 0)
            {
                ui.Text(UiTheme.FitTextExact(Loc.T("custom.open_slots_value", _game.CustomOpenSlots), w - 20f, 0.84f),
                    textX, y + h - 20f, UiTheme.Dim, 0.84f, UiTextAlign.Left, false);
            }
        }

        /// <summary>Draws one themed legend header chip with a fitted label.</summary>
        private static void DrawLegendChip(UiBatch ui, float x, float y, float maxWidth, string label, Color accent)
        {
            string fitted = UiTheme.FitTextExact(label, maxWidth - 18f, 0.84f);
            float chipW = MathF.Min(maxWidth, MathF.Max(60f, fitted.Length * BitmapFont.Advance * 0.84f + 24f));
            UiTheme.DrawChip(ui, x, y, chipW, 20f, fitted, accent, 0.84f);
        }

        /// <summary>
        /// Draws the preview board using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        private static void DrawPreviewBoard(UiBatch ui, float x, float y, float w, float h)
        {
            ui.Rect(x, y, w, h, new Color(10, 14, 18, 255));
            ui.Rect(x, y, w, 1f, new Color(72, 78, 82, 130));
            ui.Rect(x, y, 1f, h, new Color(72, 78, 82, 130));
            for (float gx = x + 24f; gx < x + w; gx += 24f)
            {
                ui.Rect(gx, y, 1f, h, new Color(88, 102, 110, 24));
            }

            for (float gy = y + 24f; gy < y + h; gy += 24f)
            {
                ui.Rect(x, gy, w, 1f, new Color(88, 102, 110, 24));
            }
        }

        /// <summary>
        /// Draws the preview frame using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="mapX">The map</param>
        /// <param name="mapY">The map</param>
        /// <param name="mapW">The map</param>
        /// <param name="mapH">The map</param>
        private static void DrawPreviewFrame(UiBatch ui, float mapX, float mapY, float mapW, float mapH)
        {
            ui.Rect(mapX + 3f, mapY + 4f, mapW, mapH, new Color(0, 0, 0, 125));
            ui.Rect(mapX - 5f, mapY - 5f, mapW + 10f, mapH + 10f, new Color(18, 22, 27, 255));
            ui.Rect(mapX - 4f, mapY - 4f, mapW + 8f, mapH + 8f, new Color(116, 98, 64, 255));
            ui.Rect(mapX - 2.5f, mapY - 2.5f, mapW + 5f, mapH + 5f, new Color(6, 8, 10, 255));
            Color pin = new Color(236, 214, 160, 210);
            ui.Rect(mapX - 4f, mapY - 4f, 2f, 2f, pin);
            ui.Rect(mapX + mapW + 2f, mapY - 4f, 2f, 2f, pin);
            ui.Rect(mapX - 4f, mapY + mapH + 2f, 2f, 2f, pin);
            ui.Rect(mapX + mapW + 2f, mapY + mapH + 2f, 2f, 2f, pin);
        }

        /// <summary>
        /// Draws the preview terrain using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="preview">The preview</param>
        /// <param name="mapX">The map</param>
        /// <param name="mapY">The map</param>
        /// <param name="cell">The cell</param>
        private static void DrawPreviewTerrain(UiBatch ui, SkirmishPreview preview, float mapX, float mapY, float cell)
        {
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

            float foam = MathF.Max(0.8f, cell * 0.13f);
            float shore = MathF.Max(0.8f, cell * 0.15f);
            for (int row = 0; row < preview.Height; row++)
            {
                for (int col = 0; col < preview.Width; col++)
                {
                    char terrain = PreviewTerrainAt(preview, col, row);
                    float tx = mapX + col * cell;
                    float ty = mapY + row * cell;
                    int hash = PreviewHash(col, row);
                    switch (terrain)
                    {
                        case '~':
                            if ((hash & 3) == 0)
                            {
                                float wx = tx + cell * (0.14f + ((hash >> 2) & 3) * 0.12f);
                                float wy = ty + cell * (0.34f + ((hash >> 4) & 1) * 0.28f);
                                float ww = cell * (0.26f + ((hash >> 5) & 1) * 0.18f);
                                ui.Rect(wx, wy, ww, MathF.Max(0.8f, cell * 0.10f), new Color(108, 156, 186, 150));
                            }
                            else if ((hash & 15) == 5)
                            {
                                ui.Rect(tx + cell * 0.16f, ty + cell * 0.56f, cell * 0.58f, MathF.Max(0.8f, cell * 0.10f),
                                    new Color(24, 58, 88, 150));
                            }

                            Color waterFoam = new Color(178, 214, 226, 175);
                            if (PreviewTerrainAt(preview, col, row - 1) != '~')
                            {
                                ui.Rect(tx, ty, cell + 0.35f, foam, waterFoam);
                            }

                            if (PreviewTerrainAt(preview, col, row + 1) != '~')
                            {
                                ui.Rect(tx, ty + cell - foam, cell + 0.35f, foam, waterFoam);
                            }

                            if (PreviewTerrainAt(preview, col - 1, row) != '~')
                            {
                                ui.Rect(tx, ty, foam, cell + 0.35f, waterFoam);
                            }

                            if (PreviewTerrainAt(preview, col + 1, row) != '~')
                            {
                                ui.Rect(tx + cell - foam, ty, foam, cell + 0.35f, waterFoam);
                            }

                            break;
                        case '#':
                            ui.Rect(tx + cell * 0.12f, ty + cell * 0.12f, cell * 0.44f, cell * 0.30f,
                                new Color(132, 126, 114, 180));
                            ui.Rect(tx + cell * 0.48f, ty + cell * 0.48f, cell * 0.36f, cell * 0.34f,
                                new Color(48, 46, 44, 165));
                            if ((hash & 7) == 0)
                            {
                                ui.Rect(tx + cell * 0.24f, ty + cell * 0.58f, cell * 0.30f, MathF.Max(0.8f, cell * 0.09f),
                                    new Color(40, 38, 36, 190));
                            }

                            DrawPreviewShoreEdges(ui, preview, col, row, tx, ty, cell, true);
                            break;
                        case 'f':
                            float leafW = cell * 0.36f;
                            float leafH = cell * 0.32f;
                            float ox = ((hash & 3) * 0.18f) * cell;
                            float oy = (((hash >> 2) & 3) * 0.15f) * cell;
                            ui.Rect(tx + cell * 0.10f + ox, ty + cell * 0.12f + oy, leafW, leafH, new Color(28, 66, 34, 155));
                            if ((hash & 1) == 0)
                            {
                                ui.Rect(tx + cell * 0.42f, ty + cell * 0.40f, leafW * 0.72f, leafH * 0.72f,
                                    new Color(86, 140, 66, 160));
                            }

                            if ((hash & 7) == 0)
                            {
                                ui.Rect(tx + cell * 0.45f, ty + cell * 0.72f, MathF.Max(0.8f, cell * 0.11f), cell * 0.22f,
                                    new Color(96, 72, 42, 175));
                            }

                            DrawPreviewShoreEdges(ui, preview, col, row, tx, ty, cell, false);
                            break;
                        case ',':
                            if ((hash & 3) == 0)
                            {
                                ui.Rect(tx + cell * (0.20f + ((hash >> 2) & 3) * 0.12f),
                                    ty + cell * (0.20f + ((hash >> 4) & 3) * 0.14f),
                                    cell * 0.30f, MathF.Max(0.8f, cell * 0.10f), new Color(210, 186, 138, 165));
                            }
                            else if ((hash & 7) == 2)
                            {
                                ui.Rect(tx + cell * (0.32f + ((hash >> 3) & 1) * 0.18f),
                                    ty + cell * 0.62f, cell * 0.24f, MathF.Max(0.8f, cell * 0.09f),
                                    new Color(132, 108, 72, 150));
                            }

                            DrawPreviewShoreEdges(ui, preview, col, row, tx, ty, cell, false);
                            break;
                        default:
                            if ((hash & 3) == 0)
                            {
                                Color speck = (hash & 4) == 0
                                    ? new Color(122, 158, 86, 155)
                                    : new Color(72, 108, 52, 150);
                                ui.Rect(tx + cell * (0.16f + ((hash >> 4) & 3) * 0.16f),
                                    ty + cell * (0.20f + ((hash >> 6) & 3) * 0.16f),
                                    MathF.Max(0.8f, cell * 0.16f), MathF.Max(0.8f, cell * 0.12f), speck);
                            }

                            DrawPreviewShoreEdges(ui, preview, col, row, tx, ty, cell, false);
                            break;
                    }
                }
            }
        }

        /// <summary>
        /// Draws the preview shore edges using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="preview">The preview</param>
        /// <param name="col">The col</param>
        /// <param name="row">The row</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="cell">The cell</param>
        /// <param name="rock">The rock</param>
        private static void DrawPreviewShoreEdges(UiBatch ui, SkirmishPreview preview, int col, int row,
            float x, float y, float cell, bool rock)
        {
            bool top = PreviewTerrainAt(preview, col, row - 1) == '~';
            bool bottom = PreviewTerrainAt(preview, col, row + 1) == '~';
            bool left = PreviewTerrainAt(preview, col - 1, row) == '~';
            bool right = PreviewTerrainAt(preview, col + 1, row) == '~';
            if (!top && !bottom && !left && !right)
            {
                return;
            }

            float thickness = MathF.Max(0.8f, cell * 0.15f);
            Color color = rock ? new Color(196, 206, 202, 190) : new Color(226, 210, 162, 195);
            if (top)
            {
                ui.Rect(x, y, cell + 0.35f, thickness, color);
            }

            if (bottom)
            {
                ui.Rect(x, y + cell - thickness, cell + 0.35f, thickness, color);
            }

            if (left)
            {
                ui.Rect(x, y, thickness, cell + 0.35f, color);
            }

            if (right)
            {
                ui.Rect(x + cell - thickness, y, thickness, cell + 0.35f, color);
            }
        }

        /// <summary>
        /// Draws the preview chunk grid using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="preview">The preview</param>
        /// <param name="mapX">The map</param>
        /// <param name="mapY">The map</param>
        /// <param name="mapW">The map</param>
        /// <param name="mapH">The map</param>
        /// <param name="cell">The cell</param>
        private static void DrawPreviewChunkGrid(UiBatch ui, SkirmishPreview preview, float mapX, float mapY,
            float mapW, float mapH, float cell)
        {
            int step = Math.Max(4, preview.ChunkSize);
            Color line = new Color(8, 12, 16, 75);
            for (int col = step; col < preview.Width; col += step)
            {
                ui.Rect(mapX + col * cell, mapY, 1f, mapH, line);
            }

            for (int row = step; row < preview.Height; row += step)
            {
                ui.Rect(mapX, mapY + row * cell, mapW, 1f, line);
            }
        }

        /// <summary>
        /// Draws the preview rulers using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="preview">The preview</param>
        /// <param name="mapX">The map</param>
        /// <param name="mapY">The map</param>
        /// <param name="cell">The cell</param>
        private static void DrawPreviewRulers(UiBatch ui, SkirmishPreview preview, float mapX, float mapY, float cell)
        {
            int majorStep = Math.Max(8, preview.ChunkSize);
            Color minorColor = new Color(160, 144, 104, 175);
            Color majorColor = new Color(236, 214, 160, 215);
            for (int col = 0; col <= preview.Width; col += PreviewRulerStep)
            {
                bool major = col % majorStep == 0;
                float tx = mapX + col * cell;
                ui.Rect(tx, mapY - (major ? 9f : 7f), 1f, major ? 5f : 3f, major ? majorColor : minorColor);
            }

            for (int row = 0; row <= preview.Height; row += PreviewRulerStep)
            {
                bool major = row % majorStep == 0;
                float ty = mapY + row * cell;
                ui.Rect(mapX - (major ? 9f : 7f), ty, major ? 5f : 3f, 1f, major ? majorColor : minorColor);
            }
        }

        /// <summary>
        /// Draws the preview resources using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="preview">The preview</param>
        /// <param name="mapX">The map</param>
        /// <param name="mapY">The map</param>
        /// <param name="cell">The cell</param>
        private static void DrawPreviewResources(UiBatch ui, SkirmishPreview preview, float mapX, float mapY, float cell)
        {
            float marker = MathF.Max(4.2f, cell * 0.58f);
            float outline = MathF.Max(0.8f, cell * 0.10f);
            foreach (SkirmishPreviewResource node in preview.Resources)
            {
                if (node.Col < 0 || node.Row < 0 || node.Col >= preview.Width || node.Row >= preview.Height)
                {
                    continue;
                }

                float cx = mapX + (node.Col + 0.5f) * cell;
                float cy = mapY + (node.Row + 0.5f) * cell;
                float mx = cx - marker * 0.5f;
                float my = cy - marker * 0.5f;
                ui.Rect(mx - outline, my - outline, marker + outline * 2f, marker + outline * 2f,
                    new Color(8, 10, 12, 225));
                switch (node.Kind)
                {
                    case "gold":
                        ui.Rect(mx, my, marker, marker, new Color(116, 88, 32, 255));
                        ui.Rect(mx + marker * 0.14f, my + marker * 0.14f, marker * 0.72f, marker * 0.72f,
                            new Color(232, 190, 82, 255));
                        ui.Rect(mx + marker * 0.28f, my + marker * 0.28f, marker * 0.24f, marker * 0.24f,
                            new Color(255, 234, 150, 235));
                        ui.Rect(mx + marker * 0.62f, my + marker * 0.62f, marker * 0.18f, marker * 0.18f,
                            new Color(128, 92, 30, 235));
                        break;
                    case "hunt":
                        ui.Rect(mx, my, marker, marker, new Color(92, 50, 32, 255));
                        ui.Rect(mx + marker * 0.16f, my + marker * 0.18f, marker * 0.68f, marker * 0.64f,
                            new Color(206, 126, 74, 255));
                        ui.Rect(mx + marker * 0.26f, my + marker * 0.10f, marker * 0.12f, marker * 0.28f,
                            new Color(242, 224, 192, 235));
                        ui.Rect(mx + marker * 0.62f, my + marker * 0.10f, marker * 0.12f, marker * 0.28f,
                            new Color(242, 224, 192, 235));
                        ui.Rect(mx + marker * 0.42f, my + marker * 0.48f, marker * 0.16f, marker * 0.18f,
                            new Color(88, 44, 28, 235));
                        break;
                    default:
                        ui.Rect(mx, my, marker, marker, new Color(38, 78, 42, 255));
                        ui.Rect(mx + marker * 0.14f, my + marker * 0.14f, marker * 0.72f, marker * 0.52f,
                            new Color(92, 158, 80, 255));
                        ui.Rect(mx + marker * 0.20f, my + marker * 0.20f, marker * 0.28f, marker * 0.20f,
                            new Color(128, 190, 102, 235));
                        ui.Rect(mx + marker * 0.42f, my + marker * 0.62f, marker * 0.16f, marker * 0.30f,
                            new Color(112, 82, 48, 255));
                        break;
                }
            }
        }

        /// <summary>
        /// Draws the preview bases using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="preview">The preview</param>
        /// <param name="mapX">The map</param>
        /// <param name="mapY">The map</param>
        /// <param name="cell">The cell</param>
        private void DrawPreviewBases(UiBatch ui, SkirmishPreview preview, float mapX, float mapY, float cell)
        {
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
                ui.Rect(bx - stroke * 1.6f, by - stroke * 1.6f, bw + stroke * 3.2f, bh + stroke * 3.2f,
                    new Color(8, 10, 12, 240));
                if (item.IsHuman)
                {
                    ui.Rect(bx - stroke * 1.15f, by - stroke * 1.15f, bw + stroke * 2.3f, MathF.Max(1f, stroke * 0.55f),
                        UiTheme.GoldBright);
                    ui.Rect(bx - stroke * 1.15f, by + bh + stroke * 0.60f, bw + stroke * 2.3f, MathF.Max(1f, stroke * 0.55f),
                        UiTheme.GoldBright);
                }

                ui.Rect(bx, by, bw, bh, PreviewShade(color, 0, 225));
                float battlement = MathF.Max(1.5f, bh * 0.18f);
                ui.Rect(bx, by, bw, battlement, PreviewShade(color, 38, 245));
                for (int crenel = 0; crenel < 3; crenel++)
                {
                    float cw = MathF.Max(1f, bw * 0.10f);
                    ui.Rect(bx + bw * (0.18f + crenel * 0.26f), by - stroke * 0.6f, cw, stroke * 1.2f,
                        PreviewShade(color, 38, 245));
                }

                float keepW = bw * 0.42f;
                float keepH = bh * 0.32f;
                ui.Rect(bx + (bw - keepW) * 0.5f, by + battlement + bh * 0.08f, keepW, keepH,
                    PreviewShade(color, 24, 238));
                ui.Rect(bx + (bw - keepW) * 0.5f, by + battlement + bh * 0.08f, keepW, MathF.Max(1f, stroke * 0.5f),
                    new Color(255, 242, 214, 130));
                ui.Rect(bx + bw * 0.5f - bw * 0.05f, by + bh * 0.58f, bw * 0.10f, bh * 0.20f,
                    new Color(25, 20, 14, 210));
                ui.Rect(bx, by, bw, stroke, new Color(255, 242, 214, 230));
                ui.Rect(bx, by + bh - stroke, bw, stroke, new Color(25, 20, 14, 210));
                ui.Rect(bx, by, stroke, bh, new Color(255, 242, 214, 120));
                ui.Rect(bx + bw - stroke, by, stroke, bh, new Color(25, 20, 14, 150));

                float plate = MathF.Max(13f, MathF.Min(17f, bh * 0.56f));
                ui.Rect(bx + (bw - plate) * 0.5f, by + (bh - plate) * 0.5f, plate, plate, new Color(8, 10, 12, 225));
                ui.Rect(bx + (bw - plate) * 0.5f, by + (bh - plate) * 0.5f, plate, 1f, new Color(236, 214, 160, 175));
                float labelScale = MathF.Max(0.78f, MathF.Min(0.92f, plate / 14f));
                ui.Text((item.OwnerId + 1).ToString(), bx + bw * 0.5f,
                    by + (bh - BitmapFont.LineHeight * labelScale) * 0.5f, new Color(255, 248, 226, 255),
                    labelScale, UiTextAlign.Center, true);
            }
        }

        /// <summary>
        /// Draws the preview scale using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="preview">The preview</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="cell">The cell</param>
        private static void DrawPreviewScale(UiBatch ui, SkirmishPreview preview, float x, float y, float w, float h, float cell)
        {
            float textY = y + h - 22f;
            ui.Text(UiTheme.FitTextExact(Loc.T("custom.map_size", preview.Width, preview.Height), w * 0.55f, 0.82f), x + 12f, textY,
                UiTheme.Dim, 0.82f, UiTextAlign.Left, false);
            float scaleW = MathF.Max(18f, PreviewScaleTiles * cell);
            float scaleX = x + w - 14f - scaleW;
            float barY = y + h - 11f;
            Color barColor = new Color(214, 196, 146, 215);
            ui.Rect(scaleX, barY, scaleW, 1.5f, barColor);
            ui.Rect(scaleX, barY - 2.5f, 1.5f, 6f, barColor);
            ui.Rect(scaleX + scaleW - 1.5f, barY - 2.5f, 1.5f, 6f, barColor);
            ui.Rect(scaleX + scaleW * 0.5f - 0.5f, barY - 1.5f, 1f, 4.5f, new Color(214, 196, 146, 170));
            ui.Text(UiTheme.FitTextExact(Loc.T("custom.map_scale", PreviewScaleTiles), w * 0.35f, 0.82f), x + w - 12f, textY,
                UiTheme.Dim, 0.82f, UiTextAlign.Right, false);
        }

        /// <summary>
        /// Draws the preview resource row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="iconName">The icon name</param>
        /// <param name="color">The color</param>
        /// <param name="text">The text</param>
        /// <param name="maxText">The max text</param>
        private static void DrawPreviewResourceRow(UiBatch ui, float x, float y, string iconName, Color color, string text, float maxText)
        {
            var icon = UiAssets.Icon(iconName);
            if (icon != null)
            {
                ui.Image(icon, x - 1f, y - 3f, 15f, 15f);
            }
            else
            {
                ui.Rect(x, y + 2f, 8f, 8f, new Color(8, 10, 12, 235));
                ui.Rect(x + 1f, y + 3f, 6f, 6f, color);
            }

            ui.Text(UiTheme.FitTextExact(text, maxText, 0.84f), x + 16f, y, UiTheme.Parchment, 0.84f, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Draws the preview base row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="color">The color</param>
        /// <param name="text">The text</param>
        /// <param name="maxText">The max text</param>
        private static void DrawPreviewBaseRow(UiBatch ui, float x, float y, Color color, string text, float maxText)
        {
            ui.Rect(x, y, 11f, 11f, new Color(8, 10, 12, 240));
            ui.Rect(x + 1.5f, y + 1.5f, 8f, 8f, color);
            ui.Rect(x + 1.5f, y + 1.5f, 8f, 1f, new Color(255, 242, 214, 150));
            ui.Text(UiTheme.FitTextExact(text, maxText, 0.84f), x + 16f, y - 1f, UiTheme.Parchment, 0.84f, UiTextAlign.Left, false);
        }

        /// <summary>
        /// Bases the preview color using the specified owner id
        /// </summary>
        /// <param name="ownerId">The owner id</param>
        /// <returns>The color</returns>
        private Color BasePreviewColor(int ownerId)
        {
            int colourIndex = ownerId <= 0 ? _game.CustomColorIndex : _game.CustomOpponentColour(ownerId - 1);
            return ArmyColor(colourIndex);
        }

        /// <summary>
        /// Previews the resource color using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The color</returns>
        private static Color PreviewResourceColor(string kind)
        {
            switch (kind)
            {
                case "gold": return new Color(228, 186, 78, 255);
                case "hunt": return new Color(206, 126, 74, 255);
                default: return new Color(84, 164, 88, 255);
            }
        }

        /// <summary>
        /// Previews the terrain color using the specified terrain
        /// </summary>
        /// <param name="terrain">The terrain</param>
        /// <returns>The color</returns>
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

        /// <summary>
        /// Previews the terrain at using the specified preview
        /// </summary>
        /// <param name="preview">The preview</param>
        /// <param name="col">The col</param>
        /// <param name="row">The row</param>
        /// <returns>The char</returns>
        private static char PreviewTerrainAt(SkirmishPreview preview, int col, int row)
        {
            if (preview == null || col < 0 || row < 0 || row >= preview.Tiles.Count)
            {
                return '#';
            }

            string line = preview.Tiles[row] ?? string.Empty;
            return col < line.Length ? line[col] : '.';
        }

        /// <summary>
        /// Previews the hash using the specified col
        /// </summary>
        /// <param name="col">The col</param>
        /// <param name="row">The row</param>
        /// <returns>The int</returns>
        private static int PreviewHash(int col, int row)
        {
            unchecked
            {
                uint value = (uint) (col * 374761393) ^ (uint) (row * 668265263);
                value = (value ^ (value >> 13)) * 1274126177u;
                return (int) ((value ^ (value >> 16)) & 0x7FFFFFFF);
            }
        }

        /// <summary>
        /// Previews the shade using the specified color
        /// </summary>
        /// <param name="color">The color</param>
        /// <param name="delta">The delta</param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color PreviewShade(Color color, int delta, byte alpha)
        {
            return new Color(
                (byte) Math.Clamp(color.R + delta, 0, 255),
                (byte) Math.Clamp(color.G + delta, 0, 255),
                (byte) Math.Clamp(color.B + delta, 0, 255),
                alpha);
        }

        /// <summary>
        /// Sames the preview color using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The bool</returns>
        private static bool SamePreviewColor(Color a, Color b)
        {
            return a.R == b.R && a.G == b.G && a.B == b.B && a.A == b.A;
        }
    }
}
