// --------------------------------------------------------------------------
//  File:SurvivalDirector.World.cs
//  Alis: WILDERNESS - The Last Survivor - world, entities, weather, lighting and debug rendering
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.Survival
{
    /// <summary>
    /// The survival director class
    /// </summary>
    public sealed partial class SurvivalDirector
    {
        /// <summary>
        /// The world draw item
        /// </summary>
        private struct WorldDrawItem
        {
            /// <summary>
            /// The sort
            /// </summary>
            public float SortY;
            /// <summary>
            /// The kind
            /// </summary>
            public int Kind;
            /// <summary>
            /// The index
            /// </summary>
            public int Index;
        }

        /// <summary>
        /// The world draw item
        /// </summary>
        private readonly List<WorldDrawItem> _worldDrawItems = new List<WorldDrawItem>();
        /// <summary>
        /// The sort
        /// </summary>
        private readonly Comparison<WorldDrawItem> _worldComparison =
            (a, b) => a.SortY == b.SortY ? a.Kind.CompareTo(b.Kind) : a.SortY.CompareTo(b.SortY);

        /// <summary>
        /// Worlds the screen x using the specified world x
        /// </summary>
        /// <param name="worldX">The world</param>
        /// <returns>The float</returns>
        private float WorldScreenX(float worldX)
        {
            return (float) Math.Round(worldX - _game.CameraX + SurvivalConfig.DesignWidth * 0.5f + _game.ShakeX);
        }

        /// <summary>
        /// Worlds the screen y using the specified world y
        /// </summary>
        /// <param name="worldY">The world</param>
        /// <returns>The float</returns>
        private float WorldScreenY(float worldY)
        {
            return (float) Math.Round(worldY - _game.CameraY + SurvivalConfig.DesignHeight * 0.5f + _game.ShakeY);
        }

        /// <summary>
        /// Snaps the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        private static float Snap(float value)
        {
            return (float) Math.Round(value);
        }

        /// <summary>
        /// Draws the world world using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWorldWorld(UiBatch ui)
        {
            DrawGroundTiles(ui);
            DrawGroundStructures(ui);
            DrawWorldEntities(ui);
            DrawWorldParticles(ui);
            DrawWeatherAndLighting(ui);
            DrawFloatingTextsWorld(ui);
            DrawWorldMarkers(ui);
            if (_game.DebugEnabled)
            {
                DrawWorldDebug(ui);
            }
        }

        /// <summary>
        /// Draws the ground tiles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGroundTiles(UiBatch ui)
        {
            SurvivalWorldMap map = _game.Map;
            float tile = map.TileSize;
            int minX = Math.Max(0, (int) Math.Floor((_game.CameraX - SurvivalConfig.DesignWidth * 0.5f - tile) / tile));
            int maxX = Math.Min(map.WidthTiles - 1,
                (int) Math.Ceiling((_game.CameraX + SurvivalConfig.DesignWidth * 0.5f + tile) / tile));
            int minY = Math.Max(0, (int) Math.Floor((_game.CameraY - SurvivalConfig.DesignHeight * 0.5f - tile) / tile));
            int maxY = Math.Min(map.HeightTiles - 1,
                (int) Math.Ceiling((_game.CameraY + SurvivalConfig.DesignHeight * 0.5f + tile) / tile));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    TileType t = map.GetTile(x, y);
                    int variant = ((x * 7 + y * 13 + x * y) & 1) + 1;
                    string resource;
                    switch (t)
                    {
                        case TileType.DarkGrass:
                            resource = "Tiles/dark_grass_" + variant + ".bmp";
                            break;
                        case TileType.Sand:
                            resource = "Tiles/sand_" + variant + ".bmp";
                            break;
                        case TileType.Water:
                            resource = "Tiles/water_" + ((((int) (_time * 2f) + x + y) & 1) + 1) + ".bmp";
                            break;
                        case TileType.ShallowWater:
                            resource = "Tiles/shallow_water_" + ((((int) (_time * 2f) + x + y) & 1) + 1) + ".bmp";
                            break;
                        case TileType.Rock:
                            resource = "Tiles/rock_" + variant + ".bmp";
                            break;
                        case TileType.Mud:
                            resource = "Tiles/mud_" + variant + ".bmp";
                            break;
                        case TileType.Snow:
                            resource = "Tiles/snow_" + variant + ".bmp";
                            break;
                        default:
                            resource = "Tiles/grass_" + variant + ".bmp";
                            break;
                    }

                    float sx = WorldScreenX(x * tile);
                    float sy = WorldScreenY(y * tile);
                    DrawImage(ui, resource, sx, sy, tile, tile, null);
                    if (t == TileType.ShallowWater)
                    {
                        int wave = (int) ((_time + x * 0.3f + y * 0.2f) * 0.7f) % 3;
                        if (wave == 0)
                        {
                            ui.Line(sx + 3f, sy + 7f + ((x + y) & 3), sx + 10f, sy + 7f + ((x + y) & 3), 1f,
                                new Color(220, 246, 255, 110));
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Draws the ground structures using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGroundStructures(UiBatch ui)
        {
            IReadOnlyList<StructureEntity> structures = _game.Structures;
            for (int i = 0; i < structures.Count; i++)
            {
                StructureEntity structure = structures[i];
                if (structure.Kind != StructureKind.WoodenFloor && structure.Kind != StructureKind.SpikeTrap)
                {
                    continue;
                }

                float sx = WorldScreenX(structure.X);
                float sy = WorldScreenY(structure.Y);
                if (sx < -32f || sx > 672f || sy < -32f || sy > 392f)
                {
                    continue;
                }

                DrawStructureSprite(ui, structure, sx, sy, true);
            }
        }

        /// <summary>
        /// Draws the world entities using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWorldEntities(UiBatch ui)
        {
            _worldDrawItems.Clear();
            for (int i = 0; i < _game.Structures.Count; i++)
            {
                StructureEntity structure = _game.Structures[i];
                if (structure.Kind == StructureKind.WoodenFloor || structure.Kind == StructureKind.SpikeTrap)
                {
                    continue;
                }

                _worldDrawItems.Add(new WorldDrawItem { SortY = structure.Y, Kind = 0, Index = i });
            }

            for (int i = 0; i < _game.Resources.Count; i++)
            {
                ResourceNode node = _game.Resources[i];
                _worldDrawItems.Add(new WorldDrawItem { SortY = node.Y, Kind = 1, Index = i });
            }

            for (int i = 0; i < _game.Animals.Count; i++)
            {
                _worldDrawItems.Add(new WorldDrawItem { SortY = _game.Animals[i].Y, Kind = 2, Index = i });
            }

            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                _worldDrawItems.Add(new WorldDrawItem { SortY = _game.Enemies[i].Y, Kind = 3, Index = i });
            }

            _worldDrawItems.Add(new WorldDrawItem { SortY = _game.Player.Y, Kind = 4, Index = 0 });

            for (int i = 0; i < _game.Drops.Count; i++)
            {
                SurvivalDrop drop = _game.Drops[i];
                if (drop.IsActive)
                {
                    _worldDrawItems.Add(new WorldDrawItem { SortY = drop.Y, Kind = 5, Index = i });
                }
            }

            _worldDrawItems.Sort(_worldComparison);
            for (int i = 0; i < _worldDrawItems.Count; i++)
            {
                WorldDrawItem item = _worldDrawItems[i];
                switch (item.Kind)
                {
                    case 0:
                        DrawStructure(ui, _game.Structures[item.Index]);
                        break;
                    case 1:
                        DrawResource(ui, _game.Resources[item.Index]);
                        break;
                    case 2:
                        DrawAnimal(ui, _game.Animals[item.Index]);
                        break;
                    case 3:
                        DrawEnemy(ui, _game.Enemies[item.Index]);
                        break;
                    case 4:
                        DrawPlayer(ui);
                        break;
                    case 5:
                        DrawDrop(ui, _game.Drops[item.Index]);
                        break;
                }
            }
        }

        /// <summary>
        /// Draws the structure using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="structure">The structure</param>
        private void DrawStructure(UiBatch ui, StructureEntity structure)
        {
            float sx = WorldScreenX(structure.X);
            float sy = WorldScreenY(structure.Y);
            if (sx < -60f || sx > 700f || sy < -80f || sy > 440f)
            {
                return;
            }

            DrawStructureSprite(ui, structure, sx, sy, false);
            if (structure.HasActiveJob && structure.Kind != StructureKind.WoodenFloor)
            {
                float width = 24f;
                float bx = Snap(sx - width * 0.5f);
                float by = sy - 27f;
                ui.Rect(bx - 1f, by - 1f, width + 2f, 6f, new Color(8, 10, 14, 220));
                ui.Rect(bx, by, width, 4f, new Color(34, 32, 38, 255));
                ui.Rect(bx, by, width * structure.JobProgress, 4f, new Color(255, 204, 96, 255));
                ui.Outline(bx, by, width, 4f, 1f, new Color(240, 226, 190, 170));
            }
        }

        /// <summary>
        /// Draws the structure sprite using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="structure">The structure</param>
        /// <param name="sx">The sx</param>
        /// <param name="sy">The sy</param>
        /// <param name="groundLayer">The ground layer</param>
        private void DrawStructureSprite(UiBatch ui, StructureEntity structure, float sx, float sy, bool groundLayer)
        {
            StructureDef def = structure.Def;
            string resource = def.SpriteResource;
            if (structure.Kind == StructureKind.Campfire && !structure.Lit)
            {
                resource = "Structures/campfire_out.bmp";
            }
            else if (structure.Kind == StructureKind.WoodenDoor && structure.Open)
            {
                resource = "Structures/wooden_door_open.bmp";
            }

            Image image = GetImage(resource);
            if (image == null)
            {
                image = GetImage(def.SpriteResource);
            }

            if (!groundLayer)
            {
                float shadowW = structure.Kind == StructureKind.Torch ? 8f : 18f;
                ui.Rect(sx - shadowW * 0.5f, sy + 5f, shadowW, 5f, new Color(0, 0, 0, 82));
            }

            float rotation = def.IsRotatable ? structure.Rotation * 90f : 0f;
            Color tint = structure.HitFlashTimer > 0f ? new Color(255, 250, 226, 255) : new Color(255, 255, 255, 255);
            if (image != null)
            {
                if (groundLayer)
                {
                    float gw = 16f;
                    float gh = 16f;
                    ui.ImageRegion(image, Snap(sx - gw * 0.5f), Snap(sy - gh * 0.5f), gw, gh, 0f, 0f, image.Width,
                        image.Height, tint, rotation);
                }
                else
                {
                    float w = image.Width;
                    float h = image.Height;
                    float flicker = structure.Kind == StructureKind.Campfire && structure.Lit
                        ? (float) Math.Sin(_time * 11f + structure.Id) * 0.6f
                        : 0f;
                    float bob = flicker + (structure.Kind == StructureKind.Campfire && structure.Lit
                        ? (float) Math.Sin(_time * 7f) * 0.7f
                        : 0f);
                    ui.ImageRegion(image, Snap(sx - w * 0.5f), Snap(sy - h * 0.5f + 2f + bob), w, h, 0f, 0f,
                        image.Width, image.Height, tint, rotation);
                }
            }
            else
            {
                ui.Rect(sx - 8f, sy - 8f, 16f, 16f, groundLayer ? new Color(154, 118, 76, 255) :
                    new Color(138, 110, 82, 255));
            }

            if (!groundLayer && structure.Kind == StructureKind.Campfire && structure.Lit)
            {
                float flame = 0.5f + 0.5f * (float) Math.Sin(_time * 15f + structure.Id);
                ui.Rect(sx - 2f, sy - 9f - flame * 2f, 4f, 6f, new Color(255, 156, 64, 220));
                ui.Rect(sx - 1f, sy - 11f - flame * 2f, 2f, 4f, new Color(255, 232, 144, 235));
            }

            if (!groundLayer && structure.HitFlashTimer > 0f)
            {
                float flashW = image != null ? image.Width + 2f : 18f;
                float flashH = image != null ? image.Height + 2f : 20f;
                ui.Outline(Snap(sx - flashW * 0.5f), Snap(sy - flashH * 0.5f),
                    flashW, flashH, 1.4f, new Color(255, 246, 210, 200));
            }
        }

        /// <summary>
        /// Draws the resource using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="node">The node</param>
        private void DrawResource(UiBatch ui, ResourceNode node)
        {
            ResourceDef def = node.Def;
            float sx = WorldScreenX(node.X);
            float sy = WorldScreenY(node.Y);
            if (sx < -50f || sx > 690f || sy < -60f || sy > 420f)
            {
                return;
            }

            string resource = node.IsDepleted && !string.IsNullOrEmpty(def.DepletedResource)
                ? def.DepletedResource
                : def.SpriteResource;
            Image image = GetImage(resource);
            if (image == null && node.IsDepleted)
            {
                image = GetImage(def.SpriteResource);
            }

            float shakeX = 0f;
            if (node.ShakeTimer > 0f)
            {
                shakeX = (float) Math.Sin(_time * 62f + node.Variant) * 2.2f * (node.ShakeTimer / 0.18f);
            }

            if (node.Kind != ResourceKind.Shell && node.Kind != ResourceKind.Mushroom && node.Kind != ResourceKind.FiberPlant &&
                node.Kind != ResourceKind.HerbPlant)
            {
                ui.Rect(sx - def.DrawWidth * 0.28f, sy + def.CollisionRadius * 0.55f, def.DrawWidth * 0.56f, 5f,
                    new Color(0, 0, 0, node.IsDepleted ? 55 : 82));
            }

            float width = image != null ? image.Width : def.DrawWidth;
            float height = image != null ? image.Height : def.DrawHeight;
            Color tint = node.HitFlashTimer > 0f ? new Color(255, 252, 234, 255) : new Color(255, 255, 255, 255);
            if (node.Kind == ResourceKind.Tree || node.Kind == ResourceKind.PineTree || node.Kind == ResourceKind.AppleTree)
            {
                int shift = (node.Variant & 1) == 0 ? 0 : 1;
                tint = new Color(255 - shift * 8, 255, 255 - shift * 10, 255);
            }

            if (image != null)
            {
                float sway = node.Kind == ResourceKind.PalmTree || node.Kind == ResourceKind.Tree ||
                             node.Kind == ResourceKind.AppleTree
                    ? (float) Math.Sin(_time * 1.7f + node.X * 0.05f) * 1.2f
                    : 0f;
                ui.ImageRegion(image, Snap(sx + shakeX - width * 0.5f + sway), Snap(sy + 6f - height), width, height,
                    0f, 0f, image.Width, image.Height, tint);
            }
            else
            {
                ui.Rect(sx - 7f, sy - 9f, 14f, 16f, new Color(102, 154, 82, 255));
            }

            if (node.Kind == ResourceKind.TreasureChest && !node.IsDepleted)
            {
                float glint = 0.5f + 0.5f * (float) Math.Sin(_time * 4f + node.X);
                ui.Rect(sx + 5f, sy - 8f, 2f, 2f, new Color(255, 244, 178, (int) (120 + 100 * glint)));
            }
        }

        /// <summary>
        /// Draws the animal using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="animal">The animal</param>
        private void DrawAnimal(UiBatch ui, AnimalEntity animal)
        {
            AnimalDef def = animal.Def;
            float sx = WorldScreenX(animal.X);
            float sy = WorldScreenY(animal.Y);
            if (sx < -50f || sx > 690f || sy < -50f || sy > 410f)
            {
                return;
            }

            if (!def.IsAquatic)
            {
                ui.Rect(sx - def.Radius * 1.25f, sy + def.Radius * 0.65f, def.Radius * 2.5f, 5f,
                    new Color(0, 0, 0, 82));
            }
            else
            {
                float ripple = 0.5f + 0.5f * (float) Math.Sin(_time * 3f + animal.Id);
                ui.Outline(sx - 10f - ripple * 2f, sy - 4f - ripple * 1.5f, 20f + ripple * 4f, 8f + ripple * 3f,
                    1f, new Color(206, 242, 255, 110));
            }

            int row = (int) animal.Facing;
            int col = AnimalFrame(animal);
            Image sheet = GetImage(def.SpriteResource);
            Color tint = animal.HitFlashTimer > 0f ? new Color(255, 250, 240, 255) :
                animal.State == AnimalState.Hurt ? new Color(255, 186, 176, 255) : new Color(255, 255, 255, 255);
            float drawWidth = def.FrameWidth;
            float drawHeight = def.FrameHeight;
            float bob = def.IsAquatic ? (float) Math.Sin(_time * 4f + animal.Id) * 1.4f : 0f;
            float drawX = Snap(sx - drawWidth * 0.5f);
            float drawY = Snap(sy - drawHeight * 0.5f + bob);
            if (sheet != null)
            {
                ui.ImageRegion(sheet, drawX, drawY, drawWidth, drawHeight, col * def.FrameWidth, row * def.FrameHeight,
                    def.FrameWidth, def.FrameHeight, tint);
            }
            else
            {
                ui.Rect(sx - 6f, sy - 6f, 12f, 12f, new Color(190, 160, 130, 255));
            }

            if (animal.Health < animal.MaxHealth && animal.State != AnimalState.Dead)
            {
                float bw = Math.Max(12f, def.Radius * 2.4f);
                float bx = sx - bw * 0.5f;
                float by = sy - drawHeight * 0.55f - 5f;
                ui.Rect(Snap(bx), Snap(by), bw, 2.5f, new Color(22, 16, 20, 190));
                ui.Rect(Snap(bx), Snap(by), bw * (animal.Health / Math.Max(1f, animal.MaxHealth)), 2.5f,
                    new Color(236, 124, 104, 255));
            }

            if (animal.Provoked && animal.IsAlive)
            {
                ui.Text("!", sx, sy - drawHeight * 0.6f - 13f, new Color(255, 128, 108, 255), 0.72f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Animals the frame using the specified animal
        /// </summary>
        /// <param name="animal">The animal</param>
        /// <returns>The int</returns>
        private static int AnimalFrame(AnimalEntity animal)
        {
            switch (animal.State)
            {
                case AnimalState.Idle:
                    return 0;
                case AnimalState.Wander:
                    return 1 + ((int) (animal.AnimationTime * 7f + animal.Id) & 1);
                case AnimalState.Flee:
                case AnimalState.Chase:
                    return 1 + ((int) (animal.AnimationTime * 11f + animal.Id) & 1);
                case AnimalState.Attack:
                    return 3;
                case AnimalState.Hurt:
                    return 4;
                case AnimalState.Dead:
                    return 5;
                default:
                    return 0;
            }
        }

        /// <summary>
        /// Draws the enemy using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="enemy">The enemy</param>
        private void DrawEnemy(UiBatch ui, EnemyEntity enemy)
        {
            EnemyDef def = enemy.Def;
            float sx = WorldScreenX(enemy.X);
            float sy = WorldScreenY(enemy.Y);
            if (sx < -60f || sx > 700f || sy < -60f || sy > 420f)
            {
                return;
            }

            if (enemy.State == EnemyState.Death)
            {
                float alpha = Math.Max(0.2f, enemy.StateTimer / 0.34f);
                int a = (int) (255f * Math.Min(1f, alpha));
                Image deathSheet = GetImage(def.SpriteResource);
                if (deathSheet != null)
                {
                    ui.ImageRegion(deathSheet, Snap(sx - def.FrameWidth * 0.5f), Snap(sy - def.FrameHeight * 0.5f),
                        def.FrameWidth, def.FrameHeight,
                        5 * def.FrameWidth, (int) enemy.Facing * def.FrameHeight, def.FrameWidth, def.FrameHeight,
                        new Color(206, 188, 214, a));
                }

                return;
            }

            ui.Rect(sx - def.Radius * 1.45f, sy + def.Radius * 0.65f, def.Radius * 2.9f, 6f, new Color(0, 0, 0, 96));
            if (enemy.Kind == EnemyKind.DarkKnight || enemy.Kind == EnemyKind.CaveMonster)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 4f + enemy.Id);
                ui.Outline(sx - def.Radius - 3f - pulse * 2f, sy - def.Radius - 3f - pulse * 2f,
                    def.Radius * 2f + 6f + pulse * 4f, def.Radius * 2f + 6f + pulse * 4f, 1.4f,
                    new Color(160, 96, 230, 120));
            }

            int row = (int) enemy.Facing;
            int col = EnemyFrame(enemy);
            Image sheet = GetImage(def.SpriteResource);
            Color tint = enemy.HitFlashTimer > 0f ? new Color(255, 252, 246, 255) :
                enemy.State == EnemyState.Hurt ? new Color(255, 176, 168, 255) : new Color(255, 255, 255, 255);
            if (enemy.Def.IsNightCreature && !_game.Clock.IsDuskOrNight && enemy.SpawnedAtNight)
            {
                tint = new Color(255, 214, 190, 255);
            }

            float drawWidth = def.FrameWidth;
            float drawHeight = def.FrameHeight;
            float bob = (float) Math.Sin(enemy.AnimationTime * 4f + enemy.Id) * 1f;
            float drawX = Snap(sx - drawWidth * 0.5f);
            float drawY = Snap(sy - drawHeight * 0.5f + bob);
            if (sheet != null)
            {
                ui.ImageRegion(sheet, drawX, drawY, drawWidth, drawHeight, col * def.FrameWidth, row * def.FrameHeight,
                    def.FrameWidth, def.FrameHeight, tint);
            }
            else
            {
                ui.Rect(sx - 8f, sy - 8f, 16f, 16f, new Color(128, 86, 164, 255));
            }

            if (enemy.State == EnemyState.Detect)
            {
                ui.Text("!", sx, sy - drawHeight * 0.6f - 12f, new Color(255, 104, 104, 255), 0.72f, UiTextAlign.Center);
            }
            else if (enemy.State == EnemyState.Attack)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 20f);
                ui.Outline(sx - def.Radius - 3f, sy - def.Radius - 3f, def.Radius * 2f + 6f, def.Radius * 2f + 6f,
                    1.8f, new Color(255, 88, 88, (int) (140 + 100 * pulse)));
            }
            else if (enemy.State == EnemyState.Retreat)
            {
                ui.Text("...", sx, sy - drawHeight * 0.6f - 12f, new Color(200, 210, 240, 235), 0.65f, UiTextAlign.Center);
            }

            float bw = Math.Max(16f, def.Radius * 2.2f);
            float bx = sx - bw * 0.5f;
            float by = sy - drawHeight * 0.55f - 5f;
            ui.Rect(Snap(bx - 0.5f), Snap(by - 0.5f), bw + 1f, 3.6f, new Color(12, 10, 16, 210));
            ui.Rect(Snap(bx), Snap(by), bw, 2.8f, new Color(42, 22, 28, 255));
            ui.Rect(Snap(bx), Snap(by), bw * enemy.HealthRatio, 2.8f,
                enemy.Kind == EnemyKind.CaveMonster ? new Color(236, 150, 72, 255) : new Color(234, 82, 100, 255));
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
                case EnemyState.Patrol:
                    return 1 + ((int) (enemy.AnimationTime * 6f + enemy.Id) & 1);
                case EnemyState.Detect:
                    return 0;
                case EnemyState.Chase:
                    return 1 + ((int) (enemy.AnimationTime * 9f + enemy.Id) & 1);
                case EnemyState.Attack:
                    return 3;
                case EnemyState.Hurt:
                    return 4;
                case EnemyState.Retreat:
                    return 1 + ((int) (enemy.AnimationTime * 8f + enemy.Id) & 1);
                case EnemyState.Death:
                    return 5;
                default:
                    return 0;
            }
        }

        /// <summary>
        /// Draws the player using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPlayer(UiBatch ui)
        {
            SurvivalPlayer p = _game.Player;
            float sx = WorldScreenX(p.X);
            float sy = WorldScreenY(p.Y);
            ui.Rect(sx - 8f, sy + 6f, 16f, 5f, new Color(0, 0, 0, 95));

            if (p.Dead)
            {
                DrawAlexSheet(ui, "death", sx, sy, 1);
                return;
            }

            if (p.Sleeping)
            {
                DrawAlexSheet(ui, "sleep", sx, sy, (int) (p.AnimTime * 2f) & 1);
                float rise = (float) Math.Sin(_time * 2.5f) * 3f;
                ui.Text("Z z z", sx + 10f, sy - 22f + rise, new Color(220, 232, 255, 235), 0.65f, UiTextAlign.Center);
                return;
            }

            string key;
            int col;
            switch (p.AnimState)
            {
                case PlayerAnimState.Walk:
                    key = "walk";
                    col = (int) (p.AnimTime * 8f) & 3;
                    break;
                case PlayerAnimState.Run:
                    key = "run";
                    col = (int) (p.AnimTime * 12f) & 3;
                    break;
                case PlayerAnimState.Attack:
                    key = "attack";
                    col = Math.Min(3, (int) ((1f - Math.Max(0f, p.AttackTimer) / 0.26f) * 4f));
                    break;
                case PlayerAnimState.Gather:
                    key = "gather";
                    col = _game.InteractionProgress > 0f
                        ? Math.Min(3, (int) (_game.InteractionProgress * 4f))
                        : (int) (p.AnimTime * 4f) & 3;
                    break;
                case PlayerAnimState.Chop:
                    key = "chop";
                    col = _game.InteractionProgress > 0f
                        ? Math.Min(3, (int) (_game.InteractionProgress * 4f))
                        : (int) (p.AnimTime * 8f) & 3;
                    break;
                case PlayerAnimState.Mine:
                    key = "mine";
                    col = _game.InteractionProgress > 0f
                        ? Math.Min(3, (int) (_game.InteractionProgress * 4f))
                        : (int) (p.AnimTime * 7f) & 3;
                    break;
                case PlayerAnimState.Build:
                    key = "build";
                    col = (int) (p.AnimTime * 8f) & 3;
                    break;
                case PlayerAnimState.PickUp:
                    key = "pickup";
                    col = (int) (p.AnimTime * 10f) & 3;
                    break;
                case PlayerAnimState.Hurt:
                    key = "hurt";
                    col = (int) (p.AnimTime * 10f) & 1;
                    break;
                case PlayerAnimState.Dodge:
                    key = "dodge";
                    col = (int) (p.AnimTime * 12f) & 3;
                    break;
                case PlayerAnimState.Sleep:
                    key = "sleep";
                    col = 0;
                    break;
                case PlayerAnimState.Fishing:
                    key = "fishing";
                    col = _game.InteractionProgress > 0f
                        ? Math.Min(3, (int) (_game.InteractionProgress * 4f))
                        : (int) (p.AnimTime * 4f) & 3;
                    break;
                default:
                    key = "idle";
                    col = (int) (p.AnimTime * 3f) & 3;
                    break;
            }

            int alpha = p.InvulnerableTimer > 0f && p.DodgeTimer <= 0f &&
                        ((int) (_time * 18f) & 1) == 0
                ? 150
                : 255;
            float drawSx = sx;
            float drawSy = sy;
            float rotation = 0f;
            Color? tint = null;
            if (p.AnimState == PlayerAnimState.Build || p.AnimState == PlayerAnimState.PickUp)
            {
                if (col == 1 || col == 2)
                {
                    drawSy += 1f;
                }
            }
            else if (p.AnimState == PlayerAnimState.Hurt)
            {
                drawSx += ((int) (p.AnimTime * 32f) & 1) == 0 ? -1f : 1f;
                tint = new Color(255, 196, 188, 255);
            }
            else if (p.AnimState == PlayerAnimState.Dodge && p.DodgeTimer > 0f)
            {
                float progress = 1f - Math.Max(0f, p.DodgeTimer) / SurvivalConfig.DodgeDuration;
                // The dodge sheet holds a single pose, so roll in crisp quarter turns instead of
                // rotating pixel art by arbitrary angles.
                rotation = Math.Min(3f, (float) Math.Floor(progress * 4f)) * 90f;
                drawSy -= 1f;
            }

            DrawAlexSheet(ui, key, drawSx, drawSy, col, alpha, rotation, tint);

            if (p.AnimState == PlayerAnimState.Attack && p.AttackTimer > 0f)
            {
                float fx = SurvivalGame.FacingVectorX(p.Facing);
                float fy = SurvivalGame.FacingVectorY(p.Facing);
                float angle = (float) Math.Atan2(fy, fx);
                ItemDef weapon = p.SelectedItemDef;
                float reach = weapon != null && weapon.AttackRange > 0f ? weapon.AttackRange : 20f;
                float progress = 1f - p.AttackTimer / 0.26f;
                ui.Line(sx + fx * 6f, sy + fy * 6f, sx + (float) Math.Cos(angle - 0.6f + progress * 1.2f) * reach,
                    sy + (float) Math.Sin(angle - 0.6f + progress * 1.2f) * reach, 2f,
                    new Color(255, 246, 214, 160));
            }

            if (p.AnimState == PlayerAnimState.Fishing)
            {
                float fx = SurvivalGame.FacingVectorX(p.Facing);
                float fy = SurvivalGame.FacingVectorY(p.Facing);
                float bx = sx + fx * 20f;
                float by = sy + fy * 14f - 2f;
                ui.Line(sx + fx * 6f, sy - 4f, bx, by + (float) Math.Sin(_time * 5f) * 1.5f, 1f,
                    new Color(232, 238, 246, 200));
                ui.Rect(bx - 1.5f, by - 1.5f, 3f, 3f, new Color(255, 120, 96, 255));
            }
        }

        /// <summary>
        /// Draws the alex sheet using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="key">The key</param>
        /// <param name="sx">The sx</param>
        /// <param name="sy">The sy</param>
        /// <param name="col">The col</param>
        /// <param name="alpha">The alpha</param>
        /// <param name="rotationDegrees">The rotation degrees</param>
        /// <param name="tint">The tint</param>
        private void DrawAlexSheet(UiBatch ui, string key, float sx, float sy, int col, int alpha = 255,
            float rotationDegrees = 0f, Color? tint = null)
        {
            Image sheet = GetImage("Characters/alex_" + key + ".bmp");
            const int frameWidth = 16;
            const int frameHeight = 24;
            int row = (int) _game.Player.Facing;
            if (sheet != null)
            {
                int maxCols = Math.Max(1, sheet.Width / frameWidth);
                int maxRows = Math.Max(1, sheet.Height / frameHeight);
                col = Math.Max(0, col % maxCols);
                row = Math.Clamp(row, 0, maxRows - 1);
                Color drawTint = tint.HasValue
                    ? new Color(tint.Value.R, tint.Value.G, tint.Value.B, alpha)
                    : new Color(255, 255, 255, alpha);
                ui.ImageRegion(sheet, Snap(sx - frameWidth * 0.5f), Snap(sy + 8f - frameHeight), frameWidth,
                    frameHeight, col * frameWidth, row * frameHeight, frameWidth, frameHeight,
                    drawTint, rotationDegrees);
            }
            else
            {
                ui.Rect(sx - 7f, sy - 16f, 14f, 24f, new Color(96, 148, 112, alpha));
            }
        }

        /// <summary>
        /// Draws the drop using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="drop">The drop</param>
        private void DrawDrop(UiBatch ui, SurvivalDrop drop)
        {
            float sx = WorldScreenX(drop.X);
            float sy = WorldScreenY(drop.Y);
            if (sx < -20f || sx > 660f || sy < -20f || sy > 380f)
            {
                return;
            }

            float bob = (float) Math.Sin(_time * 4f + drop.Id) * 2f;
            float fade = drop.Lifetime - drop.Age;
            if (fade < 15f && ((int) (_time * 8f) & 1) == 0)
            {
                return;
            }

            ui.Rect(sx - 6f, sy + 4f, 12f, 4f, new Color(0, 0, 0, 76));
            float dropX = Snap(sx - 8f);
            float dropY = Snap(sy - 8f + bob);
            ui.Rect(dropX, dropY, 16f, 16f, new Color(255, 232, 150, 34));
            ItemDef def = drop.Def;
            Image icon = def != null ? GetImage(def.IconResource) : null;
            if (icon != null)
            {
                ui.ImageRegion(icon, dropX, dropY, icon.Width, icon.Height, 0f, 0f, icon.Width, icon.Height);
            }
            else
            {
                ui.Rect(sx - 4f, sy - 4f + bob, 8f, 8f, new Color(255, 226, 150, 255));
            }

            if (drop.Count > 1)
            {
                ui.Text("x" + drop.Count, sx + 5f, sy + 1f + bob, new Color(255, 246, 214, 235), 0.65f,
                    UiTextAlign.Left);
            }
        }

        /// <summary>
        /// Draws the world particles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWorldParticles(UiBatch ui)
        {
            IReadOnlyList<Particle> particles = _game.Effects.Particles.Particles;
            float camX = _game.CameraX;
            float camY = _game.CameraY;
            for (int i = 0; i < particles.Count; i++)
            {
                Particle p = particles[i];
                float sx = WorldScreenX(p.Position.X);
                float sy = WorldScreenY(p.Position.Y);
                if (sx < -40f || sx > 680f || sy < -40f || sy > 400f)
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
                        ui.Outline(sx - size * 0.5f, sy - size * 0.5f, size, size, 1.3f, color);
                        break;
                    case ParticleShape.Spark:
                    {
                        float vx = p.Velocity.X;
                        float vy = p.Velocity.Y;
                        float speed = (float) Math.Sqrt(vx * vx + vy * vy);
                        if (speed > 0.8f)
                        {
                            float len = size * 1.8f;
                            ui.Line(sx, sy, sx - vx / speed * len, sy - vy / speed * len, Math.Max(1f, size * 0.32f),
                                color);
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
                        ui.Rect(sx - size * 0.35f, sy - size * 0.4f, size * 0.55f, size * 0.45f,
                            new Color(255, 255, 255, (int) (color.A * 0.12f)));
                        break;
                    }
                    default:
                        ui.Rect(sx - size * 0.5f, sy - size * 0.5f, size, size, color);
                        break;
                }
            }
        }

        /// <summary>
        /// Draws the weather and lighting using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWeatherAndLighting(UiBatch ui)
        {
            float darkness = Math.Max(0f, Math.Min(0.86f,
                _game.Clock.DarknessAlpha * 0.86f + _game.Weather.DarknessBonus));
            if (darkness > 0.01f)
            {
                ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight,
                    new Color(8, 12, 40, (int) (darkness * 255f)));
                // Light sources and a faint player visibility halo.
                DrawLight(ui, WorldScreenX(_game.Player.X), WorldScreenY(_game.Player.Y), 46f,
                    new Color(182, 210, 255, 160), 0.34f);
                for (int i = 0; i < _game.Structures.Count; i++)
                {
                    StructureEntity s = _game.Structures[i];
                    if (!s.IsLitLight)
                    {
                        continue;
                    }

                    float sx = WorldScreenX(s.X);
                    float sy = WorldScreenY(s.Y);
                    if (sx < -120f || sx > 760f || sy < -120f || sy > 480f)
                    {
                        continue;
                    }

                    float flicker = 0.9f + 0.1f * (float) Math.Sin(_time * 9f + s.Id * 1.7f);
                    DrawLight(ui, sx, sy - 4f, s.Def.LightRadius * flicker, new Color(255, 190, 96, 255), 1f);
                }
            }

            float fog = _game.Weather.FogIntensity;
            if (fog > 0.04f)
            {
                ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight,
                    new Color(184, 198, 206, (int) (fog * 96f)));
                for (int i = 0; i < 5; i++)
                {
                    float drift = (float) (((_time * (9f + i * 3f) + i * 97f) % 760f) - 60f);
                    float y = 70f + i * 46f;
                    ui.Rect(drift, y, 120f + i * 20f, 10f, new Color(206, 216, 222, (int) (fog * 45f)));
                }
            }

            float rain = _game.Weather.RainIntensity;
            if (rain > 0.05f)
            {
                int drops = (int) (rain * 90f);
                float slant = _game.Weather.IsStorm ? 22f : 12f;
                for (int i = 0; i < drops; i++)
                {
                    float speed = 310f + (i % 5) * 30f;
                    float x = (i * 67.3f + _time * 46f) % 690f - 20f;
                    float y = (i * 41.7f + _time * speed) % 390f - 20f;
                    ui.Line(x, y, x - slant * 0.32f, y + 9f + (rain > 0.8f ? 3f : 0f), 1.1f,
                        new Color(190, 222, 246, (int) (90 + 80 * rain)));
                }
            }

            if (_game.Weather.FlashTimer > 0f)
            {
                float flash = _game.Weather.FlashTimer / 0.2f;
                ui.Rect(0f, 0f, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight,
                    new Color(238, 244, 255, (int) (flash * 145f)));
            }
        }

        /// <summary>
        /// Draws the light using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="radius">The radius</param>
        /// <param name="color">The color</param>
        /// <param name="strength">The strength</param>
        private static void DrawLight(UiBatch ui, float cx, float cy, float radius, Color color, float strength)
        {
            if (radius <= 1f)
            {
                return;
            }

            for (int layer = 0; layer < 3; layer++)
            {
                float r = radius * (1f - layer * 0.26f);
                int alpha = (int) (10f + 9f * strength + layer * 7f);
                Color glow = new Color(color.R, color.G, color.B, Math.Min(70, alpha));
                for (float dy = -r + 2f; dy <= r - 2f; dy += 4f)
                {
                    float rem = r * r - dy * dy;
                    if (rem <= 0f)
                    {
                        continue;
                    }

                    float half = (float) Math.Sqrt(rem);
                    ui.Rect(cx - half, cy + dy, half * 2f, 4f, glow);
                }
            }
        }

        /// <summary>
        /// Draws the floating texts world using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawFloatingTextsWorld(UiBatch ui)
        {
            IReadOnlyList<SurvivalFloatingText> texts = _game.Effects.FloatingTexts;
            for (int i = 0; i < texts.Count; i++)
            {
                SurvivalFloatingText entry = texts[i];
                float progress = entry.MaxLife > 0f ? 1f - entry.Life / entry.MaxLife : 1f;
                int alpha = (int) (255f * Math.Max(0.12f, 1f - progress * progress));
                Color color = new Color(entry.Color.R, entry.Color.G, entry.Color.B, alpha);
                ui.Text(entry.Text, WorldScreenX(entry.X), WorldScreenY(entry.Y - progress * 15f), color,
                    entry.Scale, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the world markers using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWorldMarkers(UiBatch ui)
        {
            if (_game.Screen != SurvivalScreen.Playing || _game.Panel != SurvivalPanel.None)
            {
                return;
            }

            if (_game.HasInteractionMarker && !_game.PlacementActive)
            {
                float sx = WorldScreenX(_game.InteractionMarkerX);
                float sy = WorldScreenY(_game.InteractionMarkerY);
                float bob = (float) Math.Sin(_time * 4.5f) * 1.8f;
                bool hold = _game.IsInteractHolding && _game.InteractionProgress < 0.999f;
                if (hold)
                {
                    float width = 34f;
                    float bx = sx - width * 0.5f;
                    float by = sy - 23f + bob;
                    ui.Rect(bx - 1f, by - 1f, width + 2f, 9f, new Color(8, 10, 14, 255));
                    ui.Rect(bx, by, width, 7f, new Color(34, 36, 46, 255));
                    ui.Rect(bx, by, width * _game.InteractionProgress, 7f, new Color(255, 224, 130, 255));
                    ui.Outline(bx, by, width, 7f, 1f, new Color(240, 220, 170, 200));
                }
                else if (!string.IsNullOrEmpty(_game.InteractionPrompt) && _game.InteractionPrompt.StartsWith("[E]", StringComparison.Ordinal))
                {
                    ui.Panel(sx - 12f, sy - 24f + bob, 24f, 16f, new Color(10, 12, 20, 240),
                        new Color(240, 214, 144, 220), 1f);
                    ui.Text("E", sx, sy - 21f + bob, new Color(255, 240, 196, 255), 0.65f, UiTextAlign.Center);
                }
            }

            if (_game.PlacementActive && _mouseValid && _game.PlacementKind.HasValue)
            {
                float wx = ScreenToWorldX(_mouseX);
                float wy = ScreenToWorldY(_mouseY);
                StructurePlacementResult result = _game.EvaluatePlacement(_game.PlacementKind.Value, wx, wy,
                    _game.PlacementRotation);
                float sx = WorldScreenX(result.X);
                float sy = WorldScreenY(result.Y);
                Color color = result.Valid ? new Color(126, 238, 152, 255) : new Color(255, 102, 102, 255);
                ui.Rect(sx - 8f, sy - 8f, 16f, 16f, new Color(color.R, color.G, color.B, result.Valid ? 54 : 78));
                ui.Outline(sx - 8f, sy - 8f, 16f, 16f, 1.6f, color);
                StructureDef def = StructureCatalog.Get(_game.PlacementKind.Value);
                Image sprite = GetImage(def.SpriteResource);
                if (sprite != null)
                {
                    float w = sprite.Width;
                    float h = sprite.Height;
                    Color ghost = result.Valid ? new Color(224, 255, 230, 185) : new Color(255, 168, 168, 185);
                    ui.ImageRegion(sprite, Snap(sx - w * 0.5f), Snap(sy - h * 0.5f + 2f), w, h, 0f, 0f, sprite.Width,
                        sprite.Height, ghost, def.IsRotatable ? _game.PlacementRotation * 90f : 0f);
                }

                if (!result.Valid)
                {
                    float textY = sy - 18f;
                    if (textY < 24f)
                    {
                        textY = sy + 16f;
                    }

                    float tw = Math.Max(80f, BitmapFont.MeasureWidth(SampleLocalization.Translate(result.Reason), 0.65f) + 16f);
                    ui.Panel(sx - tw * 0.5f, textY - 2f, tw, 15f, new Color(10, 8, 10, 235), color, 1f);
                    ui.Text(result.Reason, sx, textY, color, 0.65f, UiTextAlign.Center);
                }
            }
        }

        /// <summary>
        /// Draws the world debug using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWorldDebug(UiBatch ui)
        {
            SurvivalWorldMap map = _game.Map;
            float tile = map.TileSize;
            // Chunk boundaries.
            for (int cy = 0; cy <= _game.Chunks.ChunkCount; cy++)
            {
                float py = WorldScreenY(cy * SurvivalConfig.ChunkPixels);
                if (py > -10f && py < 370f)
                {
                    ui.Line(0f, py, 640f, py, 1f, new Color(100, 220, 255, 80));
                }
            }

            for (int cx = 0; cx <= _game.Chunks.ChunkCount; cx++)
            {
                float px = WorldScreenX(cx * SurvivalConfig.ChunkPixels);
                if (px > -10f && px < 650f)
                {
                    ui.Line(px, 0f, px, 360f, 1f, new Color(100, 220, 255, 80));
                }
            }

            // Active chunk tint.
            IReadOnlyList<ChunkState> active = _game.Chunks.ActiveChunks;
            for (int i = 0; i < active.Count; i++)
            {
                ChunkState chunk = active[i];
                float px = WorldScreenX(chunk.Cx * SurvivalConfig.ChunkPixels);
                float py = WorldScreenY(chunk.Cy * SurvivalConfig.ChunkPixels);
                ui.Outline(px + 1f, py + 1f, SurvivalConfig.ChunkPixels - 2f, SurvivalConfig.ChunkPixels - 2f,
                    1f, new Color(120, 230, 255, 110));
            }

            // Tile grid near player.
            int txMin = Math.Max(0, (int) ((_game.CameraX - 330f) / tile));
            int txMax = Math.Min(map.WidthTiles - 1, (int) ((_game.CameraX + 330f) / tile));
            int tyMin = Math.Max(0, (int) ((_game.CameraY - 190f) / tile));
            int tyMax = Math.Min(map.HeightTiles - 1, (int) ((_game.CameraY + 190f) / tile));
            for (int x = txMin; x <= txMax; x++)
            {
                float px = WorldScreenX(x * tile);
                ui.Line(px, 0f, px, 360f, 1f, new Color(96, 214, 255, 30));
            }

            for (int y = tyMin; y <= tyMax; y++)
            {
                float py = WorldScreenY(y * tile);
                ui.Line(0f, py, 640f, py, 1f, new Color(96, 214, 255, 30));
            }

            // Player collider.
            float psx = WorldScreenX(_game.Player.X);
            float psy = WorldScreenY(_game.Player.Y);
            ui.Outline(psx - SurvivalConfig.PlayerRadius, psy - SurvivalConfig.PlayerRadius,
                SurvivalConfig.PlayerRadius * 2f, SurvivalConfig.PlayerRadius * 2f, 1.4f,
                new Color(255, 236, 120, 230));

            // Resource / structure colliders.
            for (int i = 0; i < _game.Resources.Count; i++)
            {
                ResourceNode node = _game.Resources[i];
                if (!node.Def.IsSolid || node.IsDepleted)
                {
                    continue;
                }

                float sx = WorldScreenX(node.X);
                float sy = WorldScreenY(node.Y);
                if (sx < -20f || sx > 660f || sy < -20f || sy > 380f)
                {
                    continue;
                }

                DrawCircleOutline(ui, sx, sy, node.Def.CollisionRadius, new Color(255, 164, 96, 160), 1f);
            }

            for (int i = 0; i < _game.Structures.Count; i++)
            {
                StructureEntity structure = _game.Structures[i];
                float sx = WorldScreenX(structure.X);
                float sy = WorldScreenY(structure.Y);
                ui.Outline(sx - 8f, sy - 8f, 16f, 16f, 1f,
                    structure.IsSolidNow ? new Color(255, 110, 255, 190) : new Color(130, 220, 255, 150));
            }

            // Enemy detection radii and AI state labels.
            for (int i = 0; i < _game.Enemies.Count; i++)
            {
                EnemyEntity enemy = _game.Enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                float sx = WorldScreenX(enemy.X);
                float sy = WorldScreenY(enemy.Y);
                DrawCircleOutline(ui, sx, sy, enemy.Def.DetectRadius, new Color(255, 110, 110, 90), 1f);
                DrawCircleOutline(ui, sx, sy, enemy.Def.Radius, new Color(255, 150, 150, 220), 1.2f);
                ui.Text(Fit(enemy.Kind + " " + enemy.State, 22), sx, sy - enemy.Def.DrawSize * 0.55f - 16f,
                    new Color(255, 196, 190, 240), 0.65f, UiTextAlign.Center);
            }

            // Animal detection radii and states.
            for (int i = 0; i < _game.Animals.Count; i++)
            {
                AnimalEntity animal = _game.Animals[i];
                if (!animal.IsAlive)
                {
                    continue;
                }

                float sx = WorldScreenX(animal.X);
                float sy = WorldScreenY(animal.Y);
                if (sx < -80f || sx > 720f || sy < -80f || sy > 440f)
                {
                    continue;
                }

                DrawCircleOutline(ui, sx, sy, animal.Def.DetectRadius, new Color(130, 236, 180, 80), 1f);
                ui.Text(Fit(animal.Kind + " " + animal.State, 22), sx, sy - animal.Def.DrawSize * 0.55f - 14f,
                    new Color(184, 244, 210, 230), 0.65f, UiTextAlign.Center);
            }

            // Debug info panel.
            float px0 = 4f;
            float py0 = 94f;
            UiWidgets.Panel(ui, px0, py0, 360f, 108f, DebugTheme, false, true);
            float ty = py0 + 6f;
            ui.Text("F3 DEBUG   FPS " + _smoothedFps.ToString("0.0", CultureInfo.InvariantCulture) +
                    "  DT " + (_lastDeltaTime * 1000f).ToString("0.0", CultureInfo.InvariantCulture) + "ms",
                px0 + 8f, ty, new Color(150, 244, 255, 255), 0.65f);
            ty += 12f;
            ui.Text("POS " + (int) _game.Player.X + "," + (int) _game.Player.Y + "  CHUNK " +
                    _game.Chunks.PlayerChunkX + "," + _game.Chunks.PlayerChunkY + "  ACTIVE " +
                    _game.Chunks.ActiveChunkCount,
                px0 + 8f, ty, new Color(200, 244, 224, 255), 0.65f);
            ty += 12f;
            ui.Text(Fit("RES " + _game.Resources.Count + "  ANIMALS " + _game.Animals.Count + "  ENEMIES " +
                        _game.Enemies.Count + "  STRUCT " + _game.Structures.Count + "  FX " +
                        _game.Effects.ParticleCount, 52),
                px0 + 8f, ty, new Color(226, 238, 190, 255), 0.65f);
            ty += 12f;
            ui.Text("DAY " + _game.Clock.DayNumber + " " + _game.Clock.TimeLabel + " " +
                    _game.Clock.Phase.ToString().ToUpperInvariant() + "  " + _game.Weather.WeatherName,
                px0 + 8f, ty, new Color(244, 224, 164, 255), 0.65f);
            ty += 12f;
            ui.Text("PLAYER " + _game.Player.AnimState + "  HP " + (int) _game.Player.Health + "  FOOD " +
                    (int) _game.Player.Hunger + "  WATER " + (int) _game.Player.Thirst,
                px0 + 8f, ty, new Color(228, 232, 246, 255), 0.65f);
            ty += 12f;
            ui.Text("STATE " + _game.Player.Status + "  TIER " + _game.Progression.TierLabel + "  INV " +
                    _game.Player.Inventory.UsedSlots + "/" + _game.Player.Inventory.Capacity,
                px0 + 8f, ty, new Color(196, 220, 250, 255), 0.65f);
            ty += 12f;
            ui.Text("BIOME " + _game.CurrentBiome + "  TEMP " +
                    _game.Player.Temperature.ToString("0", CultureInfo.InvariantCulture),
                px0 + 8f, ty, new Color(190, 236, 210, 255), 0.65f);
            ty += 12f;
            if (_game.Player.SelectedSlot != null)
            {
                InventorySlot selected = _game.Player.SelectedSlot;
                string itemText = selected.IsEmpty ? "EMPTY" : selected.ItemId + " x" + selected.Count;
                ui.Text("SLOT " + _game.Player.SelectedHotbar + " " + itemText, px0 + 8f, ty,
                    new Color(244, 224, 164, 235), 0.65f);
            }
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

        /// <summary>
        /// Draws the image using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="resource">The resource</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="tint">The tint</param>
        /// <param name="rotation">The rotation</param>
        private void DrawImage(UiBatch ui, string resource, float x, float y, float width, float height, Color? tint,
            float rotation = 0f)
        {
            Image image = GetImage(resource);
            if (image != null)
            {
                ui.ImageRegion(image, x, y, width, height, 0f, 0f, image.Width, image.Height, tint, rotation);
            }
            else
            {
                Color color = tint ?? new Color(140, 150, 164, 255);
                ui.Rect(x, y, width, height, color);
            }
        }
    }
}
