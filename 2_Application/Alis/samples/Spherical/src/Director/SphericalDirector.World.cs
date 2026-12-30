// --------------------------------------------------------------------------
//  File:SphericalDirector.World.cs
//  Alis: SPHERICAL - textured level renderer, spheres, mechanisms, hazards, particles, HUD, editor canvas and world drawing
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Spherical
{
    /// <summary>
    /// The spherical view
    /// </summary>
    internal struct SphericalView
    {
        /// <summary>
        /// The zoom
        /// </summary>
        public float X, Y, W, H, CamX, CamY, Zoom;
        /// <summary>
        /// Initializes a new instance of the <see cref="SphericalView"/> class
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="camX">The cam</param>
        /// <param name="camY">The cam</param>
        /// <param name="zoom">The zoom</param>
        public SphericalView(float x, float y, float w, float h, float camX, float camY, float zoom) { X = x; Y = y; W = w; H = h; CamX = camX; CamY = camY; Zoom = zoom; }
        /// <summary>
        /// Sxes the wx
        /// </summary>
        /// <param name="wx">The wx</param>
        /// <returns>The float</returns>
        public float SX(float wx) => X + (wx - CamX) * Zoom;
        /// <summary>
        /// Sys the wy
        /// </summary>
        /// <param name="wy">The wy</param>
        /// <returns>The float</returns>
        public float SY(float wy) => Y + (wy - CamY) * Zoom;
        /// <summary>
        /// Sws the w
        /// </summary>
        /// <param name="w">The </param>
        /// <returns>The float</returns>
        public float SW(float w) => w * Zoom;
        /// <summary>
        /// Shes the h
        /// </summary>
        /// <param name="h">The </param>
        /// <returns>The float</returns>
        public float SH(float h) => h * Zoom;
        /// <summary>
        /// Ins the view using the specified wx
        /// </summary>
        /// <param name="wx">The wx</param>
        /// <param name="wy">The wy</param>
        /// <param name="margin">The margin</param>
        /// <returns>The bool</returns>
        public bool InView(float wx, float wy, float margin = 80f) => wx >= CamX - margin / Zoom && wx <= CamX + W / Zoom + margin / Zoom && wy >= CamY - margin / Zoom && wy <= CamY + H / Zoom + margin / Zoom;
    }

    /// <summary>
    /// The spherical director class
    /// </summary>
    public sealed partial class SphericalDirector
    {
        /// <summary>
        /// The material names
        /// </summary>
        private static readonly string[] MaterialNames = { "stone", "metal", "ice", "rubber", "wood", "sand", "crystal", "magnetic", "gel", "adhesive" };

        /// <summary>
        /// Mats the color using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <returns>The color</returns>
        private static Color MatColor(MaterialType m)
        {
            switch (m)
            {
                case MaterialType.Metal: return new Color(104, 118, 132, 255);
                case MaterialType.Ice: return new Color(152, 214, 236, 255);
                case MaterialType.Rubber: return new Color(196, 74, 92, 255);
                case MaterialType.Wood: return new Color(146, 104, 62, 255);
                case MaterialType.Sand: return new Color(198, 172, 112, 255);
                case MaterialType.Crystal: return new Color(176, 132, 224, 255);
                case MaterialType.Magnetic: return new Color(136, 104, 202, 255);
                case MaterialType.Gel: return new Color(88, 206, 164, 255);
                case MaterialType.Adhesive: return new Color(186, 128, 72, 255);
                default: return new Color(108, 112, 118, 255);
            }
        }

        /// <summary>
        /// Draws the game screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGameScreen(UiBatch ui)
        {
            LevelRuntime rt = _game.Runtime;
            SphericalLevelDef data = _game.LevelDef;
            if (rt == null || data == null) return;
            SphericalView view = new SphericalView(0f, 0f, DesignW, DesignH, _cameraX, _cameraY, _cameraZoom);
            float shakeX = 0f, shakeY = 0f;
            if (_config.Settings.Controls.ScreenShake && _game.Shake > 0.05f)
            {
                shakeX = (float)Math.Sin(_time * 73f) * _game.Shake;
                shakeY = (float)Math.Cos(_time * 59f) * _game.Shake * 0.7f;
            }
            view.X += shakeX; view.Y += shakeY;
            DrawWorldView(ui, rt, view, data, false);
            DrawHud(ui, rt, data);
            if (_game.State == PlayState.Paused) DrawPauseOverlay(ui);
            else if (_game.State == PlayState.Completed) DrawCompleteOverlay(ui);
            else if (_game.State == PlayState.Failed) DrawFailedOverlay(ui);
        }

        /// <summary>
        /// Draws the world view using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rt">The rt</param>
        /// <param name="v">The </param>
        /// <param name="data">The data</param>
        /// <param name="editorCanvas">The editor canvas</param>
        private void DrawWorldView(UiBatch ui, LevelRuntime rt, SphericalView v, SphericalLevelDef data, bool editorCanvas)
        {
            if (!editorCanvas)
            {
                Image bg = GetImage(LevelCatalog.WorldBackground(data.Theme));
                if (bg != null) ui.BackgroundImage(bg, 0f, 0f, DesignW, DesignH);
                else ui.Rect(0f, 0f, DesignW, DesignH, new Color(12, 18, 30, 255));
                ui.Rect(0f, 0f, DesignW, DesignH, new Color(6, 10, 18, 84));
            }
            else
            {
                ui.Rect(v.X, v.Y, v.W, v.H, new Color(8, 12, 20, 255));
            }
            float worldLeft = v.CamX, worldTop = v.CamY, worldRight = v.CamX + v.W / v.Zoom, worldBottom = v.CamY + v.H / v.Zoom;
            // Distant theme horizon / parallax layer.
            if (!editorCanvas)
            {
                Color haze = data.Theme == WorldTheme.FrozenDomain ? new Color(154, 210, 238, 35) : data.Theme == WorldTheme.IndustrialComplex ? new Color(255, 150, 80, 24) : data.Theme == WorldTheme.MagneticLab ? new Color(176, 120, 255, 30) : data.Theme == WorldTheme.GravityCore ? new Color(96, 220, 236, 30) : new Color(184, 226, 146, 28);
                ui.Rect(0f, 0f, DesignW, DesignH, haze);
            }
            // Subtle background grid for editor canvas.
            if (editorCanvas)
            {
                LevelEditor ed = Editor;
                float grid = Math.Max(8f, ed.GridSize) * ed.Zoom;
                float gx0 = v.X - ((v.CamX % ed.GridSize + ed.GridSize) % ed.GridSize) * ed.Zoom;
                float gy0 = v.Y - ((v.CamY % ed.GridSize + ed.GridSize) % ed.GridSize) * ed.Zoom;
                if (grid >= 8f)
                {
                    for (float x = gx0; x <= v.X + v.W; x += grid) if (x >= v.X) ui.Line(x, v.Y, x, v.Y + v.H, 1f, new Color(54, 74, 98, 80));
                    for (float y = gy0; y <= v.Y + v.H; y += grid) if (y >= v.Y) ui.Line(v.X, y, v.X + v.W, y, 1f, new Color(54, 74, 98, 80));
                }
                // Level bounds outline.
                ui.Outline(v.SX(0f), v.SY(0f), v.SW(data.Width), v.SH(data.Height), 1.5f, new Color(255, 196, 92, 150));
            }
            // Gravity zones tint & arrows.
            for (int i = 0; i < data.GravityZones.Count; i++)
            {
                GravityZoneDef z = data.GravityZones[i];
                float sx = v.SX(z.X), sy = v.SY(z.Y), sw = v.SW(z.Width), sh = v.SH(z.Height);
                Color zc = GravityTint(z.Mode);
                ui.Rect(sx, sy, sw, sh, new Color((int)zc.R, (int)zc.G, (int)zc.B, 26));
                ui.Outline(sx, sy, sw, sh, 2f, new Color((int)zc.R, (int)zc.G, (int)zc.B, 150));
                for (int k = 0; k < 9; k++)
                {
                    float px = sx + 16f + (k * 73f + _time * 24f) % Math.Max(20f, sw - 28f);
                    float py = sy + 18f + (k * 47f + _time * 18f) % Math.Max(20f, sh - 36f);
                    ui.Rect(px - 3f, py - 1.5f, 6f, 3f, new Color((int)zc.R, (int)zc.G, (int)zc.B, 110));
                }
                ui.Text(GravityLabel(z.Mode), sx + 8f, sy + 6f, new Color((int)zc.R, (int)zc.G, (int)zc.B, 185), 0.48f);
            }
            // Static platforms.
            for (int i = 0; i < rt.Platforms.Count; i++)
            {
                RuntimePlatform rp = rt.Platforms[i];
                PlatformDef d = rp.Def;
                if (rp.Broken || rp.Melted || d.Tag == "energy_barrier" || !v.InView(d.X, d.Y, Math.Max(d.Width, d.Height) * 0.5f + 50f)) continue;
                float sx = v.SX(d.X), sy = v.SY(d.Y);
                if (d.Tag == "ramp") DrawPlatformShape(ui, d.X, d.Y, d.Width, d.Height, d.Rotation, d.Material, v, d.Breakable);
                else DrawPlatformShape(ui, d.X, d.Y, d.Width, d.Height, d.Rotation, d.Material, v, d.Breakable);
            }
            // Energy barriers.
            for (int i = 0; i < rt.EnergyBarriers.Count; i++)
            {
                PhysicsBody b = rt.EnergyBarriers[i];
                if (!b.Enabled || !v.InView(b.X, b.Y, 80f)) continue;
                float sx = v.SX(b.X - b.HalfWidth), sy = v.SY(b.Y - b.HalfHeight), sw = v.SW(b.HalfWidth * 2f), sh = v.SH(b.HalfHeight * 2f);
                float pulse = 0.65f + 0.35f * (float)Math.Sin(_time * 6f);
                ui.Rect(sx, sy, sw, sh, new Color(86, 232, 255, (int)(72 * pulse)));
                ui.Outline(sx, sy, sw, sh, 2f, new Color(140, 246, 255, (int)(220 * pulse)));
                for (int k = 0; k < 5; k++) { float ly = sy + (k + 0.5f) * sh / 5f + (float)Math.Sin(_time * 5f + k) * 4f; ui.Line(sx + 3f, ly, sx + sw - 3f, ly, 1.5f, new Color(210, 252, 255, 170)); }
                ui.Text("ENERGY", sx + sw * 0.5f, sy - 15f, new Color(150, 240, 255, 200), 0.44f, UiTextAlign.Center);
            }
            // Mechanisms bodies and visuals.
            for (int i = 0; i < rt.Mechanisms.Count; i++) DrawMechanism(ui, rt.Mechanisms[i], v, data);
            // Ropes.
            for (int i = 0; i < rt.Physics.Ropes.Count; i++)
            {
                RopeLink r = rt.Physics.Ropes[i];
                float ax = r.BodyA != null ? r.BodyA.X : r.AnchorAX, ay = r.BodyA != null ? r.BodyA.Y : r.AnchorAY;
                float bx = r.BodyB != null ? r.BodyB.X : r.AnchorBX, by = r.BodyB != null ? r.BodyB.Y : r.AnchorBY;
                ui.Line(v.SX(ax), v.SY(ay), v.SX(bx), v.SY(by), Math.Max(2f, r.Thickness * v.Zoom), new Color(206, 184, 134, 235));
                ui.Line(v.SX(ax), v.SY(ay) + 2f, v.SX(bx), v.SY(by) + 2f, 1.2f, new Color(72, 56, 38, 170));
            }
            // Secrets boundary (editor or glow when inside/found).
            for (int i = 0; i < rt.Secrets.Count; i++)
            {
                RuntimeSecret sec = rt.Secrets[i];
                if (!editorCanvas && !sec.Found) continue;
                float sx = v.SX(sec.Def.X), sy = v.SY(sec.Def.Y), sw = v.SW(sec.Def.Width), sh = v.SH(sec.Def.Height);
                Color sc = sec.Found ? new Color(255, 214, 102, 180) : new Color(150, 220, 255, 150);
                ui.Outline(sx, sy, sw, sh, 1.5f, sc);
                if (sec.Found) ui.Text("SECRET", sx + sw * 0.5f, sy + 6f, sc, 0.46f, UiTextAlign.Center);
            }
            // Pickups, checkpoints and goal.
            for (int i = 0; i < rt.Pickups.Count; i++) DrawPickup(ui, rt.Pickups[i], v);
            for (int i = 0; i < rt.Checkpoints.Count; i++)
            {
                RuntimeCheckpoint cp = rt.Checkpoints[i];
                if (!v.InView(cp.Def.X, cp.Def.Y, 60f)) continue;
                float sx = v.SX(cp.Def.X), sy = v.SY(cp.Def.Y);
                Image img = GetImage("Props/checkpoint.bmp");
                if (img != null) ui.Image(img, sx - 15f * v.Zoom, sy - 32f * v.Zoom, 30f * v.Zoom, 40f * v.Zoom, cp.Reached ? new Color(190, 255, 220, 255) : new Color(210, 220, 230, 230));
                if (cp.Reached) ui.Rect(sx - 16f * v.Zoom, sy + 8f * v.Zoom, 32f * v.Zoom, 3f * v.Zoom, new Color(126, 228, 156, 220));
            }
            DrawGoal(ui, rt, v, data);
            // Hazards.
            for (int i = 0; i < rt.Hazards.Count; i++) DrawHazard(ui, rt.Hazards[i], v);
            // Dynamic objects.
            for (int i = 0; i < rt.Objects.Count; i++) DrawDynamicObject(ui, rt.Objects[i], v);
            // Player sphere.
            if (!editorCanvas || rt.Physics.PlayerBody != null)
            {
                if (rt.Player != null && rt.Player.Body != null) DrawSphere(ui, rt.Player, v, editorCanvas);
            }
            // World-space particles.
            for (int i = 0; i < _particles.Count; i++)
            {
                SphericalParticle p = _particles[i];
                if (!v.InView(p.X, p.Y, 30f)) continue;
                float a = Math.Max(0f, Math.Min(1f, p.Life / Math.Max(0.01f, p.MaxLife)));
                Color c = new Color((int)p.Color.R, (int)p.Color.G, (int)p.Color.B, (int)(p.Color.A * a));
                Image img = GetImage(p.Image);
                float size = p.Size * v.Zoom;
                if (img != null) ui.Image(img, v.SX(p.X) - size * 0.5f, v.SY(p.Y) - size * 0.5f, size, size, c, p.Rotation);
                else ui.Rect(v.SX(p.X) - size * 0.5f, v.SY(p.Y) - size * 0.5f, size, size, c);
            }
        }

        /// <summary>
        /// Gravities the tint using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The color</returns>
        private static Color GravityTint(GravityZoneMode mode)
        {
            switch (mode)
            {
                case GravityZoneMode.Inverted: return new Color(255, 118, 178, 255);
                case GravityZoneMode.Zero: return new Color(144, 214, 255, 255);
                case GravityZoneMode.High: return new Color(255, 152, 102, 255);
                case GravityZoneMode.Low: return new Color(140, 226, 236, 255);
                case GravityZoneMode.Right: return new Color(196, 150, 255, 255);
                case GravityZoneMode.Left: return new Color(255, 196, 108, 255);
                case GravityZoneMode.Custom: return new Color(132, 236, 164, 255);
                default: return new Color(180, 190, 206, 255);
            }
        }

        /// <summary>
        /// Gravities the label using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        private static string GravityLabel(GravityZoneMode mode)
        {
            switch (mode)
            {
                case GravityZoneMode.Inverted: return "INVERTED GRAVITY";
                case GravityZoneMode.Zero: return "ZERO-G";
                case GravityZoneMode.High: return "HIGH-G";
                case GravityZoneMode.Low: return "LOW-G";
                case GravityZoneMode.Right: return "GRAVITY >>";
                case GravityZoneMode.Left: return "<< GRAVITY";
                case GravityZoneMode.Custom: return "CUSTOM FIELD";
                default: return "GRAVITY";
            }
        }

        /// <summary>
        /// Draws the platform shape using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="rotation">The rotation</param>
        /// <param name="mat">The mat</param>
        /// <param name="v">The </param>
        /// <param name="breakable">The breakable</param>
        private void DrawPlatformShape(UiBatch ui, float cx, float cy, float width, float height, float rotation, MaterialType mat, SphericalView v, bool breakable = false)
        {
            float sx = v.SX(cx), sy = v.SY(cy), sw = v.SW(width), sh = v.SH(height);
            float rot = rotation * (float)(180.0 / Math.PI);
            Color baseCol = MatColor(mat);
            if (Math.Abs(rotation) > 0.005f || sh < 6f)
            {
                Image tile = GetImage("Tiles/" + MaterialNames[(int)mat] + ".bmp");
                if (tile != null) ui.Image(tile, sx - sw * 0.5f, sy - sh * 0.5f, sw, Math.Max(4f, sh), null, rot);
                else ui.Rect(sx - sw * 0.5f, sy - sh * 0.5f, sw, Math.Max(4f, sh), baseCol);
                ui.Line(sx - sw * 0.5f, sy - sh * 0.5f, sx + sw * 0.5f, sy - sh * 0.5f, 1.5f, new Color(238, 244, 252, 90));
                return;
            }
            ui.Rect(sx - sw * 0.5f - 3f, sy - sh * 0.5f + 4f, sw + 6f, sh, new Color(0, 0, 0, 72));
            ui.Rect(sx - sw * 0.5f, sy - sh * 0.5f, sw, sh, baseCol);
            Image texture = GetImage("Tiles/" + MaterialNames[(int)mat] + ".bmp");
            if (texture != null)
            {
                int segs = Math.Max(1, Math.Min(12, (int)Math.Ceiling(sw / Math.Max(24f, 56f * v.Zoom))));
                float segW = sw / segs;
                for (int s = 0; s < segs; s++) ui.Image(texture, sx - sw * 0.5f + s * segW, sy - sh * 0.5f, segW + 0.6f, sh);
            }
            ui.Rect(sx - sw * 0.5f, sy - sh * 0.5f, sw, Math.Max(2f, 3f * v.Zoom), new Color(236, 242, 250, 86));
            ui.Rect(sx - sw * 0.5f, sy + sh * 0.5f - Math.Max(2f, 4f * v.Zoom), sw, Math.Max(2f, 4f * v.Zoom), new Color(0, 0, 0, 76));
            ui.Outline(sx - sw * 0.5f, sy - sh * 0.5f, sw, sh, 1f, new Color(0, 0, 0, 120));
            if (mat == MaterialType.Crystal || breakable)
            {
                ui.Line(sx - sw * 0.28f, sy - sh * 0.4f, sx - sw * 0.1f, sy + sh * 0.15f, 1.5f, new Color(246, 232, 255, 160));
                ui.Line(sx + sw * 0.1f, sy - sh * 0.3f, sx + sw * 0.3f, sy + sh * 0.35f, 1.5f, new Color(246, 232, 255, 130));
            }
            if (mat == MaterialType.Gel) ui.Rect(sx - sw * 0.42f, sy - sh * 0.3f, sw * 0.26f, Math.Max(2f, sh * 0.16f), new Color(206, 255, 236, 90));
            if (mat == MaterialType.Magnetic || mat == MaterialType.Metal)
            {
                for (float bx = sx - sw * 0.5f + 12f; bx < sx + sw * 0.5f - 6f; bx += Math.Max(22f, 34f * v.Zoom)) ui.Rect(bx, sy + sh * 0.18f, 3f * v.Zoom, 3f * v.Zoom, new Color(225, 232, 242, 110));
            }
        }

        /// <summary>
        /// Draws the mechanism using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="m">The </param>
        /// <param name="v">The </param>
        /// <param name="data">The data</param>
        private void DrawMechanism(UiBatch ui, RuntimeMechanism m, SphericalView v, SphericalLevelDef data)
        {
            MechanismDef d = m.Def;
            float sx = v.SX(m.X), sy = v.SY(m.Y);
            switch (d.Kind)
            {
                case MechanismKind.PressurePlate:
                {
                    if (!v.InView(d.X, d.Y, 50f)) return;
                    Color c = m.On ? new Color(126, 228, 156, 255) : new Color(160, 176, 196, 230);
                    ui.Rect(sx - v.SW(d.Width) * 0.5f, sy - v.SH(d.Height) * 0.5f + (m.On ? 2f : 0f), v.SW(d.Width), Math.Max(4f, v.SH(d.Height) * 0.6f), new Color(44, 52, 66, 255));
                    ui.Rect(sx - v.SW(d.Width) * 0.5f + 4f, sy - v.SH(d.Height) * 0.5f + (m.On ? 3f : 1f), v.SW(d.Width) - 8f, Math.Max(3f, v.SH(d.Height) * 0.34f), c);
                    ui.Outline(sx - v.SW(d.Width) * 0.5f, sy - v.SH(d.Height) * 0.5f, v.SW(d.Width), v.SH(d.Height), 1.5f, new Color((int)c.R, (int)c.G, (int)c.B, 170));
                    break;
                }
                case MechanismKind.Lever:
                case MechanismKind.TimerSwitch:
                {
                    if (!v.InView(d.X, d.Y, 50f)) return;
                    ui.Rect(sx - 12f * v.Zoom, sy - 6f * v.Zoom, 24f * v.Zoom, 16f * v.Zoom, new Color(56, 64, 78, 255));
                    Color col = m.On ? new Color(126, 228, 156, 255) : new Color(255, 170, 92, 255);
                    float dir = m.On ? -1f : 1f;
                    ui.Line(sx, sy, sx + dir * 14f * v.Zoom, sy - 26f * v.Zoom, 4f * v.Zoom, col);
                    ui.Rect(sx - 4f * v.Zoom, sy - 6f * v.Zoom, 8f * v.Zoom, 8f * v.Zoom, new Color(228, 190, 110, 255));
                    if (d.Kind == MechanismKind.TimerSwitch && m.Timer > 0f)
                    {
                        float frac = Mathf01(m.Timer / Math.Max(0.1f, d.Period));
                        ui.Rect(sx - 20f * v.Zoom, sy - 42f * v.Zoom, 40f * v.Zoom, 4f * v.Zoom, new Color(12, 16, 22, 220));
                        ui.Rect(sx - 20f * v.Zoom, sy - 42f * v.Zoom, 40f * v.Zoom * frac, 4f * v.Zoom, new Color(255, 214, 102, 255));
                    }
                    ui.Text(d.Kind == MechanismKind.TimerSwitch ? "TIMER" : "LEVER", sx, sy + 16f * v.Zoom, col, 0.42f, UiTextAlign.Center);
                    break;
                }
                case MechanismKind.ProximitySensor:
                {
                    if (!v.InView(d.X, d.Y, d.Range + 40f)) return;
                    float pulse = 0.5f + 0.5f * (float)Math.Sin(_time * 5f);
                    ui.Outline(sx - v.SW(d.Range), sy - v.SH(d.Range), v.SW(d.Range * 2f), v.SH(d.Range * 2f), 1.5f, new Color(120, 220, 255, (int)(60 + 80 * pulse)));
                    ui.Rect(sx - 8f * v.Zoom, sy - 8f * v.Zoom, 16f * v.Zoom, 16f * v.Zoom, m.On ? new Color(126, 228, 156, 255) : new Color(112, 132, 160, 255));
                    break;
                }
                case MechanismKind.Door:
                {
                    if (m.Body == null || !v.InView(d.X, d.Y, 80f)) return;
                    float w = v.SW(d.Width), h = v.SH(d.Height);
                    ui.Rect(sx - w * 0.5f - 4f, sy - h * 0.5f - 4f, w + 8f, h + 8f, new Color(28, 36, 48, 200));
                    float open = m.OpenAmount;
                    Color doorTint = m.On ? new Color(126, 228, 156, 255) : new Color(158, 196, 232, 255);
                    Image doorImg = GetImage("Props/door.bmp");
                    float drawH = h * (1f - open * 0.82f);
                    float drawY = sy - h * 0.5f;
                    if (doorImg != null) ui.Image(doorImg, sx - w * 0.5f, drawY, w, Math.Max(4f, drawH), doorTint);
                    else ui.Rect(sx - w * 0.5f, drawY, w, Math.Max(4f, drawH), doorTint);
                    for (int k = 0; k < 3; k++) ui.Rect(sx - w * 0.5f + 2f, sy - h * 0.5f + k * h / 3f + h / 6f, w - 4f, 2f, new Color(20, 28, 38, 110));
                    if (!string.IsNullOrEmpty(d.RequiresChannel)) ui.Text(d.RequiresChannel.ToUpperInvariant(), sx, sy - h * 0.5f - 16f * v.Zoom, new Color((int)doorTint.R, (int)doorTint.G, (int)doorTint.B, 220), 0.42f, UiTextAlign.Center);
                    break;
                }
                case MechanismKind.MovingPlatform:
                case MechanismKind.HydraulicPlatform:
                case MechanismKind.RetractablePlatform:
                case MechanismKind.Piston:
                case MechanismKind.Seesaw:
                case MechanismKind.RotatingPlatform:
                case MechanismKind.BreakablePlatform:
                {
                    if (m.Body == null) return;
                    if (d.Kind == MechanismKind.BreakablePlatform && m.Broken) return;
                    if (d.Kind == MechanismKind.Piston)
                    {
                        ui.Line(v.SX(m.BaseX), v.SY(m.BaseY), v.SX(m.Body.X), v.SY(m.Body.Y), 5f * v.Zoom, new Color(84, 96, 112, 235));
                        ui.Line(v.SX(m.BaseX), v.SY(m.BaseY), v.SX(m.Body.X), v.SY(m.Body.Y), 2f * v.Zoom, new Color(174, 190, 208, 190));
                    }
                    if (d.Kind == MechanismKind.MovingPlatform || d.Kind == MechanismKind.HydraulicPlatform || d.Kind == MechanismKind.RetractablePlatform)
                    {
                        ui.Line(sx, sy, v.SX(m.BaseX + d.MoveX), v.SY(m.BaseY + d.MoveY), 1.5f, new Color(110, 132, 154, 80));
                    }
                    else if (d.Kind == MechanismKind.HydraulicPlatform)
                    {
                        ui.Line(sx, sy, v.SX(m.BaseX), v.SY(m.BaseY), 4f * v.Zoom, new Color(110, 126, 146, 180));
                    }
                    float width = d.Kind == MechanismKind.Seesaw ? d.Width : d.Width;
                    float height = d.Kind == MechanismKind.Piston ? d.Height : d.Height;
                    DrawPlatformShape(ui, m.Body.X, m.Body.Y, width, height, m.Body.Rotation, d.Material, v, d.Kind == MechanismKind.BreakablePlatform);
                    if (d.Kind == MechanismKind.MovingPlatform || d.Kind == MechanismKind.HydraulicPlatform || d.Kind == MechanismKind.RetractablePlatform)
                    {
                        Color ac = new Color(255, 210, 110, 180);
                        float ax = v.SX(m.Body.X), ay = v.SY(m.Body.Y);
                        if (d.Kind == MechanismKind.HydraulicPlatform) ui.Image(GetImage("Props/piston.bmp"), ax - 22f * v.Zoom, ay - 10f * v.Zoom, 44f * v.Zoom, 20f * v.Zoom);
                        else { ui.Rect(ax - 14f * v.Zoom, ay - 2f * v.Zoom, 28f * v.Zoom, 3f * v.Zoom, ac); ui.Rect(ax - 4f * v.Zoom, ay - 6f * v.Zoom, 8f * v.Zoom, 8f * v.Zoom, ac); }
                    }
                    if (d.Kind == MechanismKind.HydraulicPlatform && m.Powered) ui.Text("HYDRAULIC", v.SX(m.Body.X), v.SY(m.Body.Y) - 16f * v.Zoom, new Color(150, 224, 255, 220), 0.42f, UiTextAlign.Center);
                    break;
                }
                case MechanismKind.DisappearingPlatform:
                {
                    if (m.Body == null || !v.InView(m.Body.X, m.Body.Y, 80f)) return;
                    if (!m.Visible)
                    {
                        float ghost = 0.22f + 0.14f * (float)Math.Sin(_time * 14f);
                        ui.Outline(v.SX(m.Body.X - d.Width * 0.5f), v.SY(m.Body.Y - d.Height * 0.5f), v.SW(d.Width), v.SH(d.Height), 2f, new Color(255, 160, 120, (int)(255 * ghost)));
                        return;
                    }
                    DrawPlatformShape(ui, m.Body.X, m.Body.Y, d.Width, d.Height, 0f, d.Material, v);
                    ui.Rect(v.SX(m.Body.X - d.Width * 0.5f), v.SY(m.Body.Y - d.Height * 0.5f) - 3f, v.SW(d.Width), 3f, new Color(255, 184, 104, 190));
                    break;
                }
                case MechanismKind.Spring:
                case MechanismKind.Launcher:
                {
                    if (!v.InView(d.X, d.Y, 50f)) return;
                    float compress = Math.Min(1f, m.Pulse);
                    Image img = GetImage("Props/spring.bmp");
                    float w = v.SW(d.Width), h = v.SH(d.Height) * (1f - compress * 0.35f);
                    if (img != null) ui.Image(img, sx - w * 0.5f, sy - h * 0.5f + compress * v.SH(d.Height) * 0.35f, w, h);
                    else ui.Rect(sx - w * 0.5f, sy - h * 0.5f, w, h, new Color(232, 96, 96, 255));
                    float dx = d.MoveX, dy = d.MoveY; float len = (float)Math.Sqrt(dx * dx + dy * dy); if (len > 0.01f) { dx /= len; dy /= len; }
                    ui.Line(sx, sy - 8f, sx + dx * 22f * v.Zoom, sy - 8f + dy * 22f * v.Zoom, 3f, new Color(255, 224, 138, 220));
                    break;
                }
                case MechanismKind.Fan:
                {
                    if (!v.InView(d.X, d.Y, Math.Max(d.Width, d.Height) * 0.5f + 30f)) return;
                    float x0 = v.SX(d.X - d.Width * 0.5f), y0 = v.SY(d.Y - d.Height * 0.5f), w = v.SW(d.Width), h = v.SH(d.Height);
                    Color fc = m.On ? new Color(130, 214, 242, 70) : new Color(90, 100, 112, 50);
                    ui.Rect(x0, y0, w, h, fc);
                    ui.Outline(x0, y0, w, h, 1.5f, new Color((int)fc.R, (int)fc.G, (int)fc.B, 150));
                    for (int k = 0; k < 4; k++)
                    {
                        float yy = y0 + (k + 0.5f) * h / 4f;
                        float phase = (_time * 80f + k * 40f) % Math.Max(40f, w);
                        ui.Line(x0 + phase, yy, Math.Min(x0 + w, x0 + phase + 38f * v.Zoom), yy, 2f, new Color(196, 232, 246, m.On ? 130 : 50));
                    }
                    float fs = Math.Max(22f, 44f * v.Zoom);
                    Image fanImg = GetImage("Props/fan.bmp");
                    float fx = v.SX(d.X - d.Width * 0.5f) - fs * 0.4f, fy = sy - fs * 0.5f;
                    if (fanImg != null) ui.Image(fanImg, fx, fy, fs, fs, null, m.On ? _time * 160f : 0f);
                    break;
                }
                case MechanismKind.Magnet:
                {
                    if (!v.InView(d.X, d.Y, d.Range + 40f)) return;
                    float pulse = 0.5f + 0.5f * (float)Math.Sin(_time * 4f);
                    Color mc = d.Strength >= 0f ? new Color(176, 126, 255, 255) : new Color(255, 144, 108, 255);
                    for (int r = 1; r <= 3; r++)
                    {
                        float rr = d.Range * v.Zoom * (r / 3f) * (0.85f + 0.15f * pulse);
                        ui.Outline(sx - rr, sy - rr, rr * 2f, rr * 2f, 1.5f, new Color((int)mc.R, (int)mc.G, (int)mc.B, (int)(70 - r * 12)));
                    }
                    float ms = Math.Max(20f, 36f * v.Zoom);
                    Image mi = GetImage("Props/magnet.bmp");
                    if (mi != null) ui.Image(mi, sx - ms * 0.5f, sy - ms * 0.5f, ms, ms, null, d.Strength >= 0f ? 180f : 0f);
                    break;
                }
                case MechanismKind.Conveyor:
                {
                    if (!v.InView(d.X, d.Y, d.Width * 0.5f + 30f)) return;
                    float x0 = v.SX(d.X - d.Width * 0.5f), y0 = v.SY(d.Y - d.Height * 0.5f), w = v.SW(d.Width), h = Math.Max(8f, v.SH(d.Height));
                    ui.Rect(x0, y0, w, h, new Color(42, 52, 66, 250));
                    ui.Outline(x0, y0, w, h, 1.5f, new Color(150, 174, 198, 180));
                    float dir = d.MoveX >= 0f ? 1f : -1f;
                    for (int k = 0; k < 8; k++)
                    {
                        float u = ((k / 8f + _time * 0.55f * dir) % 1f + 1f) % 1f;
                        float px = x0 + u * w;
                        ui.Rect(px, y0 + 2f, 4f * v.Zoom, h - 4f, new Color(255, 198, 92, 190));
                    }
                    ui.Text(dir > 0f ? "BELT >>" : "<< BELT", v.SX(d.X), y0 - 12f * v.Zoom, new Color(188, 212, 234, 180), 0.4f, UiTextAlign.Center);
                    break;
                }
                case MechanismKind.Pulley:
                {
                    if (m.Body == null || m.BodyB == null || !v.InView(d.X, d.Y, 260f)) return;
                    DrawPlatformShape(ui, m.Body.X, m.Body.Y, d.Width, d.Height, 0f, d.Material, v);
                    DrawPlatformShape(ui, m.BodyB.X, m.BodyB.Y, d.Width, d.Height, 0f, d.Material, v);
                    float wx = (m.Body.X + m.BodyB.X) * 0.5f, wy = Math.Min(m.Body.Y, m.BodyB.Y) - 70f;
                    float wsx = v.SX(wx), wsy = v.SY(wy);
                    ui.Line(v.SX(m.Body.X), v.SY(m.Body.Y - d.Height * 0.5f), wsx, wsy, 2.5f, new Color(212, 188, 138, 230));
                    ui.Line(v.SX(m.BodyB.X), v.SY(m.BodyB.Y - d.Height * 0.5f), wsx, wsy, 2.5f, new Color(212, 188, 138, 230));
                    ui.Image(GetImage("Props/gear.bmp"), wsx - 16f * v.Zoom, wsy - 16f * v.Zoom, 32f * v.Zoom, 32f * v.Zoom, new Color(214, 224, 236, 230), _time * 90f);
                    break;
                }
                case MechanismKind.Gear:
                {
                    if (!v.InView(d.X, d.Y, d.Width * 0.5f + 40f)) return;
                    float r = Math.Max(16f, v.SW(d.Width));
                    Image gi = GetImage("Props/gear.bmp");
                    if (gi != null) ui.Image(gi, sx - r * 0.5f, sy - r * 0.5f, r, r, m.On ? new Color(255, 236, 190, 255) : new Color(206, 214, 228, 255), m.Angle);
                    else ui.Rect(sx - r * 0.35f, sy - r * 0.35f, r * 0.7f, r * 0.7f, new Color(150, 166, 184, 255));
                    if (m.Pulse > 0f) ui.Outline(sx - r * 0.5f, sy - r * 0.5f, r, r, 2f, new Color(255, 224, 132, (int)(180 * m.Pulse)));
                    break;
                }
                case MechanismKind.RopeAnchor:
                    break;
            }
        }

        /// <summary>
        /// Mathfs the 01 using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <returns>The float</returns>
        private static float Mathf01(float x) => Math.Max(0f, Math.Min(1f, x));

        /// <summary>
        /// Draws the dynamic object using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="ro">The ro</param>
        /// <param name="v">The </param>
        private void DrawDynamicObject(UiBatch ui, RuntimeObject ro, SphericalView v)
        {
            if (ro.Destroyed || ro.Body == null || !ro.Body.Enabled || !v.InView(ro.Body.X, ro.Body.Y, 70f)) return;
            PhysicsBody b = ro.Body;
            float sx = v.SX(b.X), sy = v.SY(b.Y);
            float rot = b.Rotation * (float)(180.0 / Math.PI);
            switch (ro.Def.Kind)
            {
                case DynamicObjectKind.Crate:
                    ui.Image(GetImage("Props/crate.bmp"), sx - v.SW(ro.Def.Width) * 0.5f, sy - v.SH(ro.Def.Height) * 0.5f, v.SW(ro.Def.Width), v.SH(ro.Def.Height), null, rot);
                    break;
                case DynamicObjectKind.Barrel:
                    ui.Image(GetImage("Props/barrel.bmp"), sx - v.SW(ro.Def.Width) * 0.5f, sy - v.SH(ro.Def.Height) * 0.5f, v.SW(ro.Def.Width), v.SH(ro.Def.Height), null, rot);
                    break;
                case DynamicObjectKind.Weight:
                    ui.Image(GetImage("Props/weight.bmp"), sx - v.SW(ro.Def.Width) * 0.5f, sy - v.SH(ro.Def.Height) * 0.5f, v.SW(ro.Def.Width), v.SH(ro.Def.Height), null, rot);
                    break;
                case DynamicObjectKind.Boulder:
                    ui.Image(GetImage("Props/boulder.bmp"), sx - v.SW(ro.Def.Width) * 0.5f, sy - v.SH(ro.Def.Height) * 0.5f, v.SW(ro.Def.Width), v.SH(ro.Def.Height), null, rot);
                    break;
                case DynamicObjectKind.MetalBox:
                {
                    float w = v.SW(ro.Def.Width), h = v.SH(ro.Def.Height);
                    ui.Rect(sx - w * 0.5f, sy - h * 0.5f, w, h, new Color(86, 100, 120, 255));
                    Image tile = GetImage("Tiles/metal.bmp");
                    if (tile != null) ui.Image(tile, sx - w * 0.5f, sy - h * 0.5f, w, h);
                    ui.Outline(sx - w * 0.5f, sy - h * 0.5f, w, h, 2f, new Color(216, 226, 240, 220));
                    for (int k = 0; k < 4; k++) ui.Rect(sx + (k % 2 == 0 ? -1 : 1) * w * 0.32f - 2f, sy + (k < 2 ? -1 : 1) * h * 0.32f - 2f, 4f, 4f, new Color(236, 240, 246, 200));
                    break;
                }
                case DynamicObjectKind.FrozenBlock:
                {
                    float w = v.SW(ro.Def.Width), h = v.SH(ro.Def.Height);
                    Image tile = GetImage("Tiles/ice.bmp");
                    if (tile != null) ui.Image(tile, sx - w * 0.5f, sy - h * 0.5f, w, h, new Color(224, 248, 255, 255));
                    else ui.Rect(sx - w * 0.5f, sy - h * 0.5f, w, h, new Color(156, 220, 242, 255));
                    ui.Outline(sx - w * 0.5f, sy - h * 0.5f, w, h, 2f, new Color(236, 252, 255, 230));
                    break;
                }
                case DynamicObjectKind.SecondarySphere:
                {
                    Image ball = GetImage("Spheres/ball_bouncy.bmp");
                    float s = v.SW(ro.Def.Width);
                    if (ball != null) ui.Image(ball, sx - s * 0.5f, sy - s * 0.5f, s, s, null, _time * 120f);
                    else ui.Rect(sx - s * 0.4f, sy - s * 0.4f, s * 0.8f, s * 0.8f, new Color(255, 150, 198, 255));
                    break;
                }
            }
        }

        /// <summary>
        /// Draws the pickup using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="p">The </param>
        /// <param name="v">The </param>
        private void DrawPickup(UiBatch ui, RuntimePickup p, SphericalView v)
        {
            if (p.Collected || !v.InView(p.Def.X, p.Def.Y, 50f)) return;
            float bob = (float)Math.Sin(_time * 3.4f + p.Def.Id * 1.7f) * 4f;
            float sx = v.SX(p.Def.X), sy = v.SY(p.Def.Y) + bob * v.Zoom;
            string imgName = p.Def.Kind == PickupKind.EnergyOrb ? "Props/orb.bmp" : p.Def.Kind == PickupKind.HiddenKey ? "Props/key.bmp" : "Props/golden_sphere.bmp";
            Image img = GetImage(imgName);
            float size = p.Def.Kind == PickupKind.EnergyOrb ? 26f : p.Def.Kind == PickupKind.HiddenKey ? 28f : 30f;
            float sw = size * v.Zoom, sh = size * v.Zoom;
            float glowPulse = 0.5f + 0.5f * (float)Math.Sin(_time * 5f + p.Def.Id);
            Image glow = GetImage("Props/spark.bmp");
            if (glow != null) ui.Image(glow, sx - sw * 1.2f, sy - sh * 1.2f, sw * 2.4f, sh * 2.4f, new Color(255, 226, 120, (int)(38 + 32 * glowPulse)));
            if (img != null) ui.Image(img, sx - sw * 0.5f, sy - sh * 0.5f, sw, sh);
            else ui.Rect(sx - sw * 0.35f, sy - sh * 0.35f, sw * 0.7f, sh * 0.7f, new Color(255, 226, 120, 255));
        }

        /// <summary>
        /// Draws the goal using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rt">The rt</param>
        /// <param name="v">The </param>
        /// <param name="data">The data</param>
        private void DrawGoal(UiBatch ui, LevelRuntime rt, SphericalView v, SphericalLevelDef data)
        {
            if (!v.InView(data.GoalX, data.GoalY, 110f)) return;
            float sx = v.SX(data.GoalX), sy = v.SY(data.GoalY);
            float pulse = 0.5f + 0.5f * (float)Math.Sin(_time * 4f);
            bool locked = rt.KeysCollected < data.GoalRequiredKeys;
            Color gc = locked ? new Color(255, 142, 120, 255) : new Color(116, 232, 255, 255);
            Image glow = GetImage("Props/spark.bmp");
            if (glow != null) ui.Image(glow, sx - 64f * v.Zoom, sy - 64f * v.Zoom, 128f * v.Zoom, 128f * v.Zoom, new Color((int)gc.R, (int)gc.G, (int)gc.B, (int)(42 + 30 * pulse)));
            Image portal = GetImage("Props/portal.bmp");
            float size = 74f * v.Zoom * (0.95f + 0.06f * pulse);
            if (portal != null) ui.Image(portal, sx - size * 0.5f, sy - size * 0.5f, size, size, locked ? new Color(255, 190, 170, 235) : Color.White, _time * 24f);
            else ui.Outline(sx - 26f * v.Zoom, sy - 26f * v.Zoom, 52f * v.Zoom, 52f * v.Zoom, 3f, gc);
            if (data.GoalRequiredKeys > 0) ui.Text(locked ? "KEYS " + rt.KeysCollected + "/" + data.GoalRequiredKeys : "OPEN", sx, sy - 46f * v.Zoom, gc, 0.48f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the hazard using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rh">The rh</param>
        /// <param name="v">The </param>
        private void DrawHazard(UiBatch ui, RuntimeHazard rh, SphericalView v)
        {
            HazardDef d = rh.Def;
            if (!v.InView(rh.X, rh.Y, Math.Max(d.Width, d.Height) + 90f)) return;
            float sx = v.SX(rh.X), sy = v.SY(rh.Y);
            switch (d.Kind)
            {
                case HazardKind.Spikes:
                {
                    Image img = GetImage("Props/spikes.bmp");
                    float w = v.SW(d.Width), h = Math.Max(12f, v.SH(d.Height));
                    if (img != null) ui.Image(img, sx - w * 0.5f, sy - h * 0.5f, w, h);
                    else ui.Rect(sx - w * 0.5f, sy - h * 0.5f, w, h, new Color(196, 204, 214, 255));
                    break;
                }
                case HazardKind.Saw:
                {
                    float size = Math.Max(24f, v.SW(d.Radius * 2f));
                    Image saw = GetImage("Props/saw.bmp");
                    if (saw != null) ui.Image(saw, sx - size * 0.5f, sy - size * 0.5f, size, size, null, rh.Angle);
                    else ui.Rect(sx - size * 0.4f, sy - size * 0.4f, size * 0.8f, size * 0.8f, new Color(190, 200, 212, 255));
                    break;
                }
                case HazardKind.Laser:
                {
                    float w = v.SW(d.Width), h = Math.Max(5f, v.SH(d.Height));
                    Color lc = rh.Active ? new Color(255, 86, 86, 220) : new Color(110, 50, 56, 70);
                    ui.Rect(sx - w * 0.5f, sy - h * 0.5f, w, h, lc);
                    if (rh.Active) ui.Rect(sx - w * 0.5f, sy - 1.5f, w, 3f, new Color(255, 226, 210, 240));
                    Image em = GetImage("Props/emitter.bmp"); float es = Math.Max(14f, 28f * v.Zoom);
                    if (em != null) { ui.Image(em, sx - w * 0.5f - es * 0.5f, sy - es * 0.5f, es, es); ui.Image(em, sx + w * 0.5f - es * 0.5f, sy - es * 0.5f, es, es); }
                    break;
                }
                case HazardKind.Crusher:
                case HazardKind.FallingBlock:
                {
                    float w = v.SW(d.Width), h = v.SH(d.Height);
                    ui.Rect(sx - w * 0.5f, sy - h * 0.5f, w, h, new Color(78, 86, 102, 255));
                    ui.Outline(sx - w * 0.5f, sy - h * 0.5f, w, h, 2f, new Color(220, 230, 244, 220));
                    for (int k = -1; k <= 1; k++) ui.Line(sx + k * w * 0.28f - 10f, sy - h * 0.36f, sx + k * w * 0.28f + 10f, sy + h * 0.36f, 4f, new Color(255, 200, 86, 170));
                    ui.Text(d.Kind == HazardKind.Crusher ? "CRUSHER" : "DROP", sx, sy - h * 0.5f - 15f * v.Zoom, new Color(255, 190, 120, 200), 0.42f, UiTextAlign.Center);
                    break;
                }
                case HazardKind.ElectricZone:
                {
                    float w = v.SW(d.Width), h = v.SH(d.Height);
                    if (!rh.Active) { ui.Outline(sx - w * 0.5f, sy - h * 0.5f, w, h, 1f, new Color(100, 140, 180, 70)); break; }
                    ui.Rect(sx - w * 0.5f, sy - h * 0.5f, w, h, new Color(96, 198, 255, 46));
                    for (int k = 0; k < 4; k++)
                    {
                        float yy = sy - h * 0.5f + (k + 0.5f) * h / 4f;
                        float dx = (float)Math.Sin(_time * 19f + k * 2.1f) * 8f;
                        ui.Line(sx - w * 0.45f, yy, sx + dx, yy + 5f, 1.5f, new Color(190, 240, 255, 200));
                        ui.Line(sx + dx, yy + 5f, sx + w * 0.45f, yy - 4f, 1.5f, new Color(190, 240, 255, 200));
                    }
                    break;
                }
                case HazardKind.Fire:
                {
                    float w = v.SW(d.Width), h = v.SH(d.Height);
                    ui.Rect(sx - w * 0.5f, sy + h * 0.5f - 8f, w, 6f, new Color(120, 42, 24, 180));
                    Image flame = GetImage("Props/flame.bmp");
                    int n = Math.Max(2, (int)(w / Math.Max(14f, 26f * v.Zoom)));
                    for (int k = 0; k < n; k++)
                    {
                        float fx = sx - w * 0.5f + (k + 0.5f) * w / n;
                        float flick = 0.8f + 0.25f * (float)Math.Sin(_time * 14f + k * 2.3f);
                        float fw = Math.Max(14f, 26f * v.Zoom), fh = Math.Max(18f, 38f * v.Zoom * flick);
                        if (flame != null) ui.Image(flame, fx - fw * 0.5f, sy - fh * 0.55f, fw, fh);
                        else ui.Rect(fx - 5f, sy - 12f, 10f, 20f, new Color(255, 150, 52, 230));
                    }
                    break;
                }
                case HazardKind.DeepWater:
                {
                    float w = v.SW(d.Width), h = v.SH(d.Height);
                    float top = sy - h * 0.5f;
                    ui.Rect(sx - w * 0.5f, top, w, h, new Color(24, 78, 132, 215));
                    for (int k = 0; k < 5; k++)
                    {
                        float wy = top + 4f + k * 7f;
                        float off = (float)Math.Sin(_time * 2.2f + k * 1.4f) * 10f;
                        ui.Line(sx - w * 0.45f + off, wy, sx + w * 0.45f + off * 0.4f, wy, 2f, new Color(132, 204, 242, 130));
                    }
                    if (v.Zoom > 0.35f) ui.Text("DEEP WATER", sx, top - 15f * v.Zoom, new Color(150, 212, 244, 200), 0.42f, UiTextAlign.Center);
                    break;
                }
                case HazardKind.CrushZone:
                case HazardKind.UnstableGravity:
                {
                    float w = v.SW(d.Width), h = v.SH(d.Height);
                    if (!rh.Active) break;
                    ui.Rect(sx - w * 0.5f, sy - h * 0.5f, w, h, new Color(255, 110, 110, 55));
                    ui.Outline(sx - w * 0.5f, sy - h * 0.5f, w, h, 1.5f, new Color(255, 132, 132, 170));
                    break;
                }
            }
        }

        /// <summary>
        /// Draws the sphere using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="player">The player</param>
        /// <param name="v">The </param>
        /// <param name="ghost">The ghost</param>
        private void DrawSphere(UiBatch ui, SphereController player, SphericalView v, bool ghost)
        {
            PhysicsBody b = player.Body;
            float sx = v.SX(b.X), sy = v.SY(b.Y);
            float r = b.Radius * v.Zoom;
            float squash = player.Squash;
            float sw = r * 2f * (1f + squash * 0.18f), sh = r * 2f * (1f - squash * 0.22f);
            Image shadow = GetImage("Spheres/shadow.bmp");
            if (shadow != null) ui.Image(shadow, sx - r * 1.35f, sy + r * 0.45f, r * 2.7f, r * 0.7f, new Color(255, 255, 255, ghost ? 120 : 180));
            Image glow = GetImage("Props/spark.bmp");
            if (glow != null && (player.Type == SphereType.Fire || player.Type == SphereType.Energy || player.Type == SphereType.Magnetic || player.Type == SphereType.Ice))
            {
                Color gc = player.Type == SphereType.Fire ? new Color(255, 132, 52, 255) : player.Type == SphereType.Magnetic ? new Color(176, 126, 255, 255) : player.Type == SphereType.Ice ? new Color(160, 228, 255, 255) : new Color(110, 246, 206, 255);
                float pulse = 0.82f + 0.18f * (float)Math.Sin(_time * 6f);
                ui.Image(glow, sx - r * 2.1f * pulse, sy - r * 2.1f * pulse, r * 4.2f * pulse, r * 4.2f * pulse, new Color((int)gc.R, (int)gc.G, (int)gc.B, 52));
            }
            float rot = player.RollAngle;
            Image ball = GetImage(player.Def.Sprite);
            if (ball != null) ui.Image(ball, sx - sw * 0.5f, sy - sh * 0.5f, sw, sh, ghost ? new Color(255, 255, 255, 210) : (Color?)null, rot);
            else ui.Rect(sx - sw * 0.4f, sy - sh * 0.4f, sw * 0.8f, sh * 0.8f, new Color(118, 190, 246, 255));
            if (player.Type == SphereType.Magnetic && player.MagnetPulse > 0f)
                ui.Outline(sx - r * 1.3f, sy - r * 1.3f, r * 2.6f, r * 2.6f, 2f, new Color(196, 156, 255, (int)(220 * player.MagnetPulse)));
            if (b.VY < -80f) { ui.Line(sx - 4f * v.Zoom, sy + r + 3f, sx - 4f * v.Zoom, sy + r + 16f * v.Zoom, 2f, new Color(210, 240, 255, 100)); ui.Line(sx + 5f * v.Zoom, sy + r + 3f, sx + 5f * v.Zoom, sy + r + 12f * v.Zoom, 2f, new Color(210, 240, 255, 80)); }
        }

        // ------------------------------------------------------------------
        //  HUD and overlays
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rt">The rt</param>
        /// <param name="data">The data</param>
        private void DrawHud(UiBatch ui, LevelRuntime rt, SphericalLevelDef data)
        {
            if (!_config.Settings.ShowHud) return;
            // Top strip.
            ui.Rect(0f, 0f, DesignW, 42f, new Color(6, 10, 16, 215));
            ui.Rect(0f, 42f, DesignW, 1f, new Color(70, 96, 124, 200));
            Label(ui, LevelCatalog.WorldName(data.Theme) + "  -  " + (data.CampaignIndex > 0 ? data.CampaignIndex.ToString("00") + "  " : string.Empty) + data.Name.ToUpperInvariant(), 16f, 11f, ClAccent, 0.64f);
            string timer = FormatTime(_game.LevelTime);
            Label(ui, timer, 438f, 8f, _game.HasChallengeTimeLimit && _game.ChallengeTimeRemaining < 8f ? ClBad : ClText, 0.86f, UiTextAlign.Center);
            if (_game.HasChallengeTimeLimit) Label(ui, "LIMIT " + FormatTime(Math.Max(0f, _game.ChallengeTimeRemaining)), 438f, 28f, ClWarn, 0.44f, UiTextAlign.Center);
            else Label(ui, "PAR " + FormatTime(data.ParTime) + "   GOLD " + FormatTime(data.GoldTime), 438f, 28f, ClMuted, 0.42f, UiTextAlign.Center);
            // Collectibles.
            Label(ui, "ORBS " + rt.OrbsCollected + "/" + data.TotalOrbs + "   KEYS " + rt.KeysCollected + "/" + data.TotalKeys + "   GOLD " + rt.GoldenCollected + "/" + data.TotalGolden + "   SECRETS " + rt.SecretsFound + "/" + data.Secrets.Count, 604f, 12f, ClText, 0.54f);
            Label(ui, "RESTARTS " + _game.Restarts + "   FAILS " + _game.Failures + "   " + Enum.GetName(typeof(SphereType), rt.Player.Type).ToUpperInvariant(), 604f, 28f, ClMuted, 0.44f);
            if (_game.IsChallenge && _game.Challenge != null) Label(ui, "CHALLENGE: " + _game.Challenge.Name.ToUpperInvariant(), DesignW - 16f, 11f, ClWarn, 0.54f, UiTextAlign.Right);
            else Label(ui, "ESC PAUSE   R RESTART", DesignW - 16f, 11f, ClMuted, 0.48f, UiTextAlign.Right);
            Label(ui, Math.Round(1f / Math.Max(0.001f, _frameTimeSmoothed)) + " FPS", DesignW - 16f, 27f, new Color(122, 140, 162, 190), 0.4f, UiTextAlign.Right);

            // Objective arrow pointing to the exit portal.
            PhysicsBody p = rt.Player.Body;
            float goalScreenX = (data.GoalX - _cameraX) * _cameraZoom, goalScreenY = (data.GoalY - _cameraY) * _cameraZoom;
            float gx = Math.Min(DesignW - 46f, Math.Max(46f, goalScreenX));
            float gy = Math.Min(DesignH - 110f, Math.Max(72f, goalScreenY));
            float distTiles = TestDist(p.X, p.Y, data.GoalX, data.GoalY) / 32f;
            bool onScreen = goalScreenX > 30f && goalScreenX < DesignW - 30f && goalScreenY > 60f && goalScreenY < DesignH - 90f;
            if (!onScreen)
            {
                float cx = DesignW * 0.5f, cy = DesignH * 0.5f;
                float dx = gx - cx, dy = gy - cy; float l = (float)Math.Sqrt(dx * dx + dy * dy); if (l > 0.1f) { dx /= l; dy /= l; }
                ui.Line(gx - dx * 12f, gy - dy * 12f, gx + dx * 12f, gy + dy * 12f, 3f, new Color(120, 232, 255, 220));
                ui.Line(gx - dx * 12f, gy - dy * 12f, gx - dx * 3f - dy * 8f, gy - dy * 12f + dx * 8f, 3f, new Color(120, 232, 255, 220));
                ui.Line(gx - dx * 12f, gy - dy * 12f, gx - dx * 3f + dy * 8f, gy - dy * 12f - dx * 8f, 3f, new Color(120, 232, 255, 220));
                Label(ui, Math.Round(distTiles) + "m", gx, gy + 16f, new Color(170, 232, 250, 220), 0.46f, UiTextAlign.Center);
            }

            // Sphere card bottom-left.
            UiWidgets.Panel(ui, 14f, 590f, 290f, 116f, Theme, false, true);
            SphereDef sd = SphereCatalog.Get(rt.Player.Type);
            Image icon = GetImage(sd.Sprite);
            if (icon != null) ui.Image(icon, 26f, 600f, 54f, 54f, null, _time * 40f);
            Label(ui, sd.Name.ToUpperInvariant(), 88f, 600f, ClAccent, 0.62f);
            Label(ui, "SPEED " + Math.Round((float)Math.Sqrt(p.VX * p.VX + p.VY * p.VY)) + "   GRAV " + GravityLabelShort(_game.Runtime.Physics.GravityFor(p, p.X, p.Y)), 88f, 620f, ClMuted, 0.44f);
            string spheres = "Q: SWITCH  [" + string.Join(" > ", rt.AllowedSpheres.Select(s => s.ToString())) + "]";
            Label(ui, spheres, 26f, 666f, rt.AllowedSpheres.Count > 1 ? ClAccentSoft : ClMuted, 0.46f);
            Label(ui, "A/D MOVE  SPACE JUMP  E INTERACT  R RESTART", 26f, 684f, ClMuted, 0.44f);
            DrawBarSimple(ui, 26f, 652f, 266f, 6f, rt.Player.Type == SphereType.Energy ? rt.Player.EnergyCharge / 100f : Math.Min(1f, (float)Math.Sqrt(p.VX * p.VX + p.VY * p.VY) / 420f), rt.Player.Type == SphereType.Energy ? ClGood : ClAccentSoft);

            // Active signal chips top-right under bar.
            List<string> active = new List<string>();
            foreach (KeyValuePair<string, bool> kv in rt.Signals) if (kv.Value && active.Count < 6) active.Add(kv.Key);
            for (int i = 0; i < active.Count; i++) UiWidgets.Chip(ui, 902f - i * 100f, 52f, 92f, 24f, active[i].ToUpperInvariant(), Theme, ClAccent, 0.44f);

            // Runtime message and challenge rule.
            if (rt.MessageTimer > 0f && !string.IsNullOrEmpty(rt.LastMessage))
                Label(ui, rt.LastMessage, DesignW * 0.5f, 652f, ClAccent, 0.58f, UiTextAlign.Center);
            if (_game.IsChallenge && _game.Challenge != null)
                Label(ui, _game.Challenge.Description, DesignW * 0.5f, 54f, ClWarn, 0.48f, UiTextAlign.Center);
            // Toasts above bottom card.
            int count = Math.Min(4, _toasts.Count);
            for (int k = 0; k < count; k++)
            {
                ToastEntry t = _toasts[_toasts.Count - 1 - k];
                float a = Math.Max(0f, Math.Min(1f, t.Life / 0.7f));
                float ty = 566f - k * 24f;
                string msg = t.Text ?? string.Empty; if (msg.Length > 70) msg = msg.Substring(0, 67) + "...";
                float tw = Math.Min(520f, BitmapFont.MeasureWidth(msg, 0.5f) + 24f);
                ui.Rect(14f, ty, tw, 21f, new Color(6, 10, 16, (int)(185 * a)));
                ui.Rect(14f, ty, 3f, 21f, new Color((int)t.Color.R, (int)t.Color.G, (int)t.Color.B, (int)(230 * a)));
                Label(ui, msg, 24f, ty + 4f, new Color((int)t.Color.R, (int)t.Color.G, (int)t.Color.B, (int)(240 * a)), 0.5f, UiTextAlign.Left, false);
            }
            if (_bannerTimer > 0f && !string.IsNullOrEmpty(_bannerText))
            {
                float a = Math.Min(1f, _bannerTimer * 2f);
                float w = Math.Max(260f, BitmapFont.MeasureWidth(_bannerText, 0.94f) + 80f);
                float bx = (DesignW - w) * 0.5f;
                ui.Rect(bx, 88f, w, 40f, new Color(6, 10, 16, (int)(205 * a)));
                ui.Rect(bx, 88f, 4f, 40f, new Color((int)_bannerColor.R, (int)_bannerColor.G, (int)_bannerColor.B, (int)(235 * a)));
                Label(ui, _bannerText, DesignW * 0.5f, 99f, new Color((int)_bannerColor.R, (int)_bannerColor.G, (int)_bannerColor.B, (int)(255 * a)), 0.94f, UiTextAlign.Center, false);
            }
        }

        /// <summary>
        /// Gravities the label short using the specified g
        /// </summary>
        /// <param name="g">The </param>
        /// <returns>The string</returns>
        private static string GravityLabelShort(WorldVec g)
        {
            float l = (float)Math.Sqrt(g.X * g.X + g.Y * g.Y);
            if (l < 1f) return "ZERO";
            if (Math.Abs(g.X) > Math.Abs(g.Y)) return g.X > 0 ? "RIGHT" : "LEFT";
            return g.Y > 0 ? Math.Round(l / SphericalConstants.DefaultGravity * 100f) + "%" : "INVERTED";
        }

        /// <summary>
        /// Tests the dist using the specified ax
        /// </summary>
        /// <param name="ax">The ax</param>
        /// <param name="ay">The ay</param>
        /// <param name="bx">The bx</param>
        /// <param name="by">The by</param>
        /// <returns>The float</returns>
        private static float TestDist(float ax, float ay, float bx, float by) { float dx = ax - bx, dy = ay - by; return (float)Math.Sqrt(dx * dx + dy * dy); }

        // ------------------------------------------------------------------
        //  Editor & sandbox canvas
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the editor screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="sandbox">The sandbox</param>
        private void DrawEditorScreen(UiBatch ui, bool sandbox)
        {
            LevelEditor ed = sandbox ? _sandboxEditor : _editor;
            Image bg = GetImage("Backgrounds/bg_menu.bmp");
            if (bg != null) ui.BackgroundImage(bg, 0f, 0f, DesignW, DesignH);
            ui.Rect(0f, 0f, DesignW, DesignH, new Color(4, 7, 12, 215));
            // Header bar.
            ui.Rect(0f, 0f, DesignW, 58f, new Color(6, 10, 16, 235));
            ui.Rect(0f, 58f, DesignW, 1f, ClBorder);
            Label(ui, sandbox ? "PHYSICS SANDBOX" : "LEVEL EDITOR", 18f, 12f, ClAccent, 0.94f);
            Label(ui, sandbox ? (_sandboxPlayMode ? "Play mode: A/D move, Space jump, Q switch, E interact." : "Build mode: choose a tool, click the canvas, right-drag to pan.") : "Build a level with the same data format used by the campaign. Right-drag pans, W/A/S/D pans.", 250f, 18f, ClMuted, 0.5f);
            // Left palette.
            UiWidgets.Panel(ui, 10f, 72f, 242f, 636f, Theme, false, true);
            Label(ui, "TOOLS", 22f, 82f, ClAccentSoft, 0.6f);
            string[] toolNames = { "SELECT", "PLATFORM", "RAMP", "CRATE", "BARREL", "WEIGHT", "METAL BOX", "FROZEN BLOCK", "BOULDER", "SMALL BALL", "PRESSURE PLATE", "LEVER", "DOOR", "MOVING PLATFORM", "HYDRAULIC", "SPRING", "FAN", "MAGNET", "GEAR", "CONVEYOR", "PULLEY", "SPIKES", "SAW", "LASER", "CRUSHER", "ELECTRIC ZONE", "DEEP WATER", "GRAVITY ZONE", "ENERGY ORB", "HIDDEN KEY", "GOLDEN SPHERE", "CHECKPOINT", "SECRET", "ERASE" };
            int toolCount = toolNames.Length;
            int pageSize = 26;
            int pages = Math.Max(1, (toolCount + pageSize - 1) / pageSize);
            _toolPage = Math.Max(0, Math.Min(pages - 1, _toolPage));
            for (int i = 0; i < pageSize; i++)
            {
                int idx = _toolPage * pageSize + i;
                if (idx >= toolCount) break;
                float tx = 20f + (i % 2) * 114f, ty = 104f + (i / 2) * 30f;
                if (Button(ui, tx, ty, 110f, 26f, toolNames[idx], (int)ed.Tool == idx, true, 0.44f))
                {
                    ed.Tool = (EditorTool)idx;
                    ed.Status = "Tool: " + toolNames[idx];
                    Sfx("Audio/ui_button.wav", 0.3f);
                }
            }
            if (Button(ui, 20f, 508f, 106f, 26f, "PREV", false, _toolPage > 0, 0.48f)) _toolPage = Math.Max(0, _toolPage - 1);
            Label(ui, "Page " + (_toolPage + 1) + "/" + pages, 124f, 515f, ClMuted, 0.44f, UiTextAlign.Center);
            if (Button(ui, 182f, 508f, 54f, 26f, "NEXT", false, _toolPage < pages - 1, 0.44f)) _toolPage = Math.Min(pages - 1, _toolPage + 1);
            Label(ui, "LAYERS", 22f, 546f, ClAccentSoft, 0.56f);
            EditorLayer[] layers = { EditorLayer.All, EditorLayer.Geometry, EditorLayer.Objects, EditorLayer.Mechanisms, EditorLayer.Hazards, EditorLayer.Collectibles };
            for (int i = 0; i < layers.Length; i++)
            {
                float lx = 20f + (i % 3) * 76f, ly = 566f + (i / 3) * 32f;
                if (Button(ui, lx, ly, 72f, 27f, layers[i].ToString().ToUpperInvariant(), ed.Layer == layers[i], true, 0.38f)) ed.Layer = layers[i];
            }
            Label(ui, "Grid snap", 22f, 642f, ClMuted, 0.5f);
            if (Button(ui, 118f, 634f, 104f, 28f, ed.GridSnap ? "ON" : "OFF", ed.GridSnap, true, 0.46f)) ed.GridSnap = !ed.GridSnap;
            if (Button(ui, 20f, 670f, 96f, 28f, "ZOOM -", false, true, 0.42f)) ed.Zoom = Math.Max(0.25f, ed.Zoom / 1.12f);
            if (Button(ui, 124f, 670f, 96f, 28f, "ZOOM +", false, true, 0.42f)) ed.Zoom = Math.Min(2.2f, ed.Zoom * 1.12f);

            // Canvas frame.
            ui.Rect(EditorCanvasX - 2f, EditorCanvasY - 2f, EditorCanvasW + 4f, EditorCanvasH + 4f, new Color(4, 8, 14, 255));
            SphericalView view = new SphericalView(EditorCanvasX, EditorCanvasY, EditorCanvasW, EditorCanvasH, ed.PanX, ed.PanY, ed.Zoom);
            LevelRuntime rtToDraw = sandbox ? _game.Runtime : _editorPreview;
            if (rtToDraw != null)
            {
                DrawWorldView(ui, rtToDraw, view, sandbox ? _game.LevelDef : ed.Level, true);
                DrawEditorSelection(ui, ed, view, sandbox ? _game.Runtime : _editorPreview);
            }
            ui.Outline(EditorCanvasX - 2f, EditorCanvasY - 2f, EditorCanvasW + 4f, EditorCanvasH + 4f, 2f, ClBorder);

            // Right property panel.
            float px = 1034f, pw = 236f;
            UiWidgets.Panel(ui, px - 4f, 72f, pw + 4f, 636f, Theme, false, true);
            Label(ui, "PROPERTIES", px + 6f, 82f, ClAccentSoft, 0.6f);
            Label(ui, "Selected: " + ed.SelectedName(), px + 6f, 106f, ClText, 0.5f);
            Label(ui, ed.Status, px + 6f, 126f, ClMuted, 0.42f);
            float by = 148f;
            if (Button(ui, px + 6f, by, 108f, 26f, "DUPLICATE", false, ed.SelectedKind != 0, 0.4f)) { ed.DuplicateSelected(); MarkEditorChanged(ed, sandbox); }
            if (Button(ui, px + 120f, by, 108f, 26f, "DELETE", false, ed.SelectedKind != 0, 0.4f)) { ed.DeleteSelected(); MarkEditorChanged(ed, sandbox); }
            by += 30f;
            if (Button(ui, px + 6f, by, 108f, 26f, "ROTATE -15", false, ed.SelectedKind != 0, 0.4f)) { ed.RotateSelected(-15f); MarkEditorChanged(ed, sandbox); }
            if (Button(ui, px + 120f, by, 108f, 26f, "ROTATE +15", false, ed.SelectedKind != 0, 0.4f)) { ed.RotateSelected(15f); MarkEditorChanged(ed, sandbox); }
            by += 30f;
            if (Button(ui, px + 6f, by, 108f, 26f, "SCALE -8", false, ed.SelectedKind != 0, 0.4f)) { ed.ScaleSelected(-8f); MarkEditorChanged(ed, sandbox); }
            if (Button(ui, px + 120f, by, 108f, 26f, "SCALE +8", false, ed.SelectedKind != 0, 0.4f)) { ed.ScaleSelected(8f); MarkEditorChanged(ed, sandbox); }
            by += 30f;
            if (Button(ui, px + 6f, by, 222f, 26f, "CYCLE MATERIAL", false, ed.SelectedKind == 1 || ed.SelectedKind == 2 || ed.SelectedKind == 3, 0.44f)) { ed.CycleMaterial(1); MarkEditorChanged(ed, sandbox); }
            by += 32f;
            Label(ui, "MOVE SELECTED", px + 6f, by, ClAccentSoft, 0.46f); by += 18f;
            if (Button(ui, px + 86f, by, 60f, 24f, "UP", false, ed.SelectedKind != 0, 0.42f)) { ed.MoveSelected(0f, -ed.GridSize); MarkEditorChanged(ed, sandbox); }
            by += 26f;
            if (Button(ui, px + 24f, by, 60f, 24f, "LEFT", false, ed.SelectedKind != 0, 0.42f)) { ed.MoveSelected(-ed.GridSize, 0f); MarkEditorChanged(ed, sandbox); }
            if (Button(ui, px + 150f, by, 60f, 24f, "RIGHT", false, ed.SelectedKind != 0, 0.42f)) { ed.MoveSelected(ed.GridSize, 0f); MarkEditorChanged(ed, sandbox); }
            by += 26f;
            if (Button(ui, px + 86f, by, 60f, 24f, "DOWN", false, ed.SelectedKind != 0, 0.42f)) { ed.MoveSelected(0f, ed.GridSize); MarkEditorChanged(ed, sandbox); }
            by += 30f;
            string[] channels = { "", "gate", "lift", "sw", "circuitA", "circuitB" };
            Label(ui, "CHANNEL / REQUIRED", px + 6f, by, ClAccentSoft, 0.44f); by += 18f;
            int chIdx = Math.Max(0, Array.IndexOf(channels, ed.Channel));
            if (Button(ui, px + 6f, by, 26f, 24f, "<", false, true, 0.44f)) ed.Channel = channels[(chIdx - 1 + channels.Length) % channels.Length];
            Label(ui, string.IsNullOrEmpty(ed.Channel) ? "out:none" : "out:" + ed.Channel, px + 36f, by + 5f, ClText, 0.44f);
            if (Button(ui, px + 100f, by, 26f, 24f, "<", false, true, 0.44f)) ed.TargetChannel = channels[(Math.Max(0, Array.IndexOf(channels, ed.TargetChannel)) - 1 + channels.Length) % channels.Length];
            Label(ui, string.IsNullOrEmpty(ed.TargetChannel) ? "in:none" : "in:" + ed.TargetChannel, px + 130f, by + 5f, ClText, 0.44f);
            if (Button(ui, px + 196f, by, 26f, 24f, ">", false, true, 0.44f)) ed.TargetChannel = channels[(Math.Max(0, Array.IndexOf(channels, ed.TargetChannel)) + 1) % channels.Length];
            by += 28f;
            Label(ui, "WIDTH / HEIGHT", px + 6f, by, ClAccentSoft, 0.44f); by += 18f;
            if (Button(ui, px + 6f, by, 30f, 24f, "-", false, true, 0.44f)) ed.DefaultWidth = Math.Max(16f, ed.DefaultWidth - 16f);
            if (Button(ui, px + 40f, by, 30f, 24f, "+", false, true, 0.44f)) ed.DefaultWidth = Math.Min(600f, ed.DefaultWidth + 16f);
            Label(ui, "W " + Math.Round(ed.DefaultWidth), px + 74f, by + 5f, ClText, 0.44f);
            if (Button(ui, px + 128f, by, 30f, 24f, "-", false, true, 0.44f)) ed.DefaultHeight = Math.Max(8f, ed.DefaultHeight - 4f);
            if (Button(ui, px + 162f, by, 30f, 24f, "+", false, true, 0.44f)) ed.DefaultHeight = Math.Min(300f, ed.DefaultHeight + 4f);
            Label(ui, "H " + Math.Round(ed.DefaultHeight), px + 196f, by + 5f, ClText, 0.44f);
            by += 28f;
            Label(ui, "MOVE / PERIOD / STRENGTH", px + 6f, by, ClAccentSoft, 0.44f); by += 18f;
            StepRow(ui, px + 2f, by, 226f, 24f, "MX", Math.Round(ed.MoveX).ToString(), () => ed.MoveX -= 16f, () => ed.MoveX += 16f, 0.42f); by += 26f;
            StepRow(ui, px + 2f, by, 226f, 24f, "MY", Math.Round(ed.MoveY).ToString(), () => ed.MoveY -= 16f, () => ed.MoveY += 16f, 0.42f); by += 26f;
            StepRow(ui, px + 2f, by, 226f, 24f, "PER", Math.Round(ed.Period, 1).ToString(), () => ed.Period = Math.Max(0.5f, ed.Period - 0.5f), () => ed.Period = Math.Min(20f, ed.Period + 0.5f), 0.42f); by += 26f;
            StepRow(ui, px + 2f, by, 226f, 24f, "STR", Math.Round(ed.Strength, 1).ToString(), () => ed.Strength = Math.Max(-2f, ed.Strength - 0.1f), () => ed.Strength = Math.Min(2f, ed.Strength + 0.1f), 0.42f); by += 26f;
            if (sandbox)
            {
                if (Button(ui, px + 6f, by, 222f, 24f, "SPHERE: " + _sandboxEditor.Sphere.ToString().ToUpperInvariant(), false, true, 0.4f))
                {
                    int n = (int)_sandboxEditor.Sphere; _sandboxEditor.Sphere = (SphereType)((n + 1) % 7); _sandboxDirty = true;
                }
            }

            // Bottom action bar.
            if (Button(ui, 10f, 680f, 92f, 30f, "BACK", false, true, 0.48f))
            {
                if (sandbox) { _game.Resume(); GoToScreen(SphericalScreen.MainMenu); } else GoToScreen(SphericalScreen.MainMenu);
            }
            if (sandbox)
            {
                if (Button(ui, 110f, 680f, 126f, 30f, _sandboxPlayMode ? "BUILD MODE" : "PLAY MODE", true, true, 0.46f))
                {
                    _sandboxPlayMode = !_sandboxPlayMode;
                    if (_sandboxPlayMode) { _game.Resume(); _cameraSnap = true; }
                    Sfx("Audio/ui_button.wav", 0.4f);
                }
                if (Button(ui, 244f, 680f, 112f, 30f, "RESTART", false, true, 0.46f)) ReloadSandbox();
                if (Button(ui, 364f, 680f, 110f, 30f, "CLEAR ALL", false, true, 0.46f))
                {
                    SphericalLevelDef fresh = LevelCatalog.CreateSandbox(); fresh.Objects.Clear(); fresh.Mechanisms.Clear(); fresh.Hazards.Clear(); fresh.Pickups.Clear(); fresh.Wires.Clear(); fresh.GravityZones.Clear();
                    _sandboxEditor.Load(fresh); _sandboxEditor.Zoom = Math.Min(EditorCanvasW / fresh.Width, EditorCanvasH / fresh.Height); _sandboxEditor.PanX = 0; _sandboxEditor.PanY = 0; _sandboxDirty = true;
                }
                if (Button(ui, 484f, 680f, 150f, 30f, "SPHERE: " + _sandboxEditor.Sphere.ToString().ToUpperInvariant(), false, true, 0.44f))
                {
                    int n = (int)_sandboxEditor.Sphere; _sandboxEditor.Sphere = (SphereType)((n + 1) % 7); _sandboxDirty = true;
                }
                Label(ui, "Place objects with any tool; switch to PLAY MODE to roll the sphere through your creation.", 650f, 688f, ClMuted, 0.46f);
            }
            else
            {
                if (Button(ui, 110f, 680f, 86f, 30f, "NEW", false, true, 0.46f)) { _editor.NewLevel(); _customLevelIndex = -1; _editorPreviewDirty = true; }
                if (Button(ui, 202f, 680f, 150f, 30f, "CUSTOM: " + (_customLevelIndex >= 0 ? (_customLevelIndex + 1) + "/" + _config.Progress.CustomLevels.Count : "none"), false, true, 0.42f)) { OpenCustomLevel(_editor, 1); }
                if (Button(ui, 358f, 680f, 86f, 30f, "SAVE", false, true, 0.46f))
                {
                    if (_editor.SaveCustom(_config, out string err)) { _customLevelIndex = _config.Progress.CustomLevels.FindIndex(x => x.Id == _editor.Level.Id); _editorMessage = "Saved '" + _editor.Level.Name + "'."; Sfx("Audio/pickup.wav", 0.45f); }
                    else { _editorMessage = err; ShowToast(err, ClBad); }
                }
                if (Button(ui, 450f, 680f, 100f, 30f, "VALIDATE", false, true, 0.46f))
                {
                    _editorMessage = _editor.Validate(out string err) ? "Validation OK: " + _editor.Level.Platforms.Count + " platforms, " + _editor.Level.Mechanisms.Count + " mechanisms." : "Invalid: " + err;
                    ShowToast(_editorMessage, _editor.Validate(out _) ? ClGood : ClBad);
                }
                if (Button(ui, 556f, 680f, 130f, 30f, "PLAYTEST", true, true, 0.46f)) PlaytestEditor();
                Label(ui, "Load custom", 696f, 688f, ClMuted, 0.44f);
                if (Button(ui, 780f, 680f, 34f, 28f, "<", false, _config.Progress.CustomLevels.Count > 0, 0.44f)) OpenCustomLevel(_editor, -1);
                if (Button(ui, 820f, 680f, 34f, 28f, ">", false, _config.Progress.CustomLevels.Count > 0, 0.44f)) OpenCustomLevel(_editor, 1);
                if (Button(ui, 864f, 680f, 120f, 28f, "LOAD CUSTOM", false, _config.Progress.CustomLevels.Count > 0, 0.42f)) OpenCustomLevel(_editor, 0);
                Label(ui, "Del: delete   R: rotate   F: duplicate   G: grid", 996f, 688f, ClMuted, 0.4f);
            }
            if (!string.IsNullOrEmpty(_editorMessage)) Label(ui, _editorMessage, EditorCanvasX + 6f, EditorCanvasY + EditorCanvasH - 18f, ClAccent, 0.46f);
        }

        /// <summary>
        /// Marks the editor changed using the specified ed
        /// </summary>
        /// <param name="ed">The ed</param>
        /// <param name="sandbox">The sandbox</param>
        private void MarkEditorChanged(LevelEditor ed, bool sandbox)
        {
            ed.Status = "Selection updated.";
            if (sandbox) _sandboxDirty = true; else _editorPreviewDirty = true;
        }

        /// <summary>
        /// Draws the editor selection using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="ed">The ed</param>
        /// <param name="view">The view</param>
        /// <param name="rt">The rt</param>
        private void DrawEditorSelection(UiBatch ui, LevelEditor ed, SphericalView view, LevelRuntime rt)
        {
            if (ed.SelectedKind == 0 || ed.SelectedIndex < 0) return;
            float cx = 0, cy = 0, w = 0, h = 0, rot = 0f;
            if (ed.SelectedKind == 1 && ed.SelectedIndex < ed.Level.Platforms.Count)
            {
                PlatformDef p = ed.Level.Platforms[ed.SelectedIndex]; cx = p.X; cy = p.Y; w = p.Width; h = p.Height; rot = p.Rotation;
            }
            else if (ed.SelectedKind == 2 && ed.SelectedIndex < ed.Level.Objects.Count)
            {
                DynamicObjectDef o = ed.Level.Objects[ed.SelectedIndex]; cx = o.X; cy = o.Y; w = o.Width; h = o.Height; rot = o.Rotation;
            }
            else if (ed.SelectedKind == 3 && ed.SelectedIndex < ed.Level.Mechanisms.Count)
            {
                MechanismDef m = ed.Level.Mechanisms[ed.SelectedIndex]; cx = m.X; cy = m.Y; w = Math.Max(24f, m.Width); h = Math.Max(24f, m.Height); rot = m.Rotation;
            }
            else if (ed.SelectedKind == 4 && ed.SelectedIndex < ed.Level.Hazards.Count)
            {
                HazardDef z = ed.Level.Hazards[ed.SelectedIndex]; cx = z.X; cy = z.Y; w = Math.Max(24f, z.Width); h = Math.Max(24f, z.Height); rot = z.Rotation;
            }
            else if (ed.SelectedKind == 5 && ed.SelectedIndex < ed.Level.Pickups.Count)
            {
                PickupDef p = ed.Level.Pickups[ed.SelectedIndex]; cx = p.X; cy = p.Y; w = 36f; h = 36f;
            }
            else return;
            float sx = view.SX(cx), sy = view.SY(cy);
            float sw = Math.Max(14f, view.SW(w)), sh = Math.Max(14f, view.SH(h));
            Color c = new Color(255, 214, 102, 240);
            if (Math.Abs(rot) > 0.01f && ed.SelectedKind == 1)
            {
                float cos = (float)Math.Cos(rot), sin = (float)Math.Sin(rot);
                float[] lx = { -sw * 0.5f, sw * 0.5f, sw * 0.5f, -sw * 0.5f };
                float[] ly = { -sh * 0.5f, -sh * 0.5f, sh * 0.5f, sh * 0.5f };
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    float x1 = sx + lx[i] * cos - ly[i] * sin, y1 = sy + lx[i] * sin + ly[i] * cos;
                    float x2 = sx + lx[j] * cos - ly[j] * sin, y2 = sy + lx[j] * sin + ly[j] * cos;
                    ui.Line(x1, y1, x2, y2, 2.5f, c);
                }
            }
            else ui.Outline(sx - sw * 0.5f - 3f, sy - sh * 0.5f - 3f, sw + 6f, sh + 6f, 2.5f, c);
            ui.Text(ed.SelectedName().ToUpperInvariant(), sx, sy - sh * 0.5f - 20f, c, 0.44f, UiTextAlign.Center);
        }
    }
}
