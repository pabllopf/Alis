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

namespace Alis.Sample.TowerDefense
{
    public sealed partial class TowerDirector
    {
        private struct EntityDrawItem
        {
            public float SortY;
            public int Kind;
            public int Index;
        }

        private readonly List<EntityDrawItem> _drawQueue = new List<EntityDrawItem>();
        private readonly Comparison<EntityDrawItem> _drawComparison = (a, b) => a.SortY.CompareTo(b.SortY);

        private static readonly Color PanelFill = new Color(10, 12, 20, 236);
        private static readonly Color PanelFillLight = new Color(20, 24, 36, 238);
        private static readonly Color PanelBorder = new Color(218, 178, 86, 220);
        private static readonly Color GoldText = new Color(255, 230, 148, 255);
        private static readonly Color DimText = new Color(180, 190, 210, 255);
        private static readonly Color GreenOk = new Color(122, 232, 150, 255);
        private static readonly Color RedBad = new Color(255, 106, 106, 255);
        private static readonly Color BlueMagic = new Color(132, 206, 250, 255);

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

            DrawWorld(ui);
            if (_game.DebugEnabled)
            {
                DrawDebugOverlay(ui);
            }

            DrawHud(ui);
            DrawBuildBar(ui);
            DrawBannerAndNotice(ui);

            switch (_game.Screen)
            {
                case TowerScreen.Paused:
                    DrawPauseOverlay(ui);
                    break;
                case TowerScreen.GameOver:
                    DrawResultOverlay(ui, false);
                    break;
                case TowerScreen.Victory:
                    DrawResultOverlay(ui, true);
                    break;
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

            ui.Rect(0f, 0f, TowerConfig.DesignWidth, TowerConfig.DesignHeight, new Color(6, 8, 16, 122));
        }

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

            ui.Rect(0f, 0f, 290f, TowerConfig.DesignHeight, new Color(6, 8, 18, 118));
            ui.Rect(0f, 0f, TowerConfig.DesignWidth, 96f, new Color(4, 6, 14, 115));
            ui.Rect(0f, TowerConfig.DesignHeight - 38f, TowerConfig.DesignWidth, 38f, new Color(4, 6, 14, 160));

            ui.Text("TOWER DEFENSE", 160f, 16f, new Color(255, 206, 112, 255), 0.92f, UiTextAlign.Center);
            ui.Text("LAST BASTION", 160f, 30f, new Color(255, 244, 208, 255), 2.35f, UiTextAlign.Center);
            ui.Text("DEFEND THE CORE  -  SURVIVE 10 WAVES", 160f, 78f, new Color(196, 214, 238, 255), 0.62f,
                UiTextAlign.Center);
            ui.Rect(58f, 96f, 204f, 2f, new Color(218, 178, 86, 160));

            _game.MainMenu.Draw(ui, TowerUiLayout.MenuCenterX(TowerScreen.MainMenu),
                TowerUiLayout.MenuTopY(TowerScreen.MainMenu), "MAIN MENU", null, TowerUiLayout.MenuWidth,
                TowerUiLayout.MenuItemHeight, TowerUiLayout.MenuSpacing, TowerUiLayout.MenuTitleHeight);

            ui.Text("ARROWS / WASD SELECT   ENTER CONFIRM   F11 FULLSCREEN", 320f, 334f,
                new Color(214, 224, 242, 235), 0.62f, UiTextAlign.Center);
            ui.Text("ALIS ENGINE SAMPLE  •  5 TOWERS  •  7 ENEMIES  •  A* PATHFINDING  •  10 WAVES", 320f, 347f,
                new Color(156, 174, 204, 225), 0.48f, UiTextAlign.Center);
        }

