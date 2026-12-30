// --------------------------------------------------------------------------
//  File:TowerDirector.Drawing.cs
//  Alis: Tower Defense - Last Bastion - screens, HUD, menus, world and debug rendering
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
        /// The entity draw item
        /// </summary>
        private struct EntityDrawItem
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
        /// The entity draw item
        /// </summary>
        private readonly List<EntityDrawItem> _drawQueue = new List<EntityDrawItem>();
        /// <summary>
        /// The sort
        /// </summary>
        private readonly Comparison<EntityDrawItem> _drawComparison = (a, b) => a.SortY.CompareTo(b.SortY);

        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color GoldText = new Color(252, 214, 120, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color DimText = new Color(190, 186, 168, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color GreenOk = new Color(150, 228, 158, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color RedBad = new Color(248, 112, 112, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color BlueMagic = new Color(144, 202, 246, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color TextColor = new Color(244, 238, 218, 255);

        /// <summary>
        /// The ornate
        /// </summary>
        private static readonly UiWidgetTheme Theme = new UiWidgetTheme
        {
            PanelFill = new Color(18, 20, 28, 255),
            PanelRaised = new Color(34, 36, 48, 255),
            Border = new Color(156, 136, 88, 255),
            BorderBright = new Color(252, 214, 120, 255),
            Accent = new Color(246, 198, 96, 255),
            AccentSoft = new Color(126, 170, 220, 255),
            ButtonFill = new Color(32, 34, 44, 255),
            ButtonHover = new Color(50, 54, 68, 255),
            ButtonSelected = new Color(72, 88, 130, 255),
            ButtonDisabled = new Color(26, 26, 34, 255),
            Text = new Color(244, 238, 218, 255),
            MutedText = new Color(170, 166, 150, 255),
            SelectedText = new Color(255, 250, 226, 255),
            Track = new Color(10, 10, 16, 255),
            Positive = new Color(150, 228, 158, 255),
            Negative = new Color(248, 112, 112, 255),
            Shape = UiWidgetShape.Ornate
        };

        /// <summary>
        /// The build hud theme
        /// </summary>
        private static readonly UiWidgetTheme HudTheme = BuildHudTheme();
        /// <summary>
        /// The build hover theme
        /// </summary>
        private static readonly UiWidgetTheme HoverTheme = BuildHoverTheme();
        /// <summary>
        /// The build debug theme
        /// </summary>
        private static readonly UiWidgetTheme DebugTheme = BuildDebugTheme();

        /// <summary>
        /// Builds the hud theme
        /// </summary>
        /// <returns>The theme</returns>
        private static UiWidgetTheme BuildHudTheme()
        {
            UiWidgetTheme theme = Theme.Clone();
            theme.Shape = UiWidgetShape.Beveled;
            theme.PanelFill = new Color(14, 16, 24, 255);
            theme.PanelRaised = new Color(26, 30, 42, 255);
            theme.Border = new Color(134, 120, 84, 255);
            theme.ButtonFill = new Color(28, 30, 40, 255);
            theme.ButtonHover = new Color(44, 48, 62, 255);
            theme.ButtonSelected = new Color(66, 76, 112, 255);
            return theme;
        }

        /// <summary>
        /// Builds the hover theme
        /// </summary>
        /// <returns>The theme</returns>
        private static UiWidgetTheme BuildHoverTheme()
        {
            UiWidgetTheme theme = Theme.Clone();
            theme.PanelFill = new Color(34, 36, 48, 255);
            theme.Border = new Color(126, 170, 220, 255);
            return theme;
        }

        /// <summary>
        /// Builds the debug theme
        /// </summary>
        /// <returns>The theme</returns>
        private static UiWidgetTheme BuildDebugTheme()
        {
            UiWidgetTheme theme = Theme.Clone();
            theme.Shape = UiWidgetShape.CutCorner;
            theme.PanelFill = new Color(8, 14, 18, 255);
            theme.PanelRaised = new Color(16, 26, 34, 255);
            theme.Border = new Color(96, 198, 214, 255);
            theme.Accent = new Color(150, 244, 255, 255);
            theme.AccentSoft = new Color(120, 200, 180, 255);
            theme.Text = new Color(214, 244, 246, 255);
            theme.MutedText = new Color(150, 190, 196, 255);
            return theme;
        }

        /// <summary>Draws the active screen.</summary>
        /// <param name="ui">Immediate-mode UI batch.</param>
        /// <param name="viewport">Viewport transform.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            switch (_game.Screen)
            {
                case TowerScreen.MainMenu:
                    DrawMainMenu(ui);
                    return;
                case TowerScreen.HowToPlay:
                    DrawHowToPlay(ui);
                    return;
                case TowerScreen.Options:
                    DrawOptions(ui);
                    return;
            }

            if (_game.Screen == TowerScreen.Playing)
            {
                DrawWorld(ui);
                if (_game.DebugEnabled)
                {
                    DrawDebugOverlay(ui);
                }

                DrawHud(ui);
                DrawBuildBar(ui);
                DrawBannerAndNotice(ui);
            }
            else
            {
                // Modal overlays replace the world so map sprites and HUD text cannot clash.
                DrawBackdrop(ui);
                switch (_game.Screen)
                {
                    case TowerScreen.Paused:
                        UiWidgets.ModalScrim(ui, TowerConfig.DesignWidth, TowerConfig.DesignHeight, 130);
                        DrawPauseOverlay(ui);
                        break;
                    case TowerScreen.GameOver:
                        UiWidgets.ModalScrim(ui, TowerConfig.DesignWidth, TowerConfig.DesignHeight, 165,
                            new Color(26, 4, 10, 255));
                        DrawResultOverlay(ui, false);
                        break;
                    case TowerScreen.Victory:
                        UiWidgets.ModalScrim(ui, TowerConfig.DesignWidth, TowerConfig.DesignHeight, 160,
                            new Color(4, 22, 16, 255));
                        DrawResultOverlay(ui, true);
                        break;
                }
            }

            if (_curseFlash > 0f)
            {
                ui.Rect(0f, 0f, TowerConfig.DesignWidth, TowerConfig.DesignHeight,
                    new Color(160, 72, 232, (int) Math.Min(72f, _curseFlash * 180f)));
            }

            if (_waveFlash > 0f)
            {
                ui.Rect(0f, 0f, TowerConfig.DesignWidth, TowerConfig.DesignHeight,
                    new Color(152, 220, 255, (int) Math.Min(44f, _waveFlash * 170f)));
            }

            if (_buffFlash > 0f)
            {
                ui.Rect(0f, 0f, TowerConfig.DesignWidth, TowerConfig.DesignHeight,
                    new Color(255, 224, 138, (int) Math.Min(42f, _buffFlash * 190f)));
            }

            if (_hurtFlash > 0f)
            {
                ui.Rect(0f, 0f, TowerConfig.DesignWidth, TowerConfig.DesignHeight,
                    new Color(255, 72, 76, (int) Math.Min(92f, _hurtFlash * 290f)));
            }
        }

        // ------------------------------------------------------------------
        // Menus and overlays
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the backdrop using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBackdrop(UiBatch ui)
        {
            Image background = GetImage("UI/bg_title.bmp");
            if (background != null)
            {
                ui.BackgroundImage(background, 0f, 0f, TowerConfig.DesignWidth, TowerConfig.DesignHeight,
                    new Color(150, 146, 168, 255));
            }
            else
            {
                ui.Rect(0f, 0f, TowerConfig.DesignWidth, TowerConfig.DesignHeight, new Color(18, 20, 34, 255));
            }

            ui.Rect(0f, 0f, TowerConfig.DesignWidth, TowerConfig.DesignHeight, new Color(6, 8, 16, 140));
        }

        /// <summary>
        /// Draws the main menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMainMenu(UiBatch ui)
        {
            Image background = GetImage("UI/bg_title.bmp");
            if (background != null)
            {
                float drift = (float) Math.Sin(_time * 0.25f) * 3f;
                ui.BackgroundImage(background, -3f + drift * 0.3f, -2f, TowerConfig.DesignWidth + 6f,
                    TowerConfig.DesignHeight + 4f);
            }
            else
            {
                ui.Rect(0f, 0f, TowerConfig.DesignWidth, TowerConfig.DesignHeight, new Color(18, 20, 34, 255));
            }

            // Animated fireflies and warm glow over the dusk panorama.
            for (int i = 0; i < 14; i++)
            {
                float fx = 40f + (i * 97 % 560);
                float fy = 120f + (i * 53 % 190) + (float) Math.Sin(_time * (0.8f + i * 0.07f) + i) * 9f;
                float fx2 = fx + (float) Math.Sin(_time * (0.5f + i * 0.04f) + i * 1.7f) * 14f;
                int alpha = 90 + (int) (110f * (0.5f + 0.5f * Math.Sin(_time * 2.1f + i * 1.3f)));
                ui.Rect(fx2, fy, 2f, 2f, new Color(255, 238, 150, alpha));
            }

            ui.Rect(0f, 0f, 290f, TowerConfig.DesignHeight, new Color(6, 8, 18, 150));
            ui.Rect(0f, 0f, TowerConfig.DesignWidth, 96f, new Color(4, 6, 14, 115));
            ui.Rect(0f, TowerConfig.DesignHeight - 34f, TowerConfig.DesignWidth, 34f,
                new Color(4, 6, 14, 190));

            ui.Text("TOWER DEFENSE", 150f, 13f, new Color(255, 210, 120, 255), 1.15f, UiTextAlign.Center);
            ui.Text("LAST BASTION", 150f, 30f, new Color(255, 244, 208, 255), 1.95f, UiTextAlign.Center);
            ui.Text("DEFEND THE CORE  -  SURVIVE 10 WAVES", 150f, 70f, new Color(202, 218, 240, 255), 0.65f,
                UiTextAlign.Center);
            ui.Line(46f, 88f, 254f, 88f, 1.5f, new Color(218, 178, 86, 180));
            DrawDiamond(ui, 150f, 88f, 4f, GoldText);
            DrawShieldOrnament(ui, 150f, 104f, 9f, GoldText, BlueMagic);

            UiWidgets.Chip(ui, 8f, 336f, 104f, 16f, SampleLocalization.LanguageHint, Theme, BlueMagic, 0.65f);
            DrawThemedMenu(ui, _game.MainMenu, TowerUiLayout.MenuCenterX(TowerScreen.MainMenu),
                TowerUiLayout.MenuTopY(TowerScreen.MainMenu), "MAIN MENU");

            ui.Text("ARROWS / WASD SELECT   ENTER CONFIRM   F11 FULLSCREEN", 320f, 328f,
                new Color(224, 226, 212, 255), 0.65f, UiTextAlign.Center);
            ui.Text("ALIS ENGINE SAMPLE  •  5 TOWERS  •  7 ENEMIES  •  A* PATHFINDING  •  10 WAVES", 320f, 342f,
                new Color(182, 190, 176, 240), 0.65f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the how to play using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHowToPlay(UiBatch ui)
        {
            DrawBackdrop(ui);
            UiWidgets.Panel(ui, 20f, 10f, 600f, 340f, Theme, false, true);
            ui.Text("HOW TO PLAY", 320f, 18f, GoldText, 1.3f, UiTextAlign.Center);
            UiWidgets.Chip(ui, 514f, 18f, 92f, 16f, SampleLocalization.LanguageHint, Theme, BlueMagic, 0.65f);
            ui.Line(40f, 44f, 600f, 44f, 1.3f, new Color(170, 148, 96, 170));
            DrawDiamond(ui, 320f, 44f, 3.5f, GoldText);

            // Left column: goal, building, controls, targeting.
            float lx = 30f;
            ui.Text("DEFEND THE LAST BASTION", lx, 48f, GoldText, 0.74f);
            ui.Text("Enemies follow the road to your core.", lx, 61f, DimText, 0.65f);
            ui.Text("Build towers on dirt plots, stop all 10 waves,", lx, 73f, DimText, 0.65f);
            ui.Text("and keep the core alive. If HP hits 0, you lose.", lx, 85f, DimText, 0.65f);

            ui.Text("BUILDING & ECONOMY", lx, 103f, GoldText, 0.74f);
            ui.Text("1-5 selects a tower; hover a plot to preview it.", lx, 116f, DimText, 0.65f);
            ui.Text("Green = valid, red = blocked or too expensive.", lx, 128f, DimText, 0.65f);
            ui.Text("You cannot block the only route to the fortress.", lx, 140f, DimText, 0.65f);
            ui.Text("Click a tower to upgrade, change priority or sell.", lx, 152f, DimText, 0.65f);
            ui.Text("Kills and cleared waves award gold. Never go negative.", lx, 164f, DimText, 0.65f);

            ui.Text("CONTROLS", lx, 182f, GoldText, 0.74f);
            ui.Text("1-5 Build tower     Space / N Start next wave", lx, 195f, DimText, 0.65f);
            ui.Text("Tab Game speed 1x/2x/3x     U Upgrade tower", lx, 207f, DimText, 0.65f);
            ui.Text("X Sell tower     T Cycle target priority", lx, 219f, DimText, 0.65f);
            ui.Text("Esc Cancel / Pause     F3 Debug     F11 Fullscreen", lx, 231f, DimText, 0.65f);
            ui.Text("Mouse: left click select/place, right click cancel", lx, 243f, DimText, 0.65f);

            ui.Text("TARGET PRIORITY", lx, 261f, GoldText, 0.74f);
            ui.Text("FIRST - closest to fortress     LAST - furthest", lx, 274f, DimText, 0.65f);
            ui.Text("CLOSEST - nearest tower         STRONGEST - most HP", lx, 286f, DimText, 0.65f);
            ui.Text(Fit("Cannons hit ground only. Other towers hit air and ground.", 55), lx, 298f,
                new Color(198, 218, 246, 255), 0.65f);

            // Right column: tower and enemy guide.
            float rx = 340f;
            ui.Text("TOWERS", rx, 48f, GoldText, 0.74f);
            float ty = 61f;
            for (int i = 0; i < TowerCatalog.All.Count; i++)
            {
                TowerDef def = TowerCatalog.All[i];
                Image icon = GetImage("Towers/" + TowerKindKey(def.Kind) + "_idle_l1.bmp");
                if (icon != null)
                {
                    ui.ImageRegion(icon, rx, ty - 2f, 18f, 20f, 0f, 0f, icon.Width, icon.Height);
                }

                ui.Text(def.ShortName + "  (" + def.Cost + "g)", rx + 22f, ty, WithAlpha(def.Accent, 255), 0.65f);
                ui.Text(Fit(def.Role, 44), rx + 22f, ty + 10f, DimText, 0.65f);
                ty += 22f;
            }

            ui.Text("ENEMIES", rx, 178f, GoldText, 0.74f);
            string[] enemyHints =
            {
                "GOBLIN - basic raider", "RUNNER - very fast, fragile", "ORC - heavy, medium armor",
                "TANK - armored, resists arrows", "FLYING BAT - air, needs anti-air",
                "DARK MAGE - magic resist, curses core", "BOSS - huge HP, roar stuns towers"
            };
            float ey = 191f;
            for (int i = 0; i < EnemyCatalog.All.Count; i++)
            {
                EnemyDef def = EnemyCatalog.All[i];
                Image sheet = GetImage(def.SpriteResource);
                if (sheet != null)
                {
                    ui.ImageRegion(sheet, rx, ey - 2f, 14f, 14f, 0f, 0f, def.FrameWidth, def.FrameHeight);
                }

                ui.Text(Fit(enemyHints[i], 44), rx + 18f, ey, WithAlpha(def.Accent, 255), 0.65f);
                ey += 15f;
            }

            DrawWidgetButton(ui, TowerUiLayout.HowToPlayBackButton, "BACK TO MENU", true, false,
                TowerUiLayout.HowToPlayBackButton.Contains(_mouseX, _mouseY), 0.8f);
        }

        /// <summary>
        /// Draws the options using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawOptions(UiBatch ui)
        {
            DrawBackdrop(ui);
            TowerUiRect panel = TowerUiLayout.OptionsPanel;
            UiWidgets.Panel(ui, panel.X, panel.Y, panel.Width, panel.Height, Theme, false, true);
            ui.Text("OPTIONS", 320f, panel.Y + 10f, GoldText, 1.35f, UiTextAlign.Center);
            ui.Line(panel.X + 24f, panel.Y + 34f, 320f - 58f, panel.Y + 34f, 1.2f, new Color(170, 148, 96, 170));
            ui.Line(320f + 58f, panel.Y + 34f, panel.Right - 24f, panel.Y + 34f, 1.2f,
                new Color(170, 148, 96, 170));
            DrawDiamond(ui, 320f, panel.Y + 34f, 3.5f, GoldText);
            UiWidgets.Chip(ui, 255f, panel.Y + 40f, 130f, 18f, "AUDIO VOLUMES", Theme, BlueMagic, 0.65f);
            UiWidgets.Chip(ui, panel.Right - 100f, panel.Y + 10f, 84f, 16f, SampleLocalization.LanguageHint, Theme,
                new Color(150, 228, 158, 255), 0.65f);
            ui.Text("Master scales everything. Music and SFX mix independently.", 320f, panel.Y + 62f,
                new Color(192, 198, 184, 255), 0.65f, UiTextAlign.Center);

            string[] labels = { "MASTER VOLUME", "MUSIC VOLUME", "SFX VOLUME" };
            for (int row = 0; row < 3; row++)
            {
                TowerUiRect rect = TowerUiLayout.OptionRow(row);
                bool selected = _game.OptionsRowIndex == row;
                bool hover = rect.Contains(_mouseX, _mouseY);
                DrawRowPanel(ui, rect, selected, hover);
                float volume = _game.Settings.GetVolume(row);
                Color accent = row == 0 ? GoldText : row == 1 ? BlueMagic : new Color(236, 142, 104, 255);
                UiWidgetTheme sliderTheme = BuildAccentTheme(accent);
                UiWidgets.Slider(ui, 170f, rect.Y + 5f, 290f, labels[row], volume,
                    ((int) Math.Round(volume * 100f)) + "%", sliderTheme, selected || hover, 0.72f);
                DrawWidgetButton(ui, TowerUiLayout.OptionMinus(row), "-", true, false,
                    TowerUiLayout.OptionMinus(row).Contains(_mouseX, _mouseY), 0.85f);
                DrawWidgetButton(ui, TowerUiLayout.OptionPlus(row), "+", true, false,
                    TowerUiLayout.OptionPlus(row).Contains(_mouseX, _mouseY), 0.85f);
            }

            bool backSelected = _game.OptionsRowIndex == 3;
            DrawWidgetButton(ui, TowerUiLayout.OptionsBackButton, "BACK", true, backSelected,
                TowerUiLayout.OptionsBackButton.Contains(_mouseX, _mouseY), 0.8f);
            ui.Text("ARROWS / WASD SELECT   LEFT / RIGHT ADJUST   ESC BACK", 320f, panel.Y + 250f,
                new Color(182, 194, 176, 255), 0.65f, UiTextAlign.Center);
        }

        /// <summary>
        /// Builds the accent theme using the specified accent
        /// </summary>
        /// <param name="accent">The accent</param>
        /// <returns>The theme</returns>
        private static UiWidgetTheme BuildAccentTheme(Color accent)
        {
            UiWidgetTheme theme = Theme.Clone();
            theme.Accent = accent;
            theme.BorderBright = accent;
            return theme;
        }

        /// <summary>
        /// Draws the pause overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPauseOverlay(UiBatch ui)
        {
            DrawThemedMenu(ui, _game.PauseMenu, 320f, TowerUiLayout.MenuTopY(TowerScreen.Paused), "PAUSED");
            string info = "WAVE " + _game.WaveNumber + "/" + _game.TotalWaves + "   GOLD " + _game.Gold +
                          "   CORE " + _game.BaseHealth + "/" + _game.BaseMaxHealth;
            float infoWidth = Math.Min(420f, Math.Max(220f,
                BitmapFont.MeasureWidth(SampleLocalization.Translate(info), 0.65f) + 20f));
            UiWidgets.Chip(ui, 320f - infoWidth * 0.5f, 298f, infoWidth, 16f, info, HudTheme, GoldText, 0.65f);
            string info2 = "ESC RESUME   -   GAME SPEED " + _game.GameSpeedLevel + "X (TAB IN GAME)";
            float info2Width = Math.Min(460f, Math.Max(240f,
                BitmapFont.MeasureWidth(SampleLocalization.Translate(info2), 0.65f) + 20f));
            UiWidgets.Chip(ui, 320f - info2Width * 0.5f, 318f, info2Width, 16f, info2, HudTheme, BlueMagic, 0.65f);
        }

        /// <summary>
        /// Draws the result overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="victory">The victory</param>
        private void DrawResultOverlay(UiBatch ui, bool victory)
        {
            Color titleColor = victory ? new Color(255, 232, 150, 255) : new Color(255, 108, 116, 255);
            string title = victory ? "VICTORY" : "GAME OVER";
            string subtitle = victory ? "THE LAST BASTION STANDS!" : "THE LAST BASTION HAS FALLEN";
            Color subtitleColor = victory ? new Color(170, 244, 212, 255) : new Color(232, 184, 190, 255);
            ui.Text(title, 320f, 22f, titleColor, 2.2f, UiTextAlign.Center);
            float chipW = Math.Min(420f, Math.Max(120f, BitmapFont.MeasureWidth(SampleLocalization.Translate(subtitle), 0.7f) + 24f));
            UiWidgets.Chip(ui, 320f - chipW * 0.5f, 58f, chipW, 18f, subtitle, Theme, titleColor, 0.7f);
            if (victory)
            {
                DrawShieldOrnament(ui, 90f, 48f, 10f, GoldText, new Color(150, 228, 180, 255));
                DrawShieldOrnament(ui, 550f, 48f, 10f, GoldText, new Color(150, 228, 180, 255));
            }

            UiWidgets.Panel(ui, 170f, 86f, 300f, 100f, Theme, false, true);
            DrawResultRow(ui, 94f, "WAVES CLEARED", _game.WavesCleared + "/" + _game.TotalWaves, GoldText);
            DrawResultRow(ui, 109f, "ENEMIES DEFEATED", _game.EnemiesDefeated.ToString(CultureInfo.InvariantCulture),
                TextColor);
            DrawResultRow(ui, 124f, "GOLD EARNED", _game.GoldEarned.ToString(CultureInfo.InvariantCulture),
                new Color(255, 230, 148, 255));
            DrawResultRow(ui, 139f, "CORE HEALTH", _game.BaseHealth + "/" + _game.BaseMaxHealth,
                new Color(170, 226, 250, 255));
            DrawResultRow(ui, 154f, "TIME", FormatTime(_game.RunTime), new Color(228, 234, 216, 255));
            Color coreFill = victory ? new Color(150, 228, 158, 255) : new Color(248, 112, 112, 255);
            UiWidgets.ProgressBar(ui, 184f, 171f, 272f, 7f, _game.BaseMaxHealth > 0
                ? _game.BaseHealth / (float) _game.BaseMaxHealth
                : 0f, coreFill, Theme);

            UiMenu menu = victory ? _game.VictoryMenu : _game.GameOverMenu;
            TowerScreen screen = victory ? TowerScreen.Victory : TowerScreen.GameOver;
            DrawThemedMenu(ui, menu, 320f, TowerUiLayout.MenuTopY(screen),
                victory ? "PLAY AGAIN?" : "TRY AGAIN?");
        }

        /// <summary>
        /// Draws the result row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="y">The </param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="valueColor">The value color</param>
        private static void DrawResultRow(UiBatch ui, float y, string label, string value, Color valueColor)
        {
            ui.Text(label, 184f, y, DimText, 0.65f);
            ui.Text(value, 456f, y, valueColor, 0.65f, UiTextAlign.Right);
        }

        // ------------------------------------------------------------------
        // HUD, build bar and bottom panels
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHud(UiBatch ui)
        {
            ui.Rect(0f, 0f, TowerConfig.DesignWidth, TowerConfig.HudHeight, new Color(10, 12, 18, 255));
            ui.Line(0f, TowerConfig.HudHeight - 1f, TowerConfig.DesignWidth, TowerConfig.HudHeight - 1f, 1.5f,
                new Color(170, 146, 86, 230));
            DrawBattlements(ui, 0f, TowerConfig.HudHeight - 3f, TowerConfig.DesignWidth,
                new Color(34, 36, 48, 255));

            // Gold panel.
            UiWidgets.Panel(ui, 4f, 3f, 132f, 28f, HudTheme, false, false);
            Image goldIcon = GetImage("UI/ui_gold.bmp");
            if (goldIcon != null)
            {
                ui.ImageRegion(goldIcon, 7f, 8f, 16f, 16f, 0f, 0f, goldIcon.Width, goldIcon.Height);
            }

            ui.Text("GOLD", 26f, 4f, new Color(196, 184, 152, 255), 0.65f);
            ui.Text(_game.Gold.ToString(CultureInfo.InvariantCulture), 26f, 14f, GoldText, 0.9f);
            ui.Text("EARNED " + _game.GoldEarned, 132f, 4f, new Color(176, 168, 142, 255), 0.65f,
                UiTextAlign.Right);

            // Fortress core panel.
            bool critical = _game.BaseCritical;
            bool cursed = _game.BaseCursed;
            Color coreBorder = critical
                ? new Color(255, 92, 92, (int) (170 + 80 * (0.5 + 0.5 * Math.Sin(_time * 9f))))
                : cursed ? new Color(190, 122, 255, 230) : new Color(120, 176, 220, 200);
            UiWidgets.Panel(ui, 140f, 3f, 184f, 28f, HudTheme, false, false);
            ui.Outline(140f, 3f, 184f, 28f, 1.8f, coreBorder);
            Image coreIcon = GetImage("UI/ui_core.bmp");
            if (coreIcon != null)
            {
                ui.ImageRegion(coreIcon, 144f, 8f, 16f, 16f, 0f, 0f, coreIcon.Width, coreIcon.Height);
            }

            ui.Text("LAST BASTION", 164f, 4f, new Color(184, 214, 244, 255), 0.65f);
            float ratio = _game.BaseHealthRatio;
            Color hpFill = ratio > 0.6f ? new Color(92, 206, 132, 255) :
                ratio > 0.3f ? new Color(240, 190, 82, 255) : new Color(240, 82, 88, 255);
            if (cursed)
            {
                hpFill = new Color((int) ((hpFill.R + 200) / 2), (int) (hpFill.G * 0.6f),
                    (int) ((hpFill.B + 240) / 2), 255);
            }

            UiWidgets.ProgressBar(ui, 164f, 14f, 104f, 8f, ratio, hpFill, HudTheme);
            ui.Text(_game.BaseHealth + "/" + _game.BaseMaxHealth, 320f, 14f, new Color(246, 248, 232, 255), 0.65f,
                UiTextAlign.Right);

            // Wave panel.
            UiWidgets.Panel(ui, 330f, 3f, 146f, 28f, HudTheme, false, false);
            Image waveIcon = GetImage("UI/ui_wave.bmp");
            if (waveIcon != null)
            {
                ui.ImageRegion(waveIcon, 334f, 6f, 13f, 15f, 0f, 0f, waveIcon.Width, waveIcon.Height);
            }

            ui.Text("WAVE " + _game.WaveNumber + "/" + _game.TotalWaves, 352f, 4f,
                new Color(244, 236, 214, 255), 0.65f);
            if (_game.IsPreparing)
            {
                ui.Text("NEXT IN " + _game.PreparationRemaining.ToString("0.0", CultureInfo.InvariantCulture) + "s",
                    334f, 15f, new Color(150, 236, 190, 255), 0.65f);
            }
            else
            {
                ui.Text("ENEMIES " + _game.EnemiesRemaining + "  ALIVE " + _game.AliveEnemyCount, 334f, 15f,
                    new Color(236, 220, 200, 255), 0.65f);
            }

            UiWidgets.Chip(ui, 254f, 35f, 222f, 16f, Fit(_game.CurrentWave.Name, 30), HudTheme,
                AccentSoftForChip(), 0.65f);
            if (cursed)
            {
                UiWidgets.Chip(ui, 140f, 35f, 112f, 16f,
                    "CURSE " + _game.BaseCurseRemaining.ToString("0.0", CultureInfo.InvariantCulture) + "s",
                    HudTheme, new Color(214, 154, 255, 255), 0.65f);
            }
            else if (critical)
            {
                UiWidgets.Chip(ui, 140f, 35f, 112f, 16f, "CRITICAL", HudTheme, RedBad, 0.65f);
            }

            // Start wave button.
            bool canStart = _game.IsPreparing && _game.Screen == TowerScreen.Playing;
            bool startHover = TowerUiLayout.StartWaveButton.Contains(_mouseX, _mouseY);
            string startLabel = canStart ? "START WAVE" : _game.WaveInProgress ? "FIGHTING" : "WAIT";
            DrawWidgetButton(ui, TowerUiLayout.StartWaveButton, startLabel, canStart, canStart,
                startHover && canStart, 0.68f);
            if (canStart)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 5f);
                ui.Outline(TowerUiLayout.StartWaveButton.X - 1f, TowerUiLayout.StartWaveButton.Y - 1f,
                    TowerUiLayout.StartWaveButton.Width + 2f, TowerUiLayout.StartWaveButton.Height + 2f, 1.4f,
                    new Color(150, 240, 190, (int) (90 + 100 * pulse)));
            }

            // Speed button.
            bool speedHover = TowerUiLayout.SpeedButton.Contains(_mouseX, _mouseY);
            DrawWidgetButton(ui, TowerUiLayout.SpeedButton, _game.GameSpeedLevel + "X", true,
                _game.GameSpeedLevel > 1, speedHover, 0.8f);

            // Pause button with pause bars.
            bool pauseHover = TowerUiLayout.PauseButton.Contains(_mouseX, _mouseY);
            UiWidgets.Panel(ui, TowerUiLayout.PauseButton.X, TowerUiLayout.PauseButton.Y,
                TowerUiLayout.PauseButton.Width, TowerUiLayout.PauseButton.Height, HudTheme, pauseHover, false);
            ui.Rect(614f, 11f, 3f, 12f, new Color(244, 236, 214, 255));
            ui.Rect(621f, 11f, 3f, 12f, new Color(244, 236, 214, 255));

            // Boss health bar under the HUD.
            EnemyEntity boss = _game.Boss;
            if (boss != null)
            {
                UiWidgets.Panel(ui, 166f, 56f, 308f, 26f, HudTheme, false, false);
                ui.Outline(166f, 56f, 308f, 26f, 1.5f, new Color(255, 96, 110, 200));
                ui.Text("WARLORD OF TARTARUS", 172f, 59f, new Color(255, 202, 208, 255), 0.68f);
                UiWidgets.ProgressBar(ui, 172f, 71f, 296f, 8f, boss.HealthRatio,
                    new Color(240, 82, 102, 255), HudTheme);
            }
        }

        /// <summary>
        /// Accents the soft for chip
        /// </summary>
        /// <returns>The color</returns>
        private static Color AccentSoftForChip()
        {
            return new Color(126, 170, 220, 255);
        }

        /// <summary>
        /// Draws the build bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBuildBar(UiBatch ui)
        {
            ui.Rect(0f, TowerConfig.BuildPanelTop, TowerConfig.DesignWidth, TowerConfig.BuildPanelHeight,
                new Color(10, 12, 18, 255));
            ui.Line(0f, TowerConfig.BuildPanelTop, TowerConfig.DesignWidth, TowerConfig.BuildPanelTop, 1.5f,
                new Color(170, 146, 86, 230));
            DrawBattlements(ui, 0f, TowerConfig.BuildPanelTop - 3f, TowerConfig.DesignWidth,
                new Color(30, 32, 44, 255));

            for (int i = 0; i < TowerCatalog.Count; i++)
            {
                TowerKind kind = (TowerKind) i;
                TowerDef def = TowerCatalog.Get(kind);
                TowerUiRect rect = TowerUiLayout.BuildButton(i);
                bool afford = _game.Gold >= def.Cost;
                bool selected = _game.SelectedBuildKind == kind;
                bool hover = rect.Contains(_mouseX, _mouseY) && _game.Screen == TowerScreen.Playing;
                UiWidgets.Panel(ui, rect.X, rect.Y, rect.Width, rect.Height, HudTheme, selected || hover, false);
                Image icon = GetImage("Towers/" + TowerKindKey(kind) + "_idle_l1.bmp");
                if (icon != null)
                {
                    Color iconTint = afford ? new Color(255, 255, 255, 255) : new Color(126, 122, 128, 220);
                    ui.ImageRegion(icon, rect.X + 6f, rect.Y + 17f, 20f, 22f, 0f, 0f, icon.Width,
                        icon.Height, iconTint);
                }

                ui.Text((i + 1).ToString(CultureInfo.InvariantCulture), rect.X + 3f, rect.Y + 4f,
                    new Color(166, 172, 190, 255), 0.65f);
                ui.Text(def.ShortName, rect.CenterX, rect.Y + 4f,
                    afford ? new Color(242, 238, 218, 255) : new Color(164, 156, 156, 255), 0.65f,
                    UiTextAlign.Center);
                ui.Text(def.Cost.ToString(CultureInfo.InvariantCulture), rect.X + 30f, rect.Y + 18f,
                    afford ? GoldText : RedBad, 0.78f);
                Image coin = GetImage("UI/ui_gold.bmp");
                if (coin != null)
                {
                    ui.ImageRegion(coin, rect.X + 51f, rect.Y + 20f, 10f, 10f, 0f, 0f, coin.Width, coin.Height,
                        afford ? new Color(255, 255, 255, 255) : new Color(140, 132, 132, 220));
                }

                ui.Text(def.CanTargetAir ? "AIR + GND" : "GROUND", rect.CenterX, rect.Y + 43f,
                    afford ? new Color(172, 186, 208, 255) : new Color(132, 126, 132, 255), 0.65f,
                    UiTextAlign.Center);
                if (!afford)
                {
                    ui.Outline(rect.X + 1f, rect.Y + 1f, rect.Width - 2f, rect.Height - 2f, 1f,
                        new Color(180, 64, 72, 200));
                }
            }

            if (_game.SelectedTower != null)
            {
                DrawSelectedTowerPanel(ui, _game.SelectedTower);
            }
            else if (_game.SelectedBuildKind.HasValue)
            {
                DrawPlacementInfoPanel(ui, _game.SelectedBuildKind.Value);
            }
            else
            {
                DrawHelpPanel(ui);
            }
        }

        /// <summary>
        /// Draws the selected tower panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="tower">The tower</param>
        private void DrawSelectedTowerPanel(UiBatch ui, TowerEntity tower)
        {
            TowerDef def = tower.Def;
            TowerStats stats = tower.Stats;
            TowerUiRect panel = TowerUiLayout.TowerPanel;
            UiWidgets.Panel(ui, panel.X, panel.Y, panel.Width, panel.Height, HudTheme, false, false);
            ui.Outline(panel.X, panel.Y, panel.Width, panel.Height, 1.5f, WithAlpha(def.Accent, 220));
            Image icon = GetImage("Towers/" + TowerKindKey(tower.Kind) + "_idle_l" + tower.Level + ".bmp");
            if (icon != null)
            {
                ui.ImageRegion(icon, panel.X + 5f, panel.Y + 6f, 20f, 24f, 0f, 0f, icon.Width, icon.Height);
            }

            float tx = panel.X + 29f;
            ui.Text(def.ShortName + "  LV" + tower.Level, tx, 300f, new Color(255, 244, 214, 255), 0.68f);
            if (tower.IsStunned)
            {
                ui.Text("STUNNED " + tower.StunTimer.ToString("0.0", CultureInfo.InvariantCulture) + "s", 632f,
                    300f, new Color(150, 214, 255, 255), 0.65f, UiTextAlign.Right);
            }

            string statLine = "DMG " + stats.Damage.ToString("0.#", CultureInfo.InvariantCulture) +
                              "  RNG " + ((int) stats.Range) + "  RATE " +
                              stats.AttacksPerSecond.ToString("0.0#", CultureInfo.InvariantCulture) + "/s";
            ui.Text(statLine, tx, 312f, new Color(198, 208, 226, 255), 0.65f);

            bool canUpgrade = !tower.IsMaxLevel && _game.Gold >= tower.UpgradeCost;
            string upgradeLabel = tower.IsMaxLevel ? "MAX LEVEL" : "UPGRADE " + tower.UpgradeCost;
            DrawWidgetButton(ui, TowerUiLayout.UpgradeButton, upgradeLabel, canUpgrade, false,
                TowerUiLayout.UpgradeButton.Contains(_mouseX, _mouseY), 0.65f);
            int sellValue = _game.GetSellValue(tower);
            DrawWidgetButton(ui, TowerUiLayout.SellButton, "SELL +" + sellValue, true, false,
                TowerUiLayout.SellButton.Contains(_mouseX, _mouseY), 0.65f);
            DrawWidgetButton(ui, TowerUiLayout.TargetButton, "TGT: " + tower.Targeting.ToString().ToUpperInvariant(),
                true, false, TowerUiLayout.TargetButton.Contains(_mouseX, _mouseY), 0.65f);
        }

        /// <summary>
        /// Draws the placement info panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="kind">The kind</param>
        private void DrawPlacementInfoPanel(UiBatch ui, TowerKind kind)
        {
            TowerDef def = TowerCatalog.Get(kind);
            TowerUiRect panel = TowerUiLayout.TowerPanel;
            UiWidgets.Panel(ui, panel.X, panel.Y, panel.Width, panel.Height, HudTheme, false, false);
            ui.Outline(panel.X, panel.Y, panel.Width, panel.Height, 1.5f, WithAlpha(def.Accent, 220));
            float tx = panel.X + 6f;
            ui.Text(Fit(def.Name + "  -  " + def.Cost + " GOLD", 34), tx, panel.Y + 4f,
                WithAlpha(def.Accent, 255), 0.68f);
            ui.Text(Fit(def.Role, 44), tx, panel.Y + 16f, new Color(202, 210, 226, 255), 0.65f);
            ui.Text(Fit(def.Description, 44), tx, panel.Y + 27f, new Color(178, 186, 204, 255), 0.65f);
            ui.Text("LEFT CLICK PLACE   RIGHT CLICK / ESC CANCEL", tx, panel.Y + 39f,
                new Color(255, 226, 148, 255), 0.65f);
        }

        /// <summary>
        /// Draws the help panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHelpPanel(UiBatch ui)
        {
            TowerUiRect panel = TowerUiLayout.TowerPanel;
            UiWidgets.Panel(ui, panel.X, panel.Y, panel.Width, panel.Height, HudTheme, false, false);
            float tx = panel.X + 6f;
            ui.Text(Fit("SELECT A DIRT PLOT OR TOWER", 32), tx, panel.Y + 3f, GoldText, 0.68f);
            ui.Text("1-5 BUILD   SPACE START WAVE   TAB SPEED", tx, panel.Y + 15f,
                new Color(202, 210, 224, 255), 0.65f);
            ui.Text("U UPGRADE   X SELL   T TARGET   ESC PAUSE", tx, panel.Y + 27f,
                new Color(202, 210, 224, 255), 0.65f);
            ui.Text("F3 DEBUG   F11 FULLSCREEN", tx, panel.Y + 39f, new Color(166, 178, 200, 255), 0.65f);
        }

        /// <summary>
        /// Draws the banner and notice using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawBannerAndNotice(UiBatch ui)
        {
            if (_game.BannerTimer > 0f && !string.IsNullOrEmpty(_game.BannerText))
            {
                int alpha = (int) (255f * Math.Min(1f, _game.BannerTimer / 0.35f));
                float width = Math.Min(600f, Math.Max(200f,
                    BitmapFont.MeasureWidth(SampleLocalization.Translate(_game.BannerText), 0.72f) + 36f));
                float y = _game.Boss != null ? 88f : 58f;
                UiWidgets.Panel(ui, 320f - width * 0.5f, y, width, 24f, HudTheme, true, true);
                ui.Text(_game.BannerText, 320f, y + 7f, new Color(255, 242, 204, alpha), 0.72f,
                    UiTextAlign.Center);
            }

            if (_game.NoticeTimer > 0f && !string.IsNullOrEmpty(_game.NoticeText))
            {
                int alpha = (int) (255f * Math.Min(1f, _game.NoticeTimer / 0.3f));
                float width = Math.Min(580f, Math.Max(120f,
                    BitmapFont.MeasureWidth(SampleLocalization.Translate(_game.NoticeText), 0.68f) + 30f));
                UiWidgets.Panel(ui, 320f - width * 0.5f, 270f, width, 18f, HudTheme, false, false);
                ui.Text(_game.NoticeText, 320f, 274f, new Color(255, 218, 188, alpha), 0.68f,
                    UiTextAlign.Center);
            }
        }

        // ------------------------------------------------------------------
        // Shared themed widgets, ornaments and helpers
        // ------------------------------------------------------------------

        /// <summary>
        /// Draws the themed menu using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="menu">The menu</param>
        /// <param name="centerX">The center</param>
        /// <param name="topY">The top</param>
        /// <param name="title">The title</param>
        private void DrawThemedMenu(UiBatch ui, UiMenu menu, float centerX, float topY, string title)
        {
            if (menu == null)
            {
                return;
            }

            float width = TowerUiLayout.MenuWidth;
            float itemHeight = TowerUiLayout.MenuItemHeight;
            float spacing = TowerUiLayout.MenuSpacing;
            float titleHeight = TowerUiLayout.MenuTitleHeight;
            float panelX = centerX - width * 0.5f;
            float panelHeight = menu.GetPanelHeight(itemHeight, spacing, titleHeight);
            UiWidgets.Panel(ui, panelX, topY, width, panelHeight, Theme, false, true);
            if (!string.IsNullOrEmpty(title))
            {
                ui.Text(title, centerX, topY + 13f, GoldText, 0.95f, UiTextAlign.Center);
            }

            ui.Line(panelX + 18f, topY + titleHeight - 6f, panelX + width - 18f, topY + titleHeight - 6f, 1.1f,
                new Color(170, 148, 96, 160));
            DrawDiamond(ui, centerX, topY + titleHeight - 6f, 3f, GoldText);
            for (int i = 0; i < menu.Count; i++)
            {
                UiRect rect = UiMenu.GetItemRect(i, centerX, topY, width, itemHeight, spacing, titleHeight);
                bool selected = i == menu.SelectedIndex;
                bool hover = _mouseX >= rect.X && _mouseX <= rect.X + rect.Width &&
                             _mouseY >= rect.Y && _mouseY <= rect.Y + rect.Height;
                UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, menu.Items[i], selected, hover, Theme,
                    0.82f, true);
            }
        }

        /// <summary>
        /// Draws the widget button using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rect">The rect</param>
        /// <param name="label">The label</param>
        /// <param name="enabled">The enabled</param>
        /// <param name="selected">The selected</param>
        /// <param name="hovered">The hovered</param>
        /// <param name="scale">The scale</param>
        private void DrawWidgetButton(UiBatch ui, TowerUiRect rect, string label, bool enabled, bool selected,
            bool hovered, float scale)
        {
            UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, label, selected, hovered, Theme, scale,
                enabled);
        }

        /// <summary>
        /// Draws the row panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rect">The rect</param>
        /// <param name="selected">The selected</param>
        /// <param name="hovered">The hovered</param>
        private static void DrawRowPanel(UiBatch ui, TowerUiRect rect, bool selected, bool hovered)
        {
            UiWidgetTheme rowTheme = selected ? Theme : hovered ? HoverTheme : Theme;
            UiWidgets.Panel(ui, rect.X, rect.Y, rect.Width, rect.Height, rowTheme, selected, false);
            if (selected)
            {
                ui.Rect(rect.X + 4f, rect.Y + 4f, 3f, rect.Height - 8f, GoldText);
            }
        }

        /// <summary>
        /// Draws the diamond using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="radius">The radius</param>
        /// <param name="color">The color</param>
        private static void DrawDiamond(UiBatch ui, float cx, float cy, float radius, Color color)
        {
            ui.Rect(cx - radius, cy - 1f, radius * 2f, 2f, color);
            ui.Rect(cx - 1f, cy - radius, 2f, radius * 2f, color);
            ui.Rect(cx - radius * 0.5f, cy - radius * 0.5f, radius, radius, color);
        }

        /// <summary>
        /// Draws the shield ornament using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="radius">The radius</param>
        /// <param name="gold">The gold</param>
        /// <param name="accent">The accent</param>
        private static void DrawShieldOrnament(UiBatch ui, float cx, float cy, float radius, Color gold, Color accent)
        {
            ui.Line(cx - radius, cy - radius * 0.8f, cx, cy - radius * 1.2f, 1.5f, gold);
            ui.Line(cx, cy - radius * 1.2f, cx + radius, cy - radius * 0.8f, 1.5f, gold);
            ui.Line(cx - radius, cy - radius * 0.8f, cx - radius, cy + radius * 0.2f, 1.5f, gold);
            ui.Line(cx + radius, cy - radius * 0.8f, cx + radius, cy + radius * 0.2f, 1.5f, gold);
            ui.Line(cx - radius, cy + radius * 0.2f, cx, cy + radius * 1.15f, 1.5f, gold);
            ui.Line(cx + radius, cy + radius * 0.2f, cx, cy + radius * 1.15f, 1.5f, gold);
            ui.Rect(cx - 1f, cy - radius * 0.8f, 2f, radius * 1.4f, accent);
            ui.Rect(cx - radius * 0.35f, cy - radius * 0.15f, radius * 0.7f, 2f, accent);
        }

        /// <summary>
        /// Draws the battlements using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="color">The color</param>
        /// <param name="upward">The upward</param>
        private static void DrawBattlements(UiBatch ui, float x, float y, float width, Color color,
            bool upward = false)
        {
            float height = 3f;
            float top = upward ? y - height : y;
            for (float bx = x; bx + 6f <= x + width; bx += 12f)
            {
                ui.Rect(bx, top, 6f, height, color);
            }
        }

        // ------------------------------------------------------------------
        // Small helpers shared by drawing code
        // ------------------------------------------------------------------

        /// <summary>
        /// Adds the alpha using the specified color
        /// </summary>
        /// <param name="color">The color</param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color WithAlpha(Color color, int alpha)
        {
            return new Color((int) color.R, (int) color.G, (int) color.B, Math.Max(0, Math.Min(255, alpha)));
        }

        /// <summary>
        /// Towers the kind key using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The string</returns>
        private static string TowerKindKey(TowerKind kind)
        {
            switch (kind)
            {
                case TowerKind.Archer:
                    return "archer";
                case TowerKind.Cannon:
                    return "cannon";
                case TowerKind.Magic:
                    return "magic";
                case TowerKind.Ice:
                    return "ice";
                default:
                    return "lightning";
            }
        }

        /// <summary>
        /// Enemies the kind key using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The string</returns>
        private static string EnemyKindKey(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Goblin:
                    return "goblin";
                case EnemyKind.Runner:
                    return "runner";
                case EnemyKind.Orc:
                    return "orc";
                case EnemyKind.Tank:
                    return "tank";
                case EnemyKind.FlyingBat:
                    return "flyingbat";
                case EnemyKind.DarkMage:
                    return "darkmage";
                default:
                    return "boss";
            }
        }

        /// <summary>
        /// Fits the text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="maxChars">The max chars</param>
        /// <returns>The string</returns>
        private static string Fit(string text, int maxChars)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            if (text.Length <= maxChars)
            {
                return text;
            }

            return text.Substring(0, Math.Max(0, maxChars - 2)) + "..";
        }

        /// <summary>
        /// Formats the time using the specified seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        /// <returns>The string</returns>
        private static string FormatTime(float seconds)
        {
            int total = Math.Max(0, (int) seconds);
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        /// <summary>
        /// Clamps the 01 using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The float</returns>
        private static float Clamp01(float value)
        {
            return Math.Max(0f, Math.Min(1f, value));
        }
    }
}
