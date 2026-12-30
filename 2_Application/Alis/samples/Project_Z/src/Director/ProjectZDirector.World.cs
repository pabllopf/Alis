// --------------------------------------------------------------------------
//  File:ProjectZDirector.World.cs
//  Alis: PROJECT Z - top-down world renderer, camera, lighting, weather, entities and map drawing
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The project director class
    /// </summary>
    public sealed partial class ProjectZDirector
    {
        /// <summary>
        /// The draw entity class
        /// </summary>
        private sealed class DrawEntity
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
            /// The ref
            /// </summary>
            public object Ref;
            /// <summary>
            /// The index
            /// </summary>
            public int Index;
        }

        /// <summary>
        /// The draw entity
        /// </summary>
        private readonly List<DrawEntity> _drawEntities = new List<DrawEntity>();
        /// <summary>
        /// The tile size
        /// </summary>
        private const float Ts = ProjectZConstants.TileSize;

        /// <summary>
        /// Tiles the hash using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The int</returns>
        private static int TileHash(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return h ^ (h >> 16);
            }
        }

        /// <summary>
        /// Varies the c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="hash">The hash</param>
        /// <param name="amount">The amount</param>
        /// <returns>The color</returns>
        private static Color Vary(Color c, int hash, int amount)
        {
            int d = (hash % (amount * 2 + 1)) - amount;
            return new Color(Math.Max(0, Math.Min(255, (int)c.R + d)), Math.Max(0, Math.Min(255, (int)c.G + d)), Math.Max(0, Math.Min(255, (int)c.B + d)), c.A);
        }

        /// <summary>
        /// Tiles the base color using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="t">The </param>
        /// <returns>The color</returns>
        private static Color TileBaseColor(WorldState w, int x, int y, Tile t)
        {
            int hash = TileHash(x, y);
            switch (t.Kind)
            {
                case TileKind.Grass: return Vary(new Color(46, 92, 52, 255), hash, 9);
                case TileKind.Dirt: return Vary(new Color(98, 76, 52, 255), hash, 8);
                case TileKind.Road: return Vary(new Color(46, 50, 58, 255), hash, 5);
                case TileKind.Sidewalk: return Vary(new Color(124, 126, 132, 255), hash, 6);
                case TileKind.Floor:
                {
                    if (t.BuildingId >= 0)
                    {
                        Building b = w.GetBuilding(t.BuildingId);
                        if (b != null)
                        {
                            switch (b.Type)
                            {
                                case BuildingType.Hospital: return Vary(new Color(142, 154, 158, 255), hash, 5);
                                case BuildingType.PoliceStation:
                                case BuildingType.Military: return Vary(new Color(84, 96, 110, 255), hash, 5);
                                case BuildingType.Shop:
                                case BuildingType.Supermarket: return Vary(new Color(146, 134, 116, 255), hash, 6);
                                case BuildingType.Warehouse:
                                case BuildingType.Garage:
                                case BuildingType.Workshop: return Vary(new Color(104, 100, 96, 255), hash, 5);
                                case BuildingType.House:
                                case BuildingType.Apartment:
                                case BuildingType.Cabin: return Vary(new Color(118, 86, 58, 255), hash, 7);
                                default: return Vary(new Color(110, 104, 94, 255), hash, 6);
                            }
                        }
                    }
                    return Vary(new Color(116, 100, 82, 255), hash, 6);
                }
                case TileKind.Wall: return Vary(t.PlayerBuilt ? new Color(132, 106, 72, 255) : new Color(66, 62, 64, 255), hash, 6);
                case TileKind.Door: return t.Open ? new Color(46, 38, 32, 255) : new Color(118, 76, 42, 255);
                case TileKind.Window: return t.Broken ? new Color(34, 42, 52, 255) : new Color(94, 154, 196, 255);
                case TileKind.Furniture: return Vary(new Color(96, 80, 62, 255), hash, 5);
                case TileKind.Rubble: return Vary(new Color(74, 72, 70, 255), hash, 12);
                case TileKind.Water: return new Color(34, 86, 132, 255);
                case TileKind.Tree: return Vary(new Color(34, 72, 42, 255), hash, 8);
                case TileKind.Fence: return new Color(86, 66, 44, 255);
                case TileKind.Farmland: return Vary(new Color(92, 68, 44, 255), hash, 6);
                case TileKind.Concrete: return Vary(new Color(104, 108, 112, 255), hash, 5);
                default: return new Color(50, 70, 50, 255);
            }
        }

        /// <summary>
        /// Maps the tile color using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The color</returns>
        private static Color MapTileColor(WorldState w, int x, int y)
        {
            Tile t = w.TileAt(x, y);
            if (t == null) return new Color(12, 15, 18, 255);
            Color c = TileBaseColor(w, x, y, t);
            switch (t.Kind)
            {
                case TileKind.Grass: case TileKind.Tree: return new Color(42, 96, 58, 255);
                case TileKind.Dirt: case TileKind.Farmland: return new Color(108, 82, 54, 255);
                case TileKind.Road: return new Color(56, 60, 68, 255);
                case TileKind.Sidewalk: return new Color(136, 138, 142, 255);
                case TileKind.Water: return new Color(48, 112, 168, 255);
                case TileKind.Wall: return new Color(120, 118, 112, 255);
                case TileKind.Floor: case TileKind.Door: case TileKind.Window: case TileKind.Furniture: return new Color(178, 150, 108, 255);
                case TileKind.Rubble: return new Color(98, 96, 94, 255);
                default: return new Color((int)c.R, (int)c.G, (int)c.B, 255);
            }
        }

        /// <summary>
        /// Draws the world using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWorld(UiBatch ui)
        {
            WorldState w = _game.World;
            CharacterState p = w.Player;
            float ts = Ts;
            int x0 = Math.Max(0, (int)Math.Floor(_cameraX / ts) - 1);
            int y0 = Math.Max(0, (int)Math.Floor(_cameraY / ts) - 1);
            int x1 = Math.Min(w.Width - 1, (int)Math.Floor((_cameraX + DesignW) / ts) + 1);
            int y1 = Math.Min(w.Height - 1, (int)Math.Floor((_cameraY + DesignH) / ts) + 1);
            float ambient = TimeSystem.GetAmbientLight(w);

            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    Tile t = w.TileAt(x, y);
                    if (t == null) continue;
                    float sx = x * ts - _cameraX;
                    float sy = y * ts - _cameraY;
                    bool explored = IsChunkExplored(w, x, y);
                    Color baseColor = TileBaseColor(w, x, y, t);
                    if (!explored)
                    {
                        baseColor = new Color((int)(baseColor.R * 0.32f), (int)(baseColor.G * 0.34f), (int)(baseColor.B * 0.38f), 255);
                    }
                    ui.Rect(sx - 0.5f, sy - 0.5f, ts + 1f, ts + 1f, baseColor);
                    int hash = TileHash(x, y);
                    switch (t.Kind)
                    {
                        case TileKind.Grass:
                            if ((hash & 7) == 0) ui.Rect(sx + 6 + hash % 16, sy + 8 + (hash >> 3) % 14, 3f, 5f, new Color(72, 122, 68, 180));
                            break;
                        case TileKind.Road:
                            if ((Math.Abs(x - y) % 5) == 0) ui.Rect(sx + 6f, sy + ts * 0.5f - 1.5f, ts - 12f, 3f, new Color(186, 178, 132, explored ? 150 : 50));
                            else if ((hash & 15) == 0) ui.Rect(sx + 4f, sy + 5f, 6f, 2f, new Color(60, 62, 68, 180));
                            break;
                        case TileKind.Sidewalk:
                            ui.Rect(sx, sy, ts, 1f, new Color(154, 156, 160, 90));
                            ui.Rect(sx, sy, 1f, ts, new Color(98, 100, 106, 90));
                            break;
                        case TileKind.Floor:
                            if ((x & 1) == 0) ui.Rect(sx, sy, 1f, ts, new Color(40, 34, 28, 70));
                            if ((y & 3) == 1) ui.Rect(sx, sy + 10f, ts, 1f, new Color(40, 34, 28, 45));
                            break;
                        case TileKind.Wall:
                            ui.Rect(sx, sy, ts, 5f, t.PlayerBuilt ? new Color(164, 132, 92, 200) : new Color(92, 88, 86, 200));
                            if (t.PlayerBuilt)
                            {
                                ui.Line(sx + 4f, sy + 12f, sx + ts - 4f, sy + 12f, 1.5f, new Color(96, 72, 46, 160));
                                ui.Line(sx + 4f, sy + 22f, sx + ts - 4f, sy + 22f, 1.5f, new Color(96, 72, 46, 160));
                            }
                            if (t.MaxStructureHp > 0f && t.StructureHp < t.MaxStructureHp - 0.5f)
                            {
                                float frac = Math.Max(0f, Math.Min(1f, t.StructureHp / t.MaxStructureHp));
                                ui.Rect(sx + 4f, sy - 6f, ts - 8f, 4f, new Color(10, 10, 12, 210));
                                ui.Rect(sx + 4f, sy - 6f, (ts - 8f) * frac, 4f, frac > 0.5f ? new Color(126, 228, 156, 255) : frac > 0.2f ? new Color(255, 196, 92, 255) : new Color(255, 92, 92, 255));
                            }
                            break;
                        case TileKind.Door:
                            ui.Rect(sx + 2f, sy + 2f, ts - 4f, ts - 4f, t.Open ? new Color(32, 27, 23, 255) : new Color(142, 92, 50, 255));
                            if (!t.Open)
                            {
                                ui.Rect(sx + ts * 0.5f, sy + ts * 0.35f, ts - 8f, 3f, new Color(78, 48, 26, 220));
                                ui.Rect(sx + ts * 0.5f, sy + ts * 0.62f, ts - 8f, 3f, new Color(78, 48, 26, 220));
                                ui.Rect(sx + ts - 10f, sy + ts * 0.5f - 2f, 4f, 4f, new Color(230, 198, 86, 255));
                            }
                            if (t.Locked) ui.Rect(sx + 4f, sy + 4f, 6f, 6f, new Color(230, 76, 76, 255));
                            break;
                        case TileKind.Window:
                            if (!t.Broken)
                            {
                                ui.Rect(sx + 3f, sy + 3f, ts - 6f, ts - 6f, new Color(132, 190, 226, 200));
                                ui.Line(sx + ts * 0.5f, sy + 3f, sx + ts * 0.5f, sy + ts - 3f, 2f, new Color(210, 232, 246, 180));
                                ui.Line(sx + 3f, sy + ts * 0.5f, sx + ts - 3f, sy + ts * 0.5f, 2f, new Color(210, 232, 246, 180));
                            }
                            else
                            {
                                ui.Rect(sx + 3f, sy + 3f, ts - 6f, ts - 6f, new Color(24, 30, 38, 255));
                                ui.Line(sx + 5f, sy + 6f, sx + 13f, sy + 15f, 1.5f, new Color(150, 190, 214, 180));
                                ui.Line(sx + ts - 6f, sy + ts - 12f, sx + ts - 14f, sy + ts - 5f, 1.5f, new Color(150, 190, 214, 180));
                            }
                            break;
                        case TileKind.Furniture:
                            DrawFurnitureTile(ui, w, t, x, y, sx, sy, explored, ambient);
                            break;
                        case TileKind.Water:
                            ui.Rect(sx + 2f, sy + ((int)(_time * 8f + hash) & 15), ts - 4f, 2f, new Color(96, 164, 210, 220));
                            ui.Rect(sx + 5f, sy + ts - 7f - ((int)(_time * 5f + hash) & 7), ts - 10f, 1.5f, new Color(150, 206, 238, 180));
                            break;
                        case TileKind.Tree:
                        {
                            Image tree = GetImage("Sprites/tree.bmp");
                            if (tree != null) ui.Image(tree, sx - 4f, sy - 12f, ts + 8f, ts + 12f);
                            else
                            {
                                ui.Rect(sx + 13f, sy + 19f, 6f, 12f, new Color(76, 54, 34, 255));
                                ui.Rect(sx + 5f, sy + 4f, 22f, 20f, new Color(36, 96, 52, 255));
                                ui.Rect(sx + 9f, sy + 1f, 14f, 26f, new Color(44, 112, 60, 255));
                            }
                            break;
                        }
                        case TileKind.Fence:
                            ui.Rect(sx + 2f, sy + 8f, ts - 4f, 4f, new Color(128, 98, 62, 255));
                            ui.Rect(sx + 2f, sy + 20f, ts - 4f, 4f, new Color(128, 98, 62, 255));
                            ui.Rect(sx + 6f, sy + 2f, 5f, ts - 4f, new Color(108, 80, 50, 255));
                            ui.Rect(sx + ts - 11f, sy + 2f, 5f, ts - 4f, new Color(108, 80, 50, 255));
                            break;
                        case TileKind.Farmland:
                            ui.Rect(sx + 4f, sy + 6f, ts - 8f, 2f, new Color(70, 50, 32, 160));
                            ui.Rect(sx + 4f, sy + 16f, ts - 8f, 2f, new Color(70, 50, 32, 160));
                            ui.Rect(sx + 4f, sy + 26f, ts - 8f, 2f, new Color(70, 50, 32, 160));
                            break;
                        case TileKind.Rubble:
                            if ((hash & 3) == 0) ui.Rect(sx + 7 + hash % 12, sy + 8 + (hash >> 2) % 12, 6f, 5f, new Color(102, 96, 90, 255));
                            break;
                        case TileKind.Concrete:
                            if ((x + y) % 4 == 0) ui.Rect(sx, sy, ts, 1f, new Color(126, 130, 134, 80));
                            break;
                    }
                    if (t.CropPlanted)
                    {
                        int stage = t.CropGrowth > 0.7f ? 3 : t.CropGrowth > 0.4f ? 2 : 1;
                        Color crop = stage == 3 ? new Color(226, 196, 84, 255) : new Color(98, 190, 96, 255);
                        for (int k = 0; k < stage; k++) ui.Rect(sx + 8f + k * 7f, sy + 22f - stage * 3f, 3f, 8f + stage * 3f, crop);
                    }
                    if (t.Blood > 0.02f)
                    {
                        int a = Math.Min(190, (int)(t.Blood * 190f));
                        ui.Rect(sx + 3f, sy + 18f, 11f, 7f, new Color(118, 16, 20, a));
                        ui.Rect(sx + 15f, sy + 8f, 8f, 6f, new Color(118, 16, 20, a));
                    }
                    if (t.HasBarricade)
                    {
                        Color plank = new Color(214, 174, 108, 255);
                        ui.Line(sx + 2f, sy + 7f, sx + ts - 2f, sy + ts - 9f, 5f, new Color(92, 64, 34, 255));
                        ui.Line(sx + 2f, sy + 8f, sx + ts - 2f, sy + ts - 8f, 3.5f, plank);
                        ui.Line(sx + 2f, sy + ts - 8f, sx + ts - 2f, sy + 8f, 3.5f, plank);
                        float frac = t.MaxBarricadeHp > 0f ? Math.Max(0f, Math.Min(1f, t.BarricadeHp / t.MaxBarricadeHp)) : 0f;
                        ui.Rect(sx + 4f, sy - 11f, ts - 8f, 4f, new Color(10, 10, 12, 210));
                        ui.Rect(sx + 4f, sy - 11f, (ts - 8f) * frac, 4f, new Color(255, 196, 92, 255));
                    }
                    if (t.Fire > 0.05f)
                    {
                        float flick = 0.7f + 0.3f * (float)Math.Sin(_time * 12f + x * 1.7f);
                        ui.Rect(sx + 7f, sy + 10f - flick * 4f, 8f, 20f, new Color(255, 110, 32, 230));
                        ui.Rect(sx + 12f, sy + 4f, 12f, 26f, new Color(255, 170, 42, 220));
                        ui.Rect(sx + 17f, sy + 14f, 7f, 16f, new Color(255, 232, 120, 235));
                    }
                }
            }

            // Noise rings give the player readable feedback about how far sound travels.
            DrawNoiseRings(ui, w);
            DrawEntityLayer(ui, w, p);

            // Night and weather lighting overlays.
            if (ambient < 0.999f)
            {
                int alpha = (int)((1f - ambient) * 178f);
                ui.Rect(0f, 0f, DesignW, DesignH, new Color(8, 14, 34, Math.Min(210, alpha)));
                if (p != null && p.FlashlightOn && ambient < 0.55f)
                {
                    float px = p.X - _cameraX, py = p.Y - _cameraY;
                    ui.Rect(px - 170f, py - 150f, 340f, 300f, new Color(255, 242, 198, 18));
                    ui.Rect(px - 95f, py - 85f, 190f, 170f, new Color(255, 242, 198, 18));
                }
            }
            DrawWeatherOverlay(ui, w);

            // Crosshair / aim indicator.
            if (_panel == ProjectZPanel.None && _mouseValid && !w.Player.IsDead)
            {
                Color ret = new Color(255, 232, 170, 170);
                ui.Rect(_mouseX - 9f, _mouseY, 18f, 1.5f, ret);
                ui.Rect(_mouseX, _mouseY - 9f, 1.5f, 18f, ret);
            }
            if (_damageFlash > 0f)
            {
                ui.Rect(0f, 0f, DesignW, DesignH, new Color(188, 24, 24, (int)(_damageFlash * 42f)));
            }
        }

        /// <summary>
        /// Draws the furniture tile using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        /// <param name="t">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="sx">The sx</param>
        /// <param name="sy">The sy</param>
        /// <param name="explored">The explored</param>
        /// <param name="ambient">The ambient</param>
        private void DrawFurnitureTile(UiBatch ui, WorldState w, Tile t, int x, int y, float sx, float sy, bool explored, float ambient)
        {
            float ts = Ts;
            Color propColor;
            switch (t.Prop)
            {
                case PropKind.Bed: propColor = new Color(168, 78, 82, 255); break;
                case PropKind.Fridge: propColor = new Color(198, 204, 208, 255); break;
                case PropKind.Stove: propColor = new Color(58, 60, 64, 255); break;
                case PropKind.Shelf: propColor = new Color(124, 94, 60, 255); break;
                case PropKind.Wardrobe: propColor = new Color(112, 78, 50, 255); break;
                case PropKind.Drawer: propColor = new Color(136, 104, 68, 255); break;
                case PropKind.Crate: propColor = new Color(152, 114, 68, 255); break;
                case PropKind.Locker: propColor = new Color(92, 114, 124, 255); break;
                case PropKind.Counter: propColor = new Color(150, 128, 96, 255); break;
                case PropKind.Workbench: propColor = new Color(112, 86, 58, 255); break;
                case PropKind.Couch: propColor = new Color(96, 84, 122, 255); break;
                case PropKind.Trash: propColor = new Color(74, 82, 72, 255); break;
                case PropKind.Sink: propColor = new Color(176, 190, 198, 255); break;
                case PropKind.Toilet: propColor = new Color(208, 214, 216, 255); break;
                case PropKind.Computer: propColor = new Color(52, 86, 112, 255); break;
                case PropKind.Generator: propColor = new Color(118, 126, 68, 255); break;
                case PropKind.FuelPump: propColor = new Color(176, 66, 58, 255); break;
                case PropKind.WaterCollector: propColor = new Color(70, 132, 178, 255); break;
                case PropKind.Trap: propColor = new Color(150, 146, 138, 255); break;
                default: propColor = new Color(126, 106, 82, 255); break;
            }
            if (t.Prop == PropKind.Trap)
            {
                Color spike = new Color(188, 188, 192, 255);
                for (int k = 0; k < 3; k++)
                {
                    float tx = sx + 5f + k * 9f;
                    ui.Line(tx, sy + ts - 6f, tx + 4f, sy + 8f, 2f, spike);
                    ui.Line(tx + 8f, sy + ts - 6f, tx + 4f, sy + 8f, 2f, spike);
                }
                return;
            }
            if (t.Prop == PropKind.WaterCollector)
            {
                ui.Rect(sx + 4f, sy + 10f, ts - 8f, ts - 14f, new Color(48, 86, 114, 255));
                ui.Rect(sx + 6f, sy + 12f, ts - 12f, Math.Max(2f, (ts - 18f) * 0.5f), new Color(84, 160, 212, 230));
                ui.Rect(sx + 2f, sy + 4f, ts - 4f, 6f, new Color(78, 156, 168, 255));
                return;
            }
            if (t.Prop == PropKind.Bed)
            {
                Image bed = GetImage("Sprites/bed.bmp");
                if (bed != null) { ui.Image(bed, sx + 2f, sy - 2f, ts - 4f, ts + 2f); return; }
            }
            if (t.Prop == PropKind.Crate)
            {
                Image crate = GetImage("Sprites/crate.bmp");
                if (crate != null) { ui.Image(crate, sx + 3f, sy + 1f, ts - 6f, ts - 2f); return; }
            }
            if (t.Prop == PropKind.Generator)
            {
                Image gen = GetImage("Sprites/generator.bmp");
                if (gen != null) { ui.Image(gen, sx + 2f, sy - 2f, ts - 4f, ts + 2f); return; }
            }
            ui.Rect(sx + 4f, sy + 6f, ts - 8f, ts - 10f, new Color(28, 24, 20, 140));
            ui.Rect(sx + 3f, sy + 4f, ts - 6f, ts - 10f, propColor);
            if (t.Prop == PropKind.Bed)
            {
                ui.Rect(sx + 5f, sy + 6f, ts - 10f, 8f, new Color(232, 226, 210, 255));
            }
            else if (t.Prop == PropKind.Crate || t.Prop == PropKind.Shelf || t.Prop == PropKind.Wardrobe || t.Prop == PropKind.Drawer)
            {
                ui.Line(sx + 5f, sy + 8f, sx + ts - 5f, sy + 8f, 1.5f, new Color(70, 48, 28, 180));
                ui.Line(sx + ts * 0.5f, sy + 8f, sx + ts * 0.5f, sy + ts - 8f, 1.5f, new Color(70, 48, 28, 160));
            }
            else if (t.Prop == PropKind.Stove)
            {
                ui.Rect(sx + 8f, sy + 10f, 6f, 6f, new Color(232, 92, 42, 220));
                ui.Rect(sx + 18f, sy + 10f, 6f, 6f, new Color(232, 92, 42, 220));
            }
            else if (t.Prop == PropKind.Computer)
            {
                ui.Rect(sx + 8f, sy + 8f, ts - 16f, 9f, new Color(84, 190, 214, 220));
            }
            else if (t.Prop == PropKind.Sink || t.Prop == PropKind.Toilet)
            {
                ui.Rect(sx + 8f, sy + 9f, ts - 16f, ts - 20f, new Color(128, 150, 164, 255));
            }
            if (t.ContainerId >= 0)
            {
                WorldContainer c = w.GetContainer(t.ContainerId);
                if (c != null && !c.Searched) ui.Rect(sx + ts - 10f, sy + 5f, 5f, 5f, new Color(255, 214, 102, 230));
            }
        }

        /// <summary>
        /// Draws the noise rings using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        private void DrawNoiseRings(UiBatch ui, WorldState w)
        {
            float ts = Ts;
            for (int i = 0; i < w.Noises.Count; i++)
            {
                NoiseStimulus noise = w.Noises[i];
                float progress = noise.Duration > 0f ? Math.Max(0f, Math.Min(1f, noise.Age / noise.Duration)) : 1f;
                float radius = Math.Max(4f, noise.Radius * ts * progress);
                float cx = noise.X - _cameraX, cy = noise.Y - _cameraY;
                if (cx < -radius - 40f || cx > DesignW + radius + 40f || cy < -radius - 40f || cy > DesignH + radius + 40f) continue;
                Color col = noise.Type == NoiseType.Gunshot || noise.Type == NoiseType.Explosion || noise.Type == NoiseType.Vehicle || noise.Type == NoiseType.Alarm ? new Color(255, 180, 90, 90) : new Color(190, 214, 236, 60);
                col = new Color((int)col.R, (int)col.G, (int)col.B, (int)(col.A * (1f - progress)));
                const int segments = 24;
                float prevX = cx + radius, prevY = cy;
                for (int s = 1; s <= segments; s++)
                {
                    float a = s / (float)segments * (float)(Math.PI * 2.0);
                    float nx = cx + (float)Math.Cos(a) * radius, ny = cy + (float)Math.Sin(a) * radius;
                    ui.Line(prevX, prevY, nx, ny, 1.5f, col);
                    prevX = nx; prevY = ny;
                }
            }
        }

        /// <summary>
        /// Draws the entity layer using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        private void DrawEntityLayer(UiBatch ui, WorldState w, CharacterState p)
        {
            _drawEntities.Clear();
            float margin = 96f;
            for (int i = 0; i < w.Corpses.Count; i++)
            {
                Corpse c = w.Corpses[i];
                if (!InView(c.X, c.Y, margin)) continue;
                _drawEntities.Add(new DrawEntity { SortY = c.Y, Kind = 0, Ref = c, Index = i });
            }
            for (int i = 0; i < w.GroundItems.Count; i++)
            {
                GroundItem g = w.GroundItems[i];
                if (!InView(g.X, g.Y, margin)) continue;
                _drawEntities.Add(new DrawEntity { SortY = g.Y, Kind = 1, Ref = g, Index = i });
            }
            for (int i = 0; i < w.Vehicles.Count; i++)
            {
                Vehicle v = w.Vehicles[i];
                if (!InView(v.X, v.Y, 180f)) continue;
                _drawEntities.Add(new DrawEntity { SortY = v.Y + 40f, Kind = 2, Ref = v, Index = i });
            }
            for (int i = 0; i < w.Survivors.Count; i++)
            {
                Survivor sv = w.Survivors[i];
                if (sv?.Character == null || sv.Character.IsDead) continue;
                if (!InView(sv.Character.X, sv.Character.Y, margin)) continue;
                _drawEntities.Add(new DrawEntity { SortY = sv.Character.Y, Kind = 3, Ref = sv, Index = i });
            }
            for (int i = 0; i < w.Zombies.Count; i++)
            {
                Zombie z = w.Zombies[i];
                if (z.IsDead || !InView(z.X, z.Y, margin)) continue;
                _drawEntities.Add(new DrawEntity { SortY = z.Y, Kind = 4, Ref = z, Index = i });
            }
            if (p != null && !p.IsDead && !p.IsInVehicle)
                _drawEntities.Add(new DrawEntity { SortY = p.Y, Kind = 5, Ref = p, Index = -1 });
            _drawEntities.Sort((a, b) => a.SortY.CompareTo(b.SortY));
            for (int i = 0; i < _drawEntities.Count; i++)
            {
                DrawEntity e = _drawEntities[i];
                switch (e.Kind)
                {
                    case 0: DrawCorpse(ui, (Corpse)e.Ref); break;
                    case 1: DrawGroundItem(ui, (GroundItem)e.Ref); break;
                    case 2: DrawVehicle(ui, (Vehicle)e.Ref); break;
                    case 3: DrawSurvivor(ui, (Survivor)e.Ref); break;
                    case 4: DrawZombie(ui, (Zombie)e.Ref); break;
                    case 5: DrawPlayer(ui, (CharacterState)e.Ref); break;
                }
            }
        }

        /// <summary>
        /// Ins the view using the specified wx
        /// </summary>
        /// <param name="wx">The wx</param>
        /// <param name="wy">The wy</param>
        /// <param name="margin">The margin</param>
        /// <returns>The bool</returns>
        private bool InView(float wx, float wy, float margin)
        {
            float sx = wx - _cameraX, sy = wy - _cameraY;
            return sx >= -margin && sx <= DesignW + margin && sy >= -margin && sy <= DesignH + margin;
        }

        /// <summary>
        /// Draws the corpse using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="c">The </param>
        private void DrawCorpse(UiBatch ui, Corpse c)
        {
            float x = c.X - _cameraX, y = c.Y - _cameraY;
            Image img = GetImage("Sprites/corpse.bmp");
            if (img != null) ui.Image(img, x - 20f, y - 14f, 40f, 28f);
            else { ui.Rect(x - 16f, y - 8f, 32f, 14f, new Color(98, 40, 40, 255)); }
            if (c.Fed) ui.Text("fed", x, y - 24f, new Color(190, 180, 170, 180), 0.5f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the ground item using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="g">The </param>
        private void DrawGroundItem(UiBatch ui, GroundItem g)
        {
            float x = g.X - _cameraX, y = g.Y - _cameraY;
            float pulse = 0.5f + 0.5f * (float)Math.Sin(_time * 5f + g.Id);
            ui.Rect(x - 11f, y - 3f, 22f, 6f, new Color(0, 0, 0, 90));
            Image bag = GetImage("Sprites/loot_bag.bmp");
            if (bag != null) ui.Image(bag, x - 11f, y - 14f - pulse * 2f, 22f, 22f);
            else ui.Rect(x - 7f, y - 9f - pulse * 2f, 14f, 14f, new Color(236, 198, 92, 255));
        }

        /// <summary>
        /// Draws the vehicle using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="v">The </param>
        private void DrawVehicle(UiBatch ui, Vehicle v)
        {
            float x = v.X - _cameraX, y = v.Y - _cameraY;
            float w = v.LengthTiles * Ts + 10f, h = v.WidthTiles * Ts + 8f;
            string suffix;
            switch (v.Type)
            {
                case VehicleType.Van: suffix = "van"; break;
                case VehicleType.Pickup: suffix = "pickup"; break;
                case VehicleType.Ambulance: suffix = "ambulance"; break;
                case VehicleType.PoliceCar: suffix = "police"; break;
                case VehicleType.Truck: suffix = "truck"; break;
                default: suffix = "car"; break;
            }
            Image img = GetImage("Sprites/vehicle_" + suffix + ".bmp");
            float rot = (float)(v.Heading * 180.0 / Math.PI);
            if (img != null) ui.Image(img, x - w * 0.5f, y - h * 0.5f, w, h, null, rot);
            else
            {
                Color body = v.Type == VehicleType.Ambulance ? new Color(226, 228, 230, 255) : v.Type == VehicleType.PoliceCar ? new Color(72, 102, 170, 255) : new Color(128, 98, 72, 255);
                ui.Rect(x - w * 0.5f, y - h * 0.5f, w, h, body);
            }
            if (v.EngineOn && TimeSystem.IsNight(_game.World))
            {
                float cos = (float)Math.Cos(v.Heading), sin = (float)Math.Sin(v.Heading);
                float fx = x + cos * w * 0.55f, fy = y + sin * w * 0.55f;
                ui.Rect(fx - 8f, fy - 3f, 16f, 6f, new Color(255, 238, 170, 90));
            }
            if (v.EngineOn) ui.Text(v.Occupied ? "DRIVING" : "IDLE", x, y - h * 0.5f - 14f, new Color(140, 220, 255, 220), 0.48f, UiTextAlign.Center);
        }

        /// <summary>
        /// Dirs the name using the specified fx
        /// </summary>
        /// <param name="fx">The fx</param>
        /// <param name="fy">The fy</param>
        /// <returns>The string</returns>
        private static string DirName(float fx, float fy)
        {
            if (Math.Abs(fx) > Math.Abs(fy)) return fx >= 0f ? "right" : "left";
            return fy >= 0f ? "down" : "up";
        }

        /// <summary>
        /// Draws the player using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="p">The </param>
        private void DrawPlayer(UiBatch ui, CharacterState p)
        {
            float x = p.X - _cameraX, y = p.Y - _cameraY;
            string dir = DirName(p.FacingX, p.FacingY);
            int frame = ((int)(_time * (p.IsSprinting ? 10f : 6f)) & 1);
            ui.Rect(x - 13f, y + 12f, 26f, 7f, new Color(0, 0, 0, 85));
            Image img = GetImage("Sprites/player_" + dir + "_" + frame + ".bmp");
            if (img != null) ui.Image(img, x - 19f, y - 42f, 38f, 46f);
            else { ui.Rect(x - 10f, y - 22f, 20f, 30f, new Color(72, 126, 188, 255)); ui.Rect(x - 8f, y - 32f, 16f, 14f, new Color(226, 190, 158, 255)); }
            if (p.IsSneaking) ui.Text("sneak", x, y - 48f, new Color(170, 200, 220, 210), 0.45f, UiTextAlign.Center);
            else if (p.Survival.IsSleeping) ui.Text("Zzz", x, y - 48f, new Color(190, 210, 255, 230), 0.55f, UiTextAlign.Center);
            else if (p.IsSprinting) ui.Text("sprint", x, y - 48f, new Color(255, 224, 150, 210), 0.45f, UiTextAlign.Center);
            if (p.FlashlightOn) ui.Rect(x - 4f, y - 16f, 8f, 6f, new Color(255, 246, 190, 230));
        }

        /// <summary>
        /// Draws the survivor using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="sv">The sv</param>
        private void DrawSurvivor(UiBatch ui, Survivor sv)
        {
            CharacterState c = sv.Character;
            float x = c.X - _cameraX, y = c.Y - _cameraY;
            string dir = DirName(c.FacingX, c.FacingY);
            int frame = ((int)(_time * 5f + sv.Id) & 1);
            ui.Rect(x - 13f, y + 12f, 26f, 7f, new Color(0, 0, 0, 80));
            Image img = GetImage("Sprites/survivor_" + dir + "_" + frame + ".bmp");
            if (img != null) ui.Image(img, x - 18f, y - 40f, 36f, 44f, sv.Hostile ? new Color(255, 180, 180, 255) : (Color?)null);
            else { ui.Rect(x - 10f, y - 22f, 20f, 30f, sv.Hostile ? new Color(168, 62, 62, 255) : new Color(154, 122, 78, 255)); ui.Rect(x - 8f, y - 32f, 16f, 14f, new Color(226, 190, 158, 255)); }
            bool known = sv.MetPlayer || sv.GroupId == 1 || sv.Hostile || GridNavigation.DistanceTiles(c.X, c.Y, _game.World.Player.X, _game.World.Player.Y) < 9f * Ts;
            if (known)
            {
                string label = (sv.Hostile ? "HOSTILE " : "") + c.Name;
                ui.Text(label, x, y - 48f, sv.Hostile ? new Color(255, 120, 120, 255) : sv.GroupId == 1 ? new Color(140, 220, 255, 255) : new Color(240, 224, 180, 255), 0.52f, UiTextAlign.Center);
                if (sv.MetPlayer && !sv.Hostile && sv.GroupId != 1)
                {
                    ui.Rect(x - 16f, y - 4f, 32f, 3f, new Color(10, 12, 16, 200));
                    ui.Rect(x - 16f, y - 4f, 32f * Math.Max(0f, Math.Min(1f, sv.Trust / 100f)), 3f, new Color(126, 228, 156, 255));
                }
                if (!string.IsNullOrEmpty(sv.Goal) && sv.MetPlayer) ui.Text(sv.Task.ToString(), x, y + 24f, new Color(190, 200, 214, 190), 0.42f, UiTextAlign.Center);
            }
            float hp = HealthSystem.OverallHealthPercent(c);
            if (hp < 98f)
            {
                ui.Rect(x - 16f, y - 42f, 32f, 3f, new Color(10, 12, 16, 200));
                ui.Rect(x - 16f, y - 42f, 32f * Math.Max(0f, Math.Min(1f, hp / 100f)), 3f, new Color(220, 72, 72, 255));
            }
        }

        /// <summary>
        /// Zombies the sprite key using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The string</returns>
        private static string ZombieSpriteKey(ZombieType type)
        {
            switch (type)
            {
                case ZombieType.Runner: return "runner";
                case ZombieType.Brute: return "brute";
                case ZombieType.Crawler: return "crawler";
                case ZombieType.RecentlyInfected: return "fresh";
                case ZombieType.Deteriorated: return "old";
                default: return "standard";
            }
        }

        /// <summary>
        /// Draws the zombie using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="z">The </param>
        private void DrawZombie(UiBatch ui, Zombie z)
        {
            float x = z.X - _cameraX, y = z.Y - _cameraY;
            string dir = DirName(z.FacingX, z.FacingY);
            int frame = ((int)((z.AnimTime + _time * 4f) * (z.IsCrawling ? 2f : 4f)) & 1);
            float bob = (float)Math.Sin(z.AnimTime * 6f + z.Id) * 1.5f;
            ui.Rect(x - 13f, y + 11f, 26f, 7f, new Color(0, 0, 0, 85));
            Image img = GetImage("Sprites/zombie_" + ZombieSpriteKey(z.Type) + "_" + dir + "_" + frame + ".bmp");
            float size = z.Type == ZombieType.Brute ? 44f : z.IsCrawling ? 28f : 36f;
            if (img != null) ui.Image(img, x - size * 0.5f, y - size * 1.1f + bob, size, size * 1.15f);
            else
            {
                Color skin = z.Type == ZombieType.Brute ? new Color(96, 132, 82, 255) : z.Type == ZombieType.Runner ? new Color(150, 122, 88, 255) : new Color(112, 132, 102, 255);
                ui.Rect(x - 10f, y - 20f + bob, 20f, 28f, skin);
                ui.Rect(x - 7f, y - 29f + bob, 14f, 12f, new Color(168, 178, 146, 255));
            }
            if (z.Type == ZombieType.Brute || z.Type == ZombieType.Runner)
            {
                Color mark = z.Type == ZombieType.Runner ? new Color(255, 116, 92, 220) : new Color(190, 120, 255, 220);
                ui.Rect(x + 10f, y - 32f, 5f, 5f, mark);
            }
            float maxHp = Math.Max(1f, z.MaxHealth);
            if (z.Health < maxHp - 0.5f)
            {
                float frac = Math.Max(0f, Math.Min(1f, z.Health / maxHp));
                ui.Rect(x - 17f, y - 40f, 34f, 4f, new Color(10, 12, 16, 210));
                ui.Rect(x - 17f, y - 40f, 34f * frac, 4f, frac > 0.5f ? new Color(226, 76, 76, 255) : frac > 0.25f ? new Color(255, 156, 66, 255) : new Color(255, 220, 120, 255));
            }
            if (z.State == ZombieState.Chase || z.State == ZombieState.Attack || z.State == ZombieState.Alert) ui.Text("!", x, y - 50f, new Color(255, 92, 92, 255), 0.7f, UiTextAlign.Center);
            else if (z.State == ZombieState.Investigate || z.State == ZombieState.Search) ui.Text("?", x, y - 50f, new Color(255, 206, 92, 255), 0.68f, UiTextAlign.Center);
            else if (z.State == ZombieState.Stagger || z.State == ZombieState.Fallen) ui.Text("...", x, y - 50f, new Color(190, 196, 208, 230), 0.6f, UiTextAlign.Center);
            if (z.ArmsCrippled || z.HeadHp < 10f) ui.Text(z.LegsCrippled ? "crawl" : "hurt", x, y + 22f, new Color(255, 180, 150, 210), 0.44f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the weather overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        private void DrawWeatherOverlay(UiBatch ui, WorldState w)
        {
            WeatherState weather = w.Weather;
            if (weather == null) return;
            float precip = weather.Precipitation;
            float fog = weather.FogDensity;
            if (WeatherSystem.IsPrecipitating(w))
            {
                bool snow = weather.Current == WeatherKind.Snow || weather.SnowCover > 0.25f && weather.TemperatureC < 1.5f;
                int count = Math.Min(180, (int)(precip * 140f) + 18);
                for (int i = 0; i < count; i++)
                {
                    float seed = i * 37.17f + 11.3f;
                    float x, y;
                    if (snow)
                    {
                        x = (seed * 53f + (float)Math.Sin(_time * 0.9f + i) * 24f + _time * 18f) % DesignW;
                        y = (seed * 91f + _time * (34f + i % 5 * 9f)) % DesignH;
                        ui.Rect(x, y, 3f, 3f, new Color(232, 240, 250, 150));
                    }
                    else
                    {
                        float fall = 520f + (i % 5) * 60f;
                        x = (seed * 61f - _time * 90f) % (DesignW + 80f);
                        if (x < -40f) x += DesignW + 80f;
                        y = (seed * 89f + _time * fall) % DesignH;
                        float len = weather.Current == WeatherKind.Storm ? 20f : 13f;
                        ui.Line(x, y, x - len * 0.42f, y + len, weather.Current == WeatherKind.Storm ? 1.6f : 1.1f, new Color(164, 198, 232, 95));
                    }
                }
            }
            if (fog > 0.08f) ui.Rect(0f, 0f, DesignW, DesignH, new Color(154, 166, 176, (int)(Math.Min(1f, fog) * 82f)));
            if (weather.Current == WeatherKind.Heatwave) ui.Rect(0f, 0f, DesignW, DesignH, new Color(255, 132, 42, 18));
            if (weather.Current == WeatherKind.ColdSnap) ui.Rect(0f, 0f, DesignW, DesignH, new Color(146, 196, 255, 22));
            // Emergency lights from active alarms/fires reveal nearby danger.
            for (int i = 0; i < w.Events.Count; i++)
            {
                WorldEvent ev = w.Events[i];
                if (!ev.Active) continue;
                float ex = ev.X - _cameraX, ey = ev.Y - _cameraY;
                if (ex < -160f || ex > DesignW + 160f || ey < -160f || ey > DesignH + 160f) continue;
                Color evc = ev.Kind == EventKind.Fire ? new Color(255, 120, 40, 90) : ev.Kind == EventKind.ContaminatedZone ? new Color(150, 220, 70, 90) : new Color(255, 80, 80, 80);
                float pulse = 0.65f + 0.35f * (float)Math.Sin(_time * 5f);
                float r = Math.Max(24f, ev.RadiusTiles * Ts * pulse);
                ui.Outline(ex - r, ey - r, r * 2f, r * 2f, 2f, evc);
            }
        }

        /// <summary>
        /// Ises the chunk explored using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        /// <returns>The bool</returns>
        private static bool IsChunkExplored(WorldState w, int tx, int ty)
        {
            if (w == null || w.ChunkExplored == null) return true;
            int cx = tx / ProjectZConstants.ChunkSize, cy = ty / ProjectZConstants.ChunkSize;
            if (cx < 0 || cy < 0 || cx >= ProjectZConstants.BlocksPerSide || cy >= ProjectZConstants.BlocksPerSide) return false;
            return w.ChunkExplored[cy * ProjectZConstants.BlocksPerSide + cx];
        }

        /// <summary>
        /// Draws the map content using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="size">The size</param>
        /// <param name="samples">The samples</param>
        /// <param name="showBuildings">The show buildings</param>
        private void DrawMapContent(UiBatch ui, WorldState w, float x, float y, float size, int samples, bool showBuildings)
        {
            float cell = size / samples;
            ui.Rect(x - 2f, y - 2f, size + 4f, size + 4f, new Color(8, 11, 16, 255));
            for (int sy = 0; sy < samples; sy++)
            {
                for (int sx = 0; sx < samples; sx++)
                {
                    int tx = sx * w.Width / samples;
                    int ty = sy * w.Height / samples;
                    if (!IsChunkExplored(w, tx, ty))
                    {
                        ui.Rect(x + sx * cell, y + sy * cell, cell + 0.8f, cell + 0.8f, new Color(13, 17, 22, 255));
                        continue;
                    }
                    Color c = MapTileColor(w, tx, ty);
                    ui.Rect(x + sx * cell, y + sy * cell, cell + 0.8f, cell + 0.8f, c);
                }
            }
            if (showBuildings)
            {
                for (int i = 0; i < w.Buildings.Count; i++)
                {
                    Building b = w.Buildings[i];
                    if (!b.Discovered) continue;
                    float bx = x + b.X / (float)w.Width * size, by = y + b.Y / (float)w.Height * size;
                    float bw = Math.Max(4f, b.W / (float)w.Width * size), bh = Math.Max(4f, b.H / (float)w.Height * size);
                    ui.Outline(bx, by, bw, bh, 1.5f, b.Visited ? new Color(255, 220, 132, 255) : new Color(200, 216, 236, 230));
                    if (b.AlarmActive) ui.Rect(bx + bw * 0.5f - 2f, by - 4f, 4f, 4f, new Color(255, 80, 80, 255));
                }
                for (int i = 0; i < w.Vehicles.Count; i++)
                {
                    Vehicle v = w.Vehicles[i];
                    int vtx = (int)(v.X / Ts), vty = (int)(v.Y / Ts);
                    if (!IsChunkExplored(w, vtx, vty)) continue;
                    float vx = x + v.X / (w.Width * Ts) * size, vy = y + v.Y / (w.Height * Ts) * size;
                    ui.Rect(vx - 2f, vy - 2f, 4f, 4f, new Color(110, 220, 255, 255));
                }
                for (int i = 0; i < w.Survivors.Count; i++)
                {
                    Survivor sv = w.Survivors[i];
                    if (sv?.Character == null || sv.Character.IsDead || (!sv.MetPlayer && !sv.Hostile)) continue;
                    int stx = (int)(sv.Character.X / Ts), sty = (int)(sv.Character.Y / Ts);
                    if (!IsChunkExplored(w, stx, sty)) continue;
                    float vx = x + sv.Character.X / (w.Width * Ts) * size, vy = y + sv.Character.Y / (w.Height * Ts) * size;
                    ui.Rect(vx - 2.5f, vy - 2.5f, 5f, 5f, sv.Hostile ? new Color(255, 92, 92, 255) : new Color(255, 226, 120, 255));
                }
            }
            for (int i = 0; i < w.Zombies.Count; i++)
            {
                Zombie z = w.Zombies[i];
                if (z.IsDead) continue;
                int ztx = (int)(z.X / Ts), zty = (int)(z.Y / Ts);
                if (!IsChunkExplored(w, ztx, zty)) continue;
                if (showBuildings && z.State != ZombieState.Chase && z.State != ZombieState.Attack) continue;
                float vx = x + z.X / (w.Width * Ts) * size, vy = y + z.Y / (w.Height * Ts) * size;
                ui.Rect(vx - 1.5f, vy - 1.5f, 3f, 3f, new Color(226, 92, 92, 255));
            }
            if (w.Player != null)
            {
                float px = x + w.Player.X / (w.Width * Ts) * size, py = y + w.Player.Y / (w.Height * Ts) * size;
                float pulse = 0.7f + 0.3f * (float)Math.Sin(_time * 6f);
                ui.Rect(px - 4f, py - 4f, 8f, 8f, new Color(126, 228, 156, 255));
                ui.Outline(px - 7f * pulse, py - 7f * pulse, 14f * pulse, 14f * pulse, 1.5f, new Color(255, 246, 190, 220));
            }
        }
    }
}