        private void DrawHowToPlay(UiBatch ui)
        {
            DrawBackdrop(ui);
            ui.Panel(20f, 10f, 600f, 340f, new Color(10, 12, 22, 242), PanelBorder, 2f);
            ui.Text("HOW TO PLAY", 320f, 18f, GoldText, 1.55f, UiTextAlign.Center);
            ui.Line(38f, 44f, 602f, 44f, 1.5f, new Color(218, 178, 86, 130));

            // Left column: goal, building, controls, targeting.
            float lx = 36f;
            ui.Text("DEFEND THE LAST BASTION", lx, 52f, GoldText, 0.68f);
            ui.Text("Enemies follow the road to your core.", lx, 66f, DimText, 0.48f);
            ui.Text("Build towers on dirt plots, stop all 10 waves,", lx, 76f, DimText, 0.48f);
            ui.Text("and keep the core alive. If HP hits 0, you lose.", lx, 86f, DimText, 0.48f);

            ui.Text("BUILDING & ECONOMY", lx, 104f, GoldText, 0.68f);
            ui.Text("1-5 selects a tower; hover a plot to preview it.", lx, 118f, DimText, 0.48f);
            ui.Text("Green = valid, red = blocked or too expensive.", lx, 128f, DimText, 0.48f);
            ui.Text("You cannot block the only route to the fortress.", lx, 138f, DimText, 0.48f);
            ui.Text("Click a tower to upgrade, change priority or sell.", lx, 148f, DimText, 0.48f);
            ui.Text("Kills and cleared waves award gold. Never go negative.", lx, 158f, DimText, 0.48f);

            ui.Text("CONTROLS", lx, 176f, GoldText, 0.68f);
            ui.Text("1-5 Build tower     Space / N Start next wave", lx, 190f, DimText, 0.48f);
            ui.Text("Tab Game speed 1x/2x/3x     U Upgrade tower", lx, 200f, DimText, 0.48f);
            ui.Text("X Sell tower     T Cycle target priority", lx, 210f, DimText, 0.48f);
            ui.Text("Esc Cancel / Pause     F3 Debug     F11 Fullscreen", lx, 220f, DimText, 0.48f);
            ui.Text("Mouse: left click select/place, right click cancel", lx, 230f, DimText, 0.48f);

            ui.Text("TARGET PRIORITY", lx, 248f, GoldText, 0.68f);
            ui.Text("FIRST - closest to fortress     LAST - furthest", lx, 262f, DimText, 0.48f);
            ui.Text("CLOSEST - nearest tower         STRONGEST - most HP", lx, 272f, DimText, 0.48f);
            ui.Text("Cannons hit ground only. Other towers hit air and ground.", lx, 286f, new Color(196, 216, 246, 255),
                0.46f);

            // Right column: tower and enemy guide.
            float rx = 330f;
            ui.Text("TOWERS", rx, 52f, GoldText, 0.68f);
            float ty = 66f;
            for (int i = 0; i < TowerCatalog.All.Count; i++)
            {
                TowerDef def = TowerCatalog.All[i];
                Image icon = GetImage("Towers/" + TowerKindKey(def.Kind) + "_idle_l1.bmp");
                if (icon != null)
                {
                    ui.ImageRegion(icon, rx, ty - 2f, 20f, 22f, 0f, 0f, icon.Width, icon.Height);
                }

                ui.Text(def.ShortName + "  (" + def.Cost + "g)", rx + 24f, ty, WithAlpha(def.Accent, 255), 0.5f);
                ui.Text(Fit(def.Role, 46), rx + 24f, ty + 9f, DimText, 0.42f);
                ty += 24f;
            }

            ui.Text("ENEMIES", rx, 190f, GoldText, 0.68f);
            string[] enemyHints =
            {
                "GOBLIN - basic raider", "RUNNER - very fast, fragile", "ORC - heavy, medium armor",
                "TANK - armored, resists arrows", "FLYING BAT - air, needs anti-air", "DARK MAGE - magic resist, curses core",
                "BOSS - huge HP, roar stuns towers"
            };
            float ey = 204f;
            for (int i = 0; i < EnemyCatalog.All.Count; i++)
            {
                EnemyDef def = EnemyCatalog.All[i];
                Image sheet = GetImage(def.SpriteResource);
                if (sheet != null)
                {
                    ui.ImageRegion(sheet, rx, ey - 2f, 16f, 16f, 0f, 0f, def.FrameWidth, def.FrameHeight);
                }

                ui.Text(Fit(enemyHints[i], 55), rx + 22f, ey + 1f, WithAlpha(def.Accent, 255), 0.44f);
                ey += 16f;
            }

            DrawButton(ui, TowerUiLayout.HowToPlayBackButton, "BACK TO MENU", true, false,
                TowerUiLayout.HowToPlayBackButton.Contains(_mouseX, _mouseY), GoldText, 0.55f);
            ui.Text("ENTER / ESC : BACK", 320f, 331f, new Color(156, 174, 204, 230), 0.44f, UiTextAlign.Center);
        }

