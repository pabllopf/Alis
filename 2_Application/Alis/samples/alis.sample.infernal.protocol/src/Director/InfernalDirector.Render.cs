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
    /// <summary>
    /// The infernal director class
    /// </summary>
    public sealed partial class InfernalDirector
    {
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color TextMain = new Color(244, 236, 218, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color TextDim = new Color(178, 190, 206, 245);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color Gold = new Color(255, 208, 112, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color BloodRed = new Color(235, 76, 58, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color GoodGreen = new Color(120, 238, 164, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color PanelDark = new Color(9, 11, 16, 236);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color PanelMid = new Color(20, 22, 30, 232);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color BorderGold = new Color(208, 164, 88, 232);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ArmorBlue = new Color(112, 194, 255, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color EnergyCyan = new Color(96, 236, 255, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color EmberOrange = new Color(255, 132, 54, 255);
        /// <summary>
        /// The create industrial theme
        /// </summary>
        private static readonly UiWidgetTheme IndustrialTheme = CreateIndustrialTheme();

        /// <summary>
        /// Creates the industrial theme
        /// </summary>
        /// <returns>The ui widget theme</returns>
        private static UiWidgetTheme CreateIndustrialTheme()
        {
            return new UiWidgetTheme
            {
                Shape = UiWidgetShape.CutCorner,
                PanelFill = new Color(18, 10, 10, 255),
                PanelRaised = new Color(34, 20, 18, 255),
                Border = new Color(128, 74, 48, 255),
                BorderBright = new Color(255, 168, 82, 255),
                Accent = new Color(255, 132, 46, 255),
                AccentSoft = new Color(110, 190, 224, 255),
                ButtonFill = new Color(34, 21, 19, 255),
                ButtonHover = new Color(58, 31, 24, 255),
                ButtonSelected = new Color(96, 43, 25, 255),
                ButtonDisabled = new Color(24, 18, 18, 255),
                Text = new Color(246, 234, 214, 255),
                MutedText = new Color(184, 168, 150, 255),
                SelectedText = new Color(255, 244, 214, 255),
                Track = new Color(14, 8, 8, 255),
                Positive = new Color(124, 240, 160, 255),
                Negative = new Color(242, 82, 64, 255)
            };
        }

        /// <summary>
        /// Draws the game using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="viewport">The viewport</param>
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
                {
                    bool overWorld = _game.OptionsReturnScreen == GameScreen.Paused && _game.Level != null;
                    if (overWorld) DrawFrozenWorld(ui);
                    else DrawMenuBackdrop(ui, 80f);
                    DrawModalScrim(ui, 196, new Color(10, 3, 3, 255), overWorld);
                    DrawOptions(ui, overWorld);
                    break;
                }
                case GameScreen.Controls:
                {
                    bool overWorld = _game.OptionsReturnScreen == GameScreen.Paused && _game.Level != null;
                    if (overWorld) DrawFrozenWorld(ui);
                    else DrawMenuBackdrop(ui, 80f);
                    DrawModalScrim(ui, 196, new Color(10, 3, 3, 255), overWorld);
                    DrawControls(ui, overWorld);
                    break;
                }
                case GameScreen.Playing:
                    DrawWorldPass(ui);
                    DrawHud(ui);
                    if (_game.DebugEnabled) DrawDebugOverlay(ui);
                    DrawNotifications(ui);
                    break;
                case GameScreen.Paused:
                    DrawFrozenWorld(ui);
                    DrawModalScrim(ui, 196, new Color(10, 3, 3, 255), true);
                    DrawPauseMenu(ui);
                    break;
                case GameScreen.Results:
                    DrawMenuBackdrop(ui, _game.LastVictory ? 110 : 160);
                    DrawModalScrim(ui, 150, new Color(10, 3, 3, 255), false);
                    DrawResults(ui);
                    break;
            }
        }

        /// <summary>
        /// Draws the world pass using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWorldPass(UiBatch ui)
        {
            if (_game.Level == null) return;
            _worldRenderer.Render(ui, _game, GetImage);
            DrawWeapon(ui);
            DrawScreenEffects(ui);
            DrawCrosshair(ui);
        }

        /// <summary>
        /// Draws the frozen world using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawFrozenWorld(UiBatch ui)
        {
            if (_game.Level != null)
            {
                _worldRenderer.Render(ui, _game, GetImage);
                DrawWeapon(ui);
            }
        }

        /// <summary>
        /// Draws the menu backdrop using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="dimAlpha">The dim alpha</param>
        private void DrawMenuBackdrop(UiBatch ui, float dimAlpha = 0f)
        {
            Image bg = GetImage("UI/bg_title.bmp");
            if (bg != null) ui.BackgroundImage(bg, 0f, 0f, GameConfig.DesignWidth, GameConfig.DesignHeight);
            else Solid(ui, 0f, 0f, GameConfig.DesignWidth, GameConfig.DesignHeight, new Color(12, 8, 10, 255));
            if (dimAlpha > 0f) Solid(ui, 0f, 0f, GameConfig.DesignWidth, GameConfig.DesignHeight, new Color(4, 3, 6, (int)dimAlpha));
        }

        /// <summary>
        /// Solids the ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="color">The color</param>
        private void Solid(UiBatch ui, float x, float y, float width, float height, Color color)
        {
            if (width <= 0f || height <= 0f || color.A == 0) return;
            Image white = GetImage("Effects/white.bmp");
            if (white != null) ui.Image(white, x, y, width, height, color);
            else ui.Rect(x, y, width, height, color);
        }

        /// <summary>
        /// Sprites the ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="resource">The resource</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="tint">The tint</param>
        /// <param name="rotation">The rotation</param>
        private void Sprite(UiBatch ui, string resource, float x, float y, float width, float height, Color? tint = null, float rotation = 0f)
        {
            Image image = GetImage(resource);
            if (image != null) ui.Image(image, x, y, width, height, tint, rotation);
        }

        /// <summary>
        /// Sprites the region using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="resource">The resource</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="sx">The sx</param>
        /// <param name="sy">The sy</param>
        /// <param name="sw">The sw</param>
        /// <param name="sh">The sh</param>
        /// <param name="tint">The tint</param>
        /// <param name="rotation">The rotation</param>
        private void SpriteRegion(UiBatch ui, string resource, float x, float y, float width, float height,
            float sx, float sy, float sw, float sh, Color? tint = null, float rotation = 0f)
        {
            Image image = GetImage(resource);
            if (image != null) ui.ImageRegion(image, x, y, width, height, sx, sy, sw, sh, tint, rotation);
        }

        /// <summary>
        /// Widgets the panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="selected">The selected</param>
        /// <param name="modal">The modal</param>
        /// <param name="overWorld">The over world</param>
        private void WidgetPanel(UiBatch ui, float x, float y, float width, float height,
            bool selected = false, bool modal = false, bool overWorld = false)
        {
            if (overWorld) OverlayPanel(ui, x, y, width, height, selected, modal);
            else UiWidgets.Panel(ui, x, y, width, height, IndustrialTheme, selected, modal);
        }

        /// <summary>
        /// Widgets the panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rect">The rect</param>
        /// <param name="selected">The selected</param>
        /// <param name="modal">The modal</param>
        /// <param name="overWorld">The over world</param>
        private void WidgetPanel(UiBatch ui, InfernalRect rect, bool selected = false, bool modal = false,
            bool overWorld = false)
        {
            WidgetPanel(ui, rect.X, rect.Y, rect.Width, rect.Height, selected, modal, overWorld);
        }

        /// <summary>
        /// Draws the modal scrim using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="alpha">The alpha</param>
        /// <param name="tint">The tint</param>
        /// <param name="overWorld">The over world</param>
        private void DrawModalScrim(UiBatch ui, int alpha, Color tint, bool overWorld)
        {
            if (overWorld) OverlayScrim(ui, alpha, tint);
            else UiWidgets.ModalScrim(ui, GameConfig.DesignWidth, GameConfig.DesignHeight, alpha, tint);
        }

        /// <summary>
        /// Draws the bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="value">The value</param>
        /// <param name="fill">The fill</param>
        /// <param name="ticks">The ticks</param>
        /// <param name="overWorld">The over world</param>
        private void DrawBar(UiBatch ui, float x, float y, float width, float height, float value, Color fill,
            int ticks, bool overWorld)
        {
            if (overWorld) OverlayBar(ui, x, y, width, height, value, fill, ticks);
            else UiWidgets.ProgressBar(ui, x, y, width, height, value, fill, IndustrialTheme, ticks);
        }

        /// <summary>
        /// Draws the chip using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="label">The label</param>
        /// <param name="accent">The accent</param>
        /// <param name="textScale">The text scale</param>
        /// <param name="overWorld">The over world</param>
        private void DrawChip(UiBatch ui, float x, float y, float width, float height, string label, Color accent,
            float textScale, bool overWorld = false)
        {
            if (overWorld) OverlayChip(ui, x, y, width, height, label, accent, textScale);
            else UiWidgets.Chip(ui, x, y, width, height, label, IndustrialTheme, accent, textScale);
        }

        /// <summary>
        /// Draws the slider using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="valueText">The value text</param>
        /// <param name="focused">The focused</param>
        /// <param name="labelScale">The label scale</param>
        /// <param name="overWorld">The over world</param>
        private void DrawSlider(UiBatch ui, float x, float y, float width, string label, float value,
            string valueText, bool focused, float labelScale, bool overWorld)
        {
            if (overWorld) OverlaySlider(ui, x, y, width, label, value, valueText, focused, labelScale);
            else UiWidgets.Slider(ui, x, y, width, label, value, valueText, IndustrialTheme, focused, labelScale);
        }

        /// <summary>
        /// Draws the toggle using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="label">The label</param>
        /// <param name="on">The on</param>
        /// <param name="focused">The focused</param>
        /// <param name="textScale">The text scale</param>
        /// <param name="overWorld">The over world</param>
        private void DrawToggle(UiBatch ui, float x, float y, float width, float height, string label, bool on,
            bool focused, float textScale, bool overWorld)
        {
            if (overWorld) OverlayToggle(ui, x, y, width, height, label, on, focused, textScale);
            else UiWidgets.Toggle(ui, x, y, width, height, label, on, focused, IndustrialTheme, textScale);
        }

        /// <summary>
        /// Hazards the stripe using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        private void HazardStripe(UiBatch ui, float x, float y, float width, float height)
        {
            if (width <= 0f || height <= 0f) return;
            Solid(ui, x, y, width, height, new Color(34, 18, 14, 240));
            const float step = 20f;
            const float bar = 9f;
            for (float offset = 0f; offset < width; offset += step)
            {
                float segment = Math.Min(bar, width - offset);
                if (segment > 0f) Solid(ui, x + offset, y, segment, height, new Color(214, 104, 42, 235));
            }
        }

        /// <summary>
        /// Corners the ticks using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="color">The color</param>
        private void CornerTicks(UiBatch ui, float x, float y, float width, float height, Color color)
        {
            const float length = 14f;
            const float thickness = 2f;
            Solid(ui, x, y, length, thickness, color);
            Solid(ui, x, y, thickness, length, color);
            Solid(ui, x + width - length, y, length, thickness, color);
            Solid(ui, x + width - thickness, y, thickness, length, color);
            Solid(ui, x, y + height - thickness, length, thickness, color);
            Solid(ui, x, y + height - length, thickness, length, color);
            Solid(ui, x + width - length, y + height - thickness, length, thickness, color);
            Solid(ui, x + width - thickness, y + height - length, thickness, length, color);
        }

        /// <summary>
        /// Rivets the row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="color">The color</param>
        private void RivetRow(UiBatch ui, float x, float y, float width, Color color)
        {
            const float spacing = 26f;
            for (float offset = 0f; offset <= width; offset += spacing)
            {
                Solid(ui, x + offset, y, 3f, 3f, color);
            }
        }

        /// <summary>
        /// Outlines the ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="thickness">The thickness</param>
        /// <param name="color">The color</param>
        private void Outline(UiBatch ui, float x, float y, float width, float height, float thickness, Color color)
        {
            Solid(ui, x, y, width, thickness, color);
            Solid(ui, x, y + height - thickness, width, thickness, color);
            Solid(ui, x, y + thickness, thickness, height - thickness * 2f, color);
            Solid(ui, x + width - thickness, y + thickness, thickness, height - thickness * 2f, color);
        }


        /// <summary>
        /// Hovers the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="rect">The rect</param>
        /// <returns>The bool</returns>
        private bool Hover(float x, float y, InfernalRect rect) => _mouseValid && rect.Contains(x, y);

        /// <summary>
        /// Draws the text using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="text">The text</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="color">The color</param>
        /// <param name="scale">The scale</param>
        /// <param name="align">The align</param>
        private void DrawText(UiBatch ui, string text, float x, float y, Color color, float scale = 0.6f, UiTextAlign align = UiTextAlign.Left)
        {
            ui.Text(text, x, y, color, scale, align);
        }

        /// <summary>
        /// Draws the button using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rect">The rect</param>
        /// <param name="label">The label</param>
        /// <param name="selected">The selected</param>
        /// <param name="textScale">The text scale</param>
        /// <param name="enabled">The enabled</param>
        /// <param name="overWorld">The over world</param>
        private void DrawButton(UiBatch ui, InfernalRect rect, string label, bool selected, float textScale = 0.68f,
            bool enabled = true, bool overWorld = false)
        {
            if (overWorld)
            {
                OverlayButton(ui, rect, label, selected, enabled, textScale);
                return;
            }

            bool hover = Hover(_mouseX, _mouseY, rect);
            UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, label, selected, hover,
                IndustrialTheme, textScale, enabled);
        }

        /// <summary>
        /// Draws the screen effects using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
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

        /// <summary>
        /// Draws the crosshair using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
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
