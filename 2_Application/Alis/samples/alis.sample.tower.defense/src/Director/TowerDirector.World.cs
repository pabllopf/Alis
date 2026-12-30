// --------------------------------------------------------------------------
//  File:TowerDirector.World.cs
//  Alis: Tower Defense - Last Bastion - map, entities, effects and debug rendering
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.TowerDefense
{
    /// <summary>
    /// The tower director class
    /// </summary>
    public sealed partial class TowerDirector
    {
        /// <summary>
        /// Draws the world using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWorld(UiBatch ui)
        {
            float shx = _game.ShakeX;
            float shy = _game.ShakeY;
            DrawGround(ui, shx, shy);
            DrawBase(ui, shx, shy);
            DrawDecorations(ui, shx, shy);
            DrawSpawnPortals(ui, shx, shy);
            DrawRangesAndHighlights(ui, shx, shy);
            DrawEntities(ui, shx, shy);
            DrawGhostPreview(ui, shx, shy);
            DrawBaseHealthBar(ui, shx, shy);
            DrawProjectiles(ui, shx, shy);
            DrawParticles(ui, shx, shy);
            DrawFloatingTexts(ui, shx, shy);
        }

        /// <summary>
        /// Draws the ground using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawGround(UiBatch ui, float shx, float shy)
        {
            TowerGridMap map = _game.Map;
            float tile = map.TileSize;
            for (int y = 0; y < map.Rows; y++)
            {
                for (int x = 0; x < map.Columns; x++)
                {
                    GridCell cell = map.Cells[x, y];
                    float px = cell.WorldX + shx;
                    float py = cell.WorldY + shy;
                    int grassVariant = ((x * 7 + y * 13 + x * y * 3) & 3) + 1;
                    string grass = "Tiles/grass_" + grassVariant + ".bmp";
                    switch (cell.Terrain)
                    {
                        case TileTerrain.Grass:
                            DrawTile(ui, grass, px, py, tile);
                            break;
                        case TileTerrain.Blocked:
                            DrawTile(ui, "Tiles/forest.bmp", px, py, tile);
                            break;
                        case TileTerrain.Rock:
                            DrawTile(ui, grass, px, py, tile);
                            break;
                        case TileTerrain.Water:
                            DrawWaterTile(ui, x, y, px, py, tile);
                            break;
                        case TileTerrain.Base:
                            DrawTile(ui, "Tiles/base_floor.bmp", px, py, tile);
                            break;
                        case TileTerrain.Buildable:
                            DrawTile(ui, grass, px, py, tile);
                            DrawTile(ui, "Tiles/buildable.bmp", px, py, tile);
                            break;
                        case TileTerrain.Path:
                            if (cell.IsBridge)
                            {
                                DrawWaterTile(ui, x, y, px, py, tile);
                                DrawTile(ui, "Tiles/bridge.bmp", px, py, tile, null,
                                    cell.BridgeVertical ? 90f : 0f);
                            }
                            else
                            {
                                DrawTile(ui, grass, px, py, tile);
                                int mask = map.GetPathMask(x, y);
                                DrawTile(ui, "Tiles/path_mask_" + mask + ".bmp", px, py, tile);
                            }

                            break;
                    }
                }
            }
        }

        /// <summary>
        /// Draws the tile using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="resource">The resource</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        /// <param name="tint">The tint</param>
        /// <param name="rotation">The rotation</param>
        private void DrawTile(UiBatch ui, string resource, float x, float y, float size, Color? tint = null,
            float rotation = 0f)
        {
            Image image = GetImage(resource);
            if (image != null)
            {
                ui.ImageRegion(image, x, y, size, size, 0f, 0f, image.Width, image.Height, tint, rotation);
            }
            else
            {
                ui.Rect(x, y, size, size, new Color(52, 92, 58, 255));
            }
        }

        /// <summary>
        /// Draws the water tile using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="px">The px</param>
        /// <param name="py">The py</param>
        /// <param name="size">The size</param>
        private void DrawWaterTile(UiBatch ui, int x, int y, float px, float py, float size)
        {
            int frame = (((int) (_time * 2.4f) + x + y) & 1) + 1;
            DrawTile(ui, "Tiles/water_" + frame + ".bmp", px, py, size);
        }

        /// <summary>
        /// Draws the base using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawBase(UiBatch ui, float shx, float shy)
        {
            float cx = _game.Map.BaseCenterX + shx;
            float cy = _game.Map.BaseCenterY + shy;
            float size = 92f;
            Image bastion = GetImage("Base/bastion.bmp");
            Color tint = new Color(255, 255, 255, 255);
            if (_game.BaseDamageFlash > 0f)
            {
                tint = new Color(255, 172, 160, 255);
            }
            else if (_game.BaseCursed)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 6f);
                tint = new Color((int) (235 - 10 * pulse), (int) (182 - 42 * pulse), 255, 255);
            }
            else if (_game.BaseCritical)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 7f);
                tint = new Color(255, (int) (224 - 40 * pulse), (int) (214 - 40 * pulse), 255);
            }

            if (bastion != null)
            {
                ui.ImageRegion(bastion, cx - size * 0.5f, cy - size * 0.5f, size, size, 0f, 0f, bastion.Width,
                    bastion.Height, tint);
            }
            else
            {
                ui.Rect(cx - 38f, cy - 36f, 76f, 72f, new Color(112, 114, 132, 255));
                ui.Rect(cx - 16f, cy - 12f, 32f, 28f, new Color(82, 164, 226, 255));
            }

            if (_game.BaseHealthRatio < 0.76f)
            {
                Image cracks = GetImage("Base/bastion_cracks.bmp");
                if (cracks != null)
                {
                    int alpha = _game.BaseCritical ? 235 : 155;
                    ui.ImageRegion(cracks, cx - size * 0.5f, cy - size * 0.5f, size, size, 0f, 0f, cracks.Width,
                        cracks.Height, new Color(255, 255, 255, alpha));
                }
            }

            // Animated core crystal.
            int coreFrame = ((int) (_time * 3.2f) & 1) + 1;
            Image core = GetImage("Base/core_" + coreFrame + ".bmp");
            float pulseScale = 1f + 0.08f * (float) Math.Sin(_time * 4.2f);
            float coreSize = 17f * pulseScale;
            float coreY = cy - 5f + (float) Math.Sin(_time * 2.6f) * 0.8f;
            ui.Rect(cx - 10f, coreY - 10f, 20f, 20f, new Color(80, 190, 255, (int) (38 + 20 * pulseScale)));
            if (core != null)
            {
                ui.ImageRegion(core, cx - coreSize * 0.5f, coreY - coreSize * 0.5f, coreSize, coreSize, 0f, 0f,
                    core.Width, core.Height);
            }
            else
            {
                ui.Rect(cx - 5f, coreY - 5f, 10f, 10f, new Color(130, 224, 255, 255));
            }

            // Animated torches.
            int torchFrame = ((int) (_time * 7f) & 1) + 1;
            Image torch = GetImage("Decor/torch_" + torchFrame + ".bmp");
            float[] torchX = { -37f, 37f, -11f, 11f };
            float[] torchY = { 15f, 15f, 27f, 27f };
            for (int i = 0; i < torchX.Length; i++)
            {
                float tx = cx + torchX[i];
                float ty = cy + torchY[i];
                float flicker = 0.5f + 0.5f * (float) Math.Sin(_time * 11f + i * 1.7f);
                ui.Rect(tx - 4f, ty - 12f, 9f, 15f, new Color(255, 168, 74, (int) (42 + 34 * flicker)));
                if (torch != null)
                {
                    ui.ImageRegion(torch, tx - 4f, ty - 12f, 9f, 16f, 0f, 0f, torch.Width, torch.Height);
                }
            }

            if (_game.BaseCursed)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 5.5f);
                DrawCircleOutline(ui, cx, cy, 44f + pulse * 3f, new Color(196, 120, 255, (int) (110 + 70 * pulse)),
                    2f);
            }
            else if (_game.BaseCritical)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 7f);
                ui.Outline(cx - 42f, cy - 40f, 84f, 80f, 2.2f, new Color(255, 84, 84, (int) (90 + 120 * pulse)));
            }
        }

        /// <summary>
        /// Draws the base health bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawBaseHealthBar(UiBatch ui, float shx, float shy)
        {
            float width = 68f;
            float height = 6f;
            float x = _game.Map.BaseCenterX + shx - width * 0.5f;
            float y = _game.Map.BaseTop + shy - 9f;
            float ratio = _game.BaseHealthRatio;
            ui.Rect(x - 1f, y - 1f, width + 2f, height + 2f, new Color(8, 8, 12, 210));
            ui.Rect(x, y, width, height, new Color(34, 24, 28, 255));
            Color fill = ratio > 0.6f ? new Color(96, 214, 138, 255) :
                ratio > 0.3f ? new Color(244, 194, 84, 255) : new Color(244, 84, 90, 255);
            if (_game.BaseCursed)
            {
                fill = new Color(198, 126, 255, 255);
            }

            ui.Rect(x, y, width * ratio, height, fill);
            ui.Outline(x, y, width, height, 1f, new Color(238, 236, 224, 170));
        }

        /// <summary>
        /// Draws the decorations using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawDecorations(UiBatch ui, float shx, float shy)
        {
            IReadOnlyList<MapDecoration> decorations = _game.Map.Decorations;
            for (int i = 0; i < decorations.Count; i++)
            {
                MapDecoration decor = decorations[i];
                Image image = GetImage(decor.Resource);
                if (image == null)
                {
                    continue;
                }

                float rotation = decor.Sway ? (float) Math.Sin(_time * 1.8f + decor.Phase) * 2.6f : 0f;
                ui.ImageRegion(image, decor.X + shx - decor.Width * 0.5f, decor.Y + shy - decor.Height * 0.5f,
                    decor.Width, decor.Height, 0f, 0f, image.Width, image.Height, null, rotation);
            }
        }

        /// <summary>
        /// Draws the spawn portals using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawSpawnPortals(UiBatch ui, float shx, float shy)
        {
            IReadOnlyList<GridPoint> spawns = _game.Map.SpawnPoints;
            for (int i = 0; i < spawns.Count; i++)
            {
                GridPoint spawn = spawns[i];
                float cx = _game.Map.CellCenterX(spawn.X) + shx;
                float cy = _game.Map.CellCenterY(spawn.Y) + shy;
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 4.5f + i);
                ui.Rect(cx - 15f, cy - 13f, 30f, 26f, new Color(46, 18, 78, (int) (70 + 40 * pulse)));
                int frame = ((int) (_time * 4.5f) & 1) + 1;
                Image portal = GetImage("Effects/spawn_portal_" + frame + ".bmp");
                if (portal != null)
                {
                    ui.ImageRegion(portal, cx - 13f, cy - 13f, 26f, 26f, 0f, 0f, portal.Width, portal.Height, null,
                        _time * 30f);
                }
                else
                {
                    ui.Rect(cx - 8f, cy - 8f, 16f, 16f, new Color(150, 76, 212, 255));
                }

                DrawCircleOutline(ui, cx, cy, 13f + pulse * 2f, new Color(186, 112, 242, (int) (120 + 80 * pulse)), 1.4f);
            }
        }

        /// <summary>
        /// Draws the ranges and highlights using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawRangesAndHighlights(UiBatch ui, float shx, float shy)
        {
            TowerGridMap map = _game.Map;
            bool placing = _game.IsPlacingTower && _game.Screen == TowerScreen.Playing;
            if (placing)
            {
                for (int y = 0; y < map.Rows; y++)
                {
                    for (int x = 0; x < map.Columns; x++)
                    {
                        GridCell cell = map.Cells[x, y];
                        if (cell.Terrain == TileTerrain.Buildable && !cell.Occupied)
                        {
                            float px = cell.WorldX + shx;
                            float py = cell.WorldY + shy;
                            ui.Rect(px + 1f, py + 1f, map.TileSize - 2f, map.TileSize - 2f,
                                new Color(122, 232, 152, 24));
                            ui.Outline(px + 1.5f, py + 1.5f, map.TileSize - 3f, map.TileSize - 3f, 1f,
                                new Color(146, 236, 168, 78));
                        }
                    }
                }
            }

            int hx = 0;
            int hy = 0;
            bool hoverCell = _mouseValid && _game.Screen == TowerScreen.Playing &&
                             map.WorldToCell(_mouseX, _mouseY, out hx, out hy);
            if (placing && hoverCell)
            {
                TowerKind kind = _game.SelectedBuildKind.Value;
                BuildValidation validation = _game.EvaluateBuild(kind, hx, hy);
                TowerStats previewStats = TowerCatalog.GetStats(kind, 1);
                float cx = map.CellCenterX(hx) + shx;
                float cy = map.CellCenterY(hy) + shy;
                Color color = validation.Valid ? GreenOk : RedBad;
                DrawRangeCircle(ui, cx, cy, previewStats.Range, color, validation.Valid ? 26 : 18, 2f);
            }

            TowerEntity selected = _game.SelectedTower;
            if (selected != null && _game.Screen != TowerScreen.MainMenu)
            {
                TowerStats stats = selected.Stats;
                float cx = selected.WorldX + shx;
                float cy = selected.WorldY + shy;
                DrawRangeCircle(ui, cx, cy, stats.Range, selected.Def.Accent, 20, 2f);
                float px = map.OriginX + selected.CellX * map.TileSize + shx;
                float py = map.OriginY + selected.CellY * map.TileSize + shy;
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 6f);
                ui.Outline(px - 1f, py - 1f, map.TileSize + 2f, map.TileSize + 2f, 1.8f,
                    new Color(255, 236, 170, (int) (150 + 80 * pulse)));
            }

            if (hoverCell && !placing && _game.Screen == TowerScreen.Playing)
            {
                GridCell cell = map.GetCell(hx, hy);
                if (cell != null && cell.Occupied)
                {
                    float px = cell.WorldX + shx;
                    float py = cell.WorldY + shy;
                    ui.Outline(px, py, map.TileSize, map.TileSize, 1.4f, new Color(255, 240, 200, 165));
                }
            }
        }

        /// <summary>
        /// Draws the entities using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawEntities(UiBatch ui, float shx, float shy)
        {
            _drawQueue.Clear();
            for (int i = 0; i < _game.Towers.Count; i++)
            {
                TowerEntity tower = _game.Towers[i];
                _drawQueue.Add(new EntityDrawItem { SortY = tower.WorldY, Kind = 0, Index = i });
            }

            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                EnemyEntity enemy = _game.Enemies[i];
                _drawQueue.Add(new EntityDrawItem { SortY = enemy.Y, Kind = 1, Index = i });
            }

            _drawQueue.Sort(_drawComparison);
            for (int i = 0; i < _drawQueue.Count; i++)
            {
                EntityDrawItem item = _drawQueue[i];
                if (item.Kind == 0)
                {
                    DrawTower(ui, _game.Towers[item.Index], shx, shy);
                }
                else
                {
                    DrawEnemy(ui, _game.Enemies[item.Index], shx, shy);
                }
            }
        }

        /// <summary>
        /// Draws the tower using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="tower">The tower</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawTower(UiBatch ui, TowerEntity tower, float shx, float shy)
        {
            float x = tower.WorldX + shx;
            float y = tower.WorldY + shy;
            bool attacking = tower.IsAttackingVisual && tower.State != TowerState.Upgrade;
            string stateKey = attacking ? "attack" : "idle";
            Image sprite = GetImage("Towers/" + TowerKindKey(tower.Kind) + "_" + stateKey + "_l" + tower.Level +
                                    ".bmp");
            float bob = attacking || tower.IsStunned ? 0f : (float) Math.Sin(_time * 2.2f + tower.Id) * 0.8f;
            float recoil = 0f;
            if (tower.RecoilTimer > 0f && !tower.IsStunned)
            {
                recoil = Clamp01(tower.RecoilTimer / 0.14f) * 2.2f;
            }

            float ox = -(float) Math.Cos(tower.AimAngleRadians) * recoil;
            float oy = -(float) Math.Sin(tower.AimAngleRadians) * recoil;

            ui.Rect(x - 9f, y + 5f, 18f, 6f, new Color(0, 0, 0, 85));
            Color tint = new Color(255, 255, 255, 255);
            if (tower.IsStunned)
            {
                tint = new Color(150, 190, 238, 235);
            }
            else if (tower.UpgradeFlashTimer > 0f)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 22f);
                tint = new Color(255, (int) (238 + 16 * pulse), (int) (188 + 40 * pulse), 255);
            }

            float scale = tower.UpgradeFlashTimer > 0f ? 1f + 0.05f * (float) Math.Sin(_time * 18f) : 1f;
            float drawW = 29f * scale;
            float drawH = 33f * scale;
            float drawX = x + ox - drawW * 0.5f;
            float drawY = y - 2f + oy + bob - drawH * 0.5f;
            if (sprite != null)
            {
                ui.ImageRegion(sprite, drawX, drawY, drawW, drawH, 0f, 0f, sprite.Width, sprite.Height, tint);
            }
            else
            {
                ui.Rect(x - 11f + ox, y - 17f + oy + bob, 22f, 28f, WithAlpha(tower.Def.Accent, 255));
            }

            if (tower.UpgradeFlashTimer > 0f)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 16f);
                DrawCircleOutline(ui, x, y - 4f, 17f + pulse * 4f, new Color(255, 238, 166, (int) (150 + 90 * pulse)),
                    2f);
            }

            if (tower.IsStunned)
            {
                ui.Outline(x - 14f, y - 19f, 28f, 34f, 1.5f, new Color(150, 214, 255, 220));
                float spark = 0.5f + 0.5f * (float) Math.Sin(_time * 24f + tower.Id);
                ui.Line(x - 10f, y - 17f, x - 5f, y - 10f, 1.4f, new Color(220, 244, 255, (int) (150 + 100 * spark)));
                ui.Line(x + 10f, y - 17f, x + 5f, y - 10f, 1.4f,
                    new Color(220, 244, 255, (int) (150 + 100 * (1f - spark))));
            }

            if (tower == _game.SelectedTower)
            {
                // Selected highlight handled by range and cell outline; draw small base ring here.
                DrawCircleOutline(ui, x, y + 7f, 10f, new Color(255, 238, 176, 180), 1.3f);
            }
        }

        /// <summary>
        /// Draws the enemy using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="enemy">The enemy</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawEnemy(UiBatch ui, EnemyEntity enemy, float shx, float shy)
        {
            EnemyDef def = enemy.Def;
            float x = enemy.X + shx;
            float y = enemy.Y + shy;
            bool dead = enemy.State == EnemyState.Dead;
            float deathDuration = enemy.Kind == EnemyKind.Boss ? 0.6f : 0.32f;
            float deathProgress = dead ? 1f - Clamp01(enemy.DeathTimer / deathDuration) : 0f;
            int alpha = dead ? (int) (255f * Clamp01(1f - deathProgress * 0.9f)) : 255;
            float flyingBob = enemy.IsFlying ? (float) Math.Sin(enemy.AnimationTime * 8f + enemy.Id) * 2.4f : 0f;
            float hover = enemy.IsFlying ? 6f : 0f;
            float drawSize = def.DrawSize * (dead ? 1f + deathProgress * 0.1f : 1f);

            // Ground/air shadow.
            float shadowW = def.IsFlying ? enemy.Radius * 1.4f : enemy.Radius * 2.1f;
            float shadowH = def.IsFlying ? 4f : 5f;
            float shadowY = y + (def.IsFlying ? 10f : enemy.Radius * 0.8f);
            ui.Rect(x - shadowW * 0.5f, shadowY - shadowH * 0.5f, shadowW, shadowH,
                new Color(0, 0, 0, (int) (95f * (dead ? 1f - deathProgress : 1f))));

            if (enemy.Kind == EnemyKind.Boss && !dead)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(enemy.AnimationTime * 5f);
                DrawCircleOutline(ui, x, y, enemy.Radius + 9f + pulse * 3f,
                    new Color(255, 82, 96, (int) (70 + 70 * pulse)), 2f);
            }

            int frame = EnemyFrame(enemy);
            Image sheet = GetImage(def.SpriteResource);
            Color tint;
            if (dead)
            {
                tint = new Color(214, 198, 214, alpha);
            }
            else if (enemy.HitFlashTimer > 0f)
            {
                tint = new Color(255, 246, 236, 255);
            }
            else if (enemy.State == EnemyState.Hurt)
            {
                tint = new Color(255, 176, 170, 255);
            }
            else if (enemy.SlowTimer > 0f)
            {
                tint = new Color(174, 232, 255, 255);
            }
            else
            {
                tint = new Color(255, 255, 255, 255);
            }

            float drawCenterY = y + flyingBob - hover;
            if (sheet != null)
            {
                ui.ImageRegion(sheet, x - drawSize * 0.5f, drawCenterY - drawSize * 0.5f, drawSize, drawSize,
                    frame * def.FrameWidth, 0f, def.FrameWidth, def.FrameHeight, tint);
            }
            else
            {
                ui.Rect(x - drawSize * 0.35f, drawCenterY - drawSize * 0.35f, drawSize * 0.7f, drawSize * 0.7f,
                    WithAlpha(def.Accent, alpha));
            }

            if (dead)
            {
                return;
            }

            if (enemy.SlowTimer > 0f)
            {
                ui.Outline(x - enemy.Radius - 1f, drawCenterY - enemy.Radius - 1f, enemy.Radius * 2f + 2f,
                    enemy.Radius * 2f + 2f, 1f, new Color(150, 230, 255, 155));
                float frost = 0.5f + 0.5f * (float) Math.Sin(enemy.AnimationTime * 9f);
                ui.Rect(x + drawSize * 0.28f, drawCenterY - drawSize * 0.45f, 3f, 3f,
                    new Color(210, 246, 255, (int) (150 + 100 * frost)));
            }

            if (enemy.HitFlashTimer > 0f)
            {
                ui.Outline(x - drawSize * 0.42f, drawCenterY - drawSize * 0.42f, drawSize * 0.84f, drawSize * 0.84f,
                    1.3f, new Color(255, 250, 236, 200));
            }

            if (enemy.State == EnemyState.Attack)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 18f);
                ui.Outline(x - drawSize * 0.52f, drawCenterY - drawSize * 0.52f, drawSize * 1.04f, drawSize * 1.04f,
                    1.8f, new Color(255, 96, 96, (int) (140 + 100 * pulse)));
            }

            if (enemy.Kind != EnemyKind.Boss)
            {
                float barW = Math.Max(14f, enemy.Radius * 2.2f);
                float barH = 2.8f;
                float barX = x - barW * 0.5f;
                float barY = drawCenterY - drawSize * 0.5f - 5f;
                ui.Rect(barX - 0.5f, barY - 0.5f, barW + 1f, barH + 1f, new Color(12, 10, 16, 205));
                ui.Rect(barX, barY, barW, barH, new Color(42, 26, 30, 255));
                Color hp = enemy.HealthRatio > 0.55f ? new Color(112, 224, 134, 255) :
                    enemy.HealthRatio > 0.25f ? GoldText : RedBad;
                ui.Rect(barX, barY, barW * enemy.HealthRatio, barH, hp);
            }
        }

        /// <summary>
        /// Enemies the frame using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <returns>The int</returns>
        private static int EnemyFrame(EnemyEntity enemy)
        {
            switch (enemy.State)
            {
                case EnemyState.Idle:
                    return 0;
                case EnemyState.Walking:
                    return 1 + ((int) (enemy.AnimationTime * 7.5f + enemy.Id) & 1);
                case EnemyState.Attack:
                    return 3;
                case EnemyState.Hurt:
                    return 4;
                case EnemyState.Dead:
                    return 5;
                default:
                    return 0;
            }
        }

        /// <summary>
        /// Draws the ghost preview using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawGhostPreview(UiBatch ui, float shx, float shy)
        {
            if (!_game.IsPlacingTower || _game.Screen != TowerScreen.Playing || !_mouseValid)
            {
                return;
            }

            TowerGridMap map = _game.Map;
            if (!map.WorldToCell(_mouseX, _mouseY, out int cx, out int cy))
            {
                return;
            }

            TowerKind kind = _game.SelectedBuildKind.Value;
            BuildValidation validation = _game.EvaluateBuild(kind, cx, cy);
            TowerDef def = TowerCatalog.Get(kind);
            float px = map.CellCenterX(cx) + shx;
            float py = map.CellCenterY(cy) + shy;
            Color color = validation.Valid ? GreenOk : RedBad;
            float tile = map.TileSize;
            ui.Rect(px - tile * 0.5f + 1f, py - tile * 0.5f + 1f, tile - 2f, tile - 2f,
                new Color((int) color.R, (int) color.G, (int) color.B, validation.Valid ? 56 : 74));
            ui.Outline(px - tile * 0.5f, py - tile * 0.5f, tile, tile, 2f, color);

            Image sprite = GetImage("Towers/" + TowerKindKey(kind) + "_idle_l1.bmp");
            Color ghostTint = validation.Valid ? new Color(214, 255, 224, 195) : new Color(255, 152, 152, 185);
            if (sprite != null)
            {
                ui.ImageRegion(sprite, px - 14.5f, py - 18.5f, 29f, 33f, 0f, 0f, sprite.Width, sprite.Height,
                    ghostTint);
            }
            else
            {
                ui.Rect(px - 10f, py - 15f, 20f, 26f, ghostTint);
            }

            string message = validation.Valid ? "PLACE " + def.ShortName + "  " + def.Cost + "g" : validation.Message;
            float textY = py - 18f;
            if (textY < TowerConfig.MapOriginY + 8f)
            {
                textY = py + tile * 0.5f + 3f;
            }

            float width = Math.Max(80f, BitmapFont.MeasureWidth(SampleLocalization.Translate(message), 0.65f) + 16f);
            ui.Panel(px - width * 0.5f, textY - 2f, width, 15f, new Color(8, 10, 16, 235),
                new Color((int) color.R, (int) color.G, (int) color.B, 210), 1f);
            ui.Text(message, px, textY, color, 0.65f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the projectiles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawProjectiles(UiBatch ui, float shx, float shy)
        {
            for (int i = 0; i < _game.Projectiles.Count; i++)
            {
                ProjectileEntity p = _game.Projectiles[i];
                float x = p.X + shx;
                float y = p.Y + shy;
                if (p.IsLightningVisual)
                {
                    DrawLightningProjectile(ui, p, shx, shy);
                    continue;
                }

                Color trailColor;
                string resource;
                float drawW;
                float drawH;
                switch (p.Kind)
                {
                    case ProjectileKind.Cannonball:
                        trailColor = new Color(206, 190, 168, 115);
                        resource = "Projectiles/cannonball.bmp";
                        drawW = 10f;
                        drawH = 10f;
                        break;
                    case ProjectileKind.MagicOrb:
                        trailColor = new Color(190, 150, 255, 130);
                        resource = "Projectiles/magic_orb.bmp";
                        drawW = 13f;
                        drawH = 13f;
                        break;
                    case ProjectileKind.IceShard:
                        trailColor = new Color(142, 226, 250, 140);
                        resource = "Projectiles/ice_shard.bmp";
                        drawW = 15f;
                        drawH = 11f;
                        break;
                    default:
                        trailColor = new Color(246, 228, 176, 120);
                        resource = "Projectiles/arrow.bmp";
                        drawW = 14f;
                        drawH = 14f;
                        break;
                }

                float pdx = p.PrevX + shx;
                float pdy = p.PrevY + shy;
                if (Math.Abs(x - pdx) + Math.Abs(y - pdy) > 0.6f)
                {
                    ui.Line(pdx, pdy, x, y, p.Kind == ProjectileKind.Cannonball ? 2.2f : 1.4f, trailColor);
                }

                if (p.Kind == ProjectileKind.MagicOrb)
                {
                    float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 14f + p.Id);
                    ui.Rect(x - 7f, y - 7f, 14f, 14f, new Color(166, 132, 255, 45));
                    DrawCircleOutline(ui, x, y, 7f + pulse * 1.5f, new Color(204, 176, 255, 170), 1.2f);
                }
                else if (p.Kind == ProjectileKind.IceShard)
                {
                    ui.Rect(x - 7f, y - 6f, 14f, 12f, new Color(142, 226, 250, 42));
                }
                else if (p.Kind == ProjectileKind.Cannonball)
                {
                    ui.Rect(x - 6.5f, y - 6.5f, 13f, 13f, new Color(255, 150, 70, 42));
                }

                Image sprite = GetImage(resource);
                float rotation = p.Rotation * 57.29578f;
                if (sprite != null)
                {
                    ui.ImageRegion(sprite, x - drawW * 0.5f, y - drawH * 0.5f, drawW, drawH, 0f, 0f,
                        sprite.Width, sprite.Height, null, rotation);
                }
                else
                {
                    ui.Rect(x - 3f, y - 3f, 6f, 6f, trailColor);
                }
            }
        }

        /// <summary>
        /// Draws the lightning projectile using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="p">The </param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawLightningProjectile(UiBatch ui, ProjectileEntity p, float shx, float shy)
        {
            if (p.LightningPoints == null || p.LightningPoints.Count < 2)
            {
                return;
            }

            float alpha = Clamp01(p.Life / Math.Max(0.01f, p.MaxLife));
            for (int pass = 0; pass < 2; pass++)
            {
                float thickness = pass == 0 ? 3.2f : 1.15f;
                Color color = pass == 0 ? new Color(255, 208, 92, (int) (165f * alpha)) :
                    new Color(255, 254, 236, (int) (240f * alpha));
                for (int seg = 0; seg < p.LightningPoints.Count - 1; seg++)
                {
                    Vector2F a = p.LightningPoints[seg];
                    Vector2F b = p.LightningPoints[seg + 1];
                    float dx = b.X - a.X;
                    float dy = b.Y - a.Y;
                    float len = (float) Math.Sqrt(dx * dx + dy * dy);
                    if (len < 0.01f)
                    {
                        continue;
                    }

                    float perpX = -dy / len;
                    float perpY = dx / len;
                    const int pieces = 5;
                    float prevX = a.X + shx;
                    float prevY = a.Y + shy;
                    for (int k = 1; k <= pieces; k++)
                    {
                        float t = k / (float) pieces;
                        float jitter = 0f;
                        if (k < pieces)
                        {
                            float wave = (float) Math.Sin(_time * 64f + seg * 9.7f + k * 13.1f + p.Id * 2.3f);
                            jitter = wave * Math.Min(3.4f, len * 0.12f) * (float) Math.Sin(t * Math.PI);
                        }

                        float nx = a.X + dx * t + perpX * jitter + shx;
                        float ny = a.Y + dy * t + perpY * jitter + shy;
                        ui.Line(prevX, prevY, nx, ny, thickness, color);
                        prevX = nx;
                        prevY = ny;
                    }
                }
            }

            Vector2F start = p.LightningPoints[0];
            Vector2F end = p.LightningPoints[p.LightningPoints.Count - 1];
            float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 32f + p.Id);
            ui.Rect(start.X + shx - 4f, start.Y + shy - 4f, 8f, 8f, new Color(255, 244, 180, (int) (140 * alpha)));
            DrawCircleOutline(ui, end.X + shx, end.Y + shy, 7f + pulse * 3f,
                new Color(255, 246, 200, (int) (210 * alpha)), 1.8f);
        }

        /// <summary>
        /// Draws the particles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawParticles(UiBatch ui, float shx, float shy)
        {
            IReadOnlyList<Particle> particles = _game.Effects.Particles.Particles;
            for (int i = 0; i < particles.Count; i++)
            {
                Particle p = particles[i];
                float sx = p.Position.X + shx;
                float sy = p.Position.Y + shy;
                if (sx < -30f || sx > TowerConfig.DesignWidth + 30f || sy < -30f ||
                    sy > TowerConfig.DesignHeight + 30f)
                {
                    continue;
                }

                float size = Math.Max(1f, p.CurrentSize);
                Color color = p.CurrentColor;
                if (color.A < 4)
                {
                    continue;
                }

                switch (p.Shape)
                {
                    case ParticleShape.Ring:
                        ui.Outline(sx - size * 0.5f, sy - size * 0.5f, size, size, 1.4f, color);
                        break;
                    case ParticleShape.Spark:
                    {
                        float vx = p.Velocity.X;
                        float vy = p.Velocity.Y;
                        float speed = (float) Math.Sqrt(vx * vx + vy * vy);
                        if (speed > 0.8f)
                        {
                            float length = size * 1.7f;
                            ui.Line(sx, sy, sx - vx / speed * length, sy - vy / speed * length,
                                Math.Max(1f, size * 0.32f), color);
                        }
                        else
                        {
                            ui.Rect(sx - size * 0.3f, sy - size * 0.3f, size * 0.6f, size * 0.6f, color);
                        }

                        break;
                    }
                    case ParticleShape.Debris:
                    {
                        float rad = p.Rotation * 0.01745329f;
                        float dx = (float) Math.Cos(rad) * size * 0.8f;
                        float dy = (float) Math.Sin(rad) * size * 0.8f;
                        ui.Line(sx - dx, sy - dy, sx + dx, sy + dy, Math.Max(1.2f, size * 0.34f), color);
                        break;
                    }
                    case ParticleShape.Smoke:
                    {
                        ui.Rect(sx - size * 0.5f, sy - size * 0.5f, size, size, color);
                        ui.Rect(sx - size * 0.35f, sy - size * 0.42f, size * 0.6f, size * 0.5f,
                            new Color(255, 255, 255, (int) (color.A * 0.14f)));
                        break;
                    }
                    default:
                        ui.Rect(sx - size * 0.5f, sy - size * 0.5f, size, size, color);
                        break;
                }
            }
        }

        /// <summary>
        /// Draws the floating texts using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="shx">The shx</param>
        /// <param name="shy">The shy</param>
        private void DrawFloatingTexts(UiBatch ui, float shx, float shy)
        {
            IReadOnlyList<TowerFloatingText> texts = _game.Effects.FloatingTexts;
            for (int i = 0; i < texts.Count; i++)
            {
                TowerFloatingText entry = texts[i];
                float progress = entry.MaxLife > 0f ? 1f - entry.Life / entry.MaxLife : 1f;
                int alpha = (int) (255f * Math.Max(0.12f, 1f - progress * progress));
                Color color = new Color(entry.Color.R, entry.Color.G, entry.Color.B, alpha);
                ui.Text(entry.Text, entry.X + shx, entry.Y - progress * 16f + shy, color, entry.Scale,
                    UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the debug overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDebugOverlay(UiBatch ui)
        {
            TowerGridMap map = _game.Map;
            float tile = map.TileSize;
            Color gridColor = new Color(96, 214, 255, 46);
            int rows = map.Rows;
            int cols = map.Columns;
            for (int x = 0; x <= cols; x++)
            {
                float px = map.OriginX + x * tile;
                ui.Line(px, map.OriginY, px, map.OriginY + map.Height, 1f, gridColor);
            }

            for (int y = 0; y <= rows; y++)
            {
                float py = map.OriginY + y * tile;
                ui.Line(map.OriginX, py, map.OriginX + map.Width, py, 1f, gridColor);
            }

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    GridCell cell = map.Cells[x, y];
                    Color wash;
                    switch (cell.Terrain)
                    {
                        case TileTerrain.Path:
                            wash = new Color(80, 230, 130, cell.IsSpawn ? 60 : 18);
                            break;
                        case TileTerrain.Buildable:
                            wash = new Color(240, 214, 96, cell.Occupied ? 52 : 28);
                            break;
                        case TileTerrain.Water:
                            wash = new Color(70, 170, 240, 36);
                            break;
                        case TileTerrain.Rock:
                        case TileTerrain.Blocked:
                        case TileTerrain.Grass:
                            wash = new Color(240, 72, 72, cell.Terrain == TileTerrain.Grass ? 10 : 26);
                            break;
                        case TileTerrain.Base:
                            wash = new Color(190, 120, 255, 34);
                            break;
                        default:
                            wash = new Color(0, 0, 0, 0);
                            break;
                    }

                    if (wash.A > 0)
                    {
                        ui.Rect(cell.WorldX, cell.WorldY, tile, tile, wash);
                    }

                    if (cell.Occupied)
                    {
                        ui.Outline(cell.WorldX, cell.WorldY, tile, tile, 1.4f, new Color(255, 100, 255, 210));
                    }
                    else if (cell.IsSpawn)
                    {
                        ui.Outline(cell.WorldX, cell.WorldY, tile, tile, 1.5f, new Color(160, 250, 255, 230));
                    }
                }
            }

            // Spawn-to-base navigation paths.
            for (int i = 0; i < map.SpawnPoints.Count; i++)
            {
                GridPoint spawn = map.SpawnPoints[i];
                List<Vector2F> route = map.FindPathToBaseWorld(spawn.X, spawn.Y);
                Color routeColor = i == 0 ? new Color(120, 255, 170, 190) : new Color(140, 232, 255, 190);
                for (int k = 0; k < route.Count; k++)
                {
                    if (k > 0)
                    {
                        ui.Line(route[k - 1].X, route[k - 1].Y, route[k].X, route[k].Y, 1.5f, routeColor);
                    }

                    ui.Rect(route[k].X - 1.5f, route[k].Y - 1.5f, 3f, 3f, routeColor);
                }
            }

            // Destination markers.
            float gateX = map.CellCenterX(map.BaseEntrance.X);
            float gateY = map.CellCenterY(map.BaseEntrance.Y);
            ui.Outline(gateX - 5f, gateY - 5f, 10f, 10f, 1.5f, new Color(255, 236, 120, 230));
            ui.Outline(map.BaseCenterX - 8f, map.BaseCenterY - 8f, 16f, 16f, 1.5f,
                new Color(255, 120, 236, 220));

            // Enemy paths, waypoints, colliders and states.
            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                EnemyEntity enemy = _game.Enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                DrawCircleOutline(ui, enemy.X, enemy.Y, enemy.Radius, new Color(255, 132, 132, 190), 1.2f);
                if (enemy.Path == null || enemy.Path.Count == 0)
                {
                    continue;
                }

                float prevX = enemy.X;
                float prevY = enemy.Y;
                Color pathColor = new Color(255, 232, 120, 130);
                for (int p = enemy.PathIndex; p < enemy.Path.Count; p++)
                {
                    Vector2F point = enemy.Path[p];
                    ui.Line(prevX, prevY, point.X, point.Y, 1.1f, pathColor);
                    ui.Rect(point.X - 1.5f, point.Y - 1.5f, 3f, 3f, new Color(255, 246, 170, 220));
                    prevX = point.X;
                    prevY = point.Y;
                }

                ui.Text(Fit(enemy.Kind + " " + enemy.State, 22), enemy.X, enemy.Y - enemy.Radius - 15f,
                    new Color(255, 206, 176, 240), 0.65f, UiTextAlign.Center);
            }

            // Tower ranges, colliders and current targets.
            for (int i = 0; i < _game.Towers.Count; i++)
            {
                TowerEntity tower = _game.Towers[i];
                TowerStats stats = tower.Stats;
                DrawCircleOutline(ui, tower.WorldX, tower.WorldY, stats.Range, WithAlpha(tower.Def.Accent, 200), 1.3f);
                float px = map.OriginX + tower.CellX * tile;
                float py = map.OriginY + tower.CellY * tile;
                ui.Outline(px, py, tile, tile, 1.2f, new Color(140, 255, 160, 190));
                EnemyEntity target = null;
                if (tower.CurrentTargetId > 0)
                {
                    for (int e = 0; e < _game.Enemies.Count; e++)
                    {
                        if (_game.Enemies[e].Id == tower.CurrentTargetId && _game.Enemies[e].IsAlive)
                        {
                            target = _game.Enemies[e];
                            break;
                        }
                    }
                }

                if (target != null)
                {
                    ui.Line(tower.WorldX, tower.WorldY, target.X, target.Y, 1.2f, new Color(255, 96, 96, 190));
                    ui.Outline(target.X - target.Radius - 2f, target.Y - target.Radius - 2f,
                        target.Radius * 2f + 4f, target.Radius * 2f + 4f, 1.3f, new Color(255, 244, 140, 220));
                }
                else
                {
                    ui.Text("NO TARGET", tower.WorldX, tower.WorldY - 25f, new Color(255, 160, 150, 220), 0.65f,
                        UiTextAlign.Center);
                }

                if (tower.StunTimer > 0f)
                {
                    ui.Text("STUN " + tower.StunTimer.ToString("0.0", CultureInfo.InvariantCulture), tower.WorldX,
                        tower.WorldY + 17f, new Color(150, 220, 255, 240), 0.65f, UiTextAlign.Center);
                }
            }

            // Projectile colliders.
            for (int i = 0; i < _game.Projectiles.Count; i++)
            {
                ProjectileEntity p = _game.Projectiles[i];
                if (p.IsLightningVisual)
                {
                    continue;
                }

                DrawCircleOutline(ui, p.X, p.Y, Math.Max(2.5f, p.Radius), new Color(220, 250, 255, 150), 1f);
            }

            // Debug statistics panel.
            float panelX = 4f;
            float panelY = _game.Boss != null ? 112f : 58f;
            UiWidgets.Panel(ui, panelX, panelY, 360f, 86f, DebugTheme, false, true);
            float ty = panelY + 6f;
            ui.Text("F3 DEBUG   FPS " + _smoothedFps.ToString("0.0", CultureInfo.InvariantCulture) +
                    "   DT " + (_lastDeltaTime * 1000f).ToString("0.0", CultureInfo.InvariantCulture) + "ms",
                panelX + 8f, ty, new Color(150, 244, 255, 255), 0.65f);
            ty += 12.5f;
            ui.Text(Fit("ENEMIES " + _game.EnemiesRemaining + " (ALIVE " + _game.AliveEnemyCount + ")  TOWERS " +
                        _game.Towers.Count + "  SHOTS " + _game.Projectiles.Count + "  FX " +
                        _game.Effects.ParticleCount, 60),
                panelX + 8f, ty, new Color(198, 244, 222, 255), 0.65f);
            ty += 12.5f;
            ui.Text(Fit("WAVE " + _game.WaveNumber + "/" + _game.TotalWaves + "  " +
                        (_game.IsPreparing
                            ? "PREP " + _game.PreparationRemaining.ToString("0.0", CultureInfo.InvariantCulture) + "s"
                            : "ACTIVE") +
                        "  PENDING " + _game.PendingSpawnCount + "  GOLD " + _game.Gold + "  " +
                        _game.GameSpeedLevel + "X", 60),
                panelX + 8f, ty, new Color(244, 224, 160, 255), 0.65f);
            ty += 12.5f;
            ui.Text("COSTS  A" + TowerCatalog.Get(TowerKind.Archer).Cost + "  C" +
                   TowerCatalog.Get(TowerKind.Cannon).Cost + "  M" + TowerCatalog.Get(TowerKind.Magic).Cost +
                   "  I" + TowerCatalog.Get(TowerKind.Ice).Cost + "  L" +
                   TowerCatalog.Get(TowerKind.Lightning).Cost,
                panelX + 8f, ty, new Color(244, 208, 150, 255), 0.65f);
            ty += 12.5f;
            if (_mouseValid && map.WorldToCell(_mouseX, _mouseY, out int cx, out int cy))
            {
                GridCell cell = map.GetCell(cx, cy);
                string info = "CELL (" + cx + "," + cy + ") " + cell.Terrain.ToString().ToUpperInvariant() +
                              (cell.Occupied ? " OCCUPIED" : cell.IsWalkable ? " WALKABLE" : " BLOCKED");
                ui.Text(Fit(info, 60), panelX + 8f, ty, new Color(190, 220, 250, 255), 0.65f);
            }
            else
            {
                ui.Text("HOVER MAP TO INSPECT CELL", panelX + 8f, ty, new Color(166, 186, 214, 255), 0.65f);
            }

            ty += 12.5f;
            ui.Text(Fit("SELL " + ((int) (_game.SellRefundRatio * 100f)) + "%   CURSED " +
                        (_game.BaseCursed ? "YES" : "NO") + "   ROUTE VALID " +
                        (_game.Map.CanAllSpawnsReachBase() ? "YES" : "NO"), 60),
                panelX + 8f, ty, new Color(190, 208, 220, 255), 0.65f);
        }

        /// <summary>
        /// Draws the range circle using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="radius">The radius</param>
        /// <param name="color">The color</param>
        /// <param name="fillAlpha">The fill alpha</param>
        /// <param name="ringThickness">The ring thickness</param>
        private void DrawRangeCircle(UiBatch ui, float cx, float cy, float radius, Color color, int fillAlpha,
            float ringThickness)
        {
            if (radius <= 1f)
            {
                return;
            }

            Color fill = new Color((int) color.R, (int) color.G, (int) color.B, fillAlpha);
            for (float dy = -radius + 1f; dy <= radius - 1f; dy += 2f)
            {
                float remainder = radius * radius - dy * dy;
                if (remainder <= 0f)
                {
                    continue;
                }

                float half = (float) Math.Sqrt(remainder);
                ui.Rect(cx - half, cy + dy, half * 2f, 2f, fill);
            }

            DrawCircleOutline(ui, cx, cy, radius, WithAlpha(color, 205), ringThickness);
        }

        /// <summary>
        /// Draws the circle outline using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="radius">The radius</param>
        /// <param name="color">The color</param>
        /// <param name="thickness">The thickness</param>
        private static void DrawCircleOutline(UiBatch ui, float cx, float cy, float radius, Color color,
            float thickness)
        {
            if (radius <= 0.5f)
            {
                return;
            }

            int segments = Math.Max(12, (int) (radius * 0.5f));
            float prevX = cx + radius;
            float prevY = cy;
            for (int i = 1; i <= segments; i++)
            {
                float angle = i / (float) segments * (float) (Math.PI * 2.0);
                float x = cx + (float) Math.Cos(angle) * radius;
                float y = cy + (float) Math.Sin(angle) * radius;
                ui.Line(prevX, prevY, x, y, thickness, color);
                prevX = x;
                prevY = y;
            }
        }
    }
}