        private void DrawOptions(UiBatch ui)
        {
            DrawBackdrop(ui);
            ui.Panel(TowerUiLayout.OptionsPanel.X, TowerUiLayout.OptionsPanel.Y, TowerUiLayout.OptionsPanel.Width,
                TowerUiLayout.OptionsPanel.Height, new Color(10, 12, 22, 242), PanelBorder, 2f);
            ui.Text("OPTIONS", 320f, 78f, GoldText, 1.5f, UiTextAlign.Center);
            ui.Line(176f, 104f, 464f, 104f, 1.5f, new Color(218, 178, 86, 130));
            ui.Text("AUDIO VOLUMES", 180f, 114f, new Color(190, 202, 226, 255), 0.5f);

            string[] labels = { "MASTER VOLUME", "MUSIC VOLUME", "SFX VOLUME" };
            for (int row = 0; row < 3; row++)
            {
                TowerUiRect rect = TowerUiLayout.OptionRow(row);
                bool selected = _game.OptionsRowIndex == row;
                bool hover = rect.Contains(_mouseX, _mouseY);
                ui.Panel(rect.X, rect.Y, rect.Width, rect.Height,
                    selected ? new Color(42, 48, 68, 235) : hover ? new Color(28, 32, 48, 230) :
                        new Color(16, 18, 28, 225),
                    selected ? GoldText : new Color(112, 118, 140, 180), selected ? 2f : 1f);
                ui.Text(labels[row], 180f, rect.Y + 9f, selected ? new Color(255, 248, 220, 255) : DimText, 0.56f);
                float volume = _game.Settings.GetVolume(row);
                float barX = 246f;
                float barY = rect.Y + 9f;
                float barW = 152f;
                ui.Rect(barX, barY, barW, 12f, new Color(24, 26, 38, 255));
                ui.Rect(barX, barY, barW * volume, 12f, row == 0 ? GoldText : row == 1 ? BlueMagic :
                    new Color(236, 142, 104, 255));
                ui.Outline(barX, barY, barW, 12f, 1.2f, new Color(220, 226, 242, 150));
                ui.Text(((int) Math.Round(volume * 100f)) + "%", 438f, rect.Y + 11f, new Color(240, 244, 252, 255),
                    0.46f, UiTextAlign.Center);
                DrawButton(ui, TowerUiLayout.OptionMinus(row), "-", true, false,
                    TowerUiLayout.OptionMinus(row).Contains(_mouseX, _mouseY), GoldText, 0.7f);
                DrawButton(ui, TowerUiLayout.OptionPlus(row), "+", true, false,
                    TowerUiLayout.OptionPlus(row).Contains(_mouseX, _mouseY), GoldText, 0.7f);
            }

            bool backSelected = _game.OptionsRowIndex == 3;
            DrawButton(ui, TowerUiLayout.OptionsBackButton, "BACK", true, backSelected,
                TowerUiLayout.OptionsBackButton.Contains(_mouseX, _mouseY),
                backSelected ? new Color(255, 246, 214, 255) : DimText, 0.62f);
            ui.Text("ARROWS / WASD SELECT   LEFT / RIGHT ADJUST   ESC BACK", 320f, 275f,
                new Color(170, 186, 214, 230), 0.46f, UiTextAlign.Center);
            ui.Text("Master scales everything. Music and SFX mix independently.", 320f, 58f,
                new Color(178, 192, 218, 230), 0.48f, UiTextAlign.Center);
        }

        private void DrawPauseOverlay(UiBatch ui)
        {
            ui.Rect(0f, 0f, TowerConfig.DesignWidth, TowerConfig.DesignHeight, new Color(0, 0, 0, 165));
            _game.PauseMenu.Draw(ui, 320f, TowerUiLayout.MenuTopY(TowerScreen.Paused), "PAUSED", null,
                TowerUiLayout.MenuWidth, TowerUiLayout.MenuItemHeight, TowerUiLayout.MenuSpacing,
                TowerUiLayout.MenuTitleHeight);
            string info = "WAVE " + _game.WaveNumber + "/" + _game.TotalWaves + "   GOLD " + _game.Gold +
                          "   CORE " + _game.BaseHealth + "/" + _game.BaseMaxHealth;
            ui.Text(info, 320f, 302f, new Color(224, 234, 250, 255), 0.58f, UiTextAlign.Center);
            ui.Text("ESC RESUME   -   GAME SPEED " + _game.GameSpeedLevel + "X (TAB IN GAME)", 320f, 318f,
                new Color(166, 182, 210, 235), 0.48f, UiTextAlign.Center);
        }

