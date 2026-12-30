// --------------------------------------------------------------------------
//  File:RopeDirector.UI.cs
//  Alis: ROPEBOUND - Physics Adventure - menus, HUD, level select and Physics Lab UI
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.RopePhysics
{
    /// <summary>
    /// The rope director class
    /// </summary>
    public sealed partial class RopeDirector
    {
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color GoldText = new Color(255, 228, 156, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color DimText = new Color(176, 190, 210, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color GoodGreen = new Color(132, 232, 156, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color BadRed = new Color(255, 110, 110, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color BlueText = new Color(140, 214, 250, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color VioletText = new Color(202, 174, 255, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color CyanText = new Color(112, 224, 230, 255);

        /// <summary>
        /// The cut corner
        /// </summary>
        private static readonly UiWidgetTheme RopeTheme = new UiWidgetTheme
        {
            PanelFill = new Color(9, 17, 26, 255),
            PanelRaised = new Color(18, 32, 44, 255),
            Border = new Color(66, 112, 130, 255),
            BorderBright = new Color(246, 206, 126, 255),
            Accent = new Color(246, 206, 126, 255),
            AccentSoft = new Color(94, 210, 222, 255),
            ButtonFill = new Color(18, 34, 46, 255),
            ButtonHover = new Color(28, 54, 68, 255),
            ButtonSelected = new Color(34, 82, 96, 255),
            ButtonDisabled = new Color(18, 24, 32, 255),
            Text = new Color(238, 246, 252, 255),
            MutedText = new Color(160, 184, 200, 255),
            SelectedText = new Color(255, 250, 228, 255),
            Track = new Color(7, 13, 20, 255),
            Positive = new Color(120, 234, 168, 255),
            Negative = new Color(255, 118, 112, 255),
            Shape = UiWidgetShape.CutCorner
        };

        /// <summary>
        /// The color
        /// </summary>
        private static readonly UiWidgetTheme RopeCardLockedTheme = BuildCardTheme(
            new Color(14, 20, 28, 255), new Color(66, 76, 90, 255), new Color(22, 30, 40, 255));

        /// <summary>
        /// The color
        /// </summary>
        private static readonly UiWidgetTheme RopeCardClearedTheme = BuildCardTheme(
            new Color(10, 26, 28, 255), new Color(96, 178, 134, 255), new Color(18, 44, 46, 255));

        /// <summary>
        /// Builds the card theme using the specified fill
        /// </summary>
        /// <param name="fill">The fill</param>
        /// <param name="border">The border</param>
        /// <param name="buttonFill">The button fill</param>
        /// <returns>The theme</returns>
        private static UiWidgetTheme BuildCardTheme(Color fill, Color border, Color buttonFill)
        {
            UiWidgetTheme theme = RopeTheme.Clone();
            theme.PanelFill = fill;
            theme.Border = border;
            theme.ButtonFill = buttonFill;
            return theme;
        }

        /// <summary>Draws the active screen.</summary>
        /// <param name="ui">Batch.</param>
        /// <param name="viewport">Viewport.</param>
        protected override void DrawGame(UiBatch ui, UiViewport viewport)
        {
            switch (_game.Screen)
            {
                case RopeScreen.MainMenu:
                    DrawMainMenu(ui);
                    break;
                case RopeScreen.LevelSelect:
                    DrawLevelSelect(ui);
                    break;
                case RopeScreen.Options:
                    DrawOptionsScreen(ui);
                    break;
                case RopeScreen.Playing:
                    DrawWorldScreen(ui);
                    DrawHud(ui);
                    DrawInteractionPrompt(ui);
                    DrawToastAndBanner(ui);
                    if (_game.DebugEnabled)
                    {
                        DrawDebugToggles(ui);
                    }

                    break;
                case RopeScreen.PhysicsLab:
                    DrawWorldScreen(ui);
                    DrawLabUi(ui);
                    DrawToastAndBanner(ui);
                    if (_game.DebugEnabled)
                    {
                        DrawDebugToggles(ui);
                    }

                    break;
                case RopeScreen.Paused:
                    DrawWorldScreen(ui);
                    DrawPauseOverlay(ui);
                    break;
                case RopeScreen.Victory:
                    DrawWorldScreen(ui);
                    DrawVictoryOverlay(ui);
                    break;
            }

            if (_hurtFlash > 0f)
            {
                ui.Rect(0f, 0f, RopeConfig.DesignWidth, RopeConfig.DesignHeight,
                    new Color(220, 42, 54, (int) Math.Min(105f, _hurtFlash * 320f)));
            }

            if (_pickupFlash > 0f)
            {
                ui.Rect(0f, 0f, RopeConfig.DesignWidth, RopeConfig.DesignHeight,
                    new Color(255, 224, 138, (int) Math.Min(58f, _pickupFlash * 180f)));
            }
        }

        /// <summary>
        /// Ls the text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The string</returns>
        private static string L(string text)
        {
            return SampleLocalization.Translate(text);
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

            return text.Length <= maxChars ? text : text.Substring(0, Math.Max(0, maxChars - 2)) + "..";
        }

        /// <summary>
        /// Fits the width using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="maxWidth">The max width</param>
        /// <param name="scale">The scale</param>
        /// <returns>The string</returns>
        private static string FitWidth(string text, float maxWidth, float scale)
        {
            if (string.IsNullOrEmpty(text) || scale <= 0f)
            {
                return string.Empty;
            }

            int maxChars = Math.Max(1, (int) (maxWidth / (BitmapFont.Advance * scale)));
            return Fit(text, maxChars);
        }

        /// <summary>
        /// Draws the rope button using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="rect">The rect</param>
        /// <param name="label">The label</param>
        /// <param name="selected">The selected</param>
        /// <param name="enabled">The enabled</param>
        /// <param name="scale">The scale</param>
        /// <param name="theme">The theme</param>
        private void DrawRopeButton(UiBatch ui, RopeUiRect rect, string label, bool selected, bool enabled,
            float scale = 0.7f, UiWidgetTheme theme = null)
        {
            bool hover = enabled && _mouseValid && rect.Contains(_mouseX, _mouseY);
            UiWidgets.Button(ui, rect.X, rect.Y, rect.Width, rect.Height, label, selected, hover, theme ?? RopeTheme,
                scale, enabled);
        }

        /// <summary>
        /// Draws the menu panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="menu">The menu</param>
        /// <param name="centerX">The center</param>
        /// <param name="top">The top</param>
        /// <param name="width">The width</param>
        /// <param name="itemHeight">The item height</param>
        /// <param name="spacing">The spacing</param>
        /// <param name="titleHeight">The title height</param>
        /// <param name="title">The title</param>
        /// <param name="titleScale">The title scale</param>
        private void DrawMenuPanel(UiBatch ui, UiMenu menu, float centerX, float top, float width, float itemHeight,
            float spacing, float titleHeight, string title, float titleScale = 0.95f)
        {
            float panelHeight = menu.GetPanelHeight(itemHeight, spacing, titleHeight);
            UiWidgets.Panel(ui, centerX - width * 0.5f, top, width, panelHeight, RopeTheme, true, true);
            if (!string.IsNullOrEmpty(title))
            {
                float titleHeightPx = BitmapFont.LineHeight * titleScale;
                ui.Text(title, centerX, top + (titleHeight - titleHeightPx) * 0.5f, RopeTheme.BorderBright,
                    titleScale, UiTextAlign.Center);
            }

            for (int i = 0; i < menu.Count; i++)
            {
                UiRect item = UiMenu.GetItemRect(i, centerX, top, width, itemHeight, spacing, titleHeight);
                DrawRopeButton(ui, new RopeUiRect(item.X, item.Y, item.Width, item.Height), menu.Items[i],
                    menu.SelectedIndex == i, true, Math.Max(0.68f, itemHeight < 26f ? 0.68f : 0.78f));
            }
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
                ui.BackgroundImage(background, -3f + drift * 0.4f, -2f, RopeConfig.DesignWidth + 6f,
                    RopeConfig.DesignHeight + 4f);
            }
            else
            {
                ui.Rect(0f, 0f, RopeConfig.DesignWidth, RopeConfig.DesignHeight, new Color(16, 22, 36, 255));
            }

            // Blueprint grid on the title side.
            for (int i = 0; i <= 11; i++)
            {
                float gx = 14f + i * 29f;
                ui.Rect(gx, 18f, 1f, 300f, new Color(120, 196, 214, 22));
            }

            for (int i = 0; i <= 10; i++)
            {
                float gy = 18f + i * 30f;
                ui.Rect(14f, gy, 320f, 1f, new Color(120, 196, 214, 20));
            }

            ui.Rect(0f, 0f, RopeConfig.DesignWidth, 118f, new Color(4, 8, 16, 70));
            ui.Rect(0f, RopeConfig.DesignHeight - 42f, RopeConfig.DesignWidth, 42f, new Color(4, 8, 16, 170));

            // Animated floating dust/firefly motes over the panorama.
            for (int i = 0; i < 18; i++)
            {
                float fx = 24f + (i * 79 % 380);
                float fy = 100f + (i * 53 % 210) + (float) Math.Sin(_time * (0.7f + i * 0.05f) + i) * 7f;
                fx += (float) Math.Sin(_time * 0.5f + i * 1.2f) * 10f;
                int alpha = 70 + (int) (120f * (0.5f + 0.5f * Math.Sin(_time * 1.8f + i)));
                ui.Rect(fx, fy, 2f, 2f, new Color(255, 236, 164, alpha));
            }

            float titleX = 172f;
            ui.Text(L("ROPEBOUND"), titleX, 20f, new Color(255, 242, 196, 255), 2.15f, UiTextAlign.Center);
            ui.Text(L("PHYSICS ADVENTURE"), titleX, 62f, new Color(150, 228, 194, 255), 0.78f, UiTextAlign.Center);
            ui.Rect(titleX - 118f, 84f, 236f, 2f, new Color(246, 206, 126, 180));
            ui.Rect(titleX - 118f, 84f, 36f, 2f, CyanText);
            ui.Text(L("SWING  •  CLIMB  •  SOLVE  •  SURVIVE THE PHYSICS"), titleX, 92f,
                new Color(210, 224, 240, 240), 0.65f, UiTextAlign.Center);

            // Gear and rope schematic motif.
            DrawGearMotif(ui, 64f, 148f, 19f, new Color(246, 206, 126, 120));
            DrawGearMotif(ui, 282f, 152f, 15f, new Color(94, 210, 222, 110));
            Vector2F prev = new Vector2F(22f, 136f);
            for (int i = 1; i <= 28; i++)
            {
                float t = i / 28f;
                float x = 22f + t * 296f;
                float y = 136f + (float) Math.Sin(t * Math.PI * 3f) * 7f * (1f - t * 0.35f) + t * 14f;
                ui.Line(prev.X, prev.Y, x, y, 2f, new Color(188, 146, 92, 190));
                prev = new Vector2F(x, y);
            }

            ui.Text(L("ROPEBOUND  •  8 PHYSICS PUZZLES  •  PHYSICS LAB SANDBOX  •  ALIS"), 168f, 184f,
                new Color(166, 190, 214, 230), 0.65f, UiTextAlign.Center);

            float cx = RopeUiLayout.MenuCenterX(RopeScreen.MainMenu);
            float top = RopeUiLayout.MenuTopY(RopeScreen.MainMenu);
            DrawMenuPanel(ui, _game.MainMenu, cx, top, RopeUiLayout.MenuWidth, RopeUiLayout.MenuItemHeight,
                RopeUiLayout.MenuSpacing, RopeUiLayout.MenuTitleHeight, "MAIN MENU", 0.95f);

            UiWidgets.Panel(ui, 22f, 282f, 292f, 60f, RopeTheme, false, false);
            ui.Rect(26f, 286f, 3f, 52f, RopeTheme.AccentSoft);
            string hint = L("A/D MOVE   SPACE JUMP   E INTERACT / GRAB ROPE   F3 DEBUG");
            ui.Text(FitWidth(hint, 272f, 0.65f), 168f, 294f, new Color(226, 236, 250, 240), 0.65f,
                UiTextAlign.Center);
            ui.Text(FitWidth(L("ESC PAUSE   F11 FULLSCREEN"), 272f, 0.65f), 168f, 312f,
                new Color(160, 184, 208, 235), 0.65f, UiTextAlign.Center);

            DrawNotice(ui, 168f, 216f, 288f);
        }

        /// <summary>
        /// Draws the gear motif using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="radius">The radius</param>
        /// <param name="color">The color</param>
        private static void DrawGearMotif(UiBatch ui, float cx, float cy, float radius, Color color)
        {
            int segments = 10;
            Vector2F previous = Vec.Zero;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * (float) Math.PI * 2f / segments;
                float r = radius + (i % 2 == 0 ? 3f : -2f);
                Vector2F point = new Vector2F(cx + (float) Math.Cos(angle) * r, cy + (float) Math.Sin(angle) * r);
                if (i > 0)
                {
                    ui.Line(previous.X, previous.Y, point.X, point.Y, 1.5f, color);
                }

                previous = point;
            }

            ui.Outline(cx - 7f, cy - 7f, 14f, 14f, 1.5f, color);
            ui.Rect(cx - 2f, cy - 2f, 4f, 4f, color);
        }

        /// <summary>
        /// Draws the level select using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawLevelSelect(UiBatch ui)
        {
            DrawMenuBackdrop(ui);
            ui.Rect(0f, 0f, RopeConfig.DesignWidth, RopeConfig.DesignHeight, new Color(4, 10, 18, 155));
            for (int i = 0; i <= 20; i++)
            {
                float gx = i * 32f;
                ui.Rect(gx, 0f, 1f, RopeConfig.DesignHeight, new Color(120, 196, 214, 18));
            }

            ui.Text(L("LEVEL SELECT"), 320f, 8f, GoldText, 1.2f, UiTextAlign.Center);
            ui.Text(L("CHOOSE A PHYSICS PUZZLE   •   COMPLETE LEVELS TO UNLOCK THE NEXT"), 320f, 27f,
                new Color(194, 210, 234, 235), 0.65f, UiTextAlign.Center);
            for (int i = 0; i < RopeConfig.LevelCount; i++)
            {
                LevelDefinition def = LevelCatalog.Get(i);
                RopeUiRect card = RopeUiLayout.LevelCard(i);
                bool selected = _game.LevelSelectIndex == i;
                bool unlocked = _game.Progress.IsUnlocked(i);
                bool completed = _game.Progress.IsCompleted(i);
                UiWidgetTheme cardTheme = !unlocked ? RopeCardLockedTheme :
                    completed ? RopeCardClearedTheme : RopeTheme;
                UiWidgets.Panel(ui, card.X, card.Y, card.Width, card.Height, cardTheme, selected, false);
                if (selected)
                {
                    ui.Rect(card.X + 8f, card.Y + card.Height - 4f, card.Width - 16f, 2f, RopeTheme.Accent);
                }

                ui.Text((i + 1).ToString("00", CultureInfo.InvariantCulture), card.X + 8f, card.Y + 7f,
                    unlocked ? GoldText : new Color(108, 116, 132, 230), 0.82f);
                ui.Text(FitWidth(L(def.Theme.ToString().ToUpperInvariant()), 78f, 0.65f),
                    card.X + card.Width - 8f, card.Y + 9f,
                    unlocked ? new Color(176, 196, 220, 230) : new Color(96, 102, 118, 220), 0.65f,
                    UiTextAlign.Right);
                ui.Text(FitWidth(L(def.Name), card.Width - 16f, 0.72f), card.X + 8f, card.Y + 27f,
                    unlocked ? new Color(246, 240, 218, 255) : new Color(120, 124, 138, 225), 0.72f);
                ui.Text(FitWidth(L(def.Subtitle), card.Width - 16f, 0.65f), card.X + 8f, card.Y + 42f,
                    unlocked ? new Color(150, 190, 224, 240) : new Color(94, 100, 116, 220), 0.65f);
                ui.Line(card.X + 8f, card.Y + 57f, card.Right - 8f, card.Y + 57f, 1f,
                    new Color(120, 128, 148, 130));

                if (!unlocked)
                {
                    Image lockIcon = GetImage("UI/icon_lock.bmp");
                    if (lockIcon != null)
                    {
                        ui.ImageRegion(lockIcon, card.X + 8f, card.Y + 66f, 14f, 14f, 0f, 0f, lockIcon.Width,
                            lockIcon.Height);
                    }

                    ui.Text(L("LOCKED"), card.X + 27f, card.Y + 68f, new Color(148, 152, 168, 235), 0.65f);
                }
                else if (completed)
                {
                    Image checkIcon = GetImage("UI/icon_check.bmp");
                    if (checkIcon != null)
                    {
                        ui.ImageRegion(checkIcon, card.X + 8f, card.Y + 65f, 14f, 14f, 0f, 0f, checkIcon.Width,
                            checkIcon.Height);
                    }

                    ui.Text(FitWidth(L("CLEARED  ") + FormatTime(_game.Progress.GetBestTime(i)),
                        card.Width - 40f, 0.65f), card.X + 27f, card.Y + 67f,
                        new Color(152, 232, 176, 245), 0.65f);
                    ui.Text(FitWidth(L("ATTEMPTS") + " " +
                        _game.Progress.GetBestAttempts(i).ToString(CultureInfo.InvariantCulture),
                        card.Width - 40f, 0.65f), card.X + 27f, card.Y + 83f,
                        new Color(176, 204, 226, 235), 0.65f);
                }
                else
                {
                    ui.Rect(card.X + 8f, card.Y + 67f, 8f, 8f, RopeTheme.AccentSoft);
                    ui.Text(L("READY TO PLAY"), card.X + 23f, card.Y + 66f, new Color(196, 220, 244, 240), 0.65f);
                }
            }

            DrawNotice(ui, 320f, 314f, 330f);
            ui.Text(L("ARROWS SELECT   ENTER PLAY   ESC BACK   CLICK A LEVEL CARD"), 320f, 340f,
                new Color(214, 226, 244, 235), 0.65f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the options screen using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawOptionsScreen(UiBatch ui)
        {
            DrawMenuBackdrop(ui);
            ui.Rect(0f, 0f, RopeConfig.DesignWidth, RopeConfig.DesignHeight, new Color(5, 9, 16, 140));
            RopeUiRect panel = RopeUiLayout.OptionsPanel;
            UiWidgets.Panel(ui, panel.X, panel.Y, panel.Width, panel.Height, RopeTheme, true, true);
            ui.Text(L("OPTIONS"), 320f, panel.Y + 10f, GoldText, 1.0f, UiTextAlign.Center);
            ui.Text(L("AUDIO & PRESENTATION"), 320f, panel.Y + 28f, new Color(184, 200, 224, 240), 0.65f,
                UiTextAlign.Center);
            ui.Rect(panel.X + 24f, panel.Y + 44f, panel.Width - 48f, 1f, new Color(246, 206, 126, 95));
            string[] labels = { "MASTER VOLUME", "MUSIC VOLUME", "SFX VOLUME", "SCREEN SHAKE" };
            for (int row = 0; row < 4; row++)
            {
                RopeUiRect rect = RopeUiLayout.OptionRow(row);
                bool selected = _game.OptionsRowIndex == row;
                bool hover = _mouseValid && rect.Contains(_mouseX, _mouseY);
                UiWidgets.Panel(ui, rect.X, rect.Y, rect.Width, rect.Height, RopeTheme, selected || hover, false);
                if (row <= 2)
                {
                    float volume = _game.Settings.GetVolume(row);
                    string valueText = ((int) Math.Round(volume * 100f)).ToString(CultureInfo.InvariantCulture) + "%";
                    UiWidgets.Slider(ui, rect.X + 8f, rect.Y + 4f, 368f, L(labels[row]), volume, valueText, RopeTheme,
                        selected, 0.68f);
                }
                else
                {
                    bool shake = _game.Settings.ScreenShake;
                    UiWidgets.Toggle(ui, rect.X + 8f, rect.Y + 5f, 300f, 28f, L(labels[row]), shake, selected,
                        RopeTheme, 0.68f);
                    ui.Text(L(shake ? "ON" : "OFF"), rect.X + 376f, rect.Y + 13f,
                        shake ? GoodGreen : BadRed, 0.68f, UiTextAlign.Right);
                }

                DrawRopeButton(ui, RopeUiLayout.OptionMinus(row), "-", false, true, 0.78f);
                DrawRopeButton(ui, RopeUiLayout.OptionPlus(row), "+", false, true, 0.78f);
            }

            bool backSelected = _game.OptionsRowIndex == 4;
            DrawRopeButton(ui, RopeUiLayout.OptionsBackButton, L("BACK"), backSelected, true, 0.78f);
            ui.Text(L("ARROWS SELECT / ADJUST   ENTER CONFIRM   ESC BACK"), 320f, panel.Y + panel.Height - 24f,
                new Color(170, 190, 214, 235), 0.65f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the menu backdrop using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMenuBackdrop(UiBatch ui)
        {
            Image background = GetImage("UI/bg_title.bmp");
            if (background != null)
            {
                ui.BackgroundImage(background, -2f, -2f, RopeConfig.DesignWidth + 4f,
                    RopeConfig.DesignHeight + 4f);
            }
            else
            {
                ui.Rect(0f, 0f, RopeConfig.DesignWidth, RopeConfig.DesignHeight, new Color(14, 20, 34, 255));
            }
        }

        /// <summary>
        /// Draws the hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawHud(UiBatch ui)
        {
            LevelRuntime level = _game.CurrentLevel;
            PlayerController p = _game.Player;
            if (level == null || p == null)
            {
                return;
            }

            UiWidgets.Panel(ui, 6f, 5f, 300f, 64f, RopeTheme, false, false);
            ui.Rect(10f, 9f, 3f, 56f, RopeTheme.Accent);
            string levelTitle = L("LEVEL ") + (level.Index + 1).ToString("00", CultureInfo.InvariantCulture) +
                                "  " + L(level.Name);
            ui.Text(FitWidth(levelTitle, 284f, 0.72f), 18f, 10f, GoldText, 0.72f);
            string statLine = L("TIME ") + FormatTime(_game.LevelTime) + L("   ATTEMPTS ") + _game.Attempts +
                              L("   DEATHS ") + _game.Deaths;
            ui.Text(FitWidth(statLine, 284f, 0.65f), 18f, 26f, new Color(224, 236, 250, 250), 0.65f);
            string stateLine = L("STATE ") + p.State.ToString().ToUpperInvariant() + L("   HP ") + p.Health + "/" +
                               p.MaxHealth + L("   ROPES ") + _game.RopeGrabs + L("   PUSH ") + _game.Pushes;
            ui.Text(FitWidth(stateLine, 284f, 0.65f), 18f, 41f,
                p.IsDead ? BadRed : new Color(180, 228, 206, 245), 0.65f);
            float healthRatio = p.MaxHealth > 0 ? Vec.Clamp(p.Health / (float) p.MaxHealth, 0f, 1f) : 0f;
            UiWidgets.ProgressBar(ui, 18f, 56f, 280f, 5f, healthRatio, p.IsDead ? BadRed : RopeTheme.Positive,
                RopeTheme, 2);

            UiWidgets.Panel(ui, 312f, 5f, 322f, 46f, RopeTheme, false, false);
            ui.Rect(316f, 9f, 3f, 38f, RopeTheme.AccentSoft);
            string puzzle = _game.PuzzleSolved
                ? L("PUZZLE SOLVED")
                : L("PUZZLE: ") + level.Definition.Puzzle.ToString().ToUpperInvariant();
            ui.Text(FitWidth(puzzle, 304f, 0.72f), 324f, 11f, _game.PuzzleSolved ? GoodGreen : VioletText, 0.72f);
            ui.Text(FitWidth(L("E INTERACT   SPACE JUMP   ESC PAUSE   F3 DEBUG"), 304f, 0.65f), 324f, 27f,
                new Color(170, 190, 214, 235), 0.65f);

            UiWidgets.Panel(ui, 180f, 326f, 280f, 24f, RopeTheme, false, false);
            ui.Rect(184f, 330f, 3f, 16f, RopeTheme.AccentSoft);
            ui.Text(FitWidth(L("A/D MOVE   SHIFT RUN   ROPE GRIP WITH E"), 260f, 0.65f), 320f, 333f,
                new Color(186, 204, 226, 240), 0.65f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the interaction prompt using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawInteractionPrompt(UiBatch ui)
        {
            string prompt = _game.InteractionPrompt;
            if (string.IsNullOrEmpty(prompt))
            {
                return;
            }

            string localized = L(prompt);
            float width = Math.Min(540f, Math.Max(120f, 28f + localized.Length * BitmapFont.Advance * 0.65f));
            UiWidgets.Panel(ui, 320f - width * 0.5f, 294f, width, 22f, RopeTheme, true, false);
            ui.Rect(320f - width * 0.5f + 6f, 299f, 4f, 12f, RopeTheme.Accent);
            ui.Text(FitWidth(localized, width - 26f, 0.65f), 320f, 300f, new Color(255, 242, 210, 255), 0.65f,
                UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the toast and banner using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawToastAndBanner(UiBatch ui)
        {
            bool lab = _game.Screen == RopeScreen.PhysicsLab;
            float centerX = lab ? 190f : 320f;
            float maxWidth = lab ? 360f : 560f;
            if (_game.BannerTimer > 0f && !string.IsNullOrEmpty(_game.BannerText))
            {
                float fade = Math.Min(1f, _game.BannerTimer / 0.35f);
                string localized = L(_game.BannerText);
                float width = Math.Min(maxWidth, Math.Max(130f, 28f + localized.Length * BitmapFont.Advance * 0.68f));
                float y = lab ? 40f : 74f;
                UiWidgets.Panel(ui, centerX - width * 0.5f, y, width, 22f, RopeTheme, false, false);
                ui.Rect(centerX - width * 0.5f + 6f, y + 5f, 4f, 12f, RopeTheme.Accent);
                ui.Text(FitWidth(localized, width - 26f, 0.68f), centerX, y + 6f,
                    new Color(255, 244, 210, (int) (255f * fade)), 0.68f, UiTextAlign.Center);
            }

            DrawNotice(ui, centerX, lab ? 66f : 100f, maxWidth);
        }

        /// <summary>
        /// Draws the notice using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="centerX">The center</param>
        /// <param name="y">The </param>
        /// <param name="maxWidth">The max width</param>
        private void DrawNotice(UiBatch ui, float centerX, float y, float maxWidth)
        {
            if (_game.NoticeTimer > 0f && !string.IsNullOrEmpty(_game.NoticeText))
            {
                float fade = Math.Min(1f, _game.NoticeTimer / 0.3f);
                string localized = L(_game.NoticeText);
                float width = Math.Min(maxWidth, Math.Max(120f, 28f + localized.Length * BitmapFont.Advance * 0.65f));
                UiWidgets.Panel(ui, centerX - width * 0.5f, y, width, 20f, RopeTheme, false, false);
                ui.Rect(centerX - width * 0.5f + 6f, y + 4f, 4f, 12f, BadRed);
                ui.Text(FitWidth(localized, width - 26f, 0.65f), centerX, y + 5f,
                    new Color(255, 214, 190, (int) (255f * fade)), 0.65f, UiTextAlign.Center);
            }
        }

        /// <summary>
        /// Draws the debug toggles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawDebugToggles(UiBatch ui)
        {
            RopeUiRect panel = RopeUiLayout.DebugTogglePanel;
            UiWidgets.Panel(ui, panel.X, panel.Y, panel.Width, panel.Height, RopeTheme, false, true);
            ui.Text(L("F3 DEBUG LAYERS"), panel.X + 8f, panel.Y + 6f, new Color(156, 240, 255, 255), 0.68f);
            for (int row = 0; row < PhysicsDebug.AllFlags.Length; row++)
            {
                RopeUiRect rect = RopeUiLayout.DebugToggleRow(row);
                DebugFlag flag = PhysicsDebug.AllFlags[row];
                bool on = _game.IsDebugFlagEnabled(flag);
                bool hover = rect.Contains(_mouseX, _mouseY);
                if (hover)
                {
                    ui.Rect(rect.X, rect.Y, rect.Width, rect.Height, new Color(28, 64, 78, 190));
                }

                ui.Rect(rect.X + 2f, rect.Y + 2f, 9f, 9f, on ? new Color(110, 238, 206, 255) :
                    new Color(18, 26, 36, 255));
                ui.Outline(rect.X + 2f, rect.Y + 2f, 9f, 9f, 1f, new Color(156, 204, 222, 215));
                ui.Text(flag.ToString().ToUpperInvariant(), rect.X + 18f, rect.Y + 1.5f, on ?
                    new Color(218, 248, 255, 250) : new Color(126, 138, 154, 235), 0.65f);
            }
        }

        /// <summary>
        /// Draws the pause overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPauseOverlay(UiBatch ui)
        {
            UiWidgets.ModalScrim(ui, RopeConfig.DesignWidth, RopeConfig.DesignHeight, 205,
                new Color(4, 8, 14, 255));
            UiMenu menu = _game.PauseMenu;
            float cx = 320f;
            float top = RopeUiLayout.MenuTopY(RopeScreen.Paused);
            DrawMenuPanel(ui, menu, cx, top, RopeUiLayout.MenuWidth, RopeUiLayout.MenuItemHeight,
                RopeUiLayout.MenuSpacing, RopeUiLayout.MenuTitleHeight, "PAUSED", 0.95f);
            string context;
            if (_game.IsLabMode)
            {
                context = L("PHYSICS LAB SANDBOX");
            }
            else if (_game.CurrentLevel != null)
            {
                context = L("LEVEL ") + (_game.CurrentLevel.Index + 1).ToString("00", CultureInfo.InvariantCulture) +
                          "  " + L(_game.CurrentLevel.Name) + L("   TIME ") + FormatTime(_game.LevelTime) +
                          L("   ATTEMPTS ") + _game.Attempts;
            }
            else
            {
                context = L("PAUSED");
            }

            ui.Text(FitWidth(context, 600f, 0.68f), 320f, 268f, new Color(230, 238, 252, 250), 0.68f,
                UiTextAlign.Center);
            if (!_game.IsLabMode && _game.CurrentLevel != null)
            {
                string hint = L(_game.CurrentLevel.Hint);
                ui.Text(FitWidth(hint, 584f, 0.65f), 320f, 286f, new Color(176, 198, 224, 240), 0.65f,
                    UiTextAlign.Center);
            }

            ui.Text(L("ESC RESUME   •   ENTER SELECT   •   F11 FULLSCREEN"), 320f, 340f,
                new Color(160, 182, 208, 235), 0.65f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the victory overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawVictoryOverlay(UiBatch ui)
        {
            LevelRuntime level = _game.CurrentLevel;
            UiWidgets.ModalScrim(ui, RopeConfig.DesignWidth, RopeConfig.DesignHeight, 210,
                new Color(4, 10, 14, 255));
            bool lastLevel = level != null && !_game.HasNextLevel;
            ui.Text(L(lastLevel ? "ALL LEVELS CLEARED!" : "LEVEL COMPLETE!"), 320f, 8f,
                new Color(255, 236, 164, 255), 1.28f, UiTextAlign.Center);
            if (level != null)
            {
                string subtitle = L("LEVEL ") + (level.Index + 1).ToString("00", CultureInfo.InvariantCulture) +
                                  "  " + L(level.Name) + "  •  " + L(level.Subtitle);
                ui.Text(FitWidth(subtitle, 610f, 0.68f), 320f, 29f, new Color(190, 232, 208, 250), 0.68f,
                    UiTextAlign.Center);
            }

            RopeUiRect stats = RopeUiLayout.VictoryStatsPanel;
            UiWidgets.Panel(ui, stats.X, stats.Y, stats.Width, stats.Height, RopeTheme, false, true);
            float y = stats.Y + 7f;
            DrawStatRow(ui, "TIME", FormatTime(_game.LevelTime), ref y);
            DrawStatRow(ui, "ATTEMPTS", _game.Attempts.ToString(CultureInfo.InvariantCulture), ref y);
            DrawStatRow(ui, "ROPE GRABS", _game.RopeGrabs.ToString(CultureInfo.InvariantCulture), ref y);
            DrawStatRow(ui, "PUSHES", _game.Pushes.ToString(CultureInfo.InvariantCulture), ref y);
            DrawStatRow(ui, "DEATHS", _game.Deaths.ToString(CultureInfo.InvariantCulture), ref y);
            DrawStatRow(ui, "PUZZLE", _game.PuzzleSolved ? "SOLVED" : "CLEARED", ref y);
            DrawStatRow(ui, "RECORD", _game.VictoryNewBest ? "NEW BEST!" : "COMPLETED", ref y);
            if (_game.HasNextLevel)
            {
                LevelDefinition next = LevelCatalog.Get(_game.CurrentLevelIndex + 1);
                if (next != null)
                {
                    ui.Text(FitWidth(L("NEXT: ") + L(next.Name), stats.Width - 24f, 0.65f), 320f,
                        stats.Bottom - 24f, new Color(190, 214, 242, 240), 0.65f, UiTextAlign.Center);
                }
            }
            else
            {
                ui.Text(FitWidth(L("THE ISLAND'S MECHANISMS ARE YOURS"), stats.Width - 24f, 0.65f), 320f,
                    stats.Bottom - 24f, new Color(190, 214, 242, 240), 0.65f, UiTextAlign.Center);
            }

            UiMenu menu = _game.VictoryMenu;
            float top = RopeUiLayout.MenuTopY(RopeScreen.Victory);
            DrawMenuPanel(ui, menu, 320f, top, 248f, 22f, 4f, 28f, "WHAT NEXT?", 0.78f);
            ui.Text(L("ENTER SELECT   •   ARROWS MOVE   •   ESC LEVEL SELECT"), 320f, 344f,
                new Color(170, 190, 216, 235), 0.65f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the stat row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="label">The label</param>
        /// <param name="value">The value</param>
        /// <param name="y">The </param>
        private void DrawStatRow(UiBatch ui, string label, string value, ref float y)
        {
            ui.Text(L(label), 192f, y, DimText, 0.68f);
            ui.Text(L(value), 448f, y, GoldText, 0.7f, UiTextAlign.Right);
            y += 15f;
        }

        /// <summary>
        /// Draws the lab ui using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawLabUi(UiBatch ui)
        {
            PhysicsLab lab = _game.Lab;
            RopeUiRect toolbar = RopeUiLayout.LabToolbarPanel;
            UiWidgets.Panel(ui, toolbar.X, toolbar.Y, toolbar.Width, toolbar.Height, RopeTheme, false, false);
            for (int i = 0; i < 7; i++)
            {
                RopeUiRect rect = RopeUiLayout.LabToolButton(i);
                bool selected = (int) lab.SelectedTool == i;
                string toolLabel = PhysicsLab.GetToolLabel((LabTool) i);
                DrawRopeButton(ui, rect, toolLabel, selected, true, 0.65f);
                ui.Text((i + 1).ToString(CultureInfo.InvariantCulture), rect.X + 6f, rect.Y + 9.5f,
                    selected ? RopeTheme.Accent : RopeTheme.MutedText, 0.65f);
            }

            RopeUiRect panel = RopeUiLayout.LabParamPanel;
            UiWidgets.Panel(ui, panel.X, panel.Y, panel.Width, panel.Height, RopeTheme, false, true);
            ui.Text(L("PARAMETERS"), panel.CenterX, panel.Y + 6f, GoldText, 0.8f, UiTextAlign.Center);
            for (int row = 0; row < lab.ParameterCount; row++)
            {
                RopeUiRect rect = RopeUiLayout.LabParamRow(row);
                bool selected = _labParamRow == row;
                bool hover = _mouseValid && rect.Contains(_mouseX, _mouseY);
                UiWidgets.Panel(ui, rect.X, rect.Y, rect.Width, rect.Height, RopeTheme, selected || hover, false);
                string label = FitWidth(L(lab.GetParameterLabel(row)), 74f, 0.65f);
                ui.Text(label, rect.X + 6f, rect.Y + 8f, selected ? RopeTheme.SelectedText : RopeTheme.Text, 0.65f);
                DrawCompactSlider(ui, rect.X + 82f, rect.Y + 8f, 88f, 10f, lab.GetParameterNormalized(row),
                    selected);
                ui.Text(lab.GetParameterValue(row), rect.X + 200f, rect.Y + 8f, RopeTheme.Accent, 0.65f,
                    UiTextAlign.Right);
                DrawRopeButton(ui, RopeUiLayout.LabParamMinus(row), "-", false, true, 0.65f);
                DrawRopeButton(ui, RopeUiLayout.LabParamPlus(row), "+", false, true, 0.65f);
            }

            DrawRopeButton(ui, RopeUiLayout.LabPauseButton, L(lab.Paused ? "PLAY" : "PAUSE"), lab.Paused, true, 0.68f);
            DrawRopeButton(ui, RopeUiLayout.LabStepButton, L("STEP"), false, true, 0.68f);
            DrawRopeButton(ui, RopeUiLayout.LabResetButton, L("RESET"), false, true, 0.68f);
            string status = L(lab.Paused ? "SIMULATION PAUSED" : "SIMULATION RUNNING");
            UiWidgets.Chip(ui, 382f, 318f, 248f, 16f, status, RopeTheme,
                lab.Paused ? RopeTheme.Accent : RopeTheme.Positive, 0.65f);

            RopeUiRect help = RopeUiLayout.LabHelpPanel;
            UiWidgets.Panel(ui, help.X, help.Y, help.Width, help.Height, RopeTheme, false, true);
            ui.Rect(help.X + 4f, help.Y + 5f, 3f, 54f, RopeTheme.AccentSoft);
            string tool = PhysicsLab.GetToolLabel(lab.SelectedTool);
            string title = L("PHYSICS LAB  •  TOOL: ") + L(tool);
            ui.Text(FitWidth(title, help.Width - 18f, 0.72f), help.X + 12f, help.Y + 5f, GoldText, 0.72f);
            string usage;
            switch (lab.SelectedTool)
            {
                case LabTool.Rope:
                    usage = lab.HasPendingRopeStart ? "CLICK THE END POINT" : "CLICK START POINT, THEN END POINT";
                    break;
                case LabTool.Pendulum: usage = "CLICK TO HANG A PENDULUM"; break;
                case LabTool.Box: usage = "CLICK TO DROP A BOX"; break;
                case LabTool.Weight: usage = "CLICK TO DROP A WEIGHT"; break;
                case LabTool.Anchor: usage = "CLICK TO PLACE A STATIC ANCHOR"; break;
                case LabTool.Pulley: usage = "CLICK TO PLACE A FIXED PULLEY"; break;
                default: usage = "CLICK A ROPE, ANCHOR OR BODY TO DELETE"; break;
            }

            ui.Text(FitWidth(L(usage), help.Width - 18f, 0.65f), help.X + 12f, help.Y + 19f,
                new Color(224, 236, 250, 245), 0.65f);
            ui.Text(FitWidth(L("1-7 TOOLS   SPACE PAUSE   N STEP   R RESET   F3 DEBUG"), help.Width - 18f, 0.65f),
                help.X + 12f, help.Y + 33f, new Color(174, 198, 224, 235), 0.65f);
            ui.Text(FitWidth(L("W/S PARAM   A/D ADJUST   RIGHT CLICK DELETE   ESC PAUSE"), help.Width - 18f, 0.65f),
                help.X + 12f, help.Y + 47f, new Color(174, 198, 224, 235), 0.65f);
        }

        /// <summary>
        /// Draws the compact slider using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="value">The value</param>
        /// <param name="focused">The focused</param>
        private static void DrawCompactSlider(UiBatch ui, float x, float y, float width, float height, float value,
            bool focused)
        {
            float normalized = Math.Max(0f, Math.Min(1f, value));
            ui.Rect(x, y, width, height, RopeTheme.Track);
            ui.Outline(x, y, width, height, 1f, focused ? RopeTheme.BorderBright : RopeTheme.Border);
            float fillWidth = Math.Max(2f, width * normalized);
            ui.Rect(x + 1f, y + 1f, Math.Max(0f, fillWidth - 2f), height - 2f,
                focused ? RopeTheme.Accent : RopeTheme.AccentSoft);
            ui.Rect(x + 1f, y + 1f, Math.Max(0f, fillWidth - 2f), 2f, new Color(255, 255, 255, 55));
            for (int i = 1; i < 4; i++)
            {
                ui.Rect(x + width * i / 4f, y, 1f, height, new Color(120, 150, 170, 110));
            }

            float knobWidth = 8f;
            float knobX = x + (width - knobWidth) * normalized;
            ui.Rect(knobX, y - 3f, knobWidth, height + 6f, focused ? RopeTheme.BorderBright : RopeTheme.Border);
            ui.Rect(knobX + 2f, y - 1f, knobWidth - 4f, height + 2f, RopeTheme.PanelRaised);
        }

        /// <summary>
        /// Formats the time using the specified seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        /// <returns>The string</returns>
        private static string FormatTime(float seconds)
        {
            if (float.IsNaN(seconds) || seconds < 0f)
            {
                seconds = 0f;
            }

            int minutes = (int) (seconds / 60f);
            float rest = seconds - minutes * 60f;
            return minutes.ToString("00", CultureInfo.InvariantCulture) + ":" +
                   rest.ToString("00.0", CultureInfo.InvariantCulture);
        }
    }
}
