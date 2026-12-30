// --------------------------------------------------------------------------
//  File:FarmDirector.World.cs
//  Alis: FARMING SIMULATOR - world map rendering, HUD, contextual view panels and management sub-screens
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.FarmingSimulator
{
    /// <summary>
    /// The farm director class
    /// </summary>
    public sealed partial class FarmDirector
    {
        /// <summary>
        /// The canvas top
        /// </summary>
        private const float CanvasTop = 64f;

        /// <summary>
        /// Implements the asset id using the specified def id
        /// </summary>
        /// <param name="defId">The def id</param>
        /// <returns>The string</returns>
        private static string ImplementAssetId(string defId)
        {
            switch (defId)
            {
                case "forage_harvester": return "forage";
                case "front_loader": return "loader";
                case "residue_rake": return "shredder";
                default: return defId;
            }
        }

        /// <summary>
        /// Buildings the asset id using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The string</returns>
        private static string BuildingAssetId(BuildingType type)
        {
            if (type == BuildingType.ColdRoom) return "warehouse";
            return BuildingCatalog.Get(type).Id;
        }

        /// <summary>
        /// Worlds the to screen x using the specified wx
        /// </summary>
        /// <param name="wx">The wx</param>
        /// <returns>The float</returns>
        private float WorldToScreenX(float wx) => (wx - _cameraX) * _cameraZoom;
        /// <summary>
        /// Worlds the to screen y using the specified wy
        /// </summary>
        /// <param name="wy">The wy</param>
        /// <returns>The float</returns>
        private float WorldToScreenY(float wy) => CanvasTop + (wy - _cameraY) * _cameraZoom;

        /// <summary>
        /// Parcels the color using the specified owner
        /// </summary>
        /// <param name="owner">The owner</param>
        /// <returns>The color</returns>
        private static Color ParcelColor(PlotOwner owner)
        {
            switch (owner)
            {
                case PlotOwner.Player: return new Color(132, 228, 132, 255);
                case PlotOwner.Leased: return new Color(132, 204, 255, 255);
                case PlotOwner.Locked: return new Color(214, 132, 132, 255);
                default: return new Color(244, 214, 120, 255);
            }
        }

        /// <summary>
        /// Stages the color using the specified stage
        /// </summary>
        /// <param name="stage">The stage</param>
        /// <returns>The color</returns>
        private static Color StageColor(CropStage stage)
        {
            switch (stage)
            {
                case CropStage.ReadyHarvest: case CropStage.Mature: return new Color(255, 214, 104, 255);
                case CropStage.Harvested: return new Color(198, 168, 118, 255);
                case CropStage.Seeded: case CropStage.Germinating: return new Color(146, 202, 132, 255);
                case CropStage.Plowed: return new Color(186, 142, 98, 255);
                case CropStage.Cultivated: return new Color(154, 130, 96, 255);
                default: return new Color(224, 198, 130, 255);
            }
        }

        /// <summary>
        /// Stages the name using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The string</returns>
        private static string StageName(Parcel p)
        {
            if (p == null) return "None";
            if (CropSystem.IsGrowing(p))
            {
                CropDef crop = CropCatalog.Get(p.CropId);
                return (crop != null ? crop.Name : p.CropId) + " - " + p.Stage + " (" + Math.Round(CropSystem.GrowthFraction(p) * 100) + "%)";
            }
            if (p.Stage == CropStage.Harvested) return "Stubble - residue removal needed";
            return p.Stage.ToString();
        }

        /// <summary>
        /// Crops the sprite index using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The int</returns>
        private static int CropSpriteIndex(Parcel p)
        {
            float frac = CropSystem.GrowthFraction(p);
            if (frac < 0.2f) return 0;
            if (frac < 0.4f) return 1;
            if (frac < 0.6f) return 2;
            if (frac < 0.8f) return 3;
            return 4;
        }

        // ------------------------------------------------------------------
        //  Gameplay screen: world + HUD
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the gameplay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGameplay(UiBatch ui)
        {
            FarmWorld w = _game.World;
            if (w == null) { DrawBackground(ui, "Backgrounds/bg_menu.bmp", 150); DrawHeader(ui, "FARMING SIMULATOR", "No farm loaded."); if (Button(ui, 48f, 92f, 180f, 40f, "MAIN MENU", true, true, 0.6f)) GoToScreen(FarmScreen.MainMenu); return; }
            DrawWorldMap(ui);
            DrawTopHud(ui);
            if (_screen == FarmScreen.BuildMode) DrawBuildPanel(ui);
            else DrawContextPanel(ui);
            if (_config.Settings.ShowHud) DrawViewToolbar(ui);
            if (w.Paused && (w.Mode == FarmMode.Challenge && (w.ChallengeWon || w.ChallengeFailed))) DrawResultOverlay(ui);
            else if (w.Paused) DrawPauseOverlay(ui);
            if (_worldClickPending && _leftPressed && _mouseValid && _screen != FarmScreen.BuildMode && !w.Paused)
            {
                // Ignore clicks that landed on the left contextual panel.
                if (!(Hover(8f, 72f, 302f, 360f) && _screen == FarmScreen.Game))
                {
                    _leftPressed = false; HandleWorldClick(_worldClickX, _worldClickY);
                }
            }
            else if (_worldClickPending && _leftPressed && _screen == FarmScreen.BuildMode && !w.Paused)
            {
                _leftPressed = false; HandleWorldClick(_worldClickX, _worldClickY);
            }
        }

        /// <summary>
        /// Draws the world map using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWorldMap(UiBatch ui)
        {
            FarmWorld w = _game.World;
            ui.Rect(0f, CanvasTop, DesignW, DesignH - CanvasTop, new Color(46, 68, 42, 255));
            float zoom = _cameraZoom;
            float viewLeft = _cameraX, viewTop = _cameraY, viewRight = _cameraX + DesignW / zoom, viewBottom = _cameraY + (DesignH - CanvasTop) / zoom;
            int x0 = Math.Max(0, (int)Math.Floor(viewLeft)), x1 = Math.Min(w.Width - 1, (int)Math.Ceiling(viewRight));
            int y0 = Math.Max(0, (int)Math.Floor(viewTop)), y1 = Math.Min(w.Height - 1, (int)Math.Ceiling(viewBottom));
            Image grass = GetImage("Tiles/grass.bmp"), water = GetImage("Tiles/water.bmp"), road = GetImage("Tiles/road.bmp"), forest = GetImage("Tiles/forest.bmp"), hill = GetImage("Tiles/hill.bmp"), soil = GetImage("Tiles/soil.bmp"), plowed = GetImage("Tiles/plowed.bmp"), concrete = GetImage("Tiles/concrete.bmp");
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    int idx = y * w.Width + x;
                    bool isWater = w.WaterTiles != null && idx < w.WaterTiles.Length && w.WaterTiles[idx];
                    bool isRoad = w.RoadTiles != null && idx < w.RoadTiles.Length && w.RoadTiles[idx];
                    bool isForest = w.ForestTiles != null && idx < w.ForestTiles.Length && w.ForestTiles[idx];
                    bool isHill = w.HillTiles != null && idx < w.HillTiles.Length && w.HillTiles[idx];
                    Image img = grass;
                    if (isWater) img = water; else if (isRoad) img = road; else if (isForest) img = forest; else if (isHill) img = hill;
                    if (!isWater && !isRoad && !isForest && !isHill)
                    {
                        Parcel pp = ParcelAtTile(w, x, y);
                        if (pp != null)
                        {
                            if (pp.Stage == CropStage.Plowed) img = plowed;
                            else if (pp.Stage == CropStage.Cultivated || pp.Stage == CropStage.Harvested || CropSystem.IsGrowing(pp)) img = soil;
                        }
                        foreach (BuildingInstance b in w.Buildings)
                            if (Math.Abs(x - b.X) < 1.9f && Math.Abs(y - b.Y) < 1.9f && b.Completed) { img = concrete; break; }
                    }
                    float sx = WorldToScreenX(x), sy = WorldToScreenY(y);
                    if (img != null) ui.Image(img, sx, sy, zoom + 0.6f, zoom + 0.6f);
                    else ui.Rect(sx, sy, zoom + 0.6f, zoom + 0.6f, isWater ? new Color(62, 118, 164, 255) : new Color(92, 130, 72, 255));
                }
            }

            // Parcel ownership and crop overlays.
            foreach (Parcel p in w.Parcels)
            {
                float px = WorldToScreenX(p.X), py = WorldToScreenY(p.Y), pw = p.Width * zoom, ph = p.Height * zoom;
                if (px + pw < 0 || py + ph < CanvasTop || px > DesignW || py > DesignH) continue;
                Color oc = ParcelColor(p.Owner);
                bool owned = CropSystem.IsOwned(p);
                if (owned) ui.Rect(px + 2f, py + 2f, pw - 4f, ph - 4f, new Color(oc.R * oc.R / 255, oc.G * oc.G / 255, oc.B * oc.B / 255, 28));
                else ui.Rect(px + 2f, py + 2f, pw - 4f, ph - 4f, new Color(20, 24, 18, 54));
                ui.Outline(px, py, pw, ph, p.Id == w.SelectedParcelId ? 3f : 1.5f, p.Id == w.SelectedParcelId ? ClAccent : A(oc, 170));
                if (owned && CropSystem.IsGrowing(p))
                {
                    CropDef crop = CropCatalog.Get(p.CropId);
                    if (crop != null)
                    {
                        Image sprite = GetImage("Crops/" + crop.Id + "_" + CropSpriteIndex(p) + ".bmp");
                        float sw = zoom * 2.1f, sh = zoom * 2.1f;
                        for (int gy = 0; gy < (p.Height >= 9 ? 3 : 2); gy++)
                            for (int gx = 0; gx < (p.Width >= 11 ? 3 : 2); gx++)
                            {
                                float cxp = px + (gx + 0.5f) * pw / (p.Width >= 11 ? 3f : 2f) - sw * 0.5f;
                                float cyp = py + (gy + 0.5f) * ph / (p.Height >= 9 ? 3f : 2f) - sh * 0.5f;
                                if (sprite != null) ui.Image(sprite, cxp, cyp, sw, sh);
                            }
                        if (p.ReadyToHarvest) ui.Outline(px + 3f, py + 3f, pw - 6f, ph - 6f, 2.5f, new Color(255, 224, 110, 230));
                    }
                }
                else if (p.Stage == CropStage.Harvested)
                {
                    // Stubble marks
                    Image stub = GetImage("Props/spark.bmp");
                    if (stub != null) ui.Image(stub, px + pw * 0.5f - 8f, py + ph * 0.5f - 8f, 16f, 16f, new Color(230, 200, 130, 140));
                }
                if (zoom > 21f)
                {
                    ui.Rect(px + 3f, py + 3f, Math.Min(pw - 6f, BitmapFont.MeasureWidth(p.Name, 0.42f) + 12f), 18f, new Color(10, 16, 10, 190));
                    Label(ui, p.Name, px + 8f, py + 5f, owned ? ClText : A(oc, 230), 0.42f);
                    if (owned && CropSystem.IsGrowing(p))
                    {
                        DrawBar(ui, px + 4f, py + ph - 10f, pw - 8f, 6f, CropSystem.GrowthFraction(p), p.ReadyToHarvest ? ClAccent : ClAccentSoft);
                    }
                    else if (!owned)
                    {
                        Label(ui, p.Owner == PlotOwner.Locked ? "LOCKED" : "FOR SALE " + Money(p.PurchasePrice), px + pw * 0.5f, py + ph * 0.5f - 6f, A(oc, 240), 0.42f, UiTextAlign.Center);
                    }
                }
            }

            // Buildings.
            foreach (BuildingInstance b in w.Buildings)
            {
                float bx = WorldToScreenX(b.X - 1.1f), by = WorldToScreenY(b.Y - 1.1f), size = zoom * 2.35f;
                if (bx + size < 0 || by + size < CanvasTop || bx > DesignW || by > DesignH) continue;
                Image img = GetImage("Buildings/" + BuildingAssetId(b.Type) + ".bmp");
                if (img != null) ui.Image(img, bx, by, size, size, b.Completed ? (Color?)null : new Color(140, 150, 140, 170));
                else ui.Rect(bx, by, size, size, new Color(130, 118, 96, 255));
                if (!b.Completed)
                {
                    BuildingDef bd = BuildingCatalog.Get(b.Type);
                    float frac = bd.BuildHours > 0 ? 1f - b.BuildProgressHours / bd.BuildHours : 1f;
                    DrawBar(ui, bx, by + size + 2f, size, 5f, frac, ClWarn);
                }
                RecipeDef active = RecipeCatalog.Get(b.ActiveRecipeId);
                if (b.Completed && active != null) DrawBar(ui, bx, by + size + 2f, size, 5f, ProductionSystem.ProductionProgress(w, b), ClAccentSoft);
                if (b.Id == w.SelectedBuildingId) ui.Outline(bx - 2f, by - 2f, size + 4f, size + 4f, 2f, ClAccent);
                if (zoom > 18f && (b.Completed || b.Id == w.SelectedBuildingId))
                {
                    float lw = BitmapFont.MeasureWidth(b.Name, 0.38f) + 10f;
                    ui.Rect(bx + size * 0.5f - lw * 0.5f, by - 16f, lw, 15f, new Color(10, 16, 10, 185));
                    Label(ui, b.Name, bx + size * 0.5f, by - 15f, ClMuted, 0.38f, UiTextAlign.Center);
                }
            }

            // Implements and vehicles.
            foreach (ImplementInstance im in w.Implements)
            {
                if (im.AttachedVehicleId >= 0) continue;
                float ix = WorldToScreenX(im.X - 0.7f), iy = WorldToScreenY(im.Y - 0.7f), isz = zoom * 1.45f;
                Image img = GetImage("Implements/" + ImplementAssetId(im.DefId) + ".bmp");
                if (img != null) ui.Image(img, ix, iy, isz, isz);
            }
            foreach (VehicleInstance v in w.Vehicles)
            {
                ImplementInstance attached = VehicleSystem.Attached(w, v);
                if (attached != null)
                {
                    float ix = WorldToScreenX(attached.X - 0.8f), iy = WorldToScreenY(attached.Y - 0.8f), isz = zoom * 1.6f;
                    Image iimg = GetImage("Implements/" + ImplementAssetId(attached.DefId) + ".bmp");
                    if (iimg != null) ui.Image(iimg, ix, iy, isz, isz);
                }
                float vx = WorldToScreenX(v.X - 1.05f), vy = WorldToScreenY(v.Y - 1.05f), vs = zoom * 2.1f;
                if (vx + vs < 0 || vy + vs < CanvasTop || vx > DesignW || vy > DesignH) continue;
                Image img = GetImage("Vehicles/" + v.DefId + ".bmp");
                if (img != null) ui.Image(img, vx, vy, vs, vs);
                else ui.Rect(vx, vy, vs, vs, new Color(196, 132, 72, 255));
                if (v.Id == w.SelectedVehicleId)
                {
                    ui.Outline(vx - 3f, vy - 3f, vs + 6f, vs + 6f, 2.5f, ClAccent);
                    DrawBar(ui, vx, vy + vs + 2f, vs, 4f, v.Fuel / Math.Max(1f, v.FuelCapacity), v.Fuel > v.FuelCapacity * 0.2f ? ClAccentSoft : ClBad);
                }
            }

            // Animals.
            foreach (Animal a in w.Animals)
            {
                AnimalDef ad = AnimalCatalog.Get(a.Species);
                (float ax, float ay) = AnimalPosition(w, a);
                float sx = WorldToScreenX(ax - 0.5f), sy = WorldToScreenY(ay - 0.5f), sz = zoom * 1.15f;
                if (sx + sz < 0 || sy + sz < CanvasTop || sx > DesignW || sy > DesignH) continue;
                int frame = (int)(_time * 1.7f + a.Id) % 2;
                Image img = GetImage("Animals/" + ad.Id + "_" + frame + ".bmp");
                if (img != null) ui.Image(img, sx, sy, sz, sz);
                if (a.Id == w.SelectedAnimalId) ui.Outline(sx - 2f, sy - 2f, sz + 4f, sz + 4f, 2f, ClAccent);
            }

            // Build cursor preview.
            if (_screen == FarmScreen.BuildMode)
            {
                BuildingDef def = BuildingCatalog.Get((BuildingType)_ui.BuildIndex);
                bool valid = BuildingSystem.ValidatePlacement(w, def.Type, _buildCursorX, _buildCursorY, out _);
                float bx = WorldToScreenX(_buildCursorX - 1.1f), by = WorldToScreenY(_buildCursorY - 1.1f), size = zoom * 2.35f;
                Image img = GetImage("Buildings/" + BuildingAssetId(def.Type) + ".bmp");
                if (img != null) ui.Image(img, bx, by, size, size, valid ? (Color?)null : new Color(255, 140, 140, 190));
                ui.Outline(bx - 2f, by - 2f, size + 4f, size + 4f, 2f, valid ? ClGood : ClBad);
                Label(ui, valid ? "VALID SITE" : "BLOCKED", bx + size * 0.5f, by - 16f, valid ? ClGood : ClBad, 0.42f, UiTextAlign.Center);
            }

            // Weather tint.
            if (w.Weather.Current == WeatherKind.Rain || w.Weather.Current == WeatherKind.Storm) ui.Rect(0f, CanvasTop, DesignW, DesignH - CanvasTop, new Color(24, 44, 72, 40));
            else if (w.Weather.Current == WeatherKind.Fog) ui.Rect(0f, CanvasTop, DesignW, DesignH - CanvasTop, new Color(196, 206, 214, 38));
            else if (w.Weather.Current == WeatherKind.Drought) ui.Rect(0f, CanvasTop, DesignW, DesignH - CanvasTop, new Color(140, 104, 40, 26));
            else if (w.Weather.Current == WeatherKind.Frost || w.Weather.Current == WeatherKind.Snow) ui.Rect(0f, CanvasTop, DesignW, DesignH - CanvasTop, new Color(188, 216, 244, 30));

            // Capture world click candidates; normal UI consumes clicks before DrawGameplay finishes.
            if (_leftPressed && _mouseValid && _mouseY > CanvasTop + 2f && _mouseY < DesignH - 46f)
            {
                _worldClickPending = true; _worldClickX = _mouseX; _worldClickY = _mouseY;
            }
            else _worldClickPending = false;
        }

        /// <summary>
        /// Parcels the at tile using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="tx">The tx</param>
        /// <param name="ty">The ty</param>
        /// <returns>The parcel</returns>
        private Parcel ParcelAtTile(FarmWorld w, int tx, int ty)
        {
            foreach (Parcel p in w.Parcels)
                if (tx >= p.X && tx < p.X + p.Width && ty >= p.Y && ty < p.Y + p.Height) return p;
            return null;
        }

        /// <summary>
        /// Draws the top hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawTopHud(UiBatch ui)
        {
            FarmWorld w = _game.World;
            ui.Rect(0f, 0f, DesignW, CanvasTop, new Color(10, 16, 10, 238));
            ui.Rect(0f, CanvasTop - 2f, DesignW, 2f, ClBorder);
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 8f, 2f, 58f, 58f);
            Label(ui, w.FarmName, 72f, 6f, ClAccent, 0.66f);
            string mode = w.Mode == FarmMode.Challenge && ChallengeCatalog.All.Any(c => c.Id == w.Options.ChallengeId) ? ChallengeCatalog.All.First(c => c.Id == w.Options.ChallengeId).Name : w.Mode.ToString();
            Label(ui, mode + "  -  Farm level " + w.FarmLevel + "  -  " + w.Time.FormatClock(), 74f, 34f, ClMuted, 0.46f);
            Label(ui, Money(w.Money), 260f, 8f, w.Money >= 0 ? ClGood : ClBad, 0.84f);
            Label(ui, "Net " + Money(w.NetWorth()), 262f, 38f, ClMuted, 0.46f);
            Label(ui, "Year " + w.Time.Year + "  -  " + TimeWeatherSystem.SeasonNames[(int)w.Time.Season] + "  -  Day " + w.Time.Day, 438f, 8f, ClText, 0.54f);
            Label(ui, "Weather: " + TimeWeatherSystem.WeatherNames[(int)w.Weather.Current] + "  " + Math.Round(w.Weather.TemperatureC) + " C  Wind " + Math.Round(w.Weather.Wind) + " km/h", 438f, 34f, new Color(166, 214, 250, 255), 0.44f);
            Label(ui, "Rep " + Math.Round(w.Reputation) + "  Organic " + Math.Round(w.OrganicScore * 100) + "%  Water " + w.WaterReserve.ToString("0") + " L  Fuel " + w.FuelReserve.ToString("0") + " L", 876f, 8f, ClMuted, 0.44f);
            Label(ui, TimeWeatherSystem.ForecastText(w), 876f, 34f, ClMuted, 0.42f);
            if (Button(ui, 1212f, 14f, 58f, 36f, "II", false, true, 0.6f)) _game.Pause();
        }

        /// <summary>
        /// Draws the view toolbar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawViewToolbar(UiBatch ui)
        {
            FarmWorld w = _game.World;
            ui.Rect(0f, DesignH - 46f, DesignW, 46f, new Color(10, 16, 10, 236));
            ui.Rect(0f, DesignH - 47f, DesignW, 1f, ClBorder);
            FarmViewMode[] modes = { FarmViewMode.FarmView, FarmViewMode.FieldView, FarmViewMode.VehicleView, FarmViewMode.AnimalView, FarmViewMode.ManagementView };
            string[] names = { "FARM", "FIELD", "VEHICLE", "ANIMAL", "MANAGE" };
            for (int i = 0; i < modes.Length; i++)
                if (Button(ui, 8f + i * 93f, DesignH - 38f, 88f, 30f, names[i], w.ViewMode == modes[i], true, 0.46f)) ApplyViewMode(modes[i]);
            string[] labels = { "MARKET", "BUILD", "VEHICLES", "ANIMALS", "PRODUCT", "WORKERS", "CONTRACTS", "STATS" };
            FarmScreen[] screens = { FarmScreen.Market, FarmScreen.BuildMode, FarmScreen.VehicleShop, FarmScreen.AnimalsUI, FarmScreen.ProductionUI, FarmScreen.WorkersUI, FarmScreen.ContractsUI, FarmScreen.Statistics };
            for (int i = 0; i < labels.Length; i++)
                if (Button(ui, 484f + i * 99f, DesignH - 38f, 94f, 30f, labels[i], false, true, 0.43f)) GoToScreen(screens[i]);
        }

        // ------------------------------------------------------------------
        //  Contextual left panel (view-dependent)
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the context panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawContextPanel(UiBatch ui)
        {
            FarmWorld w = _game.World;
            float x = 8f, y = 72f, pw = 302f;
            UiWidgets.Panel(ui, x, y, pw, 370f, Theme, true, true);
            float cx = x + 12f, cy = y + 10f, cw = pw - 24f;
            Label(ui, ViewName(w.ViewMode).ToUpperInvariant(), cx, cy, ClAccent, 0.6f); cy += 24f;
            switch (w.ViewMode)
            {
                case FarmViewMode.FieldView: DrawFieldPanel(ui, w, cx, cy, cw); break;
                case FarmViewMode.VehicleView: DrawVehiclePanel(ui, w, cx, cy, cw); break;
                case FarmViewMode.AnimalView: DrawAnimalPanel(ui, w, cx, cy, cw); break;
                case FarmViewMode.ManagementView: DrawManagementPanel(ui, w, cx, cy, cw); break;
                default: DrawFarmPanel(ui, w, cx, cy, cw); break;
            }
            // Camera/minimap strip under the context panel.
            float my = y + 376f;
            UiWidgets.Panel(ui, x, my, pw, 218f, Theme, false, true);
            Label(ui, "FARM MAP", cx, my + 8f, ClAccentSoft, 0.54f);
            Label(ui, "Click a parcel, vehicle or building", cx + cw, my + 9f, ClMuted, 0.4f, UiTextAlign.Right);
            float mw = cw, mh = 134f, mx = cx, mtop = my + 30f;
            ui.Rect(mx, mtop, mw, mh, new Color(38, 60, 36, 255));
            float scx = mw / w.Width, scy = mh / w.Height;
            foreach (Parcel p in w.Parcels)
            {
                Color pc = ParcelColor(p.Owner);
                ui.Rect(mx + p.X * scx, mtop + p.Y * scy, p.Width * scx, p.Height * scy, A(pc, p.Owner == PlotOwner.Player || p.Owner == PlotOwner.Leased ? 130 : 60));
                ui.Outline(mx + p.X * scx, mtop + p.Y * scy, p.Width * scx, p.Height * scy, p.Id == w.SelectedParcelId ? 2f : 1f, p.Id == w.SelectedParcelId ? ClAccent : A(pc, 200));
            }
            foreach (BuildingInstance b in w.Buildings) ui.Rect(mx + b.X * scx - 1.5f, mtop + b.Y * scy - 1.5f, 4f, 4f, b.Completed ? new Color(230, 220, 190, 255) : ClWarn);
            foreach (VehicleInstance v in w.Vehicles) ui.Rect(mx + v.X * scx - 2f, mtop + v.Y * scy - 2f, 5f, 5f, v.Id == w.SelectedVehicleId ? ClAccent : ClGood);
            // Viewport rectangle
            float vw = Math.Min(w.Width, DesignW / _cameraZoom), vh = Math.Min(w.Height, (DesignH - CanvasTop) / _cameraZoom);
            ui.Outline(mx + Math.Max(0, _cameraX) * scx, mtop + Math.Max(0, _cameraY) * scy, Math.Max(8f, vw * scx), Math.Max(8f, vh * scy), 1f, new Color(255, 255, 255, 160));
            Label(ui, "Green owned - Blue leased - Yellow sale - Red locked", cx, my + 172f, ClMuted, 0.36f);
            Label(ui, "WASD drive  |  E work  |  G attach  |  Q detach  |  R fuel  |  Tab view", cx, my + 187f, ClMuted, 0.35f);
            Label(ui, "H harvest  |  F follow/camera  |  +/- zoom  |  Esc pause", cx, my + 202f, ClMuted, 0.35f);
        }

        /// <summary>
        /// Draws the farm panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="cw">The cw</param>
        private void DrawFarmPanel(UiBatch ui, FarmWorld w, float cx, float cy, float cw)
        {
            Parcel p = SelectedParcel();
            int owned = w.Parcels.Count(x => CropSystem.IsOwned(x));
            Label(ui, "Parcels owned/leased: " + owned + " / " + w.Parcels.Count, cx, cy, ClText, 0.48f); cy += 22f;
            Label(ui, "Vehicles " + w.Vehicles.Count + "   Implements " + w.Implements.Count + "   Animals " + w.Animals.Count, cx, cy, ClMuted, 0.44f); cy += 20f;
            Label(ui, "Storage " + w.FarmStorage.UsedKg.ToString("0") + " / " + w.FarmStorage.CapacityKg.ToString("0") + " kg  (" + w.FarmStorage.Contents.Count + " goods)", cx, cy, ClMuted, 0.42f); cy += 24f;
            if (p != null)
            {
                Label(ui, "Selected: " + p.Name, cx, cy, ClAccent, 0.56f); cy += 22f;
                Label(ui, "Owner " + p.Owner + "  -  " + p.Width + "x" + p.Height + "  -  " + p.LandType, cx, cy, ClMuted, 0.43f); cy += 19f;
                Label(ui, "Stage: " + StageName(p), cx, cy, StageColor(p.Stage), 0.44f); cy += 22f;
                Label(ui, "Soil quality " + Pct(p.SoilQuality) + "  Organic matter " + Pct(p.OrganicMatter), cx, cy, ClMuted, 0.4f); cy += 18f;
                Label(ui, "Moisture " + Pct(p.Moisture) + "  N " + Pct(p.Nitrogen) + "  P " + Pct(p.Phosphorus) + "  K " + Pct(p.Potassium), cx, cy, ClMuted, 0.4f); cy += 22f;
                if (Button(ui, cx, cy, cw, 30f, "OPEN FIELD VIEW", true, true, 0.46f)) ApplyViewMode(FarmViewMode.FieldView);
                cy += 36f;
                if (Button(ui, cx, cy, cw, 28f, CaretakerText(p), false, true, 0.42f)) { if (p.Owner == PlotOwner.Unclaimed || p.Owner == PlotOwner.Npc) GoToScreen(FarmScreen.Management); }
            }
            else Label(ui, "No parcel selected.", cx, cy, ClMuted, 0.5f);
            Label(ui, "Current weather effects: " + WeatherEffectSummary(w), cx, 378f, ClMuted, 0.4f);
        }

        /// <summary>
        /// Caretakers the text using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The string</returns>
        private static string CaretakerText(Parcel p)
        {
            if (p.Owner == PlotOwner.Unclaimed || p.Owner == PlotOwner.Npc) return "LAND FOR SALE - OPEN MANAGEMENT";
            if (p.Owner == PlotOwner.Locked) return "LOCKED - GROW NET WORTH TO UNLOCK";
            return "Parcel owned - open Field View for operations";
        }

        /// <summary>
        /// Weathers the effect summary using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <returns>The string</returns>
        private static string WeatherEffectSummary(FarmWorld w)
        {
            switch (w.Weather.Current)
            {
                case WeatherKind.Rain: return "Rain recharges soil moisture; wet fields slow work.";
                case WeatherKind.Storm: return "Storm: crop damage risk; realistic work may stop.";
                case WeatherKind.Hail: return "Hail: crops take physical damage.";
                case WeatherKind.Drought: return "Drought: rapid moisture loss, irrigate now.";
                case WeatherKind.Frost: return "Frost: cold-sensitive crops take damage.";
                case WeatherKind.Snow: return "Snow: cold and construction slowdowns.";
                case WeatherKind.Wind: return "Wind: slight lodging damage and faster drying.";
                case WeatherKind.Fog: return "Fog: higher disease pressure.";
                default: return "Clear or cloudy: favourable field conditions.";
            }
        }

        /// <summary>
        /// Draws the field panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="cw">The cw</param>
        private void DrawFieldPanel(UiBatch ui, FarmWorld w, float cx, float cy, float cw)
        {
            Parcel p = SelectedParcel();
            if (p == null) { Label(ui, "No parcel selected.", cx, cy, ClMuted, 0.5f); return; }
            Label(ui, p.Name + "  -  " + p.Owner, cx, cy, p.Id == w.SelectedParcelId ? ClAccent : ClText, 0.54f); cy += 22f;
            Label(ui, StageName(p), cx, cy, StageColor(p.Stage), 0.46f); cy += 20f;
            if (CropSystem.IsGrowing(p))
            {
                DrawBar(ui, cx, cy, cw, 8f, CropSystem.GrowthFraction(p), p.ReadyToHarvest ? ClAccent : ClAccentSoft); cy += 14f;
                Label(ui, "Est. yield " + CropSystem.EstimatedYield(p).ToString("0") + " units  -  Quality est. " + Pct(0.45f + p.SoilQuality * 0.3f), cx, cy, ClMuted, 0.4f); cy += 17f;
            }
            DrawBar(ui, cx, cy, cw * 0.48f, 5f, p.Moisture, new Color(120, 190, 245, 255));
            Label(ui, "Water " + Pct(p.Moisture), cx + cw * 0.5f, cy - 5f, ClMuted, 0.36f);
            DrawBar(ui, cx, cy + 9f, cw * 0.48f, 5f, p.Nitrogen, new Color(224, 196, 100, 255));
            Label(ui, "N " + Pct(p.Nitrogen) + " P " + Pct(p.Phosphorus) + " K " + Pct(p.Potassium), cx + cw * 0.5f, cy + 4f, ClMuted, 0.36f);
            cy += 22f;
            Label(ui, "Weeds " + Pct(p.Weeds) + " Pests " + Pct(p.Pests) + " Disease " + Pct(p.Disease), cx, cy, ClMuted, 0.4f); cy += 17f;
            Label(ui, "Rotation " + (p.RotationBonus >= 0 ? "+" : "") + Pct(p.RotationBonus) + "  Compaction " + Pct(p.Compaction) + "  Chem " + Pct(p.ChemicalLoad), cx, cy, ClMuted, 0.38f); cy += 22f;
            if (!CropSystem.IsOwned(p))
            {
                DrawWrapped(ui, p.Owner == PlotOwner.Locked ? "Locked parcel. Reach a higher farm level/net worth to unlock this land." : "This parcel is not owned. Buy or lease it in Management, then prepare the soil to farm it.", cx, cy, cw, ClWarn, 0.46f, 3);
                if (Button(ui, cx, cy + 46f, cw, 30f, "OPEN LAND MANAGEMENT", true, true, 0.44f)) GoToScreen(FarmScreen.Management);
                return;
            }
            float by = cy; float bw = (cw - 6f) / 2f;
            if (Button(ui, cx, by, bw, 26f, "PLOUGH", false, true, 0.4f)) DoQuickLand(ToolOperation.Plow);
            if (Button(ui, cx + bw + 6f, by, bw, 26f, "CULTIVATE", false, true, 0.4f)) DoQuickLand(ToolOperation.Cultivate);
            by += 30f;
            if (Button(ui, cx, by, bw, 26f, "SUBSOIL", false, true, 0.4f)) DoQuickLand(ToolOperation.Subsoil);
            if (Button(ui, cx + bw + 6f, by, bw, 26f, "REMOVE RESIDUE", false, true, 0.38f)) DoQuickLand(ToolOperation.RemoveResidue);
            by += 30f;
            if (Button(ui, cx, by, bw, 26f, "SEED " + w.SelectedCropId.ToUpperInvariant(), true, true, 0.38f)) DoQuickSeed();
            if (Button(ui, cx + bw + 6f, by, bw, 26f, "HARVEST", true, p.ReadyToHarvest || p.Stage == CropStage.ReadyHarvest, 0.4f)) DoQuickHarvest();
            by += 30f;
            if (Button(ui, cx, by, 86f, 24f, "FERT <", false, true, 0.34f)) CycleFertilizer(-1);
            if (Button(ui, cx + 90f, by, cw - 180f, 24f, ProductCatalog.Get(w.SelectedFertilizer)?.Name ?? w.SelectedFertilizer, false, true, 0.34f)) DoQuickFertilize();
            if (Button(ui, cx + cw - 86f, by, 86f, 24f, "FERT >", false, true, 0.34f)) CycleFertilizer(1);
            by += 28f;
            if (Button(ui, cx, by, 86f, 24f, "SPRAY <", false, true, 0.34f)) CycleSpray(-1);
            if (Button(ui, cx + 90f, by, cw - 180f, 24f, ProductCatalog.Get(w.SelectedSpray)?.Name ?? w.SelectedSpray, false, true, 0.34f)) DoQuickSpray();
            if (Button(ui, cx + cw - 86f, by, 86f, 24f, "SPRAY >", false, true, 0.34f)) CycleSpray(1);
            by += 28f;
            if (Button(ui, cx, by, bw, 24f, "CROP <", false, true, 0.36f)) SelectCrop(w.SelectedCropId, -1);
            if (Button(ui, cx + bw + 6f, by, bw, 24f, "CROP >", false, true, 0.36f)) SelectCrop(w.SelectedCropId, 1);
            by += 28f;
            if (Button(ui, cx, by, bw, 24f, "IRRIGATE", false, true, 0.38f)) DoQuickIrrigate();
            if (Button(ui, cx + bw + 6f, by, bw, 24f, "CYCLE VIEW", false, true, 0.38f)) CycleView();
        }

        /// <summary>
        /// Draws the vehicle panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="cw">The cw</param>
        private void DrawVehiclePanel(UiBatch ui, FarmWorld w, float cx, float cy, float cw)
        {
            VehicleInstance v = w.GetVehicle(w.SelectedVehicleId);
            if (v == null) { Label(ui, "No vehicle selected. Buy one or click a vehicle.", cx, cy, ClMuted, 0.48f); return; }
            VehicleDef def = VehicleCatalog.Get(v.DefId);
            ImplementInstance im = VehicleSystem.Attached(w, v);
            Label(ui, v.Name + " (" + v.Category + ")", cx, cy, ClAccent, 0.54f); cy += 22f;
            Label(ui, "Speed " + Math.Abs(v.Speed * 3.6f).ToString("0") + " km/h  -  Fuel " + v.Fuel.ToString("0.0") + "/" + v.FuelCapacity.ToString("0") + " L", cx, cy, ClText, 0.44f); cy += 19f;
            DrawBar(ui, cx, cy, cw, 6f, v.Fuel / Math.Max(1f, v.FuelCapacity), v.Fuel > v.FuelCapacity * 0.2f ? ClGood : ClBad); cy += 12f;
            Label(ui, "Condition " + Pct(v.OverallCondition) + (v.Damaged ? "  BROKEN DOWN" : string.Empty), cx, cy, v.Damaged ? ClBad : ClMuted, 0.42f); cy += 18f;
            DrawBar(ui, cx, cy, cw, 6f, v.OverallCondition, v.OverallCondition > 0.4f ? ClAccentSoft : ClWarn); cy += 14f;
            Label(ui, "Eng " + Pct(v.Engine) + " Trans " + Pct(v.Transmission) + " Tyres " + Pct(v.Tyres), cx, cy, ClMuted, 0.37f); cy += 16f;
            Label(ui, "Hydr " + Pct(v.Hydraulic) + " Elec " + Pct(v.Electrical) + " Hours " + v.Hours.ToString("0.0"), cx, cy, ClMuted, 0.37f); cy += 19f;
            Label(ui, "Implement: " + (im != null ? ImplementCatalog.Get(im.DefId).Name + (im.Working ? " [WORKING]" : im.Lowered ? " [LOWERED]" : " [RAISED]") : "none"), cx, cy, im != null && im.Working ? ClGood : ClMuted, 0.42f); cy += 18f;
            if (im != null)
            {
                Label(ui, "Load: " + (string.IsNullOrEmpty(im.LoadedProductId) ? "empty" : (ProductCatalog.Get(im.LoadedProductId)?.Name ?? im.LoadedProductId) + " " + im.LoadedKg.ToString("0.0") + " kg") + "  -  Cond " + Pct(im.Condition), cx, cy, ClMuted, 0.38f); cy += 18f;
            }
            Label(ui, "Cargo: " + v.Cargo.UsedKg.ToString("0") + "/" + v.Cargo.CapacityKg.ToString("0") + " kg", cx, cy, ClMuted, 0.4f); cy += 22f;
            float bw = (cw - 6f) / 2f;
            if (Button(ui, cx, cy, bw, 26f, im != null ? "DETACH (Q)" : "ATTACH (G)", false, true, 0.38f)) AttachFirstCompatible();
            if (Button(ui, cx + bw + 6f, cy, bw, 26f, "FURNISH", false, true, 0.38f)) ServiceSelected("full");
            cy += 30f;
            if (Button(ui, cx, cy, bw, 26f, "WORK (E)", im != null && im.Working, im != null, 0.38f))
            {
                if (im != null) { VehicleSystem.SetWorking(w, v, !im.Working, out string dm); FinishQuick(true, dm, "Audio/pickup.wav"); }
            }
            if (Button(ui, cx + bw + 6f, cy, bw, 26f, "REFUEL (R)", false, true, 0.38f)) RefuelSelected();
            cy += 30f;
            if (Button(ui, cx, cy, bw, 24f, "OIL SERVICE", false, true, 0.34f)) ServiceSelected("oil");
            if (Button(ui, cx + bw + 6f, cy, bw, 24f, "UNLOAD CARGO", false, true, 0.34f))
            {
                double total = 0;
                foreach (KeyValuePair<string, double> kv in v.Cargo.Contents.ToList()) total += VehicleSystem.UnloadVehicle(w, v, kv.Key, kv.Value, out _);
                ShowToast(total > 0 ? "Unloaded " + total.ToString("0") + " units into storage." : "Cargo is empty or storage full.", total > 0 ? ClGood : ClWarn, 1.8f);
            }
            if (Button(ui, cx, cy + 28f, cw, 24f, "LOAD SELECTED SEED / FERTILIZER INTO IMPLEMENT", false, true, 0.34f))
            {
                if (im == null) { ShowToast("Attach an implement first.", ClWarn); return; }
                ImplementDef idef = ImplementCatalog.Get(im.DefId);
                string prod = idef.AcceptsSeed ? w.SelectedSeedProductId : idef.AcceptsFertilizer ? w.SelectedFertilizer : idef.AcceptsSpray ? w.SelectedSpray : string.Empty;
                if (string.IsNullOrEmpty(prod)) { ShowToast("This implement does not take a loaded input.", ClWarn); return; }
                if (im.LoadedProductId != prod && im.LoadedKg > 0.01) { StorageHelper.AddToFarm(w, im.LoadedProductId, im.LoadedKg); im.LoadedKg = 0; im.LoadedProductId = string.Empty; }
                bool ok = VehicleSystem.LoadImplement(w, im, prod, idef.CapacityKg - im.LoadedKg, out string lm, true);
                FinishQuick(ok, lm, ok ? "Audio/pickup.wav" : "Audio/error.wav");
            }
        }

        /// <summary>
        /// Draws the animal panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="cw">The cw</param>
        private void DrawAnimalPanel(UiBatch ui, FarmWorld w, float cx, float cy, float cw)
        {
            Label(ui, "Animals: " + w.Animals.Count + "   Daily output potential " + AnimalSystem.TotalDailyProductionPotential(w).ToString("0.0"), cx, cy, ClText, 0.44f); cy += 21f;
            int sick = w.Animals.Count(a => a.Health < 0.5f || a.Sickness > 0.4f);
            int hungry = w.Animals.Count(a => a.Hunger > 0.75f || a.Thirst > 0.75f);
            Label(ui, "Sick " + sick + "  -  Hungry/thirsty " + hungry + "  -  Pregnant " + w.Animals.Count(a => a.Pregnant), cx, cy, sick > 0 || hungry > 0 ? ClWarn : ClMuted, 0.42f); cy += 23f;
            Animal a = w.GetAnimal(w.SelectedAnimalId) ?? (w.Animals.Count > 0 ? w.Animals[0] : null);
            if (a != null)
            {
                AnimalDef d = AnimalCatalog.Get(a.Species);
                Label(ui, a.Name + " - " + d.Breed + " " + d.Name + (a.IsAdult ? " (adult)" : " (young)"), cx, cy, ClAccent, 0.48f); cy += 20f;
                Label(ui, "Age " + a.AgeDays.ToString("0") + " d  Weight " + a.WeightKg.ToString("0") + " kg  Value " + Money(a.Value), cx, cy, ClMuted, 0.4f); cy += 18f;
                Label(ui, "Health " + Pct(a.Health) + " Happiness " + Pct(a.Happiness) + " Sickness " + Pct(a.Sickness), cx, cy, ClMuted, 0.4f); cy += 16f;
                DrawBar(ui, cx, cy, cw * 0.48f, 5f, a.Health, a.Health > 0.5f ? ClGood : ClBad);
                DrawBar(ui, cx + cw * 0.52f, cy, cw * 0.48f, 5f, a.Happiness, ClAccentSoft); cy += 12f;
                Label(ui, "Hunger " + Pct(a.Hunger) + " Thirst " + Pct(a.Thirst), cx, cy, ClMuted, 0.4f); cy += 16f;
                DrawBar(ui, cx, cy, cw * 0.48f, 5f, 1f - a.Hunger, ClWarn);
                DrawBar(ui, cx + cw * 0.52f, cy, cw * 0.48f, 5f, 1f - a.Thirst, new Color(120, 190, 245, 255)); cy += 14f;
                Label(ui, a.Pregnant ? "Pregnant: " + a.PregnancyHours.ToString("0") + "h to birth" : (a.LactationHours > 0 ? "Lactating: " + a.LactationHours.ToString("0") + "h" : "Not pregnant / not lactating"), cx, cy, a.Pregnant ? ClAccent : ClMuted, 0.38f); cy += 17f;
                Label(ui, "Product: " + (string.IsNullOrEmpty(d.ProductId) ? "none (work/breeding)" : d.ProductId + " " + d.ProductPerDay.ToString("0.0") + "/day") + "  Feed " + d.PreferredFeed, cx, cy, ClMuted, 0.37f); cy += 20f;
            }
            else Label(ui, "No animals yet. Build a stable, coop, pigsty or sheepfold, then buy livestock.", cx, cy, ClMuted, 0.42f);
            float bw = (cw - 6f) / 2f;
            if (Button(ui, cx, cy, bw, 25f, "FEED ALL", true, w.Animals.Count > 0, 0.38f)) FeedAnimals();
            if (Button(ui, cx + bw + 6f, cy, bw, 25f, "WATER ALL", false, w.Animals.Count > 0, 0.38f)) WaterAnimals();
            cy += 29f;
            if (Button(ui, cx, cy, bw, 25f, "CLEAN", false, w.Animals.Count > 0, 0.38f)) CleanAnimals();
            if (Button(ui, cx + bw + 6f, cy, bw, 25f, "OPEN ANIMALS", false, true, 0.38f)) GoToScreen(FarmScreen.AnimalsUI);
        }

        /// <summary>
        /// Draws the management panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="w">The </param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="cw">The cw</param>
        private void DrawManagementPanel(UiBatch ui, FarmWorld w, float cx, float cy, float cw)
        {
            Label(ui, "Cash " + Money(w.Money) + "   Debt " + Money(w.LoanBalance), cx, cy, ClText, 0.44f); cy += 20f;
            Label(ui, "Income " + Money(w.TotalIncome) + "  Expenses " + Money(w.TotalExpenses), cx, cy, ClMuted, 0.4f); cy += 18f;
            Label(ui, "Net profit " + Money(w.NetProfit) + "   Today " + Money(w.DailyProfitToday()), cx, cy, w.NetProfit >= 0 ? ClGood : ClBad, 0.42f); cy += 18f;
            Label(ui, "Harvested " + w.TotalHarvestedUnits + " units  Trades " + w.TotalTrades + "  Contracts " + w.CompletedContracts, cx, cy, ClMuted, 0.4f); cy += 18f;
            Label(ui, "Storage " + w.FarmStorage.UsedKg.ToString("0") + "/" + w.FarmStorage.CapacityKg.ToString("0") + " kg - " + ProductionSystem.FreeStorageKg(w).ToString("0") + " kg free total", cx, cy, ClMuted, 0.38f); cy += 22f;
            float bw = (cw - 6f) / 2f;
            FarmScreen[] screens = { FarmScreen.Market, FarmScreen.BuildMode, FarmScreen.VehicleShop, FarmScreen.AnimalsUI, FarmScreen.ProductionUI, FarmScreen.WorkersUI, FarmScreen.ContractsUI, FarmScreen.Statistics };
            string[] labels = { "MARKET", "BUILD", "VEHICLE SHOP", "ANIMALS", "PRODUCTION", "WORKERS", "CONTRACTS", "STATISTICS" };
            for (int i = 0; i < labels.Length; i++)
            {
                float bx = cx + (i % 2) * (bw + 6f), by = cy + (i / 2) * 30f;
                if (Button(ui, bx, by, bw, 26f, labels[i], false, true, 0.4f)) GoToScreen(screens[i]);
            }
            cy += 4 * 30f + 4f;
            if (Button(ui, cx, cy, cw, 28f, "LAND & FARM DASHBOARD", true, true, 0.44f)) GoToScreen(FarmScreen.Management);
            cy += 34f;
            List<SupplyContract> active = w.Contracts.Where(c => c.Status == ContractStatus.Active).ToList();
            Label(ui, "Active contracts: " + active.Count + "  -  Offered: " + w.Contracts.Count(c => c.Status == ContractStatus.Offered), cx, cy, ClMuted, 0.4f); cy += 17f;
            if (active.Count > 0)
            {
                SupplyContract c = active[0];
                Label(ui, ProductCatalog.Get(c.ProductId)?.Name + " " + c.Delivered.ToString("0") + "/" + c.Quantity.ToString("0") + " by day " + c.DeadlineDay, cx, cy, ClWarn, 0.4f);
            }
            else Label(ui, "No active supply contracts. Check Contracts.", cx, cy, ClMuted, 0.4f);
        }

        /// <summary>
        /// Draws the build panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBuildPanel(UiBatch ui)
        {
            FarmWorld w = _game.World;
            float x = 8f, y = 72f, pw = 302f;
            UiWidgets.Panel(ui, x, y, pw, 586f, Theme, true, true);
            float cx = x + 12f, cy = y + 10f, cw = pw - 24f;
            Label(ui, "BUILD MODE", cx, cy, ClAccent, 0.62f); cy += 26f;
            BuildingDef def = BuildingCatalog.Get((BuildingType)_ui.BuildIndex);
            Image img = GetImage("Buildings/" + BuildingAssetId(def.Type) + ".bmp");
            if (img != null) ui.Image(img, cx + cw * 0.5f - 38f, cy, 76f, 76f);
            cy += 82f;
            Label(ui, (int)def.Type + 1 + "/" + BuildingCatalog.All.Length + "  " + def.Name, cx, cy, ClText, 0.56f); cy += 22f;
            Label(ui, def.Category + "  -  Cost " + Money(def.Cost) + "  -  Build " + def.BuildHours.ToString("0") + "h", cx, cy, ClMuted, 0.42f); cy += 18f;
            if (def.StorageKg > 0) { Label(ui, "Storage " + def.StorageKg.ToString("0") + " kg" + (def.Refrigerated ? " (refrigerated)" : string.Empty), cx, cy, ClMuted, 0.42f); cy += 18f; }
            if (def.AnimalCapacity > 0) { Label(ui, "Houses " + def.AnimalCapacity + " " + def.HousesSpecies, cx, cy, ClMuted, 0.42f); cy += 18f; }
            if (def.DailyUpkeep > 0) { Label(ui, "Daily upkeep " + Money(def.DailyUpkeep), cx, cy, ClMuted, 0.42f); cy += 18f; }
            List<RecipeDef> recipes = RecipeCatalog.ForBuilding(def.Type);
            if (recipes.Count > 0) { Label(ui, "Produces: " + string.Join(", ", recipes.Select(r => r.Name)), cx, cy, ClAccentSoft, 0.38f); }
            cy += 46f;
            float bw = (cw - 6f) / 2f;
            if (Button(ui, cx, cy, bw, 28f, "< PREV", false, true, 0.42f)) { _ui.BuildIndex = (_ui.BuildIndex - 1 + BuildingCatalog.All.Length) % BuildingCatalog.All.Length; }
            if (Button(ui, cx + bw + 6f, cy, bw, 28f, "NEXT >", false, true, 0.42f)) { _ui.BuildIndex = (_ui.BuildIndex + 1) % BuildingCatalog.All.Length; }
            cy += 34f;
            Label(ui, "Cursor: " + _buildCursorX.ToString("0.0") + ", " + _buildCursorY.ToString("0.0") + " (click the map to move)", cx, cy, ClMuted, 0.4f); cy += 20f;
            bool valid = BuildingSystem.ValidatePlacement(w, def.Type, _buildCursorX, _buildCursorY, out string reason);
            Label(ui, valid ? "Site is valid." : reason, cx, cy, valid ? ClGood : ClBad, 0.42f); cy += 22f;
            if (Button(ui, cx, cy, cw, 38f, "BUILD HERE  (" + Money(def.Cost) + ")", true, w.Money >= def.Cost, 0.52f)) TryBuildSelected();
            cy += 46f;
            if (Button(ui, cx, cy, bw, 28f, "ROTATE 45", false, true, 0.4f))
            {
                int id = w.SelectedBuildingId >= 0 ? w.SelectedBuildingId : (w.Buildings.FirstOrDefault(b => b.Type == def.Type && b.Completed)?.Id ?? -1);
                if (id >= 0) { BuildingSystem.RotateBuilding(w, id, 45f); ShowToast("Building rotated.", ClMuted, 1.2f); }
            }
            if (Button(ui, cx + bw + 6f, cy, bw, 28f, "BACK TO FARM", false, true, 0.4f)) GoToScreen(FarmScreen.Game);
            cy += 42f;
            Label(ui, "Your buildings: " + w.Buildings.Count + "  -  construction progresses hourly. Upkeep is charged daily.", cx, cy, ClMuted, 0.4f);
            cy += 22f;
            double refund = def.Cost * 0.25;
            if (Button(ui, cx, cy, cw, 26f, "DEMOLISH SELECTED (refund 25%)", false, w.SelectedBuildingId >= 0, 0.38f))
            {
                BuildingInstance b = w.GetBuilding(w.SelectedBuildingId);
                bool ok = BuildingSystem.Demolish(w, b, out string msg); FinishQuick(ok, msg, ok ? "Audio/sell.wav" : "Audio/error.wav");
            }
        }

        // ------------------------------------------------------------------
        //  Management dashboard and land market
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the management using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawManagement(UiBatch ui)
        {
            FarmWorld w = _game.World;
            if (w == null) { GoToScreen(FarmScreen.MainMenu); return; }
            DrawBackground(ui, "Backgrounds/bg_farm_spring.bmp", 168);
            DrawHeader(ui, "FARM MANAGEMENT", "Land market, finances, assets and quick access to every management department.");
            float lx = 32f, ly = 80f;
            UiWidgets.Panel(ui, lx, ly, 760f, 620f, Theme, true, true);
            Label(ui, "PARCELS & LAND MARKET", lx + 18f, ly + 12f, ClAccentSoft, 0.6f);
            Label(ui, "Green owned  -  Blue leased  -  Yellow available  -  Red locked", lx + 742f, ly + 15f, ClMuted, 0.4f, UiTextAlign.Right);
            for (int i = 0; i < w.Parcels.Count && i < 8; i++)
            {
                Parcel p = w.Parcels[i];
                float ry = ly + 42f + i * 52f;
                bool sel = p.Id == w.SelectedParcelId, hover = Hover(lx + 14f, ry, 732f, 46f);
                ui.Rect(lx + 14f, ry, 732f, 46f, new Color(12, 20, 12, sel ? (int)238 : 208));
                ui.Rect(lx + 14f, ry, 4f, 46f, ParcelColor(p.Owner));
                if (sel || hover) ui.Outline(lx + 14f, ry, 732f, 46f, 1.5f, sel ? ClAccent : A(ClBorder, 200));
                Label(ui, p.Name, lx + 28f, ry + 5f, sel ? ClAccent : ClText, 0.52f);
                Label(ui, p.Width + "x" + p.Height + "  " + p.LandType + "  soil " + Pct(p.SoilQuality) + "  " + StageName(p), lx + 28f, ry + 25f, ClMuted, 0.4f);
                Label(ui, p.Owner.ToString(), lx + 724f, ry + 5f, ParcelColor(p.Owner), 0.44f, UiTextAlign.Right);
                Label(ui, p.Owner == PlotOwner.Player || p.Owner == PlotOwner.Leased ? "Tax " + Money(p.TaxPerYear) + "/yr" : p.Owner == PlotOwner.Locked ? "Locked" : "Buy " + Money(p.PurchasePrice) + "  Lease " + Money(p.LeasePerDay) + "/d", lx + 724f, ry + 25f, ClMuted, 0.4f, UiTextAlign.Right);
                if (hover && _leftPressed) { _leftPressed = false; w.SelectedParcelId = p.Id; Sfx("Audio/ui_button.wav", 0.3f); }
            }
            Parcel sp = SelectedParcel();
            if (sp != null)
            {
                Label(ui, "Selected: " + sp.Name + " (" + sp.Owner + ")", lx + 18f, 534f, ClAccent, 0.54f);
                Label(ui, "Purchase " + Money(sp.PurchasePrice) + "  -  Lease " + Money(sp.LeasePerDay) + "/day  -  Annual tax " + Money(sp.TaxPerYear), lx + 18f, 558f, ClMuted, 0.44f);
                Label(ui, "Soil quality " + Pct(sp.SoilQuality) + "  -  Surface " + sp.Surface.ToString("0.00") + "  -  Slope " + Pct(sp.Slope), lx + 18f, 580f, ClMuted, 0.44f);
                if (Button(ui, lx + 18f, 622f, 220f, 40f, "BUY " + Money(sp.PurchasePrice), true, sp.Owner != PlotOwner.Player && sp.Owner != PlotOwner.Leased && sp.Owner != PlotOwner.Locked, 0.52f))
                {
                    bool ok = EconomySystem.BuyParcel(w, sp.Id, out string msg); FinishQuick(ok, msg, ok ? "Audio/coin.wav" : "Audio/error.wav");
                }
                if (Button(ui, lx + 248f, 622f, 220f, 40f, "LEASE " + Money(sp.LeasePerDay) + "/DAY", false, sp.Owner == PlotOwner.Unclaimed || sp.Owner == PlotOwner.Npc, 0.46f))
                {
                    bool ok = EconomySystem.LeaseParcel(w, sp.Id, out string msg); FinishQuick(ok, msg, ok ? "Audio/coin.wav" : "Audio/error.wav");
                }
                if (Button(ui, lx + 478f, 622f, 220f, 40f, "SELL PARCEL (72%)", false, sp.Owner == PlotOwner.Player, 0.46f))
                {
                    bool ok = EconomySystem.SellParcel(w, sp.Id, out string msg); FinishQuick(ok, msg, ok ? "Audio/sell.wav" : "Audio/error.wav");
                }
            }
            float rx = 812f, ry2 = 80f;
            UiWidgets.Panel(ui, rx, ry2, 436f, 190f, Theme, false, true);
            Label(ui, "FINANCES", rx + 16f, ry2 + 10f, ClAccentSoft, 0.58f);
            string[,] fin =
            {
                { "Cash", Money(w.Money) }, { "Net worth", Money(w.NetWorth()) }, { "Total income", Money(w.TotalIncome) }, { "Total expenses", Money(w.TotalExpenses) },
                { "Net profit", Money(w.NetProfit) }, { "Loan balance", Money(w.LoanBalance) + " @ " + (w.LoanRate * 100).ToString("0.0") + "%" }, { "Taxes paid", Money(w.TotalTaxesPaid) }
            };
            for (int i = 0; i < fin.GetLength(0); i++)
            {
                float fy = ry2 + 38f + i * 20f;
                Label(ui, fin[i, 0], rx + 16f, fy, ClMuted, 0.42f);
                Label(ui, fin[i, 1], rx + 420f, fy, i == 4 && w.NetProfit < 0 ? ClBad : ClText, 0.42f, UiTextAlign.Right);
            }
            UiWidgets.Panel(ui, rx, 282f, 436f, 172f, Theme, false, true);
            Label(ui, "BANK & UTILITIES", rx + 16f, 292f, ClAccentSoft, 0.58f);
            Label(ui, "Take a loan (+$10,000) or repay $5,000. Interest accrues daily; land tax is annual.", rx + 16f, 318f, ClMuted, 0.4f);
            if (Button(ui, rx + 16f, 350f, 190f, 34f, "BORROW $10,000", false, true, 0.46f)) { bool ok = EconomySystem.TakeLoan(w, 10000, out string m); FinishQuick(ok, m, ok ? "Audio/coin.wav" : "Audio/error.wav"); }
            if (Button(ui, rx + 220f, 350f, 196f, 34f, "REPAY $5,000", false, w.LoanBalance > 0, 0.46f)) { bool ok = EconomySystem.RepayLoan(w, 5000, out string m); FinishQuick(ok, m, ok ? "Audio/sell.wav" : "Audio/error.wav"); }
            if (Button(ui, rx + 16f, 392f, 190f, 32f, "BUY 2,000 L WATER", false, true, 0.44f)) { bool ok = EconomySystem.BuyWater(w, 2000, out string m); FinishQuick(ok, m, ok ? "Audio/coin.wav" : "Audio/error.wav"); }
            if (Button(ui, rx + 220f, 392f, 196f, 32f, "BUY 200 L FUEL", false, true, 0.46f)) { bool ok = EconomySystem.BuyInput(w, "fuel", 200, out string m); FinishQuick(ok, m, ok ? "Audio/coin.wav" : "Audio/error.wav"); }
            UiWidgets.Panel(ui, rx, 466f, 436f, 234f, Theme, false, true);
            Label(ui, "DEPARTMENTS", rx + 16f, 476f, ClAccentSoft, 0.58f);
            string[] labels = { "MARKET", "VEHICLE SHOP", "ANIMALS", "PRODUCTION", "WORKERS", "CONTRACTS", "BUILD", "STATISTICS" };
            FarmScreen[] screens = { FarmScreen.Market, FarmScreen.VehicleShop, FarmScreen.AnimalsUI, FarmScreen.ProductionUI, FarmScreen.WorkersUI, FarmScreen.ContractsUI, FarmScreen.BuildMode, FarmScreen.Statistics };
            for (int i = 0; i < labels.Length; i++)
                if (Button(ui, rx + 16f + (i % 2) * 206f, 506f + (i / 2) * 42f, 196f, 34f, labels[i], false, true, 0.46f)) GoToScreen(screens[i]);
            if (Button(ui, 32f, 654f, 160f, 36f, "BACK TO FARM", true, true, 0.54f)) GoToScreen(FarmScreen.Game);
            Label(ui, "Active mission: " + (w.Missions.FirstOrDefault(m => m.Accepted && !m.Completed && !m.Failed)?.Title ?? "none") + "  -  Contracts completed: " + w.CompletedContracts, 210f, 662f, ClMuted, 0.44f);
        }

        // ------------------------------------------------------------------
        //  Market screen
        // ------------------------------------------------------------------

        /// <summary>
        /// Products the category name using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The string</returns>
        private static string ProductCategoryName(ProductCategory c)
        {
            switch (c)
            {
                case ProductCategory.Crop: return "Crop";
                case ProductCategory.Seed: return "Seed";
                case ProductCategory.Fertilizer: return "Fertilizer";
                case ProductCategory.Fuel: return "Fuel";
                case ProductCategory.AnimalProduct: return "Animal";
                case ProductCategory.Processed: return "Processed";
                case ProductCategory.AnimalFeed: return "Feed";
                case ProductCategory.Material: return "Material";
                case ProductCategory.Pesticide: return "Protection";
                default: return "Water";
            }
        }

        /// <summary>
        /// Matcheses the market category using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <param name="tab">The tab</param>
        /// <returns>The bool</returns>
        private static bool MatchesMarketCategory(ProductDef p, int tab)
        {
            switch (tab)
            {
                case 1: return p.Category == ProductCategory.Crop;
                case 2: return p.Category == ProductCategory.AnimalProduct;
                case 3: return p.Category == ProductCategory.Processed || p.Category == ProductCategory.Material;
                case 4: return p.Category == ProductCategory.Seed || p.Category == ProductCategory.Fertilizer || p.Category == ProductCategory.Pesticide || p.Category == ProductCategory.Fuel || p.Category == ProductCategory.Water;
                default: return true;
            }
        }

        /// <summary>
        /// Draws the market using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMarket(UiBatch ui)
        {
            FarmWorld w = _game.World;
            if (w == null) { GoToScreen(FarmScreen.MainMenu); return; }
            DrawBackground(ui, "Backgrounds/bg_farm_autumn.bmp", 174);
            DrawHeader(ui, "MARKET", "Dynamic prices react to supply, demand, season, quality, buyer preference and reputation.");
            string[] tabs = { "ALL", "CROPS", "ANIMAL", "PROCESSED", "INPUTS" };
            for (int i = 0; i < tabs.Length; i++)
                if (Button(ui, 42f + i * 104f, 74f, 98f, 30f, tabs[i], _ui.MarketTab == i, true, 0.46f)) { _ui.MarketTab = i; _ui.MarketPage = 0; _ui.MarketSelectedProduct = 0; }
            Label(ui, "BUYER", 588f, 76f, ClMuted, 0.42f);
            if (Button(ui, 632f, 74f, 38f, 30f, "<", false, true, 0.5f)) MarketBuyerCycle(-1);
            BuyerDef buyer = BuyerCatalog.All[Math.Max(0, Math.Min(BuyerCatalog.All.Length - 1, _ui.MarketBuyerIndex))];
            Label(ui, buyer.Name + " (x" + buyer.PriceMultiplier.ToString("0.00", Inv) + ")", 676f, 82f, ClAccent, 0.5f);
            if (Button(ui, 1010f, 74f, 38f, 30f, ">", false, true, 0.5f)) MarketBuyerCycle(1);
            Label(ui, "Market index x" + w.Market.MarketIndex.ToString("0.00", Inv) + "  Rep " + Math.Round(w.Market.BuyerReputation.TryGetValue(buyer.Id, out double rep) ? rep : 0), 1058f, 82f, ClMuted, 0.42f);

            List<ProductDef> list = ProductCatalog.All.Where(p => MatchesMarketCategory(p, _ui.MarketTab)).OrderBy(p => p.Category).ThenBy(p => p.Name).ToList();
            int perPage = 11;
            int pages = Math.Max(1, (list.Count + perPage - 1) / perPage);
            if (_ui.MarketPage >= pages) _ui.MarketPage = pages - 1;
            if (_ui.MarketPage < 0) _ui.MarketPage = 0;
            int start = _ui.MarketPage * perPage;
            if (_ui.MarketSelectedProduct < 0 || _ui.MarketSelectedProduct >= list.Count) _ui.MarketSelectedProduct = start;
            UiWidgets.Panel(ui, 34f, 114f, 730f, 558f, Theme, true, true);
            for (int i = 0; i < perPage && start + i < list.Count; i++)
            {
                int idx = start + i; ProductDef p = list[idx];
                float ry = 126f + i * 43f;
                bool sel = idx == _ui.MarketSelectedProduct, hover = Hover(46f, ry, 706f, 38f);
                ui.Rect(46f, ry, 706f, 38f, new Color(12, 20, 12, sel ? (int)238 : 204));
                if (sel || hover) ui.Outline(46f, ry, 706f, 38f, 1.5f, sel ? ClAccent : A(ClBorder, 200));
                double amount = StorageHelper.TotalAmount(w, p.Id);
                double sellPrice = EconomySystem.PriceFor(w, p.Id, (float)(w.ProductQuality.TryGetValue(p.Id, out double q) ? q : 0.85), buyer.Id);
                double buyPrice = EconomySystem.BuyCost(w, p.Id, 1);
                Label(ui, p.Name, 56f, ry + 4f, sel ? ClAccent : ClText, 0.48f);
                Label(ui, ProductCategoryName(p.Category) + "  -  stock " + amount.ToString("0.0") + "  -  sell " + Money2(sellPrice) + "  -  buy " + Money2(buyPrice), 56f, ry + 21f, ClMuted, 0.38f);
                if (amount > 0.01) UiWidgets.Chip(ui, 664f, ry + 7f, 78f, 22f, "OWNED", Theme, ClGood, 0.34f);
                if (hover && _leftPressed) { _leftPressed = false; _ui.MarketSelectedProduct = idx; Sfx("Audio/ui_button.wav", 0.28f); }
            }
            if (Button(ui, 46f, 618f, 120f, 32f, "< PREV", false, _ui.MarketPage > 0, 0.46f)) _ui.MarketPage--;
            Label(ui, "Page " + (_ui.MarketPage + 1) + "/" + pages, 380f, 627f, ClMuted, 0.44f, UiTextAlign.Center);
            if (Button(ui, 596f, 618f, 120f, 32f, "NEXT >", false, _ui.MarketPage < pages - 1, 0.46f)) _ui.MarketPage++;
            if (_ui.MarketSelectedProduct >= list.Count) _ui.MarketSelectedProduct = list.Count - 1;
            ProductDef selP = list.Count > 0 ? list[Math.Max(0, _ui.MarketSelectedProduct)] : null;
            UiWidgets.Panel(ui, 784f, 114f, 462f, 558f, Theme, true, true);
            if (selP != null)
            {
                double amount = StorageHelper.TotalAmount(w, selP.Id);
                double quality = w.ProductQuality.TryGetValue(selP.Id, out double q) ? q : 0.85;
                double sp = EconomySystem.PriceFor(w, selP.Id, (float)quality, buyer.Id);
                double bp = EconomySystem.BuyCost(w, selP.Id, 1);
                Label(ui, selP.Name, 804f, 128f, ClAccent, 0.82f);
                Label(ui, ProductCategoryName(selP.Category) + "  -  base " + Money2(selP.BasePrice) + "  -  " + selP.WeightKg.ToString("0.00", Inv) + " kg/unit", 804f, 162f, ClMuted, 0.46f);
                Label(ui, "Stock on farm: " + amount.ToString("0.0") + " units", 804f, 188f, ClText, 0.52f);
                Label(ui, "Your quality: " + Pct((float)quality) + "   Spoil hours: " + (selP.SpoilHours > 0 ? selP.SpoilHours.ToString("0") : "stable"), 804f, 212f, ClMuted, 0.44f);
                ui.Rect(804f, 240f, 422f, 98f, new Color(12, 20, 12, 232));
                Label(ui, "SELL PRICE  " + Money2(sp) + " / unit  (x" + (w.Market.PriceFactors.TryGetValue(selP.Id, out double pf) ? pf : 1).ToString("0.00", Inv) + " market factor)", 816f, 250f, ClGood, 0.48f);
                Label(ui, "BUY PRICE   " + Money2(bp) + " / unit  (you pay a 18% retail margin)", 816f, 278f, ClWarn, 0.48f);
                Label(ui, "Sell value of stock: " + Money(amount * sp), 816f, 306f, ClText, 0.48f);
                Label(ui, "QUANTITY  " + _ui.TradeQuantity.ToString("0", Inv) + " units", 804f, 358f, ClAccentSoft, 0.54f);
                if (Button(ui, 804f, 388f, 64f, 34f, "-5", false, _ui.TradeQuantity > 1, 0.46f)) _ui.TradeQuantity = Math.Max(1, _ui.TradeQuantity - 5);
                if (Button(ui, 874f, 388f, 64f, 34f, "+5", false, true, 0.46f)) _ui.TradeQuantity += 5;
                if (Button(ui, 944f, 388f, 80f, 34f, "+20", false, true, 0.46f)) _ui.TradeQuantity += 20;
                if (Button(ui, 1030f, 388f, 90f, 34f, "x5", false, true, 0.46f)) _ui.TradeQuantity = Math.Max(1, _ui.TradeQuantity * 5);
                if (Button(ui, 1126f, 388f, 100f, 34f, "RESET", false, true, 0.42f)) _ui.TradeQuantity = 20;
                if (Button(ui, 804f, 436f, 204f, 42f, "SELL " + _ui.TradeQuantity.ToString("0") + " QTY", true, amount > 0.01, 0.52f)) TradeSell(selP.Id, _ui.TradeQuantity);
                if (Button(ui, 1022f, 436f, 204f, 42f, "SELL ALL STOCK", false, amount > 0.01, 0.52f)) TradeSellAll(selP.Id);
                if (Button(ui, 804f, 490f, 204f, 42f, "BUY " + _ui.TradeQuantity.ToString("0") + " QTY", false, w.Money >= bp * _ui.TradeQuantity, 0.52f)) BuyInput(selP.Id, _ui.TradeQuantity);
                Label(ui, "Buying fills your warehouse/silos (fuel goes to the farm tank).", 1022f, 500f, ClMuted, 0.4f);
                Label(ui, "Buy cost for qty: " + Money(bp * _ui.TradeQuantity) + "   Profit if resold at market: " + Money(Math.Max(0, (sp - bp) * _ui.TradeQuantity)), 804f, 548f, ClMuted, 0.42f);
                Label(ui, "News: " + (w.Market.News.Count > 0 ? w.Market.News[w.Market.News.Count - 1] : "No market news."), 804f, 578f, ClAccentSoft, 0.4f);
            }
            if (Button(ui, 34f, 680f, 160f, 30f, "BACK TO FARM", true, true, 0.48f)) GoToScreen(FarmScreen.Game);
            if (Button(ui, 204f, 680f, 150f, 30f, "CONTRACTS", false, true, 0.48f)) GoToScreen(FarmScreen.ContractsUI);
        }

        // ------------------------------------------------------------------
        //  Vehicle shop
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the vehicle shop using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawVehicleShop(UiBatch ui)
        {
            FarmWorld w = _game.World;
            if (w == null) { GoToScreen(FarmScreen.MainMenu); return; }
            DrawBackground(ui, "Backgrounds/bg_farm_summer.bmp", 174);
            DrawHeader(ui, "VEHICLE SHOP", "Buy tractors, harvesters, trucks and implements. Tractor power must meet implement requirements.");
            if (Button(ui, 42f, 74f, 180f, 32f, "VEHICLES", _ui.VehicleShopTab == 0, true, 0.5f)) { _ui.VehicleShopTab = 0; _ui.VehicleShopIndex = 0; _ui.VehicleShopPage = 0; }
            if (Button(ui, 230f, 74f, 180f, 32f, "IMPLEMENTS", _ui.VehicleShopTab == 1, true, 0.5f)) { _ui.VehicleShopTab = 1; _ui.ImplementShopIndex = 0; _ui.ImplementShopPage = 0; }
            Label(ui, "Owned: " + w.Vehicles.Count + " vehicles, " + w.Implements.Count + " implements", 976f, 82f, ClMuted, 0.46f, UiTextAlign.Right);

            UiWidgets.Panel(ui, 34f, 116f, 690f, 554f, Theme, true, true);
            UiWidgets.Panel(ui, 744f, 116f, 502f, 554f, Theme, true, true);
            if (_ui.VehicleShopTab == 0)
            {
                int perPage = 8, count = VehicleCatalog.All.Length, page = Math.Max(0, Math.Min((count - 1) / perPage, _ui.VehicleShopIndex / perPage));
                _ui.VehicleShopPage = page; int start = page * perPage;
                for (int i = 0; i < perPage && start + i < count; i++)
                {
                    int idx = start + i; VehicleDef d = VehicleCatalog.All[idx];
                    float ry = 128f + i * 54f; bool sel = idx == _ui.VehicleShopIndex, hover = Hover(46f, ry, 666f, 48f);
                    ui.Rect(46f, ry, 666f, 48f, new Color(12, 20, 12, sel ? (int)238 : 204));
                    if (sel || hover) ui.Outline(46f, ry, 666f, 48f, 1.5f, sel ? ClAccent : A(ClBorder, 200));
                    Image im = GetImage("Vehicles/" + d.Id + ".bmp");
                    if (im != null) ui.Image(im, 52f, ry + 2f, 44f, 44f);
                    Label(ui, d.Name + "  (" + d.Category + ")", 104f, ry + 4f, sel ? ClAccent : ClText, 0.5f);
                    Label(ui, d.PowerHp.ToString("0") + " hp  -  " + d.MaxSpeed.ToString("0.0") + " m/s  -  fuel " + d.FuelCapacity.ToString("0") + " L  -  cargo " + d.CargoCapacityKg.ToString("0") + " kg", 104f, ry + 25f, ClMuted, 0.38f);
                    Label(ui, Money(d.Price), 702f, ry + 14f, ClAccent, 0.5f, UiTextAlign.Right);
                    if (hover && _leftPressed) { _leftPressed = false; _ui.VehicleShopIndex = idx; Sfx("Audio/ui_button.wav", 0.28f); }
                }
                if (Button(ui, 46f, 624f, 120f, 32f, "< PAGE", false, page > 0, 0.46f)) _ui.VehicleShopIndex = Math.Max(0, (page - 1) * perPage);
                Label(ui, "Page " + (page + 1) + "/" + Math.Max(1, (count + perPage - 1) / perPage), 360f, 633f, ClMuted, 0.44f, UiTextAlign.Center);
                if (Button(ui, 592f, 624f, 120f, 32f, "PAGE >", false, (page + 1) * perPage < count, 0.46f)) _ui.VehicleShopIndex = Math.Min(count - 1, (page + 1) * perPage);
                VehicleDef sd = VehicleCatalog.All[Math.Max(0, Math.Min(count - 1, _ui.VehicleShopIndex))];
                Image big = GetImage("Vehicles/" + sd.Id + ".bmp");
                if (big != null) ui.Image(big, 914f, 130f, 140f, 140f);
                Label(ui, sd.Name, 764f, 280f, ClAccent, 0.78f);
                Label(ui, sd.Category + "  -  " + sd.PowerHp.ToString("0") + " hp  -  top speed " + sd.MaxSpeed.ToString("0.0") + " m/s", 764f, 316f, ClText, 0.5f);
                string[,] stats =
                {
                    { "Power", sd.PowerHp.ToString("0") + " hp" }, { "Fuel tank / use", sd.FuelCapacity.ToString("0") + " L / " + sd.FuelUsePerHour.ToString("0.0") + " L/h" },
                    { "Cargo capacity", sd.CargoCapacityKg.ToString("0") + " kg" }, { "Weight", sd.WeightKg.ToString("0") + " kg" },
                    { "Work speed", "x" + sd.WorkSpeed.ToString("0.00", Inv) }, { "Harvest class", sd.HarvestClass.HasValue ? sd.HarvestClass.Value.ToString() : "n/a (tractor/truck)" },
                    { "Turn rate", sd.TurnRate.ToString("0.00", Inv) + " rad/s" }, { "Maintenance base", Money(sd.MaintenanceCost) }
                };
                for (int i = 0; i < stats.GetLength(0); i++)
                {
                    float sy = 354f + i * 25f; ui.Rect(764f, sy, 462f, 22f, new Color(12, 20, 12, 228));
                    Label(ui, stats[i, 0], 772f, sy + 3f, ClMuted, 0.42f); Label(ui, stats[i, 1], 1218f, sy + 3f, ClText, 0.42f, UiTextAlign.Right);
                }
                int owned = w.Vehicles.Count(v => v.DefId == sd.Id);
                Label(ui, "Owned: " + owned + "   Price: " + Money(sd.Price), 764f, 574f, ClAccent, 0.56f);
                if (Button(ui, 764f, 604f, 240f, 42f, "BUY " + sd.Name, true, w.Money >= sd.Price, 0.52f)) BuyVehicleSelected();
                if (Button(ui, 1016f, 604f, 210f, 42f, "SELL SELECTED", false, w.GetVehicle(w.SelectedVehicleId) != null, 0.48f)) SellSelectedVehicle();
                Label(ui, "Selected world vehicle: " + (w.GetVehicle(w.SelectedVehicleId)?.Name ?? "none"), 764f, 650f, ClMuted, 0.42f);
            }
            else
            {
                int perPage = 10, count = ImplementCatalog.All.Length, page = Math.Max(0, Math.Min((count - 1) / perPage, _ui.ImplementShopIndex / perPage));
                _ui.ImplementShopPage = page; int start = page * perPage;
                for (int i = 0; i < perPage && start + i < count; i++)
                {
                    int idx = start + i; ImplementDef d = ImplementCatalog.All[idx];
                    float ry = 128f + i * 43f; bool sel = idx == _ui.ImplementShopIndex, hover = Hover(46f, ry, 666f, 38f);
                    ui.Rect(46f, ry, 666f, 38f, new Color(12, 20, 12, sel ? (int)238 : 204));
                    if (sel || hover) ui.Outline(46f, ry, 666f, 38f, 1.5f, sel ? ClAccent : A(ClBorder, 200));
                    Image im = GetImage("Implements/" + ImplementAssetId(d.Id) + ".bmp");
                    if (im != null) ui.Image(im, 52f, ry + 1f, 36f, 36f);
                    Label(ui, d.Name + "  -  " + d.Category + "  -  " + d.Operation, 96f, ry + 3f, sel ? ClAccent : ClText, 0.46f);
                    Label(ui, d.RequiredPower.ToString("0") + " hp  -  width " + d.WorkingWidth.ToString("0.0") + "  -  cap " + d.CapacityKg.ToString("0") + " kg", 96f, ry + 21f, ClMuted, 0.38f);
                    Label(ui, Money(d.Price), 702f, ry + 10f, ClAccent, 0.46f, UiTextAlign.Right);
                    if (hover && _leftPressed) { _leftPressed = false; _ui.ImplementShopIndex = idx; Sfx("Audio/ui_button.wav", 0.28f); }
                }
                if (Button(ui, 46f, 582f, 120f, 32f, "< PAGE", false, page > 0, 0.46f)) _ui.ImplementShopIndex = Math.Max(0, (page - 1) * perPage);
                Label(ui, "Page " + (page + 1) + "/" + Math.Max(1, (count + perPage - 1) / perPage), 360f, 591f, ClMuted, 0.44f, UiTextAlign.Center);
                if (Button(ui, 592f, 582f, 120f, 32f, "PAGE >", false, (page + 1) * perPage < count, 0.46f)) _ui.ImplementShopIndex = Math.Min(count - 1, (page + 1) * perPage);
                Label(ui, "Owned implements: " + w.Implements.Count + "  -  attached: " + w.Implements.Count(i => i.AttachedVehicleId >= 0), 46f, 634f, ClMuted, 0.44f);
                ImplementDef sid = ImplementCatalog.All[Math.Max(0, Math.Min(count - 1, _ui.ImplementShopIndex))];
                Image big = GetImage("Implements/" + ImplementAssetId(sid.Id) + ".bmp");
                if (big != null) ui.Image(big, 924f, 130f, 140f, 140f);
                Label(ui, sid.Name, 764f, 280f, ClAccent, 0.78f);
                Label(ui, sid.Category + "  -  operation: " + sid.Operation, 764f, 316f, ClText, 0.5f);
                string[,] stats =
                {
                    { "Required tractor power", sid.RequiredPower.ToString("0") + " hp" }, { "Working width", sid.WorkingWidth.ToString("0.0") + " m" },
                    { "Work speed", "x" + sid.WorkSpeed.ToString("0.00", Inv) }, { "Capacity", sid.CapacityKg.ToString("0") + " kg" },
                    { "Seed drill", sid.AcceptsSeed ? "yes - accepts seed bags" : "no" }, { "Fertilizer spreader", sid.AcceptsFertilizer ? "yes" : "no" },
                    { "Sprayer", sid.AcceptsSpray ? "yes - pesticide/herbicide/fungicide" : "no" }, { "Tanker", sid.AcceptsWater ? "yes - water/slurry" : "no" }
                };
                for (int i = 0; i < stats.GetLength(0); i++)
                {
                    float sy = 354f + i * 25f; ui.Rect(764f, sy, 462f, 22f, new Color(12, 20, 12, 228));
                    Label(ui, stats[i, 0], 772f, sy + 3f, ClMuted, 0.42f); Label(ui, stats[i, 1], 1218f, sy + 3f, ClText, 0.42f, UiTextAlign.Right);
                }
                int owned = w.Implements.Count(i => i.DefId == sid.Id);
                Label(ui, "Owned: " + owned + "   Price: " + Money(sid.Price), 764f, 574f, ClAccent, 0.56f);
                if (Button(ui, 764f, 604f, 240f, 42f, "BUY " + sid.Name, true, w.Money >= sid.Price, 0.52f)) BuyImplementSelected();
                if (Button(ui, 1016f, 604f, 210f, 42f, "SELL SELECTED VEHICLE", false, w.GetVehicle(w.SelectedVehicleId) != null, 0.44f)) SellSelectedVehicle();
                Label(ui, "Tip: a utility tractor has 68 hp; heavy implements need a heavy or articulated tractor.", 764f, 650f, ClMuted, 0.38f);
            }
            if (Button(ui, 34f, 680f, 160f, 30f, "BACK TO FARM", true, true, 0.48f)) GoToScreen(FarmScreen.Game);
        }

        // ------------------------------------------------------------------
        //  Animals, production, workers, contracts, statistics
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the animals using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawAnimals(UiBatch ui)
        {
            FarmWorld w = _game.World;
            if (w == null) { GoToScreen(FarmScreen.MainMenu); return; }
            DrawBackground(ui, "Backgrounds/bg_farm_spring.bmp", 174);
            DrawHeader(ui, "LIVESTOCK", "Feed, water, clean, breed and sell six species. Housing capacity limits purchases and births.");
            UiWidgets.Panel(ui, 34f, 116f, 440f, 554f, Theme, true, true);
            AnimalSpecies sp = (AnimalSpecies)Math.Max(0, Math.Min(5, _ui.AnimalBuyIndex));
            AnimalDef sd = AnimalCatalog.Get(sp);
            Label(ui, "BUY LIVESTOCK", 54f, 128f, ClAccentSoft, 0.58f);
            float by = 160f;
            if (Button(ui, 54f, by, 38f, 30f, "<", false, true, 0.48f)) _ui.AnimalBuyIndex = (_ui.AnimalBuyIndex + 5) % 6;
            Label(ui, sd.Name + " - " + sd.Breed, 290f, by + 5f, ClAccent, 0.56f, UiTextAlign.Center);
            if (Button(ui, 418f, by, 38f, 30f, ">", false, true, 0.48f)) _ui.AnimalBuyIndex = (_ui.AnimalBuyIndex + 1) % 6;
            Image icon = GetImage("Animals/" + sd.Id + "_0.bmp");
            if (icon != null) ui.Image(icon, 180f, 200f, 84f, 84f);
            int cap = AnimalSystem.HousingCapacity(w, sp, out int used);
            Label(ui, "Housing: " + used + "/" + cap + "  (" + sd.Housing + ")", 54f, 292f, cap > 0 && used < cap ? ClGood : ClWarn, 0.48f);
            Label(ui, "Price " + Money(sd.BuyPrice) + "  Sale " + Money(sd.SalePrice) + "  Matures " + sd.MaturityDays + " d", 54f, 316f, ClMuted, 0.42f);
            Label(ui, "Feed " + sd.FeedPerDayKg.ToString("0.0") + " kg/day (" + sd.PreferredFeed + ")  Water " + sd.WaterPerDayL.ToString("0.0") + " L/day", 54f, 338f, ClMuted, 0.42f);
            Label(ui, "Product " + (string.IsNullOrEmpty(sd.ProductId) ? "none (breeding/riding)" : sd.ProductId + " " + sd.ProductPerDay.ToString("0.0") + "/day") + "  Gestation " + sd.GestationHours.ToString("0") + "h", 54f, 358f, ClMuted, 0.42f);
            if (Button(ui, 54f, 390f, 400f, 40f, "BUY " + sd.Name + "  (" + Money(sd.BuyPrice) + ")", true, w.Money >= sd.BuyPrice, 0.52f)) BuyAnimalSelected();
            if (Button(ui, 54f, 440f, 194f, 34f, "FEED ALL", false, w.Animals.Count > 0, 0.46f)) FeedAnimals();
            if (Button(ui, 260f, 440f, 194f, 34f, "WATER ALL", false, w.Animals.Count > 0, 0.46f)) WaterAnimals();
            if (Button(ui, 54f, 480f, 194f, 34f, "CLEAN FACILITIES", false, w.Animals.Count > 0, 0.42f)) CleanAnimals();
            if (Button(ui, 260f, 480f, 194f, 34f, "SELL SELECTED", false, w.GetAnimal(w.SelectedAnimalId) != null, 0.44f)) SellSelectedAnimal();
            Label(ui, "Summary: " + w.Animals.Count + " animals, " + w.Animals.Count(a => a.Pregnant) + " pregnant, " + w.Animals.Count(a => a.Health < 0.5f) + " ill.", 54f, 532f, ClText, 0.44f);
            Label(ui, "Daily product potential: " + AnimalSystem.TotalDailyProductionPotential(w).ToString("0.0"), 54f, 554f, ClMuted, 0.42f);
            Label(ui, "Production needs healthy, well-fed adults; cows/goats need lactation after birth.", 54f, 578f, ClMuted, 0.38f);
            DrawWrapped(ui, "Build housing first: Stable (cattle/goats/horses), Coop (chickens), Pigsty (pigs), Sheepfold (sheep). Upgraded housing adds capacity.", 54f, 606f, 400f, ClMuted, 0.4f, 3);

            UiWidgets.Panel(ui, 490f, 116f, 756f, 554f, Theme, true, true);
            Label(ui, "YOUR ANIMALS (" + w.Animals.Count + ")", 510f, 128f, ClAccentSoft, 0.58f);
            if (w.Animals.Count == 0) DrawWrapped(ui, "No animals yet. Build suitable housing and buy your first livestock from the left panel.", 510f, 170f, 700f, ClMuted, 0.56f, 3);
            for (int i = 0; i < w.Animals.Count && i < 9; i++)
            {
                Animal a = w.Animals[i]; AnimalDef d = AnimalCatalog.Get(a.Species);
                float ry = 158f + i * 50f; bool sel = a.Id == w.SelectedAnimalId, hover = Hover(504f, ry, 728f, 44f);
                ui.Rect(504f, ry, 728f, 44f, new Color(12, 20, 12, sel ? (int)238 : 204));
                if (sel || hover) ui.Outline(504f, ry, 728f, 44f, 1.5f, sel ? ClAccent : A(ClBorder, 200));
                Image im = GetImage("Animals/" + d.Id + "_" + (i % 2) + ".bmp");
                if (im != null) ui.Image(im, 510f, ry + 2f, 40f, 40f);
                Label(ui, a.Name + "  -  " + d.Name + (a.IsAdult ? " (adult)" : " (young)") + (a.Pregnant ? " [PREGNANT]" : string.Empty) + (a.ProducedToday ? " [PRODUCED]" : string.Empty), 556f, ry + 4f, sel ? ClAccent : ClText, 0.48f);
                Label(ui, "Health " + Pct(a.Health) + "  Happy " + Pct(a.Happiness) + "  Hunger " + Pct(a.Hunger) + "  Thirst " + Pct(a.Thirst) + "  Age " + a.AgeDays.ToString("0") + "d", 556f, ry + 23f, a.Health < 0.5f ? ClBad : ClMuted, 0.38f);
                Label(ui, Money(a.Value), 1220f, ry + 11f, ClAccent, 0.46f, UiTextAlign.Right);
                if (hover && _leftPressed) { _leftPressed = false; w.SelectedAnimalId = a.Id; Sfx("Audio/animal_chicken.wav", 0.25f); }
            }
            if (w.Animals.Count > 9) Label(ui, "(+" + (w.Animals.Count - 9) + " more animals - select from the map)", 510f, 622f, ClMuted, 0.42f);
            if (Button(ui, 490f + 24f, 646f, 160f, 30f, "BACK TO FARM", true, true, 0.46f)) GoToScreen(FarmScreen.Game);
            if (Button(ui, 490f + 196f, 646f, 160f, 30f, "BUILD HOUSING", false, true, 0.46f)) GoToScreen(FarmScreen.BuildMode);
        }

        /// <summary>
        /// Draws the production using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawProduction(UiBatch ui)
        {
            FarmWorld w = _game.World;
            if (w == null) { GoToScreen(FarmScreen.MainMenu); return; }
            DrawBackground(ui, "Backgrounds/bg_farm_autumn.bmp", 174);
            DrawHeader(ui, "PRODUCTION", "Nine factory chains turn stored crops and animal goods into high-value products.");
            List<BuildingInstance> facilities = w.Buildings.Where(b => RecipeCatalog.ForBuilding(b.Type).Count > 0).OrderByDescending(b => b.Completed).ThenBy(b => b.Id).ToList();
            UiWidgets.Panel(ui, 34f, 116f, 540f, 554f, Theme, true, true);
            Label(ui, "FACTORIES (" + facilities.Count + ")", 54f, 128f, ClAccentSoft, 0.58f);
            if (facilities.Count == 0) DrawWrapped(ui, "You have no production buildings yet. Open BUILD and construct a Mill, Bakery, Dairy, Creamery, Sawmill, Feed Factory, Oil Mill, Packaging Centre or Winery.", 54f, 170f, 490f, ClMuted, 0.54f, 4);
            for (int i = 0; i < facilities.Count && i < 9; i++)
            {
                BuildingInstance b = facilities[i]; RecipeDef act = RecipeCatalog.Get(b.ActiveRecipeId);
                float ry = 158f + i * 50f; bool sel = b.Id == w.SelectedBuildingId, hover = Hover(48f, ry, 512f, 44f);
                ui.Rect(48f, ry, 512f, 44f, new Color(12, 20, 12, sel ? (int)238 : 204));
                if (sel || hover) ui.Outline(48f, ry, 512f, 44f, 1.5f, sel ? ClAccent : A(ClBorder, 200));
                Image im = GetImage("Buildings/" + BuildingAssetId(b.Type) + ".bmp");
                if (im != null) ui.Image(im, 54f, ry + 2f, 40f, 40f);
                Label(ui, b.Name + "  Lv " + b.Level + (b.Completed ? string.Empty : " (BUILDING)"), 100f, ry + 4f, sel ? ClAccent : ClText, 0.46f);
                Label(ui, b.Completed ? (act != null ? "Making " + act.Name + " (" + Math.Round(ProductionSystem.ProductionProgress(w, b) * 100) + "%)" : b.AutoProduce ? "Idle / auto-seeking ingredients" : "Idle") : "Construction " + b.BuildProgressHours.ToString("0") + "h left", 100f, ry + 23f, b.Completed ? ClMuted : ClWarn, 0.38f);
                if (hover && _leftPressed) { _leftPressed = false; w.SelectedBuildingId = b.Id; Sfx("Audio/ui_button.wav", 0.28f); }
            }
            if (facilities.Count > 9) Label(ui, "(+" + (facilities.Count - 9) + " more factories)", 54f, 626f, ClMuted, 0.4f);

            UiWidgets.Panel(ui, 590f, 116f, 656f, 554f, Theme, true, true);
            BuildingInstance sb = w.GetBuilding(w.SelectedBuildingId);
            if (sb == null || RecipeCatalog.ForBuilding(sb.Type).Count == 0)
            {
                Label(ui, "SELECT A FACTORY", 610f, 128f, ClAccentSoft, 0.58f);
                DrawWrapped(ui, "Pick a factory on the left to manage recipes and upgrades. Factories automatically start the first recipe they have ingredients for when Auto Produce is enabled.", 610f, 166f, 610f, ClMuted, 0.52f, 4);
                DrawWrapped(ui, "Chains: wheat > flour > bread; flour + bread > packaged goods; milk > butter and cheese; sunflower > oil; grape > wine; wood > planks; corn + wheat > animal feed.", 610f, 250f, 610f, ClText, 0.48f, 5);
            }
            else
            {
                BuildingDef bd = BuildingCatalog.Get(sb.Type);
                Label(ui, sb.Name + "  -  Level " + sb.Level + "  -  Condition " + Pct(sb.Condition), 610f, 128f, ClAccent, 0.6f);
                Label(ui, sb.Completed ? "Operational" : "Under construction: " + sb.BuildProgressHours.ToString("0") + "h remaining", 610f, 154f, sb.Completed ? ClGood : ClWarn, 0.46f);
                Label(ui, "Inputs must be in farm/building storage. Outputs go to first free storage; frozen if full.", 610f, 176f, ClMuted, 0.4f);
                Label(ui, "Storage " + (sb.Storage != null ? sb.Storage.UsedKg.ToString("0") + "/" + sb.Storage.CapacityKg.ToString("0") + " kg" : "n/a") + "   Produced batches " + sb.ProducedCount + "   Auto " + (sb.AutoProduce ? "ON" : "OFF"), 610f, 198f, ClMuted, 0.42f);
                if (sb.Completed && (sb.ActiveRecipeId ?? string.Empty).Length > 0)
                {
                    RecipeDef act = RecipeCatalog.Get(sb.ActiveRecipeId);
                    DrawBar(ui, 610f, 226f, 616f, 10f, ProductionSystem.ProductionProgress(w, sb), ClAccentSoft);
                    Label(ui, "Active: " + (act != null ? act.Name : sb.ActiveRecipeId) + "  " + Math.Round(ProductionSystem.ProductionProgress(w, sb) * 100) + "%", 610f, 242f, ClText, 0.44f);
                    if (Button(ui, 610f, 268f, 190f, 28f, "CANCEL BATCH", false, true, 0.42f)) { ProductionSystem.CancelProduction(w, sb, out string cm); FinishQuick(true, cm, "Audio/ui_button.wav"); }
                }
                List<RecipeDef> recipes = RecipeCatalog.ForBuilding(sb.Type);
                float ry2 = 300f;
                for (int i = 0; i < recipes.Count; i++)
                {
                    RecipeDef r = recipes[i];
                    string inputs = string.Join(", ", r.Inputs.Select(kv => kv.Value.ToString("0.#") + " " + (ProductCatalog.Get(kv.Key)?.Name ?? kv.Key)));
                    string outputs = string.Join(", ", r.Outputs.Select(kv => kv.Value.ToString("0.#") + " " + (ProductCatalog.Get(kv.Key)?.Name ?? kv.Key)));
                    ui.Rect(608f, ry2, 620f, 76f, new Color(12, 20, 12, 232));
                    Label(ui, r.Name + "  (" + r.Hours + "h, " + Money(r.CostPerBatch) + " cost)", 620f, ry2 + 6f, ClText, 0.46f);
                    Label(ui, "In: " + inputs + "  ->  Out: " + outputs, 620f, ry2 + 27f, ClMuted, 0.4f);
                    bool can = ProductionSystem.CanStart(w, sb, r, out string reason);
                    Label(ui, can ? "Ready to start" : reason, 620f, ry2 + 48f, can ? ClGood : ClWarn, 0.38f);
                    if (Button(ui, 1128f, ry2 + 18f, 90f, 36f, "START", true, can, 0.44f)) StartRecipeForBuilding(sb, r.Id);
                    ry2 += 82f;
                }
                if (Button(ui, 610f, 624f, 200f, 34f, "UPGRADE Lv" + (sb.Level + 1) + " (" + Money(bd.Cost * 0.55 * sb.Level) + ")", false, sb.Completed && sb.Level < 3, 0.42f)) UpgradeBuilding(sb);
                if (Button(ui, 822f, 624f, 180f, 34f, "AUTO " + (sb.AutoProduce ? "ON" : "OFF"), sb.AutoProduce, true, 0.42f)) { sb.AutoProduce = !sb.AutoProduce; ShowToast("Auto produce " + (sb.AutoProduce ? "enabled." : "disabled."), ClMuted, 1.4f); }
            }
            if (Button(ui, 34f, 680f, 160f, 30f, "BACK TO FARM", true, true, 0.48f)) GoToScreen(FarmScreen.Game);
            if (Button(ui, 208f, 680f, 160f, 30f, "BUILD FACTORY", false, true, 0.48f)) GoToScreen(FarmScreen.BuildMode);
        }

        /// <summary>
        /// Draws the workers using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWorkers(UiBatch ui)
        {
            FarmWorld w = _game.World;
            if (w == null) { GoToScreen(FarmScreen.MainMenu); return; }
            DrawBackground(ui, "Backgrounds/bg_farm_summer.bmp", 174);
            DrawHeader(ui, "WORKERS", "Hire employees, pay daily salaries and assign automated field, livestock, logistics, repair and production jobs.");
            if (w.Workers.Count == 0) WorkerSystem.GenerateCandidates(w);
            _ui.WorkerSelected = Math.Max(0, Math.Min(w.Workers.Count - 1, _ui.WorkerSelected));
            UiWidgets.Panel(ui, 34f, 116f, 560f, 554f, Theme, true, true);
            Label(ui, "WORKFORCE - " + w.Workers.Count(x => x.Hired) + " hired / " + w.Workers.Count + " candidates", 54f, 128f, ClAccentSoft, 0.58f);
            for (int i = 0; i < w.Workers.Count && i < 8; i++)
            {
                Worker wk = w.Workers[i]; float ry = 158f + i * 58f;
                bool sel = i == _ui.WorkerSelected, hover = Hover(48f, ry, 532f, 52f);
                ui.Rect(48f, ry, 532f, 52f, new Color(12, 20, 12, sel ? (int)238 : 204));
                if (sel || hover) ui.Outline(48f, ry, 532f, 52f, 1.5f, sel ? ClAccent : A(ClBorder, 200));
                Label(ui, wk.Name + (wk.Hired ? "  [HIRED]" : "  [CANDIDATE]"), 60f, ry + 5f, sel ? ClAccent : wk.Hired ? ClGood : ClText, 0.48f);
                Label(ui, wk.Role + "  -  skill " + Pct(wk.Skill) + "  precision " + Pct(wk.Precision) + "  salary " + Money(wk.SalaryPerDay) + "/day", 60f, ry + 25f, ClMuted, 0.4f);
                Label(ui, wk.Busy ? "Busy: " + wk.Job + " " + Math.Min(100, (int)(wk.JobProgressHours / Math.Max(0.1f, wk.JobDurationHours) * 100)) + "%" : (wk.Hired ? "Idle - fatigue " + Pct(wk.Fatigue) : wk.Specialty), 60f, ry + 42f, wk.Busy ? ClWarn : ClMuted, 0.36f);
                if (hover && _leftPressed) { _leftPressed = false; _ui.WorkerSelected = i; Sfx("Audio/ui_button.wav", 0.28f); }
            }
            Label(ui, "Role capability: Administrator can cover any role; Tractors do field prep/seeding/fertilizing/spraying;", 54f, 640f, ClMuted, 0.38f);
            Label(ui, "Harvesters harvest with compatible machines; Herders feed/water/clean; Mechanics repair; Drivers sell stock.", 54f, 658f, ClMuted, 0.38f);

            UiWidgets.Panel(ui, 610f, 116f, 636f, 554f, Theme, true, true);
            if (w.Workers.Count > 0)
            {
                Worker wk = w.Workers[_ui.WorkerSelected];
                Label(ui, wk.Name, 630f, 128f, ClAccent, 0.82f);
                Label(ui, wk.Role + "  -  Specialty: " + wk.Specialty, 630f, 162f, ClMuted, 0.48f);
                string[,] rows =
                {
                    { "Status", wk.Hired ? (wk.Busy ? "Working: " + wk.Job : "Hired - idle") : "Candidate (not hired)" },
                    { "Salary", Money(wk.SalaryPerDay) + " per day" }, { "Skill", Pct(wk.Skill) }, { "Precision", Pct(wk.Precision) },
                    { "Experience", wk.Experience.ToString("0.0") }, { "Fatigue", Pct(wk.Fatigue) + (wk.Fatigue > 0.85f ? " (exhausted)" : string.Empty) },
                    { "Current job", wk.Busy ? wk.Job + " on parcel #" + wk.JobParcelId : "none" },
                    { "Job progress", wk.Busy ? Math.Round(Math.Min(1f, wk.JobProgressHours / Math.Max(0.1f, wk.JobDurationHours)) * 100) + "%" : "-" }
                };
                for (int i = 0; i < rows.GetLength(0); i++)
                {
                    float ry = 194f + i * 27f; ui.Rect(628f, ry, 598f, 24f, new Color(12, 20, 12, 230));
                    Label(ui, rows[i, 0], 638f, ry + 4f, ClMuted, 0.44f); Label(ui, rows[i, 1], 1216f, ry + 4f, ClText, 0.44f, UiTextAlign.Right);
                }
                if (!wk.Hired)
                {
                    if (Button(ui, 628f, 430f, 290f, 42f, "HIRE  (" + Money(wk.SalaryPerDay * 2) + " fee)", true, w.Money >= wk.SalaryPerDay * 2, 0.54f)) HireWorker(wk);
                }
                else
                {
                    if (Button(ui, 628f, 430f, 290f, 42f, "ASSIGN AUTO TASK", true, !wk.Busy, 0.54f)) AssignAutoJob(wk);
                    if (Button(ui, 930f, 430f, 296f, 42f, "LET GO  (severance)", false, true, 0.46f)) FireWorker(wk);
                }
                DrawWrapped(ui, "Auto task picks the most useful valid job for this role: unploughed field for tractor operators, ready crop + compatible harvester, feed for herders, lowest-condition vehicle for mechanics, sellable stock for drivers and available recipes for production managers. Jobs advance in game time and consume fuel and wear.", 628f, 490f, 598f, ClMuted, 0.44f, 5);
                Label(ui, "Daily payroll: " + Money(w.Workers.Where(x => x.Hired).Sum(x => x.SalaryPerDay)) + "  -  paid automatically at each new day.", 630f, 612f, ClText, 0.44f);
            }
            if (Button(ui, 34f, 680f, 160f, 30f, "BACK TO FARM", true, true, 0.48f)) GoToScreen(FarmScreen.Game);
        }

        /// <summary>
        /// Draws the contracts using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawContracts(UiBatch ui)
        {
            FarmWorld w = _game.World;
            if (w == null) { GoToScreen(FarmScreen.MainMenu); return; }
            DrawBackground(ui, "Backgrounds/bg_farm_autumn.bmp", 174);
            DrawHeader(ui, "CONTRACTS & MISSIONS", "Deliver real stored goods to supply contracts before the deadline, or complete valley missions for rewards.");
            if (Button(ui, 42f, 74f, 190f, 32f, "SUPPLY CONTRACTS", _ui.ContractsTab == 0, true, 0.48f)) _ui.ContractsTab = 0;
            if (Button(ui, 240f, 74f, 160f, 32f, "MISSIONS", _ui.ContractsTab == 1, true, 0.48f)) _ui.ContractsTab = 1;
            if (_ui.ContractsTab == 0)
            {
                if (w.Contracts.Count == 0) EconomySystem.GenerateContracts(w, 3);
                _ui.ContractSelected = Math.Max(0, Math.Min(w.Contracts.Count - 1, _ui.ContractSelected));
                UiWidgets.Panel(ui, 34f, 116f, 610f, 554f, Theme, true, true);
                Label(ui, "CONTRACTS", 54f, 128f, ClAccentSoft, 0.58f);
                for (int i = 0; i < w.Contracts.Count && i < 9; i++)
                {
                    SupplyContract c = w.Contracts[i]; float ry = 158f + i * 52f;
                    bool sel = i == _ui.ContractSelected, hover = Hover(48f, ry, 582f, 46f);
                    ui.Rect(48f, ry, 582f, 46f, new Color(12, 20, 12, sel ? (int)238 : 204));
                    if (sel || hover) ui.Outline(48f, ry, 582f, 46f, 1.5f, sel ? ClAccent : A(ClBorder, 200));
                    Color sc = c.Status == ContractStatus.Active ? ClGood : c.Status == ContractStatus.Completed ? ClAccent : c.Status == ContractStatus.Failed ? ClBad : ClWarn;
                    Label(ui, (ProductCatalog.Get(c.ProductId)?.Name ?? c.ProductId) + "  x" + c.Quantity.ToString("0") + "  -  " + c.Status, 60f, ry + 5f, sel ? ClAccent : ClText, 0.48f);
                    Label(ui, BuyerCatalog.Get(c.BuyerId).Name + "  -  " + Money2(c.PricePerUnit) + "/unit  -  deadline day " + c.DeadlineDay + "  -  delivered " + c.Delivered.ToString("0"), 60f, ry + 25f, ClMuted, 0.38f);
                    UiWidgets.Chip(ui, 542f, ry + 10f, 78f, 24f, c.Status.ToString().ToUpperInvariant(), Theme, sc, 0.32f);
                    if (hover && _leftPressed) { _leftPressed = false; _ui.ContractSelected = i; Sfx("Audio/ui_button.wav", 0.28f); }
                }
                UiWidgets.Panel(ui, 664f, 116f, 582f, 554f, Theme, true, true);
                SupplyContract sc2 = w.Contracts.Count > 0 ? w.Contracts[_ui.ContractSelected] : null;
                if (sc2 != null)
                {
                    ProductDef pd = ProductCatalog.Get(sc2.ProductId);
                    Label(ui, (pd?.Name ?? sc2.ProductId) + " supply contract", 684f, 128f, ClAccent, 0.72f);
                    Label(ui, "Buyer: " + BuyerCatalog.Get(sc2.BuyerId).Name + "   Status: " + sc2.Status, 684f, 162f, ClMuted, 0.48f);
                    Label(ui, "Quantity: " + sc2.Quantity.ToString("0") + "   Delivered: " + sc2.Delivered.ToString("0") + "   Remaining: " + Math.Max(0, sc2.Quantity - sc2.Delivered).ToString("0"), 684f, 186f, ClText, 0.5f);
                    Label(ui, "Price: " + Money2(sc2.PricePerUnit) + "/unit   Completion bonus: " + Money(sc2.Bonus), 684f, 212f, ClGood, 0.5f);
                    Label(ui, "Deadline: day " + sc2.DeadlineDay + " (today day " + w.Time.Day + ")   Late penalty: " + Money(sc2.Penalty), 684f, 238f, ClWarn, 0.48f);
                    Label(ui, "Stock on farm: " + StorageHelper.TotalAmount(w, sc2.ProductId).ToString("0.0") + " units", 684f, 264f, ClText, 0.5f);
                    Label(ui, "Contract deliveries consume goods from storage and pay immediately on delivery.", 684f, 292f, ClMuted, 0.42f);
                    if (sc2.Status == ContractStatus.Offered)
                    {
                        if (Button(ui, 684f, 332f, 250f, 44f, "ACCEPT CONTRACT", true, true, 0.56f)) { bool ok = EconomySystem.AcceptContract(w, sc2.Id, out string m); FinishQuick(ok, m, ok ? "Audio/ui_button.wav" : "Audio/error.wav"); }
                    }
                    else if (sc2.Status == ContractStatus.Active)
                    {
                        if (Button(ui, 684f, 332f, 250f, 44f, "DELIVER 25", true, w.Time.Day <= sc2.DeadlineDay, 0.52f)) { bool ok = EconomySystem.DeliverContract(w, sc2.Id, 25, out string m); FinishQuick(ok, m, ok ? "Audio/sell.wav" : "Audio/error.wav"); }
                        if (Button(ui, 946f, 332f, 278f, 44f, "DELIVER ALL REMAINING", false, w.Time.Day <= sc2.DeadlineDay, 0.48f)) { bool ok = EconomySystem.DeliverContract(w, sc2.Id, Math.Max(0, sc2.Quantity - sc2.Delivered), out string m); FinishQuick(ok, m, ok ? "Audio/sell.wav" : "Audio/error.wav"); }
                        DrawWrapped(ui, "Deliver before day " + sc2.DeadlineDay + ". If the deadline passes the contract fails and the penalty is charged automatically plus reputation loss.", 684f, 398f, 540f, ClMuted, 0.44f, 3);
                    }
                    else DrawWrapped(ui, sc2.Status == ContractStatus.Completed ? "This contract is complete. New contracts appear as the market refreshes." : "This contract has ended. Check back for fresh offers.", 684f, 332f, 540f, ClMuted, 0.5f, 3);
                    Label(ui, "Completed contracts: " + w.CompletedContracts + "   Reputation: " + Math.Round(w.Reputation), 684f, 618f, ClMuted, 0.46f);
                }
            }
            else
            {
                if (w.Missions.Count == 0) EconomySystem.GenerateMissions(w);
                UiWidgets.Panel(ui, 34f, 116f, 1212f, 554f, Theme, true, true);
                Label(ui, "VALLEY MISSIONS", 54f, 128f, ClAccentSoft, 0.58f);
                for (int i = 0; i < w.Missions.Count && i < 7; i++)
                {
                    MissionDef m = w.Missions[i]; float ry = 158f + i * 68f;
                    ui.Rect(48f, ry, 1184f, 60f, new Color(12, 20, 12, m.Completed ? (int)238 : 208));
                    ui.Rect(48f, ry, 4f, 60f, m.Completed ? ClGood : m.Failed ? ClBad : m.Accepted ? ClAccent : ClWarn);
                    Label(ui, m.Title + (m.Completed ? "  [COMPLETED]" : m.Failed ? "  [FAILED]" : m.Accepted ? "  [ACCEPTED]" : "  [AVAILABLE]"), 64f, ry + 5f, m.Completed ? ClGood : m.Failed ? ClBad : ClAccent, 0.5f);
                    DrawWrapped(ui, m.Description, 64f, ry + 27f, 760f, ClMuted, 0.4f, 2);
                    Label(ui, "Reward " + Money(m.Reward) + "  -  deadline day " + m.DeadlineDay + "  -  progress " + Math.Min(m.Target, m.Progress).ToString("0") + "/" + m.Target.ToString("0"), 846f, ry + 10f, ClText, 0.42f);
                    if (!m.Accepted && !m.Completed && !m.Failed)
                    {
                        if (Button(ui, 1084f, ry + 12f, 136f, 36f, "ACCEPT", true, true, 0.46f)) { bool ok = EconomySystem.AcceptMission(w, m.Id, out string msg); FinishQuick(ok, msg, ok ? "Audio/ui_button.wav" : "Audio/error.wav"); }
                    }
                    else if (m.Accepted && !m.Completed && !m.Failed)
                    {
                        EconomySystem.UpdateMissions(w);
                        if (Button(ui, 1084f, ry + 12f, 136f, 36f, "CLAIM", true, m.Progress + 0.001f >= m.Target, 0.46f)) { bool ok = EconomySystem.ClaimMission(w, m.Id, out string msg); FinishQuick(ok, msg, ok ? "Audio/win.wav" : "Audio/error.wav"); }
                    }
                }
                Label(ui, "Missions track real farm activity: harvested units, product sales, livestock ownership, contracts, prepared seedbeds and liquid assets.", 54f, 642f, ClMuted, 0.42f);
            }
            if (Button(ui, 34f, 680f, 160f, 30f, "BACK TO FARM", true, true, 0.48f)) GoToScreen(FarmScreen.Game);
        }

        /// <summary>
        /// Draws the statistics using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawStatistics(UiBatch ui)
        {
            FarmWorld w = _game.World;
            if (w == null) { GoToScreen(FarmScreen.MainMenu); return; }
            DrawBackground(ui, "Backgrounds/bg_farm_winter.bmp", 176);
            DrawHeader(ui, "FARM STATISTICS", "Complete record of finances, production, assets, workforce, market and recent ledger entries.");
            UiWidgets.Panel(ui, 34f, 116f, 392f, 554f, Theme, true, true);
            UiWidgets.Panel(ui, 438f, 116f, 392f, 554f, Theme, true, true);
            UiWidgets.Panel(ui, 842f, 116f, 404f, 554f, Theme, true, true);
            float x = 54f, y = 128f;
            Label(ui, "FINANCES & FARM", x, y, ClAccentSoft, 0.58f); y += 26f;
            string[,] left =
            {
                { "Farm", w.FarmName }, { "Mode", w.Mode.ToString() }, { "Farm level", w.FarmLevel.ToString(Inv) },
                { "Date", "Year " + w.Time.Year + ", " + TimeWeatherSystem.SeasonNames[(int)w.Time.Season] + " day " + w.Time.Day },
                { "Play time", w.PlaytimeHours.ToString("0.00", Inv) + " h  (" + _realGameHours.ToString("0.0", Inv) + " simulated)" },
                { "Cash", Money(w.Money) }, { "Net worth", Money(w.NetWorth()) }, { "Starting cash", Money(w.StartingMoney) },
                { "Total income", Money(w.TotalIncome) }, { "Total expenses", Money(w.TotalExpenses) }, { "Net profit", Money(w.NetProfit) },
                { "Loan balance", Money(w.LoanBalance) }, { "Annual interest", (w.LoanRate * 100).ToString("0.0", Inv) + "%" },
                { "Taxes paid", Money(w.TotalTaxesPaid) }, { "Reputation", Math.Round(w.Reputation) + "/100" }, { "Organic score", Pct((float)w.OrganicScore) + (w.OrganicCertified ? " certified" : string.Empty) }
            };
            for (int i = 0; i < left.GetLength(0); i++)
            {
                float ry = y + i * 26f; ui.Rect(x, ry, 352f, 22f, new Color(12, 20, 12, 230));
                Label(ui, left[i, 0], x + 8f, ry + 3f, ClMuted, 0.42f); Label(ui, left[i, 1], x + 344f, ry + 3f, ClText, 0.42f, UiTextAlign.Right);
            }
            float x2 = 458f, y2 = 128f;
            Label(ui, "PRODUCTION & ASSETS", x2, y2, ClAccentSoft, 0.58f); y2 += 26f;
            int parcels = w.Parcels.Count(p => CropSystem.IsOwned(p));
            int animalBld = w.Buildings.Count(b => BuildingCatalog.Get(b.Type).AnimalCapacity > 0);
            string[,] mid =
            {
                { "Parcels owned", parcels + " / " + w.Parcels.Count }, { "Buildings", w.Buildings.Count + " (" + animalBld + " livestock)" },
                { "Vehicles", w.Vehicles.Count.ToString(Inv) }, { "Implements", w.Implements.Count.ToString(Inv) },
                { "Animals", w.Animals.Count.ToString(Inv) }, { "Workers hired", w.Workers.Count(x => x.Hired) + " / " + w.Workers.Count },
                { "Total harvested", w.TotalHarvestedUnits + " units" }, { "Total trades", w.TotalTrades.ToString(Inv) },
                { "Contracts completed", w.CompletedContracts.ToString(Inv) }, { "Missions completed", w.CompletedMissions.ToString(Inv) },
                { "Storage used (farm)", w.FarmStorage.UsedKg.ToString("0") + " kg" }, { "Free storage (all)", ProductionSystem.FreeStorageKg(w).ToString("0") + " kg" },
                { "Water reserve", w.WaterReserve.ToString("0") + " / " + w.WaterCapacity.ToString("0") + " L" }, { "Fuel reserve", w.FuelReserve.ToString("0") + " L" },
                { "Energy used", w.EnergyUsed.ToString("0.0", Inv) + " kWh" }, { "Simulation hours", w.SimulationHours.ToString("0") + " h" }
            };
            for (int i = 0; i < mid.GetLength(0); i++)
            {
                float ry = y2 + i * 26f; ui.Rect(x2, ry, 352f, 22f, new Color(12, 20, 12, 230));
                Label(ui, mid[i, 0], x2 + 8f, ry + 3f, ClMuted, 0.42f); Label(ui, mid[i, 1], x2 + 344f, ry + 3f, ClText, 0.42f, UiTextAlign.Right);
            }
            float x3 = 862f, y3 = 128f;
            Label(ui, "TOP STORED GOODS", x3, y3, ClAccentSoft, 0.58f); y3 += 26f;
            List<KeyValuePair<string, double>> stock = w.FarmStorage.Contents.OrderByDescending(kv => kv.Value).Take(6).ToList();
            if (stock.Count == 0) Label(ui, "Warehouse is empty.", x3, y3, ClMuted, 0.42f);
            for (int i = 0; i < stock.Count; i++)
            {
                float ry = y3 + i * 24f;
                Label(ui, ProductCatalog.Get(stock[i].Key)?.Name ?? stock[i].Key, x3, ry, ClMuted, 0.42f);
                Label(ui, stock[i].Value.ToString("0.0") + " units", x3 + 364f, ry, ClText, 0.42f, UiTextAlign.Right);
            }
            float ly = y3 + Math.Max(1, stock.Count) * 24f + 14f;
            Label(ui, "RECENT LEDGER", x3, ly, ClAccentSoft, 0.58f); ly += 24f;
            for (int i = w.Ledger.Count - 1; i >= 0 && ly < 590f; i--)
            {
                LedgerEntry e = w.Ledger[i];
                ui.Rect(x3, ly, 364f, 22f, new Color(12, 20, 12, 228));
                Label(ui, "D" + e.Day + " " + e.Category + " - " + e.Description, x3 + 6f, ly + 3f, ClMuted, 0.34f);
                Label(ui, (e.Amount >= 0 ? "+" : "") + e.Amount.ToString("0"), x3 + 358f, ly + 3f, e.Amount >= 0 ? ClGood : ClBad, 0.36f, UiTextAlign.Right);
                ly += 24f;
            }
            float my = 592f; Label(ui, "MARKET NEWS", x3, my, ClAccentSoft, 0.5f); my += 20f;
            for (int i = w.Market.News.Count - 1; i >= 0 && my < 656f; i--) { Label(ui, "- " + w.Market.News[i], x3, my, ClMuted, 0.36f); my += 17f; }
            if (Button(ui, 34f, 680f, 160f, 30f, "BACK TO FARM", true, true, 0.48f)) GoToScreen(FarmScreen.Game);
            if (Button(ui, 208f, 680f, 170f, 30f, "MANAGEMENT", false, true, 0.48f)) GoToScreen(FarmScreen.Management);
        }
    }
}