        private void DrawResultOverlay(UiBatch ui, bool victory)
        {
            if (victory)
            {
                ui.Rect(0f, 0f, TowerConfig.DesignWidth, TowerConfig.DesignHeight, new Color(4, 18, 16, 182));
                ui.Text("VICTORY", 320f, 40f, new Color(255, 232, 150, 255), 2.5f, UiTextAlign.Center);
                ui.Text("THE LAST BASTION STANDS!", 320f, 86f, new Color(160, 244, 210, 255), 1.0f,
                    UiTextAlign.Center);
            }
            else
            {
                ui.Rect(0f, 0f, TowerConfig.DesignWidth, TowerConfig.DesignHeight, new Color(20, 4, 8, 184));
                ui.Text("GAME OVER", 320f, 40f, new Color(255, 108, 116, 255), 2.5f, UiTextAlign.Center);
                ui.Text("THE LAST BASTION HAS FALLEN", 320f, 86f, new Color(224, 176, 184, 255), 1.0f,
                    UiTextAlign.Center);
            }

            ui.Panel(190f, 108f, 260f, 102f, new Color(8, 10, 18, 226), new Color(218, 178, 86, 170), 1.5f);
            ui.Text("WAVES CLEARED", 204f, 118f, DimText, 0.5f);
            ui.Text(_game.WavesCleared + "/" + _game.TotalWaves, 436f, 118f, GoldText, 0.55f, UiTextAlign.Right);
            ui.Text("ENEMIES DEFEATED", 204f, 134f, DimText, 0.5f);
            ui.Text(_game.EnemiesDefeated.ToString(CultureInfo.InvariantCulture), 436f, 134f,
                new Color(240, 244, 252, 255), 0.55f, UiTextAlign.Right);
            ui.Text("GOLD EARNED", 204f, 150f, DimText, 0.5f);
            ui.Text(_game.GoldEarned.ToString(CultureInfo.InvariantCulture), 436f, 150f,
                new Color(255, 230, 148, 255), 0.55f, UiTextAlign.Right);
            ui.Text("CORE HEALTH", 204f, 166f, DimText, 0.5f);
            ui.Text(_game.BaseHealth + "/" + _game.BaseMaxHealth, 436f, 166f, new Color(160, 230, 250, 255), 0.55f,
                UiTextAlign.Right);
            ui.Text("TIME", 204f, 182f, DimText, 0.5f);
            ui.Text(FormatTime(_game.RunTime), 436f, 182f, new Color(224, 232, 248, 255), 0.55f, UiTextAlign.Right);

            UiMenu menu = victory ? _game.VictoryMenu : _game.GameOverMenu;
            TowerScreen screen = victory ? TowerScreen.Victory : TowerScreen.GameOver;
            menu.Draw(ui, 320f, TowerUiLayout.MenuTopY(screen), victory ? "PLAY AGAIN?" : "TRY AGAIN?", null,
                TowerUiLayout.MenuWidth, TowerUiLayout.MenuItemHeight, TowerUiLayout.MenuSpacing,
                TowerUiLayout.MenuTitleHeight);
        }

        // ------------------------------------------------------------------
        // HUD, build bar and bottom panels
        // ------------------------------------------------------------------

