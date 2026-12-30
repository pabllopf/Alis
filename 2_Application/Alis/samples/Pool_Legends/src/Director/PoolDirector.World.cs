// --------------------------------------------------------------------------
//  File:PoolDirector.World.cs
//  Alis: POOL LEGENDS - 2D table renderer, balls, cue, pockets, aim prediction, lighting, particles and scenario editor view
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.PoolLegends
{
    /// <summary>
    /// The table layout class
    /// </summary>
    internal sealed class TableLayout
    {
        /// <summary>
        /// The scale
        /// </summary>
        public float PlayX, PlayY, Scale;
        /// <summary>
        /// The radius
        /// </summary>
        public float Width, Height, Radius;
        /// <summary>
        /// The outer
        /// </summary>
        public float OuterX, OuterY, OuterW, OuterH;
        /// <summary>
        /// The rail width
        /// </summary>
        public float RailWidth;
        /// <summary>
        /// Xes the world x
        /// </summary>
        /// <param name="worldX">The world</param>
        /// <returns>The float</returns>
        public float X(float worldX) => PlayX + worldX * Scale;
        /// <summary>
        /// Ys the world y
        /// </summary>
        /// <param name="worldY">The world</param>
        /// <returns>The float</returns>
        public float Y(float worldY) => PlayY + worldY * Scale;
        /// <summary>
        /// Ses the world length
        /// </summary>
        /// <param name="worldLength">The world length</param>
        /// <returns>The float</returns>
        public float S(float worldLength) => worldLength * Scale;
        /// <summary>
        /// Worlds the x using the specified screen x
        /// </summary>
        /// <param name="screenX">The screen</param>
        /// <returns>The float</returns>
        public float WorldX(float screenX) => (screenX - PlayX) / Scale;
        /// <summary>
        /// Worlds the y using the specified screen y
        /// </summary>
        /// <param name="screenY">The screen</param>
        /// <returns>The float</returns>
        public float WorldY(float screenY) => (screenY - PlayY) / Scale;
        /// <summary>
        /// Gets the value of the px diameter
        /// </summary>
        public float PxDiameter => 2f * Radius * Scale / 0.84375f;
    }

    /// <summary>
    /// The pool director class
    /// </summary>
    public sealed partial class PoolDirector
    {
        /// <summary>
        /// The table frame world
        /// </summary>
        private const float TableFrameWorld = 0.13f;
        /// <summary>
        /// The cushion world
        /// </summary>
        private const float CushionWorld = 0.038f;

        /// <summary>
        /// Builds the table layout using the specified table
        /// </summary>
        /// <param name="table">The table</param>
        /// <param name="areaX">The area</param>
        /// <param name="areaY">The area</param>
        /// <param name="areaW">The area</param>
        /// <param name="areaH">The area</param>
        /// <param name="offX">The off</param>
        /// <param name="offY">The off</param>
        /// <returns>The table layout</returns>
        private TableLayout BuildTableLayout(PoolTable table, float areaX, float areaY, float areaW, float areaH, float offX = 0f, float offY = 0f)
        {
            float frame = TableFrameWorld;
            float totalW = table.Width + frame * 2f, totalH = table.Height + frame * 2f;
            float scale = Math.Min(areaW / totalW, areaH / totalH);
            float outerW = totalW * scale, outerH = totalH * scale;
            float outerX = areaX + (areaW - outerW) * 0.5f + offX;
            float outerY = areaY + (areaH - outerH) * 0.5f + offY;
            float playX = outerX + frame * scale, playY = outerY + frame * scale;
            return new TableLayout
            {
                PlayX = playX, PlayY = playY, Scale = scale, Width = table.Width, Height = table.Height, Radius = table.BallRadius,
                OuterX = outerX, OuterY = outerY, OuterW = outerW, OuterH = outerH, RailWidth = frame * scale
            };
        }

        /// <summary>
        /// Gets the table layout
        /// </summary>
        /// <returns>The table layout</returns>
        private TableLayout GetTableLayout()
        {
            PoolTable table = _game.Physics != null ? _game.Physics.Table : new PoolTable();
            return BuildTableLayout(table, 16f, 74f, 1002f, 580f, _shakeX, _shakeY);
        }

        /// <summary>
        /// Gets the editor layout
        /// </summary>
        /// <returns>The table layout</returns>
        private TableLayout GetEditorLayout()
        {
            return BuildTableLayout(new PoolTable(), 24f, 86f, 790f, 540f);
        }

        /// <summary>
        /// Gets the value of the current table def
        /// </summary>
        private TableDef CurrentTableDef => TableCatalog.Get(_config.Profile != null ? _config.Profile.SelectedTable : "classic");
        /// <summary>
        /// Gets the value of the current ball set def
        /// </summary>
        private BallSetDef CurrentBallSetDef => BallSetCatalog.Get(_config.Profile != null ? _config.Profile.SelectedBallSet : "classic");
        /// <summary>
        /// Gets the value of the current cue def
        /// </summary>
        private CueDef CurrentCueDef => CueCatalog.Get(_config.Profile != null ? _config.Profile.SelectedCue : "traditional");

        /// <summary>
        /// Rgbs the r
        /// </summary>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        /// <param name="a">The </param>
        /// <returns>The color</returns>
        private static Color Rgb(int r, int g, int b, int a = 255) => new Color(r, g, b, a);
        /// <summary>
        /// Rgbs the mul using the specified r
        /// </summary>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        /// <param name="k">The </param>
        /// <param name="a">The </param>
        /// <returns>The color</returns>
        private static Color RgbMul(int r, int g, int b, float k, int a = 255) => new Color((int)Math.Max(0, Math.Min(255, r * k)), (int)Math.Max(0, Math.Min(255, g * k)), (int)Math.Max(0, Math.Min(255, b * k)), a);

        // ------------------------------------------------------------------
        //  Table, cushions, pockets, rails and markings
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the table base using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="l">The </param>
        /// <param name="def">The def</param>
        /// <param name="drawLighting">The draw lighting</param>
        private void DrawTableBase(UiBatch ui, TableLayout l, TableDef def, bool drawLighting = true)
        {
            float outerX = l.OuterX, outerY = l.OuterY, outerW = l.OuterW, outerH = l.OuterH;
            float playX = l.PlayX, playY = l.PlayY, playW = l.S( l.Width), playH = l.S(l.Height);
            // Simulated shadow under the heavy table.
            ui.Rect(outerX + 14f, outerY + 18f, outerW, outerH, new Color(0, 0, 0, 90));
            ui.Rect(outerX + 22f, outerY + 28f, outerW, outerH, new Color(0, 0, 0, 70));
            // Wood frame and bevel.
            Color wood = Rgb(def.WoodR, def.WoodG, def.WoodB);
            ui.Rect(outerX, outerY, outerW, outerH, wood);
            ui.Outline(outerX, outerY, outerW, outerH, 3f, RgbMul(def.WoodR, def.WoodG, def.WoodB, 1.45f));
            ui.Rect(outerX + 5f, outerY + 5f, outerW - 10f, 4f, RgbMul(def.WoodR, def.WoodG, def.WoodB, 1.35f, 220));
            ui.Rect(outerX + 5f, outerY + 5f, 4f, outerH - 10f, RgbMul(def.WoodR, def.WoodG, def.WoodB, 1.25f, 200));
            ui.Rect(outerX + 5f, outerY + outerH - 9f, outerW - 10f, 4f, RgbMul(def.WoodR, def.WoodG, def.WoodB, 0.62f, 230));
            ui.Rect(outerX + outerW - 9f, outerY + 5f, 4f, outerH - 10f, RgbMul(def.WoodR, def.WoodG, def.WoodB, 0.62f, 230));
            // Inner frame lip just outside the cushions.
            float cushionPx = l.S(CushionWorld);
            Color cushion = Rgb(def.CushionR, def.CushionG, def.CushionB);
            ui.Rect(playX - cushionPx, playY - cushionPx, playW + cushionPx * 2f, playH + cushionPx * 2f, RgbMul(def.WoodR, def.WoodG, def.WoodB, 0.55f));
            // Felt playing surface with procedural cloth texture.
            ui.Rect(playX, playY, playW, playH, Rgb(def.FeltR, def.FeltG, def.FeltB));
            Image felt = GetImage(def.FeltAsset);
            if (felt != null) ui.Image(felt, playX, playY, playW, playH);
            // Cushion segments between pockets.
            float pocketGapCorner = l.S(0.095f);
            float pocketGapSide = l.S(0.100f);
            Color cushionLight = RgbMul(def.CushionR, def.CushionG, def.CushionB, 1.28f);
            Color cushionDark = RgbMul(def.CushionR, def.CushionG, def.CushionB, 0.72f);
            // Top rail segments (top-left corner to top side pocket, side pocket to top-right corner).
            float leftTopEnd = playX + l.S(l.Width * 0.5f) - pocketGapSide;
            float topStart = playX + pocketGapCorner;
            float topMid = playX + l.S(l.Width * 0.5f);
            float topEnd = playX + playW - pocketGapCorner;
            ui.Rect(topStart, playY - cushionPx, Math.Max(0f, (topMid - pocketGapSide) - topStart), cushionPx, cushion);
            ui.Rect(topMid + pocketGapSide, playY - cushionPx, Math.Max(0f, topEnd - (topMid + pocketGapSide)), cushionPx, cushion);
            ui.Rect(topStart, playY - cushionPx, Math.Max(0f, (topMid - pocketGapSide) - topStart), 2f, cushionLight);
            ui.Rect(topMid + pocketGapSide, playY - cushionPx, Math.Max(0f, topEnd - (topMid + pocketGapSide)), 2f, cushionLight);
            // Bottom rail segments.
            float botY = playY + playH;
            ui.Rect(topStart, botY, Math.Max(0f, (topMid - pocketGapSide) - topStart), cushionPx, cushion);
            ui.Rect(topMid + pocketGapSide, botY, Math.Max(0f, topEnd - (topMid + pocketGapSide)), cushionPx, cushion);
            ui.Rect(topStart, botY + cushionPx - 2f, Math.Max(0f, (topMid - pocketGapSide) - topStart), 2f, cushionDark);
            ui.Rect(topMid + pocketGapSide, botY + cushionPx - 2f, Math.Max(0f, topEnd - (topMid + pocketGapSide)), 2f, cushionDark);
            // Left and right rails.
            float leftStart = playY + pocketGapCorner;
            float leftEnd = playY + playH - pocketGapCorner;
            ui.Rect(playX - cushionPx, leftStart, cushionPx, Math.Max(0f, leftEnd - leftStart), cushion);
            ui.Rect(playX + playW, leftStart, cushionPx, Math.Max(0f, leftEnd - leftStart), cushion);
            ui.Rect(playX - cushionPx, leftStart, 2f, Math.Max(0f, leftEnd - leftStart), cushionLight);
            ui.Rect(playX + playW + cushionPx - 2f, leftStart, 2f, Math.Max(0f, leftEnd - leftStart), cushionDark);
            // Thin bright edge where cushion meets cloth.
            Color edge = Rgb(def.AccentR, def.AccentG, def.AccentB, 92);
            ui.Line(playX, playY, playX + playW, playY, 1f, edge);
            ui.Line(playX, playY + playH, playX + playW, playY + playH, 1f, edge);
            ui.Line(playX, playY, playX, playY + playH, 1f, edge);
            ui.Line(playX + playW, playY, playX + playW, playY + playH, 1f, edge);

            // Felt markings: head string and three spots.
            float headX = l.X(l.Width * 0.25f);
            for (float yy = playY + 4f; yy < playY + playH - 4f; yy += 10f)
                ui.Line(headX, yy, headX, Math.Min(playY + playH - 4f, yy + 5f), 1f, new Color(240, 244, 236, 60));
            Image spot = GetImage("Props/spot.bmp");
            float[] spotXs = { l.Width * 0.25f, l.Width * 0.5f, l.Width * 0.75f };
            for (int i = 0; i < spotXs.Length; i++)
            {
                float sx = l.X(spotXs[i]) - 5f, sy = l.Y(l.Height * 0.5f) - 5f;
                if (spot != null) ui.Image(spot, sx, sy, 10f, 10f, new Color(255, 255, 255, 150));
                else ui.Rect(sx + 3f, sy + 3f, 4f, 4f, new Color(240, 240, 230, 160));
            }

            // Pockets (drawn over the cushion gaps).
            Image pocket = GetImage("Props/pocket.bmp");
            float pocketSize = l.S(0.155f);
            for (int i = 0; i < l_CountPockets(); i++)
            {
                (float wx, float wy) = PocketWorld(i);
                float px = l.X(wx) - pocketSize * 0.5f, py = l.Y(wy) - pocketSize * 0.5f;
                if (pocket != null) ui.Image(pocket, px, py, pocketSize, pocketSize);
                else
                {
                    ui.Rect(px + pocketSize * 0.18f, py + pocketSize * 0.18f, pocketSize * 0.64f, pocketSize * 0.64f, new Color(6, 8, 8, 255));
                }
                // Subtle inner highlight ring at pocket mouth.
                ui.Outline(px + pocketSize * 0.12f, py + pocketSize * 0.12f, pocketSize * 0.76f, pocketSize * 0.76f, 1f, new Color(255, 220, 150, 34));
            }

            // Rail sights / diamonds.
            Image diamond = GetImage("Props/diamond.bmp");
            float diamondSize = 9f;
            float topRailY = l.OuterY + l.RailWidth * 0.5f - diamondSize * 0.5f;
            float bottomRailY = l.OuterY + l.OuterH - l.RailWidth * 0.5f - diamondSize * 0.5f;
            float[] longMarks = { 1f / 8f, 2f / 8f, 3f / 8f, 5f / 8f, 6f / 8f, 7f / 8f };
            for (int i = 0; i < longMarks.Length; i++)
            {
                float dx = l.X(l.Width * longMarks[i]) - diamondSize * 0.5f;
                if (diamond != null) { ui.Image(diamond, dx, topRailY, diamondSize, diamondSize); ui.Image(diamond, dx, bottomRailY, diamondSize, diamondSize); }
                else { ui.Rect(dx + 2f, topRailY + 2f, 5f, 5f, new Color(240, 230, 200, 220)); ui.Rect(dx + 2f, bottomRailY + 2f, 5f, 5f, new Color(240, 230, 200, 220)); }
            }
            float leftRailX = l.OuterX + l.RailWidth * 0.5f - diamondSize * 0.5f;
            float rightRailX = l.OuterX + l.OuterW - l.RailWidth * 0.5f - diamondSize * 0.5f;
            float[] shortMarks = { 1f / 4f, 2f / 4f, 3f / 4f };
            for (int i = 0; i < shortMarks.Length; i++)
            {
                float dy = l.Y(l.Height * shortMarks[i]) - diamondSize * 0.5f;
                if (diamond != null) { ui.Image(diamond, leftRailX, dy, diamondSize, diamondSize); ui.Image(diamond, rightRailX, dy, diamondSize, diamondSize); }
                else { ui.Rect(leftRailX + 2f, dy + 2f, 5f, 5f, new Color(240, 230, 200, 220)); ui.Rect(rightRailX + 2f, dy + 2f, 5f, 5f, new Color(240, 230, 200, 220)); }
            }
            // Soft overhead lamp light simulation over the cloth and frame.
            if (drawLighting)
            {
                Image light = GetImage("Effects/table_light.bmp");
                if (light != null) ui.Image(light, outerX - 26f, outerY - 26f, outerW + 52f, outerH + 52f);
                ui.Rect(outerX, outerY, outerW, 2f, new Color(255, 238, 196, 42));
            }
        }

        /// <summary>
        /// Ls the count pockets
        /// </summary>
        /// <returns>The int</returns>
        private int l_CountPockets()
        {
            if (_screen == PoolScreen.Editor)
            {
                if (_editorPreviewPhysics != null) return _editorPreviewPhysics.Table.Pockets.Length;
                return 6;
            }
            return _game.Physics != null ? _game.Physics.Table.Pockets.Length : 6;
        }

        /// <summary>
        /// Pockets the world using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The float float</returns>
        private (float x, float y) PocketWorld(int index)
        {
            PoolTable t = _screen == PoolScreen.Editor && _editorPreviewPhysics != null ? _editorPreviewPhysics.Table : (_game.Physics != null ? _game.Physics.Table : new PoolTable());
            PocketDef p = t.Pockets[Math.Max(0, Math.Min(t.Pockets.Length - 1, index))];
            return (p.X, p.Y);
        }

        // ------------------------------------------------------------------
        //  Balls, cue and prediction rendering
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the table scene using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="l">The </param>
        /// <param name="physics">The physics</param>
        /// <param name="liveGame">The live game</param>
        /// <param name="drawAimAndCue">The draw aim and cue</param>
        /// <param name="selectedEditorBall">The selected editor ball</param>
        private void DrawTableScene(UiBatch ui, TableLayout l, PoolPhysics physics, bool liveGame, bool drawAimAndCue, int selectedEditorBall = -1)
        {
            TableDef tdef = CurrentTableDef; BallSetDef bdef = CurrentBallSetDef; CueDef cdef = CurrentCueDef;
            DrawTableBase(ui, l, tdef);
            if (liveGame && drawAimAndCue) DrawAimHelpers(ui, l);
            DrawBalls(ui, l, physics, bdef, selectedEditorBall);
            if (liveGame && drawAimAndCue) DrawCueStick(ui, l, cdef);
        }

        /// <summary>
        /// Draws the balls using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="l">The </param>
        /// <param name="physics">The physics</param>
        /// <param name="bdef">The bdef</param>
        /// <param name="selectedEditorBall">The selected editor ball</param>
        private void DrawBalls(UiBatch ui, TableLayout l, PoolPhysics physics, BallSetDef bdef, int selectedEditorBall = -1)
        {
            if (physics == null) return;
            // Shadows first so they never overlap neighbouring balls.
            foreach (PoolBall b in physics.Balls)
            {
                if (b.Active)
                {
                    float d = l.PxDiameter;
                    Image shadow = GetImage("Props/ball_shadow.bmp");
                    if (shadow != null) ui.Image(shadow, l.X(b.X) - d * 0.5f + d * 0.10f, l.Y(b.Y) - d * 0.5f + d * 0.13f, d, d);
                }
            }
            foreach (PoolBall b in physics.Balls)
            {
                if (b.Pocketed && b.CaptureProgress < 1f && !(selectedEditorBall == b.Id && !b.Active))
                {
                    float t = PoolMath.Clamp01(b.CaptureProgress);
                    float wx = b.PocketFromX + (b.PocketX - b.PocketFromX) * t;
                    float wy = b.PocketFromY + (b.PocketY - b.PocketFromY) * t;
                    float d = l.PxDiameter * (1f - 0.72f * t);
                    int alpha = (int)(255 * (1f - 0.88f * t));
                    DrawBallSprite(ui, l, b, bdef, l.X(wx), l.Y(wy), d, alpha, t < 0.30f, false);
                    continue;
                }
                if (!b.Active) continue;
                float size = l.PxDiameter;
                DrawBallSprite(ui, l, b, bdef, l.X(b.X), l.Y(b.Y), size, 255, true, b.Id == selectedEditorBall);
            }
        }

        /// <summary>
        /// Draws the ball sprite using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="l">The </param>
        /// <param name="b">The </param>
        /// <param name="bdef">The bdef</param>
        /// <param name="screenX">The screen</param>
        /// <param name="screenY">The screen</param>
        /// <param name="size">The size</param>
        /// <param name="alpha">The alpha</param>
        /// <param name="showNumber">The show number</param>
        /// <param name="selected">The selected</param>
        private void DrawBallSprite(UiBatch ui, TableLayout l, PoolBall b, BallSetDef bdef, float screenX, float screenY, float size, int alpha, bool showNumber, bool selected)
        {
            Image img = GetImage("Balls/ball_" + b.Id + ".bmp");
            float rotation = b.Rotation * 180f / (float)Math.PI;
            if (img != null) ui.Image(img, screenX - size * 0.5f, screenY - size * 0.5f, size, size, new Color(255, 255, 255, alpha), rotation);
            else ui.Rect(screenX - size * 0.45f, screenY - size * 0.45f, size * 0.9f, size * 0.9f, new Color(230, 230, 230, alpha));
            bool ring = bdef.RingAlpha > 0 || _config.Settings.HighContrastBalls || _config.Settings.ColorblindSafe;
            if (ring)
            {
                Image ringImg = GetImage("Props/ghost_ball.bmp");
                Color rc = _config.Settings.HighContrastBalls ? new Color(255, 255, 255, 210) : _config.Settings.ColorblindSafe ? new Color(112, 226, 255, 190) : new Color(bdef.RingR, bdef.RingG, bdef.RingB, bdef.RingAlpha);
                if (ringImg != null) ui.Image(ringImg, screenX - size * 0.52f, screenY - size * 0.52f, size * 1.04f, size * 1.04f, new Color(rc.R, rc.G, rc.B, (int)(rc.A * (alpha / 255f))));
            }
            if (showNumber && b.Id >= 1 && b.Id <= 15 && alpha > 110)
            {
                Image num = GetImage("Balls/num_" + b.Id + ".bmp");
                Color badge = new Color(bdef.BadgeR, bdef.BadgeG, bdef.BadgeB, alpha);
                if (_config.Settings.HighContrastBalls) badge = new Color(255, 255, 255, alpha);
                float ns = size * 0.52f;
                if (num != null) ui.Image(num, screenX - ns * 0.5f, screenY - ns * 0.5f, ns, ns, badge);
            }
            if (selected)
            {
                Image marker = GetImage("Props/aim_marker.bmp");
                if (marker != null) ui.Image(marker, screenX - size * 0.72f, screenY - size * 0.72f, size * 1.44f, size * 1.44f);
            }
        }

        /// <summary>
        /// Draws the cue stick using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="l">The </param>
        /// <param name="cdef">The cdef</param>
        private void DrawCueStick(UiBatch ui, TableLayout l, CueDef cdef)
        {
            if (_game.Physics == null || _game.Match == null || _game.Match.GameOver) return;
            PoolBall cue = _game.Physics.CueBall;
            if (cue == null || !cue.Active || cue.Pocketed) return;
            if (_game.IsAiTurn && !_game.AiPreparing) { /* still drawing while AI settles its aim */ }
            float angle = _game.AimAngle;
            float dirX = (float)Math.Cos(angle), dirY = (float)Math.Sin(angle);
            float gap = 0.055f + _game.CurrentPower * 0.12f;
            if (_game.AiPreparing)
            {
                float progress = PoolMath.Clamp01(_game.AiThinkTimer / Math.Max(0.1f, _game.AiThinkSeconds));
                gap = 0.055f + progress * 0.17f;
            }
            else if (_game.CueAnimState == CueAnimState.FollowThrough) gap = -0.014f;
            else if (_game.CueAnimState == CueAnimState.Recover) gap = 0.018f;
            else if (_game.CueAnimState == CueAnimState.PullBack) gap = 0.09f;
            float r = l.Radius;
            float tipWX = cue.X - dirX * (r + gap), tipWY = cue.Y - dirY * (r + gap);
            float cueLenWorld = 0.93f;
            float centerWX = tipWX - dirX * (cueLenWorld * 0.5f), centerWY = tipWY - dirY * (cueLenWorld * 0.5f);
            Image img = GetImage("Cues/cue_" + cdef.AssetId + ".bmp");
            float width = cueLenWorld * l.Scale, height = width * (20f / 220f);
            float rotationDeg = angle * 180f / (float)Math.PI + 180f;
            if (img != null) ui.Image(img, l.X(centerWX) - width * 0.5f, l.Y(centerWY) - height * 0.5f, width, height, null, rotationDeg);
            else ui.Line(l.X(cue.X), l.Y(cue.Y), l.X(cue.X) - dirX * width, l.Y(cue.Y) - dirY * width, 4f, new Color(214, 170, 100, 255));
            // Small "aim marker" (target reference) on the cue ball when preparing.
            if (Math.Abs(_game.SideSpin) > 0.02f || Math.Abs(_game.TopSpin) > 0.02f)
            {
                // Contact-point preview is drawn in the HUD spin pad; no extra clutter on the table.
            }
        }

        /// <summary>
        /// Draws the aim helpers using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="l">The </param>
        private void DrawAimHelpers(UiBatch ui, TableLayout l)
        {
            if (_game.Physics == null || _game.Match == null || _game.Match.GameOver || _game.IsAiTurn || _game.IsShotInProgress) return;
            PoolBall cue = _game.Physics.CueBall;
            if (cue == null || !cue.Active || cue.Pocketed) return;
            AimHelpMode help = _config.Settings.AimHelp;
            if (help == AimHelpMode.None) return;
            FirstCollisionPrediction first = _game.PredictFirstCollision();
            Color aiming = new Color(255, 240, 180, 210);
            Color targetCol = new Color(132, 236, 170, 225);
            Color bankCol = new Color(255, 204, 104, 230);
            float cx = l.X(cue.X), cy = l.Y(cue.Y);
            if (help == AimHelpMode.BasicLine)
            {
                float ex = first.HasObjectHit ? l.X(first.CueContactX) : l.X(first.EndX);
                float ey = first.HasObjectHit ? l.Y(first.CueContactY) : l.Y(first.EndY);
                ui.Line(cx, cy, ex, ey, 2f, new Color(255, 240, 180, 150));
                DrawLineDots(ui, cx, cy, ex, ey, 16f, new Color(255, 240, 180, 170));
                return;
            }
            if (first.HasObjectHit)
            {
                float contactX = l.X(first.CueContactX), contactY = l.Y(first.CueContactY);
                DrawLineDots(ui, cx, cy, contactX, contactY, 14f, new Color(255, 240, 180, 180));
                Image ghost = GetImage("Props/ghost_ball.bmp");
                float gd = l.PxDiameter;
                if (ghost != null) ui.Image(ghost, contactX - gd * 0.5f, contactY - gd * 0.5f, gd, gd);
                float tx = l.X(first.ObjectX), ty = l.Y(first.ObjectY);
                // Object-ball departure line.
                float olen = 0.34f;
                float ox = tx + first.ObjectDirX * l.S(olen), oy = ty + first.ObjectDirY * l.S(olen);
                DrawArrow(ui, tx, ty, ox, oy, targetCol, 3f);
                // Cue ball tangent deflection line.
                float clen = 0.20f;
                DrawArrow(ui, contactX, contactY, contactX + first.CueDeflectDirX * l.S(clen), contactY + first.CueDeflectDirY * l.S(clen), new Color(150, 210, 255, 190), 2f);
                if (first.PredictedObjectPocket >= 0)
                {
                    (float pxw, float pyw) = PocketWorld(first.PredictedObjectPocket);
                    float px = l.X(pxw), py = l.Y(pyw);
                    DrawLineDots(ui, tx, ty, px, py, 20f, new Color(132, 236, 170, 120));
                    Label(ui, "POCKET", px, py - 18f, targetCol, 0.38f, UiTextAlign.Center);
                }
                if (_config.Settings.ShowAngles)
                {
                    string angleText = "Impact " + Math.Round(first.ImpactAngleDegrees) + " deg";
                    Label(ui, angleText, contactX, contactY - 26f, aiming, 0.42f, UiTextAlign.Center);
                }
            }
            else
            {
                float ex = l.X(first.HasCushion ? first.CushionX : first.EndX), ey = l.Y(first.HasCushion ? first.CushionY : first.EndY);
                DrawLineDots(ui, cx, cy, ex, ey, 14f, new Color(255, 240, 180, 170));
                if (first.HasCushion) ui.Outline(ex - 6f, ey - 6f, 12f, 12f, 2f, bankCol);
            }
            if (help == AimHelpMode.FullTrajectory || help == AimHelpMode.TrainingAssistant)
            {
                TrajectoryPrediction pred = GetCachedPrediction();
                if (pred != null && pred.Valid)
                {
                    DrawPolyline(ui, l, pred.CuePath, new Color(255, 224, 132, 185), 2.4f);
                    DrawPolyline(ui, l, pred.ObjectPath, new Color(132, 236, 170, 230), 2.6f);
                    for (int i = 0; i < pred.BankPoints.Count; i++)
                    {
                        float bx = l.X(pred.BankPoints[i].x), by = l.Y(pred.BankPoints[i].y);
                        Image spark = GetImage("Props/particle_spark.bmp");
                        if (spark != null) ui.Image(spark, bx - 7f, by - 7f, 14f, 14f, bankCol);
                        else ui.Rect(bx - 2f, by - 2f, 4f, 4f, bankCol);
                    }
                    if (pred.PredictedCuePocket >= 0)
                    {
                        (float pxw, float pyw) = PocketWorld(pred.PredictedCuePocket);
                        DrawPocketMarker(ui, l.X(pxw), l.Y(pyw), "CUE", new Color(255, 170, 150, 230));
                    }
                    if (pred.PredictedObjectPocket >= 0)
                    {
                        (float pxw, float pyw) = PocketWorld(pred.PredictedObjectPocket);
                        DrawPocketMarker(ui, l.X(pxw), l.Y(pyw), "POCKET", targetCol);
                    }
                    if (_config.Settings.ShowAngles && pred.SimulationSeconds > 0f)
                    {
                        Label(ui, "Prediction ~" + pred.SimulationSeconds.ToString("0.0") + "s  -  bounces " + pred.CushionBounces, l.PlayX + 8f, l.PlayY + l.S(l.Height) - 18f, new Color(230, 238, 230, 170), 0.38f);
                    }
                }
            }
            if (help == AimHelpMode.TrainingAssistant) DrawTrainingOverlay(ui, l);
        }

        /// <summary>
        /// Draws the training overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="l">The </param>
        private void DrawTrainingOverlay(UiBatch ui, TableLayout l)
        {
            ExerciseDef def = null;
            if (_game.TrainingActive && _game.Training != null) def = _game.Training.Current;
            else if (_game.ChallengeActive && _game.Challenges != null && _game.Challenges.Current != null) def = _game.Challenges.Current.ToExercise();
            if (def == null) return;
            Image marker = GetImage("Props/aim_marker.bmp");
            if (def.ZoneRadius > 0f)
            {
                float zx = l.X(def.ZoneX), zy = l.Y(def.ZoneY);
                float zs = def.ZoneRadius * 2f * l.Scale;
                if (marker != null) ui.Image(marker, zx - zs * 0.5f, zy - zs * 0.5f, zs, zs, new Color(132, 226, 255, 185));
                else ui.Outline(zx - zs * 0.5f, zy - zs * 0.5f, zs, zs, 2f, new Color(132, 226, 255, 190));
                Label(ui, "TARGET ZONE", zx, zy - zs * 0.5f - 16f, new Color(150, 226, 255, 230), 0.38f, UiTextAlign.Center);
            }
            if (def.Balls != null)
            {
                foreach (ScenarioBallDef b in def.Balls)
                {
                    if (b.BallId <= 0) continue;
                    if (b.BallId == def.TargetBallId || b.BallId == def.TargetBallId2)
                    {
                        float bx = l.X(b.X), by = l.Y(b.Y); float ds = l.PxDiameter * 1.55f;
                        if (marker != null) ui.Image(marker, bx - ds * 0.5f, by - ds * 0.5f, ds, ds, b.BallId == def.TargetBallId ? new Color(255, 220, 120, 220) : new Color(132, 226, 255, 180));
                    }
                }
            }
            if (def.TargetPocketIndex >= 0 && def.TargetPocketIndex < 6)
            {
                (float pxw, float pyw) = PocketWorld(def.TargetPocketIndex);
                DrawPocketMarker(ui, l.X(pxw), l.Y(pyw), "TARGET", new Color(255, 220, 120, 230));
            }
        }

        /// <summary>
        /// Draws the pocket marker using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="text">The text</param>
        /// <param name="color">The color</param>
        private void DrawPocketMarker(UiBatch ui, float x, float y, string text, Color color)
        {
            ui.Outline(x - 20f, y - 20f, 40f, 40f, 2f, color);
            Label(ui, text, x, y - 34f, color, 0.38f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the line dots using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x1">The </param>
        /// <param name="y1">The </param>
        /// <param name="x2">The </param>
        /// <param name="y2">The </param>
        /// <param name="dash">The dash</param>
        /// <param name="color">The color</param>
        private void DrawLineDots(UiBatch ui, float x1, float y1, float x2, float y2, float dash, Color color)
        {
            float dx = x2 - x1, dy = y2 - y1;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1f) return;
            float nx = dx / len, ny = dy / len;
            for (float t = dash * 0.45f; t < len; t += dash * 1.8f)
                ui.Rect(x1 + nx * t - 1.5f, y1 + ny * t - 1.5f, 3f, 3f, color);
        }

        /// <summary>
        /// Draws the polyline using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="l">The </param>
        /// <param name="points">The points</param>
        /// <param name="color">The color</param>
        /// <param name="width">The width</param>
        private void DrawPolyline(UiBatch ui, TableLayout l, List<(float x, float y)> points, Color color, float width)
        {
            if (points == null || points.Count < 2) return;
            for (int i = 1; i < points.Count; i++)
                ui.Line(l.X(points[i - 1].x), l.Y(points[i - 1].y), l.X(points[i].x), l.Y(points[i].y), width, color);
        }

        /// <summary>
        /// Draws the arrow using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x1">The </param>
        /// <param name="y1">The </param>
        /// <param name="x2">The </param>
        /// <param name="y2">The </param>
        /// <param name="color">The color</param>
        /// <param name="width">The width</param>
        private void DrawArrow(UiBatch ui, float x1, float y1, float x2, float y2, Color color, float width)
        {
            ui.Line(x1, y1, x2, y2, width, color);
            float dx = x2 - x1, dy = y2 - y1;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1f) return;
            float nx = dx / len, ny = dy / len;
            float ax = x2 - nx * 12f, ay = y2 - ny * 12f;
            ui.Line(x2, y2, ax - ny * 6f, ay + nx * 6f, width, color);
            ui.Line(x2, y2, ax + ny * 6f, ay - nx * 6f, width, color);
        }

        /// <summary>
        /// Gets the cached prediction
        /// </summary>
        /// <returns>The cached prediction</returns>
        private TrajectoryPrediction GetCachedPrediction()
        {
            if (_game.Physics == null || _game.Match == null) return null;
            string key = _game.AimAngle.ToString("F4") + "|" + _game.CurrentPower.ToString("F3") + "|" + _game.SideSpin.ToString("F2") + "|" + _game.TopSpin.ToString("F2") + "|" + _game.Masse.ToString("F2") + "|" + _game.Match.ShotNumber + "|" + _game.Physics.TotalSimulatedTime.ToString("F1");
            if (_cachedPrediction != null && _predictionKey == key) return _cachedPrediction;
            _cachedPrediction = _game.PredictTrajectory();
            _predictionKey = key;
            return _cachedPrediction;
        }

        // ------------------------------------------------------------------
        //  Scenario editor screen
        // ------------------------------------------------------------------

        /// <summary>
        /// The editor preview physics
        /// </summary>
        private PoolPhysics _editorPreviewPhysics;
        /// <summary>
        /// The editor preview dirty
        /// </summary>
        private bool _editorPreviewDirty = true;

        /// <summary>
        /// Marks the editor preview dirty
        /// </summary>
        private void MarkEditorPreviewDirty() { _editorPreviewDirty = true; }

        /// <summary>
        /// Gets the editor preview
        /// </summary>
        /// <returns>The editor preview physics</returns>
        private PoolPhysics GetEditorPreview()
        {
            if (_editorPreviewPhysics == null || _editorPreviewDirty)
            {
                _editorPreviewPhysics = new PoolPhysics();
                _game.Editor.ApplyToPhysics(_editorPreviewPhysics);
                _editorPreviewDirty = false;
            }
            return _editorPreviewPhysics;
        }

        /// <summary>
        /// Editors the ball at using the specified preview
        /// </summary>
        /// <param name="preview">The preview</param>
        /// <param name="wx">The wx</param>
        /// <param name="wy">The wy</param>
        /// <returns>The best</returns>
        private ScenarioBallDef EditorBallAt(PoolPhysics preview, float wx, float wy)
        {
            ScenarioBallDef best = null; float bestD = 0.048f;
            foreach (ScenarioBallDef b in _game.Editor.Scenario.Balls)
            {
                float d = PoolMath.Length(b.X - wx, b.Y - wy);
                if (d < bestD) { bestD = d; best = b; }
            }
            return best;
        }

        /// <summary>
        /// Draws the editor using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawEditor(UiBatch ui)
        {
            DrawBackground(ui, "Backgrounds/bg_practice.bmp", 164);
            DrawHeader(ui, "SCENARIO EDITOR", "Place, move, remove and renumber balls, then save or play your custom billiards situation.");
            TableLayout l = GetEditorLayout();
            PoolPhysics preview = GetEditorPreview();
            // Editor mouse interaction over the table preview.
            bool inTable = _mouseValid && _mouseX >= l.OuterX && _mouseX <= l.OuterX + l.OuterW && _mouseY >= l.OuterY && _mouseY <= l.OuterY + l.OuterH;
            float mwx = l.WorldX(_mouseX), mwy = l.WorldY(_mouseY);
            if (_screen == PoolScreen.Editor)
            {
                if (_leftDown && _editorDraggingBall > 0 && inTable)
                {
                    if (_game.Editor.MoveBall(_editorDraggingBall, mwx, mwy)) MarkEditorPreviewDirty();
                }
                if (!_leftDown) _editorDraggingBall = -1;
                if (_leftPressed && inTable)
                {
                    _leftPressed = false;
                    ScenarioBallDef hit = EditorBallAt(preview, mwx, mwy);
                    if (_editorTool == 0)
                    {
                        _game.Editor.SelectedBallId = hit != null ? hit.BallId : -1;
                        if (hit != null && hit.BallId != 0) _editorDraggingBall = hit.BallId;
                        MarkEditorPreviewDirty();
                    }
                    else if (_editorTool == 1)
                    {
                        if (_game.Editor.AddBall(_editorAddBall, mwx, mwy)) { MarkEditorPreviewDirty(); Sfx("Audio/ball_place.wav", 0.45f); }
                        else ShowToast(_game.Editor.Status, new Color(255, 140, 132, 255), 2f);
                    }
                    else if (_editorTool == 2)
                    {
                        if (_game.Editor.SetCuePosition(mwx, mwy)) { MarkEditorPreviewDirty(); Sfx("Audio/ball_place.wav", 0.45f); }
                        else ShowToast(_game.Editor.Status, new Color(255, 140, 132, 255), 2f);
                    }
                    else if (_editorTool == 3)
                    {
                        if (hit != null && hit.BallId != 0) { _game.Editor.RemoveBall(hit.BallId); MarkEditorPreviewDirty(); Sfx("Audio/ball_place.wav", 0.4f); }
                        else if (hit != null && hit.BallId == 0) ShowToast("The cue ball cannot be removed.", new Color(255, 180, 100, 255), 1.8f);
                    }
                }
                if (_rightPressed && inTable)
                {
                    ScenarioBallDef hit = EditorBallAt(preview, mwx, mwy);
                    if (hit != null && hit.BallId != 0) { _game.Editor.RemoveBall(hit.BallId); MarkEditorPreviewDirty(); Sfx("Audio/ball_place.wav", 0.4f); }
                }
            }
            preview = GetEditorPreview();
            // Mini background behind the preview table.
            ui.Rect(18f, 74f, 806f, 592f, new Color(5, 12, 10, 130));
            DrawTableScene(ui, l, preview, false, false, _game.Editor.SelectedBallId);
            if (inTable && _screen == PoolScreen.Editor)
            {
                ui.Outline(l.X(mwx) - 7f, l.Y(mwy) - 7f, 14f, 20f, 1.5f, _editorTool == 3 ? new Color(255, 130, 120, 200) : new Color(255, 230, 160, 190));
            }
            Label(ui, "Selected: " + (_game.Editor.SelectedBallId >= 0 ? "ball " + _game.Editor.SelectedBallId : "none") + "   |   Tool: " + EditorToolName(_editorTool) + "   |   Right-click removes a ball", 26f, 650f, ClMuted, 0.42f);
            if (_game.Editor.Scenario.Balls.Count == 0) _game.Editor.NewEmpty();

            // Right control panel.
            float x = 834f, y = 78f, w = 430f;
            UiWidgets.Panel(ui, x, y, w, 590f, Theme, true, true);
            float cx = x + 16f, cy = y + 12f, cw = w - 32f;
            Label(ui, _game.Editor.Scenario.Name.ToUpperInvariant(), cx, cy, ClAccent, 0.6f); cy += 22f;
            DrawWrapped(ui, "Tool: " + EditorToolName(_editorTool) + " - " + EditorToolHint(_editorTool), cx, cy, cw, ClMuted, 0.42f, 2); cy += 38f;
            float bw = (cw - 8f) / 2f;
            string[] toolNames = { "SELECT / MOVE", "ADD BALL", "PLACE CUE", "REMOVE" };
            for (int i = 0; i < 4; i++)
            {
                float bx = cx + (i % 2) * (bw + 8f), by = cy + (i / 2) * 32f;
                if (Button(ui, bx, by, bw, 28f, toolNames[i], _editorTool == i, true, 0.42f)) _editorTool = i;
            }
            cy += 70f;
            Label(ui, "ADD BALL NUMBER", cx, cy, ClAccentSoft, 0.46f); cy += 18f;
            if (Button(ui, cx, cy, 42f, 28f, "<", false, true, 0.46f)) { _editorAddBall = _editorAddBall <= 1 ? 15 : _editorAddBall - 1; }
            Label(ui, "Ball " + _editorAddBall + "", cx + 52f, cy + 5f, ClText, 0.5f);
            if (Button(ui, cx + cw - 42f, cy, 42f, 28f, ">", false, true, 0.46f)) { _editorAddBall = _editorAddBall >= 15 ? 1 : _editorAddBall + 1; }
            cy += 36f;
            ScenarioBallDef sel = _game.Editor.FindBall(_game.Editor.SelectedBallId);
            if (sel != null)
            {
                Label(ui, "SELECTED BALL " + sel.BallId + "  -  " + sel.Kind + "  at " + sel.X.ToString("0.00") + ", " + sel.Y.ToString("0.00"), cx, cy, ClText, 0.42f); cy += 21f;
                if (sel.BallId != 0)
                {
                    if (Button(ui, cx, cy, bw, 26f, "NUMBER -", false, true, 0.38f)) { int nn = sel.BallId <= 1 ? 15 : sel.BallId - 1; if (_game.Editor.ChangeBallNumber(sel.BallId, nn)) MarkEditorPreviewDirty(); }
                    if (Button(ui, cx + bw + 8f, cy, bw, 26f, "NUMBER +", false, true, 0.38f)) { int nn = sel.BallId >= 15 ? 1 : sel.BallId + 1; if (_game.Editor.ChangeBallNumber(sel.BallId, nn)) MarkEditorPreviewDirty(); }
                    cy += 30f;
                    if (Button(ui, cx, cy, bw, 26f, "TYPE <", false, true, 0.38f)) { BallKind[] kinds = (BallKind[])Enum.GetValues(typeof(BallKind)); int ki = ((int)sel.Kind - 1 + kinds.Length) % kinds.Length; _game.Editor.SetBallKind(sel.BallId, kinds[ki]); MarkEditorPreviewDirty(); }
                    if (Button(ui, cx + bw + 8f, cy, bw, 26f, "TYPE >", false, true, 0.38f)) { BallKind[] kinds = (BallKind[])Enum.GetValues(typeof(BallKind)); int ki = ((int)sel.Kind + 1) % kinds.Length; _game.Editor.SetBallKind(sel.BallId, kinds[ki]); MarkEditorPreviewDirty(); }
                    cy += 30f;
                    if (Button(ui, cx, cy, cw, 26f, "REMOVE SELECTED", false, sel.BallId != 0, 0.4f)) { _game.Editor.RemoveBall(sel.BallId); MarkEditorPreviewDirty(); }
                    cy += 30f;
                }
                else { Label(ui, "The cue ball can be moved with PLACE CUE or drag.", cx, cy, ClMuted, 0.38f); cy += 24f; }
            }
            else { Label(ui, "No ball selected. Use SELECT / MOVE and click a ball.", cx, cy, ClMuted, 0.38f); cy += 24f; }
            cy += 2f;
            Label(ui, "PRESET LIBRARY  " + (_editorPreset + 1) + "/" + ScenarioCatalog.All.Length + "  -  " + ScenarioCatalog.All[_editorPreset].Name, cx, cy, ClAccentSoft, 0.44f); cy += 24f;
            float third = (cw - 16f) / 3f;
            if (Button(ui, cx, cy, third, 28f, "< PRESET", false, true, 0.36f)) { _editorPreset = (_editorPreset - 1 + ScenarioCatalog.All.Length) % ScenarioCatalog.All.Length; }
            if (Button(ui, cx + third + 8f, cy, third, 28f, "LOAD PRESET", true, true, 0.38f)) { _game.Editor.LoadPredefined(_editorPreset); MarkEditorPreviewDirty(); ShowToast(_game.Editor.Status, ClGood, 1.8f); }
            if (Button(ui, cx + (third + 8f) * 2f, cy, third, 28f, "PRESET >", false, true, 0.36f)) { _editorPreset = (_editorPreset + 1) % ScenarioCatalog.All.Length; }
            cy += 34f;
            if (Button(ui, cx, cy, cw, 28f, "EMPTY TABLE", false, true, 0.42f)) { _game.Editor.NewEmpty(); MarkEditorPreviewDirty(); }
            cy += 38f;
            Label(ui, "SAVE / LOAD CUSTOM SLOT  " + _editorSaveSlot, cx, cy, ClAccentSoft, 0.44f); cy += 22f;
            if (Button(ui, cx, cy, third, 28f, "< SLOT", false, true, 0.38f)) _editorSaveSlot = _editorSaveSlot <= 1 ? 3 : _editorSaveSlot - 1;
            if (Button(ui, cx + third + 8f, cy, third, 28f, "SAVE", true, true, 0.4f))
            {
                _game.Editor.Scenario.Id = "custom" + _editorSaveSlot;
                PoolScenario copy = ScenarioCatalog.Clone(_game.Editor.Scenario);
                bool ok = PoolSaveSystem.SaveScenario(_config.Directory, copy, out string err);
                ShowToast(ok ? "Saved scenario to slot " + _editorSaveSlot + "." : err, ok ? ClGood : ClBad, 2f); Sfx(ok ? "Audio/ui_button.wav" : "Audio/foul.wav", 0.45f);
            }
            if (Button(ui, cx + (third + 8f) * 2f, cy, third, 28f, "SLOT >", false, true, 0.38f)) _editorSaveSlot = _editorSaveSlot >= 3 ? 1 : _editorSaveSlot + 1;
            cy += 32f;
            if (Button(ui, cx, cy, bw, 28f, "LOAD CUSTOM SLOT " + _editorSaveSlot, false, true, 0.36f))
            {
                PoolScenario s = PoolSaveSystem.LoadScenario(_config.Directory, "custom" + _editorSaveSlot, out string err);
                if (s != null) { _game.Editor.LoadScenario(s); MarkEditorPreviewDirty(); Sfx("Audio/ui_button.wav", 0.4f); ShowToast("Loaded custom slot " + _editorSaveSlot + ".", ClGood, 1.8f); }
                else ShowToast(err, ClBad, 2f);
            }
            if (Button(ui, cx + bw + 8f, cy, bw, 28f, "LOAD SAVED SCENARIOS", false, true, 0.34f))
            {
                List<PoolScenario> saved = PoolSaveSystem.ListScenarios(_config.Directory);
                if (saved.Count > 0) { _game.Editor.LoadScenario(saved[0]); MarkEditorPreviewDirty(); ShowToast("Loaded " + saved[0].Name, ClGood, 1.8f); }
                else ShowToast("No saved custom scenarios yet.", ClMuted, 1.8f);
            }
            cy += 36f;
            if (Button(ui, cx, cy, cw, 26f, "OPPONENT: " + (_editorVersusAi ? "AI MATCH (" + PoolNames.RulesName(ScenarioRulesForPlay()) + ")" : "PRACTICE / FREE PLAY"), _editorVersusAi, true, 0.4f)) { _editorVersusAi = !_editorVersusAi; }
            cy += 32f;
            if (Button(ui, cx, cy, bw, 34f, "PLAY SCENARIO", true, true, 0.44f)) PlayScenario(ScenarioCatalog.Clone(_game.Editor.Scenario), _editorVersusAi);
            if (Button(ui, cx + bw + 8f, cy, bw, 34f, "BACK TO MENU", false, true, 0.42f)) GoToScreen(PoolScreen.MainMenu);
            cy += 42f;
            DrawWrapped(ui, _game.Editor.Status + "  |  Balls: " + _game.Editor.Scenario.Balls.Count + "  -  Play mode: " + _game.Editor.Scenario.PlayMode, cx, cy, cw, ClMuted, 0.38f, 2);
        }

        /// <summary>
        /// Scenarioes the rules for play
        /// </summary>
        /// <returns>The rules mode</returns>
        private RulesMode ScenarioRulesForPlay()
        {
            PoolScenario s = _game.Editor.Scenario;
            switch (s.PlayMode)
            {
                case ScenarioPlayMode.EightBall: return RulesMode.EightBall;
                case ScenarioPlayMode.NineBall: return RulesMode.NineBall;
                case ScenarioPlayMode.TenBall: return RulesMode.TenBall;
                case ScenarioPlayMode.StraightPool: return RulesMode.StraightPool;
                default: return RulesMode.FreePractice;
            }
        }

        /// <summary>
        /// Editors the tool name using the specified tool
        /// </summary>
        /// <param name="tool">The tool</param>
        /// <returns>The string</returns>
        private static string EditorToolName(int tool)
        {
            switch (tool) { case 1: return "Add Ball"; case 2: return "Place Cue"; case 3: return "Remove"; default: return "Select / Move"; }
        }

        /// <summary>
        /// Editors the tool hint using the specified tool
        /// </summary>
        /// <param name="tool">The tool</param>
        /// <returns>The string</returns>
        private static string EditorToolHint(int tool)
        {
            switch (tool)
            {
                case 1: return "click an empty spot to add ball " + "number";
                case 2: return "click to place the cue ball on a free spot";
                case 3: return "click a ball to remove it (cue cannot be removed)";
                default: return "click a ball to select it, drag to reposition";
            }
        }
    }
}
