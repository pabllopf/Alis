// --------------------------------------------------------------------------
//  File:BreakoutDirector.Playfield.cs
//  Alis: BREAKOUT ULTIMATE ARCADE EDITION - playfield, HUD, blocks, obstacles and effects rendering
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.Breakout
{
    /// <summary>
    /// The breakout director class
    /// </summary>
    public sealed partial class BreakoutDirector
    {
        /// <summary>
        /// Returns the color using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color ToColor(ColorRgba c, int alpha = 255)
        {
            return new Color((int)c.R, (int)c.G, (int)c.B, Math.Max(0, Math.Min(255, alpha)));
        }

        /// <summary>
        /// Adds the alpha using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color WithAlpha(Color c, int alpha)
        {
            return new Color((int)c.R, (int)c.G, (int)c.B, Math.Max(0, Math.Min(255, alpha)));
        }

        /// <summary>
        /// Blocks the sprite key using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The string</returns>
        private static string BlockSpriteKey(BlockType type)
        {
            switch (type)
            {
                case BlockType.Basic: return "basic";
                case BlockType.Resistant: return "resistant";
                case BlockType.Armored: return "armored";
                case BlockType.Explosive: return "explosive";
                case BlockType.Indestructible: return "indestructible";
                case BlockType.Bonus: return "bonus";
                case BlockType.PowerUp: return "powerup";
                case BlockType.Regenerative: return "regenerative";
                case BlockType.Electric: return "electric";
                default: return "multicolor";
            }
        }

        /// <summary>
        /// Draws the playfield screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPlayfieldScreen(UiBatch ui)
        {
            DrawTopArcadeBar(ui);
            DrawPlayfieldWorld(ui);
            DrawArcadeHud(ui);
        }

        /// <summary>
        /// Draws the top arcade bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawTopArcadeBar(UiBatch ui)
        {
            UiWidgets.Panel(ui, 0f, 0f, 1280f, 60f, Theme, false, false);
            Image logo = GetImage("app.bmp");
            if (logo != null) ui.Image(logo, 12f, 6f, 46f, 46f);
            Label(ui, "BREAKOUT", 66f, 14f, Theme.Accent, 1.12f, UiTextAlign.Left, false);
            Label(ui, "ULTIMATE ARCADE EDITION", 220f, 22f, Theme.MutedText, 0.66f, UiTextAlign.Left, false);
            UiWidgets.Chip(ui, 500f, 14f, 210f, 32f, T(BreakoutGame.ModeName(_game.Mode)), Theme, Theme.AccentSoft, 0.72f);
            if (_game.ActiveChallenge != null) UiWidgets.Chip(ui, 720f, 14f, 220f, 32f, _game.ActiveChallenge.Name, Theme, Theme.Accent, 0.72f);
            Label(ui, "F8 " + SampleLocalization.CurrentLanguageName + "   F11 FULLSCREEN", 948f, 22f, Theme.MutedText, 0.62f, UiTextAlign.Left, false);
            if (_game.Screen == BreakoutScreen.Playing && Button(ui, 1170f, 13f, 96f, 34f, "PAUSE", false, true, 0.68f)) _game.Pause();
        }

        /// <summary>
        /// Backgrounds the file using the specified level
        /// </summary>
        /// <param name="level">The level</param>
        /// <returns>The string</returns>
        private string BackgroundFile(LevelDefinition level)
        {
            string style = level != null ? level.BackgroundStyle : "neon";
            string path = "Backgrounds/bg_" + style + ".bmp";
            if (GetImage(path) != null) return path;
            return "Backgrounds/bg_neon.bmp";
        }

        /// <summary>
        /// Draws the playfield world using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPlayfieldWorld(UiBatch ui)
        {
            LevelDefinition level = _game.CurrentLevel;
            ColorRgba primary = level.PrimaryColor;
            ColorRgba accent = level.AccentColor;
            Image bg = GetImage(BackgroundFile(level));
            if (bg != null) ui.BackgroundImage(bg, PlayX, PlayY, PlayW, PlayH);
            else ui.Rect(PlayX, PlayY, PlayW, PlayH, new Color(10, 12, 34, 255));
            ui.Rect(PlayX, PlayY, PlayW, PlayH, new Color(3, 4, 14, 78));
            // Animated ambient lane lines and stars.
            for (int i = 0; i < 8; i++)
            {
                float y = PlayY + 80f + i * 72f;
                float pulse = 0.12f + 0.08f * (float)Math.Sin(_time * 1.2f + i * 0.8f);
                ui.Line(PlayX + 4f, y, PlayX + PlayW - 4f, y, 1f, ToColor(primary, (int)(pulse * 150)));
            }
            for (int i = 0; i < 26; i++)
            {
                float sx = PlayX + ((i * 137 + 53) % (int)PlayW);
                float sy = PlayY + ((i * 211 + (int)(_time * 18f * (1 + i % 3))) % (int)PlayH);
                ui.Rect(sx, sy, 2f, 2f, new Color(210, 230, 255, 60 + (i % 4) * 18));
            }
            // Playfield neon frame.
            DrawNeonFrame(ui, PlayX, PlayY, PlayW, PlayH, ToColor(primary, 230), ToColor(accent, 170));
            // Side walls slight glow.
            ui.Line(PlayX, PlayY, PlayX, PlayY + PlayH, 3f, ToColor(primary, 190));
            ui.Line(PlayX + PlayW, PlayY, PlayX + PlayW, PlayY + PlayH, 3f, ToColor(primary, 190));

            DrawObstacles(ui);
            DrawBlocks(ui);
            DrawShield(ui);
            DrawDrops(ui);
            DrawLasers(ui);
            DrawBalls(ui);
            DrawPaddle(ui);
            DrawParticles(ui);
            DrawFloatingTexts(ui);
            if (_game.LevelFlash > 0f)
                ui.Rect(PlayX, PlayY, PlayW, PlayH, new Color(255, 255, 255, (int)(50 * _game.LevelFlash)));
            if (_game.BannerTimer > 0f && !string.IsNullOrEmpty(_game.BannerText))
            {
                float alpha = Math.Min(1f, _game.BannerTimer * 2f);
                string text = T(_game.BannerText);
                float tw = BitmapFont.MeasureWidth(text, 1.0f) + 64f;
                float bx = PlayX + (PlayW - tw) * 0.5f, by = PlayY + 24f;
                UiWidgets.Panel(ui, bx, by, tw, 46f, Theme, true, true);
                ui.Text(text, PlayX + PlayW * 0.5f, by + 14f, new Color(255, 248, 220, (int)(255 * alpha)), 1.0f, UiTextAlign.Center);
            }
            if (_game.Screen == BreakoutScreen.Playing && _game.BannerTimer <= 0.4f)
            {
                bool hasStuck = _game.Balls.Any(b => b.State == BallState.Stuck);
                if (hasStuck)
                    ui.Text(T("PRESS SPACE TO LAUNCH"), PlayX + PlayW * 0.5f, PlayY + PlayH - 132f, new Color(232, 244, 255, 200), 0.86f, UiTextAlign.Center);
                if (_game.HasEffect(PowerUpType.Laser))
                    ui.Text(T("LASER READY - PRESS F OR UP TO FIRE"), PlayX + PlayW * 0.5f, PlayY + PlayH - 108f, new Color(255, 96, 120, 205), 0.72f, UiTextAlign.Center);
            }
            if (_game.ShowHitboxes)
            {
                foreach (Block b in _game.Blocks) if (b.Alive) ui.Outline(b.X + PlayX, b.Y + PlayY, b.Width, b.Height, 1f, new Color(255, 255, 255, 130));
            }
        }

        /// <summary>
        /// Draws the neon frame using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="color">The color</param>
        /// <param name="glow">The glow</param>
        private void DrawNeonFrame(UiBatch ui, float x, float y, float w, float h, Color color, Color glow)
        {
            ui.Outline(x - 3f, y - 3f, w + 6f, h + 6f, 5f, WithAlpha(color, 42));
            ui.Outline(x, y, w, h, 2f, color);
            ui.Rect(x, y, 76f, 4f, glow);
            ui.Rect(x + w - 76f, y, 76f, 4f, glow);
            ui.Rect(x, y + h - 4f, 46f, 4f, glow);
            ui.Rect(x, y + h - 4f, 4f, 46f, glow);
            ui.Rect(x + w - 4f, y + h - 46f, 4f, 46f, glow);
        }

        /// <summary>
        /// Draws the blocks using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBlocks(UiBatch ui)
        {
            foreach (Block b in _game.Blocks)
            {
                float offX = b.ShakeTimer > 0f ? (float)Math.Sin(_time * 90f + b.Id) * b.ShakeTimer * 6f : 0f;
                float x = PlayX + b.X + offX, y = PlayY + b.Y;
                if (!b.Alive)
                {
                    if (b.DestroyAnim > 0f)
                    {
                        float t = Math.Max(0f, Math.Min(1f, b.DestroyAnim / 0.32f));
                        float grow = (1f - t) * 16f;
                        ColorRgba c = _game.BlockColor(b);
                        ui.Rect(x - grow, y - grow * 0.4f, b.Width + grow * 2f, b.Height + grow * 0.8f, ToColor(c, (int)(140 * t)));
                    }
                    continue;
                }
                Image sprite = GetImage("Sprites/block_" + BlockSpriteKey(b.Type) + ".bmp");
                ColorRgba col = _game.BlockColor(b);
                if (sprite != null) ui.Image(sprite, x, y, b.Width, b.Height, new Color(255, 255, 255, 255));
                else
                {
                    ui.Rect(x, y, b.Width, b.Height, ToColor(col));
                    ui.Outline(x, y, b.Width, b.Height, 1.5f, new Color(255, 255, 255, 110));
                }
                if (b.Type == BlockType.Multicolor)
                    ui.Rect(x + 2f, y + 2f, b.Width - 4f, 4f, ToColor(col, 230));
                if (b.Type == BlockType.Explosive)
                {
                    float p = 0.5f + 0.5f * (float)Math.Sin(_time * 6f + b.Id);
                    ui.Outline(x + 2f, y + 1f, b.Width - 4f, b.Height - 2f, 1.5f, new Color(255, 180, 92, (int)(120 + 120 * p)));
                }
                if (b.Type == BlockType.Electric)
                {
                    float p = (float)Math.Abs(Math.Sin(_time * 18f + b.Id * 1.7f));
                    ui.Rect(x + 8f + p * (b.Width - 20f), y + 3f, 3f, b.Height - 6f, new Color(255, 255, 190, 180));
                }
                if (b.Type == BlockType.Bonus)
                {
                    float p = 0.5f + 0.5f * (float)Math.Sin(_time * 4f + b.Id);
                    ui.Outline(x - 2f, y - 2f, b.Width + 4f, b.Height + 4f, 1.5f, new Color(255, 230, 130, (int)(70 + 150 * p)));
                }
                if (b.MaxHp > 1 && b.Hp > 0 && b.Hp < b.MaxHp)
                {
                    int cracks = b.MaxHp - b.Hp;
                    for (int i = 0; i < cracks; i++)
                    {
                        float cx = x + 10f + (i * 17 + b.Id * 5) % (int)Math.Max(12f, b.Width - 20f);
                        ui.Line(cx, y + 4f, cx + 7f, y + b.Height - 4f, 1.6f, new Color(10, 12, 22, 190));
                    }
                }
                if (b.Hp > 1 && b.Type == BlockType.Armored)
                {
                    for (int i = 0; i < b.Hp; i++) ui.Rect(x + 5f + i * 8f, y + b.Height - 6f, 5f, 3f, new Color(255, 255, 255, 210));
                }
                if (b.HitFlash > 0f)
                    ui.Rect(x, y, b.Width, b.Height, new Color(255, 255, 255, (int)(210 * Math.Min(1f, b.HitFlash))));
            }
        }

        /// <summary>
        /// Draws the obstacles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawObstacles(UiBatch ui)
        {
            foreach (Obstacle ob in _game.Obstacles)
            {
                float x = PlayX + ob.X, y = PlayY + ob.Y;
                switch (ob.Type)
                {
                    case ObstacleType.MovingBarrier:
                    case ObstacleType.InternalWall:
                    case ObstacleType.SlidingBlock:
                    {
                        ui.Rect(x - 4f, y - 4f, ob.Width + 8f, ob.Height + 8f, new Color(255, 128, 200, 30));
                        ui.Rect(x, y, ob.Width, ob.Height, new Color(58, 34, 68, 245));
                        ui.Outline(x, y, ob.Width, ob.Height, 2f, new Color(255, 118, 196, 235));
                        if (ob.Type == ObstacleType.InternalWall)
                            for (int i = 0; i < 5; i++) ui.Line(x + 2f, y + i * ob.Height / 5f + 6f, x + ob.Width - 2f, y + i * ob.Height / 5f + 2f, 2f, new Color(255, 196, 90, 150));
                        else
                            ui.Rect(x + 4f, y + 2f, ob.Width - 8f, 2f, new Color(255, 190, 228, 180));
                        if (!string.IsNullOrEmpty(ob.Label)) ui.Text(T(ob.Label), x + ob.Width * 0.5f, y - 15f, new Color(255, 190, 228, 190), 0.62f, UiTextAlign.Center);
                        break;
                    }
                    case ObstacleType.RotatingBarrier:
                    {
                        float cx = PlayX + ob.CenterX, cy = PlayY + ob.CenterY;
                        float cos = (float)Math.Cos(ob.Angle), sin = (float)Math.Sin(ob.Angle);
                        float half = ob.Width * 0.5f;
                        ui.Line(cx - cos * half, cy - sin * half, cx + cos * half, cy + sin * half, ob.Height + 8f, new Color(255, 118, 196, 50));
                        ui.Line(cx - cos * half, cy - sin * half, cx + cos * half, cy + sin * half, ob.Height, new Color(255, 140, 210, 240));
                        ui.Rect(cx - 8f, cy - 8f, 16f, 16f, new Color(255, 214, 120, 255));
                        ui.Outline(cx - 8f, cy - 8f, 16f, 16f, 2f, new Color(40, 24, 50, 255));
                        break;
                    }
                    case ObstacleType.TemporaryBarrier:
                    {
                        bool solid = ob.IsSolid;
                        float period = Math.Max(0.1f, ob.Period);
                        float phase = (ob.Phase % period) / period;
                        if (solid)
                        {
                            ui.Rect(x, y, ob.Width, ob.Height, new Color(90, 76, 246, 220));
                            ui.Outline(x, y, ob.Width, ob.Height, 2f, new Color(178, 166, 255, 245));
                            for (int i = 0; i < 6; i++) ui.Rect(x + 10f + i * (ob.Width - 20f) / 6f, y + 3f, 10f, ob.Height - 6f, new Color(210, 204, 255, 160));
                        }
                        else
                        {
                            ui.Outline(x, y, ob.Width, ob.Height, 1.5f, new Color(150, 140, 255, 95));
                            ui.Text(T("OFF") + " " + (int)((1f - phase / Math.Max(0.05f, ob.OnFraction)) * 100f) + "%", x + ob.Width * 0.5f, y - 16f, new Color(170, 164, 255, 170), 0.62f, UiTextAlign.Center);
                        }
                        break;
                    }
                    case ObstacleType.BounceField:
                    {
                        float cx = PlayX + ob.CenterX, cy = PlayY + ob.CenterY;
                        float r = Math.Min(ob.Width, ob.Height) * 0.5f;
                        float pulse = 0.5f + 0.5f * (float)Math.Sin(_time * 4f + ob.Id);
                        ui.Rect(cx - r, cy - r, r * 2f, r * 2f, new Color(255, 156, 58, 34));
                        ui.Outline(cx - r, cy - r, r * 2f, r * 2f, 1.5f, new Color(255, 186, 86, (int)(150 + 80 * pulse)));
                        ui.Outline(cx - r * 0.68f, cy - r * 0.68f, r * 1.36f, r * 1.36f, 1.5f, new Color(255, 214, 138, 135));
                        ui.Outline(cx - r * 0.34f, cy - r * 0.34f, r * 0.68f, r * 0.68f, 2f, new Color(255, 236, 190, 190));
                        ui.Text("BOUNCE x" + ob.Strength.ToString("0.0", CultureInfo.InvariantCulture), cx, cy - 8f, new Color(255, 224, 174, 210), 0.64f, UiTextAlign.Center);
                        break;
                    }
                    case ObstacleType.Portal:
                    {
                        float cx = PlayX + ob.CenterX, cy = PlayY + ob.CenterY;
                        float r = Math.Min(ob.Width, ob.Height) * 0.5f;
                        float pulse = 0.5f + 0.5f * (float)Math.Sin(_time * 5f + ob.Id);
                        for (int ring = 0; ring < 3; ring++)
                        {
                            float rr = r * (1f - ring * 0.22f);
                            ui.Rect(cx - rr, cy - rr, rr * 2f, rr * 2f, new Color(160, 108, 255, 25 + ring * 16));
                            ui.Outline(cx - rr, cy - rr, rr * 2f, rr * 2f, 2f, new Color(190, 144, 255, (int)(150 + 80 * pulse - ring * 25)));
                        }
                        float a = _time * 2.4f + ob.Id;
                        ui.Rect(cx + (float)Math.Cos(a) * r * 0.72f - 3f, cy + (float)Math.Sin(a) * r * 0.72f - 3f, 6f, 6f, new Color(236, 220, 255, 240));
                        ui.Text(ob.Label, cx, cy + r + 6f, new Color(200, 180, 255, 190), 0.62f, UiTextAlign.Center, false);
                        break;
                    }
                    case ObstacleType.SpeedZone:
                    {
                        ui.Rect(x, y, ob.Width, ob.Height, new Color(72, 232, 176, 30));
                        ui.Outline(x, y, ob.Width, ob.Height, 1.5f, new Color(108, 244, 190, 140));
                        for (int i = 0; i < 4; i++)
                        {
                            float cx = x + 30f + ((i * 58f + _time * 70f) % Math.Max(1f, ob.Width - 40f));
                            ui.Line(cx - 10f, y + 16f, cx + 4f, y + ob.Height * 0.5f, 2f, new Color(144, 255, 206, 190));
                            ui.Line(cx + 4f, y + ob.Height * 0.5f, cx - 10f, y + ob.Height - 16f, 2f, new Color(144, 255, 206, 190));
                        }
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Draws the shield using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawShield(UiBatch ui)
        {
            if (!_game.HasEffect(PowerUpType.Shield)) return;
            float remaining = _game.EffectRemaining(PowerUpType.Shield);
            float flash = _game.ShieldStrength;
            float y = PlayY + BreakoutGame.ShieldY;
            float pulse = 0.55f + 0.35f * (float)Math.Sin(_time * 8f);
            ui.Rect(PlayX + 3f, y - 4f, PlayW - 6f, 8f, new Color(78, 214, 255, (int)(55 + 70 * flash + 35 * pulse)));
            ui.Line(PlayX + 3f, y, PlayX + PlayW - 3f, y, 3f + flash * 3f, new Color(120, 236, 255, (int)(150 + 105 * Math.Max(flash, pulse))));
            ui.Line(PlayX + 3f, y - 8f, PlayX + PlayW - 3f, y - 8f, 1f, new Color(78, 214, 255, (int)(80 + 70 * pulse)));
            ui.Text("SHIELD " + remaining.ToString("0.0", CultureInfo.InvariantCulture) + "s", PlayX + PlayW * 0.5f, y + 8f, new Color(140, 230, 255, 200), 0.62f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the drops using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDrops(UiBatch ui)
        {
            foreach (PowerUpDrop drop in _game.Drops)
            {
                ColorRgba col = PowerUpSystem.Color(drop.Type);
                float sx = PlayX + drop.X, sy = PlayY + drop.Y;
                float pulse = 0.5f + 0.5f * (float)Math.Sin(_time * 8f + drop.Spin);
                ui.Rect(sx - 26f, sy - 26f, 52f, 52f, ToColor(col, 28 + (int)(20 * pulse)));
                Image icon = GetImage("Sprites/" + PowerUpSystem.IconKey(drop.Type) + ".bmp");
                if (icon != null) ui.Image(icon, sx - 22f, sy - 22f, 44f, 44f, new Color(255, 255, 255, 255));
                else
                {
                    ui.Rect(sx - 16f, sy - 16f, 32f, 32f, ToColor(col, 230));
                    ui.Text(PowerUpSystem.ShortName(drop.Type), sx, sy - 6f, new Color(255, 255, 255, 255), 0.66f, UiTextAlign.Center);
                }
                ui.Outline(sx - 20f, sy - 20f, 40f, 40f, 1.5f, new Color(255, 255, 255, 130 + (int)(80 * pulse)));
            }
        }

        /// <summary>
        /// Draws the lasers using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawLasers(UiBatch ui)
        {
            foreach (LaserShot shot in _game.Lasers)
            {
                if (!shot.Active) continue;
                float sx = PlayX + shot.X, sy = PlayY + shot.Y;
                ui.Rect(sx - 5f, sy - 18f, 10f, 38f, new Color(255, 60, 100, 55));
                ui.Rect(sx - 2f, sy - 16f, 4f, 34f, new Color(255, 160, 184, 245));
                ui.Rect(sx - 1f, sy - 16f, 2f, 34f, new Color(255, 255, 255, 255));
            }
        }

        /// <summary>
        /// Draws the balls using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBalls(UiBatch ui)
        {
            bool fire = _game.HasEffect(PowerUpType.Fireball);
            foreach (Ball ball in _game.Balls)
            {
                float bx = PlayX + ball.X, by = PlayY + ball.Y;
                if (_game.Settings.ShowTrails)
                {
                    for (int i = 0; i < ball.Trail.Count; i++)
                    {
                        TrailPoint tp = ball.Trail[i];
                        float t = Math.Max(0f, tp.Life / 0.22f);
                        float size = Math.Max(3f, tp.Size * (0.4f + t * 1.1f));
                        Color trailCol = fire ? new Color(255, 112, 48, (int)(120 * t)) : new Color(96, 222, 255, (int)(120 * t));
                        ui.Rect(PlayX + tp.X - size, PlayY + tp.Y - size, size * 2f, size * 2f, trailCol);
                    }
                }
                float pulse = 0.5f + 0.5f * (float)Math.Sin(ball.GlowPhase);
                int glow = fire ? 1 : 0;
                ui.Rect(bx - ball.Radius - 11f, by - ball.Radius - 11f, (ball.Radius + 11f) * 2f, (ball.Radius + 11f) * 2f,
                    fire ? new Color(255, 96, 32, (int)(42 + 34 * pulse)) : new Color(76, 212, 255, (int)(34 + 26 * pulse)));
                ui.Rect(bx - ball.Radius - 5f, by - ball.Radius - 5f, (ball.Radius + 5f) * 2f, (ball.Radius + 5f) * 2f,
                    fire ? new Color(255, 152, 64, (int)(62 + 40 * pulse)) : new Color(128, 236, 255, (int)(52 + 34 * pulse)));
                Image sprite = GetImage("ball.bmp");
                if (sprite != null) ui.Image(sprite, bx - 16f, by - 16f, 32f, 32f, fire ? new Color(255, 186, 128, 255) : new Color(255, 255, 255, 255));
                else
                {
                    ui.Rect(bx - ball.Radius, by - ball.Radius, ball.Radius * 2f, ball.Radius * 2f, fire ? new Color(255, 170, 86, 255) : new Color(255, 246, 210, 255));
                    ui.Rect(bx - ball.Radius + 3f, by - ball.Radius + 3f, 3f, 3f, new Color(255, 255, 255, 255));
                }
                if (ball.State == BallState.Stuck || fire)
                    ui.Outline(bx - ball.Radius - 3f, by - ball.Radius - 3f, ball.Radius * 2f + 6f, ball.Radius * 2f + 6f, 1.5f,
                        fire ? new Color(255, 210, 132, 170) : new Color(120, 232, 255, 150));
            }
        }

        /// <summary>
        /// Draws the paddle using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPaddle(UiBatch ui)
        {
            Paddle p = _game.Paddle;
            float px = PlayX + p.X, py = PlayY + p.Y;
            float pulse = 0.5f + 0.5f * (float)Math.Sin(p.Glow);
            bool laser = _game.HasEffect(PowerUpType.Laser);
            bool magnet = _game.HasEffect(PowerUpType.Magnet);
            bool expanded = _game.HasEffect(PowerUpType.Expand);
            bool shrunk = _game.HasEffect(PowerUpType.Shrink);
            Color core = laser ? new Color(255, 98, 128, 255) : magnet ? new Color(196, 132, 255, 255) : expanded ? new Color(112, 240, 220, 255) : shrunk ? new Color(255, 156, 108, 255) : new Color(88, 224, 255, 255);
            ui.Rect(px - p.Width * 0.5f - 6f, py - p.Height * 0.5f - 5f, p.Width + 12f, p.Height + 10f, WithAlpha(core, 30 + (int)(26 * pulse + 40 * p.ImpactPulse)));
            ui.Rect(px - p.Width * 0.5f - 2f, py - p.Height * 0.5f - 2f, p.Width + 4f, p.Height + 4f, WithAlpha(core, 62 + (int)(58 * p.ImpactPulse)));
            Image sprite = GetImage("Sprites/paddle.bmp");
            if (sprite != null) ui.Image(sprite, px - p.Width * 0.5f, py - p.Height * 0.5f - 1f, p.Width, p.Height + 2f, new Color(255, 255, 255, 255));
            else ui.Rect(px - p.Width * 0.5f, py - p.Height * 0.5f, p.Width, p.Height, core);
            ui.Rect(px - p.Width * 0.42f, py - p.Height * 0.5f + 2f, p.Width * 0.84f, 3f, new Color(236, 252, 255, 220));
            ui.Outline(px - p.Width * 0.5f, py - p.Height * 0.5f, p.Width, p.Height, 1.6f, WithAlpha(core, 235));
            if (p.HitFlash > 0f)
                ui.Rect(px - p.Width * 0.5f, py - p.Height * 0.5f, p.Width, p.Height, new Color(255, 255, 255, (int)(190 * Math.Min(1f, p.HitFlash))));
            if (laser)
            {
                ui.Rect(px - p.Width * 0.28f - 3f, py - p.Height * 0.5f - 8f, 6f, 10f, new Color(255, 80, 112, 245));
                ui.Rect(px + p.Width * 0.28f - 3f, py - p.Height * 0.5f - 8f, 6f, 10f, new Color(255, 80, 112, 245));
            }
            if (magnet)
            {
                ui.Rect(px - p.Width * 0.5f - 5f, py - 22f, p.Width + 10f, 6f, new Color(196, 132, 255, 40));
                ui.Line(px - p.Width * 0.3f, py - 18f, px - p.Width * 0.18f, py - 10f, 2f, new Color(214, 168, 255, 170));
                ui.Line(px + p.Width * 0.3f, py - 18f, px + p.Width * 0.18f, py - 10f, 2f, new Color(214, 168, 255, 170));
            }
        }

        /// <summary>
        /// Draws the particles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawParticles(UiBatch ui)
        {
            foreach (Particle p in _game.Particles)
            {
                float t = Math.Max(0f, p.Life / Math.Max(0.01f, p.MaxLife));
                int alpha = Math.Max(0, Math.Min(255, (int)(p.Color.A * t)));
                float x = PlayX + p.X, y = PlayY + p.Y;
                if (p.Kind == ParticleKind.Glow || p.Kind == ParticleKind.Ring)
                {
                    float size = p.Size * (p.Kind == ParticleKind.Ring ? (2.2f - t) : (0.7f + t * 0.6f));
                    ui.Rect(x - size, y - size, size * 2f, size * 2f, new Color(p.Color.R, p.Color.G, p.Color.B, alpha / 4));
                    ui.Rect(x - size * 0.5f, y - size * 0.5f, size, size, new Color(p.Color.R, p.Color.G, p.Color.B, alpha / 2));
                }
                else if (p.Kind == ParticleKind.Shard)
                {
                    float size = p.Size * 0.9f;
                    ui.Rect(x - size * 0.5f, y - size * 0.5f, size, size * 0.7f, new Color(p.Color.R, p.Color.G, p.Color.B, alpha));
                    ui.Rect(x - size * 0.2f, y - size * 0.2f, size * 0.3f, size * 0.3f, new Color(255, 255, 255, alpha / 2));
                }
                else if (p.Kind == ParticleKind.Star)
                {
                    ui.Rect(x - 2f, y - 2f, 4f, 4f, new Color(255, 255, 255, alpha));
                    ui.Line(x - 5f, y, x + 5f, y, 1.2f, new Color(p.Color.R, p.Color.G, p.Color.B, alpha));
                    ui.Line(x, y - 5f, x, y + 5f, 1.2f, new Color(p.Color.R, p.Color.G, p.Color.B, alpha));
                }
                else
                {
                    ui.Rect(x - p.Size * 0.5f, y - p.Size * 0.5f, p.Size, p.Size, new Color(p.Color.R, p.Color.G, p.Color.B, alpha));
                }
            }
        }

        /// <summary>
        /// Draws the floating texts using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawFloatingTexts(UiBatch ui)
        {
            foreach (FloatingText t in _game.FloatingTexts)
            {
                float a = Math.Max(0f, Math.Min(1f, t.Life / Math.Max(0.01f, t.MaxLife)));
                ui.Text(t.Text, PlayX + t.X, PlayY + t.Y, new Color(t.Color.R, t.Color.G, t.Color.B, (int)(255 * a)), t.Scale * 0.82f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the arcade hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawArcadeHud(UiBatch ui)
        {
            UiWidgets.Panel(ui, SideX, SideY, SideW, SideH, Theme, false, true);
            Label(ui, "SCORE", SideX + 16f, SideY + 12f, Theme.MutedText, 0.7f);
            ui.Text(((int)_game.Score).ToString("N0", CultureInfo.InvariantCulture), SideX + 16f, SideY + 32f, Theme.Accent, 1.55f, UiTextAlign.Left);
            Label(ui, "HIGH SCORE  " + _game.Records.HighScore.ToString("N0", CultureInfo.InvariantCulture), SideX + 16f, SideY + 66f, Theme.MutedText, 0.64f, UiTextAlign.Left, false);

            float y = SideY + 88f;
            UiWidgets.Panel(ui, SideX + 12f, y, SideW - 24f, 54f, Theme, false, false);
            Label(ui, "LIVES", SideX + 24f, y + 6f, Theme.MutedText, 0.64f);
            for (int i = 0; i < Math.Min(9, _game.Lives); i++)
            {
                Image ball = GetImage("ball.bmp");
                if (ball != null) ui.Image(ball, SideX + 24f + i * 22f, y + 25f, 19f, 19f);
                else ui.Rect(SideX + 24f + i * 22f, y + 27f, 14f, 14f, new Color(255, 244, 204, 255));
            }
            ui.Text(_game.Lives.ToString(), SideX + SideW - 24f, y + 10f, Theme.SelectedText, 0.96f, UiTextAlign.Right);
            y += 62f;

            UiWidgets.Panel(ui, SideX + 12f, y, SideW - 24f, 60f, Theme, false, false);
            Label(ui, T("LEVEL") + " " + _game.LevelNumber, SideX + 24f, y + 5f, Theme.AccentSoft, 0.82f, UiTextAlign.Left, false);
            Label(ui, _game.CurrentLevel.Name, SideX + 24f, y + 24f, Theme.SelectedText, 0.74f, UiTextAlign.Left, false);
            Label(ui, _game.CurrentLevel.Formation, SideX + 24f, y + 42f, Theme.MutedText, 0.62f, UiTextAlign.Left, false);
            y += 68f;

            UiWidgets.Panel(ui, SideX + 12f, y, SideW - 24f, 64f, Theme, false, false);
            bool timed = _game.Mode == BreakoutMode.TimeAttack || (_game.ActiveChallenge != null && _game.ActiveChallenge.MaxTime > 0f);
            Label(ui, timed ? T("TIME LEFT") : T("TIME"), SideX + 24f, y + 5f, Theme.MutedText, 0.62f);
            string timeText = timed ? BreakoutDiagnostics.FormatTime(_game.TimeRemaining) : BreakoutDiagnostics.FormatTime(_game.ElapsedTime);
            ui.Text(timeText, SideX + 24f, y + 23f, timed && _game.TimeRemaining <= 15f ? Theme.Negative : Theme.Text, 1.05f, UiTextAlign.Left);
            Label(ui, T("COMBO") + " " + _game.Combo + "   x" + _game.ComboMultiplier, SideX + SideW - 24f, y + 27f, Theme.AccentSoft, 0.68f, UiTextAlign.Right);
            UiWidgets.ProgressBar(ui, SideX + 24f, y + 50f, SideW - 48f, 7f, Math.Min(1f, (_game.Combo % 3) / 3f), Theme.AccentSoft, Theme);
            y += 72f;

            UiWidgets.Panel(ui, SideX + 12f, y, SideW - 24f, 42f, Theme, false, false);
            Label(ui, T("BLOCKS DESTROYED") + "  " + _game.BlocksDestroyed, SideX + 24f, y + 5f, Theme.Text, 0.64f);
            Label(ui, T("REMAINING") + "  " + _game.Blocks.Count(b => b.Alive && b.Type != BlockType.Indestructible), SideX + 24f, y + 22f, Theme.MutedText, 0.62f);
            y += 50f;

            Label(ui, T("ACTIVE EFFECTS"), SideX + 16f, y, Theme.Accent, 0.68f);
            y += 18f;
            int shown = 0;
            foreach (PowerUpType type in PowerUpSystem.AllTypes)
            {
                if (!_game.HasEffect(type)) continue;
                float remaining = _game.EffectRemaining(type);
                float max = Math.Max(0.01f, PowerUpSystem.MaxDuration(type));
                ColorRgba col = PowerUpSystem.Color(type);
                Image icon = GetImage("Sprites/" + PowerUpSystem.IconKey(type) + ".bmp");
                if (icon != null) ui.Image(icon, SideX + 16f, y, 24f, 24f);
                else ui.Rect(SideX + 16f, y, 20f, 20f, ToColor(col));
                Label(ui, PowerUpSystem.Name(type), SideX + 46f, y + 1f, ToColor(col), 0.62f, UiTextAlign.Left, false);
                ui.Text(remaining.ToString("0.0", CultureInfo.InvariantCulture) + "s", SideX + SideW - 16f, y + 1f, Theme.Text, 0.62f, UiTextAlign.Right);
                UiWidgets.ProgressBar(ui, SideX + 46f, y + 15f, SideW - 68f, 4f, remaining / max, ToColor(col), Theme);
                y += 28f;
                shown++;
                if (shown >= 5) break;
            }
            if (shown == 0) Label(ui, T("Catch capsules to activate power-ups."), SideX + 16f, y, Theme.MutedText, 0.62f);

            float bottomY = 562f;
            UiWidgets.Panel(ui, SideX + 12f, bottomY, SideW - 24f, 134f, Theme, false, false);
            if (_game.ActiveChallenge != null)
            {
                Label(ui, _game.ActiveChallenge.Name, SideX + 24f, bottomY + 5f, Theme.AccentSoft, 0.74f, UiTextAlign.Left, false);
                DrawWrapped(ui, _game.ActiveChallenge.ObjectiveText, SideX + 24f, bottomY + 23f, SideW - 48f, Theme.Text, 0.62f, 2, false);
            }
            else
            {
                Label(ui, T("OBJECTIVE"), SideX + 24f, bottomY + 5f, Theme.AccentSoft, 0.68f);
                DrawWrapped(ui, _game.CurrentLevel.Hint, SideX + 24f, bottomY + 23f, SideW - 48f, Theme.Text, 0.62f, 2, true);
            }
            Label(ui, "ARROWS / A D  move     SPACE  launch", SideX + 24f, bottomY + 62f, Theme.MutedText, 0.6f);
            Label(ui, "F / UP  laser     ESC  pause", SideX + 24f, bottomY + 82f, Theme.MutedText, 0.6f);
            Label(ui, "Mouse optional in playfield    F8 language", SideX + 24f, bottomY + 102f, Theme.MutedText, 0.58f);
        }

        /// <summary>
        /// Draws the wrapped using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="text">The text</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="maxWidth">The max width</param>
        /// <param name="color">The color</param>
        /// <param name="scale">The scale</param>
        /// <param name="maxLines">The max lines</param>
        /// <param name="translate">The translate</param>
        private void DrawWrapped(UiBatch ui, string text, float x, float y, float maxWidth, Color color, float scale, int maxLines, bool translate = true)
        {
            string input = translate ? T(text) : (text ?? string.Empty);
            string[] words = input.Split(' ');
            string current = string.Empty;
            int lines = 0;
            foreach (string word in words)
            {
                string candidate = current.Length == 0 ? word : current + " " + word;
                if (BitmapFont.MeasureWidth(candidate, scale) <= maxWidth || current.Length == 0)
                {
                    current = candidate;
                }
                else
                {
                    ui.Text(current, x, y + lines * 15f, color, scale);
                    lines++;
                    current = word;
                    if (lines >= maxLines) return;
                }
            }
            if (current.Length > 0 && lines < maxLines) ui.Text(current, x, y + lines * 15f, color, scale);
        }
    }
}