        private void DrawHud(UiBatch ui)
        {
            ui.Rect(0f, 0f, TowerConfig.DesignWidth, TowerConfig.HudHeight, new Color(8, 10, 16, 242));
            ui.Line(0f, TowerConfig.HudHeight - 1f, TowerConfig.DesignWidth, TowerConfig.HudHeight - 1f, 1.5f,
                new Color(164, 132, 66, 200));

            // Gold panel.
            ui.Panel(4f, 4f, 130f, 26f, PanelFill, new Color(200, 162, 76, 200), 1.2f);
            Image goldIcon = GetImage("UI/ui_gold.bmp");
            if (goldIcon != null)
            {
                ui.ImageRegion(goldIcon, 7f, 9f, 16f, 16f, 0f, 0f, goldIcon.Width, goldIcon.Height);
            }

            ui.Text("GOLD", 26f, 5f, new Color(186, 170, 132, 255), 0.46f);
            ui.Text(_game.Gold.ToString(CultureInfo.InvariantCulture), 26f, 13f, GoldText, 1.0f);
            ui.Text("EARNED " + _game.GoldEarned, 130f, 5f, new Color(176, 166, 130, 230), 0.42f,
                UiTextAlign.Right);

            // Fortress core panel.
            bool critical = _game.BaseCritical;
            bool cursed = _game.BaseCursed;
            Color coreBorder = critical
                ? new Color(255, 92, 92, (int) (170 + 80 * (0.5 + 0.5 * Math.Sin(_time * 9f))))
                : cursed ? new Color(190, 122, 255, 230) : new Color(120, 176, 220, 200);
            ui.Panel(138f, 4f, 184f, 26f, PanelFill, coreBorder, 1.2f);
            Image coreIcon = GetImage("UI/ui_core.bmp");
            if (coreIcon != null)
            {
                ui.ImageRegion(coreIcon, 142f, 9f, 16f, 16f, 0f, 0f, coreIcon.Width, coreIcon.Height);
            }

            ui.Text("LAST BASTION", 164f, 4f, new Color(176, 212, 244, 255), 0.5f);
            float ratio = _game.BaseHealthRatio;
            float barX = 164f;
            float barY = 15f;
            float barW = 118f;
            float barH = 10f;
            ui.Rect(barX, barY, barW, barH, new Color(26, 24, 34, 255));
            Color hpFill = ratio > 0.6f ? new Color(92, 206, 132, 255) :
                ratio > 0.3f ? new Color(240, 190, 82, 255) : new Color(240, 82, 88, 255);
            if (cursed)
            {
                hpFill = new Color((int) ((hpFill.R + 200) / 2), (int) (hpFill.G * 0.6f),
                    (int) ((hpFill.B + 240) / 2), 255);
            }

            ui.Rect(barX, barY, barW * ratio, barH, hpFill);
            ui.Rect(barX, barY + 1f, barW * ratio, 2f, new Color(255, 255, 255, 44));
            ui.Outline(barX, barY, barW, barH, 1.2f, new Color(224, 232, 246, 150));
            ui.Text(_game.BaseHealth + "/" + _game.BaseMaxHealth, 314f, 15f, new Color(246, 248, 255, 255), 0.52f,
                UiTextAlign.Right);
            if (cursed)
            {
                ui.Text("CURSE " + _game.BaseCurseRemaining.ToString("0.0", CultureInfo.InvariantCulture) + "s",
                    164f, 27f, new Color(214, 154, 255, 255), 0.4f);
            }
            else if (critical)
            {
                ui.Text("CRITICAL", 164f, 27f, new Color(255, 120, 120, 255), 0.4f);
            }

            // Wave panel.
            ui.Panel(326f, 4f, 150f, 26f, PanelFill, new Color(176, 150, 92, 190), 1.2f);
            Image waveIcon = GetImage("UI/ui_wave.bmp");
            if (waveIcon != null)
            {
                ui.ImageRegion(waveIcon, 330f, 6f, 13f, 15f, 0f, 0f, waveIcon.Width, waveIcon.Height);
            }

            ui.Text("WAVE " + _game.WaveNumber + "/" + _game.TotalWaves, 346f, 5f,
                new Color(244, 236, 214, 255), 0.62f);
            if (_game.IsPreparing)
            {
                ui.Text("NEXT IN " + _game.PreparationRemaining.ToString("0.0", CultureInfo.InvariantCulture) + "s",
                    332f, 15f, new Color(150, 236, 190, 255), 0.5f);
            }
            else
            {
                ui.Text("ENEMIES " + _game.EnemiesRemaining + "  ALIVE " + _game.AliveEnemyCount, 332f, 15f,
                    new Color(236, 220, 200, 255), 0.46f);
            }

            ui.Text(Fit(_game.CurrentWave.Name, 34), 332f, 24f, new Color(168, 182, 208, 235), 0.4f);

            // Start wave button.
            bool canStart = _game.IsPreparing && _game.Screen == TowerScreen.Playing;
            bool startHover = TowerUiLayout.StartWaveButton.Contains(_mouseX, _mouseY);
            string startLabel = canStart ? "START WAVE" : _game.WaveInProgress ? "FIGHTING" : "WAIT";
            DrawButton(ui, TowerUiLayout.StartWaveButton, startLabel, canStart, canStart, startHover && canStart,
                canStart ? new Color(255, 244, 206, 255) : new Color(164, 164, 178, 230), 0.48f);
            if (canStart)
            {
                float pulse = 0.5f + 0.5f * (float) Math.Sin(_time * 5f);
                ui.Outline(TowerUiLayout.StartWaveButton.X - 1f, TowerUiLayout.StartWaveButton.Y - 1f,
                    TowerUiLayout.StartWaveButton.Width + 2f, TowerUiLayout.StartWaveButton.Height + 2f, 1.4f,
                    new Color(150, 240, 190, (int) (90 + 100 * pulse)));
            }

            // Speed button.
            bool speedHover = TowerUiLayout.SpeedButton.Contains(_mouseX, _mouseY);
            DrawButton(ui, TowerUiLayout.SpeedButton, _game.GameSpeedLevel + "X", true, false, speedHover,
                new Color(150, 224, 250, 255), 0.72f);

            // Pause button with pause bars.
            bool pauseHover = TowerUiLayout.PauseButton.Contains(_mouseX, _mouseY);
            ui.Panel(TowerUiLayout.PauseButton.X, TowerUiLayout.PauseButton.Y, TowerUiLayout.PauseButton.Width,
                TowerUiLayout.PauseButton.Height,
                pauseHover ? new Color(42, 46, 64, 240) : new Color(18, 22, 32, 235),
                pauseHover ? GoldText : new Color(150, 138, 104, 190), pauseHover ? 1.6f : 1.2f);
            ui.Rect(615f, 11f, 3f, 12f, new Color(238, 232, 212, 255));
            ui.Rect(622f, 11f, 3f, 12f, new Color(238, 232, 212, 255));

            // Boss health bar under the HUD.
            EnemyEntity boss = _game.Boss;
            if (boss != null)
            {
                float bossW = 300f;
                float bossX = 170f;
                ui.Panel(bossX - 8f, 36f, bossW + 16f, 22f, new Color(12, 8, 14, 224),
                    new Color(255, 96, 110, 200), 1.5f);
                ui.Text("WARLORD OF TARTARUS", bossX, 38f, new Color(255, 200, 206, 255), 0.46f);
                ui.Rect(bossX, 47f, bossW, 7f, new Color(32, 16, 24, 255));
                ui.Rect(bossX, 47f, bossW * boss.HealthRatio, 7f, new Color(240, 82, 102, 255));
                ui.Rect(bossX, 47f, bossW * boss.HealthRatio, 2f, new Color(255, 190, 190, 130));
                ui.Outline(bossX, 47f, bossW, 7f, 1f, new Color(255, 210, 214, 170));
            }
        }

