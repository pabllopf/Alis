// --------------------------------------------------------------------------
//  File: InfernalDirector.Render.cs
//  Alis: INFERNAL PROTOCOL - screen orchestration, layered world pass, weapon foreground and primitives
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.InfernalProtocol
{
    public sealed partial class InfernalDirector
    {
        private static readonly Color TextMain = new Color(244, 236, 218, 255);
        private static readonly Color TextDim = new Color(178, 190, 206, 245);
        private static readonly Color Gold = new Color(255, 208, 112, 255);
        private static readonly Color BloodRed = new Color(235, 76, 58, 255);
        private static readonly Color GoodGreen = new Color(120, 238, 164, 255);
        private static readonly Color PanelDark = new Color(9, 11, 16, 236);
        private static readonly Color PanelMid = new Color(20, 22, 30, 232);
        private static readonly Color BorderGold = new Color(208, 164, 88, 232);
        private static readonly Color ArmorBlue = new Color(112, 194, 255, 255);
        private static readonly Color EnergyCyan = new Color(96, 236, 255, 255);

        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            switch (_game.Screen)
            {
                case GameScreen.MainMenu:
                    DrawMainMenu(ui);
                    break;
                case GameScreen.LevelSelect:
                    DrawLevelSelect(ui);
                    break;
                case GameScreen.Options:
                    if (_game.OptionsReturnScreen == GameScreen.Paused && _game.Level != null) DrawFrozenWorld(ui);
                    else DrawMenuBackdrop(ui);
                    DrawOptions(ui);
                    break;
                case GameScreen.Controls:
                    if (_game.OptionsReturnScreen == GameScreen.Paused && _game.Level != null) DrawFrozenWorld(ui);
                    else DrawMenuBackdrop(ui);
                    DrawControls(ui);
                    break;
                case GameScreen.Playing:
                    DrawWorldPass(ui);
                    DrawHud(ui);
                    if (_game.DebugEnabled) DrawDebugOverlay(ui);
                    DrawNotifications(ui);
                    break;
                case GameScreen.Paused:
                    DrawFrozenWorld(ui);
                    DrawPauseMenu(ui);
                    DrawNotifications(ui);
                    break;
                case GameScreen.Results:
                    DrawMenuBackdrop(ui, _game.LastVictory ? 96 : 160);
                    DrawResults(ui);
                    DrawNotifications(ui);
                    break;
            }
        }

        private void DrawWorldPass(UiBatch ui)
        {
            if (_game.Level == null) return;
            _worldRenderer.Render(ui, _game, GetImage);
            DrawWeapon(ui);
            DrawScreenEffects(ui);
            DrawCrosshair(ui);
        }

        private void DrawFrozenWorld(UiBatch ui)
        {
            if (_game.Level != null)
            {
                _worldRenderer.Render(ui, _game, GetImage);
                DrawWeapon(ui);
            }
        }

        private void DrawMenuBackdrop(UiBatch ui, float dimAlpha = 0f)
        {
            Image bg = GetImage("UI/bg_title.bmp");
            if (bg != null) ui.BackgroundImage(bg, 0f, 0f, GameConfig.DesignWidth, GameConfig.DesignHeight);
            else Solid(ui, 0f, 0f, GameConfig.DesignWidth, GameConfig.DesignHeight, new Color(12, 8, 10, 255));
            if (dimAlpha > 0f) Solid(ui, 0f, 0f, GameConfig.DesignWidth, GameConfig.DesignHeight, new Color(4, 3, 6, (int)dimAlpha));
        }

        private void Solid(UiBatch ui, float x, float y, float width, float height, Color color)
        {
            if (width <= 0f || height <= 0f || color.A == 0) return;
            Image white = GetImage("Effects/white.bmp");
            if (white != null) ui.Image(white, x, y, width, height, color);
            else ui.Rect(x, y, width, height, color);
        }

        private void Sprite(UiBatch ui, string resource, float x, float y, float width, float height, Color? tint = null, float rotation = 0f)
        {
            Image image = GetImage(resource);
            if (image != null) ui.Image(image, x, y, width, height, tint, rotation);
        }

        private void SpriteRegion(UiBatch ui, string resource, float x, float y, float width, float height,
            float sx, float sy, float sw, float sh, Color? tint = null, float rotation = 0f)
        {
            Image image = GetImage(resource);
            if (image != null) ui.ImageRegion(image, x, y, width, height, sx, sy, sw, sh, tint, rotation);
        }

        private void Panel(UiBatch ui, float x, float y, float width, float height, Color fill, Color border, float borderThickness = 2f)
        {
            Solid(ui, x, y, width, height, fill);
            Outline(ui, x, y, width, height, borderThickness, border);
        }

        private void Panel(UiBatch ui, InfernalRect rect, Color fill, Color border, float borderThickness = 2f)
        {
            Panel(ui, rect.X, rect.Y, rect.Width, rect.Height, fill, border, borderThickness);
        }

        private void Outline(UiBatch ui, float x, float y, float width, float height, float thickness, Color color)
        {
            Solid(ui, x, y, width, thickness, color);
            Solid(ui, x, y + height - thickness, width, thickness, color);
            Solid(ui, x, y + thickness, thickness, height - thickness * 2f, color);
            Solid(ui, x + width - thickness, y + thickness, thickness, height - thickness * 2f, color);
        }

        private void Bar(UiBatch ui, float x, float y, float width, float height, float ratio, Color fill, Color background)
        {
            Solid(ui, x, y, width, height, background);
            float clamped = GameConfig.Clamp(ratio, 0f, 1f);
            if (clamped > 0f) Solid(ui, x, y, width * clamped, height, fill);
            Outline(ui, x, y, width, height, 1.4f, new Color(182, 190, 204, 160));
        }

        private bool Hover(float x, float y, InfernalRect rect) => _mouseValid && rect.Contains(x, y);

        private void DrawText(UiBatch ui, string text, float x, float y, Color color, float scale = 0.6f, UiTextAlign align = UiTextAlign.Left)
        {
            ui.Text(text, x, y, color, scale, align);
        }

        private void DrawButton(UiBatch ui, InfernalRect rect, string label, bool selected, Color accent, float textScale = 0.62f)
        {
            bool hover = Hover(_mouseX, _mouseY, rect);
            Color fill = selected ? new Color(48, 34, 28, 242) : hover ? new Color(34, 30, 34, 238) : new Color(16, 16, 22, 232);
            Color border = selected ? Gold : hover ? new Color(230, 196, 132, 220) : accent;
            Panel(ui, rect.X, rect.Y, rect.Width, rect.Height, fill, border, selected ? 2.2f : 1.3f);
            if (selected) Solid(ui, rect.X + 2f, rect.Y + 4f, 4f, rect.Height - 8f, Gold);
            DrawText(ui, label, rect.CenterX, rect.CenterY - 8f * textScale, selected ? new Color(255, 246, 220, 255) : TextMain, textScale, UiTextAlign.Center);
        }

        private void DrawScreenEffects(UiBatch ui)
        {
            if (_game.Effects == null) return;
            ScreenEffects fx = _game.Effects.Screen;
            float low = 0f;
            if (_game.Resources.Health > 0f && _game.Resources.Health < 35f && _game.Player != null && !_game.Player.IsDead)
            {
                low = (1f - _game.Resources.Health / 35f) * (0.45f + 0.35f * (float)Math.Sin(fx.LowHealthPulse));
            }

            float damage = Math.Max(fx.DamageFlash, low);
            if (damage > 0.01f)
            {
                Image vig = GetImage("Effects/damage_vignette.bmp");
                if (vig != null)
                {
                    Solid(ui, 0f, 0f, GameConfig.DesignWidth, GameConfig.DesignHeight, new Color(120, 8, 12, (int)(damage * 70f)));
                    ui.Image(vig, 0f, 0f, GameConfig.DesignWidth, GameConfig.DesignHeight, new Color(255, 255, 255, GameConfig.ClampInt((int)(damage * 250f), 0, 255)));
                }
            }

            if (fx.PickupFlash > 0.02f)
            {
                Color c = _game.Resources.Armor > 0f ? new Color(90, 190, 255, (int)(fx.PickupFlash * 58f)) : new Color(255, 220, 130, (int)(fx.PickupFlash * 46f));
                Solid(ui, 0f, 0f, GameConfig.DesignWidth, GameConfig.DesignHeight, c);
            }

            if (fx.GloryFlash > 0.02f)
            {
                Solid(ui, 0f, 0f, GameConfig.DesignWidth, GameConfig.DesignHeight, new Color(255, 210, 140, (int)(fx.GloryFlash * 72f)));
            }

            if (_game.Player != null && _game.Player.IsDead)
            {
                Image vig = GetImage("Effects/vignette.bmp");
                if (vig != null) ui.Image(vig, 0f, 0f, GameConfig.DesignWidth, GameConfig.DesignHeight, new Color(255, 255, 255, 230));
                float fade = GameConfig.Clamp(_game.Player.DeathTimer / GameConfig.DeathDuration, 0f, 1f);
                Solid(ui, 0f, 0f, GameConfig.DesignWidth, GameConfig.DesignHeight, new Color(80, 4, 8, (int)(fade * 110f)));
            }

            Image vignette = GetImage("Effects/vignette.bmp");
            if (vignette != null) ui.Image(vignette, 0f, 0f, GameConfig.DesignWidth, GameConfig.DesignHeight, new Color(255, 255, 255, 150));
        }

        private void DrawCrosshair(UiBatch ui)
        {
            if (_game.Player == null || _game.Player.IsDead || _game.Glory.Active) return;
            float cx = GameConfig.DesignWidth * 0.5f;
            float cy = GameConfig.DesignHeight * 0.5f;
            ScreenEffects fx = _game.Effects.Screen;
            Color tint = _game.Glory.PromptVisible ? new Color(255, 214, 96, 255) :
                fx.HitMarker > 0f ? (fx.HitMarkerKill ? new Color(255, 214, 96, 255) : new Color(255, 255, 255, 255)) :
                new Color(228, 240, 250, 235);
            float size = _game.Glory.PromptVisible ? 78f + (float)Math.Sin(_time * 9f) * 6f : 62f;
            Sprite(ui, "Effects/crosshair.bmp", cx - size * 0.5f, cy - size * 0.5f, size, size, tint);
            if (fx.HitMarker > 0f)
            {
                float alpha = GameConfig.Clamp(fx.HitMarker / 0.26f, 0f, 1f);
                Color mark = fx.HitMarkerKill ? new Color(255, 214, 96, (int)(alpha * 255f)) : new Color(255, 235, 224, (int)(alpha * 255f));
                float len = fx.HitMarkerKill ? 24f : 18f;
                Sprite(ui, "Effects/white.bmp", cx - 20f - len * 0.5f, cy - 20f - 1.5f, len, 3f, mark, 45f);
                Sprite(ui, "Effects/white.bmp", cx + 20f - len * 0.5f, cy - 20f - 1.5f, len, 3f, mark, -45f);
                Sprite(ui, "Effects/white.bmp", cx - 20f - len * 0.5f, cy + 20f - 1.5f, len, 3f, mark, -45f);
                Sprite(ui, "Effects/white.bmp", cx + 20f - len * 0.5f, cy + 20f - 1.5f, len, 3f, mark, 45f);
            }
        }
    }
}