        private void DrawBuildBar(UiBatch ui)
        {
            ui.Rect(0f, TowerConfig.BuildPanelTop, TowerConfig.DesignWidth, TowerConfig.BuildPanelHeight,
                new Color(8, 10, 16, 244));
            ui.Line(0f, TowerConfig.BuildPanelTop, TowerConfig.DesignWidth, TowerConfig.BuildPanelTop, 1.5f,
                new Color(164, 132, 66, 210));

            for (int i = 0; i < TowerCatalog.Count; i++)
            {
                TowerKind kind = (TowerKind) i;
                TowerDef def = TowerCatalog.Get(kind);
                TowerUiRect rect = TowerUiLayout.BuildButton(i);
                bool afford = _game.Gold >= def.Cost;
                bool selected = _game.SelectedBuildKind == kind;
                bool hover = rect.Contains(_mouseX, _mouseY) && _game.Screen == TowerScreen.Playing;
                Color fill = selected ? new Color(44, 50, 52, 242) : hover ? new Color(28, 32, 42, 240) :
                    new Color(16, 18, 26, 232);
                if (!afford)
                {
                    fill = new Color(24, 16, 20, 230);
                }

                Color border = selected ? GoldText : !afford ? new Color(124, 62, 68, 190) :
                    hover ? WithAlpha(def.Accent, 235) : new Color(96, 92, 92, 180);
                ui.Panel(rect.X, rect.Y, rect.Width, rect.Height, fill, border, selected ? 2.2f : 1.2f);
                Image icon = GetImage("Towers/" + TowerKindKey(kind) + "_idle_l1.bmp");
                if (icon != null)
                {
                    Color iconTint = afford ? new Color(255, 255, 255, 255) : new Color(120, 116, 124, 200);
                    ui.ImageRegion(icon, rect.X + 4f, rect.Y + 9f, 26f, 30f, 0f, 0f, icon.Width, icon.Height,
                        iconTint);
                }

                ui.Text(def.ShortName, rect.X + 33f, rect.Y + 7f,
                    afford ? new Color(238, 242, 250, 255) : new Color(156, 148, 152, 230), 0.46f);
                ui.Text(def.Cost.ToString(CultureInfo.InvariantCulture), rect.X + 33f, rect.Y + 20f,
                    afford ? GoldText : RedBad, 0.7f);
                Image coin = GetImage("UI/ui_gold.bmp");
                if (coin != null)
                {
                    ui.ImageRegion(coin, rect.X + 57f, rect.Y + 21f, 10f, 10f, 0f, 0f, coin.Width, coin.Height);
                }

                ui.Text((i + 1).ToString(CultureInfo.InvariantCulture), rect.X + rect.Width - 5f, rect.Y + 3f,
                    new Color(150, 160, 184, 230), 0.42f, UiTextAlign.Right);
                ui.Text(def.CanTargetAir ? "AIR + GND" : "GROUND", rect.X + 33f, rect.Y + 36f,
                    new Color(148, 162, 190, 230), 0.38f);
                if (!afford)
                {
                    ui.Outline(rect.X + 1f, rect.Y + 1f, rect.Width - 2f, rect.Height - 2f, 1f,
                        new Color(180, 64, 72, 180));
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

        private void DrawSelectedTowerPanel(UiBatch ui, TowerEntity tower)
        {
            TowerDef def = tower.Def;
            TowerStats stats = tower.Stats;
            ui.Panel(TowerUiLayout.TowerPanel.X, TowerUiLayout.TowerPanel.Y, TowerUiLayout.TowerPanel.Width,
                TowerUiLayout.TowerPanel.Height, PanelFill, WithAlpha(def.Accent, 210), 1.5f);
            Image icon = GetImage("Towers/" + TowerKindKey(tower.Kind) + "_idle_l" + tower.Level + ".bmp");
            if (icon != null)
            {
                ui.ImageRegion(icon, TowerUiLayout.TowerPanel.X + 3f, TowerUiLayout.TowerPanel.Y + 4f, 20f, 24f,
                    0f, 0f, icon.Width, icon.Height);
            }

            float tx = TowerUiLayout.TowerPanel.X + 25f;
            ui.Text(def.ShortName + "  LV" + tower.Level, tx, 300f, new Color(255, 244, 214, 255), 0.58f);
            if (tower.IsStunned)
            {
                ui.Text("STUNNED " + tower.StunTimer.ToString("0.0", CultureInfo.InvariantCulture) + "s", 632f,
                    301f, new Color(150, 214, 255, 255), 0.45f, UiTextAlign.Right);
            }

            string statLine = "DMG " + stats.Damage.ToString("0.#", CultureInfo.InvariantCulture) +
                              "  RNG " + ((int) stats.Range) + "  RATE " +
                              stats.AttacksPerSecond.ToString("0.0#", CultureInfo.InvariantCulture) + "/s";
            ui.Text(statLine, tx, 311f, new Color(190, 204, 228, 255), 0.46f);

            bool canUpgrade = !tower.IsMaxLevel && _game.Gold >= tower.UpgradeCost;
            string upgradeLabel = tower.IsMaxLevel
                ? "MAX LEVEL"
                : "UPGRADE " + tower.UpgradeCost;
            DrawButton(ui, TowerUiLayout.UpgradeButton, upgradeLabel, canUpgrade, false,
                TowerUiLayout.UpgradeButton.Contains(_mouseX, _mouseY), canUpgrade ? GoldText :
                    new Color(156, 148, 144, 230), 0.46f);
            int sellValue = _game.GetSellValue(tower);
            DrawButton(ui, TowerUiLayout.SellButton, "SELL +" + sellValue, true, false,
                TowerUiLayout.SellButton.Contains(_mouseX, _mouseY), new Color(255, 226, 156, 255), 0.46f);
            DrawButton(ui, TowerUiLayout.TargetButton, "TGT: " + tower.Targeting.ToString().ToUpperInvariant(), true,
                false, TowerUiLayout.TargetButton.Contains(_mouseX, _mouseY), new Color(156, 216, 250, 255), 0.42f);
        }

        private void DrawPlacementInfoPanel(UiBatch ui, TowerKind kind)
        {
            TowerDef def = TowerCatalog.Get(kind);
            ui.Panel(TowerUiLayout.TowerPanel.X, TowerUiLayout.TowerPanel.Y, TowerUiLayout.TowerPanel.Width,
                TowerUiLayout.TowerPanel.Height, PanelFill, WithAlpha(def.Accent, 210), 1.5f);
            ui.Text(def.Name + "  -  " + def.Cost + " GOLD", TowerUiLayout.TowerPanel.X + 6f,
                TowerUiLayout.TowerPanel.Y + 4f, WithAlpha(def.Accent, 255), 0.56f);
            ui.Text(def.Role, TowerUiLayout.TowerPanel.X + 6f, TowerUiLayout.TowerPanel.Y + 16f,
                new Color(196, 208, 232, 255), 0.44f);
            ui.Text(Fit(def.Description, 74), TowerUiLayout.TowerPanel.X + 6f, TowerUiLayout.TowerPanel.Y + 26f,
                new Color(168, 180, 206, 235), 0.42f);
            ui.Text("LEFT CLICK PLACE   RIGHT CLICK / ESC CANCEL", TowerUiLayout.TowerPanel.X + 6f,
                TowerUiLayout.TowerPanel.Y + 40f, new Color(255, 226, 148, 255), 0.45f);
        }

        private void DrawHelpPanel(UiBatch ui)
        {
            ui.Panel(TowerUiLayout.TowerPanel.X, TowerUiLayout.TowerPanel.Y, TowerUiLayout.TowerPanel.Width,
                TowerUiLayout.TowerPanel.Height, PanelFill, new Color(116, 106, 84, 180), 1.2f);
            ui.Text("SELECT A DIRT PLOT OR TOWER", TowerUiLayout.TowerPanel.X + 6f, TowerUiLayout.TowerPanel.Y + 4f,
                GoldText, 0.54f);
            ui.Text("1-5 BUILD   SPACE START WAVE   TAB SPEED", TowerUiLayout.TowerPanel.X + 6f,
                TowerUiLayout.TowerPanel.Y + 18f, new Color(196, 208, 232, 255), 0.45f);
            ui.Text("U UPGRADE   X SELL   T TARGET   ESC PAUSE", TowerUiLayout.TowerPanel.X + 6f,
                TowerUiLayout.TowerPanel.Y + 29f, new Color(196, 208, 232, 255), 0.45f);
            ui.Text("F3 DEBUG   F11 FULLSCREEN", TowerUiLayout.TowerPanel.X + 6f,
                TowerUiLayout.TowerPanel.Y + 40f, new Color(148, 164, 194, 225), 0.42f);
        }

        private void DrawBannerAndNotice(UiBatch ui)
        {
            if (_game.BannerTimer > 0f && !string.IsNullOrEmpty(_game.BannerText))
            {
                float fade = Math.Min(1f, _game.BannerTimer / 0.35f);
                int alpha = (int) (220f * fade);
                float y = _game.Boss != null ? 64f : 44f;
                ui.Panel(190f, y, 260f, 30f, new Color(8, 10, 18, alpha),
                    new Color(218, 178, 86, (int) (200f * fade)), 1.5f);
                ui.Text(_game.BannerText, 320f, y + 9f, new Color(255, 242, 204, (int) (255f * fade)), 0.68f,
                    UiTextAlign.Center);
            }

            if (_game.NoticeTimer > 0f && !string.IsNullOrEmpty(_game.NoticeText))
            {
                float fade = Math.Min(1f, _game.NoticeTimer / 0.3f);
                float width = Math.Min(370f, 60f + _game.NoticeText.Length * 4.2f);
                ui.Panel(320f - width * 0.5f, 272f, width, 18f, new Color(18, 10, 12, (int) (215f * fade)),
                    new Color(220, 116, 96, (int) (200f * fade)), 1f);
                ui.Text(_game.NoticeText, 320f, 276f, new Color(255, 214, 184, (int) (255f * fade)), 0.52f,
                    UiTextAlign.Center);
            }
        }

        private void DrawButton(UiBatch ui, TowerUiRect rect, string label, bool enabled, bool selected,
            bool hovered, Color textColor, float scale)
        {
            Color fill = !enabled ? new Color(18, 16, 22, 226) :
                selected ? new Color(42, 46, 58, 242) : hovered ? new Color(32, 34, 48, 238) :
                    new Color(18, 20, 30, 232);
            Color border = selected ? GoldText : hovered && enabled ? new Color(216, 196, 144, 230) :
                enabled ? new Color(136, 126, 106, 190) : new Color(78, 72, 80, 180);
            ui.Panel(rect.X, rect.Y, rect.Width, rect.Height, fill, border, selected ? 1.8f : 1f);
            ui.Text(label, rect.CenterX, rect.CenterY - 7f * scale, textColor, scale, UiTextAlign.Center);
        }

        // ------------------------------------------------------------------
        // Small helpers shared by drawing code
        // ------------------------------------------------------------------

        private static Color WithAlpha(Color color, int alpha)
        {
            return new Color((int) color.R, (int) color.G, (int) color.B, Math.Max(0, Math.Min(255, alpha)));
        }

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

        private static string FormatTime(float seconds)
        {
            int total = Math.Max(0, (int) seconds);
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        private static float Clamp01(float value)
        {
            return Math.Max(0f, Math.Min(1f, value));
        }
    }
}
